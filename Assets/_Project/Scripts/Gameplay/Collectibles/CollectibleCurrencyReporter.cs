using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Collectibles
{
    /// <summary>
    /// The missing bridge from run pickups to the economy: shells and gold pay out Coins at
    /// their value, pearl pickups pay out one Pearl each, straight into <see cref="IWallet"/>. Lives
    /// next to the <see cref="CollectibleCollector"/>; score is handled independently by the
    /// ScoreReporter, so each pickup counts once for points and once for currency.
    /// </summary>
    [RequireComponent(typeof(CollectibleCollector))]
    public sealed class CollectibleCurrencyReporter : MonoBehaviour
    {
        private CollectibleCollector _collector;
        private IWallet _wallet;

        private void Awake() => _collector = GetComponent<CollectibleCollector>();

        private void Start()
        {
            ServiceLocator.TryGet(out _wallet);
            _collector.OnCollected += OnCollected;
        }

        private void OnDestroy()
        {
            if (_collector != null)
                _collector.OnCollected -= OnCollected;
        }

        private void OnCollected(Collectible collectible)
        {
            if (_wallet == null)
                return;

            switch (collectible.Kind)
            {
                case CollectibleKind.Pearl:
                    _wallet.Add(CurrencyType.Pearls, 1);
                    break;
                default: // Shell and Gold are both coin income, scaled by their value
                    _wallet.Add(CurrencyType.Coins, collectible.Value);
                    break;
            }
        }
    }
}
