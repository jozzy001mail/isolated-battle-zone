// Isolated: Battle Zone — Core interfaces
// Shared contracts used by Player, Weapons, Inventory, Loot, Vehicles and Match systems.
// These interfaces keep systems decoupled: damage, healing, interaction and revive
// all flow through these contracts instead of concrete classes.

using UnityEngine;

namespace IsolatedBattleZone.Core
{
    /// <summary>Anything that can take damage (players, vehicles, destructibles).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(DamageInfo damage);
    }

    /// <summary>Health + armor contract for players.</summary>
    public interface IHealth : IDamageable
    {
        float Health { get; }
        float MaxHealth { get; }
        float Armor { get; }
        float MaxArmor { get; }
        void Heal(float amount);
        void AddArmor(float amount);
    }

    /// <summary>Anything the player can interact with (loot, doors, revive, vehicles).</summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }

    /// <summary>Downed-player revive contract (squad revival).</summary>
    public interface IReviveable
    {
        bool IsDowned { get; }
        float ReviveProgress { get; }
        void StartRevive(GameObject reviver);
        void CancelRevive();
        void CompleteRevive();
    }

    /// <summary>Anything that can be looted from the world.</summary>
    public interface ILootable
    {
        bool IsLooted { get; }
        void RollLoot();
    }

    /// <summary>Implemented by objects that need a per-tick server validation pass.</summary>
    public interface IServerValidatable
    {
        bool ValidateServerState();
    }
}
