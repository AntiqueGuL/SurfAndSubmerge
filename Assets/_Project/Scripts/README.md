# Scripts — assembly architecture

Code is divided into **assembly definitions** (`.asmdef`). Each layer only references
the layers below it, so dependencies flow in one direction. This keeps incremental
compiles fast and makes the coupling between systems explicit and enforceable.

## Dependency graph

```
        ┌──────────────────────────────────────────┐
        │                 Editor                    │  (Editor-only tooling)
        │      references every runtime assembly    │
        └──────────────────────────────────────────┘
                         ▲            ▲
        ┌────────────────┴───┐   ┌────┴────────────────┐
        │      Gameplay      │   │         UI          │
        └────────┬───────────┘   └──────────┬──────────┘
                 │                           │
                 └───────────┬───────────────┘
                             ▼
                        ┌─────────┐
                        │ Systems │   services: audio, save, scenes, pooling, input
                        └────┬────┘
                             ▼
                        ┌─────────┐
                        │  Data   │   ScriptableObject type definitions
                        └────┬────┘
                             ▼
                        ┌─────────┐
                        │  Core   │   primitives, interfaces, events, utilities
                        └─────────┘
```

## Layers

| Assembly                       | Folder        | Responsibility |
| ------------------------------ | ------------- | -------------- |
| `SurfAndSubmerge.Core`         | `Core/`       | Foundation with no game dependencies: math/utility helpers, base interfaces, an event/messaging bus, common enums. Depends on nothing but the engine. |
| `SurfAndSubmerge.Data`         | `Data/`       | ScriptableObject **type** definitions for game data (player stats, level configs, item definitions). No runtime behavior. |
| `SurfAndSubmerge.Systems`      | `Systems/`    | Cross-cutting services: audio, save/load, scene management, object pooling, input routing. Depends on Core + Data. |
| `SurfAndSubmerge.Gameplay`     | `Gameplay/`   | Actual game behavior: player, surf mode, submerge mode, cameras, environment interaction. |
| `SurfAndSubmerge.UI`           | `UI/`         | Menus, HUD, and screen flow. Talks to Systems, never directly to Gameplay internals. |
| `SurfAndSubmerge.Editor`       | `Editor/`     | Custom inspectors, property drawers, and build/tooling. Editor-only; excluded from player builds. |
| `SurfAndSubmerge.Tests.*`      | `../Tests/`   | EditMode and PlayMode test assemblies. |

## Gameplay sub-domains

`Gameplay/` is split by feature so the two core modes stay decoupled:

- **`Player/`** — shared player controller, state, and the surface↔underwater transition.
- **`Surf/`** — wave riding, buoyancy, board handling (surface mode).
- **`Submerge/`** — diving, oxygen/depth, underwater movement (below the surface).
- **`Camera/`** — Cinemachine rigs and blends per mode.
- **`Environment/`** — water volumes, currents, interactables, spawners.

## Rules of thumb

- A new script goes in the **lowest** layer that can hold it. If Gameplay and UI both
  need it, it probably belongs in Core, Data, or Systems.
- Never add an "upward" reference (e.g. Core referencing Gameplay). If you're tempted,
  invert the dependency with an interface or event defined in Core.
- Keep `Editor/` code out of runtime assemblies — it won't compile into builds.
