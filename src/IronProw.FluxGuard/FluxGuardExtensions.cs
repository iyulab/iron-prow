using FluxGuard.Presets;
using IronProw.Core;

namespace IronProw.FluxGuard;

/// <summary>Extension methods to register FluxGuard as the iron-prow guardrail.</summary>
public static class FluxGuardExtensions
{
    /// <summary>
    /// Registers a <see cref="FluxGuardGuard"/> backed by the supplied <paramref name="guard"/> instance.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="guard">The underlying FluxGuard instance.</param>
    /// <param name="failMode">
    /// How uncertain verdicts (NeedsEscalation, unreadable input parts) are resolved. Defaults to
    /// <see cref="FluxGuardFailMode.Closed"/> (the safe default).
    /// </param>
    /// <param name="flaggedAction">
    /// What a <c>Flagged</c> result (passed by FluxGuard and reported) does. Defaults to
    /// <see cref="FluxGuardFlaggedAction.Allow"/>; <see cref="FluxGuardFlaggedAction.Block"/> keeps the stricter gate.
    /// </param>
    /// <param name="inputScope">
    /// Which request messages are judged as the input. Defaults to <see cref="FluxGuardInputScope.AllMessages"/>;
    /// <see cref="FluxGuardInputScope.ExceptSystemMessages"/> leaves out the system role.
    /// </param>
    public static IronProwBuilder UseFluxGuard(
        this IronProwBuilder builder,
        global::FluxGuard.IFluxGuard guard,
        FluxGuardFailMode failMode = FluxGuardFailMode.Closed,
        FluxGuardFlaggedAction flaggedAction = FluxGuardFlaggedAction.Allow,
        FluxGuardInputScope inputScope = FluxGuardInputScope.AllMessages)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(guard);
        return builder.UseGuard(_ => new FluxGuardGuard(guard, failMode, flaggedAction, inputScope));
    }

    /// <summary>
    /// Registers a <see cref="FluxGuardGuard"/> built with the Standard preset (L1 regex guards, offline).
    /// The optional <paramref name="configure"/> action can add or override settings after the preset is applied.
    /// </summary>
    /// <param name="builder">The iron-prow builder.</param>
    /// <param name="configure">Optional action to add or override settings after the preset is applied.</param>
    /// <param name="failMode">
    /// How uncertain verdicts (NeedsEscalation, unreadable input parts) are resolved. Defaults to
    /// <see cref="FluxGuardFailMode.Closed"/> (the safe default).
    /// </param>
    /// <param name="flaggedAction">
    /// What a <c>Flagged</c> result (passed by FluxGuard and reported) does. Defaults to
    /// <see cref="FluxGuardFlaggedAction.Allow"/>; <see cref="FluxGuardFlaggedAction.Block"/> keeps the stricter gate.
    /// </param>
    /// <param name="inputScope">
    /// Which request messages are judged as the input. Defaults to <see cref="FluxGuardInputScope.AllMessages"/>;
    /// <see cref="FluxGuardInputScope.ExceptSystemMessages"/> leaves out the system role.
    /// </param>
    public static IronProwBuilder UseFluxGuard(
        this IronProwBuilder builder,
        Action<global::FluxGuard.FluxGuardBuilder>? configure = null,
        FluxGuardFailMode failMode = FluxGuardFailMode.Closed,
        FluxGuardFlaggedAction flaggedAction = FluxGuardFlaggedAction.Allow,
        FluxGuardInputScope inputScope = FluxGuardInputScope.AllMessages)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var fluxGuardBuilder = global::FluxGuard.FluxGuardBuilder.Create().ApplyStandardPreset();
        configure?.Invoke(fluxGuardBuilder);
        var guard = fluxGuardBuilder.Build();
        return builder.UseGuard(_ => new FluxGuardGuard(guard, failMode, flaggedAction, inputScope));
    }
}
