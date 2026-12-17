using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// The cabinet's lever. Clicking it requests a spin; <see cref="Pull"/> plays the pull-down animation
    /// by swapping between the supplied "idle" and "pulled" lever sprites.
    /// </summary>
    public sealed class LeverView : MonoBehaviour
    {
        [SerializeField] private Image idleLever;
        [SerializeField] private Image pulledLever;
        [SerializeField] private Button clickArea;
        [SerializeField, Min(0.1f)] private float pullDuration = 0.35f;

        private Coroutine routine;

        public Button ClickArea => clickArea;

        private void OnEnable() => SetPulled(false);

        public void Pull()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(PullRoutine());
        }

        public void SetInteractable(bool value)
        {
            if (clickArea != null) clickArea.interactable = value;
        }

        private IEnumerator PullRoutine()
        {
            SetPulled(true);
            yield return new WaitForSeconds(pullDuration);
            SetPulled(false);
            routine = null;
        }

        private void SetPulled(bool pulled)
        {
            if (idleLever != null) idleLever.enabled = !pulled;
            if (pulledLever != null) pulledLever.enabled = pulled;
        }
    }
}
