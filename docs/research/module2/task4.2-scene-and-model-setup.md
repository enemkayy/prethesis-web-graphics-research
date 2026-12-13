# Module 2 Research Notes — Task 4.2: Asset Restoration & Remaining Visual Defects

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Phase & Task:** Phase 4 – Task 4.2
- **Technologies:** Unity 6.6 (`6000.6.3f1`), URP `17.6.0` (Forward+ PC / Forward Mobile), Custom Double-Sided URP Lit Shader (`FRONT_FACE_SEMANTIC` / `IS_FRONT_VFACE`), Binary FBX 7400 Inspection, `UnityEditor` Scene & Asset APIs
- **Date Updated:** 2026-12-09
- **Status:** Completed (`[x]`) — `Module2Scene.unity` regenerated cleanly (`Editor.log` `2026-12-09 01:03:25`, `10/10` material assets, `27/27` slots, `0` failed); Main Camera background updated to `#1E293B` (`Color32(30, 41, 59, 255)`) in both `Module2Scene.unity` and `Module2SceneSetup.cs`; student completed final Unity Editor compilation, visual inspection, and Play Mode verification with zero new Console errors or warnings

---

## 1. Visual Evidence & Diagnostic Methodology

- **Previous Student Verification (Confirmed):** Following the prior refinement pass (platform removal, clear non-premultiplied tempered glass on `Cube.154` and `Cube.004`, alpha-clipped `M_ROGLogo`, selective double-sided `M_ChassisShell`, balanced lighting), the student confirmed substantial overall visual improvement and demonstrated the prototype to the academic supervisor.
- **Remaining Visual Defects Reported:** Six comparison screenshots (original Sketchfab vs. current Unity model) were referenced by the student highlighting five remaining defects:
  1. Rear motherboard I/O panel appearing open/incomplete beside the rear RGB exhaust fan.
  2. Corsair CX750 side label and CX750M rear PSU panel untextured/incomplete.
  3. Remaining unintended see-through area near the rear PCIe expansion slots (below and beside the GPU) when looking through the side glass.
  4. Top panel frame appearing darker and more blue-gray than the neutral silver-gray Sketchfab frame.
  5. Remaining untextured interior hardware (motherboard, GPU, RAM, fan hubs, HDDs).
- **Student Visual Acceptance (2026-12-09):** Following regeneration of `Module2Scene.unity` (`Editor.log` `2026-12-09 01:03:25`), the student visually inspected the updated PC case model, confirmed its visual quality is acceptable for the pre-thesis prototype, and requested only a Main Camera background adjustment from `#0B1220` (`Color32(11, 18, 32, 255)`) to `#1E293B` (`Color32(30, 41, 59, 255)`) while keeping `M_NeutralStudioSkybox` for environment reflections. Note: student acceptance reflects overall visual inspection of the regenerated model rather than an independent, per-defect line-by-line re-verification of every single submesh.

---

## 2. Confirmed Rendering Defects & Root-Cause Matrix

