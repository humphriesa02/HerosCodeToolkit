using UnityEngine;

namespace HerosCode.Toolkit.Misc
{
    /// <summary>
    /// Buoyancy in 2D
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Buoyancy2D : Buoyancy
    {
        private Rigidbody2D body;
        private ContactFilter2D waterFilter;

        // Reused by every query. Generous, because we pick the nearest hit ourselves
        private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[16];
        private readonly Collider2D[] overlapBuffer = new Collider2D[8];

        protected override bool IsSleeping => body.IsSleeping();

        protected override void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            // Water volumes are triggers, so triggers must be included
            waterFilter = new ContactFilter2D { useTriggers = true };
            waterFilter.SetLayerMask(WaterMask);

            base.Awake();
        }

        protected override void ApplyLift(Vector3 worldPoint, float lift)
        {
            // The gravity this body is actually pulled by, including its own gravityScale
            var acceleration = -Physics2D.gravity * body.gravityScale * lift;

            // 2D has no acceleration mode, so convert to a force with the body's mass
            body.AddForceAtPosition(acceleration * body.mass, worldPoint, ForceMode2D.Force);
        }

        protected override void ApplyDrag(float factor)
        {
            body.linearVelocity *= factor;
            body.angularVelocity *= factor;
        }

        protected override bool RaycastWater(Vector3 origin, float distance, out float hitDistance)
        {
            var count = Physics2D.Raycast(origin, Vector2.down, waterFilter, hitBuffer, distance);

            hitDistance = 0f;
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = hitBuffer[i];
                // A 2D ray can hit the collider it starts inside (our own), a 3D ray can't
                if (hit.rigidbody == body) continue;
                if (!found || hit.distance < hitDistance)
                {
                    hitDistance = hit.distance;
                    found = true;
                }
            }
            return found;
        }

        protected override bool IsInWater(Vector3 point)
        {
            var count = Physics2D.OverlapPoint(point, waterFilter, overlapBuffer);
            for (var i = 0; i < count; i++)
            {
                if (overlapBuffer[i].attachedRigidbody != body) return true;
            }
            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsWater(other.gameObject.layer)) EvaluateSubmergence();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // A sleeping body stays asleep instead of being woken by buoyancy
            if (!IsSleeping && IsWater(other.gameObject.layer)) EvaluateSubmergence();
        }
    }
}
