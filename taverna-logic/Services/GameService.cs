using taverna_logic.Data;
using taverna_logic.Models;

namespace taverna_logic.Services;

public class GameService
{
    private const int HandSize = 7;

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
        // колода кончилась: тасуем сброс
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

    // каждую карту кладём столько раз, сколько указано в Amount, и тасуем
    private static Stack<T> BuildDeck<T>(IEnumerable<T> cards, Func<T, int> amount) =>
        Shuffle(cards.SelectMany(c => Enumerable.Repeat(c, amount(c))));

    private static Stack<T> Shuffle<T>(IEnumerable<T> cards)
    {
        var array = cards.ToArray();
        Random random = new Random();
        random.Shuffle(array);
        return new Stack<T>(array);
    }
    
    public bool CanUse(CharacterCard card, SessionContext ctx, Player player)
    {
        if (card.CardType.HasFlag(CardType.Action) &&
            (player != ctx.CurrentPlayer || ctx.Phase != Phase.Action))
            return false;

        return card.CanPlay(ctx, player);
    }

    public void PlayAction(SessionContext ctx, int handIndex, int? targetIndex = null)
    {
        if (ctx.Phase != Phase.Action)
            throw new InvalidOperationException("Сейчас не этап действия");

        var player = ctx.CurrentPlayer;
        if (handIndex < 0 || handIndex >= player.Hand.Count)
            throw new ArgumentException("Нет такой карты");

        var card = player.Hand[handIndex];
        if (!card.CardType.HasFlag(CardType.Action) || !CanUse(card, ctx, player))
            throw new InvalidOperationException("Эту карту сейчас сыграть нельзя");

        Player? target = null;
        if (card.RequiresTarget)
        {
            target = ctx.Players.FirstOrDefault(p => p.Index == targetIndex);
            if (target is null || target == player || target.IsOut)
                throw new ArgumentException("Нужно выбрать другого игрока");
        }

        player.Hand.RemoveAt(handIndex);
        card.Play(ctx, player, target);
        player.Discard.Push(card);

        ctx.Phase = Phase.OrderDrink;
        
        CheckEliminations(ctx);
        if (ctx.CurrentPlayer.IsOut) EndTurn(ctx);
    }

    public void SkipAction(SessionContext ctx)
    {
        if (ctx.Phase != Phase.Action)
            throw new InvalidOperationException("Сейчас не этап действия");

        ctx.Phase = Phase.OrderDrink;
    }
    
