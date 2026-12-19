using System.Collections;
using UnityEngine;
using SlotGame.Gameplay;
using SlotGame.Systems;
using SlotGame.UI;

namespace SlotGame.Core
{
    /// <summary>
    /// Top-level flow controller: wires UI, audio and the machine to the rules in <see cref="SpinSession"/>.
    /// Flow of one spin: validate + deduct bet -> machine spins (outcome pre-decided by SlotRNG) ->
    /// evaluate + pay out -> celebrate -> back to Idle.
    /// </summary>
    public sealed class GameManager : MonoBehaviour, IAutoSpinHost
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private SlotMachineController machine;
        [SerializeField] private UIManager ui;
        [SerializeField] private AutoSpinController autoSpin;
        [SerializeField] private KeyboardShortcuts shortcuts;

        private SpinSession session;
        private PayoutManager payoutManager;
        private int autoCountIndex;
        private bool wired;

        public SessionPhase State => session != null ? session.State : SessionPhase.Idle;
        public bool IsIdle => State == SessionPhase.Idle;
        public int CurrentBet => session.CurrentBet;
        private bool AutoActive => autoSpin != null && autoSpin.IsActive;
        private AudioManager Audio => AudioManager.Instance;

        private void Awake()
        {
            if (config == null || machine == null || ui == null || config.BetOptions == null || config.BetOptions.Length == 0)
            {
                Debug.LogError("GameManager is missing references (config with bet options, machine or ui).", this);
                enabled = false;
                return;
            }

            payoutManager = new PayoutManager(config.WildMultiplier);
            session = new SpinSession(new PlayerBalance(config.StartingBalance), payoutManager, config.BetOptions);

            // Design guard: the all-Wild jackpot must out-pay every other line.
            if (machine.Symbols != null)
            {
                int best = RtpCalculator.HighestNonJackpotMultiplier(machine.Symbols, payoutManager, machine.ReelCount);
                foreach (var s in machine.Symbols)
                    if (s != null && s.IsWild && s.PayoutMultiplier <= best)
                        Debug.LogWarning($"Jackpot (x{s.PayoutMultiplier}) does not exceed the best non-jackpot line (x{best}).", this);
            }
        }

        private void OnEnable()
        {
            if (session == null || wired) return;
            wired = true;
            session.Balance.Changed += OnBalanceChanged;
            machine.ReelStopped += OnReelStopped;
            machine.SpinCompleted += OnSpinCompleted;
            ui.SpinClicked += HandleSpinInput;
            ui.BetIncreaseClicked += IncreaseBet;
            ui.BetDecreaseClicked += DecreaseBet;
            ui.MaxBetClicked += SetMaxBet;
            ui.AutoSpinClicked += ToggleAutoSpin;
            ui.AutoCountClicked += CycleAutoCount;
            ui.MuteClicked += ToggleMute;
            ui.PaytableRequested += OpenPaytable;
            ui.ResetConfirmed += ResetGame;
            if (autoSpin != null) autoSpin.StateChanged += RefreshControls;
            if (shortcuts != null)
            {
                shortcuts.Spin += HandleSpinInput; shortcuts.BetUp += IncreaseBet; shortcuts.BetDown += DecreaseBet;
                shortcuts.ToggleMute += ToggleMute; shortcuts.TogglePaytable += TogglePaytable; shortcuts.Cancel += ui.CloseModals;
            }
        }

        private void OnDisable()
        {
            if (!wired) return;
            wired = false;
            session.Balance.Changed -= OnBalanceChanged;
            machine.ReelStopped -= OnReelStopped;
            machine.SpinCompleted -= OnSpinCompleted;
            ui.SpinClicked -= HandleSpinInput;
            ui.BetIncreaseClicked -= IncreaseBet;
            ui.BetDecreaseClicked -= DecreaseBet;
            ui.MaxBetClicked -= SetMaxBet;
            ui.AutoSpinClicked -= ToggleAutoSpin;
            ui.AutoCountClicked -= CycleAutoCount;
            ui.MuteClicked -= ToggleMute;
            ui.PaytableRequested -= OpenPaytable;
            ui.ResetConfirmed -= ResetGame;
            if (autoSpin != null) autoSpin.StateChanged -= RefreshControls;
            if (shortcuts != null)
            {
                shortcuts.Spin -= HandleSpinInput; shortcuts.BetUp -= IncreaseBet; shortcuts.BetDown -= DecreaseBet;
                shortcuts.ToggleMute -= ToggleMute; shortcuts.TogglePaytable -= TogglePaytable; shortcuts.Cancel -= ui.CloseModals;
            }
        }

        private void Start()
        {
            ui.SetBalance(session.Balance.Current, false);
            ui.SetBet(CurrentBet);
            ui.SetWin(0, false);
            ui.SetMuted(Audio != null && Audio.IsMuted);
            RefreshControls();
        }

        // ---- Spin flow ------------------------------------------------------------------------------------------

        /// <summary>Manual spin input (button, lever, keyboard). Ignored while auto-spinning.</summary>
        private void HandleSpinInput()
        {
            if (AutoActive) return;
            RequestSpin();
        }

