using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerWorldSensor3D : PlayerWorldSensor
    {
        private Rigidbody rb, connectedBody, previousConnectedBody;

        public override void Initialize(PlayerContext _context, PlayerValues _values)
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false; // Use our own custom gravity

            base.Initialize(_context, _values);

            // Cached for first frame Update calls down the line
            context.gravity = Physics.gravity;
        }

        public override void FixedCollectData(PlayerContext context)
        {
            context.velocity = rb.linearVelocity;
            context.gravity = Physics.gravity;

            base.FixedCollectData(context);
        }

        public override void ClearData(PlayerContext context)
        {
            base.ClearData(context);
            previousConnectedBody = connectedBody;
            connectedBody = null;
        }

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
            if (!Physics.Raycast(
                rb.position,
                Vector3.down,
                out RaycastHit hit,
                values.probeDistance,
                values.probeMask,
                QueryTriggerInteraction.Ignore))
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
            var origin = rb.position + Vector3.up * values.submergenceOffset;

            if (!Physics.Raycast(
                origin,
                Vector3.down,
                out RaycastHit hit,
                values.submergenceRange + 1f,
                values.waterMask,
                QueryTriggerInteraction.Collide))
            {
                return false;
            }

            // Distance between the player reference point and water surface.
            var surfaceDistance = values.submergenceOffset - hit.distance;

            return Mathf.Abs(surfaceDistance) <= values.waterProbeDistance;
        }

        private void OnCollisionEnter(Collision collision)
        {
            EvaluateCollision(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            EvaluateCollision(collision);
        }

        private void OnTriggerEnter(Collider other)
        {
            if ((values.waterMask & (1 << other.gameObject.layer)) != 0)
            {
                EvaluateSubmergence(other);
            }
        }

        private void OnTriggerStay(Collider other)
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
        private void EvaluateCollision(Collision collision)
        {
            // TODO - fix this
            // Informal swim check
            if (values.waterMovement != PlayerValues.WaterMovement.None && submergence > 0f && submergence >= values.swimThreshold)
                return;

            var layer = collision.gameObject.layer;
            var minDot = GetMinDot(layer);
            for (int i = 0; i < collision.contactCount; i++)
            {
                var normal = collision.GetContact(i).normal;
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
        private void EvaluateSubmergence(Collider collider)
        {
            if (Physics.Raycast(rb.position + Vector3.up * values.submergenceOffset,
                Vector3.down, out RaycastHit hit, values.submergenceRange + 1f,
                values.waterMask, QueryTriggerInteraction.Collide)
                )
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

        protected override void CollectConnectedBodyData()
        {
            context.connectionVelocity = Vector3.zero;
            context.connectionAngularVelocity = Vector3.zero;
            if (connectedBody)
            {
                if (connectedBody.isKinematic || connectedBody.mass >= rb.mass)
                {
                    UpdateConnectionState(context);
                }
            }
        }
        private void UpdateConnectionState(PlayerContext context)
        {
            if (connectedBody == previousConnectedBody)
            {
                var connectionMovement = connectedBody.transform.TransformPoint(connectionLocalPosition) - connectionWorldPosition;
                context.connectionVelocity = connectionMovement / Time.fixedDeltaTime;
                context.connectionAngularVelocity = connectedBody.angularVelocity;
            }
            connectionWorldPosition = rb.position;
            connectionLocalPosition = connectedBody.transform.InverseTransformPoint(connectionWorldPosition);
        }
    }
}
