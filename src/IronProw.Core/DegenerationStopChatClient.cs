using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace IronProw.Core;

/// <summary>How <see cref="DegenerationDetector"/> recognizes a generation stuck repeating itself.</summary>
public sealed class DegenerationOptions
{
    /// <summary>
    /// How many trailing characters of the output are inspected, and never fewer than <see cref="MinRepeatedLength"/>. A unit
    /// is found only when <see cref="MinRepeats"/> copies of it fit. Default 2400.
    /// </summary>
    public int Window { get; set; } = 2400;

    /// <summary>The longest repeating unit, in characters. Default 600, a long sentence.</summary>
    public int MaxPeriod { get; set; } = 600;

    /// <summary>The fewest back-to-back copies of a unit at the end of the output that count as degeneration. Default 4.</summary>
    public int MinRepeats { get; set; } = 4;

    /// <summary>
    /// The fewest characters all the copies together must have, so that a short unit has to repeat more often than a long
    /// one: the same cell four times in a table row is a table, the same word over 200 characters is a loop. Default 200;
    /// 0 leaves <see cref="MinRepeats"/> alone to decide.
    /// </summary>
    public int MinRepeatedLength { get; set; } = 200;
}

/// <summary>
/// Recognizes the repetition loop small models fall into ("concisely concisely concisely …"): the end of the output is
/// one unit, from a word to a long sentence, repeated back to back. A unit with no letter in it is never degeneration — Markdown structure and
/// punctuation runs (<c>----</c>, <c>| --- |</c>, <c>====</c>, <c>....</c>, <c>!!!!</c>) repeat legitimately.
/// Biased toward letting a good answer through: a miss costs tokens, a false stop costs the answer.
/// </summary>
public static class DegenerationDetector
{
    /// <summary>
    /// Returns the repeating unit when the end of <paramref name="text"/> is <see cref="DegenerationOptions.MinRepeats"/>
    /// or more back-to-back copies of a unit of at most <see cref="DegenerationOptions.MaxPeriod"/> characters that
    /// contains a letter, and the copies have <see cref="DegenerationOptions.MinRepeatedLength"/> characters or more;
    /// otherwise null. Only the last <see cref="DegenerationOptions.Window"/> characters are read.
    /// </summary>
    public static string? FindRepeatingUnit(ReadOnlySpan<char> text, DegenerationOptions? options = null)
    {
        options ??= Defaults;
        var repeats = Math.Max(2, options.MinRepeats);
        var window = Math.Max(options.Window, options.MinRepeatedLength);
        var tail = text.Length > window ? text[^window..] : text;
        if (tail.Length < repeats * 2)
            return null;

        var maxPeriod = Math.Min(options.MaxPeriod, tail.Length / repeats);
        for (var period = 1; period <= maxPeriod; period++)
        {
            // Whole copies, rounded up, so a unit of 60 characters needs four and one of two characters a hundred.
            var copies = Math.Max(repeats, (options.MinRepeatedLength + period - 1) / period);
            if (period * copies > tail.Length)
                continue;
            var span = tail[^(period * copies)..];
            var periodic = true;
            for (var i = period; i < span.Length; i++)
            {
                if (span[i] != span[i - period])
                {
                    periodic = false;
                    break;
                }
            }
            if (!periodic)
                continue;

            var unit = span[^period..];
            foreach (var c in unit)
            {
                if (char.IsLetter(c))
                    return unit.ToString();
            }
        }
        return null;
    }

    private static readonly DegenerationOptions Defaults = new();
}

/// <summary>
/// Stops a generation that has degenerated into repetition (see <see cref="DegenerationDetector"/>) instead of letting it
/// run to the token limit. Streaming: each update's text is checked against the output so far; on detection the inner
/// stream is abandoned (which cancels the generation) and one final update carries
/// <see cref="FinishReason"/> and the repeated unit under <see cref="RepeatedUnitKey"/> — the stop is a signal, never a
/// silent end. Text already yielded stays yielded. Non-streaming: the call is served through the inner client's stream so
/// it can stop early, and the aggregated response carries the same finish reason. Opt-in; wrap any client, the gateway
/// included: <c>gateway.WithDegenerationStop()</c> or <c>builder.Use(inner =&gt; new DegenerationStopChatClient(inner))</c>.
/// </summary>
public sealed class DegenerationStopChatClient(IChatClient inner, DegenerationOptions? options = null) : DelegatingChatClient(inner)
{
    /// <summary>The finish reason of a generation this client stopped.</summary>
    public static readonly ChatFinishReason FinishReason = new("degeneration");

    /// <summary>The <see cref="ChatResponseUpdate.AdditionalProperties"/> key holding the repeated unit.</summary>
    public const string RepeatedUnitKey = "ironprow.degeneration.unit";

    private readonly DegenerationOptions _options = options ?? new DegenerationOptions();

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => await GetStreamingResponseAsync(messages, options, cancellationToken)
            .ToChatResponseAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // The detector reads only this much of the end.
        var keep = Math.Max(Math.Max(_options.Window, _options.MinRepeatedLength), 1);
        var tail = new System.Text.StringBuilder();
        string? responseId = null;
        string? messageId = null;

        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken).ConfigureAwait(false))
        {
            responseId ??= update.ResponseId;
            messageId ??= update.MessageId;
            yield return update;

            var text = update.Text;
            if (string.IsNullOrEmpty(text))
                continue;
            tail.Append(text);
            if (tail.Length > keep)
                tail.Remove(0, tail.Length - keep);

            if (DegenerationDetector.FindRepeatingUnit(tail.ToString(), _options) is { } unit)
            {
                yield return new ChatResponseUpdate
                {
                    Role = ChatRole.Assistant,
                    ResponseId = responseId,
                    MessageId = messageId,
                    FinishReason = FinishReason,
                    AdditionalProperties = new AdditionalPropertiesDictionary { [RepeatedUnitKey] = unit }
                };
                yield break; // leaving the loop disposes the inner enumerator, which cancels the generation
            }
        }
    }
}

/// <summary>Extension methods for <see cref="DegenerationStopChatClient"/>.</summary>
public static class DegenerationStopChatClientExtensions
{
    /// <summary>Wraps <paramref name="client"/> so a generation that degenerates into repetition is stopped and reported.</summary>
    public static IChatClient WithDegenerationStop(this IChatClient client, Action<DegenerationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        var options = new DegenerationOptions();
        configure?.Invoke(options);
        return new DegenerationStopChatClient(client, options);
    }
}
