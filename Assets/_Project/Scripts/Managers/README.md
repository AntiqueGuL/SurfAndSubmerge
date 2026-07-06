# Managers

The composition layer: concrete, long-lived services that run from the **Boot** scene.
Assembly `SurfAndSubmerge.Managers` sits at the top of the runtime hierarchy —
nothing else references it, which keeps gameplay decoupled from concrete services.

## How decoupling works

Each manager:

1. Implements a **contract interface** declared in `Core/Services/` (e.g. `IAudioManager`).
2. Extends `MonoSingleton<T>` for a single, scene-persistent instance.
3. **Self-registers** in the `ServiceLocator` on `OnAwake` and unregisters on destroy.

Consumers never reference a manager type directly. They resolve the abstraction:

```csharp
ServiceLocator.Get<IAudioManager>().PlaySfx(clip);
// or, safely:
if (ServiceLocator.TryGet<IPoolManager>(out var pool)) { /* ... */ }
```

This satisfies Dependency Inversion — gameplay depends on `Core` contracts, not on the
`Managers` assembly — so any manager can be swapped or mocked in tests independently.

## The managers

| Manager        | Contract         | Responsibility                                            |
| -------------- | ---------------- | --------------------------------------------------------- |
| `GameManager`  | `IGameManager`   | Game state machine; applies 60 FPS / no-vSync mobile settings. |
| `UIManager`    | `IUIManager`     | Registry-based show/hide of UI screens.                   |
| `AudioManager` | `IAudioManager`  | Music + pooled SFX voices, mixer volume control.          |
| `SaveManager`  | `ISaveManager`   | JSON persistence (one file per key) to `persistentDataPath`. |
| `AdsManager`   | `IAdsManager`    | SDK-agnostic ads facade (stub; plug a network in later).  |
| `PoolManager`  | `IPoolManager`   | Prefab-keyed object pooling to avoid runtime GC hitches.  |

## Setup in the Boot scene

Drop each manager onto a persistent GameObject in `Scenes/Boot`. They self-register on
Awake, so order only matters if one manager needs another during its own Awake — avoid
that; resolve dependencies lazily (on first use) instead.
