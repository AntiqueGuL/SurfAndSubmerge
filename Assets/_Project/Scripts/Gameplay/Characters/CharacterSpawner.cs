using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Characters;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Spawns the selected character's prefab under the player and wires its animator to
    /// the movement binder. Falls back to the first catalog entry if no service/selection
    /// exists, so the player scene works standalone.
    /// </summary>
    public sealed class CharacterSpawner : MonoBehaviour
    {
        [SerializeField] private CharacterDatabase _database;
        [SerializeField] private RunnerPlayerController _controller;

        [Tooltip("Where to parent the spawned character. Defaults to this transform.")]
        [SerializeField] private Transform _mountPoint;

        private void Start()
        {
            if (_database == null)
            {
                Debug.LogError("[CharacterSpawner] CharacterDatabase is not assigned.", this);
                return;
            }

            var def = _database.GetById(ResolveSelectedId());
            if (def == null || def.Prefab == null)
            {
                Debug.LogWarning("[CharacterSpawner] Selected character has no prefab to spawn.", this);
                return;
            }

            Transform parent = _mountPoint != null ? _mountPoint : transform;
            var instance = Instantiate(def.Prefab, parent);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            var animator = instance.GetComponentInChildren<ICharacterAnimator>();
            if (animator == null)
            {
                Debug.LogWarning($"[CharacterSpawner] '{def.Id}' prefab has no ICharacterAnimator.", this);
                return;
            }

            var binder = GetComponent<PlayerAnimationBinder>();
            if (binder == null)
                binder = gameObject.AddComponent<PlayerAnimationBinder>();

            binder.Initialize(_controller != null ? _controller : GetComponent<RunnerPlayerController>(), animator);
        }

        private string ResolveSelectedId()
        {
            if (ServiceLocator.TryGet<ICharacterService>(out var service) && !string.IsNullOrEmpty(service.SelectedId))
                return service.SelectedId;

            return _database.Characters.Count > 0 ? _database.Characters[0].Id : null;
        }
    }
}
