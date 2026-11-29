namespace IronProw.FluxGuard;

/// <summary>
/// Controls what <see cref="FluxGuardGuard"/> does with a FluxGuard result whose decision is <c>Flagged</c>.
/// </summary>
/// <remarks>
/// FluxGuard defines <c>Flagged</c> as «attention needed but passed»: the check found a match it decided to let through
/// and reports it. That is a different case from <c>NeedsEscalation</c> (the guard could not decide), which
/// <see cref="FluxGuardFailMode"/> governs. A definite <c>Blocked</c> result always blocks.
/// </remarks>
public enum FluxGuardFlaggedAction
{
    /// <summary>
    /// A flagged result passes, as FluxGuard decided (default). The verdict carries the first triggered guard's details as
    /// its <see cref="IronProw.Core.GuardVerdict.Reason"/>, so a caller or a decorator that wants to see what was flagged can read it.
    /// </summary>
    Allow,

    /// <summary>
    /// A flagged result blocks, using the first triggered guard's details as the reason. Choose this when matches such as
    /// phone numbers or e-mail addresses must never reach the model, whatever FluxGuard decided for them.
    /// </summary>
    Block
}