    public List<CharacterCard> GetPlayable(SessionContext ctx, Player p) =>
        p.Hand.Where(c => CanUse(c, ctx, p)).ToList();
    
    
        //сброс и добор - этап 1
    public void DiscardAndDraw(SessionContext ctx, IReadOnlyCollection<int> handIndexes)
    {
        if (ctx.Phase != Phase.DiscardAndDraw)
            throw new InvalidOperationException("Сейчас не этап сброса и добора");

        var player = ctx.CurrentPlayer;

        // сначала проверяем всё, потом меняем
        if (handIndexes.Distinct().Count() != handIndexes.Count ||
            handIndexes.Any(i => i < 0 || i >= player.Hand.Count))
            throw new ArgumentException("Неверные номера карт");

        // с конца, чтобы номера не съезжали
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
    
    public void OrderDrink(SessionContext ctx, int targetIndex)
    {
        if (ctx.Phase != Phase.OrderDrink)
            throw new InvalidOperationException("Сейчас не этап заказа выпивки");

        var target = ctx.Players.FirstOrDefault(p => p.Index == targetIndex);
        if (target is null || target == ctx.CurrentPlayer || target.IsOut)
            throw new ArgumentException("Нужно выбрать другого игрока");

        target.DrinkMe.Push(TakeDrink(ctx));
        ctx.Phase = Phase.Drink;
        
        CheckEliminations(ctx);
        if (ctx.CurrentPlayer.IsOut) EndTurn(ctx);
    }

// берёт верхнюю карту выпивки; пригодится ещё для "прицепов" и пьянок
    private DrinkCard TakeDrink(SessionContext ctx)
    {
        var table = ctx.Table;

        if (table.DrinkDeck.Count == 0)
        {
            foreach (var p in ctx.Players.Where(p => !p.IsOut))
                p.Gold = Math.Max(0, p.Gold - 1);

            table.DrinkDeck = Shuffle(table.DrinkDiscard);
            table.DrinkDiscard.Clear();
        }

        return table.DrinkDeck.Pop();
    }
    
    public void Carouse(SessionContext ctx)
{
    if (ctx.Phase != Phase.Drink)
        throw new InvalidOperationException("Сейчас не этап кутежа");

    var player = ctx.CurrentPlayer;

    if (player.DrinkMe.Count == 0)
        player.Alcohol = Math.Max(0, player.Alcohol - 1);
    else
    {
        var card = player.DrinkMe.Pop();

        if (card.IsEvent)
        {
            ctx.Table.DrinkDiscard.Push(card);
            RunEvent(ctx, card.Event);
        }
        else
            Apply(player, Reveal(ctx, card, () => FromStack(player.DrinkMe)));
    }

    CheckEliminations(ctx);
    EndTurn(ctx);
}

// складывает выпивку вместе со всеми "прицепами" и отправляет карты в сброс
private (int Alcohol, int Fortitude) Reveal(SessionContext ctx, DrinkCard card, Func<DrinkCard?> next)
{
    int alcohol = card.Alcohol, fortitude = card.FortitudeChange;
    ctx.Table.DrinkDiscard.Push(card);

    var current = card;
    while (current.HasChaser)
    {
        var chaser = next();
        if (chaser is null) break;

        ctx.Table.DrinkDiscard.Push(chaser);
        if (chaser.IsEvent) break;   // пьянка вместо прицепа не действует

        alcohol += chaser.Alcohol;
        fortitude += chaser.FortitudeChange;
        current = chaser;
    }

    return (alcohol, fortitude);
}

private static DrinkCard? FromStack(Stack<DrinkCard> stack) =>
    stack.Count > 0 ? stack.Pop() : null;

private static void Apply(Player p, (int Alcohol, int Fortitude) drink)
{
    p.Alcohol = Math.Clamp(p.Alcohol + drink.Alcohol, 0, 20);
    p.Fortitude = Math.Clamp(p.Fortitude + drink.Fortitude, 0, 20);
}

private void RunEvent(SessionContext ctx, DrinkEvent kind)
{
    // все, кто в игре, начиная с того, чей ход
    var players = Enumerable.Range(0, ctx.Players.Count)
        .Select(i => ctx.Players[(ctx.CurrentIndex + i) % ctx.Players.Count])
        .Where(p => !p.IsOut)
        .ToList();

    switch (kind)
    {
        case DrinkEvent.RoundForAll:
            var card = TakeDrink(ctx);
            while (card.IsEvent)
            {
                ctx.Table.DrinkDiscard.Push(card);
                card = TakeDrink(ctx);
            }
            var drink = Reveal(ctx, card, () => TakeDrink(ctx));
            foreach (var p in players) Apply(p, drink);
            break;

        case DrinkEvent.BottomsUp:
            foreach (var p in players)
            {
                var own = FromStack(p.DrinkMe);
                if (own is null) continue;

                if (own.IsEvent) ctx.Table.DrinkDiscard.Push(own);
                else Apply(p, Reveal(ctx, own, () => FromStack(p.DrinkMe)));
            }
            break;

        case DrinkEvent.DrinkingContest:
            Contest(ctx, players);
            break;
    }
}

private void Contest(SessionContext ctx, List<Player> players)
{
    var contenders = players;

    while (contenders.Count > 1)
    {
        var results = new List<(Player Player, int Strength)>();

        foreach (var p in contenders)
        {
            var card = TakeDrink(ctx);
            if (card.IsEvent)
            {
                ctx.Table.DrinkDiscard.Push(card);
                results.Add((p, 0));
                continue;
            }

            var drink = Reveal(ctx, card, () => TakeDrink(ctx));
            Apply(p, drink);
            results.Add((p, Math.Max(0, drink.Alcohol)));
        }

        var best = results.Max(r => r.Strength);
        contenders = results.Where(r => r.Strength == best).Select(r => r.Player).ToList();

        // при ничьей дальше идут только те, кто не отключился
        if (contenders.Count > 1)
            contenders = contenders.Where(p => p.Alcohol < p.Fortitude).ToList();
    }

    if (contenders.Count == 0) return;

    var winner = contenders[0];
    foreach (var p in players.Where(p => p != winner))
    {
        var paid = Math.Min(p.Gold, 1);
        p.Gold -= paid;
        winner.Gold += paid;
    }
}

private void CheckEliminations(SessionContext ctx)
{
    var active = ctx.Players.Where(p => !p.IsOut).ToList();
    var passedOut = active.Where(p => p.Alcohol >= p.Fortitude).ToList();
    var others = active.Except(passedOut).ToList();

    // золото отключившегося: половина (вверх) трактиру, остальное поровну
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

    ctx.Phase = Phase.DiscardAndDraw;
}
}