        /// <summary>Validates and starts a spin. Returns false if it was refused for any reason.</summary>
        public bool RequestSpin()
        {
            if (session == null || ui.IsModalOpen || machine.IsSpinning) return false;

            switch (session.TryStartSpin())
            {
                case SpinStartResult.Busy:
                    return false; // duplicate input while a spin/win presentation is running

                case SpinStartResult.InsufficientFunds:
                    if (autoSpin != null) autoSpin.Stop();
                    if (Audio != null) Audio.PlayError();
                    if (session.IsOutOfCredits) { ui.ShowMessage("Not enough credits!"); ui.ShowOutOfCredits(); }
                    else
                    {
                        ui.ShowMessage("Not enough balance for this bet - lower your bet.");
                        if (session.LowerBetToAffordable()) ui.SetBet(CurrentBet);
                    }
                    return false;
            }

            ui.HideWin();
            ui.SetWin(0, false);
            RefreshControls();
            ui.PlayLeverPull();
            if (Audio != null) { Audio.PlayLever(); Audio.StartSpinLoop(); }

            if (!machine.TrySpin())
            {
                session.AbortSpin(); // refund: never leave the player's bet hanging
                if (Audio != null) Audio.StopSpinLoop();
                RefreshControls();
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
            if (Audio != null) Audio.StopSpinLoop();
            int payout = session.CompleteSpin(outcome.Result, out int multiplier); // Spinning -> Resolving, credits winnings
            if (session.State != SessionPhase.Resolving) return; // not expecting a result (e.g. reset mid-spin)
            StartCoroutine(ResolveRoutine(outcome, payout, multiplier));
        }

        private IEnumerator ResolveRoutine(SpinOutcome outcome, int payout, int multiplier)
        {
            float presentationTime;
            if (payout > 0)
            {
                bool big = multiplier >= config.BigWinMultiplier;
                machine.SetWinHighlight(true);
                ui.SetWin(payout, true);
                presentationTime = big ? 3.2f : 1.6f;
                ui.ShowWin(payout, big ? WinTier.Big : WinTier.Small, BuildWinDetail(outcome.Result, multiplier), presentationTime);
                if (Audio != null) Audio.PlayWin(big);
            }
            else
            {
                presentationTime = 0.35f;
                ui.ShowMessage("No win - spin again!", 1.5f);
                if (Audio != null) Audio.PlayLose();
            }

            yield return new WaitForSeconds(presentationTime);

            session.FinishResolve();

            if (session.IsOutOfCredits)
            {
                if (autoSpin != null) autoSpin.Stop();
                ui.ShowOutOfCredits();
            }
            else if (session.LowerBetToAffordable())
            {
                ui.SetBet(CurrentBet);
                ui.ShowMessage("Bet lowered to match your balance.");
            }
            RefreshControls();
        }

        private static string BuildWinDetail(LineResult result, int multiplier)
        {
            string name = result.WinningSymbol != null ? result.WinningSymbol.DisplayName.ToUpperInvariant() : "WIN";
            string wilds = result.WildCount > 0 && !result.IsAllWild ? $"  +  {result.WildCount} WILD" : string.Empty;
            string title = result.IsAllWild ? "JACKPOT  3 x WILD" : $"3 x {name}{wilds}";
            return $"{title}  =  x{multiplier} BET";
        }

        // ---- Betting --------------------------------------------------------------------------------------------

        private bool CanChangeSettings => session.State == SessionPhase.Idle && !AutoActive && !ui.IsModalOpen;

        private void IncreaseBet() => ChangeBet(session.BetIndex + 1);
        private void DecreaseBet() => ChangeBet(session.BetIndex - 1);
        private void SetMaxBet() => ChangeBet(session.HighestAffordableIndex());

        private void ChangeBet(int newIndex)
        {
            if (!CanChangeSettings) return;
            if (session.TrySetBetIndex(newIndex)) ui.SetBet(CurrentBet);
        }

        private void OnBalanceChanged(int newBalance)
        {
            // Bet deductions update instantly; wins count up smoothly.
            ui.SetBalance(newBalance, animate: session.State == SessionPhase.Resolving);
        }

        // ---- Auto-spin, paytable, sound, reset --------------------------------------------------------------------

        private void ToggleAutoSpin()
        {
            if (autoSpin == null) return;
            if (AutoActive) { autoSpin.Stop(); return; }
            if (!CanChangeSettings) return;
            autoSpin.Begin(this, config.AutoSpinOptions[autoCountIndex]);
        }

        private void CycleAutoCount()
        {
            if (!CanChangeSettings) return;
            autoCountIndex = (autoCountIndex + 1) % config.AutoSpinOptions.Length;
            RefreshControls();
        }

        private void RefreshControls()
        {
            if (session == null) return;
            ui.SetAutoSpinState(AutoActive, autoSpin != null ? autoSpin.Remaining : 0, config.AutoSpinOptions[autoCountIndex]);
            ui.SetControlsLocked(session.State != SessionPhase.Idle, AutoActive);
        }

        private void ToggleMute()
        {
            if (Audio == null) return;
            Audio.ToggleMute();
            ui.SetMuted(Audio.IsMuted);
        }

        // The paytable can only be opened between rounds and never during auto-spin (it would stall the run).
        private void OpenPaytable()
        {
            if (!CanChangeSettings) return;
            ui.ShowPaytable(machine.Symbols, CurrentBet, config.WildMultiplier);
        }

        private void TogglePaytable()
        {
            if (ui.IsPaytableOpen) ui.CloseModals();
            else OpenPaytable();
        }

        /// <summary>Restores the starting balance and bet. Only acts between rounds.</summary>
        public void ResetGame()
        {
            if (session.State == SessionPhase.Spinning) return; // reels are moving; ignore
            if (autoSpin != null) autoSpin.Stop();
            StopAllCoroutines();                  // cancels an in-flight win presentation on this behaviour
            machine.SetWinHighlight(false);
            session.Reset();
            ui.SetBalance(session.Balance.Current, false);
            ui.SetBet(CurrentBet);
            ui.SetWin(0, false);
            ui.HideWin();
            ui.ShowMessage("Game reset - good luck!");
            RefreshControls();
        }
    }
}
