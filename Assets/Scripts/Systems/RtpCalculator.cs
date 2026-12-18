using System.Collections.Generic;
using SlotGame.Gameplay;

namespace SlotGame.Systems
{
    /// <summary>
    /// Computes the exact theoretical return-to-player and hit frequency by enumerating every possible
    /// reel combination, so the published numbers always match the real configuration.
    /// </summary>
    public static class RtpCalculator
    {
        public static void Calculate(IReadOnlyList<SlotSymbolData> symbols, PayoutManager payout, int reelCount,
                                     out double rtp, out double hitFrequency)
        {
            rtp = 0;
            hitFrequency = 0;

            double totalWeight = 0;
            foreach (var s in symbols) totalWeight += s.Weight;
            if (totalWeight <= 0) return;

            var line = new SlotSymbolData[reelCount];
            int combinations = 1;
            for (int i = 0; i < reelCount; i++) combinations *= symbols.Count;

            for (int c = 0; c < combinations; c++)
            {
                int index = c;
                double probability = 1;
                for (int r = 0; r < reelCount; r++)
                {
                    var symbol = symbols[index % symbols.Count];
                    index /= symbols.Count;
                    line[r] = symbol;
                    probability *= symbol.Weight / totalWeight;
                }

                int multiplier = payout.CalculateMultiplier(WinEvaluator.Evaluate(line));
                if (multiplier > 0) hitFrequency += probability;
                rtp += probability * multiplier;
            }
        }

        /// <summary>
        /// Largest multiplier any line can pay that is NOT the all-Wild jackpot. A sound pay table keeps the jackpot strictly above this.
        /// </summary>
        public static int HighestNonJackpotMultiplier(IReadOnlyList<SlotSymbolData> symbols, PayoutManager payout, int reelCount)
        {
            int best = 0;
            var line = new SlotSymbolData[reelCount];
            int combinations = 1;
            for (int i = 0; i < reelCount; i++) combinations *= symbols.Count;
            for (int c = 0; c < combinations; c++)
            {
                int index = c;
                for (int r = 0; r < reelCount; r++) { line[r] = symbols[index % symbols.Count]; index /= symbols.Count; }
                var result = WinEvaluator.Evaluate(line);
                if (result.IsAllWild) continue;
                best = System.Math.Max(best, payout.CalculateMultiplier(result));
            }
            return best;
        }
    }
}
