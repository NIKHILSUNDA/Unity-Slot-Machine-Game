using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// View for one symbol cell on a reel strip. A reel owns a small pool of these and re-assigns the
    /// symbol they display as they scroll, so no objects are created or destroyed while spinning.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class SlotSymbol : MonoBehaviour
    {
        [SerializeField] private Image image;

        private RectTransform rectTransform;

        public SlotSymbolData Data { get; private set; }
        public RectTransform Rect => rectTransform != null ? rectTransform : (rectTransform = (RectTransform)transform);

        private void Awake()
        {
            if (image == null) image = GetComponent<Image>();
        }

        public void SetSymbol(SlotSymbolData data)
        {
            if (ReferenceEquals(Data, data)) return; // avoid redundant UI rebuilds every frame
            Data = data;
            if (image == null) image = GetComponent<Image>();
            image.sprite = data != null ? data.Sprite : null;
            image.enabled = data != null && data.Sprite != null;
        }

        /// <summary>Vertical stretch used to fake motion blur while the reel is moving fast.</summary>
        public void SetMotionBlur(float amount)
        {
            Rect.localScale = new Vector3(1f, 1f + amount * 0.3f, 1f);
            var c = image.color; c.a = 1f - amount * 0.25f; image.color = c;
        }
    }
}
