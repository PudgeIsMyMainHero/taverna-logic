using taverna_logic;
using taverna_logic.Services;
using XProtocol;

namespace taverna_net;

public class PlayerInfo
{
    public int Index, Character, Gold, Fortitude, Alcohol;
    public bool IsOut;
    public int HandCount, DeckCount, DiscardCount, DrinkCount;
}

public class TableInfo
{
    public int Me;
    public Phase Phase;
    public int Current;              // чей ход
    public int Waiting = -1;         // кого ждём (-1 - никого)
    public int DrinkDeck, DrinkDiscard;
    public bool RoundActive;         // идёт раунд азарта
    public int Pot, Leader = -1, Turn = -1, LeftMask;
    public bool Over;
    public int Winner = -1;          // -1 - ничья
}

public record HandCard(CharacterCard Card, bool Playable);
public record StackItem(byte Kind, int Source, int Target, CharacterCard? Card, bool Cancelled);

// То, что клиент знает об игре. Каждый пакет State создаёт новый объект целиком, старый никто не меняет.
public class ClientState
{
    public bool Ready { get; private init; }   // false - пакет State ещё не приходил
    public TableInfo Table { get; private init; } = new();
    public PlayerInfo?[] Players { get; private init; } = new PlayerInfo?[4];
    public List<HandCard> Hand { get; private init; } = new();
    public List<StackItem> Stack { get; private init; } = new();
    public CharacterCard? LastPlayed { get; private set; }     // последняя сыгранная карта
    public int LastPlayedBy { get; private set; } = -1;
    public List<DrinkCard> RevealedDrinks { get; private init; } = new();   // выпивка, раскрытая последней

    public int MyIndex => Table.Me;
    public Phase Phase => Table.Phase;
    public bool IsOver => Table.Over;
    public int Waiting => Table.Waiting;

    public static ClientState Parse(XPacket packet)
    {
        var state = new ClientState { Ready = true };

        using (var r = Reader(packet, StatePacket.FieldTable))
        {
            var t = state.Table;
            t.Me = r.ReadByte();
            t.Phase = (Phase)r.ReadByte();
            t.Current = r.ReadByte();
            t.Waiting = r.ReadSByte();
            t.DrinkDeck = r.ReadByte();
            t.DrinkDiscard = r.ReadByte();
            t.RoundActive = r.ReadBoolean();
            t.Pot = r.ReadByte();
            t.Leader = r.ReadSByte();
            t.Turn = r.ReadSByte();
            t.LeftMask = r.ReadByte();
            t.Over = r.ReadBoolean();
            t.Winner = r.ReadSByte();
        }

        using (var r = Reader(packet, StatePacket.FieldHand))
        {
            int count = r.ReadByte();
            for (int i = 0; i < count; i++)
            {
                var card = CardCatalog.Get(r.ReadByte(), r.ReadByte());
                state.Hand.Add(new HandCard(card, r.ReadBoolean()));
            }
        }

        using (var r = Reader(packet, StatePacket.FieldStack))
        {
            int count = r.ReadByte();
            for (int i = 0; i < count; i++)
            {
                var kind = r.ReadByte();
                int source = r.ReadSByte(), target = r.ReadSByte();
                bool hasCard = r.ReadBoolean();
                byte character = r.ReadByte(), index = r.ReadByte();
                state.Stack.Add(new StackItem(kind, source, target, hasCard ? CardCatalog.Get(character, index) : null, r.ReadBoolean()));
            }
        }

        if (packet.HasField(StatePacket.FieldLast))
            using (var r = Reader(packet, StatePacket.FieldLast))
            {
                bool has = r.ReadBoolean();
                byte character = r.ReadByte(), index = r.ReadByte();
                state.LastPlayedBy = r.ReadSByte();
                state.LastPlayed = has ? CardCatalog.Get(character, index) : null;
            }

        if (packet.HasField(StatePacket.FieldDrinks))
            using (var r = Reader(packet, StatePacket.FieldDrinks))
            {
                int count = r.ReadByte();
                for (int i = 0; i < count; i++)
                    state.RevealedDrinks.Add(CardCatalog.GetDrink(r.ReadByte()));
            }

        for (int i = 0; i < 4; i++)
        {
            if (!packet.HasField((byte)(StatePacket.FieldPlayer + i))) continue;
            using var r = Reader(packet, (byte)(StatePacket.FieldPlayer + i));
            state.Players[i] = new PlayerInfo
            {
                Index = r.ReadByte(), Character = r.ReadByte(), Gold = r.ReadByte(),
                Fortitude = r.ReadByte(), Alcohol = r.ReadByte(), IsOut = r.ReadBoolean(),
                HandCount = r.ReadByte(), DeckCount = r.ReadByte(), DiscardCount = r.ReadByte(), DrinkCount = r.ReadByte()
            };
        }

        return state;
    }

    private static BinaryReader Reader(XPacket packet, byte field) => new(new MemoryStream(packet.GetValueRaw(field)));
}