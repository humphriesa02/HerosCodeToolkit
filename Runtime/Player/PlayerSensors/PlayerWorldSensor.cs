using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// Collect information from the world -
    /// populate <see cref="PlayerContext"/>
    /// </summary>
    public abstract class PlayerWorldSensor : MonoBehaviour, IPlayerSensor
    {

        protected PlayerValues values;
        protected PlayerContext context;

        // Updated locally when evaluate collision executes - OnCollision events
        protected Vector3 localGroundContactNormal, localSteepContactNormal, localClimbContactNormal, lastClimbNormal;
        protected Vector3 connectionWorldPosition, connectionLocalPosition;
        protected int groundContactCount, steepContactCount, climbContactCount;
        protected float submergence;

        public virtual void Initialize(PlayerContext _context, PlayerValues _values)
        {
            context = _context;
            values = _values;
        }

        public void CollectData(PlayerContext context) { }

        public virtual void FixedCollectData(PlayerContext context)
        {
            CollectGroundingData(context);
            CollectAxesData();
            CollectConnectedBodyData();
        }

        /// <summary>
        /// Clear ground and steep values for a fresh check.
        /// Subclasses override to also reset their connected body, then call base.
        /// </summary>
        /// <param name="context"></param>
        public virtual void ClearData(PlayerContext context)
        {
            groundContactCount = steepContactCount = climbContactCount = 0;
            localGroundContactNormal = localSteepContactNormal = localClimbContactNormal = Vector3.zero;
            context.connectionVelocity = Vector3.zero;
            context.connectionAngularVelocity = Vector3.zero;
            submergence = 0f;
        }

        /// <summary>
        /// Populates the context with physics based data -
        /// things like if we're on the ground, and the normal
        /// of the ground for things like slopes
        /// </summary>
        /// <param name="context"></param>
        private void CollectGroundingData(PlayerContext context)
        {
            context.stepsSinceLastGrounded++;
            context.stepsSinceImpulse++;

            ResolveGrounding(context);

            if (context.onGround) context.stepsSinceLastGrounded = 0;
            context.onSteep = steepContactCount > 0;
            context.steepNormal = context.onSteep ? localSteepContactNormal.normalized : Vector3.zero;
            context.submergence = submergence;
            context.inWater = submergence > 0f;
            context.contactNormal = localGroundContactNormal;
        }

        private void CollectAxesData()
        {
            if (context.isClimbing)
            {
                context.xAxis = PlayerStateUtil.ProjectOnPlane(Vector3.Cross(context.climbNormal, Vector3.up), context.climbNormal);
                context.zAxis = PlayerStateUtil.ProjectOnPlane(Vector3.up, context.climbNormal);
            }
            else
            {
                context.xAxis = ProjectOnContactPlane(Vector3.right).normalized;
                context.zAxis = ProjectOnContactPlane(Vector3.forward).normalized;
            }
        }

        private void ResolveGrounding(PlayerContext context)
        {
            var sensedClimb = false;
            var sensedSwimming = false;
            var sensedGround = false;
            var sensedSnap = false;
            var sensedCrevice = false;

            // Order is priority: the first branch that matches wins
            if (CheckClimbing(context, out Vector3 climbNormal))
            {
                sensedClimb = true;
                localGroundContactNormal = climbNormal;
            }
            else if (values.waterMovement != PlayerValues.WaterMovement.None && submergence > 0f &&
                    (submergence >= values.swimThreshold ||
                    (context.isSwimming && ProbeWater())))
            {
                sensedSwimming = true;
                localGroundContactNormal = Vector3.up;
            }
            else if (groundContactCount > 0)
            {
                sensedGround = true;
                if (groundContactCount > 1)
                {
                    localGroundContactNormal.Normalize();
                }
            }
            else if (ProbeGround(context, out Vector3 probeNormal))
            {
                sensedSnap = true;
                localGroundContactNormal = probeNormal;
            }
            else if (CheckSteepContacts(out Vector3 creviceNormal))
            {
                sensedCrevice = true;
                localGroundContactNormal = creviceNormal;
            }
            else
            {
                localGroundContactNormal = Vector3.up;
            }

            // Commit resolved state
            context.isClimbing = sensedClimb;
            context.isSwimming = sensedSwimming;
            context.onGround = sensedGround || sensedSnap || sensedCrevice || sensedClimb;
            context.snapToGround = sensedSnap;
            context.climbNormal = climbNormal;
        }

        /// <summary>
        /// For ground snapping - raycast downwards to check for viable ground,
        /// if it exists use its normal. Later on, ground state will stick us
        /// to this normal.
        /// </summary>
        /// <returns></returns>
        protected abstract bool ProbeGround(PlayerContext context, out Vector3 normal);

        /// <summary>
        /// Is the water surface close enough to the player to keep swimming?
        /// </summary>
        protected abstract bool ProbeWater();

        /// <summary>
        /// Resolve the body we're connected to (platform etc.) and set the
        /// connection velocities on the context.
        /// </summary>
        protected abstract void CollectConnectedBodyData();


        /// <summary>
        /// Given one contact (its normal and the layer of what we touched), determine
        /// if it is ground, steep or climbable, and update contact counts and normals.
        /// </summary>
        protected bool AddContact(Vector3 normal, int layer)
        {
            // TODO - fix this
            // Informal swim check
            if (values.waterMovement != PlayerValues.WaterMovement.None && submergence > 0f && submergence >= values.swimThreshold)
                return false;

            var connect = false;

            // Ground check
            if (normal.y >= GetMinDot(layer))
            {
                groundContactCount += 1;
                localGroundContactNormal += normal;
                connect = true;
            }
            else
            {
                // Steep check
                if (normal.y > -0.01f)
                {
                    steepContactCount += 1;
                    localSteepContactNormal += normal;
                    if (groundContactCount == 0)
                    {
                        connect = true;
                    }
                }
                // Climb check
                if (normal.y >= values.MinClimbDotProduct &&
                   (values.climbableMask & (1 << layer)) != 0
                   )
                {
                    climbContactCount += 1;
                    localClimbContactNormal += normal;
                    lastClimbNormal = normal;
                    connect = true;
                }
            }

            return connect;
        }

        /// <summary>
        /// Is this layer one of the water layers?
        /// </summary>
        protected bool IsWater(int layer)
        {
            return (values.waterMask & (1 << layer)) != 0;
        }

        /// <summary>
        /// Given the result of the downward water raycast, work out how
        /// "in" the water we are. No hit means the probe starts inside the
        /// volume, so we're fully submerged.
        ///
        /// Returns true if the water's body should become the connected body
        /// (only when we're deep enough to be swimming).
        /// </summary>
        protected bool ApplySubmergence(bool hit, float hitDistance)
        {
            submergence = hit ? 1f - hitDistance / values.submergenceRange : 1f;

            return values.waterMovement != PlayerValues.WaterMovement.None
                && submergence > 0f
                && submergence >= values.swimThreshold;
        }

        /// <summary>
        /// Crevice check, checks "are the steep surfaces I'm touching
        /// holding me up like a flat floor would?"
        /// </summary>
        /// <param name="normal"></param>
        /// <returns></returns>
        private bool CheckSteepContacts(out Vector3 normal)
        {
            normal = Vector3.up;
            // just a wall, not a crevice
            if (steepContactCount <= 1) return false;

            // The culmination of all the surrounding steep contacts,
            // if they're less than mingrounddot - we know we're on a "flat floor"
            var n = localSteepContactNormal.normalized;
            if (n.y < values.MinGroundDotProduct) return false;

            normal = n;
            return true;
        }

        private bool CheckClimbing(PlayerContext context, out Vector3 normal)
        {
            normal = Vector3.zero;
            if (climbContactCount == 0 || context.stepsSinceImpulse <= 2) return false;

            normal = localClimbContactNormal.normalized;

            // Several climbable surfaces can sum to a floor-like normal.
            // If so, use the most recent single wall instead.
            if (climbContactCount > 1 && normal.y >= values.MinGroundDotProduct)
                normal = lastClimbNormal;

            return true;
        }

        private Vector3 ProjectOnContactPlane(Vector3 vector)
        {
            return vector - localGroundContactNormal * Vector3.Dot(vector, localGroundContactNormal);
        }

        protected float GetMinDot(int layer)
        {
            return (values.stairsMask & (1 << layer)) == 0 ?
                values.MinGroundDotProduct : values.MinStairsDotProduct;
        }

        public void PreventSnapToGround()
        {
            context.stepsSinceImpulse = -1;
        }
    }
}
