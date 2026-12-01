// Isolated: Battle Zone — Weapon database (all 16 weapons)
// The single source of truth for weapon stats. These values are what the
// Editor setup script (Editor/ProjectSetup.cs) writes into WeaponData
// ScriptableObject assets, and what the game falls back to at runtime if
// an asset is missing. All names are original; no real-world or
// Call of Duty Mobile weapon names are used.

using System.Collections.Generic;
using UnityEngine;

namespace IsolatedBattleZone.Weapons
{
    public static class WeaponDatabase
    {
        public const int Ar01 = 1;
        public const int Ar07 = 2;
        public const int Ar12 = 3;
        public const int Sg01 = 4;
        public const int Sg08 = 5;
        public const int Sg15 = 6;
        public const int Lmg04 = 7;
        public const int Lmg11 = 8;
        public const int Lmg20 = 9;
        public const int Sr02 = 10;
        public const int Sr09 = 11;
        public const int Sr17 = 12;
        public const int Smg03 = 13;
        public const int Smg10 = 14;
        public const int Smg14 = 15;
        public const int P01 = 16;
        public const int P06 = 17;

        private struct Row
        {
            public int Id; public string Name; public WeaponCategory Category; public FireMode Mode;
            public float Damage; public float Headshot; public float FireRate; public float Recoil;
            public float HipSpread; public float AdsSpread; public int Mag; public float Reload;
            public float FalloffStart; public float FalloffEnd; public float Range; public AmmoType Ammo;
            public int Pellets; public float BoltTime;
        }

