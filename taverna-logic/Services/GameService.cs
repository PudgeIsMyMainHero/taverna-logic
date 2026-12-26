using taverna_logic.Data;
using taverna_logic.Models;
using static taverna_logic.Services.DrinkRules;

namespace taverna_logic.Services;

public partial class GameService
{
    private const int HandSize = 7;

    // ============================================================
    //  Старт и раздача
    // ============================================================

    public SessionContext StartGame(IReadOnlyList<(string Name, CharacterType Character)> players)
    {
        if (players.Count is < 2 or > 4)
            throw new ArgumentException("Нужно от 2 до 4 игроков");
        if (players.Select(p => p.Character).Distinct().Count() != players.Count)
            throw new ArgumentException("Персонажи не должны повторяться");

        var ctx = new SessionContext();
        ctx.Table.DrinkDeck = BuildDeck(DataSeed.Drinks, d => d.Amount);

        for (int i = 0; i < players.Count; i++)
        {
            var player = new Player
            {
                Index = i,
                Name = players[i].Name,
                Character = players[i].Character,
                Gold = players.Count == 2 ? 8 : 10
            };

            player.Deck = BuildDeck(CardsOf(player.Character), c => c.Amount);
            for (int n = 0; n < HandSize; n++)
                DrawCard(player);

            player.DrinkMe.Push(ctx.Table.DrinkDeck.Pop());
            ctx.Players.Add(player);
        }

        ctx.CurrentIndex = Random.Shared.Next(players.Count);
        ctx.Phase = Phase.DiscardAndDraw;
        return ctx;
    }

    public void DrawCard(Player player)
    {
        if (player.Deck.Count == 0)
        {
            player.Deck = Shuffle(player.Discard);
            player.Discard.Clear();
        }

        if (player.Deck.Count > 0)
            player.Hand.Add(player.Deck.Pop());
    }

    private static List<CharacterCard> CardsOf(CharacterType character) => character switch
    {
        CharacterType.Deirdre => DataSeed.Deirdre,
        CharacterType.Fiona => DataSeed.Fiona,
        CharacterType.Zot => DataSeed.Zot,
        CharacterType.Gerki => DataSeed.Gerki,
        _ => throw new ArgumentOutOfRangeException(nameof(character))
    };

    private static Stack<T> BuildDeck<T>(IEnumerable<T> cards, Func<T, int> amount) =>
        Shuffle(cards.SelectMany(c => Enumerable.Repeat(c, amount(c))));

    // ============================================================
    //  Общие проверки
    // ============================================================

    public bool CanUse(CharacterCard card, SessionContext ctx, Player player)
    {
        var inRound = ctx.Gambling is { Finished: false } && card.CardType.HasFlag(CardType.Gambling);
        if (card.CardType.HasFlag(CardType.Action) && !inRound &&
            (player != ctx.CurrentPlayer || ctx.Phase != Phase.Action))
            return false;

        return card.CanPlay(ctx, player);
    }

    public List<CharacterCard> GetPlayable(SessionContext ctx, Player p) =>
        p.Hand.Where(c => CanUse(c, ctx, p)).ToList();

    private static void EnsureIdle(SessionContext ctx)
    {
        if (ctx.Stack.Count > 0)
            throw new InvalidOperationException("Ждём ответов игроков");
    }

    private static Player? ResolveTarget(SessionContext ctx, CharacterCard card, Player player, int? index)
    {
        if (!card.RequiresTarget) return null;

        var target = ctx.Players.FirstOrDefault(p => p.Index == index);
        if (target is null || target.IsOut || (target == player && !card.CanTargetSelf))
            throw new ArgumentException("Нужно выбрать другого игрока");

        return target;
    }

    // ============================================================
    //  Этап 1: сброс и добор
    // ============================================================

