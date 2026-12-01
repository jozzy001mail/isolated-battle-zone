// Isolated: Battle Zone — Item data (ScriptableObject)
// One ItemData asset per item type: ammo, armor, helmets, backpacks,
// healing, tactical equipment and attachments. Weapons use WeaponData;
// everything else uses this.
// Inspector setup: Right-click > Create > Isolated > Item Data.

using IsolatedBattleZone.Core;
using UnityEngine;

namespace IsolatedBattleZone.Inventory
{
    public enum ItemType
    {
        Ammo,
        Armor,
        Helmet,
        Backpack,
        Healing,
        Tactical,
        Attachment,
        Blueprint
    }

    [CreateAssetMenu(menuName = "Isolated/Item Data", fileName = "ItemData")]
    public class ItemData : ScriptableObject
    {
        [Header("Identity")]
        public string ItemId = "item_bandage";
        public string DisplayName = "Bandage";
        public ItemType Type = ItemType.Healing;
        public ItemRarity Rarity = ItemRarity.Common;

        [Header("Stacking")]
        public int MaxStack = 5;
        public float Weight = 0.2f;

        [Header("Presentation (Editor-assigned)")]
        public Sprite Icon;
        public GameObject WorldPrefab;

        [Header("Healing (ItemType.Healing only)")]
        public float HealAmount = 25f;
        public float UseTime = 3f;

        [Header("Armor (ItemType.Armor / Helmet only)")]
        public float ArmorPoints = 50f;

        [Header("Backpack (ItemType.Backpack only)")]
        public int ExtraSlots = 5;

        [Header("Ammo (ItemType.Ammo only)")]
        public Weapons.AmmoType AmmoType = Weapons.AmmoType.Light;
        public int AmmoPerPickup = 30;

        [Header("Attachment (ItemType.Attachment only)")]
        public Weapons.AttachmentData Attachment;
    }
}
