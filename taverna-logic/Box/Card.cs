namespace taverna_logic;

public abstract class Card
{
    public string Name { get; init; }
    public string Description { get; init; }
    public int Amount { get; init; } = 1;
    public string ImagePath { get; init; }
}