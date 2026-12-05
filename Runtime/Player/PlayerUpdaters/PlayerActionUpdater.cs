using System.Collections.Generic;

namespace HerosCode.Toolkit.Player
{
    public class PlayerActionUpdater : IPlayerUpdater
    {
        // Actions
        public JumpAction jumpAction;
        public TripleJumpAction tripleJumpAction;
        public DiveAction diveAction;
        public WaterDiveAction waterDiveAction;
        public PunchAction punchAction;
        public RollAction rollAction;
        public LockOnAction lockOnAction;
        private readonly List<(PlayerButton button, IPlayerAction action)> bindings = new();
        private readonly IPlayerAction[] active = new IPlayerAction[(int)PlayerButton.Count];

        public void Bind(PlayerButton button, IPlayerAction action) => bindings.Add((button, action));

        public PlayerActionUpdater(PlayerContext context, PlayerValues values)
        {
            jumpAction = new(values);
            tripleJumpAction = new(values);
            diveAction = new(values);
            waterDiveAction = new(values);
            punchAction = new(values);
            rollAction = new(values, PlayerButton.RightTrigger);
            lockOnAction = new(PlayerButton.LeftTrigger);

            //Bind(PlayerButton.South, tripleJumpAction);
            Bind(PlayerButton.South, jumpAction);
            Bind(PlayerButton.East, diveAction);
            Bind(PlayerButton.East, punchAction);
            Bind(PlayerButton.RightTrigger, rollAction);
            Bind(PlayerButton.LeftTrigger, lockOnAction);
        }

        public void Tick(PlayerContext context)
        {
            // Iterate on actions that are live
            for (var i = 0; i < active.Length; i++)
            {
                if (active[i] == null) continue;
                if (!active[i].Tick(context))
                {
                    active[i].End(context);
                    active[i] = null;
                }
            }

            // Check if any actions are ready to start, and if so, start them and add them to the active list
            foreach (var (button, action) in bindings)
            {
                var i = (int)button;
                if (active[i] != null) continue;

                var state = context.Button(button);
                if (state.HasBufferedPress && action.CanStart(context))
                {
                    state.ConsumePress();
                    action.Start(context);
                    active[i] = action;
                }
            }
        }
    }
}
