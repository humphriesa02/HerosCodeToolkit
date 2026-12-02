using UnityEngine;

namespace HerosCode.Toolkit.Misc
{
    /// <summary>
    /// Buoyancy in 3D
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Buoyancy3D : Buoyancy
    {
        private Rigidbody body;

        protected override bool IsSleeping => body.IsSleeping();

        protected override void Awake()
        {
            body = GetComponent<Rigidbody>();
            base.Awake();
        }

        protected override void ApplyLift(Vector3 worldPoint, float lift)
        {
            body.AddForceAtPosition(
                -Physics.gravity * lift,
                worldPoint,
                ForceMode.Acceleration
            );
        }

        protected override void ApplyDrag(float factor)
        {
            body.linearVelocity *= factor;
            body.angularVelocity *= factor;
        }

        protected override bool RaycastWater(Vector3 origin, float distance, out float hitDistance)
        {
            if (Physics.Raycast(
                    origin, Vector3.down, out RaycastHit hit, distance,
                    WaterMask, QueryTriggerInteraction.Collide))
            {
                hitDistance = hit.distance;
                return true;
            }

            hitDistance = 0f;
            return false;
        }

        protected override bool IsInWater(Vector3 point)
        {
            return Physics.CheckSphere(point, 0.01f, WaterMask, QueryTriggerInteraction.Collide);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsWater(other.gameObject.layer)) EvaluateSubmergence();
        }

        private void OnTriggerStay(Collider other)
        {
            // A sleeping body stays asleep instead of being woken by buoyancy
            if (!IsSleeping && IsWater(other.gameObject.layer)) EvaluateSubmergence();
        }
    }
}
