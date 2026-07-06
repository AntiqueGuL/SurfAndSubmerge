# Data (ScriptableObject assets)

Instances of the ScriptableObject types defined in the `SurfAndSubmerge.Data`
assembly (`Scripts/Data/`). Keeping tuning and configuration as assets — rather than
hard-coded values — lets designers iterate without touching code.

| Folder     | Holds                                                             |
| ---------- | ---------------------------------------------------------------- |
| `Levels/`  | Per-level configuration: layout refs, spawn tables, objectives.  |
| `Player/`  | Player tuning: surf handling, dive speed, oxygen/depth curves.   |
| `Items/`   | Collectible / equipment definitions.                             |
| `Audio/`   | Audio event and mixer-routing data assets.                       |

> These are **data assets**, not code. The C# classes that define their shape live in
> `Scripts/Data/`.
