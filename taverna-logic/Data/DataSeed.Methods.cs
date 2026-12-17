using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    private static void DecreaseFortitude(Player player, int amount) =>
        player.Fortitude = Math.Max(0, player.Fortitude - amount);

    
    private static bool NotYet(SessionContext ctx, Player player) => false; // TODO


    private static int Pay(Player player, int amount)
    {
        var paid = Math.Min(player.Gold, amount);
        player.Gold -= paid;
        return paid;
    }
}