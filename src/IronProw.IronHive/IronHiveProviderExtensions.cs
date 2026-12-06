using IronHive.Providers.Anthropic;
using IronHive.Providers.GoogleAI;
using IronHive.Providers.OpenAI;
using IronHive.Providers.OpenAI.Compatible;
using IronHive.Providers.OpenAI.Compatible.GpuStack;
using IronProw.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IronProw.IronHive;

/// <summary>
/// Extension methods that register ironhive providers as iron-prow gateway candidates.
/// </summary>
/// <remarks>
/// Each <c>AddIronHive*</c> method adds the registration the matching <see cref="IronHiveRegistrations"/> factory
/// builds, and the failure reader (<see cref="AddIronHiveFailureReader"/>). A registration decided after start - a key
/// a tenant enters in a settings screen - is built with the factory and returned from a tenant resolver instead.
/// </remarks>
public static class IronHiveProviderExtensions
{
    /// <summary>
    /// Registers the reader that lets the gateway classify an ironhive provider's HTTP refusals. The
    /// <c>AddIronHive*</c> methods call it; call it yourself when every registration comes from
    /// <see cref="IronHiveRegistrations"/> through a tenant resolver. Calling it again is harmless.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public static IronProwBuilder AddIronHiveFailureReader(this IronProwBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHttpFailureReader, IronHiveHttpFailureReader>());
        return builder;
    }

    /// <summary>
    /// Registers an ironhive OpenAI provider as a <see cref="ProviderKind.Cloud"/> candidate.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority — higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="OpenAIConfig"/> (API key, base URL, etc.).</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public static IronProwBuilder AddIronHiveOpenAI(
        this IronProwBuilder builder,
        string id,
        int priority,
        string modelId,
        Action<OpenAIConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddIronHiveRegistration(IronHiveRegistrations.OpenAI(id, priority, modelId, configure));
    }

    /// <summary>
    /// Registers an ironhive Anthropic provider as a <see cref="ProviderKind.Cloud"/> candidate.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority — higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="AnthropicConfig"/> (API key, etc.).</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public static IronProwBuilder AddIronHiveAnthropic(
        this IronProwBuilder builder,
        string id,
        int priority,
        string modelId,
        Action<AnthropicConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddIronHiveRegistration(IronHiveRegistrations.Anthropic(id, priority, modelId, configure));
    }

    /// <summary>
    /// Registers an ironhive GoogleAI provider as a <see cref="ProviderKind.Cloud"/> candidate.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority — higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="GoogleAIConfig"/> (API key, HTTP options, etc.).</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public static IronProwBuilder AddIronHiveGoogleAI(
        this IronProwBuilder builder,
        string id,
        int priority,
        string modelId,
        Action<GoogleAIConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddIronHiveRegistration(IronHiveRegistrations.GoogleAI(id, priority, modelId, configure));
    }

    /// <summary>
    /// Registers an ironhive GPUStack provider (OpenAI-compatible, served over the LAN) as a
    /// <see cref="ProviderKind.Lan"/> candidate. GPUStack auth is key-optional, so a configured
    /// <see cref="GpuStackConfig.ApiKey"/> is supported but not required.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority — higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="GpuStackConfig"/> (base URL, optional API key, connect timeout).</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public static IronProwBuilder AddIronHiveGpuStack(
        this IronProwBuilder builder,
        string id,
        int priority,
        string modelId,
        Action<GpuStackConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddIronHiveRegistration(IronHiveRegistrations.GpuStack(id, priority, modelId, configure));
    }

    /// <summary>
    /// Registers an ironhive generic OpenAI-compatible provider (Ollama, LM Studio, vLLM, llama.cpp
    /// server, etc.) as a <see cref="ProviderKind.Lan"/> candidate. These endpoints expose the
    /// conventional <c>/v1</c> OpenAI API surface and treat the API key as optional, matching LAN
    /// services that accept unauthenticated requests. Defaults to Ollama's <c>http://localhost:11434</c>.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="id">Unique provider id for the gateway registry.</param>
    /// <param name="priority">Selection priority — higher wins.</param>
    /// <param name="modelId">Default model id forwarded to the chat client metadata.</param>
    /// <param name="configure">Action to configure <see cref="OpenAICompatibleConfig"/> (base URL, optional API key, path, connect timeout).</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public static IronProwBuilder AddIronHiveOpenAICompatible(
        this IronProwBuilder builder,
        string id,
        int priority,
        string modelId,
        Action<OpenAICompatibleConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddIronHiveRegistration(IronHiveRegistrations.OpenAICompatible(id, priority, modelId, configure));
    }

    /// <summary>Adds a registration built by <see cref="IronHiveRegistrations"/> (and the failure reader) to the builder.</summary>
    internal static IronProwBuilder AddIronHiveRegistration(this IronProwBuilder builder, ProviderRegistration registration) =>
        builder.AddIronHiveFailureReader()
            .AddProvider(registration.Id, registration.Kind, registration.Priority, registration.ClientFactory, registration.Catalog);
}
