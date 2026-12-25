using taverna_logic.Services;

namespace taverna_logic.Models;

public enum PendingKind { Card, Drink, Gold, Bet, Result }

// одна порция выпивки: у разделённой выпивки их две
public class DrinkShare
{
    public required Player Drinker { get; set; }
    public int Alcohol { get; set; }
    public int Fortitude { get; set; }
    public bool Ignored { get; set; }
}

// то, на что сейчас можно ответить картами "иногда" и "всегда"
public class PendingEvent
{
    public required PendingKind Kind { get; init; }
    public Player? Source { get; init; }             // кто сыграл карту или вскрыл выпивку
    public Player? Target { get; init; }             // выбранная цель карты
    public CharacterCard? Card { get; init; }        // сыгранная карта
    public bool IsEvent { get; init; }               // выпивка оказалась пьянкой

    public List<Player> Affected { get; } = new();   // на кого действует
    public List<DrinkShare> Shares { get; } = new(); // для выпивки

    public bool Cancelled { get; set; }
    public HashSet<Player> IgnoredBy { get; } = new();
    public HashSet<Player> TavernPays { get; } = new();   // за них платит таверна

    // --- окно ответов ---
    public List<Player> Order { get; } = new();      // кто отвечает и в каком порядке
    public HashSet<Player> Passed { get; } = new();  // кто спасовал
    public Action<SessionContext>? Resolve { get; set; }  // эффект, когда все спасовали
    public Action<SessionContext>? Then { get; set; }     // что делать дальше (только у корня цепочки)
    public bool Chained { get; set; }                     // эффект открыл продолжение
    public Damage? DamageAtPlay { get; set; }             // какой урон был, когда сыграли карту

    public bool Hits(Player p) => Affected.Contains(p) && !IgnoredBy.Contains(p);

    public void AddShare(Player drinker, int alcohol, int fortitude)
    {
        Shares.Add(new DrinkShare { Drinker = drinker, Alcohol = alcohol, Fortitude = fortitude });
        Affected.Add(drinker);
    }

    public static PendingEvent ForCard(SessionContext ctx, CharacterCard card, Player source, Player? target)
    {
        var e = new PendingEvent { Kind = PendingKind.Card, Source = source, Card = card, Target = target };

        if (card.RequiresTarget && target != null)
            e.Affected.Add(target);
        else
            e.Affected.AddRange(ctx.Players.Where(p => p != source && !p.IsOut));

        return e;
    }

    public static PendingEvent ForDrink(Player drinker, Player source, int alcohol, int fortitude)
    {
        var e = new PendingEvent { Kind = PendingKind.Drink, Source = source };
        e.AddShare(drinker, alcohol, fortitude);
        return e;
    }
}

public class GamblingRound
{
    public List<Player> Players { get; } = new();
    public HashSet<Player> Left { get; } = new();    // вышли из раунда
    public Player? Leader { get; set; }              // у кого перевес
    public int Pot { get; set; }                     // золото на кону
    public bool Finished { get; set; }
    public bool EndedByTips { get; set; }            // закончен картой "чаевые"
    public Player? Winner { get; set; }

    public Player? Turn { get; set; }                // чей сейчас ход в раунде
    public HashSet<Player> Passed { get; } = new();  // кто спасовал после последнего контроля
    public Player? Last { get; set; }                // кто ходил последним
    public GambleRole LastRole { get; set; }         // какая карта дала контроль (WinningHand - особая)
    public bool Ended { get; set; }                  // раунд уже закрывается
    public Action<SessionContext>? Then { get; set; } // что делать после раунда
}

// кто и кому только что снизил Стойкость
public class Damage
{
    public required Player Attacker { get; init; }
    public List<Player> Victims { get; } = new();
}