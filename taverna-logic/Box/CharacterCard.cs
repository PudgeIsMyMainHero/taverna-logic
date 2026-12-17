using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic;
[Flags]
    public enum CardType
    {
        Action,
        Always, 
        Sometimes,
        Gambling,
        Cheating
    }

    public enum CharacterType
    {
        Deirdre, 
        Fiona,
        Zot,
        Gerki
    }

    public class CharacterCard : Card
    {
        public CardType CardType { get; init; }
        public CharacterType Owner { get; init; }
        public bool RequiresTarget  { get; init; }
        

        public Func<SessionContext, Player, bool> CanPlay { get; init; } = (_, _) => true;
        public Action<SessionContext, Player, Player?> Play { get; init; } = (_, _, _) => { };
    }