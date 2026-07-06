# _Project

All first-party (team-authored) content for **Surf & Submerge** lives here. The
leading underscore sorts this folder to the top of the Project window and keeps our
work visually separated from imported packages and `ThirdParty/` assets.

## Folders

| Folder          | Purpose                                                                 |
| --------------- | ----------------------------------------------------------------------- |
| `Art/`          | Source art: models, materials, textures, shaders, VFX, animations, fonts |
| `Audio/`        | Music, sound effects, and audio mixer assets                            |
| `Data/`         | ScriptableObject instances (level configs, tuning, item defs)           |
| `Input/`        | Input System action maps (`.inputactions`)                             |
| `Prefabs/`      | Reusable prefabs, grouped by domain                                     |
| `Scenes/`       | Boot, menu, level, and sandbox scenes                                   |
| `Scripts/`      | All C# source, organized into layered assemblies                        |
| `Settings/`     | URP render pipeline assets, quality/renderer settings                   |
| `Tests/`        | EditMode and PlayMode test assemblies                                   |
| `UI/`           | UI Toolkit assets (`.uxml` layouts, `.uss` styles)                      |
| `Localization/` | String tables and localized assets                                      |

> **Naming:** Use `PascalCase` for asset files and folders. Prefabs describe the thing
> they instantiate (`Player.prefab`, `KelpForest.prefab`), not their role.
