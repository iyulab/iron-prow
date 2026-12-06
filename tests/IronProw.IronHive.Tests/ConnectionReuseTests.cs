using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using AwesomeAssertions;
using IronHive.Providers.OpenAI;
using IronProw.Core;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IronProw.IronHive.Tests;

/// <summary>
/// The gateway asks a registration's factory for a client on every attempt and never disposes it, so a factory that built a
/// generator (and its <c>HttpClient</c>) per call opened a connection per call - on a server behind a tunnel, a new TLS
/// handshake for every model call.
/// </summary>
public sealed class ConnectionReuseTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task CallThreeTimesAsync(Action<IronProwBuilder, string> register)
    {
        await using var server = CountingServer.Start();
        var services = new ServiceCollection();
        register(services.AddIronProw(), server.BaseUrl);
        using var sp = services.BuildServiceProvider();
        var chat = sp.GetRequiredService<IChatClient>();

        for (var i = 0; i < 3; i++)
        {
            var response = await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);
            response.Text.Should().Be("ok");
        }

        server.Requests.Should().Be(3);
        server.Connections.Should().Be(1, "the three calls travel over the connection the first one opened");
    }

    [Fact]
    public Task GpuStack_calls_share_one_connection() =>
        CallThreeTimesAsync((b, url) => b.AddIronHiveGpuStack("gpustack", 0, "m", c => c.BaseUrl = url));

    [Fact]
    public Task OpenAICompatible_calls_share_one_connection() =>
        CallThreeTimesAsync((b, url) => b.AddIronHiveOpenAICompatible("compatible", 0, "m", c => c.BaseUrl = url));

    [Fact]
    public Task OpenAI_calls_share_one_connection() =>
        CallThreeTimesAsync((b, url) => b.AddIronHiveOpenAI("openai", 0, "m", (OpenAIConfig c) => { c.ApiKey = "k"; c.BaseUrl = url; }));

    [Fact]
    public async Task A_base_url_resolver_is_still_followed_by_the_reused_client()
    {
        await using var first = CountingServer.Start();
        await using var second = CountingServer.Start();
        var current = first.BaseUrl;
        var services = new ServiceCollection();
        services.AddIronProw().AddIronHiveOpenAICompatible("compatible", 0, "m", c => c.BaseUrlResolver = () => current);
        using var sp = services.BuildServiceProvider();
        var chat = sp.GetRequiredService<IChatClient>();

        await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);
        current = second.BaseUrl;
        await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);

        first.Requests.Should().Be(1);
        second.Requests.Should().Be(1, "an address that moved is followed, as it was before clients were reused");
    }

    [Fact]
    public async Task A_rotated_api_key_reaches_the_next_request_and_only_a_rotation_opens_a_new_connection()
    {
        await using var server = CountingServer.Start();
        var key = "key-one";
        var services = new ServiceCollection();
        services.AddIronProw().AddIronHiveOpenAICompatible("compatible", 0, "m", c =>
        {
            c.BaseUrl = server.BaseUrl;
            c.ApiKeyResolver = () => key;
        });
        using var sp = services.BuildServiceProvider();
        var chat = sp.GetRequiredService<IChatClient>();

        await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);
        await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);
        server.Connections.Should().Be(1, "the key did not change");
        key = "key-two";
        await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);
        await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")], cancellationToken: Ct);

        server.Authorizations.Should().Equal("Bearer key-one", "Bearer key-one", "Bearer key-two", "Bearer key-two");
        server.Connections.Should().Be(2, "the generator builds a new inner client when the key changes, then reuses that one");
    }

    /// <summary>An HTTP/1.1 keep-alive server that answers every POST with a one-word chat completion and counts connections.</summary>
    internal sealed class CountingServer : IAsyncDisposable
    {
        private const string Completion =
            """{"id":"c","object":"chat.completion","created":0,"model":"m","choices":[{"index":0,"message":{"role":"assistant","content":"ok"},"finish_reason":"stop"}],"usage":{"prompt_tokens":1,"completion_tokens":1,"total_tokens":2}}""";

        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();
        private int _connections;
        private int _requests;

        private CountingServer()
        {
            _listener.Start();
            BaseUrl = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/v1";
            _ = AcceptAsync();
        }

        public string BaseUrl { get; }

        public int Connections => Volatile.Read(ref _connections);

        public int Requests => Volatile.Read(ref _requests);

        public List<string> Authorizations { get; } = [];

        public static CountingServer Start() => new();

        public ValueTask DisposeAsync()
        {
            _stop.Cancel();
            _listener.Stop();
            return ValueTask.CompletedTask;
        }

        private async Task AcceptAsync()
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync(_stop.Token);
                }
                catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
                {
                    return;
                }

                Interlocked.Increment(ref _connections);
                _ = ServeAsync(client);
            }
        }

        private async Task ServeAsync(TcpClient client)
        {
            using (client)
            {
                var stream = client.GetStream();
                var buffer = new byte[16 * 1024];
                var pending = new List<byte>();
                try
                {
                    while (!_stop.IsCancellationRequested)
                    {
                        var read = await stream.ReadAsync(buffer, _stop.Token);
                        if (read == 0)
                        {
                            return;
                        }

                        pending.AddRange(buffer.AsSpan(0, read).ToArray());
                        while (TryTakeRequest(pending, out var head))
                        {
                            Interlocked.Increment(ref _requests);
                            lock (Authorizations)
                            {
                                var line = head.Split("\r\n").FirstOrDefault(l => l.StartsWith("authorization:", StringComparison.OrdinalIgnoreCase));
                                if (line is not null)
                                {
                                    Authorizations.Add(line[(line.IndexOf(':') + 1)..].Trim());
                                }
                            }

                            var body = Encoding.UTF8.GetBytes(Completion);
                            var header = $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: keep-alive\r\n\r\n";
                            await stream.WriteAsync(Encoding.ASCII.GetBytes(header), _stop.Token);
                            await stream.WriteAsync(body, _stop.Token);
                        }
                    }
                }
                catch (Exception ex) when (ex is OperationCanceledException or IOException or SocketException or ObjectDisposedException)
                {
                }
            }
        }

        /// <summary>Takes one complete request (head and its Content-Length body) off the front of <paramref name="pending"/>.</summary>
        private static bool TryTakeRequest(List<byte> pending, out string head)
        {
            head = string.Empty;
            var text = Encoding.ASCII.GetString([.. pending]);
            var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (end < 0)
            {
                return false;
            }

            var headText = text[..end];
            var length = 0;
            foreach (var line in headText.Split("\r\n"))
            {
                if (line.StartsWith("content-length:", StringComparison.OrdinalIgnoreCase))
                {
                    length = int.Parse(line[(line.IndexOf(':') + 1)..].Trim(), CultureInfo.InvariantCulture);
                }
            }

            var total = end + 4 + length;
            if (headText.Contains("transfer-encoding: chunked", StringComparison.OrdinalIgnoreCase))
            {
                // The body is chunks: <hex size> CRLF <data> CRLF ..., ended by a zero-size chunk and an empty trailer.
                var at = end + 4;
                while (true)
                {
                    var lineEnd = text.IndexOf("\r\n", at, StringComparison.Ordinal);
                    if (lineEnd < 0)
                    {
                        return false;
                    }

                    var size = int.Parse(text[at..lineEnd], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    at = lineEnd + 2 + size + 2;
                    if (size == 0)
                    {
                        break;
                    }
                }

                total = at;
            }

            if (pending.Count < total)
            {
                return false;
            }

            pending.RemoveRange(0, total);
            head = headText;
            return true;
        }
    }
}
