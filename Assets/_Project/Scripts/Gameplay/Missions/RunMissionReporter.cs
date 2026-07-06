using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Missions
{
    /// <summary>
    /// Bridges run events to daily-mission progress: entering the bonus, surviving a tsunami,
    /// and time alive (reported in whole seconds). Place it in the gameplay scene so survival
    /// only accrues during a run; a paused game (timeScale 0) contributes nothing.
    /// </summary>
    public sealed class RunMissionReporter : MonoBehaviour
    {
        private IMissionService _missions;
        private IBonusMode _bonus;
        private ITsunamiEvent _tsunami;
        private float _secondAccumulator;

        private void Start()
        {
            ServiceLocator.TryGet(out _missions);

            if (ServiceLocator.TryGet(out _bonus))
                _bonus.OnStarted += OnBonusEntered;

            if (ServiceLocator.TryGet(out _tsunami))
                _tsunami.OnEnded += OnTsunamiSurvived;
        }

        private void OnDestroy()
        {
            if (_bonus != null)
                _bonus.OnStarted -= OnBonusEntered;
            if (_tsunami != null)
                _tsunami.OnEnded -= OnTsunamiSurvived;
        }

        private void OnBonusEntered() => _missions?.ReportProgress(MissionObjective.EnterBonus, 1);
        private void OnTsunamiSurvived() => _missions?.ReportProgress(MissionObjective.EscapeTsunami, 1);

        private void Update()
        {
            if (_missions == null)
                return;

            _secondAccumulator += Time.deltaTime;
            if (_secondAccumulator < 1f)
                return;

            int seconds = (int)_secondAccumulator;
            _secondAccumulator -= seconds;
            _missions.ReportProgress(MissionObjective.SurviveSeconds, seconds);
        }
    }
}