    public void DiscardAndDraw(SessionContext ctx, IReadOnlyCollection<int> handIndexes)
    {
        EnsureIdle(ctx);
        if (ctx.Phase != Phase.DiscardAndDraw)
            throw new InvalidOperationException("Сейчас не этап сброса и добора");

        var player = ctx.CurrentPlayer;

        if (handIndexes.Distinct().Count() != handIndexes.Count ||
            handIndexes.Any(i => i < 0 || i >= player.Hand.Count))
            throw new ArgumentException("Неверные номера карт");

        foreach (var i in handIndexes.OrderByDescending(i => i))
        {
            player.Discard.Push(player.Hand[i]);
            player.Hand.RemoveAt(i);
        }

        while (player.Hand.Count < HandSize &&
               (player.Deck.Count > 0 || player.Discard.Count > 0))
            DrawCard(player);

        ctx.Phase = Phase.Action;
    }

    // ============================================================
    //  Этап 2: действие
    // ============================================================

    public void PlayAction(SessionContext ctx, int handIndex, int? targetIndex = null)
    {
        EnsureIdle(ctx);
        if (ctx.Phase != Phase.Action)
            throw new InvalidOperationException("Сейчас не этап действия");

        var player = ctx.CurrentPlayer;
        if (handIndex < 0 || handIndex >= player.Hand.Count)
            throw new ArgumentException("Нет такой карты");

        var card = player.Hand[handIndex];
        if (!card.CardType.HasFlag(CardType.Action) || !CanUse(card, ctx, player))
            throw new InvalidOperationException("Эту карту сейчас сыграть нельзя");

        var target = ResolveTarget(ctx, card, player, targetIndex);

        player.Hand.RemoveAt(handIndex);
        ctx.LastDamage = null;

        var e = NewCardEvent(ctx, card, player, target);
        e.Then = AfterAction;
        Open(ctx, e);
    }

    public void SkipAction(SessionContext ctx)
    {
        EnsureIdle(ctx);
        if (ctx.Phase != Phase.Action)
            throw new InvalidOperationException("Сейчас не этап действия");

        ctx.Phase = Phase.OrderDrink;
    }

    private void AfterAction(SessionContext ctx)
    {
        CheckEliminations(ctx);
        if (ctx.IsGameOver) return;

        if (ctx.CurrentPlayer.IsOut) EndTurn(ctx);
        else ctx.Phase = Phase.OrderDrink;
    }

    // ============================================================
    //  Этап 3: заказ выпивки
    // ============================================================

    public void OrderDrink(SessionContext ctx, int targetIndex)
    {
        EnsureIdle(ctx);
        if (ctx.Phase != Phase.OrderDrink)
            throw new InvalidOperationException("Сейчас не этап заказа выпивки");

        var target = ctx.Players.FirstOrDefault(p => p.Index == targetIndex);
        if (target is null || target == ctx.CurrentPlayer || target.IsOut)
            throw new ArgumentException("Нужно выбрать другого игрока");

        target.DrinkMe.Push(TakeDrink(ctx));
        ctx.Phase = Phase.Drink;

        CheckEliminations(ctx);
        if (!ctx.IsGameOver && ctx.CurrentPlayer.IsOut) EndTurn(ctx);
    }

    // ============================================================
    //  Этап 4: кутёж
    // ============================================================

    public void Carouse(SessionContext ctx)
    {
        EnsureIdle(ctx);
        if (ctx.Phase != Phase.Drink)
            throw new InvalidOperationException("Сейчас не этап кутежа");

        var player = ctx.CurrentPlayer;
        ctx.LastDamage = null;

        if (player.DrinkMe.Count == 0)
        {
            player.Alcohol = Math.Max(0, player.Alcohol - 1);
            AfterDrink(ctx);
            return;
        }

        BeginDrink(ctx, player, player.DrinkMe.Pop(), AfterDrink);
    }

    private void AfterDrink(SessionContext ctx)
    {
        CheckEliminations(ctx);
        EndTurn(ctx);
    }

