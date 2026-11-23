using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace IronProw.Core;

/// <summary>Fluent configuration for the iron-prow gateway.</summary>
public sealed class IronProwBuilder
{
    private readonly IServiceCollection _services;

    internal IronProwBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    /// The service collection the gateway is registered in — for provider adapters that contribute gateway services
    /// (for example an <see cref="IHttpFailureReader"/> for the exceptions their providers throw).
    /// </summary>
    public IServiceCollection Services => _services;

    /// <summary>Registers an inference provider candidate.</summary>
    /// <param name="id">Stable unique identifier.</param>
    /// <param name="kind">Deployment locus.</param>
    /// <param name="priority">Selection priority; higher wins under the default selector.</param>
    /// <param name="factory">Builds the raw provider client from DI.</param>
    /// <param name="catalog">The name the candidate's models are catalogued under (see <see cref="ProviderRegistration.Catalog"/>), or null.</param>
    public IronProwBuilder AddProvider(string id, ProviderKind kind, int priority, Func<IServiceProvider, IChatClient> factory, string? catalog = null)
    {
        _services.AddSingleton(new ProviderRegistrationMarker(new ProviderRegistration(id, kind, priority, factory) { Catalog = catalog }));
        return this;
    }

    /// <summary>
    /// Declares model names the candidate <paramref name="providerId"/> serves besides its client's default, so a
    /// request naming one of them keeps its <see cref="ChatOptions.ModelId"/> on that candidate when the gateway falls
    /// back to it (see <see cref="ProviderRegistration.ServedModels"/>). Works for a candidate any adapter registered
    /// (<c>AddIronHive*</c>, <c>AddLMSupplyLocal</c>, <see cref="AddProvider"/>); calls for one id add up.
    /// </summary>
    public IronProwBuilder ServeModels(string providerId, params string[] models)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentNullException.ThrowIfNull(models);
        _services.AddSingleton(new ServedModelsMarker(providerId, models));
        return this;
    }

    /// <summary>Replaces the guard implementation.</summary>
    public IronProwBuilder UseGuard(Func<IServiceProvider, IGuard> factory)
    {
        _services.AddSingleton(factory);
        return this;
    }

    /// <summary>Mutates gateway options.</summary>
    public IronProwBuilder Configure(Action<IronProwOptions> configure)
    {
        _services.Configure(configure);
        return this;
    }

    /// <summary>
    /// Enables per-tenant provider resolution by registering an <see cref="IIronProwFactory"/> (scoped).
    /// The <paramref name="resolver"/> maps an opaque tenant key to that tenant's provider set, using the
    /// supplied (request-scoped) <see cref="IServiceProvider"/> to reach per-request services such as an
    /// already-decrypted workspace secret. Coexists with the single-tenant <see cref="AddProvider"/> path
    /// without regression. Async secret loading must be done upstream (see <see cref="IIronProwFactory"/>).
    /// </summary>
    public IronProwBuilder AddTenantResolver(
        Func<IServiceProvider, string, IReadOnlyList<ProviderRegistration>> resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);

        // One resolver per gateway: a second one would be ignored (the first registration wins), so a consumer that
        // registers two would silently route every tenant through the first.
        if (_services.Any(d => d.ServiceType == typeof(IIronProwFactory)))
            throw new InvalidOperationException(
                "A tenant resolver is already registered; AddTenantResolver can be called once per gateway.");

        _services.AddScoped<IIronProwFactory>(sp => new IronProwFactory(
            sp,
            resolver,
            sp.GetRequiredService<IProviderSelector>(),
            sp.GetRequiredService<IGuard>(),
            sp.GetRequiredService<IErrorClassifier>(),
            sp.GetRequiredService<IOptions<IronProwOptions>>().Value,
            sp.GetRequiredService<ProviderHealthStore>()));
        return this;
    }
}

/// <summary>DI marker carrying a provider registration (collected at registry build time).</summary>
internal sealed record ProviderRegistrationMarker(ProviderRegistration Registration);

/// <summary>DI marker carrying model names a registered candidate serves (merged at registry build time).</summary>
internal sealed record ServedModelsMarker(string ProviderId, IReadOnlyList<string> Models);
