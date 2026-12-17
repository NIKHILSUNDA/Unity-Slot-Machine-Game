using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SlotGame.Gameplay;

namespace SlotGame.UI
{
    /// <summary>Popup listing every symbol's payout for the current bet. Rows are built from the symbol data, so edits to payouts show up automatically.</summary>
    public sealed class PaytablePanel : MonoBehaviour
    {
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private Text footerText;
        [SerializeField] private Font font;
        [SerializeField] private Button closeButton;

        private readonly List<GameObject> rows = new List<GameObject>();

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
        }

        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(Hide);
        }

        public bool IsOpen => gameObject.activeSelf;

        public void Show(IReadOnlyList<SlotSymbolData> symbols, int bet, int wildMultiplier)
        {
            Rebuild(symbols, bet);
            footerText.text = $"3 matching symbols on the payline win.  WILD substitutes for any symbol and multiplies the win x{wildMultiplier} per WILD.  3 WILDs pay the jackpot.";
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        private void Rebuild(IReadOnlyList<SlotSymbolData> symbols, int bet)
        {
            foreach (var row in rows) Destroy(row);
            rows.Clear();

            // Highest payout first.
            var sorted = new List<SlotSymbolData>(symbols);
            sorted.Sort((a, b) => b.PayoutMultiplier.CompareTo(a.PayoutMultiplier));

            foreach (var symbol in sorted)
            {
                var row = new GameObject(symbol.DisplayName + "Row", typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(rowContainer, false);
                row.GetComponent<LayoutElement>().preferredHeight = 70f;
                var layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 24f; layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = false; layout.childControlHeight = false;
                layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;

                // Three icons = "3 of a kind".
                for (int i = 0; i < 3; i++) AddIcon(row.transform, symbol.Sprite, 62f);
                AddLabel(row.transform, symbol.IsWild ? "WILD JACKPOT" : symbol.DisplayName.ToUpperInvariant(), 260f, TextAnchor.MiddleLeft, 30);
                AddLabel(row.transform, $"x{symbol.PayoutMultiplier}", 120f, TextAnchor.MiddleRight, 34);
                AddLabel(row.transform, $"= {symbol.PayoutMultiplier * bet:N0} G", 190f, TextAnchor.MiddleRight, 30);
                rows.Add(row);
            }
        }

        private static void AddIcon(Transform parent, Sprite sprite, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);
        }

        private void AddLabel(Transform parent, string text, float width, TextAnchor anchor, int size)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            label.font = font; label.fontSize = size; label.fontStyle = FontStyle.Bold;
            label.alignment = anchor; label.color = Color.white; label.text = text; label.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, 62f);
        }
    }
}