| Defect / Area | Exact Renderer Path & Slot | Confirmed Root Cause(s) | Implemented Fix (Pending Student Visual Verification) |
|---|---|---|---|
| **Original white display platform** | `Cube` (slot `0`: `Material`) | Non-product Sketchfab display base (`10.20×0.20×9.31`). | **Preserved (verified):** Renderer disabled on scene instance and excluded from bounds. |
| **Side & front glass panels** | `Cube.154`, `Cube.004` (slot `0`: `Material.003`) | Premultiplied specular washout (`_BlendModePreserveSpecular=1`) and opaque front panel. | **Preserved (verified):** `M_TemperedGlass.mat` (`_BlendModePreserveSpecular=0`, alpha `0.06`, `CullMode.Off`, `ShadowCastingMode.Off`). |
| **ROG logo quad** | `ROGTRANSPARENT` (slot `0`: `ROGTRANSPARENT`) | Opaque surface without alpha clipping on transparent PNG. | **Preserved (verified):** `M_ROGLogo.mat` (`_AlphaClip=1`, `_Cutoff=0.45`, `CullMode.Off`). |
| **Rear motherboard I/O panel appearing open** | `Cube.046` (slot `0`: `Material.032`) | **Two combined defects (not missing geometry):** (1) FBX referenced `mobo_pcb.jpg`, whereas the extracted file is `mobo_pcb.jpeg`, breaking Unity auto-linking; (2) `Cube.046` is a single-sided 12-triangle zero-thickness polygon (`Size=(0.464, 1.659, 0.000)`) under negative scale `(-105.43, -103.46, -130.79)` (`det < 0`) whose effective front face and inverse-transpose normal both point **`+Z` (inward)**, causing 100% back-face culling from the rear `-Z` view. | Created `M_RearIOPanel.mat` using `Prethesis/URP Lit Double Sided` (`CullMode.Off` + VFACE normal flip) with `mobo_pcb.jpeg` and pure white `_BaseColor`. UV orientation verified (`Y_top -> U=0.009`, `Y_bot -> U=0.990`). |
| **Corsair CX750 side label & CX750M rear panel** | `Cube.040` (slot `0`: `Material.028`) and `Cube.041` (slot `0`: `Material.029`) | `.jpg` vs. `.jpeg` filename mismatch in FBX left both materials untextured light gray `(0.91, 0.91, 0.91)`. Existing geometry is intact (`Cube.040` faces `+X` through glass; `Cube.041` has 14 `-Z` rear faces). | Created `M_PsuSideLabel.mat` (`corsairpsuside.jpeg`) on `Cube.040` [0] and `M_PsuRearPanel.mat` (`corsair-cx750m-back.jpeg`) on `Cube.041` [0]. Surrounding PSU shroud (`Cube.002`) and vents preserved. |
| **Interior see-through hole beside rear PCIe slots (below & beside GPU)** | `Cube.063` (slot `0`: `Material.038`) | Verified that `Cube.007`, `Cube.002`, `Plane.002`, and `Cube.056–060` all have only **1 material slot** (`Material.006`), so no missed submesh caused the defect. Binary FBX face analysis identified **`Cube.063`** (`X=[-8.11..-7.60], Y=[-1.58..-0.24], Z=[-1.64..-1.49]`, 170 tris, sitting directly beside PCIe covers `Cube.056–060` and below/beside GPU `Cube.101`): it is an **open-backed single-sided shell** with 19 `-Z` outward faces and **0 `+Z` inward faces**, so `CullMode.Back` culled it completely when viewed through the side glass. | Created `M_RearPcieBracket.mat` (`Prethesis/URP Lit Double Sided`, `CullMode.Off`, dark charcoal `(0.15, 0.15, 0.15)`) on `Cube.063` [0]. Legitimate PCIe slot openings and perforated vents remain open. |
| **Top panel frame appearing darker & blue-gray** | `Cube.007` top frame (`M_ChassisShell.mat`) + `RenderSettings.skybox` & studio light tint | **Four combined causes:** (1) Binary FBX inspection proved `73.5%` of `Cube.007`'s outer top frame (`Poly[539]` + `Poly[567]` at `Y = 2.040`, area `3.609`) has **inverted normals `(0, -1, 0)`** pointing straight down; (2) URP `17.6.0` `LitForwardPass.hlsl` **does not flip `normalWS` with `SV_IsFrontFace`**, so those inverted top faces evaluated `dot((0,-1,0), L) <= 0` for all overhead lights and received zero direct lighting; (3) URP `ShadowCaster` with `Cull Off` pushed normal bias upward on inverted `-Y` faces, causing self-shadowing; (4) `Module2Scene.unity` still used Unity's blue `Default-Skybox` for specular reflections alongside cool blue-tinted `M_ChassisShell` `(0.85, 0.87, 0.90)`, ambient `(0.06, 0.08, 0.12)`, and Fill/Rim lights. Inspection confirmed `Plane.004` (`Material.041`, fine dust mesh), `Plane.003` (`Material.039`, perforated grille), and `Cube.095` (`Material.051`, internal top radiator) are legitimately dark interior/ventilation elements and should remain dark. | Upgraded `M_ChassisShell.mat` to `Prethesis/URP Lit Double Sided` (flips `normalWS` via `IS_FRONT_VFACE` and uses `Cull Back` in `ShadowCaster`), neutralized `_BaseColor` to silver-gray `(0.84, 0.84, 0.85)` (`Metallic=0.12`, `Smoothness=0.52`), replaced reflection skybox with neutral `M_NeutralStudioSkybox.mat` (`AtmosphereThickness=0`, `ReflectionIntensity=0.55`), and neutralized ambient/Fill/Rim light colors. Preserved dark ventilation meshes (`Plane.003`/`004`), radiator (`Cube.095`), and top I/O buttons. Camera background was subsequently adjusted from `#0B1220` to `#1E293B` (`Color32(30, 41, 59, 255)`) and may be revisited in Task 4.7 for portal consistency. |
| **Untextured interior hardware (motherboard, GPU, RAM, fan hubs, HDDs)** | 10 FBX materials across 27 target renderer/submesh slots (see Section 3) | Unity FBX importer failed to resolve all 9 `.jpg` texture references in `CUSTOM GAMING PC.fbx` because Sketchfab's download package stores those 9 files with `.jpeg` extensions (while the 6 `.png` textures auto-linked). Additionally, `Cube.101` Submesh `[08]` (`Material.071`, GPU top backplate at `Y=-0.3499`) faces `-Y` (inverted downward) and Submesh `[24]` (`Material.067`, GPU front/underside PCB at `Y=-0.3659`) faces `+Y` (inverted upward). | **Generated & assigned (`27/27` slots in `Editor.log`):** Generated all `10` `.mat` assets under `Assets/Materials/Module2/` and assigned `27/27` target slots (`0` failed), using `Prethesis/URP Lit Double Sided` for `Cube.101` Sub[08]/Sub[24] and `Cube.042` so inverted GPU/VRM faces render and light properly. |

