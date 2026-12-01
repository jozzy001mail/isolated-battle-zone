// Isolated: Battle Zone — Shared enums
// Enums used across more than one system live here so no system has to
// reference another system's namespace for a shared concept.

namespace IsolatedBattleZone.Core
{
    /// <summary>Loot / cosmetic rarity ladder. Drives loot-table weights,
    /// inventory icon colour and store pricing.</summary>
    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4,
        Mythic = 5
    }

    /// <summary>Squad slot identifier. 0 = solo / no squad.</summary>
    public enum SquadId
    {
        None = 0,
        Squad1 = 1,
        Squad2 = 2,
        Squad3 = 3,
        Squad4 = 4
    }
}
