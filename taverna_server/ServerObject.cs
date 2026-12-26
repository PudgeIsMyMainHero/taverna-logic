using System.Net;
using System.Net.Sockets;
using taverna_logic;
using taverna_logic.Services;
using taverna_net;
using XProtocol;

namespace taverna_server;

// Сервер: слушает порт, хранит подключения и одну партию (как ServerObject в примере с Metanit)
public class ServerObject
{
    private readonly GameService svc = new();
    private readonly List<ClientObject> clients = new();
    private readonly SemaphoreSlim gate = new(1, 1);     // партия одна: команды обрабатываем по очереди
    private readonly int playersNeeded;
    private TcpListener? listener;
    private SessionContext? ctx;

    public event Action<string>? Log;

    public ServerObject(int playersNeeded) => this.playersNeeded = playersNeeded;

    // бросает исключение, если порт занят
    public void Start(int port)
    {
        listener = new TcpListener(IPAddress.Loopback, port);   // только эта машина
        listener.Start();
        Log?.Invoke($"Сервер запущен на порту {port}, ждём {playersNeeded} игроков");
    }

    // ждёт подключения; каждого клиента обслуживает в отдельной задаче
    public async Task ListenAsync()
    {
        try
        {
            while (true)
            {
                var tcpClient = await listener!.AcceptTcpClientAsync();
                var client = new ClientObject(tcpClient, this);
                _ = Task.Run(client.ProcessAsync);
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException) { }   // сервер остановлен
    }

    public void Stop()
    {
        listener?.Stop();
        foreach (var c in clients.ToList()) c.Close();
    }

    public void Disconnect(ClientObject client)
    {
        client.Close();
        Log?.Invoke($"Отключился {(client.Index >= 0 ? client.Name : "гость")}");
    }

    // пришёл пакет от клиента
    public async Task HandleAsync(ClientObject client, XPacket packet)
    {
        await gate.WaitAsync();
        try
        {
            switch (XPacketTypeManager.GetTypeFromPacket(packet))
            {
                case XPacketType.Join:
                    await JoinAsync(client, packet);
                    break;

                case XPacketType.Command:
                    if (ctx == null || client.Index < 0)
                    {
                        await SendAsync(client, Packets.Error(ErrorCode.Lobby, "Игра ещё не началась"));
                        break;
                    }

                    var error = CommandHandler.Handle(svc, ctx, client.Index, packet);
                    if (error != null) await SendAsync(client, Packets.Error(ErrorCode.Rejected, error));
                    else await SendStateToAllAsync();
                    break;

                default:
                    await SendAsync(client, Packets.Error(ErrorCode.BadPacket, "Непонятный пакет"));
                    break;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task JoinAsync(ClientObject client, XPacket packet)
    {
        if (ctx != null) { await SendAsync(client, Packets.Error(ErrorCode.Lobby, "Игра уже идёт")); return; }
        if (client.Index >= 0) return;

        var (rawName, character) = Packets.ParseJoin(packet);
        var name = rawName.Replace('\n', ' ').Trim();   // перевод строки ломает список имён в пакете Lobby
        if (name.Length == 0)
        {
            await SendAsync(client, Packets.Error(ErrorCode.Lobby, "Введите имя"));
            return;
        }

        if (clients.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            await SendAsync(client, Packets.Error(ErrorCode.Lobby, $"Имя «{name}» уже занято, выберите другое"));
            return;
        }

        if (clients.Any(c => c.Character == character))
        {
            await SendAsync(client, Packets.Error(ErrorCode.Lobby, "Этот персонаж уже занят"));
            return;
        }

        client.Name = name;
        client.Character = character;
        client.Index = clients.Count;
        clients.Add(client);
        Log?.Invoke($"В лобби {name} ({character}), {clients.Count}/{playersNeeded}");

        bool start = clients.Count == playersNeeded;
        if (start)
        {
            ctx = svc.StartGame(clients.Select(c => (c.Name, c.Character)).ToList());
            Log?.Invoke("Игра началась");
        }

        var list = clients.Select(c => (c.Name, c.Character)).ToList();
        foreach (var c in clients) await SendAsync(c, Packets.Lobby(c.Index, start, list));
        if (start) await SendStateToAllAsync();
    }

    // каждому игроку - его собственный взгляд на игру
    private async Task SendStateToAllAsync()
    {
        foreach (var c in clients)
            await SendAsync(c, StatePacket.Build(svc, ctx!, c.Index));
    }

    private static async Task SendAsync(ClientObject client, XPacket packet)
    {
        try { await Wire.WriteAsync(client.Stream, packet); }
        catch (Exception e) when (e is IOException or ObjectDisposedException) { }   // игрок отвалился
    }
}