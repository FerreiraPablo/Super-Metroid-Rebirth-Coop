using Engine.Actors;
using Game.Data;

namespace Game;

/// <summary>
/// How Samus is given energy back by her gunship and by a crystal flash: her energy takes what it has room for, and
/// what it has no room for goes to her reserve tanks, as far as they hold, on the same update. Nothing of it is lost
/// while the reserves have room.
/// </summary>
public static class EnergyRestore
{
    /// <summary>Gives <paramref name="amount"/> of energy to <paramref name="who"/>: to their energy first, each to its
    /// own capacity where they keep one, and what it has no room for to their reserves.</summary>
    /// <param name="who">The player given to.</param>
    /// <param name="amount">How much is given; what neither has room for is lost.</param>
    public static void Give(Player who, int amount)
    {
        ArgumentNullException.ThrowIfNull(who);
        int taken = who.AddEnergy(amount);
        if (taken < amount)
            who.Inventory.Add(Amounts.ReserveEnergy, amount - taken);
    }
}
