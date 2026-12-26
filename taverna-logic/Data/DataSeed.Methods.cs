using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    // ---------- ставки и золото ----------

    // нужно делать ставку, а я ещё в раунде
    private static bool Betting(SessionContext c, Player me) =>
        c.Gambling is { Finished: false } g && !g.Left.Contains(me) &&
        c.Top is { Kind: PendingKind.Bet, Cancelled: false } t && t.Hits(me);

    private static void FoldBet(SessionContext c, Player me)
    {
        c.Gambling!.Left.Add(me);
        if (c.Gambling.Leader == me) c.Gambling.Leader = null;
        c.Top!.IgnoredBy.Add(me);      // ставка за меня не платится
    }

    // я теряю золото: платит таверна
    private static bool CanTavernPay(SessionContext c, Player me) =>
        c.Top is { Cancelled: false } t && t.Hits(me) && !t.TavernPays.Contains(me) &&
        ((t.Kind is PendingKind.Bet or PendingKind.Gold) ||
         (t.Kind == PendingKind.Card && t.Card!.Affects.HasFlag(Effect.Gold)));

    private static void TavernPay(SessionContext c, Player me) => c.Top!.TavernPays.Add(me);

    // ---------- раунд азарта ----------

    // другой игрок сыграл карту "обмана": отменяем её, раунд заканчивается, побеждаю я
    private static bool CanCallCheat(SessionContext c, Player me) =>
        c.Gambling is { Finished: false } g && !g.Left.Contains(me) &&
        c.Top is { Kind: PendingKind.Card, Cancelled: false, Card: { } k } t &&
        t.Source != me && k.CardType.HasFlag(CardType.Cheating);

    private static void CallCheat(SessionContext c, Player me)
    {
        c.Top!.Cancelled = true;
        c.Gambling!.Winner = me;
        c.Gambling.Finished = true;
    }

    // "чаевые": закончить раунд, всё золото таверне
    private static bool CanTips(SessionContext c, Player me) =>
        c.Gambling is { Finished: false } &&
        c.Top is not { Kind: PendingKind.Bet } &&
        c.Top is not { Card.Role: GambleRole.Start or GambleRole.Raise or GambleRole.EndsRound };

    private static void Tips(SessionContext c, Player me)
    {
        var g = c.Gambling!;
        g.Pot = 0;
        g.Winner = null;
        g.Finished = true;
        g.EndedByTips = true;
    }

    private static bool CanSnatchCoin(SessionContext c, Player me) =>
        c.Gambling is { Finished: false, Pot: > 0 };

    private static void SnatchCoin(SessionContext c, Player me)
    {
        c.Gambling!.Pot--;
        me.Gold++;
    }

    // раунд закончен (не чаевыми): всё золото забираю я
    private static bool CanStealWin(SessionContext c, Player me) =>
        c.Gambling is { Finished: true, EndedByTips: false };

    private static void StealWin(SessionContext c, Player me) => c.Gambling!.Winner = me;

    // ---------- игнорирование и отмена карт ----------

    private const Effect Self = Effect.Fortitude | Effect.Alcohol | Effect.Gold;

    // карта действует на меня и меняет то, что указано в effects
    private static bool CanIgnoreCard(SessionContext c, Player me, Effect effects, bool alsoAlways = false) =>
        c.Top is { Kind: PendingKind.Card, Cancelled: false, Card: { } k } t &&
        t.Source != me && t.Hits(me) && (k.Affects & effects) != 0 &&
        (k.CardType.HasFlag(CardType.Action) || k.CardType.HasFlag(CardType.Sometimes) ||
         (alsoAlways && k.CardType.HasFlag(CardType.Always)));

    private static void IgnoreCard(SessionContext c, Player me) => c.Top!.IgnoredBy.Add(me);

    // "Я так не думаю!": отменить карту "иногда"
    private static bool CanCancelSometimes(SessionContext c, Player me) =>
        c.Top is { Kind: PendingKind.Card, Cancelled: false, Card: { } k } t &&
        t.Source != me && k.CardType.HasFlag(CardType.Sometimes);

    // "Служанка просит не играть с выпивкой": отменить карту, которая меняет выпивку
    private static bool CanCancelDrinkChange(SessionContext c, Player me) =>
        c.Top is { Kind: PendingKind.Card, Cancelled: false, Card: { } k } t &&
        t.Source != me && k.CardType.HasFlag(CardType.Sometimes) &&
        k.Affects.HasFlag(Effect.DrinkChange) &&
        c.Stack.Skip(1).FirstOrDefault()?.Kind == PendingKind.Drink;

    private static void CancelTop(SessionContext c, Player me) => c.Top!.Cancelled = true;

    // ---------- выпивка ----------

    // моя порция выпивки (пьянки трогать нельзя)
    private static DrinkShare? MyShare(SessionContext c, Player me) =>
        c.Top is { Kind: PendingKind.Drink, IsEvent: false, Cancelled: false } t
            ? t.Shares.FirstOrDefault(s => s.Drinker == me && !s.Ignored)
            : null;

    private static DrinkShare? AnyShare(SessionContext c) =>
        c.Top is { Kind: PendingKind.Drink, IsEvent: false, Cancelled: false } t
            ? t.Shares.FirstOrDefault(s => !s.Ignored)
            : null;

    private static bool CanIgnoreDrink(SessionContext c, Player me) => MyShare(c, me) != null;
    private static void IgnoreDrink(SessionContext c, Player me) => MyShare(c, me)!.Ignored = true;

    // карты с двумя вариантами "или": выйти из раунда, либо игнорировать выпивку
    private static bool CanFoldOrIgnoreDrink(SessionContext c, Player me) =>
        Betting(c, me) || CanIgnoreDrink(c, me);

    private static void FoldOrIgnoreDrink(SessionContext c, Player me)
    {
        if (Betting(c, me)) FoldBet(c, me);
        else if (MyShare(c, me) != null) IgnoreDrink(c, me);
    }

    // "жидкая храбрость": опьянение от выпивки идёт в Стойкость
    private static void Courage(SessionContext c, Player me)
    {
        var s = MyShare(c, me)!;
        if (s.Alcohol > 0)
        {
            s.Fortitude += s.Alcohol;
            s.Alcohol = 0;
        }
    }

    // другой игрок вскрыл выпивку: +2 к опьянению от неё
    private static bool CanSpikeDrink(SessionContext c, Player me) =>
        c.Top is { Kind: PendingKind.Drink, IsEvent: false, Cancelled: false } t &&
        t.Source != me && AnyShare(c) != null;

    private static void SpikeDrink(SessionContext c, Player me) => AnyShare(c)!.Alcohol += 2;

    // -2 к опьянению от выпивки (не ниже 0)
    private static bool CanDiluteDrink(SessionContext c, Player me) => AnyShare(c) != null;

    private static void DiluteDrink(SessionContext c, Player me)
    {
        var s = MyShare(c, me) ?? AnyShare(c)!;
        if (s.Alcohol > 0) s.Alcohol = Math.Max(0, s.Alcohol - 2);
    }

    // передать свою выпивку другому игроку
    private static void RedirectDrink(SessionContext c, Player me, Player? target)
    {
        var s = MyShare(c, me)!;
        s.Drinker = target!;
        c.Top!.Affected.Remove(me);
        c.Top.Affected.Add(target!);
    }

    // разделить выпивку: у каждого половина, с округлением вверх
    private static void SplitDrink(SessionContext c, Player me, Player? target)
    {
        var s = MyShare(c, me)!;
        s.Alcohol = Half(s.Alcohol);
        s.Fortitude = Half(s.Fortitude);

        c.Top!.Shares.Add(new DrinkShare { Drinker = target!, Alcohol = s.Alcohol, Fortitude = s.Fortitude });
        c.Top.Affected.Add(target!);
    }

    private static int Half(int x) => (int)Math.Ceiling(x / 2.0);

    // другой игрок вскрыл выпивку: пусть вскроет ещё одну
    private static bool CanDrinkMore(SessionContext c, Player me) =>
        c.Top is { Kind: PendingKind.Drink, IsEvent: false, Cancelled: false, Source: { } src } &&
        src != me && !src.IsOut;

    private static void DrinkMore(SessionContext c, Player me) => c.ForcedDrinks.Enqueue(c.Top!.Source!);

    // "всегда": выбранный игрок вскрывает верхнюю выпивку из своей стопки
    private static void ForceDrink(SessionContext c, Player me, Player? target) => c.ForcedDrinks.Enqueue(target!);

    // ---------- заказ выпивки ----------

    private static bool CanOrderMore(SessionContext c, Player me) =>
        c.Stack.Count == 0 && c.Phase == Phase.OrderDrink && c.CurrentPlayer == me && me.Gold > 0;   // свой этап, не ответ на чужую карту

    // 1 золотой таверне, 2 карты выпивки выбранному игроку
    private static void OrderMore(SessionContext c, Player me, Player? target)
    {
        Pay(me, 1);
        for (int i = 0; i < 2; i++)
            target!.DrinkMe.Push(DrinkRules.TakeDrink(c));
    }

    // ---------- ответный урон ----------

    private static bool CanReflect(SessionContext c, Player me) =>
        c.LastDamage is { } d && d.Attacker != me && !d.Attacker.IsOut && d.Victims.Contains(me);

    private static void Reflect(SessionContext c, Player me)
    {
        if (c.LastDamage is { } d)
            DecreaseFortitude(d.Attacker, 2);
    }
}

public static partial class DataSeed
{
    // ---------- карты азарта: ход в раунде ----------

    private static bool RoundTurn(SessionContext c, Player me) =>
        c.Gambling is { Finished: false, Ended: false } g && g.Turn == me &&
        !g.Left.Contains(me) && c.Stack.Count == 0;

    // карты "азарта" нельзя играть после "Выигрышной руки", "шулерство" - можно
    private static bool CanBet(SessionContext c, Player me) =>
        RoundTurn(c, me) && c.Gambling!.LastRole != GambleRole.WinningHand;

    private static bool CanStart(SessionContext c, Player me) => c.Gambling == null || CanBet(c, me);

    private static bool CanCheat(SessionContext c, Player me) => RoundTurn(c, me);

    private static bool CanKick(SessionContext c, Player me) =>
        RoundTurn(c, me) &&
        c.Gambling!.Players.Any(p => p != me && !p.IsOut && !c.Gambling.Left.Contains(p));
    
    private static void DecreaseFortitude(Player player, int amount) =>
        player.Fortitude = Math.Max(0, player.Fortitude - amount);


    private static int Pay(Player player, int amount)
    {
        var paid = Math.Min(player.Gold, amount);
        player.Gold -= paid;
        return paid;
    }
}