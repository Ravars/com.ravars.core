#if RAVARS_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace Ravars.Core.UI
{
    public class InputStateMonitor : MonoBehaviour
    {
        public enum InputMode
        {
            MouseKeyboard,
            Gamepad
        }

        public InputMode CurrentMode { get; private set; } = InputMode.MouseKeyboard;

        private void OnEnable()
        {
            InputUser.onChange += OnInputUserChange;
        }

        private void OnDisable()
        {
            InputUser.onChange -= OnInputUserChange;
        }

        private void OnInputUserChange(InputUser user, InputUserChange change, InputDevice device)
        {
            if (change == InputUserChange.DevicePaired || change == InputUserChange.DeviceUnpaired) return;

            if (device is Gamepad)
            {
                SetMode(InputMode.Gamepad);
            }
            else if (device is Keyboard || device is Mouse)
            {
                SetMode(InputMode.MouseKeyboard);
            }
        }

        private void SetMode(InputMode newMode)
        {
            if (CurrentMode == newMode) return;
            
            CurrentMode = newMode;
            
            switch (CurrentMode)
            {
                case InputMode.MouseKeyboard:
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                    break;
                case InputMode.Gamepad:
                    Cursor.visible = false;
                    Cursor.lockState = CursorLockMode.Locked;
                    // In a real project, we'd also force EventSystem selection here
                    break;
            }

            Debug.Log($"Input Mode Switched to: {CurrentMode}");
        }
    }
}
#endif
