// Isolated: Battle Zone — Loot table (ScriptableObject)
// Weighted loot entries. The server rolls against a table when a container
// spawns; weights are relative (they do not need to sum to 1).
// Inspector setup: Right-click > Create > Isolated > Loot Table. One table
// per tier (e.g. LootTable_Ground, LootTable_Military, LootTable_SupplyDrop).

using System;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Inventory;
using IsolatedBattleZone.Weapons;
using UnityEngine;

namespace IsolatedBattleZone.Loot
{
    [Serializable]
    public struct LootEntry
    {
        [Tooltip("Item granted by this entry (ammo, armor, healing, ...). Leave null for weapon-only entries.")]
        public ItemData Item;

        [Tooltip("Weapon granted by this entry. Leave null for item-only entries.")]
        public WeaponData Weapon;

        [Tooltip("Relative weight in the roll. Higher = more common.")]
        public float Weight;

        public int MinCount;
        public int MaxCount;

        [Tooltip("Rarity gate: the entry only rolls when the container tier allows this rarity or lower.")]
        public ItemRarity MinRarity;
    }

    [Serializable]
    public struct RolledLoot
    {
        public ItemData Item;
        public WeaponData Weapon;
        public int Count;
    }

    [CreateAssetMenu(menuName = "Isolated/Loot Table", fileName = "LootTable")]
    public class LootTable : ScriptableObject
    {
        [Tooltip("How many entries a container rolls from this table.")]
        public int RollsPerContainer = 3;

        public LootEntry[] Entries = Array.Empty<LootEntry>();

        /// <summary>Rolls loot for one container. Server-side only.</summary>
        public RolledLoot[] RollLoot(System.Random rng, ItemRarity maxRarity)
        {
            var results = new RolledLoot[RollsPerContainer];
            for (int i = 0; i < RollsPerContainer; i++)
                results[i] = RollOne(rng, maxRarity);
            return results;
        }

        private RolledLoot RollOne(System.Random rng, ItemRarity maxRarity)
        {
            float total = 0f;
            foreach (var e in Entries)
            {
                if (e.MinRarity > maxRarity) continue;
                if (e.Item == null && e.Weapon == null) continue;
                total += e.Weight;
            }
            if (total <= 0f) return default;

            float pick = (float)rng.NextDouble() * total;
            foreach (var e in Entries)
            {
                if (e.MinRarity > maxRarity) continue;
                if (e.Item == null && e.Weapon == null) continue;
                pick -= e.Weight;
                if (pick <= 0f)
                {
                    return new RolledLoot
                    {
                        Item = e.Item,
                        Weapon = e.Weapon,
                        Count = rng.Next(e.MinCount, Math.Max(e.MinCount + 1, e.MaxCount + 1))
                    };
                }
            }
            return default;
        }
    }
}
