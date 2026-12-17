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
    }

// берёт верхнюю карту выпивки; пригодится ещё для "прицепов" и пьянок
    private DrinkCard TakeDrink(SessionContext ctx)
    {
        var table = ctx.Table;

        if (table.DrinkDeck.Count == 0)
        {
            foreach (var p in ctx.Players.Where(p => !p.IsOut))
                p.Gold--;

            table.DrinkDeck = Shuffle(table.DrinkDiscard);
            table.DrinkDiscard.Clear();
        }

        return table.DrinkDeck.Pop();
    }
    
    
}