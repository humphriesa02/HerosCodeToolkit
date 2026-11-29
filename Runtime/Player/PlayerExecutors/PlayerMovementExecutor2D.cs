using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// The 2D physics backend for <see cref="PlayerMovementExecutor"/>.
    /// The body never rotates. Facing is a sprite flip, if a sprite is assigned.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovementExecutor2D : PlayerMovementExecutor
    {
        [SerializeField, Tooltip("Optional. Flipped on X to face the look direction. Assumes the art faces right. Found in children if left empty")]
        private SpriteRenderer sprite;

        private Rigidbody2D rb;

        public override void Initialize(PlayerContext context, PlayerValues values)
        {
            base.Initialize(context, values);
            rb = GetComponent<Rigidbody2D>();
            if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        }

        protected override void ApplyVelocity(Vector3 velocity)
        {
            rb.linearVelocity = velocity;
        }

        protected override void ApplyRotation(PlayerContext context)
        {
            var x = context.lookDirection.x;
            if (sprite != null && Mathf.Abs(x) > 0.01f)
            {
                sprite.flipX = x < 0f;
            }

            // Nothing to ease in 2D, so a snap request is always honored
            context.snapLook = false;
        }
    }
}
