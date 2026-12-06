using AwesomeAssertions;
using IronProw.Core;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IronProw.IronHive.Tests;

/// <summary>
/// A workspace's key is entered after start, so its registration comes from a tenant resolver, not from the builder.
/// The registration it returns must be the one the builder extension would have added: same id, kind and catalog, and
/// the same client - built once, one connection for every call, and the entered key on the wire.
/// </summary>
public sealed class IronHiveRegistrationsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ChatMessage[] Hi => [new(ChatRole.User, "hi")];

    private static ServiceProvider TenantGateway(Func<ProviderRegistration> registration)
    {
        var services = new ServiceCollection();
        services.AddIronProw()
            .AddIronHiveFailureReader()
            .AddTenantResolver((_, _) => [registration()]);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void The_factories_describe_the_same_candidate_as_the_builder_extensions()
    {
        IronHiveRegistrations.OpenAI("o", 7, "m", c => c.ApiKey = "k").Should().BeEquivalentTo(
            new { Id = "o", Kind = ProviderKind.Cloud, Priority = 7, Catalog = "OpenAI" });
        IronHiveRegistrations.Anthropic("a", 6, "m", c => c.ApiKey = "k").Should().BeEquivalentTo(
            new { Id = "a", Kind = ProviderKind.Cloud, Priority = 6, Catalog = "Anthropic" });
        IronHiveRegistrations.GoogleAI("g", 5, "m", c => c.ApiKey = "k").Should().BeEquivalentTo(
            new { Id = "g", Kind = ProviderKind.Cloud, Priority = 5, Catalog = "Google" });
        IronHiveRegistrations.GpuStack("s", 4, "m", _ => { }).Should().BeEquivalentTo(
            new { Id = "s", Kind = ProviderKind.Lan, Priority = 4, Catalog = (string?)null });
        IronHiveRegistrations.OpenAICompatible("c", 3, "m", _ => { }).Should().BeEquivalentTo(
            new { Id = "c", Kind = ProviderKind.Lan, Priority = 3, Catalog = (string?)null });
    }

    [Fact]
    public async Task A_registration_from_a_tenant_resolver_reaches_the_server_with_the_entered_key_over_one_connection()
    {
        await using var server = ConnectionReuseTests.CountingServer.Start();
        var registration = IronHiveRegistrations.OpenAICompatible("tenant", 0, "m", c =>
        {
            c.BaseUrl = server.BaseUrl;
            c.ApiKey = "tenant-key";
        });
        using var sp = TenantGateway(() => registration);
        using var scope = sp.CreateScope();
        var chat = scope.ServiceProvider.GetRequiredService<IIronProwFactory>().ForTenant("workspace-1");

        for (var i = 0; i < 3; i++)
        {
            (await chat.GetResponseAsync(Hi, cancellationToken: Ct)).Text.Should().Be("ok");
        }

        server.Authorizations.Should().Equal("Bearer tenant-key", "Bearer tenant-key", "Bearer tenant-key");
        server.Connections.Should().Be(1, "the registration builds its client once and every attempt reuses it");
    }

    [Fact]
    public async Task The_other_openai_wire_factories_open_the_same_connection_once()
    {
        await using var openAi = ConnectionReuseTests.CountingServer.Start();
        await using var gpuStack = ConnectionReuseTests.CountingServer.Start();
        var registrations = new[]
        {
            IronHiveRegistrations.OpenAI("openai", 0, "m", c => { c.ApiKey = "k"; c.BaseUrl = openAi.BaseUrl; }),
            IronHiveRegistrations.GpuStack("gpustack", 0, "m", c => c.BaseUrl = gpuStack.BaseUrl),
        };

        foreach (var registration in registrations)
        {
            using var sp = TenantGateway(() => registration);
            using var scope = sp.CreateScope();
            var chat = scope.ServiceProvider.GetRequiredService<IIronProwFactory>().ForTenant("workspace-1");
            await chat.GetResponseAsync(Hi, cancellationToken: Ct);
            await chat.GetResponseAsync(Hi, cancellationToken: Ct);
        }

        openAi.Requests.Should().Be(2);
        openAi.Connections.Should().Be(1);
        gpuStack.Requests.Should().Be(2);
        gpuStack.Connections.Should().Be(1);
    }

    [Fact]
    public async Task A_byo_registration_carries_the_endpoint_the_user_entered()
    {
        await using var server = ConnectionReuseTests.CountingServer.Start();
        var endpoint = new ByoEndpoint("custom", server.BaseUrl, "entered-key");
        var registration = ByoPresets.Registration("byo", 30, "m", endpoint);
        using var sp = TenantGateway(() => registration);
        using var scope = sp.CreateScope();
        var chat = scope.ServiceProvider.GetRequiredService<IIronProwFactory>().ForTenant("workspace-1");

        (await chat.GetResponseAsync(Hi, cancellationToken: Ct)).Text.Should().Be("ok");

        registration.Should().BeEquivalentTo(new { Id = "byo", Priority = 30 });
        server.Authorizations.Should().Equal("Bearer entered-key");
    }

    [Fact]
    public void A_byo_registration_takes_its_kind_and_catalog_from_the_preset()
    {
        var grok = ByoPresets.Registration("grok", 1, "grok-4", new ByoEndpoint("grok", ApiKey: "k"));
        grok.Kind.Should().Be(ByoPresets.Grok.Kind);
        grok.Catalog.Should().Be("xAI");

        var ollama = ByoPresets.Registration("ollama", 1, "m", new ByoEndpoint("ollama"));
        ollama.Kind.Should().Be(ProviderKind.Lan);
        ollama.Catalog.Should().BeNull();
    }

    [Fact]
    public void A_byo_registration_for_an_endpoint_that_fails_validation_is_refused_when_it_is_built()
    {
        var act = () => ByoPresets.Registration("byo", 1, "m", new ByoEndpoint("grok"));
        act.Should().Throw<ArgumentException>("a preset that needs a key is refused without one, as AddIronHiveByo refuses it");
    }
}
