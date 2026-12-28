using IronProw.Core;
using LMSupply;
using LMSupply.Generator;
using LMSupply.Generator.Abstractions;
using LMSupply.Generator.Gguf;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace IronProw.LMSupply;

/// <summary>How <see cref="LMSupplyModelAliasResolver"/> answers a tier request.</summary>
public sealed class LMSupplyAliasOptions
{
    /// <summary>
    /// What to do for a candidate that has no model of the requested rung loaded. The default,
    /// <see cref="TierFallback.None"/>, passes the candidate over; <see cref="TierFallback.Lower"/> or
    /// <see cref="TierFallback.Higher"/> accepts the nearest rung below or above that it has loaded.
    /// </summary>
    public TierFallback Fallback { get; set; }

    /// <summary>
    /// The loaded models behind a candidate the gateway cannot see into, such as one a tenant resolver built or a client
    /// that does not hand out its generator, or <c>null</c> for a candidate this has nothing to say about. A candidate
    /// registered with <c>AddLMSupplyLocal</c> needs no entry.
    /// </summary>
    public Func<ProviderRegistration, IReadOnlyCollection<ITextGenerator>?>? Generators { get; set; }
}

/// <summary>
/// Answers a tier request (<c>tier:balanced</c>) for a local candidate from the model it has loaded: a rung is answered when
/// that model holds it in the LMSupply catalog. No model is loaded for a request. A candidate with a model of another rung,
/// with a model the catalog does not place, or that is not an LMSupply one gets no answer and is passed over.
/// </summary>
public sealed class LMSupplyModelAliasResolver : IModelAliasResolver
{
    private readonly LMSupplyAliasOptions _options;
    private readonly ILookup<string, ITextGenerator> _registered;

    /// <summary>Creates the resolver over the candidates <c>AddLMSupplyLocal</c> registered.</summary>
    /// <param name="options">What to answer for a rung that is not loaded, and the models of other candidates.</param>
    /// <param name="services">The container the candidates are registered in.</param>
    public LMSupplyModelAliasResolver(IOptions<LMSupplyAliasOptions> options, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(services);
        _options = options.Value;
        _registered = services.GetServices<LocalGeneratorMarker>()
            .ToLookup(m => m.ProviderId, m => m.Generator, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public string? Resolve(ProviderRegistration candidate, string name)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (Rung(name) is not { } wanted)
            return null;

        var held = (_options.Generators?.Invoke(candidate) ?? _registered[candidate.Id])
            .Select(g => (g.ModelId, Tier: TierOf(g)))
            .Where(m => m.Tier is not null)
            .ToList();

        var exact = held.FirstOrDefault(m => m.Tier == wanted).ModelId;
        return exact ?? _options.Fallback switch
        {
            TierFallback.Lower => held.Where(m => m.Tier < wanted).OrderByDescending(m => m.Tier).FirstOrDefault().ModelId,
            TierFallback.Higher => held.Where(m => m.Tier > wanted).OrderBy(m => m.Tier).FirstOrDefault().ModelId,
            _ => null,
        };
    }

    /// <summary>
    /// The rung of the LMSupply catalog a loaded model holds, or <c>null</c> when the catalog gives it none (a model of your
    /// own, or a catalog model beside the ladder). A model loaded by a rung's name holds that rung also when a smaller
    /// quantization of it was opened because the usual one did not fit.
    /// </summary>
    public static ModelTier? TierOf(ITextGenerator generator)
    {
        ArgumentNullException.ThrowIfNull(generator);

        if ((generator as IGeneratorModel)?.GetModelInfo() is { LoadedFile: { } file } info)
        {
            return GgufModelRegistry.GetTiers()
                .Where(t => Same(t.Model.DefaultFile, file) || Same(t.Alias, info.RequestedModelId))
                .Select(t => (ModelTier?)t.Tier)
                .FirstOrDefault();
        }

        return GeneratorModelRegistry.Default.GetTiers()
            .Where(t => Same(t.Model.ModelId, generator.ModelId))
            .Select(t => (ModelTier?)t.Tier)
            .FirstOrDefault();
    }

    // A name, not a number: Enum.TryParse alone would read "3" as balanced.
    private static ModelTier? Rung(string? name) =>
        Enum.GetValues<ModelTier>().Where(t => Same(t.Alias(), name?.Trim())).Select(t => (ModelTier?)t).FirstOrDefault();

    // A split model's default file is listed with its folder; the load reports the file name alone.
    private static bool Same(string? a, string? b) =>
        a is not null && b is not null && string.Equals(FileName(a), FileName(b), StringComparison.OrdinalIgnoreCase);

    private static string FileName(string path) => path.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase)
        ? path[(path.LastIndexOfAny(['/', '\\']) + 1)..]
        : path;
}

/// <summary>DI marker: the loaded model behind a local candidate.</summary>
internal sealed record LocalGeneratorMarker(string ProviderId, ITextGenerator Generator);
