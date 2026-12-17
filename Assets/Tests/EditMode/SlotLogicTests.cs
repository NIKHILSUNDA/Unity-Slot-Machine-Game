using System.Collections.Generic;
using NUnit.Framework;
using SlotGame.Gameplay;
using SlotGame.Systems;
using UnityEngine;

namespace SlotGame.Tests
{
    /// <summary>EditMode tests for the pure maths: win detection, payouts, RNG distribution, balance and RTP.</summary>
    public sealed class SlotLogicTests
    {
        private SlotSymbolData cherry, bell, bar, seven, wild;
        private List<SlotSymbolData> all;

        // Deterministic random source so the statistical tests are reproducible.
        private sealed class SeededSource : IRandomSource
        {
            private readonly System.Random rng;
            public SeededSource(int seed) { rng = new System.Random(seed); }
            public int Range(int min, int max) => rng.Next(min, max);
        }

        private static SlotSymbolData Make(string name, int weight, int payout, bool isWild)
        {
            var s = ScriptableObject.CreateInstance<SlotSymbolData>();
            s.Configure(name, null, weight, payout, isWild);
            return s;
        }

        [SetUp]
        public void SetUp()
        {
            cherry = Make("Cherry", 30, 3, false);
            bell = Make("Bell", 24, 5, false);
            bar = Make("Bar", 20, 10, false);
            seven = Make("Seven", 12, 20, false);
            wild = Make("Wild", 4, 50, true);
            all = new List<SlotSymbolData> { cherry, bell, bar, seven, wild };
        }

        [Test] public void ThreeMatchingSymbols_Win()
        {
            var r = WinEvaluator.Evaluate(new[] { bell, bell, bell });
            Assert.IsTrue(r.IsWin); Assert.AreSame(bell, r.WinningSymbol); Assert.AreEqual(0, r.WildCount);
        }

        [Test] public void MixedSymbols_Lose() =>
            Assert.IsFalse(WinEvaluator.Evaluate(new[] { bell, bell, cherry }).IsWin);

        [Test] public void WildSubstitutes_InAnyPosition()
        {
            foreach (var line in new[] { new[] { wild, seven, seven }, new[] { seven, wild, seven }, new[] { seven, seven, wild } })
            {
                var r = WinEvaluator.Evaluate(line);
                Assert.IsTrue(r.IsWin); Assert.AreSame(seven, r.WinningSymbol); Assert.AreEqual(1, r.WildCount);
            }
        }

        [Test] public void WildCannotBridgeTwoDifferentSymbols() =>
            Assert.IsFalse(WinEvaluator.Evaluate(new[] { bell, wild, cherry }).IsWin);

        [Test] public void TripleWild_IsAllWild()
        {
            var r = WinEvaluator.Evaluate(new[] { wild, wild, wild });
            Assert.IsTrue(r.IsWin); Assert.IsTrue(r.IsAllWild);
        }

        [Test] public void NullOrEmptyLine_IsLoss()
        {
            Assert.IsFalse(WinEvaluator.Evaluate(null).IsWin);
            Assert.IsFalse(WinEvaluator.Evaluate(new SlotSymbolData[0]).IsWin);
            Assert.IsFalse(WinEvaluator.Evaluate(new SlotSymbolData[] { bell, null, bell }).IsWin);
        }

        [Test] public void Payout_BetTimesSymbolMultiplier()
        {
            var payout = new PayoutManager(2);
            Assert.AreEqual(500, payout.CalculatePayout(50, WinEvaluator.Evaluate(new[] { bar, bar, bar })));
        }

        [Test] public void Payout_EachWildDoublesTheWin()
        {
            var payout = new PayoutManager(2);
            Assert.AreEqual(2 * 5 * 10, payout.CalculatePayout(10, WinEvaluator.Evaluate(new[] { bell, wild, bell })));
            Assert.AreEqual(4 * 5 * 10, payout.CalculatePayout(10, WinEvaluator.Evaluate(new[] { bell, wild, wild })));
        }

        [Test] public void Payout_TripleWildPaysWildValueWithoutStacking() =>
            Assert.AreEqual(50 * 10, new PayoutManager(2).CalculatePayout(10, WinEvaluator.Evaluate(new[] { wild, wild, wild })));

        [Test] public void Payout_LossAndInvalidBet_PayNothing()
        {
            var payout = new PayoutManager(2);
            Assert.AreEqual(0, payout.CalculatePayout(10, LineResult.Loss));
            Assert.AreEqual(0, payout.CalculatePayout(0, WinEvaluator.Evaluate(new[] { bell, bell, bell })));
        }

        [Test] public void Balance_PreventsOverspendAndNegativeValues()
        {
            var balance = new PlayerBalance(100);
            Assert.IsFalse(balance.TrySpend(101)); Assert.AreEqual(100, balance.Current);
            Assert.IsTrue(balance.TrySpend(100)); Assert.AreEqual(0, balance.Current);
            Assert.IsFalse(balance.TrySpend(10));
            balance.Credit(-5); Assert.AreEqual(0, balance.Current);
            balance.Credit(40); Assert.AreEqual(40, balance.Current);
            balance.Reset(); Assert.AreEqual(100, balance.Current);
        }

        [Test] public void Rng_FrequenciesMatchWeights()
        {
            var rng = new SlotRNG(all, new SeededSource(12345));
            var counts = new Dictionary<SlotSymbolData, int>();
            foreach (var s in all) counts[s] = 0;
            const int draws = 200000;
            for (int i = 0; i < draws; i++) counts[rng.NextSymbol()]++;

            double total = 90; // sum of weights
            foreach (var s in all)
                Assert.AreEqual(s.Weight / total, counts[s] / (double)draws, 0.01, s.DisplayName);
        }

        [Test] public void Rng_ReelsAreIndependent_NotAlwaysIdentical()
        {
            var rng = new SlotRNG(all, new SeededSource(99));
            int differing = 0;
            for (int i = 0; i < 1000; i++)
            {
                var o = rng.GenerateOutcome(3);
                if (o[0] != o[1] || o[1] != o[2]) differing++;
            }
            Assert.Greater(differing, 700);
        }

        [Test] public void Rtp_SimulationMatchesExactEnumeration()
        {
            var payout = new PayoutManager(2);
            RtpCalculator.Calculate(all, payout, 3, out double theoretical, out double hit);
            Assert.AreEqual(0.9489, theoretical, 0.001);
            Assert.AreEqual(0.108, hit, 0.001);

            var rng = new SlotRNG(all, new SeededSource(2024));
            const int spins = 1000000; double returned = 0;
            for (int i = 0; i < spins; i++)
                returned += payout.CalculateMultiplier(WinEvaluator.Evaluate(rng.GenerateOutcome(3)));
            Assert.AreEqual(theoretical, returned / spins, 0.03);
        }
    }
}
