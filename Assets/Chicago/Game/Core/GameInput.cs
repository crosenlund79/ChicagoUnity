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
        /// <summary>U008.5: into or out of a car, whatever else is in reach (by default the same key as Interact).</summary>
        public bool EnterExit;
        /// <summary>U008.5: the view looks further the way the mouse points while this is held.</summary>
        public bool LookAhead;
        /// <summary>U008.5: notches of zoom asked for since the view last took them (in +, out -).</summary>
        public int Zoom;
        /// <summary>U010.5: notches through the things in reach (the wheel with its key held, which then does not zoom), and of the little map's own zoom.</summary>
        public int Pick, MapZoom;

        /// <summary>Once per frame. U008.5: through the player's own bindings (Bindings), except the number keys.</summary>
        public void Sample()
        {
            var k = Keyboard.current;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null) Mouse = m.position.ReadValue();
            Fire = Bindings.Held(Act.Fire);
            FirePressed |= Bindings.Pressed(Act.Fire);
            Vector2 v = Vector2.zero;
            if (Bindings.Held(Act.Up)) v.y -= 1;
            if (Bindings.Held(Act.Down)) v.y += 1;
            if (Bindings.Held(Act.Left)) v.x -= 1;
            if (Bindings.Held(Act.Right)) v.x += 1;
            Move = Vector2.ClampMagnitude(v, 1f);
            Sprint = Bindings.Held(Act.Sprint);
            Handbrake = Bindings.Held(Act.Handbrake);
            Interact |= Bindings.Pressed(Act.Interact);
            EnterExit |= Bindings.Pressed(Act.EnterExit);
            Reload |= Bindings.Pressed(Act.Reload);
            Switch |= Bindings.Pressed(Act.Switch);
            Next |= Bindings.Pressed(Act.Next);
            LookAhead = Bindings.Held(Act.LookAhead);
            if (Bindings.Held(Act.Pick))
            {
                float y = m == null ? 0 : m.scroll.ReadValue().y;
                if (y > .01f) Pick--;
                else if (y < -.01f) Pick++;
            }
            else
            {
                if (Bindings.Pressed(Act.ZoomIn)) Zoom++;
                if (Bindings.Pressed(Act.ZoomOut)) Zoom--;
            }
            if (Bindings.Pressed(Act.MapIn)) MapZoom++;
            if (Bindings.Pressed(Act.MapOut)) MapZoom--;
            if (k == null) return;
            for (int i = 0; i <= 9; i++) if (Number(k, i)) Slot = i;
        }

        static bool Number(Keyboard k, int n) =>
            k[n == 0 ? Key.Digit0 : Key.Digit1 + (n - 1)].wasPressedThisFrame || k[Key.Numpad0 + n].wasPressedThisFrame;

        /// <summary>The presses have been dealt with.</summary>
        public void Used()
        {
            Interact = FirePressed = Reload = Switch = Next = EnterExit = false;
            Slot = -1;
            Pick = 0;
        }

        /// <summary>Nothing pressed or held reaches the game (a menu is open, or it just closed).</summary>
        public void Clear()
        {
            Used();
            Move = Vector2.zero;
            Sprint = Handbrake = Fire = LookAhead = false;
            Zoom = MapZoom = 0;
        }

        public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;

        /// <summary>U008.5: one of the player's actions pressed this frame, wherever they put it.</summary>
        public static bool Pressed(Act act) => Bindings.Pressed(act);
    }
}
