using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using SlotGame.Systems;

namespace SlotGame.UI
{
    /// <summary>Win banner with pop-in animation, glow pulse and confetti. Small wins are modest, big wins go all out.</summary>
    public sealed class WinCelebration : MonoBehaviour
    {
        [SerializeField] private CanvasGroup bannerGroup;
        [SerializeField] private RectTransform bannerRect;
        [SerializeField] private Text titleText;
        [SerializeField] private Text amountText;
        [SerializeField] private Text detailText;
        [SerializeField] private Image glow;
        [SerializeField] private ConfettiBurst confetti;
        [SerializeField] private Color smallWinColor = new Color(1f, 0.86f, 0.35f);
        [SerializeField] private Color bigWinColor = new Color(1f, 0.45f, 0.2f);

        private Coroutine routine;

        private void Awake() => HideImmediate();

        /// <summary>Shows the banner and hides it again after <paramref name="duration"/> seconds.</summary>
        public void Show(int amount, WinTier tier, string detail, float duration)
        {
            if (tier == WinTier.None) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine(amount, tier, detail, duration));
        }

        public void HideImmediate()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            if (bannerGroup != null) { bannerGroup.alpha = 0f; bannerGroup.gameObject.SetActive(false); }
        }

        private IEnumerator ShowRoutine(int amount, WinTier tier, string detail, float duration)
        {
            bool big = tier == WinTier.Big;
            titleText.text = big ? "BIG WIN!" : "YOU WIN!";
            titleText.color = big ? bigWinColor : smallWinColor;
            detailText.text = detail;
            amountText.text = amount.ToString("N0") + " G";
            bannerGroup.gameObject.SetActive(true);

            // Confetti: one burst for a small win, three escalating bursts for a big win.
            Vector2 origin = new Vector2(0f, -120f);
            confetti.Emit(big ? 70 : 28, origin, big ? 1500f : 1000f);
            if (big) StartCoroutine(ExtraBursts(origin));

            // Pop-in: overshoot scale + fade.
            float t = 0f;
            const float popTime = 0.4f;
            while (t < popTime)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / popTime);
                float overshoot = 1f + 0.18f * Mathf.Sin(u * Mathf.PI) * (1f - u * 0.3f);
                bannerRect.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, u)) * overshoot;
                bannerGroup.alpha = u;
                yield return null;
            }
            bannerRect.localScale = Vector3.one;
            bannerGroup.alpha = 1f;

            // Hold with a gentle glow pulse.
            float hold = Mathf.Max(0.2f, duration - popTime - 0.3f);
            t = 0f;
            while (t < hold)
            {
                t += Time.deltaTime;
                if (glow != null)
                {
                    var c = glow.color; c.a = 0.55f + 0.35f * Mathf.Sin(t * 8f); glow.color = c;
                    glow.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 6f));
                }
                yield return null;
            }

            // Fade out.
            t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                bannerGroup.alpha = 1f - t / 0.3f;
                yield return null;
            }
            HideImmediate();
        }

        private IEnumerator ExtraBursts(Vector2 origin)
        {
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.45f);
                confetti.Emit(60, origin + new Vector2(Random.Range(-300f, 300f), 0f), 1400f);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            }
        }
    }
}
