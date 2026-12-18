using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>Abstraction over the random source so the maths can be unit-tested with a seeded generator.</summary>
    public interface IRandomSource
    {
        /// <summary>Returns an integer in [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);
    }

    /// <summary>Production random source backed by UnityEngine.Random, seeded once from entropy.</summary>
    public sealed class UnityRandomSource : IRandomSource
    {
        public UnityRandomSource()
        {
            // Mix several entropy sources so two sessions never share a seed (Unity's default seed is time-based only).
            int seed = Environment.TickCount ^ Guid.NewGuid().GetHashCode() ^ (int)(DateTime.UtcNow.Ticks & 0x7FFFFFFF);
            UnityEngine.Random.InitState(seed);
        }

        public int Range(int minInclusive, int maxExclusive) => UnityEngine.Random.Range(minInclusive, maxExclusive);
    }

    /// <summary>Independent System.Random-backed source. Used for decorative reel filler so it can never consume or influence the outcome stream.</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly System.Random random;
        public SystemRandomSource(int seed) { random = new System.Random(seed); }
        public int Range(int minInclusive, int maxExclusive) => random.Next(minInclusive, maxExclusive);
    }

    /// <summary>
    /// Decides the outcome of a spin BEFORE any animation starts. The reels are then told where to land, so
    /// what the player sees is always exactly what was generated. Each reel is an independent weighted draw.
    /// This class has no knowledge of Unity visuals.
    /// </summary>
    public sealed class SlotRNG
    {
        private readonly IReadOnlyList<SlotSymbolData> symbols;
        private readonly IRandomSource random;
        private readonly int totalWeight;

        public SlotRNG(IReadOnlyList<SlotSymbolData> symbols, IRandomSource random)
        {
            if (symbols == null || symbols.Count == 0) throw new ArgumentException("At least one symbol is required.", nameof(symbols));
            this.symbols = symbols;
            this.random = random ?? throw new ArgumentNullException(nameof(random));

            foreach (var symbol in symbols)
            {
                if (symbol == null) throw new ArgumentException("Symbol list contains a null entry.", nameof(symbols));
                totalWeight += symbol.Weight;
            }
            if (totalWeight <= 0) throw new ArgumentException("Total symbol weight must be greater than zero.", nameof(symbols));
        }

        /// <summary>Weighted draw of a single symbol (cumulative-weight lookup).</summary>
        public SlotSymbolData NextSymbol()
        {
            int roll = random.Range(0, totalWeight);
            int cumulative = 0;
            foreach (var symbol in symbols)
            {
                cumulative += symbol.Weight;
                if (roll < cumulative) return symbol;
            }
            return symbols[symbols.Count - 1]; // unreachable while weights are consistent; keeps the compiler happy
        }

        /// <summary>Generates the symbol that will stop on the payline of each reel.</summary>
        public SlotSymbolData[] GenerateOutcome(int reelCount)
        {
            if (reelCount <= 0) throw new ArgumentOutOfRangeException(nameof(reelCount));
            var outcome = new SlotSymbolData[reelCount];
            for (int i = 0; i < reelCount; i++) outcome[i] = NextSymbol();
            return outcome;
        }
    }
}
