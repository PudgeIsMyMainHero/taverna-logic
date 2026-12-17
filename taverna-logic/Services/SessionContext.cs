using taverna_logic.Models;

namespace taverna_logic.Services;

public enum Phase 
{ 
    DiscardAndDraw, 
    Action, 
    OrderDrink, 
    Drink 
}

public class SessionContext
{
    public List<Player> Players { get; } = new();
    public GameTable Table { get; } = new();   // выпивка и её сброс

    public int CurrentIndex { get; set; }      // кто ходит
    public Phase Phase { get; set; }           // этап хода

    public Player CurrentPlayer => Players[CurrentIndex];

    public bool IsGameOver => Players.Count(p => !p.IsOut) <= 1;
}