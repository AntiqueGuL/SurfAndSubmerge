using System;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Audio;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// The Daily Spin screen: a FREE SPIN button (showing a live "HH:MM:SS" countdown while on
    /// cooldown), a real spinning wheel dial, and a reward-card reveal with confetti/glow/camera
    /// kick. Lives on the same menu button/panel slot the old claim-only Daily Reward used.
    /// </summary>
    public sealed class DailySpinPanel : MonoBehaviour
    {
        private const float RewardCardAutoCloseSeconds = 2.6f;

        [SerializeField] private Text _streakText;
        [SerializeField] private Button _spinButton;
        [SerializeField] private Text _spinLabel;
        [SerializeField] private DailyWheelDial _dial;
        [SerializeField] private ConfettiBurst _confetti;
        [SerializeField] private MenuCameraDrift _cameraDrift;
        [SerializeField] private MenuPanel _rewardCard;
        [SerializeField] private Text _rewardText;
        [SerializeField] private Text _rewardSubText;
        [SerializeField] private SfxLibrary _sfx;

        private IDailyWheel _wheel;
        private IRewardService _rewards;
        private float _nextCountdownRefresh;
        private bool _spinning;
        private bool _lastWasChest;
        private Reward _lastResolvedReward;
        private float _rewardCardCloseAt = -1f;

        private void Awake() => _spinButton?.onClick.AddListener(Spin);

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _wheel);
            ServiceLocator.TryGet(out _rewards);
            if (_rewards != null)
                _rewards.OnGranted += OnRewardGranted;
            Refresh();
        }

        private void OnDisable()
        {
            if (_rewards != null)
                _rewards.OnGranted -= OnRewardGranted;
        }

        private void Update()
        {
            if (_rewardCardCloseAt >= 0f && Time.unscaledTime >= _rewardCardCloseAt)
            {
                _rewardCardCloseAt = -1f;
                _rewardCard?.Close();
            }

            if (_wheel == null || _spinning)
                return;

            if (_wheel.CanSpin)
            {
                if (_spinLabel != null && _spinLabel.text != "FREE SPIN")
                    Refresh(); // one refresh the moment the cooldown clears
                return;
            }

            // Tick the countdown once a second while waiting.
            if (Time.unscaledTime < _nextCountdownRefresh)
                return;
            _nextCountdownRefresh = Time.unscaledTime + 1f;
            Refresh();
        }

        private void Refresh()
        {
            if (_wheel == null)
                return;

            if (_streakText != null)
                _streakText.text = $"STREAK: {_wheel.Streak} DAYS";

            if (_spinning)
            {
                SetSpinLabel("SPINNING...", false);
                return;
            }

            SetSpinLabel(_wheel.CanSpin ? "FREE SPIN" : FormatCountdown(_wheel.SecondsUntilNextSpin), _wheel.CanSpin);
        }

        private void SetSpinLabel(string text, bool interactable)
        {
            if (_spinLabel != null)
                _spinLabel.text = text;
            if (_spinButton != null)
                _spinButton.interactable = interactable;
        }

        private void Spin()
        {
            if (_wheel == null || _dial == null || _spinning)
                return;
            if (!_wheel.TrySpin(out int segmentIndex, out var reward))
                return;

            _lastWasChest = reward.Kind == RewardKind.MysteryChest;
            _lastResolvedReward = reward;
            _spinning = true;
            _rewardCardCloseAt = -1f;
            _rewardCard?.Close();
            Refresh();

            _dial.SpinTo(segmentIndex, () => OnSpinComplete(segmentIndex), OnTick);
        }

        /// <summary>
        /// Captures the reward actually resolved by RewardService — for a Mystery Chest segment
        /// this is the chest's rolled loot, fired from the recursive Grant() call, not the
        /// MysteryChest wrapper itself.
        /// </summary>
        private void OnRewardGranted(Reward granted)
        {
            if (granted.Kind != RewardKind.MysteryChest)
                _lastResolvedReward = granted;
        }

        private void OnTick() => PlaySfx(SfxEvent.MenuClick);

        private void OnSpinComplete(int segmentIndex)
        {
            _spinning = false;
            Refresh();
            ShowReward(segmentIndex);
        }

        private void ShowReward(int segmentIndex)
        {
            _cameraDrift?.Kick(0.16f);
            _confetti?.Burst();
            PlaySfx(SfxEvent.DailyReward);

            if (_rewardText != null)
                _rewardText.text = _dial.GetLabel(segmentIndex);
            if (_rewardSubText != null)
                _rewardSubText.text = _lastWasChest ? Label(_lastResolvedReward) : string.Empty;

            _rewardCard?.Open();
            _rewardCardCloseAt = Time.unscaledTime + RewardCardAutoCloseSeconds;
        }

        private void PlaySfx(SfxEvent sfxEvent)
        {
            if (_sfx != null && ServiceLocator.TryGet<IAudioManager>(out var audio) &&
                _sfx.TryPick(sfxEvent, out var clip, out float volume, out float pitch))
                audio.PlaySfx(clip, volume, pitch);
        }

        private static string FormatCountdown(double seconds)
        {
            var ts = TimeSpan.FromSeconds(Math.Max(0d, seconds));
            // Manual formatting (not TimeSpan's "hh" custom format) so a fresh 24h cooldown
            // reads as "24:00:00" instead of rolling over to "00:00:00" at the one-day mark.
            return $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }

        private static string Label(in Reward reward) => reward.Kind switch
        {
            RewardKind.Coins => $"{reward.Amount:N0} COINS",
            RewardKind.Pearls => $"{reward.Amount:N0} PEARLS",
            RewardKind.CharacterPieces => $"{reward.Amount} CHARACTER PIECES",
            RewardKind.BoardPieces => $"{reward.Amount} BOARD PIECES",
            RewardKind.Character => "A NEW CHARACTER",
            RewardKind.Board => "A NEW BOARD",
            RewardKind.Map => "A NEW MAP",
            _ => reward.ItemId?.ToUpperInvariant() ?? "A PRIZE"
        };
    }
}