    // вскрыть выпивку: обычную вместе с прицепами, либо пьянку. Дальше - окно ответов
    private void BeginDrink(SessionContext ctx, Player drinker, DrinkCard card, Action<SessionContext> then)
    {
        PendingEvent e;
        ctx.RevealedDrinks.Clear();

        if (card.IsEvent)
        {
            ShowAndDiscard(ctx, card);
            e = new PendingEvent { Kind = PendingKind.Drink, Source = drinker, IsEvent = true };
            var self = e;
            e.Resolve = c => RunEvent(c, self, card.Event);
        }
        else
        {
            var drink = Reveal(ctx, card, () => FromStack(drinker.DrinkMe));
            e = PendingEvent.ForDrink(drinker, drinker, drink.Alcohol, drink.Fortitude);
            e.Resolve = _ => ApplyShares(e);
        }

        e.Then = then;
        Open(ctx, e);
    }

    // складывает выпивку вместе со всеми "прицепами" и отправляет карты в сброс
    // раскрытая выпивка уходит в сброс, а клиентам остаётся её показать
    private static void ShowAndDiscard(SessionContext ctx, DrinkCard card)
    {
        ctx.Table.DrinkDiscard.Push(card);
        ctx.RevealedDrinks.Add(card);
        if (ctx.RevealedDrinks.Count > 8) ctx.RevealedDrinks.RemoveAt(0);
    }

    private (int Alcohol, int Fortitude) Reveal(SessionContext ctx, DrinkCard card, Func<DrinkCard?> next)
    {
        int alcohol = card.Alcohol, fortitude = card.FortitudeChange;
        ShowAndDiscard(ctx, card);

        var current = card;
        while (current.HasChaser)
        {
            var chaser = next();
            if (chaser is null) break;

            ShowAndDiscard(ctx, chaser);
            if (chaser.IsEvent) break;   // пьянка вместо прицепа не действует

            alcohol += chaser.Alcohol;
            fortitude += chaser.FortitudeChange;
            current = chaser;
        }

        return (alcohol, fortitude);
    }

    private static DrinkCard? FromStack(Stack<DrinkCard> stack) =>
        stack.Count > 0 ? stack.Pop() : null;

    private static void Apply(Player p, int alcohol, int fortitude)
    {
        p.Alcohol = Math.Clamp(p.Alcohol + alcohol, 0, 20);
        p.Fortitude = Math.Clamp(p.Fortitude + fortitude, 0, 20);
    }

    private static void ApplyShares(PendingEvent e)
    {
        foreach (var s in e.Shares.Where(s => !s.Ignored))
            Apply(s.Drinker, s.Alcohol, s.Fortitude);
    }

    // ---------- пьянки ----------

    private void RunEvent(SessionContext ctx, PendingEvent e, DrinkEvent kind)
    {
        var players = InOrder(ctx, e.Source!);

        switch (kind)
        {
            case DrinkEvent.RoundForAll:
            {
                var card = TakeDrink(ctx);
                while (card.IsEvent)
                {
                    ShowAndDiscard(ctx, card);
                    card = TakeDrink(ctx);
                }

                var drink = Reveal(ctx, card, () => TakeDrink(ctx));
                var round = NewDrinkRound(e.Source!);
                foreach (var p in players)
                    round.AddShare(p, drink.Alcohol, drink.Fortitude);

                Chain(ctx, e, round);
                break;
            }

            case DrinkEvent.BottomsUp:
            {
                var round = NewDrinkRound(e.Source!);
                foreach (var p in players)
                {
                    var own = FromStack(p.DrinkMe);
                    if (own is null) continue;

                    if (own.IsEvent)
                    {
                        ShowAndDiscard(ctx, own);
                        continue;
                    }

                    var drink = Reveal(ctx, own, () => FromStack(p.DrinkMe));
                    round.AddShare(p, drink.Alcohol, drink.Fortitude);
                }

                if (round.Shares.Count > 0) Chain(ctx, e, round);
                break;
            }

            case DrinkEvent.DrinkingContest:
                StartContest(ctx, e, players, players);
                break;
        }
    }

