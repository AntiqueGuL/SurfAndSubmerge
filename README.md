# Surf & Submerge

A Unity 6 game project. Ride the waves on the surface, then dive beneath to explore
what lies below — two connected modes of play, one seamless world.

> **Status:** Project scaffolding only. Architecture and folder structure are in place;
> no gameplay code has been written yet.

---

## Requirements

| Tool          | Version                                    |
| ------------- | ------------------------------------------ |
| Unity         | **6000.0.32f1** (Unity 6 LTS)              |
| Render        | Universal Render Pipeline (URP) 17.x       |
| Input         | Input System (new) 1.11.x                  |
| Camera        | Cinemachine 3.x                            |
| VCS           | Git + Git LFS (see `.gitattributes`)       |

Open the project through **Unity Hub → Add → Open** and point it at this folder.
Unity will import packages and generate the `Library/`, `Logs/`, and IDE project
files on first launch (all git-ignored).

## Repository layout

```
SurfAndSubmerge/
├── Assets/            All project content (see Assets/_Project/README.md)
├── Packages/          Package manifest (dependencies)
├── ProjectSettings/   Unity project configuration
├── .gitignore         Unity-aware ignore rules
├── .gitattributes     LFS tracking + YAML merge rules
└── README.md          You are here
```

Everything the team authors lives under **`Assets/_Project/`** so it stays cleanly
separated from imported/third-party assets (which live in `Assets/ThirdParty/`).

## Architecture at a glance

Code is split into layered assemblies with one-directional dependencies to keep
compile times low and prevent tangled coupling:

```
Core  ←  Data  ←  Systems  ←  Gameplay
                     ↑             ↑
                     └──── UI ─────┘
Editor  →  (references all runtime assemblies, editor-only)
```

See [`Assets/_Project/Scripts/README.md`](Assets/_Project/Scripts/README.md) for the
full breakdown of each layer and its responsibilities.

## Conventions

- **Namespaces** mirror the assembly: `SurfAndSubmerge.Gameplay.Surf`, etc.
- **Scenes** are additive: a persistent `Boot` scene loads menu/level scenes on top.
- **Game data** (tuning, level configs) lives in ScriptableObjects under
  `Assets/_Project/Data/`, authored against types in the `Data` assembly.
- **Third-party assets** stay in `Assets/ThirdParty/` — never edit them in place.
