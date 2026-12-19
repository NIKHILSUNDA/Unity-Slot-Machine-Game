using System;
using SlotGame.Gameplay;

namespace SlotGame.Systems
{
    public enum SessionPhase { Idle, Spinning, Resolving }

    public enum SpinStartResult { Started, Busy, InsufficientFunds }

    /// <summary>
    /// Pure (Unity-free) rules for one play session: state machine, bet selection, bet deduction and payout crediting.
    /// GameManager only drives visuals/audio around this class, which makes the rules unit-testable:
    /// overlapping spins are impossible and a spin can never start without a successfully deducted bet.
    /// </summary>
    public sealed class SpinSession
    {
        private readonly int[] betOptions;
        private readonly PayoutManager payoutManager;
        private int betIndex;

        public PlayerBalance Balance { get; }
        public SessionPhase State { get; private set; } = SessionPhase.Idle;
        public int CurrentBet => betOptions[betIndex];
        public int SmallestBet => betOptions[0];
        public int BetIndex => betIndex;
        public int BetOptionCount => betOptions.Length;

        public SpinSession(PlayerBalance balance, PayoutManager payoutManager, int[] betOptions)
        {
            if (betOptions == null || betOptions.Length == 0) throw new ArgumentException("At least one bet option is required.", nameof(betOptions));
            Balance = balance ?? throw new ArgumentNullException(nameof(balance));
            this.payoutManager = payoutManager ?? throw new ArgumentNullException(nameof(payoutManager));
            this.betOptions = betOptions;
        }

        /// <summary>Idle -> Spinning, deducting the bet. Refused (nothing changes) when busy or the balance is too low.</summary>
        public SpinStartResult TryStartSpin()
        {
            if (State != SessionPhase.Idle) return SpinStartResult.Busy;
            if (!Balance.TrySpend(CurrentBet)) return SpinStartResult.InsufficientFunds;
            State = SessionPhase.Spinning;
            return SpinStartResult.Started;
        }

        /// <summary>Spinning -> Resolving. Credits and returns the payout (0 for a loss). Ignored unless a spin is in progress.</summary>
        public int CompleteSpin(LineResult result, out int multiplier)
        {
            multiplier = 0;
            if (State != SessionPhase.Spinning) return 0;
            State = SessionPhase.Resolving;
            multiplier = payoutManager.CalculateMultiplier(result);
            int payout = payoutManager.CalculatePayout(CurrentBet, result);
            if (payout > 0) Balance.Credit(payout);
            return payout;
        }

        /// <summary>Resolving -> Idle once the win presentation is over.</summary>
        public void FinishResolve()
        {
            if (State == SessionPhase.Resolving) State = SessionPhase.Idle;
        }

        /// <summary>Spinning -> Idle with a refund; used if the visual machine refuses to start after the bet was taken.</summary>
        public void AbortSpin()
        {
            if (State != SessionPhase.Spinning) return;
            Balance.Credit(CurrentBet);
            State = SessionPhase.Idle;
        }

        /// <summary>Changes the bet; only allowed while Idle. Returns true if the bet index changed.</summary>
        public bool TrySetBetIndex(int index)
        {
            if (State != SessionPhase.Idle) return false;
            index = Math.Max(0, Math.Min(betOptions.Length - 1, index));
            if (index == betIndex) return false;
            betIndex = index;
            return true;
        }

        /// <summary>Highest bet the balance can cover (at least the smallest bet).</summary>
        public int HighestAffordableIndex()
        {
            int index = betOptions.Length - 1;
            while (index > 0 && Balance.Current < betOptions[index]) index--;
            return index;
        }

        /// <summary>Steps the bet down until it is affordable. Returns true if it changed.</summary>
        public bool LowerBetToAffordable()
        {
            int target = HighestAffordableIndex();
            if (target >= betIndex) return false;
            betIndex = target;
            return true;
        }

        public bool IsOutOfCredits => Balance.Current < SmallestBet;

        public void Reset()
        {
            Balance.Reset();
            betIndex = 0;
            State = SessionPhase.Idle;
        }
    }
}
