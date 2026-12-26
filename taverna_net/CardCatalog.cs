using taverna_logic;
using taverna_logic.Data;

namespace taverna_net;

// карта по сети - это пара байт: персонаж и номер в списке DataSeed
public static class CardCatalog
{
    private static readonly Dictionary<CharacterCard, (byte, byte)> ids = new();
    private static readonly Dictionary<DrinkCard, byte> drinkIds = new();
    private static readonly Dictionary<CharacterType, List<CharacterCard>> lists = new()
    {
        [CharacterType.Fiona] = DataSeed.Fiona,
        [CharacterType.Zot] = DataSeed.Zot,
        [CharacterType.Gerki] = DataSeed.Gerki,
        [CharacterType.Deirdre] = DataSeed.Deirdre,
    };

    static CardCatalog()
    {
        foreach (var (ch, list) in lists)
            for (int i = 0; i < list.Count; i++)
                ids[list[i]] = ((byte)ch, (byte)i);

        for (int i = 0; i < DataSeed.Drinks.Count; i++)
            drinkIds[DataSeed.Drinks[i]] = (byte)i;
    }

    public static byte IdOfDrink(DrinkCard card) => drinkIds[card];

    public static DrinkCard GetDrink(byte index) => DataSeed.Drinks[index];

    public static (byte Character, byte Index) IdOf(CharacterCard card) => ids[card];

    public static CharacterCard Get(byte character, byte index) => lists[(CharacterType)character][index];
}