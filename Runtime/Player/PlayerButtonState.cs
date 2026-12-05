using UnityEngine;
using UnityEngine.InputSystem;


namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// Reference to the buttons on a controller, for binding to actions
    /// These *do* effectively map to the InputBindings in our PlayerInputActions,
    /// but, doing it this way allows us to swap out the bindings at runtime,
    /// and also allows us to have multiple actions bound to the same button (e.g., jump and triple jump).
    /// </summary>
    public enum PlayerButton
    {
        South, // A/Cross
        East, // B/Circle
        West, // X/Square
        North, // Y/Triangle
        LeftBumper,
        RightBumper,
        LeftTrigger,
        RightTrigger,
        Count // Keep this last, for array sizing
    }

    /// <summary>
    /// Tells us info about a player button, including whether it's held, pressed, released, and how long it's been held.
    /// </summary>
    public class PlayerButtonState
    {
        public const float BufferTime = 0.15f;
        private const float MaxAge = 999f;

        public bool Held { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }
        public float Value { get; private set; }
        public float HeldTime { get; private set; }

        private float timeSincePressed = MaxAge; 
        private bool pendingPress;

        public bool HasBufferedPress => pendingPress && timeSincePressed <= BufferTime;

        /// True once per press, within the buffer window.
        public bool ConsumePress()
        {
            if (!HasBufferedPress) return false;
            pendingPress = false;
            return true;
        }

        public void Update(InputAction action)
        {
            Held = action.IsPressed();
            Pressed = action.WasPressedThisFrame();
            Released = action.WasReleasedThisFrame();
            Value = action.ReadValue<float>();
            HeldTime = Held ? HeldTime + Time.deltaTime : 0f;

            if (Pressed) { timeSincePressed = 0f; pendingPress = true; }
            else timeSincePressed = Mathf.Min(timeSincePressed + Time.deltaTime, MaxAge);
        }
    }
}
