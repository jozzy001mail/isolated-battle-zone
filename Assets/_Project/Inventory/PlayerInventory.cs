// Isolated: Battle Zone — Player inventory
// Server-authoritative inventory. Weapon slots, ammo, armor, helmet,
// backpack and consumables are networked so the server (and anti-cheat)
// always sees the true state.
// Slots: 2 primary weapons + 1 secondary (pistol). Backpack level sets
// the consumable/attachment slot count. Healing is a timed channel.

using System.Collections.Generic;
using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Weapons;
using UnityEngine;

namespace IsolatedBattleZone.Inventory
{
    [RequireComponent(typeof(NetworkObject))]
    public class PlayerInventory : NetworkBehaviour
    {
        [Header("Backpack")]
        [SerializeField] private int baseSlots = 10;
        [SerializeField] private int[] backpackExtraSlots = { 0, 5, 10, 15 };

        // --- Networked state ---
        /// <summary>Weapon ids: [0] primary 1, [1] primary 2, [2] secondary.</summary>
        [Networked, Capacity(3)]
        public NetworkArray<int> WeaponSlots { get; }

        [Networked]
        public int ActiveWeaponSlot { get; set; }

        /// <summary>Ammo counts keyed by (int)AmmoType.</summary>
        [Networked, Capacity(6)]
        public NetworkDictionary<int, int> Ammo { get; }

        /// <summary>Item ids in the backpack (stacks counted separately).</summary>
        [Networked, Capacity(30)]
        public NetworkArray<int> BackpackItems { get; }

        [Networked]
        public int BackpackLevel { get; set; }

        [Networked]
        public float ArmorPoints { get; set; }

        [Networked]
        public float HelmetPoints { get; set; }

        [Networked]
        public TickTimer HealTimer { get; set; }

        [Networked]
        public int HealingItemId { get; set; }

        // Local item database (Editor: assign ItemData assets; runtime fallback
        // uses the string id only).
        [SerializeField] private List<ItemData> itemDatabase = new List<ItemData>();

        private Player.PlayerHealth _health;
        private WeaponController _weapon;

        public int MaxBackpackSlots => baseSlots +
            (BackpackLevel >= 0 && BackpackLevel < backpackExtraSlots.Length
                ? backpackExtraSlots[BackpackLevel] : 0);

        public int ActiveWeaponId =>
            ActiveWeaponSlot >= 0 && ActiveWeaponSlot < 3 ? WeaponSlots[ActiveWeaponSlot] : 0;

        public override void Spawned()
        {
            _health = GetComponent<Player.PlayerHealth>();
            _weapon = GetComponent<WeaponController>();
            if (Object.HasStateAuthority)
            {
                ActiveWeaponSlot = 0;
                BackpackLevel = 0;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority) return;
            if (HealTimer.Expired(Runner) && HealingItemId != 0)
                FinishHealing();
        }

        // ---------------------------------------------------------------- ammo

        public int GetAmmo(AmmoType type)
        {
            return Ammo.TryGet((int)type, out int count) ? count : 0;
        }

        public void AddAmmo(AmmoType type, int amount)
        {
            if (!Object.HasStateAuthority) return;
            Ammo.Set((int)type, GetAmmo(type) + amount);
            GameEvents.RaiseLocalInventoryChanged();
        }

        public void ConsumeAmmo(AmmoType type, int amount)
        {
            if (!Object.HasStateAuthority) return;
            Ammo.Set((int)type, Mathf.Max(0, GetAmmo(type) - amount));
        }

        // ---------------------------------------------------------------- weapons

        public bool AddWeapon(int weaponId)
        {
            if (!Object.HasStateAuthority) return false;
            WeaponCategory category = WeaponDatabase.CategoryOf(weaponId);
            int slot = category == WeaponCategory.Pistol ? 2
                : (WeaponSlots[0] == 0 ? 0 : WeaponSlots[1] == 0 ? 1 : -1);
            if (slot < 0) return false; // no free slot

            WeaponSlots.Set(slot, weaponId);
            if (ActiveWeaponSlot == slot || WeaponSlots[ActiveWeaponSlot] == 0)
                EquipSlot(slot);
            GameEvents.RaiseLocalInventoryChanged();
            return true;
        }

