using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SlotGame.Core;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// One scrolling reel. The reel is an infinite virtual strip: symbol index j sits at
    /// y = (j - travel) * spacing, so increasing "travel" moves symbols downward. A fixed pool of cell views is
    /// repositioned every frame, and each cell's symbol is looked up from the virtual index.
    ///
    /// Spin lifecycle (single coroutine, no Update loop):
    ///   1. Accelerate with a smoothstep ramp, then cruise at max speed until the stop time.
    ///   2. Pin the target symbols into the strip a few symbols ahead (off-screen) and decelerate with a
    ///      quadratic ease-out whose end point is an exact integer travel, so symbols land perfectly aligned.
    ///   3. Overshoot slightly, then settle back (the small "bounce" that sells a mechanical reel).
    /// </summary>
    public sealed class ReelController : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private RectTransform strip;          // parent of the symbol cells (centered in the mask)
        [SerializeField] private SlotSymbol cellPrefab;
        [Tooltip("Rendered size (px) of each symbol. The supplied art is 96px; it is drawn smaller so neighbouring symbols never overlap.")]
        [SerializeField, Min(1f)] private float symbolSize = 78f;
        [Tooltip("Empty pixels between two neighbouring symbols.")]
        [SerializeField, Min(0f)] private float symbolGap = 8f;

        private const int CellCount = 7; // covers every virtual index that can be visible in a ~2.5-symbol window

        private SlotSymbol[] cells;
        private IReadOnlyList<SlotSymbolData> allSymbols;
        private SlotRNG fillerRng;                         // decorative filler only; separate instance AND separate random source from the outcome RNG
        private float symbolSpacing;                       // distance between symbol centres = size + gap
        private GameConfig config;

        private readonly Dictionary<int, SlotSymbolData> pinned = new Dictionary<int, SlotSymbolData>();
        private readonly Dictionary<int, SlotSymbolData> fillerCache = new Dictionary<int, SlotSymbolData>();

        private float travel;
        private float speedNormalized;
        private Coroutine spinRoutine;
        private Coroutine pulseRoutine;

        public bool IsSpinning { get; private set; }

        /// <summary>The symbol currently resting on the payline (centre row).</summary>
        public SlotSymbolData CenterSymbol => SymbolAt(Mathf.RoundToInt(travel));

        public void Initialize(IReadOnlyList<SlotSymbolData> symbols, GameConfig gameConfig, int visualSeed)
        {
            if (symbols == null || symbols.Count == 0) throw new ArgumentException("Reel needs at least one symbol.");
            if (cellPrefab == null || strip == null) throw new InvalidOperationException($"{name}: strip or cell prefab is not assigned.");

            allSymbols = symbols;
            config = gameConfig;
            // Filler uses the SAME weights as the real game, so the symbols that flash past mirror the true odds
            // (rare symbols are rare while spinning too) without touching the outcome RNG.
            fillerRng = new SlotRNG(symbols, new SystemRandomSource(visualSeed));
            symbolSpacing = symbolSize + symbolGap;

            cells = new SlotSymbol[CellCount];
            for (int i = 0; i < CellCount; i++)
            {
                cells[i] = Instantiate(cellPrefab, strip);
                cells[i].Rect.sizeDelta = new Vector2(symbolSize, symbolSize);
            }

            // Start with a random but valid resting window.
            RestAt(0, RandomFiller(), RandomFiller(), RandomFiller());
        }

        /// <summary>Instantly shows a static window (top, centre, bottom) and resets the strip origin.</summary>
        public void RestAt(int newTravel, SlotSymbolData top, SlotSymbolData center, SlotSymbolData bottom)
        {
            travel = newTravel;
            pinned.Clear();
            fillerCache.Clear();
            pinned[newTravel + 1] = top;
            pinned[newTravel] = center;
            pinned[newTravel - 1] = bottom;
            speedNormalized = 0f;
            Layout();
        }

        /// <summary>Starts spinning and stops on <paramref name="target"/> after <paramref name="spinTime"/> seconds.</summary>
        public void Spin(SlotSymbolData target, float spinTime, Action<ReelController> onStopped)
        {
            if (IsSpinning || target == null) return; // guard against overlapping spins
            StopWinPulse();
            spinRoutine = StartCoroutine(SpinRoutine(target, spinTime, onStopped));
        }

        private IEnumerator SpinRoutine(SlotSymbolData target, float spinTime, Action<ReelController> onStopped)
        {
            IsSpinning = true;
            float maxSpeed = config.MaxSpinSpeed;

            // Phase 1: accelerate (smoothstep) then cruise.
            float elapsed = 0f;
            float speed = 0f;
            spinTime = Mathf.Max(spinTime, config.AccelerationTime + 0.1f);
            while (elapsed < spinTime)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float k = Mathf.Clamp01(elapsed / config.AccelerationTime);
                speed = maxSpeed * (k * k * (3f - 2f * k));
                travel += speed * dt;
                speedNormalized = speed / maxSpeed;
                Layout();
                yield return null;
            }

            // Phase 2: choose an integer landing index far enough ahead to stay off-screen while we pin it.
            int landing = Mathf.CeilToInt(travel + config.DecelerationSymbols);
            pinned.Clear();
            pinned[landing + 1] = RandomFiller(); // symbol above the payline
            pinned[landing] = target;             // symbol ON the payline (the RNG outcome)
            pinned[landing - 1] = RandomFiller(); // symbol below the payline

            float startTravel = travel;
            float distance = (landing + config.LandingOvershoot) - startTravel;
            float duration = Mathf.Max(0.2f, 2f * distance / Mathf.Max(speed, 1f)); // ease-out keeps entry velocity
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                travel = startTravel + distance * (2f * u - u * u);   // quadratic ease-out
                speedNormalized = Mathf.Max(0f, 1f - u) * Mathf.Clamp01(speed / maxSpeed);
                Layout();
                yield return null;
            }

            // Phase 3: settle back from the overshoot onto the exact landing position.
            float overshootStart = travel;
            t = 0f;
            while (t < config.SettleTime)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / config.SettleTime));
                travel = Mathf.Lerp(overshootStart, landing, u);
                speedNormalized = 0f;
                Layout();
                yield return null;
            }

            // Re-base the strip at 0 so float precision never degrades over long sessions.
            RestAt(0, pinned[landing + 1], pinned[landing], pinned[landing - 1]);
            IsSpinning = false;
            spinRoutine = null;
            onStopped?.Invoke(this);
        }

        /// <summary>Pulses the payline symbol to highlight a win.</summary>
        public void StartWinPulse()
        {
            StopWinPulse();
            pulseRoutine = StartCoroutine(WinPulseRoutine());
        }

        public void StopWinPulse()
        {
            if (pulseRoutine != null) { StopCoroutine(pulseRoutine); pulseRoutine = null; }
            if (cells == null) return;
            foreach (var cell in cells) cell.Rect.localScale = Vector3.one;
        }

        private IEnumerator WinPulseRoutine()
        {
            SlotSymbol center = null;
            foreach (var cell in cells) if (Mathf.Abs(cell.Rect.anchoredPosition.y) < 1f) center = cell;
            if (center == null) yield break;

            float t = 0f;
            while (true)
            {
                t += Time.deltaTime * 7f;
                float s = 1.05f + 0.05f * Mathf.Sin(t); // max 1.10 x 78px < 86px pitch, so the pulse never overlaps neighbours
                center.Rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }

        private void OnDisable()
        {
            // If the object is disabled mid-spin Unity stops the coroutines; make sure state does not stay stuck.
            IsSpinning = false;
            spinRoutine = null;
            pulseRoutine = null;
        }

        /// <summary>Positions every pooled cell for the current travel value.</summary>
        private void Layout()
        {
            int firstIndex = Mathf.FloorToInt(travel) - CellCount / 2;
            for (int i = 0; i < CellCount; i++)
            {
                int index = firstIndex + i;
                var cell = cells[i];
                cell.SetSymbol(SymbolAt(index));
                cell.Rect.anchoredPosition = new Vector2(0f, (index - travel) * symbolSpacing);
                cell.SetMotionBlur(speedNormalized);
            }
            PruneFillerCache(firstIndex);
        }

        private SlotSymbolData SymbolAt(int index)
        {
            if (pinned.TryGetValue(index, out var fixedSymbol)) return fixedSymbol;
            if (!fillerCache.TryGetValue(index, out var filler))
            {
                filler = RandomFiller();
                fillerCache[index] = filler;
            }
            return filler;
        }

        private SlotSymbolData RandomFiller() => fillerRng.NextSymbol();

        private readonly List<int> staleKeys = new List<int>(16);
        private void PruneFillerCache(int firstVisibleIndex)
        {
            if (fillerCache.Count < 24) return;
            staleKeys.Clear();
            foreach (var key in fillerCache.Keys) if (key < firstVisibleIndex - 2) staleKeys.Add(key);
            foreach (var key in staleKeys) fillerCache.Remove(key);
        }
    }
}
