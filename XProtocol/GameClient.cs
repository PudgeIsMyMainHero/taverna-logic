using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using taverna_logic;
using XProtocol;
using XProtocol.Serializator;

namespace taverna_net;

// Клиентская часть: подключение, рукопожатие, приём пакетов, отправка команд.
// События приходят из фонового потока: MAUI-клиент должен перекинуть их в основной (MainThread.BeginInvokeOnMainThread).
public class GameClient : IAsyncDisposable
{
    private TcpClient? client;
    private NetworkStream? stream;
    private Task? readLoop;
    private readonly SemaphoreSlim sendLock = new(1, 1);

    public ClientState State { get; } = new();
    public bool GameStarted { get; private set; }
    public List<(string Name, CharacterType Character)> Lobby { get; private set; } = new();

    public event Action<ClientState>? StateChanged;                       // пришёл полный снимок
    public event Action? LobbyChanged;
    public event Action<ErrorCode, string>? ErrorReceived;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string name, CharacterType character)
    {
        client = new TcpClient();
        await client.ConnectAsync(host, port);
        stream = client.GetStream();

        await SendAsync(XPacketConverter.Serialize(XPacketType.Handshake, new XPacketHandshake { MagicHandshakeNumber = GameServer.Magic }));
        var reply = await Wire.ReadAsync(stream);
        if (reply == null || XPacketTypeManager.GetTypeFromPacket(reply) != XPacketType.Handshake ||
            XPacketConverter.Deserialize<XPacketHandshake>(reply).MagicHandshakeNumber != GameServer.Magic - 15)
            throw new InvalidOperationException("Сервер не прошёл рукопожатие");

        await SendAsync(Packets.Join(name, character));
        readLoop = Task.Run(ReadLoop);
    }

    public Task SendCommandAsync(XPacket command) => SendAsync(command);

    private async Task SendAsync(XPacket p)
    {
        await sendLock.WaitAsync();
        try { await Wire.WriteAsync(stream!, p); }
        finally { sendLock.Release(); }
    }

    private async Task ReadLoop()
    {
        try
        {
            while (true)
            {
                var p = await Wire.ReadAsync(stream!);
                if (p == null) break;

                switch (XPacketTypeManager.GetTypeFromPacket(p))
                {
                    case XPacketType.Lobby:
                        var l = Packets.ParseLobby(p);
                        State.MyIndex = l.YourIndex;
                        GameStarted = l.Started;
                        Lobby = l.Players;
                        LobbyChanged?.Invoke();
                        break;

                    case XPacketType.Error:
                        var (code, text) = Packets.ParseError(p);
                        ErrorReceived?.Invoke(code, text);
                        break;

                    default:
                        if (State.Apply(p)) StateChanged?.Invoke(State.Snapshot());
                        break;
                }
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or SocketException) { }

        Disconnected?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        client?.Close();
        if (readLoop != null) await readLoop;
    }
}