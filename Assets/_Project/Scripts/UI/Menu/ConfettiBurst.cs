using UnityEngine;
using UnityEngine.UI;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// A short-lived, procedural confetti burst for the Daily Spin win celebration: small colored
    /// rects fly outward, fall under a simple gravity term and fade out. No Particle System —
    /// hand-rolled to match the menu's other lightweight animators (SwayAnimator, MenuBird).
    /// </summary>
    public sealed class ConfettiBurst : MonoBehaviour
    {
        [SerializeField] private int _count = 24;
        [SerializeField] private float _lifetime = 1.4f;
        [SerializeField] private float _speed = 420f;
        [SerializeField] private float _gravity = 900f;
        [SerializeField]
        private Color[] _palette =
        {
            new(1f, 0.82f, 0.28f), new(0.13f, 0.82f, 0.74f),
            new(1f, 0.55f, 0.45f), new(0.82f, 0.8f, 0.95f), Color.white,
        };

        private struct Particle
        {
            public RectTransform Rt;
            public Image Image;
            public Vector2 Velocity;
            public float Spin;
            public float Age;
        }

        private Particle[] _particles;
        private bool _active;

        /// <summary>Fires (or re-fires) the burst from this component's own position.</summary>
        public void Burst()
        {
            EnsureParticles();

            for (int i = 0; i < _particles.Length; i++)
            {
                ref var p = ref _particles[i];
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float speed = _speed * Random.Range(0.5f, 1f);

                p.Rt.anchoredPosition = Vector2.zero;
                p.Rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                // Biased so the burst reads as an upward pop rather than a flat ring.
                p.Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Abs(Mathf.Sin(angle)) * speed + speed * 0.3f);
                p.Spin = Random.Range(-360f, 360f);
                p.Age = 0f;

                var color = p.Image.color;
                color.a = 1f;
                p.Image.color = color;
                p.Rt.gameObject.SetActive(true);
            }

            _active = true;
        }

        private void EnsureParticles()
        {
            if (_particles != null)
                return;

            _particles = new Particle[_count];
            for (int i = 0; i < _count; i++)
            {
                var go = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(14f, 22f);

                var image = go.GetComponent<Image>();
                image.color = _palette[i % _palette.Length];
                image.raycastTarget = false;

                go.SetActive(false);
                _particles[i] = new Particle { Rt = rt, Image = image };
            }
        }

        private void Update()
        {
            if (!_active)
                return;

            bool anyAlive = false;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < _particles.Length; i++)
            {
                ref var p = ref _particles[i];
                if (!p.Rt.gameObject.activeSelf)
                    continue;

                p.Age += dt;
                if (p.Age >= _lifetime)
                {
                    p.Rt.gameObject.SetActive(false);
                    continue;
                }

                anyAlive = true;
                p.Velocity += Vector2.down * (_gravity * dt);
                p.Rt.anchoredPosition += p.Velocity * dt;
                p.Rt.localRotation *= Quaternion.Euler(0f, 0f, p.Spin * dt);

                var color = p.Image.color;
                color.a = 1f - Mathf.Clamp01(p.Age / _lifetime);
                p.Image.color = color;
            }

            _active = anyAlive;
        }
    }
}
