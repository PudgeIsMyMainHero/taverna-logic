using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic;

[Flags]
public enum CardType
{
    None      = 0,
    Action    = 1,
    Always    = 2,
    Sometimes = 4,
    Gambling  = 8,
    Cheating  = 16
}

public enum CharacterType { Deirdre, Fiona, Zot, Gerki }

// что карта меняет у того, на кого действует
[Flags]
public enum Effect { None = 0, Fortitude = 1, Alcohol = 2, Gold = 4, DrinkChange = 8 }

// роль карты в раунде азарта
public enum GambleRole { None, Start, Raise, EndsRound, Control, WinningHand, Kick }

public class CharacterCard : Card
{
    public CardType CardType { get; init; }
    public CharacterType Owner { get; init; }
    public bool RequiresTarget { get; init; }
    public bool CanTargetSelf { get; init; }      // цель может быть и сам игрок
    public Effect Affects { get; init; }
    public GambleRole Role { get; init; }

    public Func<SessionContext, Player, bool> CanPlay { get; init; } = (_, _) => true;
    public Action<SessionContext, Player, Player?> Play { get; init; } = (_, _, _) => { };
}