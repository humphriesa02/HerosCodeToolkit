using UnityEngine;
using UnityEngine.InputSystem;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// DEBUG ONLY. Drives PlayerWorldSensor2D without the controller or any
    /// executor, and shows what the sensor puts in the context.
    ///
    /// Arrow keys / A D move, Space jumps (only when the sensor says onGround).
    /// Delete this once the 2D movement executor exists.
    /// </summary>
    [RequireComponent(typeof(PlayerWorldSensor2D))]
    public class PlayerWorldSensor2DHarness : MonoBehaviour
    {
        [SerializeField, Tooltip("Same asset the real player would use. Set waterMask, probeMask, etc. on it")]
        private PlayerValues values;

        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0f)] private float jumpSpeed = 7f;

        [SerializeField, Tooltip("The sensor turns engine gravity off because the player states apply gravity. There are no states here, so turn it back on")]
        private bool restoreEngineGravity = true;

        private Rigidbody2D rb;
        private PlayerWorldSensor2D sensor;
        private PlayerContext context;
        private float moveX;
        private bool jumpQueued;
        private GUIStyle style;

        private void Awake()
        {
            if (values == null)
            {
                Debug.LogError("Harness needs a PlayerValues asset assigned.", this);
                enabled = false;
                return;
            }

            rb = GetComponent<Rigidbody2D>();
            sensor = GetComponent<PlayerWorldSensor2D>();
            context = new PlayerContext();
            sensor.Initialize(context, values);

            if (restoreEngineGravity) rb.gravityScale = 1f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            moveX = (kb.rightArrowKey.isPressed || kb.dKey.isPressed ? 1f : 0f)
                  - (kb.leftArrowKey.isPressed || kb.aKey.isPressed ? 1f : 0f);

            if (kb.spaceKey.wasPressedThisFrame) jumpQueued = true;
        }

        // Same order the controller uses: collect, execute, clear
        private void FixedUpdate()
        {
            sensor.FixedCollectData(context);

            var v = rb.linearVelocity;
            v.x = moveX * moveSpeed;

            if (jumpQueued && context.onGround)
            {
                v.y = jumpSpeed;
                // What the movement executor does on an impulse. Without it the ground
                // probe can re-ground us for a step or two right after leaving the floor
                context.stepsSinceImpulse = 0;
            }
            jumpQueued = false;

            rb.linearVelocity = v;

            sensor.ClearData(context);
        }

        private void OnGUI()
        {
            if (context == null) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 16 };

            var text =
                $"onGround: {context.onGround}   onSteep: {context.onSteep}   snap: {context.snapToGround}\n" +
                $"isClimbing: {context.isClimbing}   inWater: {context.inWater}   isSwimming: {context.isSwimming}\n" +
                $"submergence: {context.submergence:F2}\n" +
                $"contactNormal: {context.contactNormal.ToString("F2")}\n" +
                $"steepNormal: {context.steepNormal.ToString("F2")}   climbNormal: {context.climbNormal.ToString("F2")}\n" +
                $"xAxis: {context.xAxis.ToString("F2")}   zAxis: {context.zAxis.ToString("F2")}\n" +
                $"velocity: {context.velocity.ToString("F2")}\n" +
                $"connectionVelocity: {context.connectionVelocity.ToString("F2")}\n" +
                $"connectionAngularVelocity: {context.connectionAngularVelocity.ToString("F2")}\n" +
                $"gravity: {context.gravity.ToString("F2")}\n" +
                $"stepsSinceLastGrounded: {context.stepsSinceLastGrounded}   stepsSinceImpulse: {context.stepsSinceImpulse}";

            GUI.Label(new Rect(20, 20, 900, 300), text, style);
        }
    }
}
