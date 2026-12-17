using System;
using System.Collections;
using UnityEngine;
using SlotGame.Gameplay;
using SlotGame.Systems;
using SlotGame.UI;

namespace SlotGame.Core
{
    public enum GameState { Idle, Spinning, Resolving }

    /// <summary>
    /// Top-level flow controller: wires the UI, balance, payout, audio and machine together.
    /// Flow of one spin: validate -> deduct bet -> machine spins (outcome pre-decided by SlotRNG) ->
    /// evaluate -> pay out -> celebrate -> back to Idle.
    /// </summary>
    public sealed class GameManager : MonoBehaviour, IAutoSpinHost
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private SlotMachineController machine;
        [SerializeField] private UIManager ui;
        [SerializeField] private AutoSpinController autoSpin;
        [SerializeField] private KeyboardShortcuts shortcuts;

        private PlayerBalance balance;
        private PayoutManager payoutManager;
        private int betIndex;
        private int autoCountIndex;

        public GameState State { get; private set; } = GameState.Idle;
        public bool IsIdle => State == GameState.Idle;
        public int CurrentBet => config.BetOptions[betIndex];

        private AudioManager Audio => AudioManager.Instance;

        private void Awake()
        {
            if (config == null || machine == null || ui == null)
            {
                Debug.LogError("GameManager is missing references (config, machine or ui).", this);
                enabled = false;
                return;
            }
            if (config.BetOptions == null || config.BetOptions.Length == 0)
            {
                Debug.LogError("GameConfig needs at least one bet option.", config);
                enabled = false;
                return;
            }

            balance = new PlayerBalance(config.StartingBalance);
            payoutManager = new PayoutManager(config.WildMultiplier);
            betIndex = 0;
        }

        private void OnEnable()
        {
            if (!isActiveAndEnabled || balance == null) return;
            balance.Changed += OnBalanceChanged;
            machine.ReelStopped += OnReelStopped;
            machine.SpinCompleted += OnSpinCompleted;
            ui.SpinClicked += HandleSpinClicked;
            ui.BetIncreaseClicked += IncreaseBet;
            ui.BetDecreaseClicked += DecreaseBet;
            ui.MaxBetClicked += SetMaxBet;
            ui.AutoSpinClicked += ToggleAutoSpin;
            ui.AutoCountClicked += CycleAutoCount;
            ui.MuteClicked += ToggleMute;
            ui.PaytableRequested += OpenPaytable;
            ui.ResetConfirmed += ResetGame;
            if (autoSpin != null) autoSpin.StateChanged += RefreshAutoSpinUi;
            if (shortcuts != null)
            {
                shortcuts.Spin += HandleSpinClicked; shortcuts.BetUp += IncreaseBet; shortcuts.BetDown += DecreaseBet;
                shortcuts.ToggleMute += ToggleMute; shortcuts.TogglePaytable += OpenPaytable; shortcuts.Cancel += ui.CloseModals;
            }
        }

        private void OnDisable()
        {
            if (balance == null) return;
            balance.Changed -= OnBalanceChanged;
            machine.ReelStopped -= OnReelStopped;
            machine.SpinCompleted -= OnSpinCompleted;
            ui.SpinClicked -= HandleSpinClicked;
            ui.BetIncreaseClicked -= IncreaseBet;
            ui.BetDecreaseClicked -= DecreaseBet;
            ui.MaxBetClicked -= SetMaxBet;
            ui.AutoSpinClicked -= ToggleAutoSpin;
            ui.AutoCountClicked -= CycleAutoCount;
            ui.MuteClicked -= ToggleMute;
            ui.PaytableRequested -= OpenPaytable;
            ui.ResetConfirmed -= ResetGame;
            if (autoSpin != null) autoSpin.StateChanged -= RefreshAutoSpinUi;
            if (shortcuts != null)
            {
                shortcuts.Spin -= HandleSpinClicked; shortcuts.BetUp -= IncreaseBet; shortcuts.BetDown -= DecreaseBet;
                shortcuts.ToggleMute -= ToggleMute; shortcuts.TogglePaytable -= OpenPaytable; shortcuts.Cancel -= ui.CloseModals;
            }
        }

