using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IronProw.Core.Tests;

// A request may name a tier ("tier:balanced") instead of a model. The gateway asks a resolver, per candidate, for the
// model that candidate serves for it, so a fallback onto another vendor keeps the intent (a mid-size model) instead of
// dropping the name and letting that candidate's default model answer.
public class ModelAliasTests
{
    private sealed class AllowGuard : IGuard
    {
        public ValueTask<GuardVerdict> InspectInputAsync(IReadOnlyList<ChatMessage> m, CancellationToken ct) => new(GuardVerdict.Allow());
        public ValueTask<GuardVerdict> InspectOutputAsync(ChatResponse r, CancellationToken ct) => new(GuardVerdict.Allow());
    }

    private sealed class RecordingClient(Exception? failure) : IChatClient
    {
        public List<string?> ModelIds { get; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            ModelIds.Add(options?.ModelId);
            if (failure is not null)
                throw failure;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            ModelIds.Add(options?.ModelId);
            await Task.Yield();
            if (failure is not null)
                throw failure;
            yield return new ChatResponseUpdate(ChatRole.Assistant, "ok");
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }

    /// <summary>Answers from a table keyed by the candidate's catalog and the alias; a candidate it has no row for gets none.</summary>
    private sealed class TableResolver(Dictionary<(string Catalog, string Alias), string> table) : IModelAliasResolver
    {
        public List<(string Id, string Alias)> Asked { get; } = [];

        public string? Resolve(ProviderRegistration candidate, string name)
        {
            Asked.Add((candidate.Id, name));
            return candidate.Catalog is { } catalog && table.TryGetValue((catalog, name), out var id) ? id : null;
        }
    }

    private static HttpRequestException Http(HttpStatusCode status) => new("refused", null, status);

    private static readonly Dictionary<(string, string), string> Models = new()
    {
        [("Anthropic", "balanced")] = "claude-sonnet-5-5",
        [("OpenAI", "balanced")] = "gpt-6.1-terra",
        [("OpenAI", "frontier")] = "gpt-6.2-astra",
    };

    private static SelectingChatClient Gateway(
        ProviderRegistry registry, IModelAliasResolver? resolver, List<ProwTransition>? transitions = null, bool fallback = true)
    {
        var services = new ServiceCollection();
        if (resolver is not null)
            services.AddSingleton(resolver);
        var options = new IronProwOptions
        {
            EnableFallback = fallback,
            Resilience = new ResilienceOptions { MaxRetries = 0, BaseDelay = TimeSpan.Zero },
            OnTransition = transitions is null ? null : transitions.Add,
        };
        return new SelectingChatClient(services.BuildServiceProvider(), registry, new DefaultProviderSelector(),
            new AllowGuard(), new DefaultErrorClassifier(), options);
    }

    private static (RecordingClient Anthropic, RecordingClient OpenAi, ProviderRegistry Registry) Cloud(Exception? anthropicFails = null)
    {
        var anthropic = new RecordingClient(anthropicFails);
        var openAi = new RecordingClient(null);
        var registry = new ProviderRegistry();
        registry.Register(new("anthropic", ProviderKind.Cloud, 100, _ => anthropic) { Catalog = "Anthropic" });
        registry.Register(new("openai", ProviderKind.Cloud, 50, _ => openAi) { Catalog = "OpenAI" });
        return (anthropic, openAi, registry);
    }

    [Fact]
    public async Task ATierRequest_IsResolvedPerCandidate_SoAFallbackKeepsTheIntent()
    {
        var (anthropic, openAi, registry) = Cloud(anthropicFails: Http(HttpStatusCode.ServiceUnavailable));
        var gateway = Gateway(registry, new TableResolver(Models));

        await gateway.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:balanced" }, TestContext.Current.CancellationToken);

        anthropic.ModelIds.Should().Equal("claude-sonnet-5-5");
        openAi.ModelIds.Should().Equal("gpt-6.1-terra"); // not null: the candidate's default model did not answer
    }

