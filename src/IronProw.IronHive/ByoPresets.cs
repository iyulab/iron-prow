using IronHive.Abstractions.Http;
using IronHive.Abstractions.Models;
using IronHive.Providers.Anthropic;
using IronHive.Providers.GoogleAI;
using IronHive.Providers.OpenAI;
using IronHive.Providers.OpenAI.Compatible;
using IronHive.Providers.OpenAI.Compatible.GpuStack;
using IronProw.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IronProw.IronHive;

/// <summary>The wire protocol a <see cref="ByoPreset"/> speaks — which ironhive provider serves it.</summary>
public enum ByoWire
{
    /// <summary>OpenAI's own API (Chat Completions), through <see cref="IronHiveProviderExtensions.AddIronHiveOpenAI"/>.</summary>
    OpenAI,

    /// <summary>Anthropic's Messages API, through <see cref="IronHiveProviderExtensions.AddIronHiveAnthropic"/>.</summary>
    Anthropic,

    /// <summary>Google's Gemini API, through <see cref="IronHiveProviderExtensions.AddIronHiveGoogleAI"/>.</summary>
    GoogleAI,

    /// <summary>The OpenAI-compatible <c>/v1</c> surface, through <see cref="IronHiveProviderExtensions.AddIronHiveOpenAICompatible"/>.</summary>
    OpenAICompatible,

    /// <summary>GPUStack's OpenAI-compatible surface (<c>/v1/</c>), through <see cref="IronHiveProviderExtensions.AddIronHiveGpuStack"/>.</summary>
    GpuStack,
}

/// <summary>
/// A bring-your-own endpoint kind an application offers its users: where it is by default, what the user must supply,
/// and which provider serves it. Display names and wording are the application's.
/// </summary>
/// <param name="Id">Stable preset id (<c>openai</c>, <c>anthropic</c>, <c>gemini</c>, <c>grok</c>, <c>ollama</c>, <c>gpustack</c>, <c>custom</c>).</param>
/// <param name="Kind">Where the gateway places it: <see cref="ProviderKind.Cloud"/> or <see cref="ProviderKind.Lan"/>.</param>
/// <param name="Wire">The provider that serves it.</param>
/// <param name="DefaultBaseUrl">The base URL used when the user leaves it empty, or null when the user must supply one.</param>
/// <param name="ApiKeyRequired">Whether the endpoint refuses requests without a key (local servers accept none).</param>
public sealed record ByoPreset(string Id, ProviderKind Kind, ByoWire Wire, string? DefaultBaseUrl, bool ApiKeyRequired)
{
    /// <summary>
    /// The name the preset's models are catalogued under (<c>OpenAI</c>, <c>Anthropic</c>, <c>Google</c>, <c>xAI</c>), or null for
    /// a server whose models the application chooses (Ollama, GPUStack, any other). A registration made from the preset carries it
    /// as <see cref="ProviderRegistration.Catalog"/>, so a tier request can be resolved for it.
    /// </summary>
    public string? Catalog { get; init; }

    /// <summary>True when the user must supply a base URL (there is no default).</summary>
    public bool BaseUrlRequired => DefaultBaseUrl is null;
}

/// <summary>What a user entered for one bring-your-own endpoint.</summary>
/// <param name="Preset">A <see cref="ByoPreset.Id"/>.</param>
/// <param name="BaseUrl">The base URL, or null/empty for the preset's default.</param>
/// <param name="ApiKey">The API key, or null/empty for none.</param>
/// <param name="Headers">
/// Extra request headers (a gateway's own token, a routing header), sent by the gateway registration and by
/// <see cref="ByoPresets.ProbeAsync"/> alike, through the provider's <c>Headers</c> setting. The credential is not a
/// header: a header the provider reserves for the key is refused (<see cref="ByoPresets.Validate"/> says which).
/// </param>
/// <param name="ApiKeyPlacement">
/// Where and how <paramref name="ApiKey"/> is sent, for a gateway that wants something other than
/// <c>Authorization: Bearer &lt;key&gt;</c> — <c>CredentialPlacement.Authorization("Basic")</c>, a bare
/// <c>CredentialPlacement.Authorization(null)</c>, or <c>CredentialPlacement.InHeader("api-key")</c>. Null is the
/// provider's default (Bearer). Applies to the OpenAI-wire presets (OpenAI, Grok, Ollama, GPUStack, custom); the
/// Anthropic and Gemini presets send their vendor's own header and refuse a placement. Registration and
/// <see cref="ByoPresets.ProbeAsync"/> send the same form.
/// </param>
public sealed record ByoEndpoint(
    string Preset,
    string? BaseUrl = null,
    string? ApiKey = null,
    IReadOnlyDictionary<string, string>? Headers = null,
    CredentialPlacement? ApiKeyPlacement = null);

