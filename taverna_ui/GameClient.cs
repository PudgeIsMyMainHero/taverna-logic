using System.Net.Sockets;
using taverna_logic;
using taverna_net;
using XProtocol;

namespace taverna_ui;

// Клиент: подключается, в фоновой задаче читает пакеты сервера, отправляет команды.
// События приходят из фоновой задачи: в MAUI их нужно перенести в основной поток (MainThread.BeginInvokeOnMainThread).
public class GameClient
{
    private TcpClient? tcp;
    private NetworkStream? stream;
    private readonly SemaphoreSlim sendLock = new(1, 1);

    public ClientState State { get; private set; } = new();     // последнее состояние игры
    public bool GameStarted { get; private set; }
    public List<(string Name, CharacterType Character)> Lobby { get; private set; } = new();

    public event Action<ClientState>? StateChanged;
    public event Action? LobbyChanged;
    public event Action<ErrorCode, string>? ErrorReceived;
    public event Action? Disconnected;

    public bool IsConnected => tcp is { Connected: true };

    // исключение, если сервер не запущен
    public async Task ConnectAsync(string host, int port)
    {
        tcp = new TcpClient();
        await tcp.ConnectAsync(host, port);
        stream = tcp.GetStream();
        _ = Task.Run(ReceiveAsync);
    }

    // войти в игру; если сервер отказал (имя или персонаж заняты), можно вызвать ещё раз с другими данными
    public Task JoinAsync(string name, CharacterType character) => SendAsync(Packets.Join(name, character));

    public async Task ConnectAsync(string host, int port, string name, CharacterType character)
    {
        await ConnectAsync(host, port);
        await JoinAsync(name, character);
    }

    public async Task SendAsync(XPacket packet)
    {
        await sendLock.WaitAsync();
        try { await Wire.WriteAsync(stream!, packet); }
        finally { sendLock.Release(); }
    }

    public void Close() => tcp?.Close();

    private async Task ReceiveAsync()
    {
        try
        {
            while (true)
            {
                var packet = await Wire.ReadAsync(stream!);
                if (packet == null) break;

                switch (XPacketTypeManager.GetTypeFromPacket(packet))
                {
                    case XPacketType.Lobby:
                        var lobby = Packets.ParseLobby(packet);
                        GameStarted = lobby.Started;
                        Lobby = lobby.Players;
                        LobbyChanged?.Invoke();
                        break;

                    case XPacketType.State:
                        State = ClientState.Parse(packet);
                        StateChanged?.Invoke(State);
                        break;

                    case XPacketType.Error:
                        var (code, text) = Packets.ParseError(packet);
                        ErrorReceived?.Invoke(code, text);
                        break;
                }
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or SocketException) { }
        catch (Exception e)
        {
            // пакет пришёл, но разобрать его не вышло (например, сервер и клиент собраны из разных версий)
            ErrorReceived?.Invoke(ErrorCode.BadPacket, $"Не удалось разобрать пакет сервера: {e.Message}. Перезапустите сервер и клиент.");
        }

        Disconnected?.Invoke();
    }
}