        // Balanced for a 100 HP + 100 armor player. TTK at close range ~0.4-0.7s
        // for rifles; shotguns dominate under 10m; snipers one-shot the head.
        private static readonly Row[] Rows =
        {
            new Row { Id = Ar01, Name = "AR-01", Category = WeaponCategory.AssaultRifle, Mode = FireMode.FullAuto, Damage = 24f, Headshot = 1.5f, FireRate = 10f,  Recoil = 0.55f, HipSpread = 2.4f, AdsSpread = 0.35f, Mag = 30, Reload = 2.1f, FalloffStart = 30f, FalloffEnd = 120f, Range = 150f, Ammo = AmmoType.Medium },
            new Row { Id = Ar07, Name = "AR-07", Category = WeaponCategory.AssaultRifle, Mode = FireMode.FullAuto, Damage = 28f, Headshot = 1.5f, FireRate = 8f,   Recoil = 0.75f, HipSpread = 2.8f, AdsSpread = 0.45f, Mag = 25, Reload = 2.3f, FalloffStart = 35f, FalloffEnd = 130f, Range = 160f, Ammo = AmmoType.Medium },
            new Row { Id = Ar12, Name = "AR-12", Category = WeaponCategory.AssaultRifle, Mode = FireMode.Burst,    Damage = 22f, Headshot = 1.6f, FireRate = 9f,   Recoil = 0.45f, HipSpread = 2.0f, AdsSpread = 0.30f, Mag = 30, Reload = 2.0f, FalloffStart = 28f, FalloffEnd = 110f, Range = 140f, Ammo = AmmoType.Medium },
            new Row { Id = Sg01, Name = "SG-01", Category = WeaponCategory.Shotgun,       Mode = FireMode.SemiAuto, Damage = 12f, Headshot = 1.5f, FireRate = 1.2f, Recoil = 1.8f,  HipSpread = 6.0f, AdsSpread = 4.5f,  Mag = 6,  Reload = 2.8f, FalloffStart = 8f,  FalloffEnd = 25f,  Range = 30f,  Ammo = AmmoType.Shells, Pellets = 8 },
            new Row { Id = Sg08, Name = "SG-08", Category = WeaponCategory.Shotgun,       Mode = FireMode.SemiAuto, Damage = 14f, Headshot = 1.5f, FireRate = 1.0f, Recoil = 2.0f,  HipSpread = 5.5f, AdsSpread = 4.0f,  Mag = 5,  Reload = 3.0f, FalloffStart = 9f,  FalloffEnd = 28f,  Range = 32f,  Ammo = AmmoType.Shells, Pellets = 8 },
            new Row { Id = Sg15, Name = "SG-15", Category = WeaponCategory.Shotgun,       Mode = FireMode.FullAuto, Damage = 10f, Headshot = 1.5f, FireRate = 3.5f, Recoil = 1.4f,  HipSpread = 7.0f, AdsSpread = 5.5f,  Mag = 8,  Reload = 2.6f, FalloffStart = 7f,  FalloffEnd = 22f,  Range = 28f,  Ammo = AmmoType.Shells, Pellets = 6 },
            new Row { Id = Lmg04, Name = "LMG-04", Category = WeaponCategory.LMG,         Mode = FireMode.FullAuto, Damage = 26f, Headshot = 1.4f, FireRate = 8f,   Recoil = 0.9f,  HipSpread = 3.4f, AdsSpread = 0.6f,  Mag = 75, Reload = 4.2f, FalloffStart = 40f, FalloffEnd = 150f, Range = 180f, Ammo = AmmoType.Heavy },
            new Row { Id = Lmg11, Name = "LMG-11", Category = WeaponCategory.LMG,         Mode = FireMode.FullAuto, Damage = 30f, Headshot = 1.4f, FireRate = 6.5f, Recoil = 1.1f,  HipSpread = 3.8f, AdsSpread = 0.7f,  Mag = 60, Reload = 4.5f, FalloffStart = 45f, FalloffEnd = 160f, Range = 190f, Ammo = AmmoType.Heavy },
            new Row { Id = Lmg20, Name = "LMG-20", Category = WeaponCategory.LMG,         Mode = FireMode.FullAuto, Damage = 22f, Headshot = 1.4f, FireRate = 11f,  Recoil = 0.7f,  HipSpread = 3.0f, AdsSpread = 0.5f,  Mag = 100, Reload = 5.0f, FalloffStart = 35f, FalloffEnd = 140f, Range = 170f, Ammo = AmmoType.Heavy },
            new Row { Id = Sr02, Name = "SR-02", Category = WeaponCategory.Sniper,        Mode = FireMode.BoltAction, Damage = 95f, Headshot = 2.0f, FireRate = 0.8f, Recoil = 2.5f, HipSpread = 8.0f, AdsSpread = 0.05f, Mag = 5,  Reload = 3.2f, FalloffStart = 80f, FalloffEnd = 300f, Range = 400f, Ammo = AmmoType.Sniper, BoltTime = 1.1f },
            new Row { Id = Sr09, Name = "SR-09", Category = WeaponCategory.Sniper,        Mode = FireMode.SemiAuto, Damage = 70f, Headshot = 2.0f, FireRate = 1.5f, Recoil = 1.9f,  HipSpread = 6.0f, AdsSpread = 0.08f, Mag = 10, Reload = 2.8f, FalloffStart = 70f, FalloffEnd = 280f, Range = 350f, Ammo = AmmoType.Sniper },
            new Row { Id = Sr17, Name = "SR-17", Category = WeaponCategory.Sniper,        Mode = FireMode.BoltAction, Damage = 110f, Headshot = 2.0f, FireRate = 0.6f, Recoil = 3.0f, HipSpread = 9.0f, AdsSpread = 0.05f, Mag = 4,  Reload = 3.6f, FalloffStart = 100f, FalloffEnd = 350f, Range = 450f, Ammo = AmmoType.Sniper, BoltTime = 1.4f },
            new Row { Id = Smg03, Name = "SMG-03", Category = WeaponCategory.SMG,         Mode = FireMode.FullAuto, Damage = 18f, Headshot = 1.5f, FireRate = 13f,  Recoil = 0.5f,  HipSpread = 2.6f, AdsSpread = 0.5f,  Mag = 32, Reload = 1.9f, FalloffStart = 15f, FalloffEnd = 60f,  Range = 80f,  Ammo = AmmoType.Light },
            new Row { Id = Smg10, Name = "SMG-10", Category = WeaponCategory.SMG,         Mode = FireMode.FullAuto, Damage = 21f, Headshot = 1.5f, FireRate = 11f,  Recoil = 0.6f,  HipSpread = 2.8f, AdsSpread = 0.55f, Mag = 28, Reload = 2.0f, FalloffStart = 18f, FalloffEnd = 70f,  Range = 90f,  Ammo = AmmoType.Light },
            new Row { Id = Smg14, Name = "SMG-14", Category = WeaponCategory.SMG,         Mode = FireMode.Burst,    Damage = 19f, Headshot = 1.6f, FireRate = 12f,  Recoil = 0.45f, HipSpread = 2.2f, AdsSpread = 0.4f,  Mag = 30, Reload = 1.8f, FalloffStart = 16f, FalloffEnd = 65f,  Range = 85f,  Ammo = AmmoType.Light },
            new Row { Id = P01, Name = "P-01", Category = WeaponCategory.Pistol,          Mode = FireMode.SemiAuto, Damage = 20f, Headshot = 1.8f, FireRate = 5f,   Recoil = 0.7f,  HipSpread = 2.0f, AdsSpread = 0.5f,  Mag = 15, Reload = 1.5f, FalloffStart = 12f, FalloffEnd = 50f,  Range = 60f,  Ammo = AmmoType.Light },
            new Row { Id = P06, Name = "P-06", Category = WeaponCategory.Pistol,          Mode = FireMode.FullAuto, Damage = 16f, Headshot = 1.8f, FireRate = 9f,   Recoil = 0.55f, HipSpread = 2.4f, AdsSpread = 0.6f,  Mag = 20, Reload = 1.6f, FalloffStart = 10f, FalloffEnd = 45f,  Range = 55f,  Ammo = AmmoType.Light },
        };

