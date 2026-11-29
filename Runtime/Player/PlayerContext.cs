using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// Both player's intent
    /// and world forces acting on the player
    /// for *this given frame*
    /// </summary>
    public class PlayerContext
    {
        #region Movement
        public Vector3 desiredVelocity;     // Horizontal, world space, units per second
        public Vector3 velocity;            // maintained across each state
        public Vector3 connectionVelocity;  // For when standing on another rigidbody
        public Vector3 connectionAngularVelocity;
        public Vector3 xAxis;               // The current x axis, used for inversion
        public Vector3 zAxis;               // The current z axis
        public Vector3 contactNormal;       // What is "up" depending on how we land
        public Vector3 steepNormal;         // If on a steep, the direction of "outwards"
        public Vector3 climbNormal;         // If climbing a wall, the direction of "away"
        public Vector3 pendingImpulse;      // Used to queue up forces on the player, executed by MovementExecutor. I.e., jump
        public int stepsSinceLastGrounded = 999;
        public int stepsSinceImpulse = 999;
        public int jumpPhase;               // Double jump access. If phase > 1 we're double jumping

        public Vector3 lookDirection;       // direction we want to face. Persists, so we keep facing it after input stops
        public bool snapLook;               // one-shot: face lookDirection instantly. Drained by the executor
        public Transform playerInputSpace;  // Will dictate what forward means to the player
        #endregion

        #region Controls
        /// <summary>
        /// Maps 1:1 with keybindings
        /// </summary>
        public Vector2 moveInput;
        public Vector2 lookInput;
        public float verticalInput;
        public bool lookViaMouse; // set to true if the action is done via the mouse movement deltas

        // Swapped from bools to floats
        // to introduce input buffers
        public float primaryPressedTime = 999f;
        public float secondaryPressedTime = 999f;
        #endregion

        #region Animation
        public string animTrigger; // Use to one shot a "trigger" using the string provided
        #endregion

        #region World
        public Vector3 gravity; // Gravity acting on the player
        public bool onGround;
        public bool onSteep; // Too steep to be on ground, but not ceiling or overhang
        public bool isClimbing; // On a wall, climbing
        public bool inWater; // in water, not necessarily *swimming*
        public bool isSwimming; // Swimming within the water. Gated by logic and deeper submergence (can't swim unless enabled)
        public float submergence;
        public bool isRolling;
        public bool snapToGround;
        #endregion

        /// <summary>
        /// Maps Action derived <see cref="Keybind"/>
        /// to context specific pressed bools
        /// </summary>
        /// <param name="keybind"></param>
        /// <returns></returns>
        public bool WasPressed(Keybind keybind, float window)
        {
            switch (keybind)
            {
                case Keybind.Primary:
                    return primaryPressedTime <= window;
                case Keybind.Secondary:
                    return secondaryPressedTime <= window;
            }
            return false;
        }

        public void ConsumePress(Keybind keybind)
        {
            switch (keybind)
            {
                case Keybind.Primary:
                    primaryPressedTime = 999f;
                    break;
                case Keybind.Secondary:
                    secondaryPressedTime = 999f;
                    break;
            }
        }

        /// <summary>
        /// Clears the one-frame requests that states and actions write.
        /// Call once per frame, before sensors and states run.
        /// </summary>
        public void ResetFrame()
        {
            desiredVelocity = Vector3.zero;
            animTrigger = null;
        }
    }
}
