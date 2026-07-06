using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Tsunami
{
    /// <summary>
    /// The giant wave. While the tsunami is active it chases the player from behind, looming
    /// closer over the escape for tension; when the player survives it recedes and hides.
    /// Reacts to <see cref="ITsunamiEvent"/> — it doesn't drive the encounter itself.
    /// </summary>
    public sealed class TsunamiWave : MonoBehaviour
    {
        [SerializeField] private Transform _player;

        [Tooltip("Optional visual root toggled with the encounter.")]
        [SerializeField] private GameObject _visual;

        [Header("Distance behind the player (world units)")]
        [SerializeField, Min(0f)] private float _startGap = 45f;
        [SerializeField, Min(0f)] private float _closeGap = 18f;
        [SerializeField, Min(0f)] private float _recedeGap = 90f;

        [Tooltip("How long the wave takes to loom from start gap to close gap.")]
        [SerializeField, Min(0.1f)] private float _loomTime = 15f;

        [SerializeField, Min(0.1f)] private float _followSharpness = 6f;
        [SerializeField, Min(0.1f)] private float _recedeSpeed = 60f;

        private ITsunamiEvent _event;
        private float _gap;
        private float _timer;
        private bool _active;

        private void Awake()
        {
            _gap = _recedeGap;
            if (_visual != null)
                _visual.SetActive(false);
        }

        private void Start()
        {
            if (ServiceLocator.TryGet(out _event))
            {
                _event.OnStarted += Begin;
                _event.OnEnded += End;
            }
        }

        private void OnDestroy()
        {
            if (_event == null)
                return;

            _event.OnStarted -= Begin;
            _event.OnEnded -= End;
        }

        private void Begin()
        {
            _active = true;
            _timer = 0f;
            _gap = _startGap;
            if (_visual != null)
                _visual.SetActive(true);
            FollowPlayer();
        }

        private void End() => _active = false;

        private void Update()
        {
            if (_player == null)
                return;

            if (_active)
            {
                _timer += Time.deltaTime;
                float t = Mathf.Clamp01(_timer / _loomTime);
                float desiredGap = Mathf.Lerp(_startGap, _closeGap, t);
                _gap = Mathf.Lerp(_gap, desiredGap, 1f - Mathf.Exp(-_followSharpness * Time.deltaTime));
            }
            else
            {
                _gap = Mathf.MoveTowards(_gap, _recedeGap, _recedeSpeed * Time.deltaTime);
                if (_visual != null && _gap >= _recedeGap - 0.5f)
                    _visual.SetActive(false);
            }

            FollowPlayer();
        }

        // Full-width wall: only the distance behind (Z) tracks the player; X/Y stay as authored.
        private void FollowPlayer()
        {
            Vector3 pos = transform.position;
            pos.z = _player.position.z - _gap;
            transform.position = pos;
        }
    }
}
