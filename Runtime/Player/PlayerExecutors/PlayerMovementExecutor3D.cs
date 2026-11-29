using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// The 3D physics backend for <see cref="PlayerMovementExecutor"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerMovementExecutor3D : PlayerMovementExecutor
    {
        private Rigidbody rb;

        public override void Initialize(PlayerContext context, PlayerValues values)
        {
            base.Initialize(context, values);
            rb = GetComponent<Rigidbody>();
        }

        protected override void ApplyVelocity(Vector3 velocity)
        {
            rb.linearVelocity = velocity;
        }

        protected override void ApplyRotation(PlayerContext context)
        {
            var dir = context.lookDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;

            var target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            var next = context.snapLook ? target : Quaternion.RotateTowards(rb.rotation, target, playerValues.turnSpeed * Time.fixedDeltaTime);

            context.snapLook = false;
            rb.MoveRotation(next);
        }
    }
}