---

## 3. Authoritative Texture Restoration Table (All 9 Previously Unassigned Textures)

Direct binary parsing of `CUSTOM GAMING PC.fbx` (`FBX Binary Version 7400`, `24` `Texture` objects, `15` `Video` objects, `Connections` table) revealed **exact, unambiguous** `Texture -> Material -> Model` links for every single one of the 9 previously unassigned textures. Because all 9 links are established directly from the FBX connection graph and cross-checked against spatial bounds, UVs, and image content, downloading the optional Blender source was not required.

| Restored Texture (On Disk) | FBX `RelativeFilename` | FBX Material -> Scene Material (`Assets/Materials/Module2/`) | Exact Renderer Path(s) & Slot(s) | Supporting Evidence (UV, Geometry, Orientation) |
|---|---|---|---|---|
| `mobo_pcb.jpeg` (`2048×512`) | `mobo_pcb.jpg` | `Material.032` -> `M_RearIOPanel.mat` *(Double-Sided VFACE)* | `Cube.046` [0] | FBX `DiffuseColor` link; rear `-Z` plane `0.464×1.659`; UV `U=[0.009..0.990]` maps top-to-bottom ports cleanly; `det < 0`, `GeomFront=+Z` required VFACE double-sided rendering. |
| `corsairpsuside.jpeg` (`512×256`) | `corsairpsuside.jpg` | `Material.028` -> `M_PsuSideLabel.mat` | `Cube.040` [0] | FBX `DiffuseColor` link; `+X` quad `0.806×1.582` inside PSU shroud glass cutout; UV `U=[0.023..0.843]` crops out right-side cables cleanly. |
| `corsair-cx750m-back.jpeg` (`1024×1024`) | `corsair-cx750m-back.jpg` | `Material.029` -> `M_PsuRearPanel.mat` | `Cube.041` [0] | FBX `DiffuseColor` link; rear `-Z` plate `1.557×0.806`; UV `V=[0.234..0.760]` crops white top/bottom margins onto rear PSU grille + AC inlet. |
| `ROG_maximus_xiii.jpeg` (`2048×2048`) | `ROG_maximus_xiii.jpg` | `Material.001` -> `M_MotherboardMain.mat` | `Cube.009` [0], `Cube.025` [0], `Cube.027` [0], `Cube.029` [0], `Cube.031` [0] | FBX `DiffuseColor` link; `Cube.009` `+X` PCB (`3.015×2.426`) aligns Rear-Top `(0.056, 0.954)` to Front-Bot `(0.984, 0.010)`; `Cube.025–031` map DIMM slot strips `UV=[0.75..0.78, 0.49..0.89]`. |
| `ROG_maximus_xiii.jpeg` (`2048×2048`) | `ROG_maximus_xiii.jpg` | `Material.027` -> `M_MotherboardVrmShroud.mat` *(Double-Sided VFACE)* | `Cube.042` [0] | FBX `DiffuseColor` link (`Refl=0.74`, glossy VRM/I/O heatsink cover at `Center=(-9.15, 0.73, -0.58)`); `det < 0` with minor flipped faces handled cleanly by VFACE shader. |
| `Backsidertx2060.jpeg` (`2048×1024`) | `Backsidertx2060.jpg` | `Material.071` -> `M_GpuBackplate.mat` *(Double-Sided VFACE)* | `Cube.101` **[8]** | FBX `DiffuseColor` link; `Sub[08]` occupies top GPU plane `Y=-0.3499` (`1.097×2.217`, `UV=[0.03..0.95, 0.12..0.99]`), facing `-Y` (inverted). Double-sided VFACE makes it render and light from above. |
| `PCB-Front.jpeg` (`2048×1024`) | `PCB-Front.jpg` | `Material.067` -> `M_GpuFrontPcb.mat` *(Double-Sided VFACE)* | `Cube.101` **[24]** | FBX `DiffuseColor` link; `Sub[24]` occupies lower PCB plane `Y=-0.3659..-0.4458` (`1.097×2.217`, `UV=[0.00..1.00, 0.17..0.99]`), facing `+Y` (inverted). Strictly below `Sub[08]` so no Z-fighting occurs. |
| `gskill tridentz rgb.jpeg` (`1024×1024`) | `gskill tridentz rgb.jpg` | `Material.046` -> `M_RamHeatspreader.mat` | `Cube.065`, `067`, `072`, `074`, `079`, `081`, `086`, `088` [0] | FBX `DiffuseColor` link; 8 side heatspreader faces across 4 vertical RAM sticks (`UV=[0.08..0.93, 0.36..0.62]`). |
| `casefanrear.jpeg` (`1024×512`) | `casefanrear.jpg` | `Material.043` -> `M_FanHubSticker.mat` | `Cylinder.049`, `059`, `069`, `079`, `089`, `099` [0] | FBX `DiffuseColor` link; all 6 fan center hub discs sample exact center UV window `[0.42..0.59, 0.36..0.64]` matching the circular DeepCool CF120 Plus hub sticker. |
| `hdd.jpeg` (`1024×1024`) | `hdd.jpg` | `Material.007` -> `M_HddLabel.mat` | `Cube.001` [0], `Cube.008` [0] | FBX `DiffuseColor` link; 2 stacked 3.5" drive bays (`1.777×0.178×1.256`, `UV=[0.01..0.99, 0.01..0.99]`). |

