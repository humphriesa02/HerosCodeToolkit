using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    public class PlayerAnimationExecutor : MonoBehaviour, IPlayerExecutor
    {
        [SerializeField, Tooltip("Retrieved from child visual object")]
        private Animator animator;

        private bool wasGrounded, wasClimbing, wasSwimming;

        public void Initialize(PlayerContext context, PlayerValues values)
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        public void Execute(PlayerContext context)
        {
            // A trigger lingers until something consumes it, so drop leftovers when the state flips
            if (context.onGround != wasGrounded || context.isClimbing != wasClimbing || context.isSwimming != wasSwimming)
            {
                animator.ResetTrigger("jump");
            }
            wasGrounded = context.onGround;
            wasClimbing = context.isClimbing;
            wasSwimming = context.isSwimming;

            animator.SetFloat("speed", context.moveInput.magnitude);
            animator.SetBool("grounded", context.onGround);
            animator.SetBool("climbing", context.isClimbing);
            animator.SetBool("swimming", context.isSwimming);
            if (!string.IsNullOrEmpty(context.animTrigger))
            {
                animator.SetTrigger(context.animTrigger);
            }
        }
    }
}
