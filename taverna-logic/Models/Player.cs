namespace taverna_logic.Models;

public class Player
{
    public int Index { get; init; }              // порядок хода
    public string Name { get; init; }
    public CharacterType Character { get; init; }

    public int Fortitude { get; set; } = 20;              // стойкость
    public int Alcohol { get; set; }                      // опьянение
    public int Gold { get; set; } = 10;

    public List<CharacterCard> Hand { get; } = new();     // рука
    public Stack<CharacterCard> Deck { get; set; } = new();
    public Stack<CharacterCard> Discard { get; } = new(); // сброс
    public Stack<DrinkCard> DrinkMe { get; } = new();     // "Выпей меня!"

    public bool IsOut => Gold <= 0 || Alcohol >= Fortitude;
}