---

## 4. Technical Corrections & Nuanced Engineering Findings

### 4.1. Corrections to Earlier Overly Definitive Statements
1. **Light Intensity Sum vs. Overexposure:** Earlier notes stated that combined directional light intensities exceeding `1.0` caused washout. More accurately, a combined intensity sum above `1.0` does **not** independently prove overexposure: final pixel luminance depends on per-light `max(0, N·L)` incidence angles, surface albedo/metallicity, shadow attenuation, environment IBL, and URP post-processing Tonemapping.
2. **Double-Sided Rendering Cost:** Earlier notes stated that enabling `CullMode.Off` globally doubles fragment shading work. More accurately, double-sided rendering does **not** necessarily double fragment shading cost—on opaque closed meshes, Early-Z depth rejection discards back faces drawn behind already-rendered front faces, so actual GPU cost depends on draw order, overdraw, and whether alpha-test or transparency disables Early-Z. Selective application remains best practice to avoid Z-fighting on thin shells and unnecessary back-face shading when front faces are occluded or drawn later.
3. **UV Ranges as Supporting Evidence:** UV `[min..max]` ranges, aspect ratios, and average normals are **supporting evidence**, not standalone proof of texture ownership. In this pass, definitive mapping proof came from direct FBX `Connections` (`Texture -> Material -> Model`), corroborated by UV/spatial checks.
4. **Internal Editor Stack Trace (`SceneViewMotion.SetInputVector`):** An internal Unity Editor stack trace in `Editor.log` indicates the exception originated inside Unity's Editor shortcut/SceneView motion call stack rather than `Module2SceneSetup.cs`, but does **not** independently establish a confirmed Unity engine bug without an isolated reproduction case.

