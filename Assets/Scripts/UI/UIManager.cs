using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SlotGame.Gameplay;
using SlotGame.Systems;

namespace SlotGame.UI
{
    /// <summary>
    /// View layer. Displays state and raises events for player input; it contains no game rules.
    /// GameManager is the only class that reacts to these events.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Readouts")]
        [SerializeField] private Text balanceText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text messageText;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;
        [SerializeField] private Button maxBetButton;
        [SerializeField] private Button autoButton;
        [SerializeField] private Button autoCountButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text autoButtonLabel;
        [SerializeField] private Text autoCountLabel;
        [SerializeField] private Text muteLabel;

        [Header("Panels")]
        [SerializeField] private PaytablePanel paytablePanel;
        [SerializeField] private GameObject confirmPopup;
        [SerializeField] private Text confirmMessage;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;
        [SerializeField] private WinCelebration winCelebration;
        [SerializeField] private LeverView lever;

        public event Action SpinClicked;
        public event Action BetIncreaseClicked;
        public event Action BetDecreaseClicked;
        public event Action MaxBetClicked;
        public event Action AutoSpinClicked;
        public event Action AutoCountClicked;
        public event Action MuteClicked;
        public event Action ResetConfirmed;
        public event Action PaytableRequested;

        private Coroutine balanceRoutine, winRoutine, messageRoutine;
        private int shownBalance, shownWin;
        private bool awaitingResetConfirm;

        public bool IsPaytableOpen => paytablePanel != null && paytablePanel.IsOpen;

        /// <summary>True while any popup (paytable or confirmation) is blocking the game.</summary>
        public bool IsModalOpen => IsPaytableOpen || (confirmPopup != null && confirmPopup.activeSelf);

        /// <summary>Closes any open popup (Esc key).</summary>
        public void CloseModals()
        {
            if (paytablePanel != null) paytablePanel.Hide();
            HideConfirm();
        }

        private void Awake()
        {
            Bind(spinButton, () => SpinClicked?.Invoke());
            Bind(lever != null ? lever.ClickArea : null, () => SpinClicked?.Invoke());
            Bind(betUpButton, () => BetIncreaseClicked?.Invoke());
            Bind(betDownButton, () => BetDecreaseClicked?.Invoke());
            Bind(maxBetButton, () => MaxBetClicked?.Invoke());
            Bind(autoButton, () => AutoSpinClicked?.Invoke());
            Bind(autoCountButton, () => AutoCountClicked?.Invoke());
            Bind(muteButton, () => MuteClicked?.Invoke());
            Bind(paytableButton, () => PaytableRequested?.Invoke());
            Bind(resetButton, () => ShowConfirm("Reset the game?\nBalance returns to its starting value.", true));
            Bind(confirmYesButton, OnConfirmYes);
            Bind(confirmNoButton, HideConfirm);

            if (confirmPopup != null) confirmPopup.SetActive(false);
            if (paytablePanel != null) paytablePanel.Hide();
            if (messageText != null) messageText.text = string.Empty;
        }

        private static void Bind(Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.AddListener(action);
            // A clicked button stays "selected" in the EventSystem, and Unity's Submit input (Space/Enter) would then
            // click it again on top of our keyboard shortcuts. Clearing the selection removes that duplicate trigger.
            button.onClick.AddListener(ClearSelection);
        }

        private static void ClearSelection()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        // ---- Readouts -------------------------------------------------------------------------------------------

        public void SetBalance(int value, bool animate)
        {
            if (balanceRoutine != null) StopCoroutine(balanceRoutine);
            if (!animate || !isActiveAndEnabled) { shownBalance = value; balanceText.text = Format(value); return; }
            balanceRoutine = StartCoroutine(CountUp(balanceText, shownBalance, value, v => shownBalance = v));
        }

        public void SetBet(int value) => betText.text = Format(value);

        public void SetWin(int value, bool animate)
        {
            if (winRoutine != null) StopCoroutine(winRoutine);
            if (!animate || value == 0 || !isActiveAndEnabled) { shownWin = value; winText.text = Format(value); return; }
            winRoutine = StartCoroutine(CountUp(winText, 0, value, v => shownWin = v));
        }