        private static readonly Dictionary<int, WeaponData> Cache = new Dictionary<int, WeaponData>();

        public static IEnumerable<int> AllWeaponIds
        {
            get { foreach (var r in Rows) yield return r.Id; }
        }

        public static string DisplayName(int weaponId)
        {
            foreach (var r in Rows) if (r.Id == weaponId) return r.Name;
            return "Unknown";
        }

        public static WeaponCategory CategoryOf(int weaponId)
        {
            foreach (var r in Rows) if (r.Id == weaponId) return r.Category;
            return WeaponCategory.AssaultRifle;
        }

        /// <summary>Returns a runtime WeaponData built from the table (cached).
        /// Prefer assigning real WeaponData assets in the Editor; this is the
        /// fallback so the game runs without the asset-generation step.</summary>
        public static WeaponData GetWeaponData(int weaponId)
        {
            if (Cache.TryGetValue(weaponId, out WeaponData cached)) return cached;
            foreach (var r in Rows)
            {
                if (r.Id != weaponId) continue;
                var data = ScriptableObject.CreateInstance<WeaponData>();
                data.WeaponId = r.Id;
                data.DisplayName = r.Name;
                data.Category = r.Category;
                data.FireMode = r.Mode;
                data.Damage = r.Damage;
                data.HeadshotMultiplier = r.Headshot;
                data.FireRate = r.FireRate;
                data.Recoil = r.Recoil;
                data.HipSpread = r.HipSpread;
                data.AdsSpread = r.AdsSpread;
                data.MagazineSize = r.Mag;
                data.ReloadTime = r.Reload;
                data.DamageFalloffStart = r.FalloffStart;
                data.DamageFalloffEnd = r.FalloffEnd;
                data.EffectiveRange = r.Range;
                data.AmmoType = r.Ammo;
                data.PelletCount = r.Pellets;
                data.BoltCycleTime = r.BoltTime > 0f ? r.BoltTime : 1.1f;
                Cache[weaponId] = data;
                return data;
            }
            return null;
        }
    }
}
