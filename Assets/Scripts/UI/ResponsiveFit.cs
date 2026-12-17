using UnityEngine;
using UnityEngine.EventSystems;

namespace SlotGame.UI
{
    /// <summary>
    /// Keeps the whole 1920x1080 game layout visible on any screen size or aspect ratio by uniformly scaling
    /// it to fit (letterboxing against the full-bleed background). It only recalculates when the canvas
    /// rect changes, so there is no per-frame cost.
    /// </summary>
    [ExecuteAlways]
    public sealed class ResponsiveFit : UIBehaviour
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private Vector2 referenceSize = new Vector2(1920f, 1080f);

        protected override void OnEnable() { base.OnEnable(); Apply(); }
        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); Apply(); }

        private void Apply()
        {
            if (content == null) return;
            var rect = ((RectTransform)transform).rect;
            if (rect.width <= 0f || rect.height <= 0f) return;

            float scale = Mathf.Min(rect.width / referenceSize.x, rect.height / referenceSize.y);
            content.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
