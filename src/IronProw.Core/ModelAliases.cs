namespace IronProw.Core;

/// <summary>
/// Resolves a model alias for one candidate. A request that names a tier instead of a model
/// (<see cref="ModelAliases.TierPrefix"/> + a name, for example <c>tier:balanced</c> in
/// <see cref="Microsoft.Extensions.AI.ChatOptions.ModelId"/>) is resolved by the gateway for each candidate it tries, so a
/// fallback onto another vendor still answers with the same class of model instead of that candidate's default model.
/// </summary>
/// <remarks>
/// The core knows no catalog: an adapter implements this over the catalog it has (a price and capability catalog for cloud
/// candidates, a local model registry for in-process ones, an operator's table for a LAN server) and registers it with
/// <c>builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton&lt;IModelAliasResolver, MyResolver&gt;())</c>. With several
/// registered, the first to return a model wins. With none registered a name that looks like an alias is an ordinary model
/// name.
/// </remarks>
public interface IModelAliasResolver
{
    /// <summary>
    /// The concrete model id <paramref name="candidate"/> serves for <paramref name="name"/> (the text after the prefix:
    /// <c>balanced</c>), or <c>null</c> when this resolver has no answer for that candidate. A candidate no resolver answers
    /// for is passed over for this request.
    /// </summary>
    string? Resolve(ProviderRegistration candidate, string name);
}

/// <summary>The reserved forms a request's model name can take instead of naming a model.</summary>
public static class ModelAliases
{
    /// <summary>The prefix of a tier request: <c>tier:balanced</c>.</summary>
    public const string TierPrefix = "tier:";

    /// <summary>The model name of a request for the rung <paramref name="rung"/> (<c>tier:balanced</c>).</summary>
    public static string Tier(string rung)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rung);
        return TierPrefix + rung.Trim();
    }

    /// <summary>
    /// Reads a tier request: the prefix (any case) followed by a name. <paramref name="alias"/> is the trimmed name
    /// (<c>balanced</c>), or empty when <paramref name="modelId"/> is not a tier request.
    /// </summary>
    public static bool TryParseTier(string? modelId, out string alias)
    {
        alias = "";
        if (modelId is null || !modelId.StartsWith(TierPrefix, StringComparison.OrdinalIgnoreCase))
            return false;

        var name = modelId[TierPrefix.Length..].Trim();
        if (name.Length == 0)
            return false;

        alias = name;
        return true;
    }
}