    [Fact]
    public async Task ATierRequest_IsResolvedPerCandidate_OnTheStreamingPathToo()
    {
        var (anthropic, openAi, registry) = Cloud(anthropicFails: Http(HttpStatusCode.ServiceUnavailable));
        var gateway = Gateway(registry, new TableResolver(Models));

        await foreach (var _ in gateway.GetStreamingResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:balanced" }, TestContext.Current.CancellationToken)) { }

        anthropic.ModelIds.Should().Equal("claude-sonnet-5-5");
        openAi.ModelIds.Should().Equal("gpt-6.1-terra");
    }

    [Fact]
    public async Task TheResolverIsAskedForTheAliasWithoutThePrefix()
    {
        var (_, _, registry) = Cloud();
        var resolver = new TableResolver(Models);

        await Gateway(registry, resolver).GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:balanced" }, TestContext.Current.CancellationToken);

        resolver.Asked.Should().Contain(("anthropic", "balanced"));
    }

    [Fact]
    public async Task ACandidateThatDoesNotServeTheTier_IsPassedOver_AndSaysSo()
    {
        var (anthropic, openAi, registry) = Cloud();
        var transitions = new List<ProwTransition>();
        var gateway = Gateway(registry, new TableResolver(Models), transitions);

        // Anthropic has no "frontier" row in the table; OpenAI does.
        await gateway.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:frontier" }, TestContext.Current.CancellationToken);

        anthropic.ModelIds.Should().BeEmpty();
        openAi.ModelIds.Should().Equal("gpt-6.2-astra");
        transitions.Should().ContainSingle(t => t.Kind == ProwTransitionKind.Skipped && t.ProviderId == "anthropic")
            .Which.Reason.Should().Be(ProwFailureReason.AliasNotServed);
    }

    [Fact]
    public async Task WhenNoCandidateServesTheTier_TheGatewayThrowsAnError_NotAnAllProvidersFailed()
    {
        var (anthropic, openAi, registry) = Cloud();
        var gateway = Gateway(registry, new TableResolver(Models));

        var act = () => gateway.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:entry" }, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Message.Should().Contain("tier:entry");
        anthropic.ModelIds.Should().BeEmpty();
        openAi.ModelIds.Should().BeEmpty();
    }

    [Fact]
    public async Task TheLastCandidateThatIsTried_IsTheExhaustedOne_WhenALaterCandidateWasPassedOver()
    {
        var anthropic = new RecordingClient(Http(HttpStatusCode.ServiceUnavailable));
        var lan = new RecordingClient(null);
        var registry = new ProviderRegistry();
        registry.Register(new("anthropic", ProviderKind.Cloud, 100, _ => anthropic) { Catalog = "Anthropic" });
        registry.Register(new("gpustack", ProviderKind.Lan, 50, _ => lan)); // no catalog: nothing to resolve
        var transitions = new List<ProwTransition>();
        var gateway = Gateway(registry, new TableResolver(Models), transitions);

        var act = () => gateway.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:balanced" }, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<HttpRequestException>();
        transitions.Should().Contain(t => t.Kind == ProwTransitionKind.Exhausted && t.ProviderId == "anthropic" && t.ModelId == "claude-sonnet-5-5");
        lan.ModelIds.Should().BeEmpty();
    }

    [Fact]
    public async Task WithFallbackOff_OnlyTheFirstCandidateThatServesTheTierIsTried()
    {
        var (anthropic, openAi, registry) = Cloud();
        var gateway = Gateway(registry, new TableResolver(Models), fallback: false);

        // Anthropic does not serve "frontier", so the first candidate that does is OpenAI - and it is the only one tried.
        await gateway.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:frontier" }, TestContext.Current.CancellationToken);

        anthropic.ModelIds.Should().BeEmpty();
        openAi.ModelIds.Should().Equal("gpt-6.2-astra");
    }

    [Fact]
    public async Task TheTransitionReportsTheConcreteModelTheCandidateWasSent()
    {
        var (_, _, registry) = Cloud(anthropicFails: Http(HttpStatusCode.ServiceUnavailable));
        var transitions = new List<ProwTransition>();
        var gateway = Gateway(registry, new TableResolver(Models), transitions);

        await gateway.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:balanced" }, TestContext.Current.CancellationToken);

        transitions.Should().ContainSingle(t => t.Kind == ProwTransitionKind.Fallback).Which.ModelId.Should().Be("claude-sonnet-5-5");
    }

    [Fact]
    public async Task ARequestOptionsObject_IsNotChangedByResolution()
    {
        var (_, _, registry) = Cloud();
        var options = new ChatOptions { ModelId = "tier:balanced", Temperature = 0.2f };

        await Gateway(registry, new TableResolver(Models)).GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], options, TestContext.Current.CancellationToken);

        options.ModelId.Should().Be("tier:balanced");
    }

    [Fact]
    public async Task WithoutAResolver_ATierLookingName_IsAPlainModelName()
    {
        // A server may really have a model called "tier:x" (colons are legal in tags): nothing changes unless a resolver is registered.
        var (anthropic, _, registry) = Cloud();

        await Gateway(registry, resolver: null).GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "tier:balanced" }, TestContext.Current.CancellationToken);

        anthropic.ModelIds.Should().Equal("tier:balanced");
    }

    [Fact]
    public async Task APlainModelName_IsUntouchedByAResolver_AndKeepsTheFallbackRule()
    {
        var (anthropic, openAi, registry) = Cloud(anthropicFails: Http(HttpStatusCode.ServiceUnavailable));
        var resolver = new TableResolver(Models);

        await Gateway(registry, resolver).GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = "claude-opus-5-5" }, TestContext.Current.CancellationToken);

        anthropic.ModelIds.Should().Equal("claude-opus-5-5");
        openAi.ModelIds.Should().Equal((string?)null); // dropped on fallback, as before
        resolver.Asked.Should().BeEmpty();
    }

    [Theory]
    [InlineData("tier:balanced", true, "balanced")]
    [InlineData("TIER:Balanced", true, "Balanced")]
    [InlineData("tier: balanced ", true, "balanced")]
    [InlineData("tier:", false, "")]
    [InlineData("tier", false, "")]
    [InlineData("claude-sonnet-5-5", false, "")]
    [InlineData(null, false, "")]
    public void TryParseTier_ReadsTheReservedForm(string? modelId, bool expected, string alias)
    {
        ModelAliases.TryParseTier(modelId, out var parsed).Should().Be(expected);
        parsed.Should().Be(alias);
    }

    [Fact]
    public void TheLocusOfACloudProvider_IsCalledCloud_SoTheTopRungCanBeCalledFrontier()
    {
        Enum.GetNames<ProviderKind>().Should().Equal("Cloud", "Lan", "Local");
    }
}
