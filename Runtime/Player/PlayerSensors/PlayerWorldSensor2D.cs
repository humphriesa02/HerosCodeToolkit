using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// The 2D physics backend for <see cref="PlayerWorldSensor"/>.
    /// Normals and positions are Vector3 with z = 0 everywhere they enter the context.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerWorldSensor2D : PlayerWorldSensor
    {
        private Rigidbody2D rb, connectedBody, previousConnectedBody;

        // Reused by every cast. Generous, because we pick the nearest hit ourselves
        private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[16];

        public override void Initialize(PlayerContext _context, PlayerValues _values)
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f; // gravity is applied by the player states
            base.Initialize(_context, _values);

            // Cached for first frame Update calls down the line
            context.gravity = Physics2D.gravity;
        }

        public override void FixedCollectData(PlayerContext context)
        {
            // Set before the base runs: ProbeGround reads context.velocity
            context.velocity = rb.linearVelocity;
            context.gravity = Physics2D.gravity;

            base.FixedCollectData(context);
        }

        public override void ClearData(PlayerContext context)
        {
            base.ClearData(context);
            previousConnectedBody = connectedBody;
            connectedBody = null;
        }

        protected override void CollectConnectedBodyData()
        {
            context.connectionVelocity = Vector3.zero;
            context.connectionAngularVelocity = Vector3.zero;
            if (connectedBody)
            {
                if (connectedBody.bodyType == RigidbodyType2D.Kinematic || connectedBody.mass >= rb.mass)
                {
                    UpdateConnectionState(context);
                }
            }
        }

        /// <summary>
        /// For ground snapping - raycast downwards to check for viable ground,
        /// if it exists use its normal. Later on, ground state will stick us
        /// to this normal.
        /// </summary>
        protected override bool ProbeGround(PlayerContext context, out Vector3 normal)
        {
            normal = Vector3.up;
            if (context.stepsSinceLastGrounded > 1 || context.stepsSinceImpulse <= 2)
            {
                return false;
            }
            var speed = context.velocity.magnitude;
            if (speed > values.maxSnapSpeed)
            {
                return false;
            }
            if (!RaycastDown(rb.position, values.probeDistance, values.probeMask, false, out RaycastHit2D hit))
            {
                return false;
            }
            if (hit.normal.y < GetMinDot(hit.collider.gameObject.layer))
            {
                return false;
            }
            normal = hit.normal;
            connectedBody = hit.rigidbody;
            return true;
        }

        protected override bool ProbeWater()
        {
            var origin = rb.position + Vector2.up * values.submergenceOffset;

            if (!RaycastDown(origin, values.submergenceRange + 1f, values.waterMask, true, out RaycastHit2D hit))
            {
                return false;
            }

            // Distance between the player reference point and water surface.
            float surfaceDistance = values.submergenceOffset - hit.distance;

            return Mathf.Abs(surfaceDistance) <= values.waterProbeDistance;
        }

        /// <summary>
        /// Nearest hit straight down, skipping our own colliders.
        /// Triggers are included or excluded per call, via the filter.
        /// </summary>
        private bool RaycastDown(Vector2 origin, float distance, LayerMask mask, bool includeTriggers, out RaycastHit2D nearest)
        {
            var filter = new ContactFilter2D { useTriggers = includeTriggers };
            filter.SetLayerMask(mask);

            var count = Physics2D.Raycast(origin, Vector2.down, filter, hitBuffer, distance);

            nearest = default;
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = hitBuffer[i];
                // A 2D ray can hit the collider it starts inside (our own), a 3D ray can't
                if (hit.rigidbody == rb) continue;
                if (!found || hit.distance < nearest.distance)
                {
                    nearest = hit;
                    found = true;
                }
            }
            return found;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            EvaluateCollision(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            EvaluateCollision(collision);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if ((values.waterMask & (1 << other.gameObject.layer)) != 0)
            {
                EvaluateSubmergence(other);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if ((values.waterMask & (1 << other.gameObject.layer)) != 0)
            {
                EvaluateSubmergence(other);
            }
        }

        /// <summary>
        /// Given a collision, determine if it is ground,
        /// and update contact counts and normals accordingly
        /// </summary>
        /// <param name="collision"></param>
        private void EvaluateCollision(Collision2D collision)
        {
            // TODO - fix this
            // Informal swim check
            if (values.waterMovement != PlayerValues.WaterMovement.None && submergence > 0f && submergence >= values.swimThreshold)
                return;

            var layer = collision.gameObject.layer;
            var minDot = GetMinDot(layer);
            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector3 normal = collision.GetContact(i).normal;
                // Ground check
                if (normal.y >= minDot)
                {
                    groundContactCount += 1;
                    localGroundContactNormal += normal;
                    connectedBody = collision.rigidbody;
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
                            connectedBody = collision.rigidbody;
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
                        connectedBody = collision.rigidbody;
                    }
                }
            }
        }

        /// <summary>
        /// Similar to a ground check, but for water. Also,
        /// we can measure how "in" the ground (water) we are, via
        /// submergence
        /// </summary>
        private void EvaluateSubmergence(Collider2D collider)
        {
            if (RaycastDown(
                rb.position + Vector2.up * values.submergenceOffset,
                values.submergenceRange + 1f,
                values.waterMask,
                true,
                out RaycastHit2D hit))
            {
                submergence = 1f - hit.distance / values.submergenceRange;
            }
            else
            {
                submergence = 1f;
            }
            if (values.waterMovement != PlayerValues.WaterMovement.None && submergence > 0f && submergence >= values.swimThreshold)
            {
                connectedBody = collider.attachedRigidbody;
            }
        }

        private void UpdateConnectionState(PlayerContext context)
        {
            if (connectedBody == previousConnectedBody)
            {
                var connectionMovement = connectedBody.transform.TransformPoint(connectionLocalPosition) - connectionWorldPosition;
                context.connectionVelocity = connectionMovement / Time.fixedDeltaTime;

                // 2D angular velocity is a float in degrees per second.
                // The context expects a vector in radians per second, so spin around Z.
                context.connectionAngularVelocity = new Vector3(0f, 0f, connectedBody.angularVelocity * Mathf.Deg2Rad);
            }
            connectionWorldPosition = rb.position;
            connectionLocalPosition = connectedBody.transform.InverseTransformPoint(connectionWorldPosition);
        }
    }
}
