using System;
using System.Collections.Generic;

namespace SlotGame.Gameplay
{
    /// <summary>Outcome of evaluating one payline.</summary>
    public readonly struct LineResult
    {
        public bool IsWin { get; }
        /// <summary>The symbol the line pays as (the Wild itself for a triple-Wild line).</summary>
        public SlotSymbolData WinningSymbol { get; }
        public int WildCount { get; }
        public bool IsAllWild { get; }

        public LineResult(bool isWin, SlotSymbolData winningSymbol, int wildCount, bool isAllWild)
        {
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            WildCount = wildCount;
            IsAllWild = isAllWild;
        }

        public static LineResult Loss => new LineResult(false, null, 0, false);
    }

    /// <summary>
    /// Pure win-detection logic. Rule: a line wins when every reel shows the same symbol,
    /// where a Wild counts as a match for any symbol.
    /// </summary>
    public static class WinEvaluator
    {
        public static LineResult Evaluate(IReadOnlyList<SlotSymbolData> line)
        {
            if (line == null || line.Count == 0) return LineResult.Loss;

            SlotSymbolData candidate = null; // first non-wild symbol seen
            int wildCount = 0;
            SlotSymbolData wildSymbol = null;

            foreach (var symbol in line)
            {
                if (symbol == null) return LineResult.Loss; // invalid state: never award a win for missing data

                if (symbol.IsWild)
                {
                    wildCount++;
                    wildSymbol = symbol;
                    continue;
                }

                if (candidate == null) candidate = symbol;
                else if (!ReferenceEquals(candidate, symbol)) return LineResult.Loss; // two different regular symbols
            }

            if (candidate == null) return new LineResult(true, wildSymbol, wildCount, true); // all Wilds
            return new LineResult(true, candidate, wildCount, false);
        }
    }
}
