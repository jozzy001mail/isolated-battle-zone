// Isolated: Battle Zone — Mobile input provider
// Turns touch UI (virtual joystick + hold buttons + look-drag area) or
// keyboard/mouse (Editor testing) into the PlayerInputData struct Fusion
// sends to the server each tick. NetworkGameManager.OnInput calls
// CollectInput() once per simulation tick.
// Inspector setup: a GameObject in the player scene with this script.
// Touch mode: assign the joystick, look area and one TouchButton per
// action (Fire, Aim, Jump, Crouch, Reload, Interact, ...). Keyboard mode
// works with no assignments (WASD + mouse, see KeyBindings below).
// Touch buttons are freely movable/resizable in the Canvas — that is the
// customizable-controls feature; this script only reads them.

using IsolatedBattleZone.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IsolatedBattleZone.UI
{
    /// <summary>Anything that can act as a virtual joystick.</summary>
    public interface IVirtualJoystick
    {
        Vector2 Direction { get; }
    }

    /// <summary>Anything that can act as a hold button (fire, ADS, sprint...).</summary>
    public interface IVirtualButton
    {
        bool IsHeld { get; }
    }

    public class MobileInputProvider : MonoBehaviour
    {
        public static MobileInputProvider Instance { get; private set; }

        public enum InputMode { Auto, Touch, KeyboardMouse }

        [Header("Mode")]
        [SerializeField] private InputMode mode = InputMode.Auto;
        [SerializeField] private float lookSensitivity = 1.6f;
        [SerializeField] private float joystickDeadZone = 0.12f;

        [Header("Touch controls (assign in the Canvas)")]
        [SerializeField] private MonoBehaviour joystick; // implements IVirtualJoystick
        [SerializeField] private MonoBehaviour lookArea; // implements ILookDragArea
        [SerializeField] private MonoBehaviour fireButton;
        [SerializeField] private MonoBehaviour aimButton;
        [SerializeField] private MonoBehaviour jumpButton;
        [SerializeField] private MonoBehaviour crouchButton;
        [SerializeField] private MonoBehaviour sprintButton;
        [SerializeField] private MonoBehaviour reloadButton;
        [SerializeField] private MonoBehaviour interactButton;
        [SerializeField] private MonoBehaviour slideButton;
        [SerializeField] private MonoBehaviour proneButton;
        [SerializeField] private MonoBehaviour meleeButton;
        [SerializeField] private MonoBehaviour switchWeaponButton;
        [SerializeField] private MonoBehaviour reviveButton;
        [SerializeField] private MonoBehaviour parachuteButton;

        private Vector2 _accumulatedLook;
        private bool _touchActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private bool UseTouch =>
            mode == InputMode.Touch ||
            (mode == InputMode.Auto && (Application.isMobilePlatform || _touchActive));

        /// <summary>Called by NetworkGameManager.OnInput once per tick.</summary>
        public PlayerInputData CollectInput()
        {
            var data = new PlayerInputData();

            if (UseTouch)
            {
                data.Move = ReadJoystick();
                data.Look = ConsumeLookDelta();
                data.Buttons.Set(PlayerInputData.Fire, IsHeld(fireButton));
                data.Buttons.Set(PlayerInputData.Aim, IsHeld(aimButton));
                data.Buttons.Set(PlayerInputData.Jump, IsHeld(jumpButton));
                data.Buttons.Set(PlayerInputData.Crouch, IsHeld(crouchButton));
                data.Buttons.Set(PlayerInputData.Sprint, IsHeld(sprintButton));
                data.Buttons.Set(PlayerInputData.Reload, IsHeld(reloadButton));
                data.Buttons.Set(PlayerInputData.Interact, IsHeld(interactButton));
                data.Buttons.Set(PlayerInputData.Slide, IsHeld(slideButton));
                data.Buttons.Set(PlayerInputData.Prone, IsHeld(proneButton));
                data.Buttons.Set(PlayerInputData.Melee, IsHeld(meleeButton));
                data.Buttons.Set(PlayerInputData.SwitchWeapon, IsHeld(switchWeaponButton));
                data.Buttons.Set(PlayerInputData.Revive, IsHeld(reviveButton));
                data.Buttons.Set(PlayerInputData.Parachute, IsHeld(parachuteButton));
            }
            else
            {
                data.Move = new Vector2(
                    (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
                    (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
                data.Look = new Vector2(
                    Input.GetAxis("Mouse X") * lookSensitivity,
                    Input.GetAxis("Mouse Y") * lookSensitivity);
                data.Buttons.Set(PlayerInputData.Fire, Input.GetMouseButton(0));
                data.Buttons.Set(PlayerInputData.Aim, Input.GetMouseButton(1));
                data.Buttons.Set(PlayerInputData.Jump, Input.GetKey(KeyCode.Space));
                data.Buttons.Set(PlayerInputData.Crouch, Input.GetKey(KeyCode.C));
                data.Buttons.Set(PlayerInputData.Sprint, Input.GetKey(KeyCode.LeftShift));
                data.Buttons.Set(PlayerInputData.Reload, Input.GetKey(KeyCode.R));
                data.Buttons.Set(PlayerInputData.Interact, Input.GetKey(KeyCode.E));
                data.Buttons.Set(PlayerInputData.Slide, Input.GetKey(KeyCode.LeftControl));
                data.Buttons.Set(PlayerInputData.Prone, Input.GetKey(KeyCode.Z));
                data.Buttons.Set(PlayerInputData.Melee, Input.GetKey(KeyCode.V));
                data.Buttons.Set(PlayerInputData.SwitchWeapon, Input.GetKey(KeyCode.Q));
                data.Buttons.Set(PlayerInputData.Revive, Input.GetKey(KeyCode.F));
                data.Buttons.Set(PlayerInputData.Parachute, Input.GetKey(KeyCode.G));
                data.WeaponCycle = (sbyte)Mathf.Clamp(
                    Input.GetAxis("Mouse ScrollWheel") * 10f, -1f, 1f);
            }

            return data;
        }

        // Called by the look-drag area component when the player drags.
        public void AddLookDelta(Vector2 delta)
        {
            _touchActive = true;
            _accumulatedLook += delta * lookSensitivity;
        }

        private Vector2 ConsumeLookDelta()
        {
            Vector2 d = _accumulatedLook;
            _accumulatedLook = Vector2.zero;
            return d;
        }

        private Vector2 ReadJoystick()
        {
            if (joystick is IVirtualJoystick stick)
            {
                Vector2 dir = stick.Direction;
                if (dir.magnitude < joystickDeadZone) return Vector2.zero;
                return Vector2.ClampMagnitude(dir, 1f);
            }
            return Vector2.zero;
        }

        private static bool IsHeld(MonoBehaviour button)
            => button is IVirtualButton b && b.IsHeld;
    }

    /// <summary>Look-drag area: a full-screen (right-side) UI element that
    /// feeds drag deltas to the input provider. Attach to a transparent
    /// Image on the Canvas; the provider must be assigned in the Inspector
    /// (or found at runtime).</summary>
    public interface ILookDragArea { }

    public class LookDragArea : MonoBehaviour, ILookDragArea,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileInputProvider provider;
        private bool _dragging;

        private void Awake()
        {
            if (provider == null)
                provider = FindFirstObjectByType<MobileInputProvider>();
        }

        public void OnPointerDown(PointerEventData e) => _dragging = true;
        public void OnPointerUp(PointerEventData e) => _dragging = false;

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging || provider == null) return;
            provider.AddLookDelta(e.delta);
        }
    }

    /// <summary>Floating virtual joystick. Attach to a UI Image; the knob
    /// is a child Image that follows the touch within the radius.</summary>
    public class TouchJoystick : MonoBehaviour, IVirtualJoystick,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform knob;
        [SerializeField] private float radius = 90f;

        private Vector2 _direction;
        private Vector2 _origin;

        public Vector2 Direction => _direction;

        public void OnPointerDown(PointerEventData e)
        {
            _origin = e.position;
            UpdateDirection(e.position);
        }

        public void OnDrag(PointerEventData e) => UpdateDirection(e.position);

        public void OnPointerUp(PointerEventData e)
        {
            _direction = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        private void UpdateDirection(Vector2 pointer)
        {
            Vector2 offset = pointer - _origin;
            if (offset.magnitude > radius)
                offset = offset.normalized * radius;
            _direction = offset / radius;
            if (knob != null) knob.anchoredPosition = offset;
        }
    }

    /// <summary>Hold button for touch controls. Attach to a UI Button/Image;
    /// IsHeld is true between pointer down and pointer up.</summary>
    public class TouchButton : MonoBehaviour, IVirtualButton,
        IPointerDownHandler, IPointerUpHandler
    {
        public bool IsHeld { get; private set; }
        public void OnPointerDown(PointerEventData e) => IsHeld = true;
        public void OnPointerUp(PointerEventData e) => IsHeld = false;
    }
}