    // "Давайте выпьем за Богиню!": каждый вскрывает свою выпивку из общей колоды (пьянки сбрасываются)
    private void GoddessRound(SessionContext ctx, PendingEvent e, Player source)
    {
        ctx.RevealedDrinks.Clear();
        var round = NewDrinkRound(source);
        foreach (var p in InOrder(ctx, source))
        {
            var card = TakeDrink(ctx);
            while (card.IsEvent)
            {
                ShowAndDiscard(ctx, card);
                card = TakeDrink(ctx);
            }

            var drink = Reveal(ctx, card, () => TakeDrink(ctx));
            round.AddShare(p, drink.Alcohol, drink.Fortitude);
        }

        Chain(ctx, e, round);
    }

    private static PendingEvent NewDrinkRound(Player source)
    {
        var round = new PendingEvent { Kind = PendingKind.Drink, Source = source };
        round.Resolve = _ => ApplyShares(round);
        return round;
    }

    // эффект события открыл новое событие: оно продолжает цепочку
    private void Chain(SessionContext ctx, PendingEvent from, PendingEvent next)
    {
        from.Chained = true;
        next.Then = from.Then;
        Open(ctx, next);
    }

    // "Кто кого перепьёт!": каждый раскрывает выпивку из общей колоды
    private void StartContest(SessionContext ctx, PendingEvent from, List<Player> contenders, List<Player> everyone)
    {
        var round = new PendingEvent { Kind = PendingKind.Drink, Source = from.Source };

        foreach (var p in contenders)
        {
            var card = TakeDrink(ctx);
            if (card.IsEvent)
            {
                ShowAndDiscard(ctx, card);   // пьянка считается выпивкой с крепостью 0
                round.AddShare(p, 0, 0);
            }
            else
            {
                var drink = Reveal(ctx, card, () => TakeDrink(ctx));
                round.AddShare(p, drink.Alcohol, drink.Fortitude);
            }
        }

        var originals = round.Shares.ToList();   // дальше выпивку могут разделить
        round.Resolve = c => ResolveContest(c, round, contenders, originals, everyone);
        Chain(ctx, from, round);
    }

    private void ResolveContest(SessionContext ctx, PendingEvent round, List<Player> contenders,
        List<DrinkShare> originals, List<Player> everyone)
    {
        // крепость берём после карт ответа; игнорирование и передача на результат не влияют
        var strength = originals.Select(s => Math.Max(0, s.Alcohol)).ToList();
        ApplyShares(round);

        var best = strength.Max();
        var tied = contenders.Where((_, i) => strength[i] == best).ToList();

        Player? winner = null;
        if (tied.Count == 1)
            winner = tied[0];
        else
        {
            var alive = tied.Where(p => p.Alcohol < p.Fortitude).ToList();
            if (alive.Count == 1) winner = alive[0];
            else if (alive.Count > 1)
            {
                StartContest(ctx, round, alive, everyone);
                return;
            }
        }

        if (winner is null) return;
        foreach (var p in everyone.Where(p => p != winner))
        {
            var paid = Math.Min(p.Gold, 1);
            p.Gold -= paid;
            winner.Gold += paid;
        }
    }

    // ============================================================
    //  Цикл ответов
    // ============================================================

    // кто должен ответить прямо сейчас (null - никто не ждёт)
    public Player? WaitingFor(SessionContext ctx) =>
        ctx.Top is { } t ? t.Order.FirstOrDefault(p => !t.Passed.Contains(p))
        : ctx.Gambling is { Finished: false } g ? g.Turn : null;

    public void Pass(SessionContext ctx)
    {
        var top = ctx.Top ?? throw new InvalidOperationException("Сейчас не на что отвечать");
        var who = WaitingFor(ctx) ?? throw new InvalidOperationException("Окно ответов уже закрыто");

        top.Passed.Add(who);
        Advance(ctx);
    }

