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
            wild = Make("Wild", 4, 200, true);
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
            Assert.AreEqual(200 * 10, new PayoutManager(2).CalculatePayout(10, WinEvaluator.Evaluate(new[] { wild, wild, wild })));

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
            Assert.AreEqual(0.96203, theoretical, 0.0005);
            Assert.AreEqual(0.10835, hit, 0.0005);

            var rng = new SlotRNG(all, new SeededSource(2024));
            const int spins = 1000000; double returned = 0;
            for (int i = 0; i < spins; i++)
                returned += payout.CalculateMultiplier(WinEvaluator.Evaluate(rng.GenerateOutcome(3)));
            Assert.AreEqual(theoretical, returned / spins, 0.03);
        }

        // ---- Payout hierarchy ------------------------------------------------------------------------------------

        [Test] public void SevenWithTwoWilds_Pays80()
        {
            Assert.AreEqual(80, new PayoutManager(2).CalculateMultiplier(WinEvaluator.Evaluate(new[] { wild, seven, wild })));
        }

        [Test] public void TripleWildJackpot_PaysMoreThanEveryOtherLine()
        {
            var payout = new PayoutManager(2);
            int best = RtpCalculator.HighestNonJackpotMultiplier(all, payout, 3);
            int jackpot = payout.CalculateMultiplier(WinEvaluator.Evaluate(new[] { wild, wild, wild }));
            Assert.AreEqual(80, best);
            Assert.Greater(jackpot, best);
        }

        [Test] public void EveryWildBoostedLine_PaysAtLeastItsPlainLine()
        {
            var payout = new PayoutManager(2);
            foreach (var s in new[] { cherry, bell, bar, seven })
            {
                int plain = payout.CalculateMultiplier(WinEvaluator.Evaluate(new[] { s, s, s }));
                int oneWild = payout.CalculateMultiplier(WinEvaluator.Evaluate(new[] { s, wild, s }));
                int twoWild = payout.CalculateMultiplier(WinEvaluator.Evaluate(new[] { wild, s, wild }));
                Assert.Greater(oneWild, plain); Assert.Greater(twoWild, oneWild);
            }
        }

        // ---- Filler symbols mirror the real weights -----------------------------------------------------------------

        [Test] public void FillerRng_UsesSameWeights_ButIndependentSource()
        {
            var filler = new SlotRNG(all, new SystemRandomSource(31337));
            var counts = new Dictionary<SlotSymbolData, int>();
            foreach (var s in all) counts[s] = 0;
            const int draws = 100000;
            for (int i = 0; i < draws; i++) counts[filler.NextSymbol()]++;
            foreach (var s in all) Assert.AreEqual(s.Weight / 90.0, counts[s] / (double)draws, 0.01, s.DisplayName);
        }

        // ---- SpinSession: balance, state machine, duplicate-spin prevention ------------------------------------------

        private SpinSession NewSession(int balance = 1000) =>
            new SpinSession(new PlayerBalance(balance), new PayoutManager(2), new[] { 10, 50, 100 });

        [Test] public void Session_SecondSpinWhileSpinning_IsRefusedAndChargedOnce()
        {
            var session = NewSession();
            Assert.AreEqual((int)SpinStartResult.Started, (int)session.TryStartSpin());
            Assert.AreEqual((int)SpinStartResult.Busy, (int)session.TryStartSpin());
            Assert.AreEqual((int)SpinStartResult.Busy, (int)session.TryStartSpin());
            Assert.AreEqual(990, session.Balance.Current); // only one bet of 10 was taken
        }

        [Test] public void Session_NoSpinDuringResolve_UntilFinished()
        {
            var session = NewSession();
            session.TryStartSpin();
            session.CompleteSpin(LineResult.Loss, out _);
            Assert.AreEqual((int)SpinStartResult.Busy, (int)session.TryStartSpin());
            session.FinishResolve();
            Assert.AreEqual((int)SpinStartResult.Started, (int)session.TryStartSpin());
        }

        [Test] public void Session_InsufficientBalance_RefusesWithoutChangingAnything()
        {
            var session = NewSession(5);
            Assert.AreEqual((int)SpinStartResult.InsufficientFunds, (int)session.TryStartSpin());
            Assert.AreEqual(5, session.Balance.Current);
            Assert.AreEqual((int)SessionState.Idle, (int)session.State);
            Assert.IsTrue(session.IsOutOfCredits);
        }

        [Test] public void Session_WinCreditsPayout_LossCreditsNothing()
        {
            var session = NewSession();
            session.TryStartSpin();                                             // -10
            int payout = session.CompleteSpin(WinEvaluator.Evaluate(new[] { bar, bar, bar }), out int mult);
            Assert.AreEqual(10, mult); Assert.AreEqual(100, payout); Assert.AreEqual(1090, session.Balance.Current);
            session.FinishResolve();
            session.TryStartSpin();                                             // -10
            Assert.AreEqual(0, session.CompleteSpin(LineResult.Loss, out _));
            Assert.AreEqual(1080, session.Balance.Current);
        }

        [Test] public void Session_CompleteWithoutSpin_IsIgnored()
        {
            var session = NewSession();
            Assert.AreEqual(0, session.CompleteSpin(WinEvaluator.Evaluate(new[] { bar, bar, bar }), out _));
            Assert.AreEqual(1000, session.Balance.Current);
        }

        [Test] public void Session_AbortSpin_RefundsBet()
        {
            var session = NewSession();
            session.TryStartSpin(); session.AbortSpin();
            Assert.AreEqual(1000, session.Balance.Current);
            Assert.AreEqual((int)SessionState.Idle, (int)session.State);
        }

        [Test] public void Session_BetChangesOnlyWhenIdle_AndClamp()
        {
            var session = NewSession();
            Assert.IsTrue(session.TrySetBetIndex(2)); Assert.AreEqual(100, session.CurrentBet);
            Assert.IsFalse(session.TrySetBetIndex(99)); // clamps to same index -> no change
            session.TryStartSpin();
            Assert.IsFalse(session.TrySetBetIndex(0));  // locked while spinning
            Assert.AreEqual(100, session.CurrentBet);
        }

        [Test] public void Session_LowerBetToAffordable_AndMaxBetRespectBalance()
        {
            var session = NewSession(60);
            session.TrySetBetIndex(2);                       // 100 > balance
            Assert.AreEqual(1, session.HighestAffordableIndex());   // 50
            Assert.IsTrue(session.LowerBetToAffordable());
            Assert.AreEqual(50, session.CurrentBet);
        }

        [Test] public void Session_Reset_RestoresBalanceBetAndState()
        {
            var session = NewSession();
            session.TrySetBetIndex(2); session.TryStartSpin();
            session.Reset();
            Assert.AreEqual(1000, session.Balance.Current); Assert.AreEqual(10, session.CurrentBet);
            Assert.AreEqual((int)SessionState.Idle, (int)session.State);
        }
    }
}
