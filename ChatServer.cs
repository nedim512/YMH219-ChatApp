using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace ChatApp;

internal record ChatMessage(Guid Sender, string Name, string Text, DateTimeOffset Time);

internal sealed class ChatServer(int port, Action<string[]> rosterChanged, Action<string> report) : IDisposable
{
    private sealed class Peer(TcpClient socket, StreamWriter writer, string name)
    {
        public TcpClient Socket { get; } = socket;
        public StreamWriter Writer { get; } = writer;
        public string Name { get; } = name;
        public string Endpoint { get; } = socket.Client.RemoteEndPoint?.ToString() ?? "?";
    }

    private readonly TcpListener listener = new(IPAddress.Any, port);
    private readonly List<Peer> peers = [];
    private readonly SemaphoreSlim broadcasts = new(1);
    private readonly CancellationTokenSource lifetime = new();

    public void Start()
    {

        listener.Start();
        _ = AcceptAsync(lifetime.Token);
    }

    private async Task AcceptAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
                _ = ServeAsync(await listener.AcceptTcpClientAsync(token), token);
        }
        catch (OperationCanceledException) { }
        catch (SocketException ex) { if (!token.IsCancellationRequested) report(ex.Message); }
    }

    private async Task ServeAsync(TcpClient socket, CancellationToken token)
    {
        using (socket)
        {
            Peer? peer = null;
            try
            {
                using var stream = socket.GetStream();
                using var reader = new StreamReader(stream);
                using var writer = new StreamWriter(stream) { AutoFlush = true };
                string? name = (await reader.ReadLineAsync(token))?.Trim();
                if (string.IsNullOrWhiteSpace(name) || name.Length > 30) return;
                var id = Guid.NewGuid();
                await writer.WriteLineAsync(id.ToString().AsMemory(), token);
                peer = new Peer(socket, writer, name);
                peers.Add(peer);
                PublishRoster();
                while (await reader.ReadLineAsync(token) is { } line)
                {
                    if (line.Length is 0 or > 1000) continue;
                    var packet = JsonSerializer.Serialize(new ChatMessage(id, name, line, DateTimeOffset.Now));
                    await broadcasts.WaitAsync(token);
                    try
                    {
                        foreach (var target in peers.ToArray())
                            try { await target.Writer.WriteLineAsync(packet.AsMemory(), token); }
                            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { target.Socket.Dispose(); }
                    }
                    finally { broadcasts.Release(); }
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
            finally
            {
                if (peer is not null)
                {
                    peers.Remove(peer);
                    PublishRoster();
                }
            }
        }
    }

    private void PublishRoster() =>
        rosterChanged(peers.Select(p => $"{p.Name} · {p.Endpoint}").ToArray());

    public void Dispose()
    {
        lifetime.Cancel();
        listener.Stop();
        foreach (var peer in peers.ToArray()) peer.Socket.Dispose();
        lifetime.Dispose();
    }
}