/// <summary>Why <see cref="ByoPresets.ProbeAsync"/> failed, for an application that words the failure itself.</summary>
public enum ByoProbeFailure
{
    /// <summary>The endpoint refused the credential: HTTP 401 or 403.</summary>
    Unauthorized = 1,

    /// <summary>The endpoint answered with another HTTP error (<see cref="ByoProbeResult.StatusCode"/> says which).</summary>
    HttpStatus = 2,

    /// <summary>No answer in time: the probe's timeout, or no connection within the provider's connect timeout.</summary>
    Timeout = 3,

    /// <summary>The host is up but nothing listens on the port: the connection was refused.</summary>
    Refused = 4,

    /// <summary>The host name does not resolve.</summary>
    HostNotFound = 5,

    /// <summary>The network or the host cannot be reached at all.</summary>
    Unreachable = 6,

    /// <summary>Any other transport failure: TLS, a reset connection, a malformed response.</summary>
    Transport = 7,

    /// <summary>What the user entered failed <see cref="ByoPresets.Validate"/>; nothing was contacted.</summary>
    Invalid = 8,

    /// <summary>
    /// <see cref="ByoPresets.ProbeChatAsync(ByoEndpoint, string, TimeSpan?, CancellationToken)"/> only: the endpoint answered the chat request with a client error that is not a
    /// credential refusal (a route that does not exist under that address, a method or a body it does not accept, a model
    /// it does not serve; HTTP 4xx except 401, 402, 403, 408 and 429). The model list may well have answered.
    /// </summary>
    ChatRefused = 9,
}

/// <summary>The outcome of <see cref="ByoPresets.ProbeAsync"/>.</summary>
/// <param name="Ok">The endpoint answered an authenticated model-list request.</param>
/// <param name="ModelIds">The ids of the models it listed, in the server's order (empty when not <see cref="Ok"/>).</param>
/// <param name="StatusCode">The HTTP status of a refusal, when the provider reported one (401 = bad key, 404 = wrong path).</param>
/// <param name="Error">
/// Why it failed, for a person, or null when <see cref="Ok"/>. It is the operating system's or the provider's text: it may be
/// localized and may repeat the address or the provider's details. Classify with <see cref="Failure"/>, not this.
/// </param>
public sealed record ByoProbeResult(bool Ok, IReadOnlyList<string> ModelIds, int? StatusCode, string? Error)
{
    /// <summary>How many models it listed (0 when not <see cref="Ok"/>).</summary>
    public int ModelCount => ModelIds.Count;

    /// <summary>Why it failed, as a kind an application can word in its own language; null when <see cref="Ok"/>.</summary>
    public ByoProbeFailure? Failure { get; init; }

    /// <summary>
    /// True when the endpoint answered and listed <paramref name="modelId"/> (ordinal comparison) - the check an
    /// application makes before sending a request to a model the server does not serve.
    /// </summary>
    public bool Lists(string modelId) => Ok && ModelIds.Contains(modelId, StringComparer.Ordinal);

    internal static ByoProbeResult Failed(ByoProbeFailure failure, int? statusCode, string error) =>
        new(false, [], statusCode, error) { Failure = failure };
}

/// <summary>
/// The catalogue of bring-your-own endpoint presets, with the three things an application needs for each: the rules
/// for what the user entered (<see cref="Validate"/>), the gateway registration (<see cref="AddIronHiveByo"/>), and a
/// connection check that really authenticates (<see cref="ProbeAsync"/> — one model-list call through the provider's
/// own model finder, frontier providers included).
/// </summary>
public static class ByoPresets
{
    /// <summary>Ollama's default address — the OpenAI-compatible provider's default.</summary>
    internal const string OllamaBaseUrl = "http://localhost:11434";

    /// <summary>GPUStack's default address — the GPUStack provider's default.</summary>
    internal const string GpuStackBaseUrl = "http://localhost:8080";

