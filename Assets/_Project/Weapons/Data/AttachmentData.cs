// Isolated: Battle Zone — Attachment data (ScriptableObject)
// Attachments modify a weapon's effective stats multiplicatively.
// The WeaponController recomputes effective stats whenever attachments change.

using UnityEngine;

namespace IsolatedBattleZone.Weapons
{
    public enum AttachmentSlot
    {
        Muzzle,
        Barrel,
        Optic,
        Stock,
        Grip,
        Magazine,
        Underbarrel,
        Laser
    }

    [CreateAssetMenu(menuName = "Isolated/Attachment Data", fileName = "AttachmentData")]
    public class AttachmentData : ScriptableObject
    {
        [Header("Identity")]
        public string AttachmentId = "att_muzzle_brake";
        public string DisplayName = "Muzzle Brake";
        public AttachmentSlot Slot = AttachmentSlot.Muzzle;

        [Header("Stat multipliers (1 = no change)")]
        public float DamageMultiplier = 1f;
        public float RecoilMultiplier = 1f;
        public float SpreadMultiplier = 1f;
        public float FireRateMultiplier = 1f;
        public float ReloadTimeMultiplier = 1f;
        public float AdsSpeedMultiplier = 1f;
        public float RangeMultiplier = 1f;

        [Header("Flat bonuses")]
        public int MagazineBonus = 0;

        [Header("Presentation (Editor-assigned)")]
        public GameObject AttachmentPrefab;
        public Sprite Icon;
    }
}