    // сыграть карту "иногда" или "всегда": в ответ на событие либо по своей инициативе
    public void PlayCard(SessionContext ctx, int playerIndex, int handIndex, int? targetIndex = null)
    {
        var player = ctx.Players.FirstOrDefault(p => p.Index == playerIndex)
                     ?? throw new ArgumentException("Нет такого игрока");
        if (player.IsOut)
            throw new InvalidOperationException("Игрок выбыл");

        var window = ctx.Top != null;
        if (window && WaitingFor(ctx) != player)
            throw new InvalidOperationException("Сейчас отвечает другой игрок");

        if (handIndex < 0 || handIndex >= player.Hand.Count)
            throw new ArgumentException("Нет такой карты");

        var card = player.Hand[handIndex];
        if (!card.CardType.HasFlag(CardType.Sometimes) && !card.CardType.HasFlag(CardType.Always))
            throw new InvalidOperationException("Эту карту нельзя сыграть в ответ");
        if (!CanUse(card, ctx, player))
            throw new InvalidOperationException("Эту карту сейчас сыграть нельзя");

        var target = ResolveTarget(ctx, card, player, targetIndex);

        player.Hand.RemoveAt(handIndex);
        var e = NewCardEvent(ctx, card, player, target);
        if (!window) e.Then = AfterFreePlay;   // игра по своей инициативе: сама становится началом цепочки
        Open(ctx, e);
    }

    private PendingEvent NewCardEvent(SessionContext ctx, CharacterCard card, Player source, Player? target)
    {
        ctx.LastPlayed = card;           // клиентам нужно показать карту, даже если на неё никто не ответил
        ctx.LastPlayedBy = source;
        var e = PendingEvent.ForCard(ctx, card, source, target);
        e.DamageAtPlay = ctx.LastDamage;
        e.Resolve = card.Role is GambleRole.Start or GambleRole.Raise or GambleRole.Control
                        or GambleRole.WinningHand or GambleRole.Kick
            ? c => ResolveGamble(c, e)
            : c =>
            {
                ResolveCard(c, e);
                if (c.DrinkRoundBy is { } src)
                {
                    c.DrinkRoundBy = null;
                    GoddessRound(c, e, src);
                }
            };
        return e;
    }

    // применяет карту. Тем, кто её проигнорировал, всё возвращается; за тех, за кого платит таверна, возвращается золото
    private static void ResolveCard(SessionContext ctx, PendingEvent e)
    {
        var source = e.Source!;
        var before = ctx.Players.ToDictionary(p => p, p => (p.Fortitude, p.Alcohol, p.Gold));

        // карты вроде ответного урона смотрят на урон, который был, когда их сыграли
        if (e.DamageAtPlay != null) ctx.LastDamage = e.DamageAtPlay;

        e.Card!.Play(ctx, source, e.Target);

        foreach (var p in ctx.Players.Where(p => p != source))
        {
            var was = before[p];

            if (e.IgnoredBy.Contains(p))
            {
                var lost = was.Gold - p.Gold;
                p.Fortitude = was.Fortitude;
                p.Alcohol = was.Alcohol;
                p.Gold = was.Gold;

                if (lost > 0)   // эти деньги источнику не достаются
                {
                    var gain = Math.Max(0, source.Gold - before[source].Gold);
                    source.Gold -= Math.Min(lost, gain);
                }
            }
            else if (e.TavernPays.Contains(p) && p.Gold < was.Gold)
                p.Gold = was.Gold;
        }

        var victims = ctx.Players.Where(p => p != source && p.Fortitude < before[p].Fortitude).ToList();
        if (victims.Count > 0)
        {
            var damage = new Damage { Attacker = source };
            damage.Victims.AddRange(victims);
            ctx.LastDamage = damage;
        }
        else
            ctx.LastDamage = null;
    }

    private void Open(SessionContext ctx, PendingEvent e)
    {
        var from = e.Source ?? ctx.CurrentPlayer;
        e.Order.AddRange(InOrder(ctx, from));
        ctx.Stack.Push(e);
        Advance(ctx);
    }

    // крутит окна, пока кому-то не нужно ответить
    private void Advance(SessionContext ctx)
    {
        while (ctx.Top is { } t)
        {
            var next = t.Order.FirstOrDefault(p => !t.Passed.Contains(p));

            if (next == null)
            {
                Close(ctx);
                continue;
            }

            if (next.IsOut || !HasResponse(ctx, next))
            {
                t.Passed.Add(next);   // отвечать нечем - пас автоматически
                continue;
            }

            return;   // ждём игрока
        }
    }

