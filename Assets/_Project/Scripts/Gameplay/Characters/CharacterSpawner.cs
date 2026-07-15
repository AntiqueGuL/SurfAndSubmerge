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

        [Tooltip("Placeholder visual (the capsule) hidden once a real character spawns; it stays " +
                 "visible as the fallback whenever no character prefab is available.")]
        [SerializeField] private GameObject _placeholder;

        // Coroutine Start: CharacterService loads the persisted selection in ITS Start, and
        // Unity gives no ordering between the two — spawning one frame later guarantees the
        // save is in before we read SelectedId. The placeholder is hidden BEFORE that first
        // frame renders (a one-frame invisible surfer beats a yellow capsule flash) and only
        // comes back if no real character can spawn.
        private System.Collections.IEnumerator Start()
        {
            if (_placeholder != null)
                _placeholder.SetActive(false);

            yield return null;

            if (_database == null)
            {
                Debug.LogError("[CharacterSpawner] CharacterDatabase is not assigned.", this);
                RestorePlaceholder();
                yield break;
            }

            var def = _database.GetById(ResolveSelectedId());
            if (def == null || def.Prefab == null)
            {
                Debug.LogWarning("[CharacterSpawner] Selected character has no prefab to spawn.", this);
                RestorePlaceholder();
                yield break;
            }

            Transform parent = _mountPoint != null ? _mountPoint : transform;
            var instance = Instantiate(def.Prefab, parent);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            var animator = instance.GetComponentInChildren<ICharacterAnimator>();
            if (animator == null)
            {
                Debug.LogWarning($"[CharacterSpawner] '{def.Id}' prefab has no ICharacterAnimator.", this);
                yield break;
            }

            var binder = GetComponent<PlayerAnimationBinder>();
            if (binder == null)
                binder = gameObject.AddComponent<PlayerAnimationBinder>();

            binder.Initialize(_controller != null ? _controller : GetComponent<RunnerPlayerController>(), animator);
        }

        // The capsule's own ProceduralCharacterAnimator only self-wires in its Start, so
        // re-activating it here still animates it — an inactive-from-frame-one placeholder
        // never ran Start and binds now instead.
        private void RestorePlaceholder()
        {
            if (_placeholder != null)
                _placeholder.SetActive(true);
        }

        private string ResolveSelectedId()
        {
            if (ServiceLocator.TryGet<ICharacterService>(out var service) && !string.IsNullOrEmpty(service.SelectedId))
                return service.SelectedId;

            return _database.Characters.Count > 0 ? _database.Characters[0].Id : null;
        }
    }
}
