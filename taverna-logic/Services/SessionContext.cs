using taverna_logic.Models;

namespace taverna_logic.Services;

public enum Phase { DiscardAndDraw, Action, OrderDrink, Drink, Gambling }

public class SessionContext
{
    public List<Player> Players { get; } = new();
    public GameTable Table { get; } = new();

    public int CurrentIndex { get; set; }
    public Phase Phase { get; set; }
    public Player CurrentPlayer => Players[CurrentIndex];
    public bool IsGameOver => Players.Count(p => !p.IsOut) <= 1;

    // на что сейчас можно ответить (верх стека - последнее событие)
    public Stack<PendingEvent> Stack { get; } = new();
    public PendingEvent? Top => Stack.Count > 0 ? Stack.Peek() : null;

    public GamblingRound? Gambling { get; set; }
    public Queue<Player> ForcedDrinks { get; } = new();   // кто должен вскрыть выпивку
    public Player? DrinkRoundBy { get; set; }             // карта просит: каждый вскрывает свою выпивку
    public CharacterCard? LastPlayed { get; set; }       // последняя сыгранная карта (остаётся на столе)
    public Player? LastPlayedBy { get; set; }
    public List<DrinkCard> RevealedDrinks { get; } = new();   // выпивка, раскрытая последней (вместе с прицепами)
    public Damage? LastDamage { get; set; }               // кто кому только что снизил Стойкость
}