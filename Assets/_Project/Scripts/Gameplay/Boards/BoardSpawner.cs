using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Boards;
using SurfAndSubmerge.Gameplay.Collectibles;
using SurfAndSubmerge.Gameplay.Player;
using SurfAndSubmerge.Gameplay.PowerUps;

namespace SurfAndSubmerge.Gameplay.Boards
{
    /// <summary>
    /// Mounts the equipped board's model under the player and applies its gameplay modifiers
    /// (forward-speed multiplier and the Magnet perk's pull radius). If a
    /// <see cref="PowerUpEffectBinder"/> is present it owns the final values, so the board's
    /// modifiers are handed to it as the base; otherwise they're applied directly. Falls back
    /// to the first catalog entry if no service/selection exists, so the scene works standalone.
    /// </summary>
    public sealed class BoardSpawner : MonoBehaviour
    {
        [SerializeField] private BoardDatabase _database;
        [SerializeField] private RunnerPlayerController _controller;

        [Tooltip("Where to parent the spawned board. Defaults to this transform.")]
        [SerializeField] private Transform _mountPoint;

        private void Start()
        {
            if (_database == null)
            {
                Debug.LogError("[BoardSpawner] BoardDatabase is not assigned.", this);
                return;
            }

            var def = _database.GetById(ResolveSelectedId());
            if (def == null)
            {
                Debug.LogWarning("[BoardSpawner] No board to equip.", this);
                return;
            }

            if (def.Prefab != null)
            {
                Transform parent = _mountPoint != null ? _mountPoint : transform;
                var instance = Instantiate(def.Prefab, parent);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
            }

            ApplyModifiers(def);
        }

        private void ApplyModifiers(BoardDefinition def)
        {
            var controller = _controller != null ? _controller : GetComponent<RunnerPlayerController>();
            GameObject player = controller != null ? controller.gameObject : gameObject;

            float baseSpeed = def.SpeedMultiplier;
            float baseMagnet = def.Perk == BoardPerk.Magnet ? def.PerkValue : 0f;

            // The binder, when present, composes board + power-up effects — hand it the base.
            if (player.TryGetComponent(out PowerUpEffectBinder binder))
            {
                binder.SetBase(baseSpeed, baseMagnet);
                return;
            }

            if (controller != null)
                controller.SpeedMultiplier = baseSpeed;
            if (player.TryGetComponent(out CollectibleMagnet magnet))
                magnet.Radius = baseMagnet;
        }

        private string ResolveSelectedId()
        {
            if (ServiceLocator.TryGet<IBoardService>(out var service) && !string.IsNullOrEmpty(service.SelectedId))
                return service.SelectedId;

            return _database.Boards.Count > 0 ? _database.Boards[0].Id : null;
        }
    }
}
