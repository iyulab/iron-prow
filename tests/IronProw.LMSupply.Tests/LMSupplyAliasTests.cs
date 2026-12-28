using AwesomeAssertions;
using IronProw.Core;
using LMSupply;
using LMSupply.Generator;
using LMSupply.Generator.Abstractions;
using LMSupply.Generator.Gguf;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace IronProw.LMSupply.Tests;

// A local candidate has one model loaded. A tier request is answered when that model holds the rung, and passed over
// otherwise: nothing is loaded for a request. Which model holds a rung is the LMSupply catalog's to say, so these tests ask it.
public class LMSupplyAliasTests
{
    [Theory]
    [InlineData("entry")]
    [InlineData("Balanced")]
    [InlineData("frontier")]       // a split model: the catalog lists its file with a folder
    public void TheLoadedModelAnswersForItsRung(string rung)
    {
        var generator = Gguf(rung);

        Resolve(generator, rung).Should().Be(generator.ModelId);
    }

    [Theory]
    [InlineData("basic")]
    [InlineData("advanced")]
    [InlineData("3")]              // the number of the rung is not its name
    [InlineData("turbo")]
    [InlineData("")]
    public void AnotherRung_OrNoRung_IsNone(string name)
    {
        Resolve(Gguf("balanced"), name).Should().BeNull();
    }

    [Fact]
    public void ANeighbouringRungIsUsedOnlyWhenTheOperatorAsksForOne()
    {
        var generator = Gguf("balanced");

        Resolve(generator, "advanced", o => o.Fallback = TierFallback.Lower).Should().Be(generator.ModelId);
        Resolve(generator, "advanced", o => o.Fallback = TierFallback.Higher).Should().BeNull();
        Resolve(generator, "basic", o => o.Fallback = TierFallback.Higher).Should().Be(generator.ModelId);
        Resolve(generator, "basic", o => o.Fallback = TierFallback.Lower).Should().BeNull();
    }

    [Fact]
    public void AModelLoadedByTheRungsName_HoldsItWhenASmallerFileWasOpened()
    {
        var generator = Loaded("some/repo", "a-smaller-file.gguf", requested: "gguf:balanced");

        Resolve(generator, "balanced").Should().Be("some/repo");
    }

    [Fact]
    public void AModelTheCatalogDoesNotPlace_IsNone()
    {
        var own = Loaded("me/my-model", "my-model.gguf", requested: "me/my-model");

        foreach (var tier in Enum.GetValues<ModelTier>())
        {
            Resolve(own, tier.Alias(), o => o.Fallback = TierFallback.Lower).Should().BeNull();
        }
    }

    [Fact]
    public void AnOnnxModelIsKnownByItsId()
    {
        var entry = GeneratorModelRegistry.Default.ResolveTier(ModelTier.Entry);
        var generator = Substitute.For<ITextGenerator>();
        generator.ModelId.Returns(entry.ModelId);

        Resolve(generator, "entry").Should().Be(entry.ModelId);
        Resolve(generator, "advanced").Should().BeNull();
    }

    [Fact]
    public void AnotherCandidateIsNotAnsweredFor()
    {
        using var sp = Gateway(Gguf("balanced")).BuildServiceProvider();
        var resolver = sp.GetServices<IModelAliasResolver>().Single();

        resolver.Resolve(Candidate("cloud"), "balanced").Should().BeNull();
    }

    [Fact]
    public void ACandidateTheGatewayCannotSeeInto_IsNamedByTheOperator()
    {
        var generator = Gguf("balanced");
        using var sp = Gateway(Gguf("entry"), o => o.Generators = c => c.Id == "tenant" ? [generator] : null).BuildServiceProvider();
        var resolver = sp.GetServices<IModelAliasResolver>().Single();

        resolver.Resolve(Candidate("tenant"), "balanced").Should().Be(generator.ModelId);
        resolver.Resolve(Candidate("local"), "entry").Should().NotBeNull("a candidate the function has nothing to say about keeps its own answer");
    }

    [Fact]
    public async Task ThroughTheGateway_ThePreflightAcceptsTheAnswer()
    {
        var generator = Gguf("balanced");
        var ct = TestContext.Current.CancellationToken;
        await using var sp = Gateway(generator).BuildServiceProvider();
        var chat = sp.GetRequiredService<IChatClient>();

        var act = () => chat.GetResponseAsync("hi", new ChatOptions { ModelId = ModelAliases.Tier("advanced") }, ct);
        await act.Should().ThrowAsync<InvalidOperationException>("no candidate holds the rung");

        var probed = new List<string?>();
        await using var direct = Gateway(new Recording(generator, probed)).BuildServiceProvider();
        await direct.GetRequiredService<IChatClient>().GetResponseAsync("hi", new ChatOptions { ModelId = ModelAliases.Tier("balanced") }, ct);
        probed.Should().Equal(generator.ModelId);
    }

    private static string? Resolve(ITextGenerator generator, string name, Action<LMSupplyAliasOptions>? configure = null)
    {
        using var sp = Gateway(generator, configure).BuildServiceProvider();
        return sp.GetServices<IModelAliasResolver>().Single().Resolve(Candidate("local"), name);
    }

    private static ProviderRegistration Candidate(string id) => new(id, ProviderKind.Local, 1, _ => Substitute.For<IChatClient>());

    private static ServiceCollection Gateway(ITextGenerator generator, Action<LMSupplyAliasOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddIronProw()
            .AddLMSupplyLocal("local", 1, generator, new LazyReadinessProbe(() => true, [generator.ModelId]))
            .AddLMSupplyAliases(configure)
            .AddLMSupplyAliases();       // a second call changes nothing
        return services;
    }

    private static ServiceCollection Gateway(IChatClient client)
    {
        var id = client.GetService<ITextGenerator>()!.ModelId;
        var services = new ServiceCollection();
        services.AddIronProw()
            .AddLMSupplyLocal("local", 1, client, new LazyReadinessProbe(() => true, [id]))
            .AddLMSupplyAliases();
        return services;
    }

    // The model as a load by the rung's repository and default file reports it: the id and the file name, not the alias.
    private static IGeneratorModel Gguf(string rung)
    {
        var entry = GgufModelRegistry.GetTiers().Single(t => string.Equals(t.Tier.Alias(), rung, StringComparison.OrdinalIgnoreCase));
        return Loaded(entry.Model.RepoId, Path.GetFileName(entry.Model.DefaultFile), requested: entry.Model.RepoId);
    }

    private static IGeneratorModel Loaded(string modelId, string file, string requested)
    {
        var generator = Substitute.For<IGeneratorModel>();
        generator.ModelId.Returns(modelId);
        generator.GetModelInfo().Returns(Info(modelId, file, requested));
        return generator;
    }

    private static GeneratorModelInfo Info(string modelId, string file, string requested) =>
        new(modelId, "path", 4096, "chatml", "CPU") { LoadedFile = file, RequestedModelId = requested };

    private sealed class Recording(ITextGenerator generator, List<string?> modelIds) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            modelIds.Add(options?.ModelId);
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "local answer")));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceType.IsInstanceOfType(generator) ? generator : null;

        public void Dispose()
        {
        }
    }
}
