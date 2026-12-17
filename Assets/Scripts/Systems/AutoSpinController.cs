using System;
using System.Collections;
using UnityEngine;

namespace SlotGame.Systems
{
    /// <summary>What the auto-spin loop needs from the game; keeps this class decoupled from GameManager.</summary>
    public interface IAutoSpinHost
    {
        bool IsIdle { get; }
        bool RequestSpin();
    }

    /// <summary>Runs a limited number of consecutive spins, stopping on request, when spins run out, or when a spin is refused (e.g. insufficient balance).</summary>
    public sealed class AutoSpinController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float delayBetweenSpins = 0.5f;

        private IAutoSpinHost host;
        private Coroutine routine;

        public bool IsActive => routine != null;
        public int Remaining { get; private set; }

        /// <summary>Raised whenever the active flag or remaining count changes.</summary>
        public event Action StateChanged;

        public void Begin(IAutoSpinHost autoSpinHost, int spins)
        {
            if (autoSpinHost == null || spins <= 0 || IsActive) return;
            host = autoSpinHost;
            Remaining = spins;
            routine = StartCoroutine(Run());
            StateChanged?.Invoke();
        }

        public void Stop()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            Remaining = 0;
            StateChanged?.Invoke();
        }

        private IEnumerator Run()
        {
            while (Remaining > 0)
            {
                while (!host.IsIdle) yield return null;               // wait for any win presentation to finish
                yield return new WaitForSeconds(delayBetweenSpins);
                while (!host.IsIdle) yield return null;

                if (!host.RequestSpin()) break;                         // refused (no balance etc.) -> end the run
                Remaining--;
                StateChanged?.Invoke();
                while (!host.IsIdle) yield return null;
            }

            routine = null;
            Remaining = 0;
            StateChanged?.Invoke();
        }

        private void OnDisable()
        {
            routine = null;
            Remaining = 0;
        }
    }
}
