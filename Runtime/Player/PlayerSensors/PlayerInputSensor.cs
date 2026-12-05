using UnityEngine;
using UnityEngine.InputSystem;

namespace HerosCode.Toolkit.Player
{
    /// <summary>
    /// Collect information from the player -
    /// populate <see cref="PlayerContext"/>
    /// </summary>
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputSensor : MonoBehaviour, IPlayerSensor
    {
        /// Input
        private PlayerInput playerInput;

        private InputAction moveAction; // Movement
        private InputAction lookAction; // For camera, mainly

        private InputAction[] buttonActions;

        private const float MaxPressAge = 999f;

        public void Initialize(PlayerContext context, PlayerValues values)
        {
            playerInput = GetComponent<PlayerInput>();
            moveAction = playerInput.actions["Move"];
            lookAction = playerInput.actions["Look"];

            // Grab all button actions via <see cref="PlayerButton"/> enum
            buttonActions = new InputAction[(int)PlayerButton.Count];
            for (var i = 0; i < buttonActions.Length; i++)
            {
                // If the PlayerInputActions asset doesn't have a binding for this button, it will return null,
                // so ensure that the PlayerInputActions asset has all the buttons defined in the PlayerButton enum.
                var buttonName = ((PlayerButton)i).ToString();
                buttonActions[i] = playerInput.actions.FindAction(buttonName, false);

                if (buttonActions[i] == null)
                {
                    Debug.LogWarning($"PlayerInputSensor: no action named '{buttonName}' in the Input Actions asset. That button will be ignored.", this);
                }
            }
        }

        public void CollectData(PlayerContext context)
        {
            context.moveInput = moveAction.ReadValue<Vector2>();

            // Look uses mouse if no controllers are connected
            // TODO - unify this in settings choices (mouse v keyboard)
            context.lookInput = lookAction.ReadValue<Vector2>();
            context.lookViaMouse = lookAction.activeControl?.device is Mouse;

            // Loop through the button actions, updating the context's button states
            for (var i = 0; i < buttonActions.Length; i++)
            {
                if (buttonActions[i] == null) continue;
                context.buttons[i].Update(buttonActions[i]);
            }          
        }

        public void ClearData(PlayerContext context) { }

        public void FixedCollectData(PlayerContext context) { }
    }
}
