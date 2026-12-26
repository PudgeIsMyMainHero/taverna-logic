using System.Text;
using taverna_logic;
using XProtocol;
using XProtocol.Serializator;

namespace taverna_net;

public enum CommandKind : byte
{
    Discard = 1,     // сбросить и добрать (индексы карт - в отдельном поле)
    Action = 2,      // сыграть карту действия
    Skip = 3,        // пропустить действие
    Order = 4,       // заказать выпивку игроку Target
    Carouse = 5,     // кутить
    Play = 6,        // сыграть карту "иногда"/"всегда"
    Pass = 7,        // отказаться отвечать на карту
    Gamble = 8,      // сыграть карту азарта
    PassGamble = 9   // спасовать в раунде азарта
}

public enum ErrorCode : byte { BadPacket = 1, Rejected = 2, Lobby = 3 }

// Команда игрока. Поля - через [XField], как в XPacketCardPlayed.
public class XPacketCommand
{
    [XField(1)] public byte Kind;
    [XField(2)] public byte Hand;                  // номер карты в руке
    [XField(3)] public byte Target = Packets.None; // номер игрока-цели
}

// Сборка и разбор небольших пакетов
public static class Packets
{
    public const byte None = 255;   // "нет значения" для байта

    // Join: поле 1 - персонаж, поле 2 - имя
    public static XPacket Join(string name, CharacterType character)
    {
        var packet = XPacket.Create(XPacketType.Join);
        packet.SetValueRaw(1, new[] { (byte)character });
        packet.SetValueRaw(2, Encoding.UTF8.GetBytes(name.Length > 20 ? name[..20] : name));
        return packet;
    }

    public static (string Name, CharacterType Character) ParseJoin(XPacket packet) =>
        (Encoding.UTF8.GetString(packet.GetValueRaw(2)), (CharacterType)packet.GetValueRaw(1)[0]);

    // Lobby: поле 1 - мой номер и "игра началась", поле 2 - персонажи, поле 3 - имена через перевод строки
    public static XPacket Lobby(int yourIndex, bool started, IReadOnlyList<(string Name, CharacterType Character)> players)
    {
        var packet = XPacket.Create(XPacketType.Lobby);
        packet.SetValueRaw(1, new[] { (byte)yourIndex, (byte)(started ? 1 : 0) });
        packet.SetValueRaw(2, players.Select(p => (byte)p.Character).ToArray());
        packet.SetValueRaw(3, Encoding.UTF8.GetBytes(string.Join('\n', players.Select(p => p.Name))));
        return packet;
    }

    public static (int YourIndex, bool Started, List<(string Name, CharacterType Character)> Players) ParseLobby(XPacket packet)
    {
        var head = packet.GetValueRaw(1);
        var characters = packet.GetValueRaw(2);
        var names = Encoding.UTF8.GetString(packet.GetValueRaw(3)).Split('\n');
        var players = characters.Select((c, i) => (names[i], (CharacterType)c)).ToList();
        return (head[0], head[1] == 1, players);
    }

    public static XPacket Command(CommandKind kind, int hand = 0, int? target = null, IEnumerable<int>? discardIndexes = null)
    {
        var packet = XPacketConverter.Serialize(XPacketType.Command, new XPacketCommand
        {
            Kind = (byte)kind,
            Hand = (byte)hand,
            Target = (byte)(target ?? None)
        });

        var indexes = discardIndexes?.Select(i => (byte)i).ToArray();
        if (indexes is { Length: > 0 }) packet.SetValueRaw(4, indexes);
        return packet;
    }

    public static byte[] DiscardIndexes(XPacket command) =>
        command.HasField(4) ? command.GetValueRaw(4) : Array.Empty<byte>();

    public static XPacket Error(ErrorCode code, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var packet = XPacket.Create(XPacketType.Error);
        packet.SetValueRaw(1, new[] { (byte)code });
        packet.SetValueRaw(2, bytes.Length > 200 ? bytes[..200] : bytes);
        return packet;
    }

    public static (ErrorCode Code, string Text) ParseError(XPacket packet) =>
        ((ErrorCode)packet.GetValueRaw(1)[0], Encoding.UTF8.GetString(packet.GetValueRaw(2)));
}