using System;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Optional keyboard controls (Space = spin, Up/Down = bet, M = mute, P = paytable, Esc = close popups).
    /// This is the only polling script in the project; it does a handful of key checks per frame.
    /// </summary>
    public sealed class KeyboardShortcuts : MonoBehaviour
    {
        public event Action Spin, BetUp, BetDown, ToggleMute, TogglePaytable, Cancel;

#if ENABLE_LEGACY_INPUT_MANAGER
        private void Update()
        {
            // Space and Enter map to the same action: raise it once per frame even if both are pressed together.
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Spin?.Invoke();
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.RightArrow)) BetUp?.Invoke();
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.LeftArrow)) BetDown?.Invoke();
            if (Input.GetKeyDown(KeyCode.M)) ToggleMute?.Invoke();
            if (Input.GetKeyDown(KeyCode.P)) TogglePaytable?.Invoke();
            if (Input.GetKeyDown(KeyCode.Escape)) Cancel?.Invoke();
        }
#else
        private void Awake()
        {
            // Project uses the new Input System only; the on-screen buttons remain fully functional.
            enabled = false;
        }
#endif
    }
}
