using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using taverna_logic;
using XProtocol;
using XProtocol.Serializator;

namespace taverna_net;

public enum CommandKind : byte
{
    Discard = 1,     // сбросить и добрать (Indexes - номера карт)
    Action = 2,      // сыграть действие (Hand, Target)
    Skip = 3,        // пропустить действие
    Order = 4,       // заказать выпивку (Target)
    Carouse = 5,     // кутить
    Play = 6,        // сыграть карту "иногда"/"всегда" (Hand, Target)
    Pass = 7,        // отказаться отвечать
    Gamble = 8,      // сыграть карту азарта (Hand, Target)
    PassGamble = 9   // спасовать в раунде азарта
}

public enum ErrorCode : byte { BadPacket = 1, Rejected = 2, NotYourTurn = 3, Lobby = 4 }

// ---- пакеты из фиксированных полей (через XPacketConverter) ----

public class XPacketCommand
{
    [XField(1)] public byte Kind;
    [XField(2)] public byte Hand;
    [XField(3)] public byte Target = Packets.None;
}

public class XPacketPlayerState
{
    [XField(1)] public byte Index;
    [XField(2)] public byte Character;
    [XField(3)] public byte Gold;
    [XField(4)] public byte Fortitude;
    [XField(5)] public byte Alcohol;
    [XField(6)] public byte IsOut;
    [XField(7)] public byte HandCount;
    [XField(8)] public byte DeckCount;
    [XField(9)] public byte DiscardCount;
    [XField(10)] public byte DrinkCount;     // сколько карт в "Выпей меня!" (какие - никто не видит)
}

public class XPacketTableState
{
    [XField(1)] public byte Phase;
    [XField(2)] public byte Current;
    [XField(3)] public byte Waiting = Packets.None;   // кого ждём (окно ответов или ход в раунде азарта)
    [XField(4)] public byte DrinkDeck;
    [XField(5)] public byte DrinkDiscard;
    [XField(6)] public byte RoundActive;
    [XField(7)] public byte Pot;
    [XField(8)] public byte Leader = Packets.None;
    [XField(9)] public byte Turn = Packets.None;
    [XField(10)] public byte LeftMask;       // кто вышел из раунда (бит = индекс игрока)
    [XField(11)] public byte Over;
    [XField(12)] public byte Winner = Packets.None;
}

public class XPacketStateEnd
{
    [XField(1)] public int Seq;
}

// ---- пакеты с текстом и списками (сырые поля) ----

public static class Packets
{
    public const byte None = 255;

    public static XPacket Join(string name, CharacterType character)
    {
        var p = XPacket.Create(XPacketType.Join);
        p.SetValueRaw(1, new[] { (byte)character });
        p.SetValueRaw(2, Encoding.UTF8.GetBytes(name.Length > 20 ? name[..20] : name).DefaultIfEmpty((byte)'?').ToArray());
        return p;
    }

    public static (string Name, CharacterType Character) ParseJoin(XPacket p) =>
        (Encoding.UTF8.GetString(p.GetValueRaw(2)), (CharacterType)p.GetValueRaw(1)[0]);

    // кто сейчас в лобби; Started - игра уже началась
    public static XPacket Lobby(int yourIndex, bool started, IReadOnlyList<(string Name, CharacterType Character)> players)
    {
        var p = XPacket.Create(XPacketType.Lobby);
        p.SetValueRaw(1, new[] { (byte)yourIndex, (byte)(started ? 1 : 0) });
        p.SetValueRaw(2, players.Select(x => (byte)x.Character).ToArray());
        p.SetValueRaw(3, Encoding.UTF8.GetBytes(string.Join('\n', players.Select(x => x.Name))));
        return p;
    }

    public static (int YourIndex, bool Started, List<(string Name, CharacterType Character)> Players) ParseLobby(XPacket p)
    {
        var head = p.GetValueRaw(1);
        var chars = p.GetValueRaw(2);
        var names = Encoding.UTF8.GetString(p.GetValueRaw(3)).Split('\n');
        var list = chars.Select((c, i) => (names[i], (CharacterType)c)).ToList();
        return (head[0], head[1] == 1, list);
    }

    public static XPacket Command(CommandKind kind, int hand = 0, int? target = null, IEnumerable<int>? indexes = null)
    {
        var p = XPacketConverter.Serialize(XPacketType.Command,
            new XPacketCommand { Kind = (byte)kind, Hand = (byte)hand, Target = (byte)(target ?? None) });
        var idx = indexes?.Select(i => (byte)i).ToArray();
        if (idx is { Length: > 0 }) p.SetValueRaw(4, idx);
        return p;
    }

    public static byte[] CommandIndexes(XPacket p) => p.HasField(4) ? p.GetValueRaw(4) : Array.Empty<byte>();

    public static XPacket Error(ErrorCode code, string text)
    {
        var p = XPacket.Create(XPacketType.Error);
        p.SetValueRaw(1, new[] { (byte)code });
        var bytes = Encoding.UTF8.GetBytes(text);
        p.SetValueRaw(2, bytes.Length > 120 ? bytes[..120] : bytes.DefaultIfEmpty((byte)'?').ToArray());
        return p;
    }

    public static (ErrorCode Code, string Text) ParseError(XPacket p) =>
        ((ErrorCode)p.GetValueRaw(1)[0], Encoding.UTF8.GetString(p.GetValueRaw(2)));
}