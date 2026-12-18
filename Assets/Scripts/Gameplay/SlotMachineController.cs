using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SlotGame.Core;

namespace SlotGame.Gameplay
{
    /// <summary>The result of one spin: what landed on each reel and how the line evaluated.</summary>
    public readonly struct SpinOutcome
    {
        public IReadOnlyList<SlotSymbolData> Line { get; }
        public LineResult Result { get; }
        public SpinOutcome(IReadOnlyList<SlotSymbolData> line, LineResult result) { Line = line; Result = result; }
    }

    /// <summary>
    /// Orchestrates the reels. The outcome is generated up-front by <see cref="SlotRNG"/>, then each reel is
    /// told which symbol to land on with a staggered stop time. Only one spin can run at a time.
    /// </summary>
    public sealed class SlotMachineController : MonoBehaviour
    {
        [SerializeField] private ReelController[] reels;
        [SerializeField] private SlotSymbolData[] symbols;
        [SerializeField] private GameConfig config;

        private SlotRNG rng;
        private Coroutine spinRoutine;

        public bool IsSpinning { get; private set; }
        public int ReelCount => reels != null ? reels.Length : 0;

        /// <summary>Raised when a spin begins (after the bet was accepted by the caller).</summary>
        public event Action SpinStarted;
        /// <summary>Raised each time a reel comes to rest, with its index.</summary>
        public event Action<int> ReelStopped;
        /// <summary>Raised once all reels have stopped, with the evaluated outcome.</summary>
        public event Action<SpinOutcome> SpinCompleted;

        public IReadOnlyList<SlotSymbolData> Symbols => symbols;

        private void Awake()
        {
            if (reels == null || reels.Length == 0 || symbols == null || symbols.Length == 0 || config == null)
            {
                Debug.LogError("SlotMachineController is missing reels, symbols or config.", this);
                enabled = false;
                return;
            }

            rng = new SlotRNG(symbols, new UnityRandomSource());
            for (int i = 0; i < reels.Length; i++)
                reels[i].Initialize(symbols, config, Environment.TickCount + i * 7919);
        }

        /// <summary>Starts a spin. Returns false if one is already running or the machine is not ready.</summary>
        public bool TrySpin()
        {
            if (IsSpinning || !enabled || rng == null) return false;
            var target = TakeForcedOutcome() ?? rng.GenerateOutcome(reels.Length);   // 1. decide the result first
            spinRoutine = StartCoroutine(SpinRoutine(target));  // 2. then animate towards it
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private SlotSymbolData[] forcedOutcome;

        /// <summary>QA hook (editor / development builds only): the next spin lands exactly on these symbols, one per reel.</summary>
        public void ForceNextOutcome(params SlotSymbolData[] line)
        {
            forcedOutcome = line != null && line.Length == ReelCount ? line : null;
        }

        private SlotSymbolData[] TakeForcedOutcome()
        {
            var result = forcedOutcome;
            forcedOutcome = null;
            return result;
        }
#else
        private static SlotSymbolData[] TakeForcedOutcome() => null; // stripped from release builds
#endif

        public void SetWinHighlight(bool on)
        {
            foreach (var reel in reels)
            {
                if (on) reel.StartWinPulse();
                else reel.StopWinPulse();
            }
        }

        private IEnumerator SpinRoutine(SlotSymbolData[] target)
        {
            IsSpinning = true;
            SpinStarted?.Invoke();
            SetWinHighlight(false);

            int stopped = 0;
            for (int i = 0; i < reels.Length; i++)
            {
                // Each reel keeps spinning a little longer than the previous one, so they stop one by one.
                float spinTime = config.FirstReelSpinTime + i * config.ReelStopStagger;
                reels[i].Spin(target[i], spinTime, reel =>
                {
                    stopped++;
                    ReelStopped?.Invoke(Array.IndexOf(reels, reel));
                });
            }

            while (stopped < reels.Length) yield return null;

            // Safety net: the picture on screen must equal the generated outcome.
            for (int i = 0; i < reels.Length; i++)
            {
                if (!ReferenceEquals(reels[i].CenterSymbol, target[i]))
                    Debug.LogError($"Reel {i} landed on {reels[i].CenterSymbol?.DisplayName} but outcome was {target[i].DisplayName}.");
            }

            IsSpinning = false;
            spinRoutine = null;
            SpinCompleted?.Invoke(new SpinOutcome(target, WinEvaluator.Evaluate(target)));
        }

        private void OnDisable()
        {
            IsSpinning = false;
            spinRoutine = null;
        }
    }
}
