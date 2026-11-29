namespace IronProw.FluxGuard;

/// <summary>
/// Controls how <see cref="FluxGuardGuard"/> resolves <em>uncertain</em> verdicts — FluxGuard results that are
/// <c>NeedsEscalation</c>, and input parts no extractor could read. A <c>Flagged</c> result is not uncertain (FluxGuard
/// passed it) and is governed by <see cref="FluxGuardFlaggedAction"/>.
/// A definite <c>Blocked</c> result always blocks regardless of this mode.
/// </summary>
public enum FluxGuardFailMode
{
    /// <summary>
    /// Uncertain verdicts block (safe default). An unresolved escalation must not pass through a
    /// safe-inference gateway.
    /// </summary>
    Closed,

    /// <summary>
    /// Uncertain verdicts pass through (opt-in). For consumers that prefer availability over strict
    /// gating and resolve escalations out of band.
    /// </summary>
    Open
}
