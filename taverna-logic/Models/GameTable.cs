namespace taverna_logic.Models;

public class GameTable
{
    public Stack<DrinkCard> DrinkDeck { get; set; } = new();
    public Stack<DrinkCard> DrinkDiscard { get; } = new();
    
}