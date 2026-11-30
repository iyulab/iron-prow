namespace IronProw.Core;

/// <summary>
/// When a streaming response is handed to the consumer relative to the output guard's verdict.
/// </summary>
/// <remarks>
/// Non-streaming calls always judge the response before it is returned. A stream has no such point unless the gateway
/// makes one: the output is only known once it has ended, so the choice is between delivering while it arrives (and
/// judging at the end) and holding it back until it has been judged.
/// </remarks>
public enum GuardedStreamingOutput
{
    /// <summary>
    /// Chunks are yielded as the provider produces them and the aggregated output is judged when the stream ends. A blocked
    /// output raises <see cref="GuardException"/> after its chunks were delivered: the exception is the signal a streaming
    /// consumer acts on (discard or retract what it showed). Default; nothing waits for the guard.
    /// </summary>
    AfterDelivery,

    /// <summary>
    /// The whole output is collected and judged first; a blocked output raises <see cref="GuardException"/> before any chunk
    /// is yielded, and an allowed one is yielded afterwards. Nothing the guard blocks reaches the consumer, at the price of the
    /// first chunk arriving only when the provider has finished. Choose this when blocked content must never be shown.
    /// </summary>
    HoldUntilJudged
}
