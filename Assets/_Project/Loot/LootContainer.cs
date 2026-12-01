// Isolated: Battle Zone — Loot container
// A networked, openable container (crate, locker, supply drop). The server
// rolls its contents at spawn from a LootTable; a player who interacts
// with it receives the contents in their inventory.
// Inspector setup: prefab with NetworkObject + this script + a collider
// (trigger or solid) on the interact layer. Assign a LootTable and the
// container tier; the lid Animator is optional.

using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Inventory;
using UnityEngine;

namespace IsolatedBattleZone.Loot
{
    [RequireComponent(typeof(NetworkObject))]
    public class LootContainer : NetworkBehaviour, IInteractable, ILootable
    {
        [Header("Loot")]
        [SerializeField] private LootTable lootTable;
        [SerializeField] private ItemRarity maxRarity = ItemRarity.Rare;
        [SerializeField] private int seed = -1; // -1 = random at spawn

        [Header("Presentation")]
        [SerializeField] private Animator lidAnimator;
        [SerializeField] private string openTrigger = "Open";

        [Networked]
        public bool IsOpened { get; set; }

        /// <summary>Rolled contents, as stable item ids / weapon ids. Kept on the
        /// server; clients only need to know the container is opened.</summary>
        [Networked, Capacity(8)]
        public NetworkArray<int> ContainedItemIds { get; }

        [Networked, Capacity(8)]
        public NetworkArray<int> ContainedWeaponIds { get; }

        public bool IsLooted => IsOpened;
        public string InteractionPrompt => IsOpened ? "Already looted" : "Open container";

        public override void Spawned()
        {
            if (Object.HasStateAuthority && !IsOpened)
                RollLoot();
        }

        public void RollLoot()
        {
            if (lootTable == null) return;
            var rng = seed >= 0 ? new System.Random(seed) : new System.Random();
            RolledLoot[] rolled = lootTable.RollLoot(rng, maxRarity);
            for (int i = 0; i < rolled.Length && i < 8; i++)
            {
                if (rolled[i].Item != null)
                    ContainedItemIds.Set(i, PlayerInventory.StableId(rolled[i].Item.ItemId));
                if (rolled[i].Weapon != null)
                    ContainedWeaponIds.Set(i, rolled[i].Weapon.WeaponId);
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            if (IsOpened) return false;
            var health = interactor.GetComponent<Player.PlayerHealth>();
            return health != null && health.IsAlive;
        }

        public void Interact(GameObject interactor)
        {
            if (!Object.HasStateAuthority) return;
            if (IsOpened) return;

            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null) return;

            // Grant everything that fits; overflow stays in the container.
            for (int i = 0; i < ContainedItemIds.Length; i++)
            {
                int itemId = ContainedItemIds[i];
                if (itemId == 0) continue;
                ItemData item = inventory.FindItemData(itemId);
                if (item == null) continue;
                if (inventory.AddItem(item, 1))
                    ContainedItemIds.Set(i, 0);
            }
            for (int i = 0; i < ContainedWeaponIds.Length; i++)
            {
                int weaponId = ContainedWeaponIds[i];
                if (weaponId == 0) continue;
                if (inventory.AddWeapon(weaponId))
                    ContainedWeaponIds.Set(i, 0);
            }

            IsOpened = true;
            if (lidAnimator != null)
                lidAnimator.SetTrigger(openTrigger);
        }
    }
}