### 4.2. Code Review & Pre-Verification Corrections Implemented in `Module2SceneSetup.cs`
- **C# Compilation Fix (`CS0117`):** Corrected `modelInstance.transform.localRotation = Quaternion.identity` (previously `Vector3.identity` at line `411`, which failed C# compilation in `Editor.log` line `4359`) and audited all `Vector3`/`Quaternion` assignments.
- **Inverse-Transpose Normal Transformation:** Replaced `transform.TransformDirection(normal)` with `localToWorldMatrix.inverse.transpose.MultiplyVector(normal)` in `AnalyzeMeshUvWindingAndNormals()` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L1757-L1881)) so non-uniform and negative scales preserve normal orthogonality to tangent planes.
- **Separate Handedness, Triangle Winding & Shading Normals:** Computed `ComputeDeterminant3x3(localToWorld)` separately (`NegScale`), area-weighted geometric front normals (`GeomFront`, accounting for Unity's GPU cull-winding reversal under `det < 0`), and inverse-transpose vertex shading normals (`ShadingN_InvT`).
- **Missing vs. Collapsed UV Channels:** Distinguished absent UV0 attribute (`"missing"`), zero-span coordinates (`"collapsed@(u,v)"`), and spanned UVs (`"[u0..u1,v0..v1]"`).
- **Separated Active vs. Unused/External Texture Counts:** `LogMaterialAndTextureReport()` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L852-L971)) now reports textures referenced on active product renderers separately from textures referenced only on excluded/unused materials.
- **Programmatic Slot Count & Separate Failure Reporting:** `VerifiedTextureRestorations` spans `10` material specs across `1+1+1+5+1+1+1+8+6+2 = 27` target material slots. `CreateInspectionScene()` derives `expectedTextureSlots` programmatically (`VerifiedTextureRestorations.Sum(spec => spec.Targets.Length)`) and `ConfigureVerifiedRestoredTextures()` reports expected, assigned, and failed slot counts separately (`COMPLETE` vs. `INCOMPLETE`), never claiming complete restoration if any assignment fails.
- **Actual Shader Compiler Pre-Flight (`ShaderUtil`):** `ValidateShaderCompilation()` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L1041-L1075)) checks `shader.isSupported`, `ShaderUtil.ShaderHasError(shader)`, and `ShaderUtil.GetShaderMessages(shader)` error severities rather than relying only on non-null `Shader.Find(...)`.
- **Pre-Mutation Target Validation & Honest Failure Handling:** `ValidatePrerequisitesBeforeRegeneration()` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L980-L1039)) validates shaders, textures, bounds, and all required renderer/slot/material targets inside a read-only `PreviewScene` *before* creating or modifying persistent assets under `Assets/Materials/Module2/` or closing the open scene. Note that if an unexpected exception still occurs mid-generation, reopening the previous scene in `catch` does **not** perform a full transactional rollback of persistent `.mat` or `VolumeProfile` assets already written. All material assets under `Assets/Materials/Module2/` are loaded and updated in-place to preserve `.meta` GUIDs across repeated regenerations.

---

## 5. Observed Verification Results & Implementation Walkthrough

