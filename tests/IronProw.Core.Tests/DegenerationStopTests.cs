using System.Runtime.CompilerServices;
using AwesomeAssertions;
using Microsoft.Extensions.AI;
using Xunit;

namespace IronProw.Core.Tests;

/// <summary>
/// When the end of an output is a loop: a unit with a letter in it, at least four copies back to back, and 200 characters
/// of them. Ordinary text, tables whose cells repeat included, is never one.
/// </summary>
public class DegenerationStopTests
{
    [Theory]
    [InlineData("Here is the summary: concisely concisely concisely concisely")]
    [InlineData("So: the answer is that the answer is that the answer is that the answer is that ")]
    [InlineData("and the and the and the and the and the")]
    [InlineData("요약하면 결론은 결론은 결론은 결론은 ")]
    [InlineData("to to to to to")]
    public void Without_a_least_length_four_copies_are_degeneration(string text)
        => DegenerationDetector.FindRepeatingUnit(text, new() { MinRepeatedLength = 0 }).Should().NotBeNull();

    [Theory]
    [InlineData("to ")]
    [InlineData("concisely ")]
    [InlineData("결론은 ")]
    [InlineData("the answer is that ")]
    [InlineData("This sentence is longer than sixty characters, and the model says it over and over again. ")]
    public void A_unit_is_degeneration_once_its_copies_are_long_enough_together(string unit)
    {
        var needed = Math.Max(4, (int)Math.Ceiling(200.0 / unit.Length));
        string Output(int copies) => "Here is the summary: " + string.Concat(Enumerable.Repeat(unit, copies));

        DegenerationDetector.FindRepeatingUnit(Output(needed - 1)).Should().BeNull();
        DegenerationDetector.FindRepeatingUnit(Output(needed)).Should().NotBeNull();
    }

    [Fact]
    public void A_sentence_of_the_longest_unit_is_found_in_the_default_window()
    {
        var unit = string.Concat(Enumerable.Range(0, 200).Select(i => $"{i % 100:00} ")).Insert(5, "x")[..600];
        DegenerationDetector.FindRepeatingUnit(string.Concat(Enumerable.Repeat(unit, 4))).Should().Be(unit);
    }

    [Theory]
    [InlineData("| Visit | Screening | Day 1 | Week 4 | Week 8 | Week 12 |\n| --- | --- | --- | --- | --- | --- |\n| Blood pressure | X | X | X | X | X |\n| Adverse events |  | X | X | X | X |\n")]
    [InlineData("| Mean (SD) | Mean (SD) | Mean (SD) | Mean (SD) |")]
    [InlineData("| Outcome | N/A | N/A | N/A | N/A | N/A | N/A | N/A | N/A |")]
    [InlineData("매우 흔하게 매우 흔하게 매우 흔하게 매우 흔하게")]
    public void A_table_whose_cells_repeat_is_never_cut(string text)
    {
        for (var end = 1; end <= text.Length; end++)
            DegenerationDetector.FindRepeatingUnit(text.AsSpan(0, end)).Should().BeNull($"the output so far ends at {end}");
    }

    [Fact]
    public void A_window_smaller_than_the_least_length_does_not_turn_the_stop_off()
        => DegenerationDetector.FindRepeatingUnit(string.Concat(Enumerable.Repeat("loop ", 60)), new() { Window = 50 }).Should().NotBeNull();

    [Theory]
    [InlineData("Local models can loop on a word; this sentence is ordinary prose with no repeated tail at all.")]
    [InlineData("| Name | Value |\n| --- | --- |\n| --- | --- |\n| --- | --- |\n| --- | --- |")]
    [InlineData("- one\n- two\n- three\n- four\n- five\n")]
    [InlineData("--------------------")]
    [InlineData("====================")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!")]
    [InlineData("....................")]
    [InlineData("")]
    [InlineData("hi")]
    public void Prose_and_markdown_structure_are_not_degeneration(string text)
        => DegenerationDetector.FindRepeatingUnit(text).Should().BeNull();

    [Fact]
    public void Only_the_window_is_read()
    {
        var text = string.Concat(Enumerable.Repeat("loop ", 60)) +
                   " and then the model recovered and wrote a long ordinary ending that has no repetition in it whatsoever, " +
                   "going on for well beyond the inspected window so the early loop is out of sight entirely by now.";
        DegenerationDetector.FindRepeatingUnit(text).Should().BeNull();
    }

    [Fact]
    public async Task Streaming_stops_at_the_loop_and_says_why()
    {
        var inner = new ScriptedClient(["The result is ", .. Enumerable.Repeat("concisely ", 21), "never reached"]);
        var sut = inner.WithDegenerationStop();

        var updates = new List<ChatResponseUpdate>();
        await foreach (var u in sut.GetStreamingResponseAsync([new(ChatRole.User, "hi")], cancellationToken: TestContext.Current.CancellationToken))
            updates.Add(u);

        updates[^1].FinishReason.Should().Be(DegenerationStopChatClient.FinishReason);
        updates[^1].AdditionalProperties![DegenerationStopChatClient.RepeatedUnitKey].Should().Be("concisely ");
        string.Concat(updates.Select(u => u.Text)).Should().NotContain("never reached");
        inner.Pulled.Should().Be(21, "the inner stream is abandoned once 200 characters repeat");
        inner.Disposed.Should().BeTrue();
    }

    [Fact]
    public async Task Clean_output_passes_through_untouched()
    {
        var chunks = new[] { "Paris is the capital ", "of France. ", "| a | b |\n| --- | --- |\n| --- | --- |\n| --- | --- |\n| --- | --- |" };
        var sut = new ScriptedClient(chunks).WithDegenerationStop();

        var updates = new List<ChatResponseUpdate>();
        await foreach (var u in sut.GetStreamingResponseAsync([new(ChatRole.User, "hi")], cancellationToken: TestContext.Current.CancellationToken))
            updates.Add(u);

        updates.Select(u => u.Text).Should().Equal(chunks);
        updates.Should().NotContain(u => u.FinishReason == DegenerationStopChatClient.FinishReason);
    }

    [Fact]
    public async Task Non_streaming_call_stops_early_and_reports_the_finish_reason()
    {
        var inner = new ScriptedClient(["word ", "word ", "word ", "word ", "word ", "word ", "word ", "word "]);
        var sut = inner.WithDegenerationStop(o => o.MinRepeatedLength = 0);

        var response = await sut.GetResponseAsync([new(ChatRole.User, "hi")], cancellationToken: TestContext.Current.CancellationToken);

        response.FinishReason.Should().Be(DegenerationStopChatClient.FinishReason);
        response.Text.Should().Be("word word word word ");
        inner.Pulled.Should().Be(4);
    }

    private sealed class ScriptedClient(string[] chunks) : IChatClient
    {
        public int Pulled { get; private set; }
        public bool Disposed { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("the stop client must serve non-streaming calls through the stream");

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            try
            {
                foreach (var chunk in chunks)
                {
                    await Task.Yield();
                    Pulled++;
                    yield return new ChatResponseUpdate(ChatRole.Assistant, chunk) { ResponseId = "r1", MessageId = "m1" };
                }
            }
            finally
            {
                Disposed = true;
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }
}
