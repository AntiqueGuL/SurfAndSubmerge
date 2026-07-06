# Settings

Render-pipeline and quality configuration assets.

| Folder       | Holds                                                                    |
| ------------ | ------------------------------------------------------------------------ |
| `Rendering/` | URP Pipeline Assets and Renderer Data (one per quality tier / platform). |

On first open in Unity, create the URP assets here (**Create → Rendering → URP Asset**)
and assign them under **Project Settings → Graphics** and **Quality**. The two play
modes (surface vs. underwater) may use different renderer features — keep those
renderer variants in this folder.