        public void EquipSlot(int slot)
        {
            if (!Object.HasStateAuthority) return;
            if (slot < 0 || slot > 2 || WeaponSlots[slot] == 0) return;
            ActiveWeaponSlot = slot;
            _weapon?.EquipWeapon(WeaponSlots[slot], startLoaded: false);
        }

        /// <summary>Cycle to the next occupied weapon slot. Returns the weapon id, or 0.</summary>
        public int CycleWeaponSlot(int direction)
        {
            if (!Object.HasStateAuthority) return 0;
            for (int i = 1; i <= 3; i++)
            {
                int slot = (ActiveWeaponSlot + direction * i + 3) % 3;
                if (WeaponSlots[slot] != 0)
                {
                    EquipSlot(slot);
                    return WeaponSlots[slot];
                }
            }
            return 0;
        }

        // ---------------------------------------------------------------- items

        public bool AddItem(ItemData item, int count = 1)
        {
            if (!Object.HasStateAuthority || item == null) return false;

            switch (item.Type)
            {
                case ItemType.Ammo:
                    AddAmmo(item.AmmoType, item.AmmoPerPickup * count);
                    return true;
                case ItemType.Armor:
                    ArmorPoints = Mathf.Min(100f, ArmorPoints + item.ArmorPoints);
                    _health?.AddArmor(item.ArmorPoints);
                    return true;
                case ItemType.Helmet:
                    HelmetPoints = Mathf.Min(100f, HelmetPoints + item.ArmorPoints);
                    return true;
                case ItemType.Backpack:
                    BackpackLevel = Mathf.Min(3, BackpackLevel + 1);
                    return true;
                default:
                    return AddToBackpack(item, count);
            }
        }

        private bool AddToBackpack(ItemData item, int count)
        {
            int used = CountBackpackItems();
            if (used + count > MaxBackpackSlots) return false;
            for (int i = 0; i < count; i++)
            {
                int slot = FindFreeBackpackSlot();
                if (slot < 0) return false;
                // Store a STABLE hash of the item id, not GetInstanceID():
                // instance ids differ per client and are not network-safe.
                BackpackItems.Set(slot, StableId(item.ItemId));
            }
            GameEvents.RaiseLocalInventoryChanged();
            return true;
        }

        /// <summary>FNV-1a 32-bit hash — stable across processes and clients,
        /// unlike string.GetHashCode().</summary>
        public static int StableId(string text)
        {
            unchecked
            {
                uint hash = 2166136261u;
                foreach (char c in text)
                {
                    hash ^= c;
                    hash *= 16777619u;
                }
                return (int)hash;
            }
        }

        private int CountBackpackItems()
        {
            int n = 0;
            for (int i = 0; i < BackpackItems.Length; i++)
                if (BackpackItems[i] != 0) n++;
            return n;
        }

        private int FindFreeBackpackSlot()
        {
            for (int i = 0; i < BackpackItems.Length; i++)
                if (BackpackItems[i] == 0) return i;
            return -1;
        }

        // ---------------------------------------------------------------- healing

        public void StartHealing(int itemStableId, ItemData item)
        {
            if (!Object.HasStateAuthority) return;
            if (item == null || item.Type != ItemType.Healing) return;
            if (HealingItemId != 0) return; // already healing
            HealingItemId = itemStableId;
            _healingAmount = item.HealAmount;
            HealTimer = TickTimer.CreateFromSeconds(Runner, item.UseTime);
        }

        private void FinishHealing()
        {
            HealingItemId = 0;
            _health?.Heal(_healingAmount);
            _healingAmount = 0f;
            GameEvents.RaiseLocalInventoryChanged();
        }

        public void CancelHealing()
        {
            if (!Object.HasStateAuthority) return;
            HealingItemId = 0;
        }

        public ItemData FindItemData(int stableId)
        {
            foreach (var item in itemDatabase)
                if (item != null && StableId(item.ItemId) == stableId) return item;
            return null;
        }

        // Healing amount for the in-progress channel (server-side only).
        private float _healingAmount;
    }
}
