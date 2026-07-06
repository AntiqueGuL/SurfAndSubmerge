using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// Orchestrates the high-level game state machine and applies mobile performance
    /// settings. Holds no gameplay logic — it only coordinates state transitions.
    /// </summary>
    public sealed class GameManager : MonoSingleton<GameManager>, IGameManager
    {
        [Header("Mobile Performance")]
        [SerializeField] private int _targetFrameRate = 60;

        public GameState CurrentState { get; private set; } = GameState.Boot;

        public event Action<GameState, GameState> OnStateChanged;

        protected override void OnAwake()
        {
            ApplyPerformanceSettings();
            ServiceLocator.Register<IGameManager>(this);
        }

        private void ApplyPerformanceSettings()
        {
            // Uncap the render loop to the target rate; vSync would otherwise clamp it to
            // the device refresh rate and fight our 60 FPS budget.
            Application.targetFrameRate = _targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public void ChangeState(GameState newState)
        {
            if (newState == CurrentState)
                return;

            var previous = CurrentState;
            CurrentState = newState;
            OnStateChanged?.Invoke(previous, newState);
        }

        public void Pause()
        {
            if (CurrentState != GameState.Playing)
                return;

            Time.timeScale = 0f;
            ChangeState(GameState.Paused);
        }

        public void Resume()
        {
            if (CurrentState != GameState.Paused)
                return;

            Time.timeScale = 1f;
            ChangeState(GameState.Playing);
        }

        protected override void OnDestroy()
        {
            if (IsOwner)
                ServiceLocator.Unregister<IGameManager>();
            base.OnDestroy();
        }
    }
}
