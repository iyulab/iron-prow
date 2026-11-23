using IronProw.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TokenMeter;

namespace IronProw.TokenMeter;

/// <summary>How <see cref="TokenMeterModelAliasResolver"/> answers a tier request.</summary>
public sealed class TokenMeterAliasOptions
{
    /// <summary>
    /// What to do for a candidate whose vendor has no line on the requested rung. The default, <see cref="TierFallback.None"/>,
    /// passes the candidate over - never a neighbouring rung it was not asked for; <see cref="TierFallback.Lower"/> or
    /// <see cref="TierFallback.Higher"/> accepts the nearest rung that holds a model.
    /// </summary>
    public TierFallback Fallback { get; set; }

    /// <summary>Whether a preview model may answer. Defaults to <c>false</c>.</summary>
    public bool IncludePreview { get; set; }

    /// <summary>
    /// The model ids a candidate's account serves (for example the ids a bring-your-own probe listed), or <c>null</c> for a
    /// candidate whose list is not known: the answer is then the catalog's latest, served or not. With a list the answer is
    /// the latest model <em>in it</em>, and a dated snapshot of a catalog model is answered by that snapshot's id.
    /// </summary>
    public Func<ProviderRegistration, IReadOnlyCollection<string>?>? AvailableModels { get; set; }
}

/// <summary>
/// Answers a tier request (<c>tier:balanced</c>) for a candidate from the TokenMeter model catalog: the candidate's
/// <see cref="ProviderRegistration.Catalog"/> names the provider, and the rung (or a line name such as <c>sonnet</c>) is
/// resolved there to the provider's latest generally available model. A candidate without a catalog name, a catalog the
/// package does not know, or a rung the vendor has no line on gets no answer and is passed over.
/// </summary>
public sealed class TokenMeterModelAliasResolver(IOptions<TokenMeterAliasOptions> options) : IModelAliasResolver
{
    private readonly TokenMeterAliasOptions _options = options.Value;

    /// <inheritdoc />
    public string? Resolve(ProviderRegistration candidate, string name)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (candidate.Catalog is not { Length: > 0 } catalog || string.IsNullOrWhiteSpace(name))
            return null;

        var resolution = ModelCatalog.Resolve($"{catalog}:{name}", new ResolveOptions
        {
            Fallback = _options.Fallback,
            IncludePreview = _options.IncludePreview,
            Available = _options.AvailableModels?.Invoke(candidate),
        });
        return resolution?.Id;
    }
}

/// <summary>Registration of the TokenMeter alias resolver.</summary>
public static class TokenMeterExtensions
{
    /// <summary>
    /// Lets requests name a tier instead of a model - <c>ChatOptions.ModelId = "tier:balanced"</c> - and resolves it for each
    /// candidate from the TokenMeter catalog (see <see cref="TokenMeterModelAliasResolver"/>). A fallback onto another vendor
    /// then answers with that vendor's model of the same tier, instead of its default model. Only candidates with a
    /// <see cref="ProviderRegistration.Catalog"/> are answered; the <c>AddIronHive*</c> adapters set it for the cloud vendors.
    /// </summary>
    public static IronProwBuilder AddTokenMeterAliases(this IronProwBuilder builder, Action<TokenMeterAliasOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (configure is not null)
            builder.Services.Configure(configure);
        builder.Services.AddOptions<TokenMeterAliasOptions>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IModelAliasResolver, TokenMeterModelAliasResolver>());
        return builder;
    }
}
