# Module 2 Asset Attribution & Licensing Record

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Status:** Active Reference Asset (Imported FBX; `10/10` Material Assets & `27/27` Slots Assigned in `Module2Scene`; Student Visual Quality Accepted)
- **Last Updated:** 2026-12-09

---

## 1. Primary Reference 3D Model

| Field | Value |
|---|---|
| **Asset Title** | `CUSTOM GAMING PC (FBX file)` |
| **Creator / Author** | `Yolala3D | Y3D` |
| **Source URL** | https://sketchfab.com/3d-models/custom-gaming-pc-fbx-file-00bb790319c045058290dfbb4873f3ac |
| **License** | Creative Commons Attribution 4.0 International (**CC BY 4.0**) — confirmed by student |
| **License URL** | https://creativecommons.org/licenses/by/4.0/ |
| **Accessed Date** | 2026-12-08 |
| **Local Project Path** | `unity-projects/module2-viewer/Assets/Models/PCCase/source/CUSTOM GAMING PC.fbx` |
| **FBX File Size (On Disk)** | `29,483,212` bytes (~`28.12 MB`) |
| **Sketchfab Reported Complexity** | ~1,000,000 triangles, ~507,700 vertices (source metadata) |
| **Unity-Imported Complexity** | `1,032,815` instanced triangles, `1,484,167` instanced vertices, `377` unique meshes, `410` submeshes (verified via `Inspect Imported Model`) |
| **Extracted / Referenced Materials** | `94` extracted `.mat` assets under `Assets/Models/PCCase/Materials/` (`95` materials referenced on FBX renderers, including Unity default `Lit` on `Cube.091`) |
| **External Textures** | `15` image files under `Assets/Models/PCCase/textures/` (total ~`6.16 MB` on disk: `6` `.png` auto-linked by Unity + `9` `.jpeg` restored non-destructively via `10` scene materials / `27` assigned slots verified in `Editor.log` `2026-12-09 01:03:25`) |

---

## 2. Attribution Requirements (CC BY 4.0)

Under **CC BY 4.0**, academic and public redistribution (including an exported Unity Web Build served on GitHub Pages) requires:
1. **Appropriate Credit:** Display the asset title (`CUSTOM GAMING PC`), creator name (`Yolala3D | Y3D`), source link, and link to the **CC BY 4.0** license.
2. **Indication of Changes:** State clearly if materials, shaders, texture assignments, scale, or scene lighting were modified for the Unity WebGL demonstration.
3. **No Additional Restrictions:** Do not apply legal terms or technical measures that restrict others from exercising the rights granted by CC BY 4.0 on the underlying asset.

