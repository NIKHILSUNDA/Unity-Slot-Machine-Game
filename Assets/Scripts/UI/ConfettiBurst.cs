using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Lightweight UI particle effect (coins and sparkles) for win celebrations. Particles are pooled Images
    /// simulated by one coroutine that only runs while something is flying, so it is safe for WebGL.
    /// </summary>
    public sealed class ConfettiBurst : MonoBehaviour
    {
        private sealed class Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Spin;
            public float Life;
            public float MaxLife;
        }

        [SerializeField] private RectTransform container;
        [SerializeField] private Sprite[] sprites;
        [SerializeField] private float gravity = 1400f;
        [SerializeField, Min(8)] private int poolSize = 160;

        private readonly List<Particle> pool = new List<Particle>();
        private readonly List<Particle> active = new List<Particle>();
        private Coroutine simulation;

        private void Awake()
        {
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Particle", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(container, false);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                go.SetActive(false);
                pool.Add(new Particle { Rect = (RectTransform)go.transform, Image = image });
            }
        }

        /// <summary>Fires <paramref name="count"/> particles upward from <paramref name="origin"/> (container-local).</summary>
        public void Emit(int count, Vector2 origin, float power)
        {
            if (sprites == null || sprites.Length == 0) return;

            for (int i = 0; i < count; i++)
            {
                var p = Rent();
                if (p == null) break;

                p.Image.sprite = sprites[Random.Range(0, sprites.Length)];
                float size = Random.Range(22f, 52f);
                p.Rect.sizeDelta = new Vector2(size, size);
                p.Rect.anchoredPosition = origin;
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

                float angle = Random.Range(35f, 145f) * Mathf.Deg2Rad;
                p.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.5f, 1f) * power;
                p.Spin = Random.Range(-360f, 360f);
                p.MaxLife = p.Life = Random.Range(1.2f, 2.0f);
                p.Image.color = Color.white;
                p.Rect.gameObject.SetActive(true);
                active.Add(p);
            }

            if (simulation == null && active.Count > 0) simulation = StartCoroutine(Simulate());
        }

        private Particle Rent()
        {
            foreach (var p in pool) if (!p.Rect.gameObject.activeSelf) return p;
            return null; // pool exhausted: skip extra particles instead of allocating
        }

        private IEnumerator Simulate()
        {
            while (active.Count > 0)
            {
                float dt = Time.deltaTime;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var p = active[i];
                    p.Life -= dt;
                    if (p.Life <= 0f)
                    {
                        p.Rect.gameObject.SetActive(false);
                        active.RemoveAt(i);
                        continue;
                    }
                    p.Velocity += Vector2.down * gravity * dt;
                    p.Rect.anchoredPosition += p.Velocity * dt;
                    p.Rect.Rotate(0f, 0f, p.Spin * dt);
                    var c = p.Image.color; c.a = Mathf.Clamp01(p.Life / (p.MaxLife * 0.4f)); p.Image.color = c;
                }
                yield return null;
            }
            simulation = null;
        }

        private void OnDisable()
        {
            foreach (var p in active) p.Rect.gameObject.SetActive(false);
            active.Clear();
            simulation = null;
        }
    }
}
