namespace taverna_logic;

public enum DrinkEvent
{
    None, 
    RoundForAll,
    DrinkingContest,
    BottomsUp 
}
public class DrinkCard : Card
{
    public int Alcohol { get; init; }
    public int FortitudeChange { get; init; }
    public bool HasChaser { get; init; }
    public bool IsEvent { get; init; }
}