> **Web Portal Integration Note (For Tasks 4.6–4.7):** Because the exported Web Build will be deployed publicly on GitHub Pages under `#/module2`, user-visible attribution (for example, in the Module 2 viewer info panel or the portal's `#/about` / `#/docs` attribution section) **must** be added during portal integration. No portal files were modified during Task 4.2.

---

## 3. Third-Party Branded Textures & Trademark Caution

Inspection of `Assets/Models/PCCase/textures/` identified filenames referencing commercial hardware brands and product logos (mapping established via binary FBX `Connections`, generated and assigned across `10` material assets / `27` target slots in `Module2Scene.unity` as logged in `Editor.log` `2026-12-09 01:03:25`):

- `Backsidertx2060.jpeg` (`979,103` bytes) — restored to `M_GpuBackplate.mat` (`Cube.101` slot `8`)
- `corsair-cx750m-back.jpeg` (`123,141` bytes) — restored to `M_PsuRearPanel.mat` (`Cube.041` slot `0`)
- `corsairpsuside.jpeg` (`44,931` bytes) — restored to `M_PsuSideLabel.mat` (`Cube.040` slot `0`)
- `deepcool aio.png` (`634,580` bytes) — preserved on `Material.054` (`Cylinder.106`)
- `GamerStorm_logo.png` (`5,003` bytes) — preserved on `GamerStorm_logo` (`GamerStorm_logo`)
- `gskill tridentz rgb.jpeg` (`54,007` bytes) — restored to `M_RamHeatspreader.mat` (`Cube.065/067/072/074/079/081/086/088` slot `0`)
- `ROG_maximus_xiii.jpeg` (`1,289,658` bytes) — restored to `M_MotherboardMain.mat` (`Cube.009/025/027/029/031` slot `0`) and `M_MotherboardVrmShroud.mat` (`Cube.042` slot `0`)
- `ROGTRANSPARENT.png` (`22,546` bytes) — preserved on `M_ROGLogo.mat` (`ROGTRANSPARENT` slot `0`)

*(Other non-branded/generic texture filenames: `case fan.png` preserved on `Material.040`; `casefanrear.jpeg` restored to `M_FanHubSticker.mat` on `Cylinder.049/059/069/079/089/099`; `hdd.jpeg` restored to `M_HddLabel.mat` on `Cube.001/008`; `mobo_pcb.jpeg` restored to `M_RearIOPanel.mat` on `Cube.046`; `PCB-Front.jpeg` restored to `M_GpuFrontPcb.mat` on `Cube.101` slot `24`; `RGB_TEXTURE.png` preserved on `Material.005`/`Material.044`; `spinning fan.png` preserved on `Material.095`.)*

> **Redistribution Uncertainty Flag:** While the Sketchfab model itself is published under CC BY 4.0, third-party hardware trademarks/logos appearing in product-art textures (ASUS ROG, NVIDIA GeForce RTX, Corsair, DeepCool, GamerStorm, G.Skill, Western Digital) may be subject to separate trademark or copyright considerations outside the 3D modeler's grant. Before publishing the repository or GitHub Pages Web Build publicly, review with the academic supervisor whether these branded textures should remain for non-commercial academic demonstration or be replaced/anonymized with neutral textures.

---

## 4. Local Modifications & Preservation Policy

- The original FBX (`unity-projects/module2-viewer/Assets/Models/PCCase/source/CUSTOM GAMING PC.fbx`), all `15` texture files under `Assets/Models/PCCase/textures/`, and all `94` extracted `.mat` files under `Assets/Models/PCCase/Materials/` are preserved unmodified.
- No mesh decimation, polygon repair, or destructive re-export has been performed in Task 4.2.
- Dedicated scene-level materials are generated non-destructively under `Assets/Materials/Module2/` (`M_TemperedGlass.mat`, `M_ChassisShell.mat`, `M_ROGLogo.mat`, `M_RearPcieBracket.mat`, `M_NeutralStudioSkybox.mat`, and the 10 restored-texture materials `M_RearIOPanel.mat`, `M_PsuSideLabel.mat`, `M_PsuRearPanel.mat`, `M_MotherboardMain.mat`, `M_MotherboardVrmShroud.mat`, `M_GpuBackplate.mat`, `M_GpuFrontPcb.mat`, `M_RamHeatspreader.mat`, `M_FanHubSticker.mat`, `M_HddLabel.mat`), alongside the lightweight double-sided shader `Assets/Shaders/PrethesisURPLitDoubleSided.shader`.
- All technical findings, slot mappings, and pending verification steps are documented in [task4.2-scene-and-model-setup.md](./task4.2-scene-and-model-setup.md).

## 5. Reference Blender Source Assessment (Not Required / Not Downloaded)

- **Alternative Sketchfab Entry (Blender format):** https://sketchfab.com/3d-models/custom-gaming-pc-1a24273417534f69afa0f7c62b643ffc
- Direct read-only inspection of `CUSTOM GAMING PC.fbx` binary `Objects` and `Connections` resolved all 9 unlinked texture assignments and identified the exact face-orientation/normal issues on `Cube.046`, `Cube.063`, `Cube.007`, and `Cube.101` without needing the `.blend` file or Blender installation.
