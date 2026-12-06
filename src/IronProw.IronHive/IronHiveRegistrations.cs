using IronHive.Extensions.AI;
using IronHive.Providers.Anthropic;
using IronHive.Providers.GoogleAI;
using IronHive.Providers.OpenAI;
using IronHive.Providers.OpenAI.Compatible;
using IronHive.Providers.OpenAI.Compatible.GpuStack;
using IronProw.Core;
using Microsoft.Extensions.AI;

namespace IronProw.IronHive;

/// <summary>
/// Builds <see cref="ProviderRegistration"/> values for ironhive providers - the same registrations the
/// <c>AddIronHive*</c> builder extensions add at start-up, for a caller that decides its providers later: a tenant
/// resolver (<see cref="IronProwBuilder.AddTenantResolver"/>) answers each request with the registrations of that
/// workspace's own keys, which exist only after start.
/// </summary>
/// <remarks>
/// <para>
/// The builder extensions delegate to these factories, so a registration built here and one added through the builder
/// open the same client. The client is built on first use and kept by that registration: a resolver that returns a
/// fresh registration on every request builds a new client on every request - keep the registration (and so its
/// client) for as long as the key it was made from stays the same, and return a new one when the key changes.
/// </para>
/// <para>
/// Register the failure reader once on the builder with <see cref="IronHiveProviderExtensions.AddIronHiveFailureReader"/>:
/// the gateway reads a provider's refusals through it, and a registration built here does not add it.
/// </para>
/// </remarks>
public static class IronHiveRegistrations
{
    /// <summary>
    /// An ironhive OpenAI provider as a <see cref="ProviderKind.Cloud"/> candidate.
    /// </summary>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority - higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="OpenAIConfig"/> (API key, base URL, etc.), run when the client is first built.</param>
    public static ProviderRegistration OpenAI(string id, int priority, string modelId, Action<OpenAIConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        return new ProviderRegistration(id, ProviderKind.Cloud, priority, BuiltOnce(() =>
        {
            // Preserve the deployed wire protocol: this adapter has always spoken Chat Completions
            // (0.2.1 on ironhive 0.7.9; 0.2.2 pinned OpenAIApiSurface.ChatCompletions on 0.8.2).
            // ironhive >= 0.8.3 reverted the API-surface switch to dedicated generators per package -
            // OpenAIMessageGenerator is now Responses-only, and Chat Completions lives in
            // Compatible.ChatCompletion - so a naive rebuild against OpenAIMessageGenerator would
            // silently flip this gateway's wire protocol. A first-party Responses registration can be
            // added as a separate extension when a consumer demands it.
            var config = new OpenAIConfig();
            configure(config);
            var generator = new global::IronHive.Providers.OpenAI.Compatible.ChatCompletion.ChatCompletionMessageGenerator(config);
            return new ChatClientAdapter(generator, modelId, "openai");
        })) { Catalog = "OpenAI" };
    }

    /// <summary>
    /// An ironhive Anthropic provider as a <see cref="ProviderKind.Cloud"/> candidate.
    /// </summary>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority - higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="AnthropicConfig"/> (API key, etc.), run when the client is first built.</param>
    public static ProviderRegistration Anthropic(string id, int priority, string modelId, Action<AnthropicConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        return new ProviderRegistration(id, ProviderKind.Cloud, priority, BuiltOnce(() =>
        {
            var config = new AnthropicConfig();
            configure(config);
            var generator = new AnthropicMessageGenerator(config);
            return new ChatClientAdapter(generator, modelId, "anthropic");
        })) { Catalog = "Anthropic" };
    }

    /// <summary>
    /// An ironhive GoogleAI provider as a <see cref="ProviderKind.Cloud"/> candidate.
    /// </summary>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority - higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="GoogleAIConfig"/> (API key, HTTP options, etc.), run when the client is first built.</param>
    public static ProviderRegistration GoogleAI(string id, int priority, string modelId, Action<GoogleAIConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        return new ProviderRegistration(id, ProviderKind.Cloud, priority, BuiltOnce(() =>
        {
            var config = new GoogleAIConfig();
            configure(config);
            var generator = new GoogleAIMessageGenerator(config);
            return new ChatClientAdapter(generator, modelId, "googleai");
        })) { Catalog = "Google" };
    }

    /// <summary>
    /// An ironhive GPUStack provider (OpenAI-compatible, served over the LAN) as a <see cref="ProviderKind.Lan"/>
    /// candidate. GPUStack auth is key-optional, so a configured <see cref="GpuStackConfig.ApiKey"/> is supported but
    /// not required.
    /// </summary>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority - higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="GpuStackConfig"/> (base URL, optional API key, connect timeout), run when the client is first built.</param>
    public static ProviderRegistration GpuStack(string id, int priority, string modelId, Action<GpuStackConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        return new ProviderRegistration(id, ProviderKind.Lan, priority, BuiltOnce(() =>
        {
            var config = new GpuStackConfig();
            configure(config);
            // IronHive 0.23.0 folded GpuStackMessageGenerator into OpenAICompatibleMessageGenerator;
            // the GPUStack specifics (its API path, resolvers, connect timeout) travel in the
            // converted config.
            var generator = new OpenAICompatibleMessageGenerator(config.ToOpenAICompatible());
            return new ChatClientAdapter(generator, modelId, "gpustack");
        }));
    }

    /// <summary>
    /// An ironhive generic OpenAI-compatible provider (Ollama, LM Studio, vLLM, llama.cpp server, etc.) as a
    /// <see cref="ProviderKind.Lan"/> candidate. These endpoints expose the conventional <c>/v1</c> OpenAI API surface
    /// and treat the API key as optional, matching LAN services that accept unauthenticated requests. Defaults to
    /// Ollama's <c>http://localhost:11434</c>.
    /// </summary>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority - higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="OpenAICompatibleConfig"/> (base URL, optional API key, path, connect timeout), run when the client is first built.</param>
    public static ProviderRegistration OpenAICompatible(string id, int priority, string modelId, Action<OpenAICompatibleConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        return new ProviderRegistration(id, ProviderKind.Lan, priority, BuiltOnce(() =>
        {
            var config = new OpenAICompatibleConfig();
            configure(config);
            var generator = new OpenAICompatibleMessageGenerator(config);
            return new ChatClientAdapter(generator, modelId, "openai-compatible");
        }));
    }

    /// <summary>
    /// A registration's client factory that builds its provider client once and hands the same one to every attempt.
    /// The gateway asks the factory for a client on each attempt and never disposes it, so a factory that built a
    /// generator (and the <c>HttpClient</c> it owns) per call opened a new connection per call. Nothing is lost by
    /// reusing it: the API key is read from the config's <c>ApiKeyResolver</c> on every request, and the OpenAI-compatible
    /// and GPUStack generators re-read their <c>BaseUrlResolver</c> and <c>ApiKeyResolver</c> per request and swap their
    /// inner client when the answer changes. A failed build is not kept: the next attempt builds again.
    /// </summary>
    internal static Func<IServiceProvider, IChatClient> BuiltOnce(Func<IChatClient> build)
    {
        IChatClient? kept = null;
        var gate = new object();
        return _ =>
        {
            lock (gate)
            {
                return kept ??= build();
            }
        };
    }
}
