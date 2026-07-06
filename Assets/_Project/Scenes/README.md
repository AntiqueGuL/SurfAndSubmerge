# Scenes

The project uses an **additive scene flow** anchored by a persistent Boot scene.

| Folder     | Contents                                                                   |
| ---------- | -------------------------------------------------------------------------- |
| `Boot/`    | The single persistent scene. Holds bootstrap/service objects that live for the whole session and loads other scenes additively. First entry in Build Settings. |
| `Menu/`    | Front-end scenes: main menu, settings, level select.                       |
| `Levels/`  | Playable level scenes, loaded on top of Boot.                              |
| `Sandbox/` | Throwaway test scenes for prototyping. Not shipped in builds.              |

**Flow:** `Boot` → loads `Menu` additively → on "Play", unloads Menu and loads a
`Levels/*` scene. Scene loading is owned by `Systems/SceneManagement`.
