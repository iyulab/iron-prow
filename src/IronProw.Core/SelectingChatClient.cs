using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace IronProw.Core;

/// <summary>
/// The guarded gateway client. Selects a provider in priority order, wrapping each attempt with
/// guard + resilience, and degrades to the next provider on fallback-eligible failures. Remembers
/// provider health across calls: a provider that failed <see cref="ResilienceOptions.FailureThreshold"/>
/// times in a row is demoted behind the healthy ones for <see cref="ResilienceOptions.Cooldown"/>
/// (reported as <see cref="ProwTransitionKind.Skipped"/>), so a dead provider does not cost every call
/// its retry budget. Health memory is per gateway instance and only applies when fallback is enabled —
/// with fallback disabled the gateway never routes around a provider, not even a cooling one.
/// </summary>
public sealed class SelectingChatClient : IChatClient
{
    private readonly IServiceProvider services;
    private readonly IProviderRegistry registry;
    private readonly IProviderSelector selector;
    private readonly IGuard guard;
    private readonly IErrorClassifier classifier;
    private readonly IronProwOptions _options;
    private readonly ProviderHealthTracker _health;
    private readonly IReadOnlyList<IHttpFailureReader> _failureReaders;
    private readonly IModelAliasResolver[] _aliasResolvers;

    /// <summary>Creates a gateway that owns its own provider health memory.</summary>
    public SelectingChatClient(
        IServiceProvider services,
        IProviderRegistry registry,
        IProviderSelector selector,
        IGuard guard,
        IErrorClassifier classifier,
        IronProwOptions options,
        TimeProvider? timeProvider = null)
        : this(services, registry, selector, guard, classifier, options,
               new ProviderHealthTracker(Require(options).Resilience, timeProvider ?? TimeProvider.System))
    { }

    /// <summary>
    /// Creates a gateway over a shared health memory — the per-tenant factory hands every gateway it
    /// builds for a tenant the same tracker, so what one scope learned about a provider survives the scope.
    /// </summary>
    internal SelectingChatClient(
        IServiceProvider services,
        IProviderRegistry registry,
        IProviderSelector selector,
        IGuard guard,
        IErrorClassifier classifier,
        IronProwOptions options,
        ProviderHealthTracker health)
    {
        this.services = services;
        this.registry = registry;
        this.selector = selector;
        this.guard = guard;
        this.classifier = classifier;
        _options = Require(options);
        _health = health ?? throw new ArgumentNullException(nameof(health));
        // The readers AddIronProw (and provider adapters) registered; a hand-built gateway gets the built-in one.
        var readers = (services?.GetService(typeof(IEnumerable<IHttpFailureReader>)) as IEnumerable<IHttpFailureReader>)?.ToArray();
        _failureReaders = readers is { Length: > 0 } ? readers : HttpFailureReaders.BuiltIn;
        // The resolvers an adapter registered; none means a name that looks like a tier request is an ordinary model name.
        _aliasResolvers = (services?.GetService(typeof(IEnumerable<IModelAliasResolver>)) as IEnumerable<IModelAliasResolver>)?.ToArray() ?? [];
    }

    private static IronProwOptions Require(IronProwOptions options)
        => options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var list = messages as IReadOnlyList<ChatMessage> ?? messages.ToList();
        var selected = selector.Order(new ChatSelectionContext(list, options, registry.GetOrdered()));
        var target = selected.Count > 0 ? selected[0].Id : null;
        var order = Arrange(selected);
        if (order.Count == 0)
            throw new InvalidOperationException("No inference providers are registered.");
        var plan = Plan(order, target, options);

        Exception? last = null;
        for (var i = 0; i < plan.Count; i++)
        {
            var (reg, attemptOptions) = plan[i];
            var attemptClient = BuildAttempt(reg, i, plan.Count, attemptOptions?.ModelId);
            try
            {
                var response = await attemptClient.GetResponseAsync(list, attemptOptions, cancellationToken).ConfigureAwait(false);
                _health.RecordSuccess(reg.Id);
                return response;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                var verdict = classifier.Classify(ex);
                if (verdict == ErrorClassification.Terminal)
                    throw;
                // Fallback disabled: never switch providers (a transient Retryable failure that exhausted
                // per-provider retries must not silently route to a different provider/ProviderKind).
                if (!_options.EnableFallback)
                    throw;
                _health.RecordFailure(reg.Id);
                last = ex; // try next candidate
                ReportLeaving(reg, i, plan.Count, verdict, ex, attemptOptions?.ModelId);
            }
        }
        throw last ?? new InvalidOperationException("All providers failed.");
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var list = messages as IReadOnlyList<ChatMessage> ?? messages.ToList();
        var selected = selector.Order(new ChatSelectionContext(list, options, registry.GetOrdered()));
        var target = selected.Count > 0 ? selected[0].Id : null;
        var order = Arrange(selected);
        if (order.Count == 0)
            throw new InvalidOperationException("No inference providers are registered.");
        var plan = Plan(order, target, options);

