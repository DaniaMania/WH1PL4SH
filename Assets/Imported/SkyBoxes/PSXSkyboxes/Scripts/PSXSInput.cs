using UnityEngine;
#if PSXS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Lime730.PSXSkyboxes
{
    /// <summary>
    /// The few keys and mouse values the demo scripts read. Uses the Input System package when the project has it
    /// enabled and falls back to the legacy Input Manager otherwise, so the demo runs with either setting.
    /// </summary>
    public static class PSXSInput
    {
        public enum Key
        {
            W, A, S, D, Q, E, Shift,
            One, Two, Three, Four, Five, Six, Seven, Eight, Nine,
            Tab, Left, Right, Space, V, P, F1
        }

#if PSXS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Key Map(Key key)
        {
            switch (key)
            {
                case Key.W: return UnityEngine.InputSystem.Key.W;
                case Key.A: return UnityEngine.InputSystem.Key.A;
                case Key.S: return UnityEngine.InputSystem.Key.S;
                case Key.D: return UnityEngine.InputSystem.Key.D;
                case Key.Q: return UnityEngine.InputSystem.Key.Q;
                case Key.E: return UnityEngine.InputSystem.Key.E;
                case Key.Shift: return UnityEngine.InputSystem.Key.LeftShift;
                case Key.One: return UnityEngine.InputSystem.Key.Digit1;
                case Key.Two: return UnityEngine.InputSystem.Key.Digit2;
                case Key.Three: return UnityEngine.InputSystem.Key.Digit3;
                case Key.Four: return UnityEngine.InputSystem.Key.Digit4;
                case Key.Five: return UnityEngine.InputSystem.Key.Digit5;
                case Key.Six: return UnityEngine.InputSystem.Key.Digit6;
                case Key.Seven: return UnityEngine.InputSystem.Key.Digit7;
                case Key.Eight: return UnityEngine.InputSystem.Key.Digit8;
                case Key.Nine: return UnityEngine.InputSystem.Key.Digit9;
                case Key.Tab: return UnityEngine.InputSystem.Key.Tab;
                case Key.Left: return UnityEngine.InputSystem.Key.LeftArrow;
                case Key.Right: return UnityEngine.InputSystem.Key.RightArrow;
                case Key.Space: return UnityEngine.InputSystem.Key.Space;
                case Key.V: return UnityEngine.InputSystem.Key.V;
                case Key.P: return UnityEngine.InputSystem.Key.P;
                default: return UnityEngine.InputSystem.Key.F1;
            }
        }

        public static bool Held(Key key) => Keyboard.current != null && Keyboard.current[Map(key)].isPressed;
        public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[Map(key)].wasPressedThisFrame;
        public static bool LookHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
        static KeyCode Map(Key key)
        {
            switch (key)
            {
                case Key.W: return KeyCode.W;
                case Key.A: return KeyCode.A;
                case Key.S: return KeyCode.S;
                case Key.D: return KeyCode.D;
                case Key.Q: return KeyCode.Q;
                case Key.E: return KeyCode.E;
                case Key.Shift: return KeyCode.LeftShift;
                case Key.One: return KeyCode.Alpha1;
                case Key.Two: return KeyCode.Alpha2;
                case Key.Three: return KeyCode.Alpha3;
                case Key.Four: return KeyCode.Alpha4;
                case Key.Five: return KeyCode.Alpha5;
                case Key.Six: return KeyCode.Alpha6;
                case Key.Seven: return KeyCode.Alpha7;
                case Key.Eight: return KeyCode.Alpha8;
                case Key.Nine: return KeyCode.Alpha9;
                case Key.Tab: return KeyCode.Tab;
                case Key.Left: return KeyCode.LeftArrow;
                case Key.Right: return KeyCode.RightArrow;
                case Key.Space: return KeyCode.Space;
                case Key.V: return KeyCode.V;
                case Key.P: return KeyCode.P;
                default: return KeyCode.F1;
            }
        }

        public static bool Held(Key key) => Input.GetKey(Map(key));
        public static bool Pressed(Key key) => Input.GetKeyDown(Map(key));
        public static bool LookHeld => Input.GetMouseButton(1);
        public static Vector2 MouseDelta => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#else
        public static bool Held(Key key) => false;
        public static bool Pressed(Key key) => false;
        public static bool LookHeld => false;
        public static Vector2 MouseDelta => Vector2.zero;
#endif
    }
}
