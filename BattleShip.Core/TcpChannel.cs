using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BattleShip.Core;

// TCP soketi üzerinden satır satır mesajlaşma.
public sealed class TcpChannel : IMessageChannel, IDisposable
{
    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;

    private TcpChannel(TcpClient client, int receiveTimeoutMs)
    {
        _client = client;
        _client.ReceiveTimeout = receiveTimeoutMs;          // 0 = sınırsız bekle
        var stream = client.GetStream();
        _reader = new StreamReader(stream, new UTF8Encoding(false));
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
    }

    // İstemci: sunucuya bağlanır ("Play as client").
    public static async Task<TcpChannel> ConnectAsync(string host, int port, int receiveTimeoutMs = 0)
    {
        var client = new TcpClient();
        await client.ConnectAsync(host, port);
        return new TcpChannel(client, receiveTimeoutMs);
    }

    internal static TcpChannel FromAccepted(TcpClient client, int receiveTimeoutMs) => new(client, receiveTimeoutMs);

    public void Send(string line) => _writer.WriteLine(line);

    public string Receive() =>
        _reader.ReadLine() ?? throw new IOException("Rakip bağlantıyı kapattı.");

    public void Dispose()
    {
        _reader.Dispose();
        _writer.Dispose();
        _client.Dispose();
    }
}

// Sunucu: bir portu dinler ve tek bir rakibin bağlanmasını bekler ("Play as server").
public sealed class TcpHost : IDisposable
{
    private readonly TcpListener _listener;

    private TcpHost(TcpListener listener) { _listener = listener; }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public static TcpHost Start(int port)                    // port 0 = boş bir port seç (testler için)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        return new TcpHost(listener);
    }

    public async Task<TcpChannel> AcceptAsync(int receiveTimeoutMs = 0)
    {
        var client = await _listener.AcceptTcpClientAsync();
        _listener.Stop();                                    // tek rakip: başka bağlantı kabul etme
        return TcpChannel.FromAccepted(client, receiveTimeoutMs);
    }

    public void Dispose() => _listener.Stop();
}