    // Есть ли у игрока, что ответить, чтобы окно вообще открывалось.
    // "Иногда" - всегда по условию карты. "Всегда" можно сыграть в любой момент и без окна (см. PlayCard),
    // поэтому ради них окна не открываем, кроме последнего шанса.
    private bool HasResponse(SessionContext ctx, Player p)
    {
        bool lastChance = ctx.Top?.Kind == PendingKind.Result;
        return p.Hand.Any(c => CanUse(c, ctx, p) &&
                               (c.CardType.HasFlag(CardType.Sometimes) ||
                                (lastChance && c.CardType.HasFlag(CardType.Always))));
    }

    // все спасовали: применяем событие
    private void Close(SessionContext ctx)
    {
        var t = ctx.Stack.Pop();

        if (!t.Cancelled)
            t.Resolve?.Invoke(ctx);

        if (t.Card != null)
            t.Source!.Discard.Push(t.Card);

        if (t.Then != null)
        {
            if (!t.Chained) FinishRoot(ctx, t);
        }
        else if (!t.Cancelled && ctx.Top != null)
            ctx.Top.Passed.Clear();   // ответ сработал: у всех снова шанс ответить на исходное событие
    }

    // цепочка закончилась: выпивка по принуждению, последний шанс, и дальше по ходу
    private void FinishRoot(SessionContext ctx, PendingEvent root)
    {
        var then = root.Then!;

        while (ctx.ForcedDrinks.Count > 0)
        {
            var p = ctx.ForcedDrinks.Dequeue();
            if (p.IsOut || p.DrinkMe.Count == 0) continue;

            BeginDrink(ctx, p, p.DrinkMe.Pop(), then);
            return;
        }

        if (root.Kind != PendingKind.Result && NeedsLastChance(ctx))
        {
            Open(ctx, new PendingEvent { Kind = PendingKind.Result, Then = then });
            return;
        }

        if (root.Kind == PendingKind.Result)
            ctx.LastDamage = null;   // последний шанс отыгран, урон забыт

        then(ctx);
    }

    // кто-то вот-вот выбудет или получил урон: даём ещё один шанс ответить
    private static bool NeedsLastChance(SessionContext ctx) =>
        ctx.LastDamage != null ||
        ctx.Players.Any(p => !p.IsOut && ((p.Gold <= 0 && ctx.Gambling == null) || p.Alcohol >= p.Fortitude));

    // живые игроки по кругу, начиная с указанного
    private static List<Player> InOrder(SessionContext ctx, Player from)
    {
        var n = ctx.Players.Count;
        var start = ctx.Players.IndexOf(from);
        return Enumerable.Range(0, n)
            .Select(i => ctx.Players[(start + i) % n])
            .Where(p => !p.IsOut)
            .ToList();
    }

    // ============================================================
    //  Проигрыш и конец хода
    // ============================================================

    private void CheckEliminations(SessionContext ctx)
    {
        var active = ctx.Players.Where(p => !p.IsOut).ToList();
        var passedOut = active.Where(p => p.Alcohol >= p.Fortitude).ToList();
        var others = active.Except(passedOut).ToList();

        // золото отключившегося: половина (вверх) таверне, вторая поровну между оставшимися
        foreach (var p in passedOut)
        {
            var share = others.Count > 0 ? p.Gold / 2 / others.Count : 0;
            foreach (var other in others) other.Gold += share;
            p.Gold = 0;
        }

        foreach (var p in active.Where(p => passedOut.Contains(p) || p.Gold <= 0))
        {
            p.IsOut = true;
            while (p.DrinkMe.Count > 0)
                ctx.Table.DrinkDiscard.Push(p.DrinkMe.Pop());
        }
    }

    private void EndTurn(SessionContext ctx)
    {
        if (ctx.IsGameOver) return;

        do ctx.CurrentIndex = (ctx.CurrentIndex + 1) % ctx.Players.Count;
        while (ctx.CurrentPlayer.IsOut);

        ctx.LastDamage = null;
        ctx.Phase = Phase.DiscardAndDraw;
    }
}