    /// <summary>OpenAI. Base URL optional (the SDK default), key required.</summary>
    public static ByoPreset OpenAI { get; } = new("openai", ProviderKind.Cloud, ByoWire.OpenAI, "https://api.openai.com/v1", ApiKeyRequired: true) { Catalog = "OpenAI" };

    /// <summary>Anthropic. Base URL optional (the SDK default), key required.</summary>
    public static ByoPreset Anthropic { get; } = new("anthropic", ProviderKind.Cloud, ByoWire.Anthropic, "https://api.anthropic.com", ApiKeyRequired: true) { Catalog = "Anthropic" };

    /// <summary>Google Gemini. Base URL optional (the SDK default), key required.</summary>
    public static ByoPreset Gemini { get; } = new("gemini", ProviderKind.Cloud, ByoWire.GoogleAI, "https://generativelanguage.googleapis.com", ApiKeyRequired: true) { Catalog = "Google" };

    /// <summary>xAI Grok, over its OpenAI-compatible API. Key required.</summary>
    public static ByoPreset Grok { get; } = new("grok", ProviderKind.Cloud, ByoWire.OpenAICompatible, "https://api.x.ai/v1", ApiKeyRequired: true) { Catalog = "xAI" };

    /// <summary>A local Ollama server. Key optional.</summary>
    public static ByoPreset Ollama { get; } = new("ollama", ProviderKind.Lan, ByoWire.OpenAICompatible, OllamaBaseUrl, ApiKeyRequired: false);

    /// <summary>A GPUStack server. Key optional.</summary>
    public static ByoPreset GpuStack { get; } = new("gpustack", ProviderKind.Lan, ByoWire.GpuStack, GpuStackBaseUrl, ApiKeyRequired: false);

    /// <summary>Any other OpenAI-compatible server (LM Studio, vLLM, llama.cpp server, a proxy). Base URL required, key optional.</summary>
    public static ByoPreset Custom { get; } = new("custom", ProviderKind.Lan, ByoWire.OpenAICompatible, DefaultBaseUrl: null, ApiKeyRequired: false);

    /// <summary>Every preset, in the order an application would usually list them.</summary>
    public static IReadOnlyList<ByoPreset> All { get; } = [OpenAI, Anthropic, Gemini, Grok, Ollama, GpuStack, Custom];