        private void Start()
        {
            ui.SetBalance(balance.Current, false);
            ui.SetBet(CurrentBet);
            ui.SetWin(0, false);
            ui.SetMuted(Audio != null && Audio.IsMuted);
            RefreshAutoSpinUi();
            ui.SetControlsLocked(false, false);
        }

        // ---- Spin flow ------------------------------------------------------------------------------------------

        private void HandleSpinClicked()
        {
            if (autoSpin != null && autoSpin.IsActive) return; // manual input is ignored while auto-spinning
            RequestSpin();
        }

        /// <summary>Validates and starts a spin. Returns false if the spin was refused.</summary>
        public bool RequestSpin()
        {
            if (State != GameState.Idle || machine.IsSpinning) return false; // prevents overlapping spins
            if (ui.IsModalOpen) return false; // popups block play

            if (!balance.TrySpend(CurrentBet))
            {
                ui.ShowMessage(balance.Current < config.BetOptions[0]
                    ? "Not enough credits!"
                    : "Not enough balance for this bet - lower your bet.");
                if (Audio != null) Audio.PlayError();
                if (balance.Current < config.BetOptions[0]) ui.ShowOutOfCredits();
                return false;
            }

            State = GameState.Spinning;
            ui.HideWin();
            ui.SetWin(0, false);
            ui.SetControlsLocked(true, autoSpin != null && autoSpin.IsActive);
            ui.PlayLeverPull();
            if (Audio != null) { Audio.PlayLever(); Audio.StartSpinLoop(); }

            if (!machine.TrySpin())
            {
                // Should never happen (guarded above), but never leave the player's bet hanging.
                balance.Credit(CurrentBet);
                State = GameState.Idle;
                ui.SetControlsLocked(false, false);
                if (Audio != null) Audio.StopSpinLoop();
                return false;
            }
            return true;
        }

        private void OnReelStopped(int reelIndex)
        {
            if (Audio != null) Audio.PlayReelStop();
        }

        private void OnSpinCompleted(SpinOutcome outcome)
        {
            State = GameState.Resolving;
            if (Audio != null) Audio.StopSpinLoop();
            StartCoroutine(ResolveRoutine(outcome));
        }

        private IEnumerator ResolveRoutine(SpinOutcome outcome)
        {
            int bet = CurrentBet;
            int multiplier = payoutManager.CalculateMultiplier(outcome.Result);
            int payout = payoutManager.CalculatePayout(bet, outcome.Result);

            float presentationTime;
            if (payout > 0)
            {
                balance.Credit(payout);
                bool big = multiplier >= config.BigWinMultiplier;
                machine.SetWinHighlight(true);
                ui.SetWin(payout, true);
                presentationTime = big ? 3.2f : 1.6f;
                string detail = BuildWinDetail(outcome.Result, multiplier);
                ui.ShowWin(payout, big ? WinTier.Big : WinTier.Small, detail, presentationTime);
                if (Audio != null) Audio.PlayWin(big);
            }
            else
            {
                presentationTime = 0.35f;
                ui.ShowMessage("No win - spin again!", 1.5f);
                if (Audio != null) Audio.PlayLose();
            }

            yield return new WaitForSeconds(presentationTime);

            State = GameState.Idle;
            ui.SetControlsLocked(false, autoSpin != null && autoSpin.IsActive);

            // Game over check: cannot afford even the smallest bet.
            if (balance.Current < config.BetOptions[0])
            {
                if (autoSpin != null) autoSpin.Stop();
                ui.ShowOutOfCredits();
            }
            else if (balance.Current < CurrentBet)
            {
                // Step the bet down to the highest affordable value so the player is never stuck.
                while (betIndex > 0 && balance.Current < config.BetOptions[betIndex]) betIndex--;
                ui.SetBet(CurrentBet);
                ui.ShowMessage("Bet lowered to match your balance.");
            }
        }