1. **Mappings Established via Binary FBX Inspection (Verified):** `15` textures total (`6` `.png` originally linked + `9` `.jpeg` mapped unambiguously across `10` FBX materials / `27` target slots via `CUSTOM GAMING PC.fbx` `Connections`).
2. **Scene Generation & Persistent References (Observed in `Editor.log` `2026-12-09 01:03:25`, lines `6503–6537`):**
   - `Active Product Renderers: 376 | Disabled Platform Renderers ('Cube'): 1`
   - `Tempered Glass Panels: 2/2 | Double-Sided Chassis Renderers (VFACE): 8/8 | Rear PCIe Bracket ('Cube.063'): True | ROG Logo Cutout: True`
   - `Texture Restoration (COMPLETE): Material Assets=10/10 | Slots Expected=27, Assigned=27, Failed=0`
   - `Raw Product-Only Size: (2.2543, 5.2049, 4.8719) | Uniform Scale: 0.0922`
   - `Normalized Product Bounds Center: (0.0000, 0.2400, 0.0000), Size: (0.2079, 0.4800, 0.4493)`
   - `CameraTarget: (0.0000, 0.2400, 0.0000) | Main Camera: (0.7293, 0.5636, 0.7948) (FOV 45 deg)`
   - Direct GUID verification in `Module2Scene.unity` confirmed persistent references for all `15` materials under `Assets/Materials/Module2/` (`M_ChassisShell`: 8, `M_FanHubSticker`: 6, `M_GpuBackplate`: 1, `M_GpuFrontPcb`: 1, `M_HddLabel`: 2, `M_MotherboardMain`: 5, `M_MotherboardVrmShroud`: 1, `M_NeutralStudioSkybox`: 1, `M_PsuRearPanel`: 1, `M_PsuSideLabel`: 1, `M_RamHeatspreader`: 8, `M_RearIOPanel`: 1, `M_RearPcieBracket`: 1, `M_ROGLogo`: 1, `M_TemperedGlass`: 2).
   - Play Mode entered and exited cleanly in that session (`Editor.log` line `6530+`) with zero Console errors or shader warnings.
3. **Final Background Adjustment (Applied After `01:03:25` Session):**
   - Updated `Main Camera` `m_BackGroundColor` in [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity#L392-L393) (`{r: 0.11764706, g: 0.16078432, b: 0.23137255, a: 1}`) and `CreateAndFrameMainCamera()` in [Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L1555-L1556) (`Color32(30, 41, 59, 255)` = `#1E293B`), preserving `M_NeutralStudioSkybox`, lighting, glass, and materials. Background color can be revisited in Task 4.7 for portal consistency.
4. **Student Acceptance & Final Verification (2026-12-09):** Following the `#1E293B` Main Camera background adjustment, the student completed final Unity Editor verification and confirmed:
   - C# compilation completed successfully.
   - The `#1E293B` (`Color32(30, 41, 59, 255)`) Main Camera background is visually acceptable.
   - The PC case model, restored textures, tempered glass transparency, lighting, and RGB accents remain correctly displayed.
   - Play Mode ran and completed without new Console errors or warnings.

**Repository-Relative Source Links:**
- **Custom Double-Sided URP Lit Shader:** [PrethesisURPLitDoubleSided.shader](../../../unity-projects/module2-viewer/Assets/Shaders/PrethesisURPLitDoubleSided.shader#L1-L189) (`"Prethesis/URP Lit Double Sided"`, `#pragma target 3.0`; flips `input.normalWS` via `FRONT_FACE_SEMANTIC` / `IS_FRONT_VFACE` in `DoubleSidedLitFragment`, lines `91-115`; uses `Cull Back` in `ShadowCaster`, lines `119-143`, preventing inverted outer top faces from self-shadowing).
- **Declarative FBX-Verified Restoration Table:** `VerifiedTextureRestorations` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L149-L287)).
- **Safe Scene Creation & Pre-Flight:** `CreateInspectionScene()` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L345-L529)), `ValidatePrerequisitesBeforeRegeneration()` (`L980-L1039`), `ValidateShaderCompilation()` (`L1041-L1075`), and `ValidateTargetSlot()` (`L1077-L1110`).
- **Top Panel, PCIe Bracket, Glass, Camera & Skybox Helpers:** `GetOrCreateChassisShellMaterial()` (`L1213-L1246`), `ConfigureVerifiedRearPcieBracket()` (`L1253-L1285`), `ConfigureVerifiedRestoredTextures()` (`L1333-L1405`), `TryAssignMaterialToVerifiedSlot()` (`L1446-L1485`), `CreateAndFrameMainCamera()` (`L1544-L1576`), `ConfigureAmbientSkyboxAndVolume()` (`L1641-L1693`), and `GetOrCreateNeutralStudioSkyboxMaterial()` (`L1695-L1721`).