    /// <summary>The preset with <paramref name="id"/> (case-insensitive), or null when there is none.</summary>
    public static ByoPreset? Find(string? id) =>
        All.FirstOrDefault(p => string.Equals(p.Id, id?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Checks what the user entered, without contacting anything: a known preset, a base URL that is absolute
    /// <c>http</c>/<c>https</c> when given (and given when the preset has no default), a key when the preset needs one,
    /// and headers the provider accepts (no empty name, none of the names it reserves for the key).
    /// </summary>
    /// <returns>Why the endpoint cannot be used, or null when it can.</returns>
    public static string? Validate(ByoEndpoint endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (ValidateEntry(endpoint) is { } invalid)
        {
            return invalid;
        }

        if (endpoint.Headers is not { Count: > 0 })
        {
            return null;
        }

        // The header rules are the provider's (IronHive refuses the names that carry its credential, which differ per
        // provider); building the client applies them without sending anything.
        try
        {
            using var finder = CreateModelFinder(endpoint, Find(endpoint.Preset)!);
            return null;
        }
        catch (ArgumentException refused)
        {
            return refused.Message;
        }
    }

    private static string? ValidateEntry(ByoEndpoint endpoint)
    {

        if (Find(endpoint.Preset) is not { } preset)
        {
            return $"Unknown preset '{endpoint.Preset}'. Known presets: {string.Join(", ", All.Select(p => p.Id))}.";
        }

        if (string.IsNullOrWhiteSpace(endpoint.BaseUrl))
        {
            if (preset.BaseUrlRequired)
            {
                return $"The '{preset.Id}' preset needs a base URL.";
            }
        }
        else if (!Uri.TryCreate(endpoint.BaseUrl.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return $"The base URL '{endpoint.BaseUrl}' is not an absolute http or https URL.";
        }

        if (preset.ApiKeyRequired && string.IsNullOrWhiteSpace(endpoint.ApiKey))
        {
            return $"The '{preset.Id}' preset needs an API key.";
        }

        if (endpoint.ApiKeyPlacement is not null && preset.Wire is ByoWire.Anthropic or ByoWire.GoogleAI)
        {
            return $"The '{preset.Id}' preset sends its key in its vendor's own header; an API key placement applies to the OpenAI-wire presets only.";
        }

        return null;
    }

    /// <summary>
    /// Registers <paramref name="endpoint"/> as a gateway candidate through the provider its preset names, with the
    /// preset's <see cref="ByoPreset.Kind"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The endpoint fails <see cref="Validate"/>.</exception>
    public static IronProwBuilder AddIronHiveByo(this IronProwBuilder builder, string id, int priority, string modelId, ByoEndpoint endpoint)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddIronHiveRegistration(Registration(id, priority, modelId, endpoint));
    }

    /// <summary>
    /// The registration <see cref="AddIronHiveByo"/> adds for <paramref name="endpoint"/>, for a caller that learns the
    /// endpoint after start: a tenant resolver (<see cref="IronProwBuilder.AddTenantResolver"/>) returns it among the
    /// registrations of the workspace whose key the user entered in a settings screen. The client is the one
    /// <see cref="AddIronHiveByo"/> and <see cref="ProbeChatAsync(ByoEndpoint, string, TimeSpan?, CancellationToken)"/>
    /// use, with the key, address and headers the user entered.
    /// </summary>
    /// <remarks>
    /// The registration builds its client on first use and keeps it, so return the same registration for as long as the
    /// entered endpoint stays the same and a new one when the user changes it. Register the failure reader once with
    /// <see cref="IronHiveProviderExtensions.AddIronHiveFailureReader"/>.
    /// </remarks>
    /// <exception cref="ArgumentException">The endpoint fails <see cref="Validate"/>.</exception>
    public static ProviderRegistration Registration(string id, int priority, string modelId, ByoEndpoint endpoint)
    {
        var preset = Require(endpoint);
        var entered = Entered.Of(endpoint);

        return preset.Wire switch
        {
            ByoWire.OpenAI => IronHiveRegistrations.OpenAI(id, priority, modelId, c => ConfigureOpenAI(c, entered)),
            ByoWire.Anthropic => IronHiveRegistrations.Anthropic(id, priority, modelId, c => ConfigureAnthropic(c, entered)),
            ByoWire.GoogleAI => IronHiveRegistrations.GoogleAI(id, priority, modelId, c => ConfigureGoogleAI(c, entered)),
            ByoWire.GpuStack => IronHiveRegistrations.GpuStack(id, priority, modelId, c => ConfigureGpuStack(c, entered)),
            _ => CompatibleRegistration(preset, id, priority, modelId, entered),
        };
    }

    /// <summary>
    /// Checks the endpoint for real: one model-list request through the provider's own model finder, authenticated
    /// with the key and carrying the endpoint's headers. A wrong key, a wrong address or a server that is down all come
    /// back as not <see cref="ByoProbeResult.Ok"/>, with the HTTP status when the provider reported one; a reachable
    /// endpoint comes back with the ids it lists (<see cref="ByoProbeResult.Lists"/>). An endpoint that fails
    /// <see cref="Validate"/> is not contacted.
    /// </summary>
    /// <remarks>
    /// One request, not the SDK's retry loop: a connection check answers what the endpoint does now, and retrying an
    /// unreachable host only multiplies the wait (four attempts and their backoff, then a message about the retries
    /// instead of the cause). <see cref="ByoProbeResult.Error"/> names the cause - the provider's refusal with its
    /// message, the connection failure, or the timeout.
    /// </remarks>
    /// <param name="endpoint">What the user entered.</param>
    /// <param name="timeout">How long to wait for the answer. Default: 10 seconds.</param>
    /// <param name="cancellationToken">Cancels the check; cancellation is thrown, not reported as a failure.</param>
    public static async Task<ByoProbeResult> ProbeAsync(ByoEndpoint endpoint, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (Validate(endpoint) is { } invalid)
        {
            return ByoProbeResult.Failed(ByoProbeFailure.Invalid, null, invalid);
        }

        var budget = timeout ?? TimeSpan.FromSeconds(10);
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(budget);
        try
        {
            using var finder = CreateModelFinder(endpoint, Find(endpoint.Preset)!, probe: true);
            var models = await finder.ListModelsAsync(timeoutSource.Token).ConfigureAwait(false);
            return new ByoProbeResult(true, [.. models.Select(m => m.ModelId)], null, null);
        }
        catch (Exception) when (timeoutSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return ByoProbeResult.Failed(ByoProbeFailure.Timeout, null, $"No answer within {budget.TotalSeconds:0.#} s.");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            var status = StatusOf(ex);
            return ByoProbeResult.Failed(FailureOf(ex, status), status, ErrorOf(ex));
        }
    }

    /// <summary>
    /// Checks the route the product will really use: one minimal chat completion on <paramref name="modelId"/>, sent through
    /// the same client <see cref="AddIronHiveByo"/> would register, with the key and headers the user entered.
    /// <see cref="ProbeAsync"/> answers "is something there, and does it accept this key"; this answers "does it accept a chat
    /// for this model", which is what a person means by "connected". A gateway that serves its model list at the address
    /// the user typed but takes chat only under another prefix passes <see cref="ProbeAsync"/> and fails here as
    /// <see cref="ByoProbeFailure.ChatRefused"/>.
    /// </summary>
    /// <remarks>
    /// Opt-in because it costs a request that generates: the prompt is one word and the answer is capped at
    /// <see cref="ChatProbeMaxOutputTokens"/> tokens, which a hosted model bills as a few tokens. One request, no SDK
    /// retries, like <see cref="ProbeAsync"/> - with one exception: a refusal that may be about the cap itself (HTTP 400 or
    /// 422, the statuses a provider uses for a body it rejects; a model that must think before it answers is refused under a
    /// small cap) is asked once more under <see cref="ChatProbeRetryMaxOutputTokens"/> tokens, and the retry's outcome is the
    /// result - so <see cref="ByoProbeResult.Ok"/> always means a completion really happened, and a model that answers is
    /// never reported as refused only because it could not do so in sixteen tokens. A route or model refusal (404, 405) is
    /// reported at once. The result reuses <see cref="ByoProbeResult"/>: <see cref="ByoProbeResult.Ok"/> means
    /// the chat was accepted (<see cref="ByoProbeResult.ModelIds"/> is empty - call <see cref="ProbeAsync"/> for the list),
    /// <see cref="ByoProbeResult.Error"/> is the provider's sentence as for <see cref="ProbeAsync"/> (it can name the address
    /// to use; it is the provider's text, so an application decides whether to show it).
    /// </remarks>
    /// <param name="endpoint">What the user entered.</param>
    /// <param name="modelId">The model the product will chat with.</param>
    /// <param name="timeout">How long to wait for the answer. Default: 30 seconds (a local model may load first).</param>
    /// <param name="cancellationToken">Cancels the check; cancellation is thrown, not reported as a failure.</param>
    public static Task<ByoProbeResult> ProbeChatAsync(ByoEndpoint endpoint, string modelId, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        ProbeChatAsync(endpoint, modelId, ChatProbeMaxOutputTokens, timeout, cancellationToken);

    /// <summary>
    /// <see cref="ProbeChatAsync(ByoEndpoint, string, TimeSpan?, CancellationToken)"/> with the cap of the first request chosen by the
    /// caller - for a model known to need more (or a provider known to refuse the default) so that the first request is the
    /// only one. The retry rule is unchanged; it is skipped when the first request already asks for
    /// <see cref="ChatProbeRetryMaxOutputTokens"/> or more.
    /// </summary>
    /// <param name="endpoint">What the user entered.</param>
    /// <param name="modelId">The model the product will chat with.</param>
    /// <param name="maxOutputTokens">The cap on the answer of the first request; at least 1.</param>
    /// <param name="timeout">How long to wait for the answer (both requests together). Default: 30 seconds.</param>
    /// <param name="cancellationToken">Cancels the check; cancellation is thrown, not reported as a failure.</param>
    public static async Task<ByoProbeResult> ProbeChatAsync(ByoEndpoint endpoint, string modelId, int maxOutputTokens, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxOutputTokens, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        if (Validate(endpoint) is { } invalid)
        {
            return ByoProbeResult.Failed(ByoProbeFailure.Invalid, null, invalid);
        }

        var budget = timeout ?? TimeSpan.FromSeconds(30);
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(budget);
        try
        {
            using var client = CreateProbeChatClient(endpoint, Find(endpoint.Preset)!, modelId.Trim());
            try
            {
                await AskAsync(client, maxOutputTokens, timeoutSource.Token).ConfigureAwait(false);
            }
            catch (Exception first) when (maxOutputTokens < ChatProbeRetryMaxOutputTokens
                && !timeoutSource.IsCancellationRequested
                && StatusOf(first) is 400 or 422)
            {
                // A refusal of the body may be the cap: ask again under a cap a model that thinks first can answer in. The
                // retry decides - if it answers, the chat works; if it is refused too, that refusal is what is reported.
                await AskAsync(client, ChatProbeRetryMaxOutputTokens, timeoutSource.Token).ConfigureAwait(false);
            }

            return new ByoProbeResult(true, [], null, null);
        }
        catch (Exception) when (timeoutSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return ByoProbeResult.Failed(ByoProbeFailure.Timeout, null, $"No answer within {budget.TotalSeconds:0.#} s.");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            var status = StatusOf(ex);
            return ByoProbeResult.Failed(ChatFailureOf(ex, status), status, ErrorOf(ex));
        }
    }

    /// <summary>The cap on the answer <see cref="ProbeChatAsync(ByoEndpoint, string, TimeSpan?, CancellationToken)"/> asks for first.</summary>
    public const int ChatProbeMaxOutputTokens = 16;

    /// <summary>
    /// The cap of the one retry after a refusal that may be about the cap (HTTP 400 or 422). Above the smallest thinking budget
    /// a provider accepts (1024), so a model that must think before it answers can; billed only for the tokens generated.
    /// </summary>
    public const int ChatProbeRetryMaxOutputTokens = 2048;

    private static Task<Microsoft.Extensions.AI.ChatResponse> AskAsync(global::IronHive.Extensions.AI.ChatClientAdapter client, int maxOutputTokens, CancellationToken cancellationToken) =>
        client.GetResponseAsync(
            [new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, "ping")],
            new Microsoft.Extensions.AI.ChatOptions { MaxOutputTokens = maxOutputTokens },
            cancellationToken);

    // A refusal of the chat itself: a client error that is not about the credential (401/403), the clock (408) or the
    // rate (429). The same transport and credential classification as the model-list probe otherwise.
    internal static ByoProbeFailure ChatFailureOf(Exception exception, int? status) =>
        status is >= 400 and < 500 and not (401 or 402 or 403 or 408 or 429)
            ? ByoProbeFailure.ChatRefused
            : FailureOf(exception, status);

    // One chat request with the SDK's retries off, through the client the gateway registration would build.
    private static global::IronHive.Extensions.AI.ChatClientAdapter CreateProbeChatClient(ByoEndpoint endpoint, ByoPreset preset, string modelId)
    {
        var entered = Entered.Of(endpoint);
        global::IronHive.Abstractions.Messages.IMessageGenerator generator;
        switch (preset.Wire)
        {
            case ByoWire.OpenAI:
                var openAI = new OpenAIConfig { MaxRetries = 0 };
                ConfigureOpenAI(openAI, entered);
                generator = new global::IronHive.Providers.OpenAI.Compatible.ChatCompletion.ChatCompletionMessageGenerator(openAI);
                break;
            case ByoWire.Anthropic:
                var anthropic = new AnthropicConfig { MaxRetries = 0 };
                ConfigureAnthropic(anthropic, entered);
                generator = new AnthropicMessageGenerator(anthropic);
                break;
            case ByoWire.GoogleAI:
                var google = new GoogleAIConfig();
                ConfigureGoogleAI(google, entered, new Google.GenAI.Types.HttpRetryOptions { Attempts = 1 });
                generator = new GoogleAIMessageGenerator(google);
                break;
            case ByoWire.GpuStack:
                var gpuStack = new GpuStackConfig { MaxRetries = 0 };
                ConfigureGpuStack(gpuStack, entered);
                generator = new OpenAICompatibleMessageGenerator(gpuStack.ToOpenAICompatible());
                break;
            default:
                var compatible = CompatibleConfig(preset, entered);
                compatible.MaxRetries = 0;
                generator = new OpenAICompatibleMessageGenerator(compatible);
                break;
        }

        return new global::IronHive.Extensions.AI.ChatClientAdapter(generator, modelId, preset.Id);
    }

    // The kind is read from the exception chain, where every SDK keeps the transport's own exception: the status of a
    // refusal, the socket error of a failed connect, or the handler's connect timeout.
    internal static ByoProbeFailure FailureOf(Exception exception, int? status)
    {
        if (status is { } code)
        {
            return code is 401 or 403 ? ByoProbeFailure.Unauthorized : ByoProbeFailure.HttpStatus;
        }

        var canceled = false;
        for (var cause = exception; cause is not null; cause = cause.InnerException)
        {
            canceled |= cause is OperationCanceledException;
            switch (cause)
            {
                case System.Net.Sockets.SocketException socket:
                    return socket.SocketErrorCode switch
                    {
                        System.Net.Sockets.SocketError.ConnectionRefused => ByoProbeFailure.Refused,
                        System.Net.Sockets.SocketError.HostNotFound or System.Net.Sockets.SocketError.NoData
                            or System.Net.Sockets.SocketError.TryAgain => ByoProbeFailure.HostNotFound,
                        System.Net.Sockets.SocketError.HostUnreachable or System.Net.Sockets.SocketError.NetworkUnreachable
                            or System.Net.Sockets.SocketError.HostDown or System.Net.Sockets.SocketError.NetworkDown
                            => ByoProbeFailure.Unreachable,
                        System.Net.Sockets.SocketError.TimedOut => ByoProbeFailure.Timeout,
                        _ => ByoProbeFailure.Transport,
                    };
                case TimeoutException:
                    // SocketsHttpHandler's ConnectTimeout: "A connection could not be established within the configured ConnectTimeout."
                    return ByoProbeFailure.Timeout;
                case HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError }:
                    return ByoProbeFailure.HostNotFound;
            }
        }

        // A cancellation that is neither the caller's nor the probe's budget is a provider's own request timeout.
        return canceled ? ByoProbeFailure.Timeout : ByoProbeFailure.Transport;
    }

    // A refusal: every IronHive model finder raises ProviderHttpException, whose message is the provider's sentence (or the
    // body, when a proxy answers in plain text). Anything else (no connection, a connect timeout): the innermost exception
    // names the cause; the outer ones only wrap it.
    private static string ErrorOf(Exception exception)
    {
        if (StatusOf(exception) is not null)
        {
            return exception.Message;
        }

        var cause = exception;
        while (cause.InnerException is { } inner)
        {
            cause = inner;
        }

        return cause.Message;
    }

    internal static IModelFinder CreateModelFinder(ByoEndpoint endpoint) =>
        CreateModelFinder(endpoint, Require(endpoint));

    // probe: one request - the SDK's retries off (see ProbeAsync).
    private static IModelFinder CreateModelFinder(ByoEndpoint endpoint, ByoPreset preset, bool probe = false)
    {
        var entered = Entered.Of(endpoint);
        int? maxRetries = probe ? 0 : null;

        switch (preset.Wire)
        {
            case ByoWire.OpenAI:
                var openAI = new OpenAIConfig { MaxRetries = maxRetries };
                ConfigureOpenAI(openAI, entered);
                return new OpenAIModelFinder(openAI);
            case ByoWire.Anthropic:
                var anthropic = new AnthropicConfig { MaxRetries = maxRetries };
                ConfigureAnthropic(anthropic, entered);
                return new AnthropicModelFinder(anthropic);
            case ByoWire.GoogleAI:
                var google = new GoogleAIConfig();
                ConfigureGoogleAI(google, entered, probe ? new Google.GenAI.Types.HttpRetryOptions { Attempts = 1 } : null);
                return new GoogleAIModelFinder(google);
            case ByoWire.GpuStack:
                var gpuStack = new GpuStackConfig { MaxRetries = maxRetries };
                ConfigureGpuStack(gpuStack, entered);
                return new OpenAIModelFinder(gpuStack.ToOpenAICompatible().ToOpenAI());
            default:
                var compatible = CompatibleConfig(preset, entered);
                compatible.MaxRetries = maxRetries;
                return new OpenAIModelFinder(compatible.ToOpenAI());
        }
    }

    private static ByoPreset Require(ByoEndpoint endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (Validate(endpoint) is { } invalid)
        {
            throw new ArgumentException(invalid, nameof(endpoint));
        }

        return Find(endpoint.Preset)!;
    }

    /// <summary>What the user entered, normalized: blank becomes null (the provider's own default, not a restatement of it).</summary>
    private sealed record Entered(string? BaseUrl, string? ApiKey, Dictionary<string, string>? Headers, CredentialPlacement Placement)
    {
        public static Entered Of(ByoEndpoint endpoint) => new(
            string.IsNullOrWhiteSpace(endpoint.BaseUrl) ? null : endpoint.BaseUrl.Trim(),
            string.IsNullOrWhiteSpace(endpoint.ApiKey) ? null : endpoint.ApiKey.Trim(),
            endpoint.Headers is { Count: > 0 } headers ? new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase) : null,
            endpoint.ApiKeyPlacement ?? CredentialPlacement.Bearer);
    }

