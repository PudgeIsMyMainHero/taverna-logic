namespace taverna_logic.Services;

public class DrinkRules
{
    public static Stack<T> Shuffle<T>(IEnumerable<T> cards)
    {
        var array = cards.ToArray();
        Random.Shared.Shuffle(array);
        return new Stack<T>(array);
    }

    // верхняя карта общей колоды выпивки; кончилась - все платят таверне и сброс тасуется
    public static DrinkCard TakeDrink(SessionContext ctx)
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
}