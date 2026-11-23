using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using IronProw.Core;
using IronProw.IronHive;

namespace IronProw.IronHive.Tests;

// A candidate carries the name its models are catalogued under, so an alias resolver can find the model it serves for a
// tier. The adapters fill it for the vendors they register; a LAN server and a local model have none.
public class CatalogNameTests
{
    private static ProviderRegistration Registered(Action<IronProwBuilder> add)
    {
        var services = new ServiceCollection();
        add(services.AddIronProw());
        return services.BuildServiceProvider().GetRequiredService<IProviderRegistry>().GetOrdered().Single();
    }

    [Fact]
    public void AddIronHiveOpenAI_IsCataloguedAsOpenAI() =>
        Registered(b => b.AddIronHiveOpenAI("x", 1, "gpt-6.2-sol", c => c.ApiKey = "k")).Catalog.Should().Be("OpenAI");

    [Fact]
    public void AddIronHiveAnthropic_IsCataloguedAsAnthropic() =>
        Registered(b => b.AddIronHiveAnthropic("x", 1, "claude-opus-5-5", c => c.ApiKey = "k")).Catalog.Should().Be("Anthropic");

    [Fact]
    public void AddIronHiveGoogleAI_IsCataloguedAsGoogle() =>
        Registered(b => b.AddIronHiveGoogleAI("x", 1, "gemini-4-carbon", c => c.ApiKey = "k")).Catalog.Should().Be("Google");

    [Fact]
    public void ALanServer_HasNoCatalog()
    {
        Registered(b => b.AddIronHiveGpuStack("x", 1, "qwen3", c => c.BaseUrl = "http://gpustack.lan:8080")).Catalog.Should().BeNull();
        Registered(b => b.AddIronHiveOpenAICompatible("x", 1, "qwen3", c => c.BaseUrl = "http://localhost:11434")).Catalog.Should().BeNull();
    }

    [Theory]
    [InlineData("openai", "OpenAI")]
    [InlineData("anthropic", "Anthropic")]
    [InlineData("gemini", "Google")]
    [InlineData("grok", "xAI")]
    [InlineData("ollama", null)]
    [InlineData("gpustack", null)]
    public void ABringYourOwnPreset_NamesItsCatalog(string preset, string? catalog)
    {
        ByoPresets.Find(preset)!.Catalog.Should().Be(catalog);
        Registered(b => b.AddIronHiveByo("x", 1, "m", new ByoEndpoint(preset, ApiKey: "k"))).Catalog.Should().Be(catalog);
    }
}
