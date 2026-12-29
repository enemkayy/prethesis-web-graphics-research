# Module 3 Asset Attribution & Modification Record

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Phase & Task:** Phase 5 – Task 5.2 (Stages B1, B2.1, B2.2, B3 & C — Completed)
- **Last Updated:** 2026-12-21
- **Status:** Task 5.2 Completed & Verified — all 10 prepared OfficePack FBX files (`Assets/Models/OfficePack/`), 14 curated `OfficePack` URP/Lit materials (`Assets/Materials/OfficePack/`), and 10 connected furniture prefab variants (`Assets/Prefabs/Furniture/`) remain preserved unmodified after Stage B3 placement and Stage C room/lighting refinement.

---

## 1. Original Asset Pack Provenance

| Field | Verified Information |
|---|---|
| **Asset Pack Name** | Office low poly pack |
| **Author** | Victor MEUNIER (`MrEliptik`) |
| **Author Website** | https://www.victormeunier.com |
| **Original Distribution URL** | https://mreliptik.itch.io/office-low-poly-pack |
| **Pack Creation Date** | November 8, 2020 (per bundled `LICENSE.txt`) |
| **License Name & Version** | Creative Commons Zero v1.0 Universal (**CC0 1.0** — Public Domain Dedication) |
| **License URL** | http://creativecommons.org/publicdomain/zero/1.0/ |
| **Attribution Requirement** | Not legally mandatory under CC0 1.0 (`"Support me by crediting MrEliptik or www.victormeunier.com (this is not mandatory)"`); credit is retained voluntarily as good academic practice. |
| **Original Local Archive** | `D:\Dev\Workspace_code\office_pack.zip` (preserved unmodified outside the Git repository) |

> **Scope & Legal Note:** License terms above are recorded directly from the bundled `LICENSE.txt`, `README.md`, and the author's itch.io distribution page. This record documents observed license metadata for academic provenance and does not constitute formal legal advice.

---

## 2. Selected Source Files & Excluded Items

Out of 28 `.glb` files in `office_pack.zip` (`gLTF/`), **10 individual models** were selected for Module 3:

### Selected Source Files (Preserved Unmodified)
1. `desk_big.glb` → `DeskBig.fbx`
2. `office_chair.glb` → `OfficeChair.fbx`
3. `monitor.glb` → `Monitor.fbx`
4. `all_objects.glb` (`node[5]: PC` extracted only) → `DesktopPC.fbx`
5. `keyboard.glb` (3D text glyph faces removed) → `Keyboard.fbx`
6. `wireless_mouse.glb` → `WirelessMouse.fbx`
7. `deskmat.glb` → `DeskMat.fbx`
8. `lamp_architect.glb` → `LampArchitect.fbx`
9. `mug.glb` → `Mug.fbx`
10. `speaker_desktop.glb` → `SpeakerDesktop.fbx` *(reusable for left/right pair)*

### Explicitly Excluded Files
- `desktop.glb` (`132` bytes) and `mousepad.glb` (`132` bytes): verified empty glTF 2.0 scenes (`0` nodes, `0` meshes) inside the original distributed ZIP archive.
- `all_objects.glb` (`25.74 MB`, `319,647` triangles): combined scene collection not imported into Unity; used read-only solely to extract the `PC` node.
- `keyboard_slim.glb` (`8.44 MB`), `laptop.glb` (`6.22 MB`), and remaining 14 optional/duplicate office props: excluded to keep the study room focused and lightweight for WebGL deployment.
- Reference PNGs (`RENDER/*.png`) and `office_pack.zip`: excluded from Unity import.

---

## 3. Record of Modifications Performed (Stage B2.1)

All modifications were performed in **Blender `5.2.2 LTS`** (`d13f752e3b9c`) on working copies, leaving every original `.glb` file and `office_pack.zip` untouched:

1. **Format Conversion (GLB → FBX 7400):** Exported each selected model individually as binary FBX (`apply_scale_options='FBX_SCALE_ALL'`, `axis_forward='-Z'`, `axis_up='Y'`, `bake_space_transform=True`, `mesh_smooth_type='FACE'`).
2. **Desktop PC Extraction (`all_objects.glb` → `DesktopPC.fbx`):** Isolated `node[5]` (`PC`, mesh `Cube.005`), deleted all 26 unrelated objects and orphaned data blocks, and preserved the exact original geometry (`1,688` vertices, `1,092` triangles) and 3 material slots (`Black`, `Glass`, `White`).
3. **Keyboard Mesh Optimization (`keyboard.glb` → `Keyboard.fbx`):** Removed the `90,110` triangles of 3D extruded Latin/Cyrillic text glyph faces (`GreyLight` and `White` material slots) while preserving 100% of the original keyboard chassis (`Grey`, `60` triangles) and all 3D keycap meshes (`Black`, `3,172` triangles), reducing the mesh from `229,344` vertices / `93,342` triangles (`8,443,884` B GLB) to `6,924` vertices / `3,232` triangles (`131,820` B FBX).
4. **Scale, Orientation & Pivot Normalization:** Applied existing unapplied glTF transforms (`Ctrl+A`), rotated models (`±90°` Z where needed, verified visually) so front faces align consistently with Blender `-Y` (Unity `+Z`), applied per-asset uniform metric scaling (e.g., `DeskBig` height = `0.750 m`), and set bottom-centered origins (`min Z = 0.000 m` in Blender → `min Y = 0.000 m` in Unity).
5. **Material Slots Retained & Native URP Material Preparation (Stage B2.2):** All original material slot names were preserved in FBX (except `GreyLight`/`White` removed with the 3D text glyphs on `Keyboard.fbx`). No artificial texture maps were invented. During Stage B2.2, 14 native texture-free `Universal Render Pipeline/Lit` materials were generated under `Assets/Materials/OfficePack/` and assigned to 10 connected reusable prefab variants under `Assets/Prefabs/Furniture/` via `Assets/Editor/Module3FurnitureAssetSetup.cs` (verified 10/10 structurally in Unity Editor and via serialized YAML/GUID audit).
6. **Imported File Integrity Verification (Stage B2.2):** All 10 FBX files under `unity-projects/module3-game/Assets/Models/OfficePack/` passed byte-for-byte SHA-256 comparison (`0` mismatches) against `D:\Dev\Workspace_code\module3-prepared-assets\`.
7. **Stage C Original Room Material Refinement (No Third-Party Asset Changes):** Four original project-authored texture-free URP/Lit materials (`M_Room_Wall`, `M_Room_Ceiling`, `M_Room_Floor`, `M_Room_DeskMat`) were added under `Assets/Materials/Room/`. `M_Room_DeskMat` is applied solely as a scene-instance override on `DeskMat` in `Module3Scene.unity`, preserving `DeskMat.prefab`, `M_Office_Rubber.mat`, and all 10 third-party OfficePack FBX models unmodified.