    private static void ConfigureOpenAI(OpenAIConfig config, Entered entered)
    {
        if (entered.BaseUrl is not null) config.BaseUrl = entered.BaseUrl;
        config.ApiKey = entered.ApiKey ?? string.Empty;
        config.Headers = entered.Headers;
        config.ApiKeyPlacement = entered.Placement;
    }

    private static void ConfigureAnthropic(AnthropicConfig config, Entered entered)
    {
        if (entered.BaseUrl is not null) config.BaseUrl = entered.BaseUrl;
        config.ApiKey = entered.ApiKey;
        config.Headers = entered.Headers;
    }

    private static void ConfigureGoogleAI(GoogleAIConfig config, Entered entered, Google.GenAI.Types.HttpRetryOptions? retry = null)
    {
        if (entered.BaseUrl is not null || retry is not null)
        {
            config.HttpOptions = new Google.GenAI.Types.HttpOptions { BaseUrl = entered.BaseUrl, RetryOptions = retry };
        }

        config.ApiKey = entered.ApiKey;
        config.Headers = entered.Headers;
    }

    private static void ConfigureGpuStack(GpuStackConfig config, Entered entered)
    {
        if (entered.BaseUrl is not null) config.BaseUrl = entered.BaseUrl;
        config.ApiKey = entered.ApiKey;
        config.Headers = entered.Headers;
        config.ApiKeyPlacement = entered.Placement;
    }

