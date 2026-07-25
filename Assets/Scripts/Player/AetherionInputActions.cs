using UnityEngine.InputSystem;

namespace Aetherion.Player
{
    public class AetherionInputActions
    {
        public PlayerActions Player { get; }

        public AetherionInputActions()
        {
            Player = new PlayerActions();
        }

        public void Enable() => Player.Enable();
        public void Disable() => Player.Disable();

        public class PlayerActions
        {
            public InputAction Move { get; }
            public InputAction Look { get; }
            public InputAction Jump { get; }
            public InputAction Sprint { get; }
            public InputAction Crouch { get; }
            public InputAction Attack { get; }
            public InputAction Interact { get; }
            public InputAction Inventory { get; }
            public InputAction BuildMode { get; }
            public InputAction PlaceBlock { get; }
            public InputAction BreakBlock { get; }
            public InputAction Pause { get; }

            public PlayerActions()
            {
                Move       = new InputAction("Move", binding: "<Gamepad>/leftStick");
                Look       = new InputAction("Look", binding: "<Gamepad>/rightStick");
                Jump       = new InputAction("Jump", binding: "<Keyboard>/space");
                Sprint     = new InputAction("Sprint", binding: "<Keyboard>/leftShift");
                Crouch     = new InputAction("Crouch", binding: "<Keyboard>/c");
                Attack     = new InputAction("Attack", binding: "<Mouse>/leftButton");
                Interact   = new InputAction("Interact", binding: "<Keyboard>/e");
                Inventory  = new InputAction("Inventory", binding: "<Keyboard>/i");
                BuildMode  = new InputAction("BuildMode", binding: "<Keyboard>/b");
                PlaceBlock = new InputAction("PlaceBlock", binding: "<Mouse>/rightButton");
                BreakBlock = new InputAction("BreakBlock", binding: "<Mouse>/leftButton");
                Pause      = new InputAction("Pause", binding: "<Keyboard>/escape");
            }

            public void Enable()
            {
                Move?.Enable();
                Look?.Enable();
                Jump?.Enable();
                Sprint?.Enable();
                Crouch?.Enable();
                Attack?.Enable();
                Interact?.Enable();
                Inventory?.Enable();
                BuildMode?.Enable();
                PlaceBlock?.Enable();
                BreakBlock?.Enable();
                Pause?.Enable();
            }

            public void Disable()
            {
                Move?.Disable();
                Look?.Disable();
                Jump?.Disable();
                Sprint?.Disable();
                Crouch?.Disable();
                Attack?.Disable();
                Interact?.Disable();
                Inventory?.Disable();
                BuildMode?.Disable();
                PlaceBlock?.Disable();
                BreakBlock?.Disable();
                Pause?.Disable();
            }
        }
    }
}
