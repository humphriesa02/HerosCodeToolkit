using UnityEngine;

namespace HerosCode.Toolkit.Misc
{
    /// <summary>
    /// Simple buoyancy script.
    /// Applied to an object with a Rigidbody (or Rigidbody2D),
    /// they will float in water bodies.
    /// </summary>
    public abstract class Buoyancy : MonoBehaviour
    {
        [SerializeField, Tooltip("How far above each buoyancy point the water probe starts (meters)")]
        private float submergenceOffset = 0.5f;

        [SerializeField, Min(0.1f), Tooltip("Probe depth over which submergence goes from 0 to 1 (meters)")]
        private float submergenceRange = 1f;

        [SerializeField, Min(0f), Tooltip("Total upward push at full submergence, as a multiple of gravity. 1 = neutral, above 1 floats up. Shared evenly between the points")]
        private float buoyancy = 1f;

        [SerializeField, Tooltip("Buoyancy points in local space. Leave empty for a single point at the pivot. Spread them out for stability, e.g. the lower corners of a crate")]
        private Vector3[] buoyancyOffsets = default;

        [SerializeField, Tooltip("Only count a point as submerged if it is actually inside the water volume. Turn on if the object gets lifted when it only touches the edge of the water")]
        private bool safeFloating = false;

        [SerializeField, Range(0f, 10f), Tooltip("How quickly water slows movement and spin")]
        private float waterDrag = 1f;

        [SerializeField, Tooltip("The layer that represents water")]
        private LayerMask waterMask = 0;

        private float[] submergence;

        protected LayerMask WaterMask => waterMask;

        #region Subclass hooks

        /// <summary>
        /// Is the body asleep? A sleeping body stays asleep instead of being woken by buoyancy.
        /// </summary>
        protected abstract bool IsSleeping { get; }

        /// <summary>
        /// Push the body up against its own gravity at a world point.
        /// 'lift' is a multiple of gravity: 1 cancels gravity for this point.
        /// </summary>
        protected abstract void ApplyLift(Vector3 worldPoint, float lift);

        /// <summary>
        /// Multiply linear and angular velocity by the same factor (0..1).
        /// </summary>
        protected abstract void ApplyDrag(float factor);

        /// <summary>
        /// Cast straight down looking for the water surface. Must hit triggers.
        /// </summary>
        protected abstract bool RaycastWater(Vector3 origin, float distance, out float hitDistance);

        /// <summary>
        /// Is this point actually inside a water volume?
        /// </summary>
        protected abstract bool IsInWater(Vector3 point);

        #endregion

        /// <summary>
        /// Subclasses override to fetch their body, then call base.Awake.
        /// </summary>
        protected virtual void Awake()
        {
            // An unassigned array would throw, so fall back to one point at the pivot
            if (buoyancyOffsets == null || buoyancyOffsets.Length == 0)
            {
                buoyancyOffsets = new[] { Vector3.zero };
            }
            submergence = new float[buoyancyOffsets.Length];
        }

        protected virtual void FixedUpdate()
        {
            var count = buoyancyOffsets.Length;
            var liftPerPoint = buoyancy / count;
            var totalSubmergence = 0f;

            for (var i = 0; i < count; i++)
            {
                if (submergence[i] <= 0f) continue;

                // Each point pushes against gravity, scaled by how deep it is
                ApplyLift(transform.TransformPoint(buoyancyOffsets[i]), liftPerPoint * submergence[i]);

                totalSubmergence += submergence[i];

                // Reset here, the trigger callbacks refill it during the next physics step
                submergence[i] = 0f;
            }

            if (totalSubmergence <= 0f) return;

            // One drag for the whole body, based on the average submergence.
            // Exponential drag is always between 0 and 1 and behaves the same at any step size
            ApplyDrag(Mathf.Exp(-waterDrag * (totalSubmergence / count) * Time.fixedDeltaTime));
        }

        /// <summary>
        /// Is this layer one of the water layers?
        /// </summary>
        protected bool IsWater(int layer)
        {
            return (waterMask & (1 << layer)) != 0;
        }

        /// <summary>
        /// For each point, raycast down from above it to find the water surface.
        /// Hit distance 0 = the surface is at probe height, so the point is fully submerged.
        /// Hit distance >= range = the surface is too far below, so the point is not submerged.
        /// Subclasses call this from their trigger callbacks.
        /// </summary>
        protected void EvaluateSubmergence()
        {
            var probeOffset = Vector3.up * submergenceOffset;

            for (var i = 0; i < buoyancyOffsets.Length; i++)
            {
                var p = probeOffset + transform.TransformPoint(buoyancyOffsets[i]);

                if (RaycastWater(p, submergenceRange + 1f, out float hitDistance))
                {
                    submergence[i] = Mathf.Clamp01(1f - hitDistance / submergenceRange);
                }
                else if (!safeFloating || IsInWater(p))
                {
                    // The probe starts inside the water volume, and a ray doesn't hit a collider it begins inside
                    submergence[i] = 1f;
                }
            }
        }
    }
}
