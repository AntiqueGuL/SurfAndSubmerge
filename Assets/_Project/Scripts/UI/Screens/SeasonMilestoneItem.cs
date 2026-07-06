using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// One rung of the season reward track: required points, a readable reward label and a
    /// claim button that is locked until reached and checked once claimed.
    /// </summary>
    public sealed class SeasonMilestoneItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text _threshold;
        [SerializeField] private TMP_Text _reward;
        [SerializeField] private Button _claimButton;
        [SerializeField] private GameObject _claimedCheck;
        [SerializeField] private GameObject _lockedOverlay;

        private int _index;
        private Action<int> _onClaim;

        public int Index => _index;

        private void Awake()
        {
            if (_claimButton != null)
                _claimButton.onClick.AddListener(() => _onClaim?.Invoke(_index));
        }

        public void Bind(int index, int points, in Reward reward, Action<int> onClaim)
        {
            _index = index;
            _onClaim = onClaim;

            if (_threshold != null)
                _threshold.text = points.ToString();

            if (_reward != null)
                _reward.text = RewardLabelUtil.For(reward);
        }

        public void Refresh(bool reached, bool claimed)
        {
            if (_lockedOverlay != null)
                _lockedOverlay.SetActive(!reached);

            if (_claimedCheck != null)
                _claimedCheck.SetActive(claimed);

            if (_claimButton != null)
                _claimButton.interactable = reached && !claimed;
        }
    }
}