        // Mirror the non-streaming path: try providers in priority order, degrading on non-terminal failures.
        // The resilience window is "no ChatResponseUpdate yielded yet" — once a chunk is emitted, switching
        // providers would double-emit, so any later failure propagates. (Per-provider retry lives inside the
        // ResilienceChatClient the attempt is wrapped in, using the same before-first-chunk rule.)
        Exception? last = null;
        for (var i = 0; i < plan.Count; i++)
        {
            var (reg, attemptOptions) = plan[i];
            var attemptClient = BuildAttempt(reg, i, plan.Count, attemptOptions?.ModelId);
            await using var enumerator = attemptClient.GetStreamingResponseAsync(list, attemptOptions, cancellationToken)
                .GetAsyncEnumerator(cancellationToken);
            var yielded = false;
            while (true)
            {
                ChatResponseUpdate? update;
                bool hasNext;
                try
                {
                    hasNext = await enumerator.MoveNextAsync().ConfigureAwait(false);
                    update = hasNext ? enumerator.Current : null;
                }
                catch (Exception ex) when (!yielded && (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
                {
                    var verdict = classifier.Classify(ex);
                    if (verdict == ErrorClassification.Terminal)
                        throw;
                    // Fallback disabled: never switch providers (a transient Retryable failure that exhausted
                    // per-provider retries must not silently route to a different provider/ProviderKind).
                    if (!_options.EnableFallback)
                        throw;
                    _health.RecordFailure(reg.Id);
                    last = ex; // try next candidate
                    ReportLeaving(reg, i, plan.Count, verdict, ex, attemptOptions?.ModelId);
                    break; // dispose this enumerator, then advance to the next provider
                }
                if (!hasNext)
                {
                    _health.RecordSuccess(reg.Id);
                    yield break; // stream completed on this provider
                }
                if (!yielded)
                {
                    // The first chunk proves the provider answered; a later mid-stream failure propagates
                    // to the caller and is not a routing signal.
                    _health.RecordSuccess(reg.Id);
                }
                yielded = true;
                yield return update!;
            }
        }
        throw last ?? new InvalidOperationException("All providers failed.");
    }

    /// <summary>
    /// Demotes cooling providers behind the healthy ones (never removes them) and reports each demotion
    /// as <see cref="ProwTransitionKind.Skipped"/>. A no-op with health memory off or fallback disabled.
    /// </summary>
    private IReadOnlyList<ProviderRegistration> Arrange(IReadOnlyList<ProviderRegistration> order)
    {
        if (!_health.Enabled || !_options.EnableFallback || order.Count < 2)
            return order;

        List<(ProviderRegistration Reg, int Index)>? cooling = null;
        for (var i = 0; i < order.Count; i++)
        {
            if (_health.IsCoolingDown(order[i].Id))
                (cooling ??= []).Add((order[i], i));
        }
        if (cooling is null)
            return order;

        var arranged = new List<ProviderRegistration>(order.Count);
        foreach (var reg in order)
        {
            if (!_health.IsCoolingDown(reg.Id))
                arranged.Add(reg);
        }
        foreach (var (reg, index) in cooling)
        {
            Report(new ProwTransition(ProwTransitionKind.Skipped, reg.Id, index, order.Count, ErrorClassification.FallbackEligible, null));
            arranged.Add(reg);
        }
        return arranged;
    }

    /// <summary>
    /// The candidates to try, each with the options it is sent. A request that names a tier (<c>tier:balanced</c>) is
    /// resolved for every candidate by the registered <see cref="IModelAliasResolver"/>s; a candidate none of them has a model
    /// for is passed over (reported as <see cref="ProwTransitionKind.Skipped"/>), and when none is left the request fails
    /// here, before any call. Any other request is planned as before (<see cref="OptionsFor"/>).
    /// </summary>
    private List<(ProviderRegistration Reg, ChatOptions? Options)> Plan(
        IReadOnlyList<ProviderRegistration> order, string? target, ChatOptions? options)
    {
        var plan = new List<(ProviderRegistration, ChatOptions?)>(order.Count);

        if (_aliasResolvers.Length > 0 && options?.ModelId is { } requested && ModelAliases.TryParseTier(requested, out var alias))
        {
            for (var i = 0; i < order.Count; i++)
            {
                var reg = order[i];
                var model = ResolveAlias(reg, alias);
                if (model is null)
                {
                    Report(new ProwTransition(ProwTransitionKind.Skipped, reg.Id, i, order.Count, ErrorClassification.FallbackEligible, null)
                    {
                        Reason = ProwFailureReason.AliasNotServed,
                    });
                    continue;
                }

                var resolved = options.Clone();
                resolved.ModelId = model;
                plan.Add((reg, resolved));
            }

            if (plan.Count == 0)
                throw new InvalidOperationException($"No registered provider serves '{requested}': no model alias resolver has a model for it.");
            return plan;
        }

        foreach (var reg in order)
            plan.Add((reg, OptionsFor(reg, target, options)));
        return plan;
    }

    private string? ResolveAlias(ProviderRegistration reg, string alias)
    {
        foreach (var resolver in _aliasResolvers)
        {
            if (resolver.Resolve(reg, alias) is { Length: > 0 } model)
                return model;
        }
        return null;
    }

    /// <summary>
    /// The options one attempt is sent with: the request's own for the candidate it was meant for (the first in the
    /// selector's order); for any other candidate, the same options without <see cref="ChatOptions.ModelId"/> unless
    /// the candidate serves that name or <see cref="IronProwOptions.FallbackKeepsModelId"/> is set.
    /// </summary>
    private ChatOptions? OptionsFor(ProviderRegistration reg, string? target, ChatOptions? options)
    {
        if (options?.ModelId is not { } model
            || _options.FallbackKeepsModelId
            || string.Equals(reg.Id, target, StringComparison.Ordinal)
            || reg.ServedModels?.Contains(model, StringComparer.Ordinal) == true)
        {
            return options;
        }

        var rebound = options.Clone();
        rebound.ModelId = null;
        return rebound;
    }

    private ResilienceChatClient BuildAttempt(ProviderRegistration reg, int index, int total, string? modelId)
    {
        var raw = reg.ClientFactory(services);
        var guarded = new GuardedChatClient(raw, guard, _options.GuardStreamingOutput);
        // Only allocate a retry reporter when a consumer is listening — keeps the no-hook path allocation-free.
        Action<int, Exception>? onRetry = _options.OnTransition is null
            ? null
            : (attempt, ex) => Report(new ProwTransition(
                ProwTransitionKind.Retry, reg.Id, index, total, ErrorClassification.Retryable, ex, attempt)
            {
                ModelId = modelId,
                Reason = ReasonOf(ex),
            });
        return new ResilienceChatClient(guarded, classifier, _options.Resilience, onRetry, _failureReaders);
    }

    private void ReportLeaving(ProviderRegistration reg, int index, int total, ErrorClassification verdict, Exception ex, string? modelId)
    {
        if (_options.OnTransition is null)
            return;
        Report(new ProwTransition(
            index == total - 1 ? ProwTransitionKind.Exhausted : ProwTransitionKind.Fallback,
            reg.Id, index, total, verdict, ex)
        {
            ModelId = modelId,
            Reason = ReasonOf(ex),
        });
    }

    private static ProwFailureReason ReasonOf(Exception ex)
        => RequestRenderRefusal.Matches(ex) ? ProwFailureReason.RequestNotRenderable : ProwFailureReason.Unknown;

    private void Report(ProwTransition transition)
    {
        var callback = _options.OnTransition;
        if (callback is null)
            return;
        try
        {
            callback(transition);
        }
        catch
        {
            // Best-effort telemetry: a consumer reporting callback must never break inference.
        }
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null)
        => serviceType == typeof(IChatClient) ? this : null;

    /// <inheritdoc />
    public void Dispose() => GC.SuppressFinalize(this);
}
