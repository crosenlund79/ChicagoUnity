using UnityEngine;
using UnityEngine.InputSystem;

namespace Chicago
{
    /// <summary>
    /// Keyboard and mouse. Held keys are read when the simulation asks; presses are kept from the frame they
    /// happen in until the next step uses them, so none is lost or counted twice.
    /// </summary>
    public class GameInput
    {
        public Vector2 Move;
        public Vector2 Mouse;
        public bool Sprint, Handbrake, Fire;
        public bool Interact, FirePressed, Reload;
        /// <summary>U003: Tab, from one gun to the other.</summary>
        public bool Switch;
        /// <summary>U005: Q, the next of the things in reach.</summary>
        public bool Next;
        /// <summary>A number key just pressed, or -1.</summary>
        public int Slot = -1;

        /// <summary>Once per frame.</summary>
        public void Sample()
        {
            var k = Keyboard.current;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null)
            {
                Mouse = m.position.ReadValue();
                Fire = m.leftButton.isPressed;
                FirePressed |= m.leftButton.wasPressedThisFrame;
            }
            if (k == null) return;
            Vector2 v = Vector2.zero;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y -= 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
            Move = Vector2.ClampMagnitude(v, 1f);
            Sprint = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            Handbrake = k.spaceKey.isPressed;
            Interact |= k.eKey.wasPressedThisFrame;
            Reload |= k.rKey.wasPressedThisFrame;
            Switch |= k.tabKey.wasPressedThisFrame;
            Next |= k.qKey.wasPressedThisFrame;
            for (int i = 0; i <= 9; i++) if (Number(k, i)) Slot = i;
        }

        static bool Number(Keyboard k, int n) =>
            k[n == 0 ? Key.Digit0 : Key.Digit1 + (n - 1)].wasPressedThisFrame || k[Key.Numpad0 + n].wasPressedThisFrame;

        /// <summary>The presses have been dealt with.</summary>
        public void Used()
        {
            Interact = FirePressed = Reload = Switch = Next = false;
            Slot = -1;
        }

        /// <summary>Nothing pressed or held reaches the game (a menu is open, or it just closed).</summary>
        public void Clear()
        {
            Used();
            Move = Vector2.zero;
            Sprint = Handbrake = Fire = false;
        }

        public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }
}
