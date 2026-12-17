using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SlotGame.Systems;

namespace SlotGame.UI
{
    /// <summary>Adds hover/press scaling and a click sound to any Button. Event-driven, no Update loop.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.06f;
        [SerializeField] private float pressedScale = 0.94f;
        [SerializeField] private bool playClickSound = true;

        private Button button;
        private Vector3 baseScale;
        private Coroutine scaleRoutine;
        private bool hovering;

        private void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
            if (playClickSound) button.onClick.AddListener(OnClicked);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClicked);
        }

        private void OnDisable()
        {
            transform.localScale = baseScale; // never leave a button stuck at a hover/press scale
            scaleRoutine = null;
            hovering = false;
        }

        private void OnClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        public void OnPointerEnter(PointerEventData e) { hovering = true; ScaleTo(Interactable ? hoverScale : 1f); }
        public void OnPointerExit(PointerEventData e) { hovering = false; ScaleTo(1f); }
        public void OnPointerDown(PointerEventData e) { if (Interactable) ScaleTo(pressedScale); }
        public void OnPointerUp(PointerEventData e) { ScaleTo(hovering && Interactable ? hoverScale : 1f); }

        private bool Interactable => button != null && button.IsInteractable();

        private void ScaleTo(float factor)
        {
            if (!isActiveAndEnabled) return;
            if (scaleRoutine != null) StopCoroutine(scaleRoutine);
            scaleRoutine = StartCoroutine(ScaleRoutine(baseScale * factor));
        }

        private IEnumerator ScaleRoutine(Vector3 target)
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            const float duration = 0.1f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            transform.localScale = target;
            scaleRoutine = null;
        }
    }
}