        private static string BuildWinDetail(LineResult result, int multiplier)
        {
            string name = result.WinningSymbol != null ? result.WinningSymbol.DisplayName.ToUpperInvariant() : "WIN";
            string wilds = result.WildCount > 0 && !result.IsAllWild ? $"  +  {result.WildCount} WILD" : string.Empty;
            return $"3 x {name}{wilds}  =  x{multiplier} BET";
        }

        // ---- Betting --------------------------------------------------------------------------------------------

        private void IncreaseBet() => ChangeBet(betIndex + 1);
        private void DecreaseBet() => ChangeBet(betIndex - 1);

        private void SetMaxBet()
        {
            // Highest bet the player can currently afford.
            int index = config.BetOptions.Length - 1;
            while (index > 0 && balance.Current < config.BetOptions[index]) index--;
            ChangeBet(index);
        }

        private void ChangeBet(int newIndex)
        {
            if (State != GameState.Idle || (autoSpin != null && autoSpin.IsActive)) return;
            newIndex = Mathf.Clamp(newIndex, 0, config.BetOptions.Length - 1);
            if (newIndex == betIndex) return;
            betIndex = newIndex;
            ui.SetBet(CurrentBet);
        }

        private void OnBalanceChanged(int newBalance)
        {
            // Bet deductions update instantly; wins count up smoothly.
            ui.SetBalance(newBalance, animate: State == GameState.Resolving);
        }

        // ---- Bonus / utility features ---------------------------------------------------------------------------

        private void ToggleAutoSpin()
        {
            if (autoSpin == null) return;
            if (autoSpin.IsActive) { autoSpin.Stop(); return; }
            if (State != GameState.Idle) return;
            autoSpin.Begin(this, config.AutoSpinOptions[autoCountIndex]);
        }

        private void CycleAutoCount()
        {
            if (autoSpin != null && autoSpin.IsActive) return;
            autoCountIndex = (autoCountIndex + 1) % config.AutoSpinOptions.Length;
            RefreshAutoSpinUi();
        }

        private void RefreshAutoSpinUi()
        {
            bool active = autoSpin != null && autoSpin.IsActive;
            ui.SetAutoSpinState(active, autoSpin != null ? autoSpin.Remaining : 0, config.AutoSpinOptions[autoCountIndex]);
            ui.SetControlsLocked(State != GameState.Idle, active);
        }

        private void ToggleMute()
        {
            if (Audio == null) return;
            Audio.ToggleMute();
            ui.SetMuted(Audio.IsMuted);
        }

        private void OpenPaytable()
        {
            if (State != GameState.Idle) return;
            ui.ShowPaytable(machine.Symbols, CurrentBet, config.WildMultiplier);
        }

        /// <summary>Restores the starting balance and bet. Safe to call at any time.</summary>
        public void ResetGame()
        {
            if (autoSpin != null) autoSpin.Stop();
            StopAllCoroutines();                      // cancels any in-flight win presentation
            if (autoSpin != null) autoSpin.Stop();    // StopAllCoroutines is per-behaviour; auto-spin has its own
            machine.SetWinHighlight(false);

            betIndex = 0;
            State = machine.IsSpinning ? GameState.Spinning : GameState.Idle;
            balance.Reset();
            ui.SetBalance(balance.Current, false);
            ui.SetBet(CurrentBet);
            ui.SetWin(0, false);
            ui.HideWin();
            ui.ShowMessage("Game reset - good luck!");
            RefreshAutoSpinUi();
            if (State == GameState.Idle) ui.SetControlsLocked(false, false);
        }
    }
}
