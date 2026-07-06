using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Bonus
{
    /// <summary>
    /// Animates its child transforms as a school of fish: each child swims forward along local
    /// Z, gently bobs, and recycles when it passes the loop length — an endless, cheap shoal.
    /// Put fish under it inside the underwater environment root so it only runs during the bonus.
    /// </summary>
    public sealed class FishSchool : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _swimSpeed = 2f;
        [Tooltip("Distance a fish travels before wrapping back to the start.")]
        [SerializeField, Min(0.1f)] private float _loopLength = 20f;
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.25f;
        [SerializeField, Min(0f)] private float _bobFrequency = 1f;

        private Transform[] _fish;
        private float[] _baseY;
        private float[] _phase;

        private void Awake()
        {
            int n = transform.childCount;
            _fish = new Transform[n];
            _baseY = new float[n];
            _phase = new float[n];

            for (int i = 0; i < n; i++)
            {
                _fish[i] = transform.GetChild(i);
                _baseY[i] = _fish[i].localPosition.y;
                _phase[i] = Random.value * Mathf.PI * 2f;
            }
        }

        private void Update()
        {
            float move = _swimSpeed * Time.deltaTime;
            float time = Time.time;

            for (int i = 0; i < _fish.Length; i++)
            {
                Vector3 p = _fish[i].localPosition;

                p.z += move;
                if (p.z > _loopLength)
                    p.z -= _loopLength;

                p.y = _baseY[i] + Mathf.Sin(time * _bobFrequency + _phase[i]) * _bobAmplitude;
                _fish[i].localPosition = p;
            }
        }
    }
}