        public void SetAutoSpinState(bool active, int remaining, int selectedCount)
        {
            if (autoButtonLabel != null) autoButtonLabel.text = active ? $"STOP {remaining}" : "AUTO";
            if (autoCountLabel != null) autoCountLabel.text = $"x{selectedCount}";
        }

        public void SetMuted(bool muted)
        {
            if (muteLabel != null) muteLabel.text = muted ? "SOUND OFF" : "SOUND ON";
        }

        /// <summary>Locks the controls that must not be used mid-spin. AUTO stays enabled so it can be stopped.</summary>
        public void SetControlsLocked(bool locked, bool autoActive)
        {
            SetInteractable(spinButton, !locked);
            if (lever != null) lever.SetInteractable(!locked);
            SetInteractable(betUpButton, !locked && !autoActive);
            SetInteractable(betDownButton, !locked && !autoActive);
            SetInteractable(maxBetButton, !locked && !autoActive);
            SetInteractable(autoCountButton, !locked && !autoActive);
            SetInteractable(paytableButton, !locked && !autoActive);
            SetInteractable(resetButton, !locked && !autoActive);
            SetInteractable(autoButton, !locked || autoActive);
        }

        // ---- Feedback -------------------------------------------------------------------------------------------

        public void PlayLeverPull() { if (lever != null) lever.Pull(); }

        public void ShowWin(int amount, WinTier tier, string detail, float duration)
        {
            if (winCelebration != null) winCelebration.Show(amount, tier, detail, duration);
        }

        public void HideWin() { if (winCelebration != null) winCelebration.HideImmediate(); }

        public void ShowMessage(string text, float seconds = 2.2f)
        {
            if (messageText == null) return;
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
        }

        public void ShowPaytable(IReadOnlyList<SlotSymbolData> symbols, int bet, int wildMultiplier)
        {
            if (paytablePanel != null) paytablePanel.Show(symbols, bet, wildMultiplier);
        }

        public void ShowOutOfCredits()
        {
            ShowConfirm("Out of credits!\nStart a new game with a fresh balance?", true);
        }

        // ---- Popups ---------------------------------------------------------------------------------------------

        private void ShowConfirm(string message, bool isReset)
        {
            awaitingResetConfirm = isReset;
            if (confirmMessage != null) confirmMessage.text = message;
            if (confirmPopup != null) confirmPopup.SetActive(true);
        }

        private void HideConfirm()
        {
            awaitingResetConfirm = false;
            if (confirmPopup != null) confirmPopup.SetActive(false);
        }

        private void OnConfirmYes()
        {
            bool wasReset = awaitingResetConfirm;
            HideConfirm();
            if (wasReset) ResetConfirmed?.Invoke();
        }

        // ---- Helpers --------------------------------------------------------------------------------------------

        private static void SetInteractable(Button button, bool value)
        {
            if (button != null) button.interactable = value;
        }

        private static string Format(int value) => value.ToString("N0");

        private IEnumerator CountUp(Text label, int from, int to, Action<int> store)
        {
            // Duration scales with the size of the change but stays snappy.
            float duration = Mathf.Clamp(Mathf.Abs(to - from) / 800f, 0.35f, 1.4f);
            float t = 0f;
            int lastTick = from;
            while (t < duration)
            {
                t += Time.deltaTime;
                int value = Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
                label.text = Format(value);
                store(value);
                if (Mathf.Abs(value - lastTick) > Mathf.Max(1, Mathf.Abs(to - from) / 12) && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCoin(); lastTick = value;
                }
                yield return null;
            }
            label.text = Format(to);
            store(to);
        }

        private IEnumerator MessageRoutine(string text, float seconds)
        {
            messageText.text = text;
            var color = messageText.color; color.a = 1f; messageText.color = color;
            yield return new WaitForSeconds(seconds);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                color.a = 1f - t / 0.4f; messageText.color = color;
                yield return null;
            }
            messageText.text = string.Empty;
            messageRoutine = null;
        }
    }
}
