namespace IronProw.FluxGuard;

/// <summary>
/// Controls which request messages <see cref="FluxGuardGuard"/> hands to FluxGuard when it judges the input.
/// </summary>
/// <remarks>
/// The guard cannot tell a system prompt the application wrote from one that carries text it did not write (retrieved
/// documents, tool output, user-supplied text are often placed there), so every message is judged unless the application
/// says its system messages are its own.
/// </remarks>
public enum FluxGuardInputScope
{
    /// <summary>
    /// The text and the attached data of every request message is judged, whatever its role (default).
    /// </summary>
    AllMessages,

    /// <summary>
    /// Messages with the system role are not judged: neither their text nor their attached data reach FluxGuard. Choose this when
    /// the system prompt is written by the application alone — a long prompt that holds a schema, a code table or examples can
    /// look like an encoded payload to the input rules and block every request. Text that arrives from outside must not be placed
    /// in a system message when this is chosen, because nothing judges it.
    /// </summary>
    ExceptSystemMessages
}
