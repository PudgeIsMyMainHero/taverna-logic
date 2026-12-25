using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using taverna_logic;
using taverna_logic.Services;
using XProtocol;
using XProtocol.Serializator;

namespace taverna_net;

// TCP-сервер. Вся игра идёт под одним замком: игра пошаговая, параллельность ей не нужна.
public class GameServer
{
    public const int Magic = 0x5EED;

    private readonly GameService svc = new();
    private readonly object gate = new();
    private readonly List<Conn> conns = new();
    private readonly int playersNeeded;
    private SessionContext? ctx;
    private int seq;
    private TcpListener? listener;

    public int Port => ((IPEndPoint)listener!.LocalEndpoint).Port;
    public bool Finished { get; private set; }
    public event Action<string>? Log;

    public GameServer(int playersNeeded)
    {
        if (playersNeeded is < 2 or > 4) throw new ArgumentOutOfRangeException(nameof(playersNeeded));
        this.playersNeeded = playersNeeded;
    }

    private class Conn
    {
        public required TcpClient Client { get; init; }
        public string Name = "";
        public CharacterType Character;
        public int Index = -1;
        public bool Joined;
        public Channel<XPacket> Out { get; } = Channel.CreateUnbounded<XPacket>();
    }

    public async Task RunAsync(int port, CancellationToken ct = default)
    {
        listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Log?.Invoke($"Сервер слушает порт {Port}, ждём {playersNeeded} игроков");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(ct);
                _ = Task.Run(() => ServeAsync(new Conn { Client = client }, ct), ct);
            }
        }
        catch (OperationCanceledException) { }
        finally { listener.Stop(); }
    }

    private async Task ServeAsync(Conn c, CancellationToken ct)
    {
        var stream = c.Client.GetStream();
        var writer = Task.Run(async () =>
        {
            try { await foreach (var p in c.Out.Reader.ReadAllAsync(ct)) await Wire.WriteAsync(stream, p); }
            catch (Exception) { }
        }, ct);

        try
        {
            // рукопожатие
            var hs = await Wire.ReadAsync(stream, ct);
            if (hs == null || XPacketTypeManager.GetTypeFromPacket(hs) != XPacketType.Handshake) return;
            var magic = XPacketConverter.Deserialize<XPacketHandshake>(hs).MagicHandshakeNumber;
            if (magic != Magic) return;
            c.Out.Writer.TryWrite(XPacketConverter.Serialize(XPacketType.Handshake, new XPacketHandshake { MagicHandshakeNumber = Magic - 15 }));

            while (!ct.IsCancellationRequested)
            {
                var p = await Wire.ReadAsync(stream, ct);
                if (p == null) break;
                Handle(c, p);
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException) { }
        finally
        {
            c.Out.Writer.TryComplete();
            lock (gate) { Log?.Invoke($"Отключился {(c.Joined ? c.Name : "гость")}"); }
            try { c.Client.Close(); } catch { }
            await writer;
        }
    }

    private void Handle(Conn c, XPacket p)
    {
        lock (gate)
        {
            switch (XPacketTypeManager.GetTypeFromPacket(p))
            {
                case XPacketType.Join:
                    Join(c, p);
                    break;

                case XPacketType.Command:
                    if (ctx == null || c.Index < 0) { Send(c, Packets.Error(ErrorCode.Lobby, "Игра ещё не началась")); break; }
                    var error = CommandHandler.Handle(svc, ctx, c.Index, p);
                    if (error != null) Send(c, Packets.Error(ErrorCode.Rejected, error));
                    else Broadcast();
                    break;

                default:
                    Send(c, Packets.Error(ErrorCode.BadPacket, "Неизвестный пакет"));
                    break;
            }
        }
    }

    private void Join(Conn c, XPacket p)
    {
        if (ctx != null) { Send(c, Packets.Error(ErrorCode.Lobby, "Игра уже идёт")); return; }
        if (c.Joined) return;

        (string Name, CharacterType Character) join;
        try { join = Packets.ParseJoin(p); }
        catch (Exception) { Send(c, Packets.Error(ErrorCode.BadPacket, "Испорченный Join")); return; }

        if (!Enum.IsDefined(join.Character)) { Send(c, Packets.Error(ErrorCode.Lobby, "Нет такого персонажа")); return; }
        if (conns.Any(x => x.Character == join.Character))
        {
            Send(c, Packets.Error(ErrorCode.Lobby, "Этот персонаж уже занят"));
            return;
        }

        c.Name = join.Name;
        c.Character = join.Character;
        c.Joined = true;
        c.Index = conns.Count;
        conns.Add(c);
        Log?.Invoke($"В лобби {c.Name} ({c.Character}), {conns.Count}/{playersNeeded}");

        if (conns.Count == playersNeeded)
        {
            ctx = svc.StartGame(conns.Select(x => (x.Name, x.Character)).ToList());
            Log?.Invoke("Игра началась");
            SendLobby(started: true);
            Broadcast();
        }
        else
            SendLobby(started: false);
    }

    private void SendLobby(bool started)
    {
        var players = conns.Select(x => (x.Name, x.Character)).ToList();
        foreach (var c in conns)
            Send(c, Packets.Lobby(c.Index, started, players));
    }

    // снимок игры каждому его игроку
    private void Broadcast()
    {
        seq++;
        foreach (var c in conns)
            foreach (var p in ViewBuilder.Build(svc, ctx!, c.Index, seq))
                Send(c, p);

        if (ctx!.IsGameOver && !Finished)
        {
            Finished = true;
            Log?.Invoke("Партия закончена");
        }
    }

    private static void Send(Conn c, XPacket p) => c.Out.Writer.TryWrite(p);
}