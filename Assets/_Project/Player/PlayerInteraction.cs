// Isolated: Battle Zone — Player interaction
// Detects IInteractable objects in front of the player and routes the
// interact / revive input to the server. Loot pickup, squad revive and
// vehicle entry all go through this component.

using Fusion;
using IsolatedBattleZone.Core;
using IsolatedBattleZone.Inventory;
using UnityEngine;

namespace IsolatedBattleZone.Player
{
    [RequireComponent(typeof(NetworkObject))]
    public class PlayerInteraction : NetworkBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float interactDistance = 2.5f;
        [SerializeField] private float interactRadius = 0.6f;
        [SerializeField] private LayerMask interactLayer = ~0;
        [SerializeField] private Transform headTransform;

        private IInteractable _currentTarget;
        private PlayerHealth _health;
        private PlayerInventory _inventory;

        public IInteractable CurrentTarget => _currentTarget;

        public override void Spawned()
        {
            _health = GetComponent<PlayerHealth>();
            _inventory = GetComponent<PlayerInventory>();
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasInputAuthority) return;
            if (!GetInput(out PlayerInputData input)) return;

            FindTarget();

            // Interact / revive are held-button actions; the request is sent
            // to the StateAuthority, which performs the real work.
            if (input.Buttons.IsSet(PlayerInputData.Interact) && _currentTarget != null)
                Rpc_RequestInteract();

            if (input.Buttons.IsSet(PlayerInputData.Revive))
                Rpc_RequestRevive();
        }

        private void FindTarget()
        {
            _currentTarget = null;
            if (headTransform == null) return;

            Vector3 origin = headTransform.position;
            Vector3 dir = headTransform.forward;
            if (Physics.SphereCast(origin, interactRadius, dir, out RaycastHit hit,
                    interactDistance, interactLayer))
            {
                var interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract(gameObject))
                    _currentTarget = interactable;
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void Rpc_RequestInteract()
        {
            if (_currentTarget == null) return;
            if (_health != null && !_health.IsAlive) return;
            _currentTarget.Interact(gameObject);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void Rpc_RequestRevive()
        {
            // Find a downed squadmate within range and advance their revive.
            var players = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p == _health || !p.IsDowned) continue;
                var pc = p.GetComponent<PlayerController>();
                var myPc = GetComponent<PlayerController>();
                if (pc == null || myPc == null) continue;
                if (pc.SquadId == 0 || pc.SquadId != myPc.SquadId) continue;
                if (Vector3.Distance(p.transform.position, transform.position) > interactDistance + 0.5f)
                    continue;
                p.StartRevive(gameObject);
                return;
            }
        }
    }
}
