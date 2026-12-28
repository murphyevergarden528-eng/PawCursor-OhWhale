# Local assets (not tracked)

Character assets are optional; the original cats work without them. For OhWhale, place the files below next to `PawCursor.exe`. For another supported character, use the corresponding `Models/ShuBubble/`, `Models/AppleLe/`, `Models/Carlton/`, or `Models/Ayo/` subdirectory beside the executable, with the same asset filenames. The application lists one of these local characters only when its folder contains both a compatible `OhWhale.paw3d` and an `approved.local` marker created for an already reviewed installation. This marker is not a license, does not convert the files, and does not authorize uploading them.

In each character's asset directory:

| File | Purpose |
|---|---|
| `OhWhale.paw3d` | Baseline native mesh, UVs, textures, idle and walk frames |
| `OhWhale.live` | Optional per-vertex four-limb weights and bone calibration |
| `OhWhale.body` | Optional per-vertex torso and head calibration |
| `OhWhale.actions` | Optional authored special motions |
| `OhWhale.face-sleep.png`, `OhWhale.face-meow.png` | Optional facial textures; loaded with the actions pack |

Use only compatible assets that you are authorized to use. Do not commit any of these files or derived meshes, textures or animation caches. See [CREDITS](../CREDITS.md).
