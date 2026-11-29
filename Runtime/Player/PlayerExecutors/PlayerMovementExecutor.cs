using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// Applies actual movement to the player
    /// via <see cref="PlayerContext"/>
    ///
    /// The base drains impulses and applies drag. Subclasses (3D / 2D)
    /// write the velocity to their body and handle facing.
    /// </summary>
    public abstract class PlayerMovementExecutor : MonoBehaviour, IPlayerExecutor
    {
        protected PlayerValues playerValues;

        /// <summary>
        /// Subclasses override to fetch their body, then call base.Initialize.
        /// </summary>
        public virtual void Initialize(PlayerContext context, PlayerValues values)
        {
            playerValues = values;
        }

        public void Execute(PlayerContext context)
        {
            context.velocity += context.pendingImpulse;
            if (context.pendingImpulse != Vector3.zero) context.stepsSinceImpulse = 0;
            context.pendingImpulse = Vector3.zero;

            // TODO - determine if this is what we want.
            // ALL movement will get slowed in water. I believe that makes sense.
            if (context.inWater)
            {
                PlayerStateUtil.ApplyWaterDrag(context, playerValues.waterDrag);
            }
            ApplyVelocity(context.velocity);
            ApplyRotation(context);
        }

        /// <summary>
        /// Write the final velocity to the physics body.
        /// </summary>
        protected abstract void ApplyVelocity(Vector3 velocity);

        /// <summary>
        /// Turn the player toward context.lookDirection however this backend does it.
        /// Should clear context.snapLook once it has been honored.
        /// </summary>
        protected abstract void ApplyRotation(PlayerContext context);
    }
}
