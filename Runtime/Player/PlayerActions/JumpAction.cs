using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    public class JumpAction : IPlayerAction
    {
        private readonly PlayerValues values;

        public JumpAction(PlayerValues _values)
        {
            values = _values;
        }

        public bool CanStart(PlayerContext context)
        {
            return !context.isSwimming && (context.onGround || context.onSteep || (values.maxAirJumps > 0 && context.jumpPhase <= values.maxAirJumps));
        }

        public void Start(PlayerContext context)
        {
            Vector3 jumpDirection;

            if (context.onGround)
            {
                context.jumpPhase = 0;
                jumpDirection = context.contactNormal;
            }
            else if (context.onSteep)
            {
                jumpDirection = context.steepNormal;
                context.jumpPhase = 0;
            }
            else
            {
                if (context.jumpPhase == 0)
                {
                    context.jumpPhase = 1;
                }
                jumpDirection = context.contactNormal;
            }
            context.jumpPhase += 1;
            // vertical bias
            jumpDirection = (jumpDirection + Vector3.up).normalized;

            var jumpSpeed = Mathf.Sqrt(-2f * context.gravity.y * values.jumpHeight);
            if (context.inWater)
            {
                jumpSpeed *= Mathf.Max(0f, 1f - context.submergence / values.swimThreshold);
            }
            var alignedSpeed = Vector3.Dot(context.velocity, jumpDirection);
            if (alignedSpeed > 0f)
            {
                jumpSpeed = Mathf.Max(jumpSpeed - alignedSpeed, 0f);
            }
            context.pendingImpulse += jumpDirection * jumpSpeed;
            context.animTrigger = "jump";
        }

        public bool Tick(PlayerContext context) => false;
        public void End(PlayerContext context) { }
    }
}
