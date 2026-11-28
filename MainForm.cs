using System.Net.Sockets;
using System.Text.Json;

namespace ChatApp;

internal sealed class MainForm : Form
{
    private readonly TextBox host = new() { Text = "127.0.0.1", Width = 125 };
    private readonly TextBox name = new() { PlaceholderText = "Kullanıcı adı", MaxLength = 30, Width = 145 };
    private readonly NumericUpDown port = new() { Minimum = 1024, Maximum = 65535, Value = 5050, Width = 75 };
    private readonly TextBox input = new() { PlaceholderText = "Mesaj yaz", MaxLength = 1000, Dock = DockStyle.Fill, Enabled = false };
    private readonly RichTextBox messages = new() { ReadOnly = true, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
    private readonly ListBox roster = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
    private readonly Label status = new() { AutoSize = true, Text = "İstemci: bağlantı yok · Sunucu: kapalı" };
    private readonly Button connect = new() { Text = "Bağlan", AutoSize = true };
    private readonly Button disconnect = new() { Text = "Bağlantıyı kes", AutoSize = true, Enabled = false };
    private readonly Button send = new() { Text = "Gönder", AutoSize = true, Enabled = false };
    private readonly Button serverButton = new() { Text = "Sunucu başlat", AutoSize = true };
    private ChatServer? server;
    private TcpClient? client;
    private StreamWriter? writer;
    private string clientState = "bağlantı yok";

    public MainForm()
    {
        Text = "Yerel Hat";
        Font = new Font("Segoe UI", 11);
        BackColor = Color.FromArgb(228, 242, 249);
        MinimumSize = new Size(760, 420);
        ClientSize = new Size(955, 535);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Yerel Hat", AutoSize = true, Font = new Font("Segoe UI", 25, FontStyle.Bold) });
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        bar.Controls.AddRange([new Label { Text = "Adres", AutoSize = true }, host, port, name, connect, disconnect, serverButton]);
        layout.Controls.Add(bar);
        layout.Controls.Add(status);
        var panes = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        panes.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panes.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panes.Controls.Add(new Label { Text = "Sohbet", AutoSize = true }, 0, 0);
        panes.Controls.Add(new Label { Text = "Sunucu istemcileri", AutoSize = true }, 1, 0);
        panes.Controls.Add(messages, 0, 1);
        panes.Controls.Add(roster, 1, 1);
        layout.Controls.Add(panes);
        var compose = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        compose.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        compose.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        compose.Controls.Add(input);
        compose.Controls.Add(send);
        layout.Controls.Add(compose);
        Controls.Add(layout);
        AcceptButton = send;
        connect.Click += async (_, _) => await ConnectAsync();
        disconnect.Click += (_, _) => EndConnection("bağlantı kesildi");
        send.Click += async (_, _) => await SendAsync();
        serverButton.Click += (_, _) => ToggleServer();
        FormClosing += (_, _) => { client?.Dispose(); server?.Dispose(); };
    }

    private void ToggleServer()
    {
        if (server is not null)
        {
            server.Dispose();
            server = null;
            roster.Items.Clear();
            serverButton.Text = "Sunucu başlat";
            RefreshStatus();
            return;
        }
        var newServer = new ChatServer((int)port.Value, items =>
        {
            if (IsDisposed || server is null) return;
            roster.Items.Clear();
            roster.Items.AddRange(items);
        }, error => { if (!IsDisposed) status.Text = $"Sunucu hatası: {error}"; });
        try
        {
            newServer.Start();
            server = newServer;
            serverButton.Text = "Sunucuyu durdur";
            RefreshStatus();
        }
        catch (SocketException ex)
        {
            newServer.Dispose();
            status.Text = $"Sunucu başlatılamadı: {ex.Message}";
        }
    }

    private async Task ConnectAsync()
    {
        string username = name.Text.Trim();
        if (username.Length == 0)
        {
            status.Text = "Bağlanmak için kullanıcı adını yaz.";
            return;
        }
        using var socket = new TcpClient();
        client = socket;
        connect.Enabled = false;
        disconnect.Enabled = true;
        clientState = "bağlanıyor";
        RefreshStatus();
        string endState = "sunucu bağlantıyı kapattı";
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await socket.ConnectAsync(host.Text.Trim(), (int)port.Value, timeout.Token);
            using var stream = socket.GetStream();
            using var reader = new StreamReader(stream);
            using var outgoing = new StreamWriter(stream) { AutoFlush = true };
            await outgoing.WriteLineAsync(username.AsMemory(), timeout.Token);
            if (!Guid.TryParse(await reader.ReadLineAsync(timeout.Token), out var id))
                throw new IOException("Sunucudan geçerli bir istemci kimliği alınamadı.");
            if (client != socket) return;
            writer = outgoing;
            input.Enabled = send.Enabled = true;
            clientState = "bağlandı";
            RefreshStatus();
            while (await reader.ReadLineAsync() is { } line && client == socket)
            {
                var packet = JsonSerializer.Deserialize<ChatMessage>(line);
                if (packet is null) continue;
                bool own = packet.Sender == id;
                messages.SelectionStart = messages.TextLength;
                messages.SelectionColor = own ? Color.FromArgb(0, 103, 97) : Color.FromArgb(44, 62, 103);
                messages.SelectionAlignment = own ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                messages.AppendText($"{packet.Time.ToLocalTime():HH:mm:ss}  {(own ? "Sen" : packet.Name)}\n{packet.Text}\n\n");
                messages.ScrollToCaret();
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or JsonException or ObjectDisposedException or ArgumentException)
        {
            endState = $"bağlantı hatası · {ex.Message}";
        }
        finally
        {
            if (client == socket && !IsDisposed) EndConnection(endState);
        }
    }

    private async Task SendAsync()
    {
        var outgoing = writer;
        var socket = client;
        if (outgoing is null || string.IsNullOrWhiteSpace(input.Text)) return;
        send.Enabled = false;
        try
        {
            await outgoing.WriteLineAsync(input.Text.Trim());
            if (client == socket) input.Clear();
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            if (client == socket) EndConnection($"gönderilemedi · {ex.Message}");
        }
        finally { if (writer == outgoing) send.Enabled = true; }
    }

    private void EndConnection(string reason)
    {
        client?.Dispose();
        client = null;
        writer = null;
        connect.Enabled = true;
        disconnect.Enabled = input.Enabled = send.Enabled = false;
        clientState = reason;
        RefreshStatus();
    }

    private void RefreshStatus() => status.Text = $"İstemci: {clientState} · Sunucu: {(server is null ? "kapalı" : "açık")}";
}
