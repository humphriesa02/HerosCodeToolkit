namespace HerosCode.Toolkit.Player
{
    public class LockOnAction : IPlayerAction
    {
        private readonly PlayerButton button;

        public LockOnAction(PlayerButton _button)
        {
            button = _button;
        }

        public bool CanStart(PlayerContext context) => true;

        public void Start(PlayerContext context)
        {
            context.isLockedOn = true;
        }

        public bool Tick(PlayerContext context)
        {
            return context.Button(button).Held;
        }

        public void End(PlayerContext context)
        {
            context.isLockedOn = false;
        }
    }
}
