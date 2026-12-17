using System;
using SlotGame.Gameplay;

namespace SlotGame.Systems
{
    /// <summary>Converts a LineResult plus a bet into a payout. Pure maths, no Unity dependencies.</summary>
    public sealed class PayoutManager
    {
        private readonly int wildMultiplierPerWild;

        /// <param name="wildMultiplierPerWild">Each Wild inside a winning line multiplies the win by this factor.</param>
        public PayoutManager(int wildMultiplierPerWild = 2)
        {
            this.wildMultiplierPerWild = Math.Max(1, wildMultiplierPerWild);
        }

        /// <summary>Total multiplier applied to the bet (symbol payout x Wild bonus). Zero for a losing line.</summary>
        public int CalculateMultiplier(LineResult result)
        {
            if (!result.IsWin || result.WinningSymbol == null) return 0;

            long multiplier = result.WinningSymbol.PayoutMultiplier;
            if (!result.IsAllWild) // a triple-Wild pays the Wild's own (jackpot) value, no extra stacking
            {
                for (int i = 0; i < result.WildCount; i++) multiplier *= wildMultiplierPerWild;
            }
            return (int)Math.Min(multiplier, int.MaxValue);
        }

        public int CalculatePayout(int bet, LineResult result)
        {
            if (bet <= 0) return 0;
            long payout = (long)bet * CalculateMultiplier(result);
            return (int)Math.Min(payout, int.MaxValue);
        }
    }
}
