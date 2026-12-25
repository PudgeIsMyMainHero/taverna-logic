using taverna_logic.Models;

namespace taverna_logic.Services;

// раунд азартных игр
public partial class GameService
{
    // ---------- публичный API ----------

    // сыграть карту "азарта" или "шулерства" в свой ход раунда
    public void PlayGambling(SessionContext ctx, int playerIndex, int handIndex, int? targetIndex = null)
    {
        var g = ctx.Gambling;
        if (g is not { Finished: false }) throw new InvalidOperationException("Раунд азарта не идёт");
        EnsureIdle(ctx);

        var player = ctx.Players.FirstOrDefault(p => p.Index == playerIndex)
                     ?? throw new ArgumentException("Нет такого игрока");
        if (g.Turn != player) throw new InvalidOperationException("Сейчас ходит другой игрок");
        if (handIndex < 0 || handIndex >= player.Hand.Count) throw new ArgumentException("Нет такой карты");

        var card = player.Hand[handIndex];
        if (!card.CardType.HasFlag(CardType.Gambling) && !card.CardType.HasFlag(CardType.Cheating))
            throw new InvalidOperationException("Это не карта азарта");
        if (!CanUse(card, ctx, player))
            throw new InvalidOperationException("Эту карту сейчас сыграть нельзя");

        var target = ResolveTarget(ctx, card, player, targetIndex);
        if (target != null && (!g.Players.Contains(target) || g.Left.Contains(target)))
            throw new ArgumentException("Игрок не участвует в раунде");

        player.Hand.RemoveAt(handIndex);
        g.Last = player;
        var e = NewCardEvent(ctx, card, player, target);
        e.Then = AfterGambleStep;
        Open(ctx, e);
    }

    // спасовать в свой ход раунда
    public void PassGambling(SessionContext ctx, int playerIndex)
    {
        var g = ctx.Gambling;
        if (g is not { Finished: false }) throw new InvalidOperationException("Раунд азарта не идёт");
        EnsureIdle(ctx);
        if (g.Turn?.Index != playerIndex) throw new InvalidOperationException("Сейчас ходит другой игрок");

        g.Passed.Add(g.Turn);
        NextTurn(ctx, g.Turn);
    }

    // ---------- розыгрыш карт азарта ----------

    private void ResolveGamble(SessionContext ctx, PendingEvent e)
    {
        var me = e.Source!;
        var role = e.Card!.Role;

        if (ctx.Gambling == null)
        {
            if (role != GambleRole.Start) return;
            StartRound(ctx, e);
            return;
        }

        var g = ctx.Gambling;
        if (g.Finished) return;

        if (role == GambleRole.Kick && e.Target is { } victim)
            Leave(g, victim);

        g.Leader = me;
        g.Passed.Clear();
        g.LastRole = role == GambleRole.WinningHand ? GambleRole.WinningHand : GambleRole.Control;

        if (role == GambleRole.Raise && me.Gold > 0)
            Chain(ctx, e, NewBet(ctx, me, g.Players.Where(p => !g.Left.Contains(p) && !p.IsOut)));
    }

    private void StartRound(SessionContext ctx, PendingEvent e)
    {
        var me = e.Source!;
        var g = new GamblingRound { Leader = me, Then = e.Then, Last = me, LastRole = GambleRole.Start };
        g.Players.AddRange(ctx.Players.Where(p => !p.IsOut));
        ctx.Gambling = g;
        ctx.LastDamage = null;
        ctx.Phase = Phase.Gambling;
        e.Chained = true;   // дальше цепочку ведёт раунд

        if (me.Gold > 0)
        {
            var bet = NewBet(ctx, me, g.Players);
            bet.Then = c => NextTurn(c, me);
            Open(ctx, bet);
        }
        else
            NextTurn(ctx, me);
    }

    private static PendingEvent NewBet(SessionContext ctx, Player source, IEnumerable<Player> who)
    {
        var bet = new PendingEvent { Kind = PendingKind.Bet, Source = source };
        bet.Affected.AddRange(who);
        bet.Resolve = c =>
        {
            var g = c.Gambling!;
            foreach (var p in bet.Affected)
            {
                if (g.Left.Contains(p) || bet.IgnoredBy.Contains(p) || p.IsOut) continue;
                if (bet.TavernPays.Contains(p)) { g.Pot++; continue; }
                if (p.Gold > 0) { p.Gold--; g.Pot++; }
            }
        };
        return bet;
    }

    private static void Leave(GamblingRound g, Player p)
    {
        g.Left.Add(p);
        if (g.Leader == p) g.Leader = null;
    }

    // ---------- ходы раунда ----------

    // после карты азарта: раунд закончен, или ход следующему
    private void AfterGambleStep(SessionContext ctx)
    {
        var g = ctx.Gambling;
        if (g == null || g.Ended) return;

        if (g.Finished) { EndRound(ctx); return; }
        NextTurn(ctx, g.Last ?? ctx.CurrentPlayer);
    }

    // карта "иногда" сыграна по своей инициативе: вдруг она закончила раунд
    private void AfterFreePlay(SessionContext ctx)
    {
        if (ctx.Gambling is { Finished: true, Ended: false })
            EndRound(ctx);
    }

    private void NextTurn(SessionContext ctx, Player from)
    {
        var g = ctx.Gambling!;
        var active = g.Players.Where(p => !p.IsOut && !g.Left.Contains(p)).ToList();

        if (g.Finished || active.All(p => p == g.Leader || g.Passed.Contains(p)))
        {
            EndRound(ctx);
            return;
        }

        var order = InOrder(ctx, from);
        g.Turn = order.Skip(1).Concat(order.Take(1))
            .First(p => active.Contains(p) && p != g.Leader && !g.Passed.Contains(p));
    }

    // последний спасовал (или чаевые, или поймали шулера): окно для ответов, потом выплата
    private void EndRound(SessionContext ctx)
    {
        var g = ctx.Gambling!;
        if (g.Ended) return;

        g.Ended = true;
        g.Finished = true;
        g.Turn = null;
        if (!g.EndedByTips && g.Winner == null) g.Winner = g.Leader;

        Open(ctx, new PendingEvent { Kind = PendingKind.Result, Then = Payout });
    }

    private void Payout(SessionContext ctx)
    {
        var g = ctx.Gambling!;
        if (g.Winner is { IsOut: false } w) w.Gold += g.Pot;   // иначе всё достаётся таверне
        g.Pot = 0;

        var then = g.Then ?? (_ => { });
        ctx.Gambling = null;
        ctx.LastDamage = null;

        if (NeedsLastChance(ctx))
            Open(ctx, new PendingEvent { Kind = PendingKind.Result, Then = then });
        else
            then(ctx);
    }
}
