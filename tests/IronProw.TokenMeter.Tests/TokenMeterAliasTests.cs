using AwesomeAssertions;
using IronProw.Core;
using IronProw.TokenMeter;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using TokenMeter;
using Xunit;

namespace IronProw.TokenMeter.Tests;

// The adapter answers a tier request for a candidate from the TokenMeter catalog: the candidate names its catalog, the rung
// is resolved there. What a rung resolves to is the catalog's (and its own snapshot test's) to say, so these tests compare
// with the catalog rather than repeat its model ids.
public class TokenMeterAliasTests
{
    private static ProviderRegistration Candidate(string id, string? catalog, ProviderKind kind = ProviderKind.Cloud) =>
        new(id, kind, 100, _ => Substitute.For<IChatClient>()) { Catalog = catalog };

    private static TokenMeterModelAliasResolver Resolver(Action<TokenMeterAliasOptions>? configure = null)
    {
        var options = new TokenMeterAliasOptions();
        configure?.Invoke(options);
        return new TokenMeterModelAliasResolver(Options.Create(options));
    }

    private static string Catalogued(string provider, CapabilityTier tier) => ModelCatalog.Resolve(provider, tier)!.Id;

    [Theory]
    [InlineData("Anthropic", "balanced", CapabilityTier.Balanced)]
    [InlineData("Anthropic", "Frontier", CapabilityTier.Frontier)]
    [InlineData("OpenAI", "entry", CapabilityTier.Entry)]
    [InlineData("OpenAI", "advanced", CapabilityTier.Advanced)]
    [InlineData("Google", "frontier", CapabilityTier.Frontier)]
    public void ARungResolvesToTheCatalogsLatestModelOfTheCandidatesProvider(string catalog, string name, CapabilityTier tier)
    {
        Resolver().Resolve(Candidate("x", catalog), name).Should().Be(Catalogued(catalog, tier));
    }

    [Fact]
    public void ALineNameResolvesToTheLatestModelOfTheLine()
    {
        Resolver().Resolve(Candidate("x", "OpenAI"), "sol").Should().Be(ModelCatalog.Resolve("openai:sol")!.Id);
    }

    [Theory]
    [InlineData(null, "balanced")]            // a LAN server or a local model has no catalog
    [InlineData("", "balanced")]
    [InlineData("Nobody", "balanced")]        // a catalog TokenMeter does not know
    [InlineData("Anthropic", "turbo")]        // neither a rung nor a line
    [InlineData("Anthropic", "basic")]        // an empty rung is none, not the neighbour
    [InlineData("Google", "balanced")]        // a rung the vendor has not placed a line on
    [InlineData("Anthropic", "a:b")]          // not a name
    public void ACandidateOrNameTheCatalogCannotAnswer_IsNone(string? catalog, string name)
    {
        Resolver().Resolve(Candidate("x", catalog), name).Should().BeNull();
    }

    [Fact]
    public void ANeighbouringRungIsUsedOnlyWhenTheOperatorAsksForOne()
    {
        Resolver().Resolve(Candidate("x", "Anthropic"), "basic").Should().BeNull();
        Resolver(o => o.Fallback = TierFallback.Lower).Resolve(Candidate("x", "Anthropic"), "basic")
            .Should().Be(Catalogued("Anthropic", CapabilityTier.Entry));
        Resolver(o => o.Fallback = TierFallback.Higher).Resolve(Candidate("x", "Anthropic"), "basic")
            .Should().Be(Catalogued("Anthropic", CapabilityTier.Balanced));
    }

    [Fact]
    public void TheModelsTheAccountServes_NarrowTheAnswer()
    {
        var served = new[] { "claude-opus-5-5" };

        var resolver = Resolver(o => o.AvailableModels = candidate => candidate.Id == "limited" ? served : null);

        resolver.Resolve(Candidate("limited", "Anthropic"), "advanced").Should().Be("claude-opus-5-5");
        resolver.Resolve(Candidate("limited", "Anthropic"), "balanced").Should().BeNull();        // not served here
        resolver.Resolve(Candidate("other", "Anthropic"), "balanced").Should().NotBeNull();        // no list: the catalog's
    }

    [Fact]
    public void ADatedSnapshotTheAccountServes_IsTheIdToSend()
    {
        var resolver = Resolver(o => o.AvailableModels = _ => ["claude-sonnet-4-6-20260101"]);

        resolver.Resolve(Candidate("x", "Anthropic"), "balanced").Should().Be("claude-sonnet-4-6-20260101");
    }

    [Fact]
    public void AddTokenMeterAliases_RegistersTheResolver_Once()
    {
        var services = new ServiceCollection();
        var builder = services.AddIronProw();

        builder.AddTokenMeterAliases().AddTokenMeterAliases();

        using var sp = services.BuildServiceProvider();
        sp.GetServices<IModelAliasResolver>().Should().ContainSingle().Which.Should().BeOfType<TokenMeterModelAliasResolver>();
    }

    [Fact]
    public void AddTokenMeterAliases_ConfiguresTheResolver()
    {
        var services = new ServiceCollection();
        services.AddIronProw().AddTokenMeterAliases(o => o.Fallback = TierFallback.Lower);

        using var sp = services.BuildServiceProvider();
        var resolver = sp.GetServices<IModelAliasResolver>().Single();

        resolver.Resolve(Candidate("x", "Anthropic"), "basic").Should().Be(Catalogued("Anthropic", CapabilityTier.Entry));
    }

    private sealed class FailingThenOk(Exception? failure) : IChatClient
    {
        public List<string?> ModelIds { get; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            ModelIds.Add(options?.ModelId);
            return failure is null
                ? Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")))
                : throw failure;
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }

    [Fact]
    public async Task ATierRequestThatFallsBackToAnotherVendor_IsAnsweredByThatVendorsModelOfTheTier()
    {
        // The first candidate is down; the second is another vendor. Without the tier the second would be sent no model
        // name and answer with its default model - the intent ("a balanced model") would be lost at the fallback.
        var anthropic = new FailingThenOk(new HttpRequestException("down", null, System.Net.HttpStatusCode.ServiceUnavailable));
        var openAi = new FailingThenOk(null);
        var services = new ServiceCollection();
        services.AddIronProw()
            .Configure(o => o.Resilience = new ResilienceOptions { MaxRetries = 0, BaseDelay = TimeSpan.Zero })
            .AddProvider("anthropic", ProviderKind.Cloud, 100, _ => anthropic, catalog: "Anthropic")
            .AddProvider("openai", ProviderKind.Cloud, 50, _ => openAi, catalog: "OpenAI")
            .AddTokenMeterAliases();
        using var sp = services.BuildServiceProvider();

        await sp.GetRequiredService<IChatClient>().GetResponseAsync(
            [new ChatMessage(ChatRole.User, "hi")], new ChatOptions { ModelId = ModelAliases.Tier("balanced") }, TestContext.Current.CancellationToken);

        anthropic.ModelIds.Should().Equal(Catalogued("Anthropic", CapabilityTier.Balanced));
        openAi.ModelIds.Should().Equal(Catalogued("OpenAI", CapabilityTier.Balanced));
    }
}
