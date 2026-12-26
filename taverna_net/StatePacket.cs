using taverna_logic;
using taverna_logic.Models;
using taverna_logic.Services;
using XProtocol;

namespace taverna_net;

// Пакет State: вся игра глазами одного игрока. Сервер собирает (Build), клиент разбирает (ClientState.Parse).
// Поля пакета (каждое не длиннее 255 байт):
//   1       стол
//   2       моя рука
//   3       стек событий
//   4       последняя сыгранная карта
//   5       раскрытая выпивка
//   10..13  игроки с номерами 0..3
// Чужие карты, стопки "Выпей меня!" и порядок колод сюда не попадают вообще: про других игроков только числа.
public static class StatePacket
{
    public const byte FieldTable = 1, FieldHand = 2, FieldStack = 3, FieldLast = 4, FieldDrinks = 5, FieldPlayer = 10;

    public static XPacket Build(GameService svc, SessionContext ctx, int me)
    {
        var packet = XPacket.Create(XPacketType.State);
        packet.SetValueRaw(FieldTable, Table(svc, ctx, me));
        packet.SetValueRaw(FieldHand, Hand(svc, ctx, ctx.Players[me]));
        packet.SetValueRaw(FieldStack, Stack(ctx));
        packet.SetValueRaw(FieldLast, Last(ctx));
        packet.SetValueRaw(FieldDrinks, Drinks(ctx));

        foreach (var p in ctx.Players)
            packet.SetValueRaw((byte)(FieldPlayer + p.Index), Player(p));

        return packet;
    }

    private static byte[] Make(Action<BinaryWriter> write)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        write(w);
        return ms.ToArray();
    }

    private static byte[] Player(Player p) => Make(w =>
    {
        w.Write((byte)p.Index);
        w.Write((byte)p.Character);
        w.Write((byte)Math.Min(p.Gold, 250));
        w.Write((byte)p.Fortitude);
        w.Write((byte)p.Alcohol);
        w.Write(p.IsOut);
        w.Write((byte)p.Hand.Count);
        w.Write((byte)p.Deck.Count);
        w.Write((byte)p.Discard.Count);
        w.Write((byte)p.DrinkMe.Count);   // сколько карт в "Выпей меня!" - какие, никто не знает
    });

    private static byte[] Table(GameService svc, SessionContext ctx, int me) => Make(w =>
    {
        var g = ctx.Gambling;
        int left = 0;
        if (g != null) foreach (var p in g.Left) left |= 1 << p.Index;

        w.Write((byte)me);
        w.Write((byte)ctx.Phase);
        w.Write((byte)ctx.CurrentIndex);
        w.Write((sbyte)(svc.WaitingFor(ctx)?.Index ?? -1));   // кого ждём (ответ или ход в раунде азарта)
        w.Write((byte)ctx.Table.DrinkDeck.Count);
        w.Write((byte)ctx.Table.DrinkDiscard.Count);
        w.Write(g != null);                                    // идёт раунд азарта
        w.Write((byte)Math.Min(g?.Pot ?? 0, 250));
        w.Write((sbyte)(g?.Leader?.Index ?? -1));
        w.Write((sbyte)(g?.Turn?.Index ?? -1));
        w.Write((byte)left);
        w.Write(ctx.IsGameOver);
        w.Write((sbyte)(ctx.IsGameOver ? ctx.Players.FirstOrDefault(p => !p.IsOut)?.Index ?? -1 : -1));
    });

    // рука: на каждую карту - персонаж, номер в DataSeed и можно ли сыграть её прямо сейчас
    private static byte[] Hand(GameService svc, SessionContext ctx, Player me) => Make(w =>
    {
        var cards = me.Hand.Take(60).ToList();
        w.Write((byte)cards.Count);
        foreach (var card in cards)
        {
            var (character, index) = CardCatalog.IdOf(card);
            w.Write(character);
            w.Write(index);
            w.Write(CanPlayNow(svc, ctx, me, card));
        }
    });

    // последняя сыгранная карта остаётся на столе, даже если на неё никто не ответил и она сразу разыгралась
    private static byte[] Last(SessionContext ctx) => Make(w =>
    {
        var card = ctx.LastPlayed;
        w.Write(card != null);
        var (character, index) = card != null ? CardCatalog.IdOf(card) : ((byte)0, (byte)0);
        w.Write(character);
        w.Write(index);
        w.Write((sbyte)(ctx.LastPlayedBy?.Index ?? -1));
    });

    // выпивка, раскрытая последней (вместе с прицепами), - она открыта всем
    private static byte[] Drinks(SessionContext ctx) => Make(w =>
    {
        w.Write((byte)ctx.RevealedDrinks.Count);
        foreach (var d in ctx.RevealedDrinks)
            w.Write(CardCatalog.IdOfDrink(d));
    });

    private static bool CanPlayNow(GameService svc, SessionContext ctx, Player me, CharacterCard card)
    {
        if (ctx.IsGameOver || me.IsOut || !svc.CanUse(card, ctx, me)) return false;

        var reaction = card.CardType.HasFlag(CardType.Sometimes) || card.CardType.HasFlag(CardType.Always);
        var gamble = card.CardType.HasFlag(CardType.Gambling) || card.CardType.HasFlag(CardType.Cheating);

        if (ctx.Stack.Count > 0) return reaction && svc.WaitingFor(ctx) == me;
        if (ctx.Gambling is { Finished: false } g) return (gamble && g.Turn == me) || reaction;
        if (card.CardType.HasFlag(CardType.Action)) return ctx.CurrentPlayer == me && ctx.Phase == Phase.Action;
        return reaction;
    }

    // события на столе от старого к новому: вид, кто, на кого, карта
    private static byte[] Stack(SessionContext ctx) => Make(w =>
    {
        var events = ctx.Stack.Reverse().Take(25).ToList();
        w.Write((byte)events.Count);
        foreach (var e in events)
        {
            w.Write((byte)e.Kind);
            w.Write((sbyte)(e.Source?.Index ?? -1));
            w.Write((sbyte)(e.Target?.Index ?? -1));
            w.Write(e.Card != null);
            var (character, index) = e.Card != null ? CardCatalog.IdOf(e.Card) : ((byte)0, (byte)0);
            w.Write(character);
            w.Write(index);
            w.Write(e.Cancelled);
        }
    });
}