    private static OpenAICompatibleConfig CompatibleConfig(ByoPreset preset, Entered entered) => new()
    {
        // Grok's default carries its own /v1; the compatible provider appends /v1 idempotently, so either form works.
        BaseUrl = entered.BaseUrl ?? preset.DefaultBaseUrl,
        ApiKey = entered.ApiKey,
        Headers = entered.Headers,
        ApiKeyPlacement = entered.Placement,
    };

    private static ProviderRegistration CompatibleRegistration(
        ByoPreset preset, string id, int priority, string modelId, Entered entered)
    {
        if (preset.Kind == ProviderKind.Lan)
        {
            return IronHiveRegistrations.OpenAICompatible(id, priority, modelId, c =>
            {
                c.BaseUrl = entered.BaseUrl ?? preset.DefaultBaseUrl;
                c.ApiKey = entered.ApiKey;
                c.Headers = entered.Headers;
                c.ApiKeyPlacement = entered.Placement;
            });
        }

        // A frontier service over the OpenAI-compatible surface (Grok): same client, placed as a frontier candidate.
        return new ProviderRegistration(id, preset.Kind, priority, _ =>
        {
            var generator = new OpenAICompatibleMessageGenerator(CompatibleConfig(preset, entered));
            return new global::IronHive.Extensions.AI.ChatClientAdapter(generator, modelId, preset.Id);
        }) { Catalog = preset.Catalog };
    }

    // A status lets the app tell a bad key (401/403) from a wrong address (404). Every IronHive model finder reports a
    // refusal as ProviderHttpException, an HttpRequestException carrying the status.
    private static int? StatusOf(Exception exception) => exception switch
    {
        HttpRequestException { StatusCode: { } status } => (int)status,
        // A rate limit or an overload is a ProviderResponseException (not an HTTP exception): its equivalent status is the signal.
        global::IronHive.Abstractions.Exceptions.ProviderResponseException { EquivalentStatusCode: { } equivalent } => (int)equivalent,
        global::IronHive.Abstractions.Exceptions.RateLimitException => 429,
        global::IronHive.Abstractions.Exceptions.BillingException => 402,
        _ when exception.InnerException is { } inner => StatusOf(inner),
        _ => null,
    };
}