---

## 6. Remaining Topology & Rendering Limitations (Deferred to Tasks 4.6–4.8)

- **Historical FBX Geometry Complexity & Self-Intersecting Import Warnings (`546` dropped faces):** As recorded in `Editor.log` (`Inspect Imported Model`, `1,032,815` instanced triangles, `1,484,167` instanced vertices, `377` unique meshes, `410` submeshes), `Plane.004` (`424` faces, `638k` tris), `Plane.003` (`118` faces, `82k` tris), `Cube.009` (`3` faces), and `Plane` (`1` face) drop degenerate/self-intersecting triangles during Unity FBX import. No destructive mesh decimation or topology edit was performed in Task 4.2.
- **`Cube.091` Missing FBX Material:** `Cube.091` (8-triangle internal housing box directly beneath the top-left I/O buttons) has zero material connections in the FBX and inherits Unity's default URP `Lit` gray material; preserved untouched.
- **Original FBX Inverted Normals:** Because the source FBX is preserved untouched, `Cube.007`'s outer top frame (`Poly[539]`/`Poly[567]`), `Cube.046`, and `Cube.101` Sub[08]/Sub[24] retain inverted vertex normals in the source mesh; `Prethesis/URP Lit Double Sided` resolves their lighting non-destructively at fragment-shading time.
- **Deferred Scope (Tasks 4.6–4.8):** Mesh optimization/decimation evaluation, WebGL shader compatibility verification for `Prethesis/URP Lit Double Sided` (`#pragma target 3.0` + `VFACE`), Web Build size/compression checks, and browser performance/iframe evaluation are explicitly deferred to **Tasks 4.6–4.8**.

---

## 7. Before-and-After Summary & Final Play Mode Check

| Verification Target | Prior Observed State (Before) | Final Task 4.2 State |
|---|---|---|
| **1. Rear Motherboard I/O (`Cube.046`)** | Appeared open/missing beside rear RGB fan | `M_RearIOPanel` (`mobo_pcb.jpeg`, VFACE double-sided) generated & assigned (`1/1` slot) |
| **2. Rear PSU Panel (`Cube.041`)** | Plain untextured white-gray block | `M_PsuRearPanel` (`corsair-cx750m-back.jpeg`) generated & assigned (`1/1` slot) |
| **3. CX750 Side Label (`Cube.040`)** | Plain untextured white-gray rectangle inside PSU cutout | `M_PsuSideLabel` (`corsairpsuside.jpeg`) generated & assigned (`1/1` slot) |
| **4. Rear PCIe Region (`Cube.063`)** | Unintended see-through hole beside PCIe slots / below GPU | `M_RearPcieBracket` (VFACE double-sided dark charcoal) generated & assigned |
| **5. Top Panel Frame (`Cube.007` + Skybox)** | Darker blue-gray top frame vs. neutral silver-gray Sketchfab | `M_ChassisShell` (`8/8` renderers, VFACE normal flip + neutral silver-gray) + `M_NeutralStudioSkybox` |
| **6. Motherboard, GPU, RAM, Fans, HDDs** | Untextured white-gray interior components | `10/10` material assets generated, `27/27` slots assigned (`0` failed) |
| **7. Existing Glass, ROG Logo & Backdrop** | Clear glass & `#0B1220` dark navy backdrop | Preserved `M_TemperedGlass` (`2/2`), `M_ROGLogo`, RGB emission, `Cube` exclusion; backdrop updated to `#1E293B` (`Color32(30, 41, 59, 255)`) |
| **8. Play Mode & Console** | `0` errors in `2026-12-09 01:03:25` Play Mode | **Verified by student (2026-12-09):** C# compiled cleanly; `#1E293B` backdrop, textures, glass, lighting, and RGB verified; Play Mode completed with zero new Console errors or warnings |

*(Task 4.2 marked completed `[x]` in `TASKS.md` after student confirmation of the final Unity compilation, visual, and Play Mode checks.)*
