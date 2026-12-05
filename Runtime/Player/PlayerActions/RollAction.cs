using UnityEngine;

namespace HerosCode.Toolkit.Player
{
    public class RollAction : IPlayerAction
    {
        private readonly PlayerValues values;
        private readonly PlayerButton activationButton;

        public RollAction(PlayerValues _values, PlayerButton activationButton)
        {
            values = _values;
            this.activationButton = activationButton;
        }

        public bool CanStart(PlayerContext context) => context.onGround && !context.isClimbing && !context.isSwimming;

        public void Start(PlayerContext context)
        {
            context.isRolling = true;
        }

        public bool Tick(PlayerContext context)
        {
            return context.Button(activationButton).Held && !context.isClimbing && !context.isSwimming;
        }

        public void End(PlayerContext context)
        {
            context.isRolling = false;
        }
    }
}
