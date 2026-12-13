# Module 2 Research Notes — Task 4.5: PBR Materials & Basic Color Customization (`FR-M2-04`)

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Phase & Task:** Phase 4 – Task 4.5 (`FR-M2-04`)
- **Technologies:** Unity 6.6 (`6000.6.3f1`), URP `17.6.0` (Linear Color Space, `UniversalFragmentPBR`), uGUI (`com.unity.ugui` `2.6.0`), Input System (`1.20.0`, `InputSystemUIInputModule`), C# (`MonoBehaviour`)
- **Primary Scripts:**
  - [MaterialCustomizationController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Materials/MaterialCustomizationController.cs)
  - [MaterialCustomizationUI.cs](../../../unity-projects/module2-viewer/Assets/Scripts/UI/MaterialCustomizationUI.cs)
  - [OrbitCameraController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Camera/OrbitCameraController.cs)
  - [Module2CustomizationSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2CustomizationSetup.cs) *(Additive Editor-only setup helper)*
- **Target Scene:** [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity)
- **Date Verified:** 2026-12-13
- **Status:** Completed (`[x]`) — Managed runtime material cloning, 5 chassis color presets, event-driven uGUI configurator (`320 × 380` center-left), live UI raycast camera isolation, and additive Undo-aware Editor helpers implemented, verified via repository/scene serialization inspection, and confirmed by the student across **`31/31`** manual Unity Editor and Play Mode checks (`24/24` acceptance tests + `7/7` UI/UX regression tests, zero Console errors or warnings under normal configuration).

---

## 1. Research Objectives

The objective of **Task 4.5** is to implement **FR-M2-04 (Basic PBR Material Color Customization)** so the PC case viewer becomes a minimal interactive 3D product configurator:

1. Audit the live `Module2Scene.unity` renderer-material bindings and custom shader properties before writing runtime code, isolating approved chassis surfaces from glass, logos, textures, RGB accents, and structural brackets.
2. Implement real-time Base Color switching across five selectable presets (`Original White`, `Graphite Black`, `Titanium Gray`, `Midnight Blue`, `Crimson Red`) using a safe, managed runtime material-clone lifecycle.
3. Build a compact, dark-themed uGUI customization panel aligned with `DESIGN.md` using an event-driven architecture with both color and non-color selection feedback.
4. Isolate camera orbit and zoom input from UI interactions using live current-pointer UI raycasting (`EventSystem.RaycastAll`) without breaking Task 4.3/4.4 behavior (`minRadius = 0.45`, `maxRadius = 2.5`).
5. Connect Unity URP's Physically Based Rendering (PBR) pipeline and color-space handling to the manual GLSL vertex/fragment shading pipeline studied in Module 1 (WebGL 2.0).

---

## 2. Shader, Material, Texture, and Renderer Relationships

In Unity's rendering architecture (extending the GLSL program/uniform model from Module 1):

- **Shader (`.shader`):** The compiled GPU program (vertex + fragment stages, render state such as `Cull`, `ZWrite`, `Blend`, and uniform layout). In Module 1, we compiled GLSL ES 3.0 shaders manually; in Module 2, URP compiles HLSL shaders (`Universal Render Pipeline/Lit` and our custom `Prethesis/URP Lit Double Sided`).
- **Material (`.mat`):** A parameterized instance of a Shader storing uniform values (`_BaseColor`, `_Metallic`, `_Smoothness`, shader keywords) and bound texture slots (`_BaseMap`, `_BumpMap`). Multiple renderers can share one Material asset.
- **Texture (`.png` / `.jpeg`):** 2D image data sampled in the fragment shader via UV coordinates.
- **Renderer (`MeshRenderer`):** A scene component that submits a `MeshFilter`'s geometry together with an ordered array of materials (`sharedMaterials[]`, one per submesh slot) to URP's draw queue.

---

## 3. PBR Fundamentals

Unlike empirical shading models (such as basic Blinn-Phong in Module 1), **Physically Based Rendering (PBR)** models light-surface interaction using energy conservation and measurable material properties:

- **Energy Conservation:** A surface cannot reflect more light energy than it receives; diffuse scattering and specular reflection are balanced so rough surfaces spread dimmer, wider highlights while smooth surfaces concentrate brighter, sharper highlights.
- **Metallic Workflow (URP Lit):** Separates **dielectrics** (non-metals like matte paint or plastic, `_Metallic ≈ 0`, white/achromatic Fresnel specular + colored diffuse albedo) from **conductors** (metals, `_Metallic ≈ 1`, minimal diffuse reflection + albedo-tinted specular reflection).

---

## 4. BRDF and Microfacet Reflection Concepts

A **Bidirectional Reflectance Distribution Function (BRDF)** $f_r(\vec{\omega}_i, \vec{\omega}_o) = \frac{dL_o(\vec{\omega}_o)}{dE_i(\vec{\omega}_i)}$ is defined formally as the ratio of **differential reflected radiance** in outgoing direction $\vec{\omega}_o$ to **differential incident irradiance** arriving from direction $\vec{\omega}_i$. URP `17.6.0`'s `UniversalFragmentPBR()` (invoked directly by `PrethesisURPLitDoubleSided.shader`, line `112`) evaluates a **Cook-Torrance-style microfacet specular BRDF** paired with a diffuse term:

- **Normal Distribution Function ($D$ — GGX/Trowbridge-Reitz):** Models statistical alignment of microscopic surface facets. In URP's Metallic workflow, artist-authored `Smoothness` maps first to **perceptual roughness** ($r_{\text{perceptual}} = 1 - \text{Smoothness}$), which is squared to obtain the **microfacet roughness parameter** ($\alpha = r_{\text{perceptual}}^2$) used inside GGX ($D$) so visual roughness steps appear more uniform to human perception.
- **Geometry / Visibility Term ($G$):** Accounts for microfacet self-shadowing and masking at grazing angles.
- **Fresnel Term ($F$ — Schlick approximation):** Increases specular reflectance at grazing viewing angles (even on painted dielectrics).

*Distinction:* The general Cook-Torrance microfacet theory above describes standard PBR; URP `17.6.0` implements an optimized real-time approximation in `Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl` and `Lighting.hlsl`.

---

## 5. Base Color, Metallic, Smoothness, Normal Map, Occlusion, and Emission

| Property | URP Shader Name | Role in PBR Shading | Status in Task 4.5 |
|---|---|---|---|
| **Base Color** | `_BaseColor` | Diffuse albedo for dielectrics; specular tint for metals; alpha channel for transparency/cutout. | **Customized (RGB only; alpha preserved)** |
| **Metallic** | `_Metallic` | Blends between dielectric (`0`) and metallic (`1`) BRDF behavior (`M_ChassisShell`: `0.12`). | **Preserved untouched** |
| **Smoothness** | `_Smoothness` | Controls microfacet sharpness (`0` rough → `1` mirror; `M_ChassisShell`: `0.52`). | **Preserved untouched** |
| **Normal Map** | `_BumpMap` | Perturbs tangent-space shading normals per pixel (`M_ChassisShell`: none). | **Preserved untouched** |
| **Occlusion** | `_OcclusionMap` | Attenuates ambient/indirect light in crevices (`M_ChassisShell`: none). | **Preserved untouched** |
| **Emission** | `_EmissionColor` / `_EmissionMap` | Self-illumination independent of scene lights (`M_ChassisShell`: `(0,0,0,1)`). | **Preserved untouched** |

---

## 6. Base Map and Color Tint Relationships

In URP's `InitializeStandardLitSurfaceData()` (`LitInput.hlsl`), the effective surface albedo is computed multiplicatively:

$$\vec{c}_{\text{albedo}} = \operatorname{sample}(\text{\_BaseMap}, \text{uv}) \odot \text{\_BaseColor}$$

- Because `M_ChassisShell.mat` has **no `_BaseMap` texture** (`m_Texture: {fileID: 0}`), URP samples default white `(1, 1, 1, 1)`, so `_BaseColor` directly controls the chassis paint albedo without dark-texture interference.
- By contrast, textured materials (such as `M_MotherboardMain` or `M_PsuSideLabel`) multiply `_BaseColor` against their image pixels; tinting a dark or multicolored texture cannot reproduce a flat swatch color accurately—another reason textured internal components remain excluded.

---

## 7. Color Space Considerations

As verified in Task 4.1 (`ProjectSettings/ProjectSettings.asset`, `m_ActiveColorSpace: 1`), `module2-viewer` renders in **Linear color space**:

- Shader lighting math executes in linear light intensity space, and the final framebuffer is encoded to sRGB for display.
- In Unity C#, `new Color32(0x30, 0x34, 0x3B, 0xFF)` stores **sRGB** values (`Color`). Color-space conversion in `Material.SetColor()` depends on the shader property type, attributes, and Unity's active color space: for non-HDR `Color` properties such as `[MainColor] _BaseColor` in Linear color space, Unity treats the supplied `Color` as sRGB and converts it to linear space when uploading to the GPU constant buffer (whereas `[HDR]` or `Vector` properties follow different rules).
- **Avoid duplicate conversion:** Calling `srgbColor.linear` before `SetColor("_BaseColor", ...)` would apply gamma-to-linear conversion twice, making every preset appear artificially dark.

---

## 8. Existing PC Case Material and Shader Audit

Direct inspection of [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity), [PrethesisURPLitDoubleSided.shader](../../../unity-projects/module2-viewer/Assets/Shaders/PrethesisURPLitDoubleSided.shader), [Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L89-L105), and persistent `.mat` assets confirms:

- **`Prethesis/URP Lit Double Sided` (`guid: 95e1159271872ad4f9450ed09b567f01`):**
  - Exposes `[MainColor] _BaseColor("Base Color", Color)` (line `19`), includes `LitInput.hlsl` and `LitForwardPass.hlsl` (lines `89–90`), flips `input.normalWS` via `IS_FRONT_VFACE` (lines `102–103`), and shades with `UniversalFragmentPBR()` (line `112`). Because `LitInput.hlsl` declares `_BaseColor` inside `CBUFFER_START(UnityPerMaterial)`, it uses the standard URP Lit property layout.
- **`M_ChassisShell.mat` (`guid: fa1b8d2879d25804696b9afb5a4a042b`):** `8` scene references in `Module2Scene.unity`; `_BaseColor = (0.84, 0.84, 0.85, 1)`, `_BaseMap = None`, `_Metallic = 0.12`, `_Smoothness = 0.52`, `_Cull = 0` (double-sided), `_Surface = 0` (Opaque), `m_DoubleSidedGI = 1`.
- **`M_RearPcieBracket.mat` (`guid: 9cb12fffa43024243b90cb7bbf16d0eb`):** `1` scene reference (`Cube.063`); `_BaseColor = (0.15, 0.15, 0.15, 1)`, `_Metallic = 0.1`, `_Smoothness = 0.42`, `_Cull = 0`.
- **`Material.002.mat` (`Assets/Models/PCCase/Materials/Material.002.mat`):** `Universal Render Pipeline/Lit`, `_BaseColor = (0.1733, 0.1733, 0.1733, 1)`, `_Metallic = 0`, `_Smoothness = 0.5`, `_Cull = 2`.
- **`M_TemperedGlass.mat` (`guid: aac6a5e5e66ed1c47a3a1d24e31e4338`):** `2` scene references (`Cube.154`, `Cube.004`); Transparent (`_Surface = 1`, `_ZWrite = 0`, `_BaseColor = (0.1, 0.14, 0.2, 0.06)`).
- **`MaterialPropertyBlock` Usage:** Repository-wide search confirmed **0** existing `MaterialPropertyBlock` usages. `MaterialCustomizationController` still checks `Renderer.HasPropertyBlock()` at initialization and logs a warning if an unexpected override exists rather than deleting it.
- **UI & Font Packages:** `com.unity.ugui` `2.6.0` is installed; `Assets/TextMesh Pro/` does **not** exist (`False`). Standard uGUI (`UnityEngine.UI.Text` with built-in `LegacyRuntime.ttf`, `Button`, `Image`, `Outline`, `Canvas`, `CanvasScaler`, `GraphicRaycaster`, `EventSystem`, `InputSystemUIInputModule`) requires zero additional packages or resource bundle imports.

---

## 9. Approved Customization Targets and Excluded Materials

| Renderer Hierarchy Path (under `ProductRoot/PCCase_Imported`) | Slot | Material Asset | Shader | Color Property | Surface Purpose | Decision | Reason |
|---|---|---|---|---|---|---|---|
| `Cube.007` | `0` | `Assets/Materials/Module2/M_ChassisShell.mat` | `Prethesis/URP Lit Double Sided` | `_BaseColor` | Main outer chassis shell & top frame | **Include** | Dedicated untextured chassis shell material; VFACE shader preserved via clone. |
| `Cube.002` | `0` | `Assets/Materials/Module2/M_ChassisShell.mat` | `Prethesis/URP Lit Double Sided` | `_BaseColor` | Internal PSU shroud | **Include** | Shares `M_ChassisShell` as part of painted chassis body. |
| `Plane.002` | `0` | `Assets/Materials/Module2/M_ChassisShell.mat` | `Prethesis/URP Lit Double Sided` | `_BaseColor` | Interior backplate / motherboard tray wall | **Include** | Shares `M_ChassisShell` as interior painted chassis wall. |
| `Cube.056`–`Cube.060` (5 renderers) | `0` | `Assets/Materials/Module2/M_ChassisShell.mat` | `Prethesis/URP Lit Double Sided` | `_BaseColor` | Rear PCIe expansion slot covers (5 plates) | **Include** | Share `M_ChassisShell`; match chassis exterior finish. |
| `Cube.063` | `0` | `Assets/Materials/Module2/M_RearPcieBracket.mat` | `Prethesis/URP Lit Double Sided` | `_BaseColor` | Structural rear PCIe bracket beside slots | **Exclude** | Intentionally dark charcoal structural accent; not part of painted shell. |
| `Cube.003` | `0` | `Assets/Models/PCCase/Materials/Material.002.mat` | `Universal Render Pipeline/Lit` | `_BaseColor` | Dark lower base / trim | **Exclude** | Dark neutral accent trim; kept unchanged for visual contrast. |
| `Cube.154`, `Cube.004` | `0` | `Assets/Materials/Module2/M_TemperedGlass.mat` | `Universal Render Pipeline/Lit` | `_BaseColor` | Side & front tempered glass panels | **Exclude** | Transparent glass; must preserve alpha `0.06` and tint. |
| `ROGTRANSPARENT` | `0` | `Assets/Materials/Module2/M_ROGLogo.mat` | `Universal Render Pipeline/Lit` | `_BaseColor` | Alpha-clipped brand decal | **Exclude** | Textured logo cutout; must remain untouched. |
| Restored interior/rear hardware (10 materials, 27 slots), RGB fans, vents (`Plane.003`/`004`), radiator (`Cube.095`), disabled platform (`Cube`) | Various | `M_MotherboardMain`, `M_GpuBackplate`, `M_PsuSideLabel`, etc. | `URP/Lit` & `Prethesis/URP Lit Double Sided` | `_BaseColor` | Internal components, labels, vents, RGB | **Exclude** | Textured or functional non-chassis surfaces; must remain intact. |

---

## 10. Shared Material vs. Material Instances vs. MaterialPropertyBlock

| Strategy | How It Works | Trade-Offs & URP SRP Batcher Compatibility |
|---|---|---|
| **Shared Material (`sharedMaterial.SetColor`)** | Mutates the shared `Material` asset reference directly. | **Rejected:** Affects every renderer sharing that material and can persist unintended asset modifications in the Unity Editor when assets are saved (risking accidental `.mat` mutations). |
| **Implicit `Renderer.material`** | Accessing `.material` silently allocates a separate clone per renderer (`8` clones for `8` chassis renderers). | **Rejected:** Unnecessary duplicate allocations and easy to leak if not tracked and destroyed explicitly. |
| **Explicit Managed Runtime Clone (`new Material(original)`)** *(Selected)* | Creates **one** owned runtime clone per distinct approved material, assigns it to approved slots via `sharedMaterials`, reuses it across color clicks, restores originals, and calls `Destroy()` in `OnDestroy()`. | **Selected:** Leaves original `.mat` assets untouched, preserves `Prethesis/URP Lit Double Sided` and all PBR properties, shares one material instance across all 8 chassis renderers, and preserves **SRP Batcher** compatibility conditions (consistent `UnityPerMaterial` CBUFFER layout; no measured batching or performance improvement is claimed without profiling). |
| **`MaterialPropertyBlock`** | Overrides shader properties per-renderer without cloning the material. | **Not selected:** In URP, assigning a `MaterialPropertyBlock` breaks **SRP Batcher** compatibility for affected renderers and does not provide any benefit when all 8 chassis renderers share one uniform color. *(No measured FPS claim is made without profiling.)* |

---

## 11. Runtime Material Lifecycle and Implementation Decisions

1. **All-or-Nothing Initialization (`Start()` -> `Initialize()`):** Validates `productRoot != null`, non-empty `targetMaterials` with no null entries, `HasProperty("_BaseColor")` on every distinct material, and that **every distinct** configured target material matches at least one active enabled renderer slot (matched by **exact object reference**, not material name) *before* creating any clone or modifying any slot. Emits `OnInitializationStateChanged(bool)` on both success and failure so UI controllers disable buttons when customization is unavailable regardless of `Start()` execution order.
2. **Color Presets (Initial UX Proposals):**
   - `0`: **Original White** (`RestoreOriginalColor = true`, swatch preview `(0.84, 0.84, 0.85, 1)`) — restores each approved material's cached `OriginalBaseColor` rather than assuming pure `(1, 1, 1, 1)`.
   - `1`: **Graphite Black** (`#30343B`)
   - `2`: **Titanium Gray** (`#7B8794`)
   - `3`: **Midnight Blue** (`#345D8A`)
   - `4`: **Crimson Red** (`#8F343F`)
3. **Clone Reuse & Cleanup:** Repeated clicks to `ApplyPreset(index)` mutate `_BaseColor` (preserving original alpha) on the existing clone without creating additional `Material` instances (note: UI text updates and other UI operations may still allocate managed memory). `OnDestroy()` restores `OriginalMaterial` to every bound slot via `sharedMaterials` and destroys owned clones (`Destroy` in Play Mode).

---

## 12. Unity UI and Event-Driven Architecture

- **Decoupled Event Flow & Start-Order Independence:** Because Unity does **not** guarantee relative `Start()` execution order between unrelated `MonoBehaviour` scripts by default, `MaterialCustomizationUI` subscribes to both `OnPresetChanged` and `OnInitializationStateChanged` in `OnEnable()` (and unsubscribes cleanly in `OnDisable()`). It also diagnoses missing, duplicate, or out-of-range button bindings and sets buttons `interactable = false` (`Active: Unavailable`) whenever material initialization fails or has not succeeded.
- **Zero Per-Frame Polling:** Neither `MaterialCustomizationController` nor `MaterialCustomizationUI` uses `Update()`.
- **Visual System (`DESIGN.md`):** Panel background `#111C30`, border `#263856`, primary text `#E6EDF7`, secondary text `#A9B6CB`, selected accent `#38C6D9`; final accepted center-left overlay (`320 × 380` reference pixels, `32 px` left margin, refined from the initial `280 × 350` bottom-left layout) using `Screen Space - Overlay` and `CanvasScaler` (`Scale With Screen Size`, `1920×1080`, `Match = 0.5`).

### 12.1. Additive Editor Automation Architecture (`Module2CustomizationSetup.cs`)
To make uGUI hierarchy wiring reproducible without regenerating the scene, Task 4.5 introduces a dedicated Editor-only helper ([Module2CustomizationSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2CustomizationSetup.cs)):

- **Runtime vs. Editor Scripts:** Files inside `Assets/Editor/` compile into Unity's Editor assembly (`Assembly-CSharp-Editor`) and are automatically excluded from player/WebGL builds, whereas scripts under `Assets/Scripts/` compile into the runtime assembly (`Assembly-CSharp`).
- **`[MenuItem]` Entry Point:** Exposes `Prethesis/Module 2/Setup Material Customization` (`priority = 50`) in the Unity Editor top menu bar without modifying `Module2SceneSetup.cs`.
- **`SerializedObject` & `SerializedProperty`:** Assigns private `[SerializeField]` references (`productRoot`, `targetMaterials`, `customizationController`, `selectedPresetLabel`, `presetButtons`) through Unity's official serialization pipeline rather than hand-editing `.unity` YAML or using reflection.
- **Undo-Aware Scene Configuration:** Wraps all created GameObjects and components inside `Undo.IncrementCurrentGroup()` / `Undo.RegisterCreatedObjectUndo()` / `Undo.CollapseUndoOperations()` so pressing `Ctrl + Z` reverts the entire additive setup cleanly.
- **Additive Setup vs. Scene Regeneration:** Unlike `Module2SceneSetup.cs` (which creates a brand-new empty scene and overwrites `Module2Scene.unity`), `Module2CustomizationSetup.cs` runs strict preflight checks on the open `Module2Scene.unity`, detects already-complete or conflicting setups without silent overwrites, preserves `ProductRoot`/`Main Camera`/`OrbitCameraController`/lighting/materials untouched, and marks the scene dirty so the student inspects the result before saving (`Ctrl + S`).

### 12.2. UI/UX Layout Fine-Tuning (Bottom-Left to Center-Left)
Following the student's initial QHD Game View inspection (which confirmed correct chassis color switching on `Original White`, `Graphite Black`, and `Crimson Red`, dark theme styling, and cyan selection feedback), three usability issues were noted: the initial `280 × 350` bottom-left panel appeared too small, its typography (`11–16` px) was hard to read at reduced Game View scales, and bottom-left anchoring felt visually disconnected from the centered PC case.

- **Final Accepted Center-Left Refinement (Visually Accepted & Saved in `Module2Scene.unity`):**
  - **Position & Anchor:** Center-left (`Anchor Min/Max/Pivot = (0, 0.5)`, `Anchored Position = (32, 0)`, `Size = 320 × 380` reference pixels at `1920 × 1080`, `CanvasScaler Match = 0.5`).
  - **Vertical Layout Budget:** `36` (padding `18×2`) + `30` (`TitleText`, `22` px Bold) + `22` (`ActivePresetText`, `14` px cyan) + `200` (`5 × 40` px buttons) + `24` (`HintText`, `13` px `#A9B6CB`) + `56` (`7 × 8` px gaps) = **`368 <= 380`** reference pixels (`12` px spare buffer).
  - **Horizontal Button Budget (inner width `320 - 36 = 284` px):** `24` (padding `12×2`) + `24` (`Swatch 24×24`) + `164` (`Label`, `16` px) + `48` (`SelectedBadge`, `12` px) + `20` (`2 × 10` px gaps) = **`280 <= 284`** reference pixels (`4` px spare horizontal margin; identical selected and unselected button widths).
- **Updating Setup Defaults vs. Updating an Existing Scene:** Because the student had already generated `CustomizationCanvas`/`CustomizationPanel` in `Module2Scene.unity`, updating default constants in `BuildCustomizationCanvas()` only affects future clean setups—not existing serialized scene objects. Therefore, `Module2CustomizationSetup.cs` provides both `Prethesis → Module 2 → Setup Material Customization` (using the final `320 × 380` center-left defaults for future clean setups) and `Prethesis → Module 2 → Apply Customization Layout Refinement` (`priority = 51`), which updates an existing panel's `RectTransform`, layout groups, and typography **in place** with Undo/Redo support without destroying or recreating any GameObjects or serialized button bindings.
- **Overlap & Responsive Notes:** Close-up orbiting or zooming (`r = 0.45`) may naturally cause the 3D PC case to overlap the overlay panel; camera framing is intentionally unchanged. Desktop layout was verified by the student at `2560×1440` (QHD), `1920×1080` (Full HD), and `1280×800` in Unity Game View, while browser/iframe layout and input evaluation remain deferred to **Tasks 4.6–4.8**.

---

## 13. UI Raycasting and Camera Input Isolation

- **Why `EventSystem.current.RaycastAll` Instead of `IsPointerOverGameObject()`:** With Unity's New Input System (`InputSystemUIInputModule`), `EventSystem.Update()` and `OrbitCameraController.Update()` execution order can cause `IsPointerOverGameObject()` to report previous-frame hover state. Calling `EventSystem.current.RaycastAll(uiPointerEventData, uiRaycastResults)` with the live `Mouse.current.position.ReadValue()` tests the exact current pointer coordinates against active `GraphicRaycaster` components using pre-allocated buffers (reducing avoidable per-frame allocations; no zero-GC guarantee is claimed without profiling).
- **Blocking Rules Implemented in `OrbitCameraController.cs`:**
  - Dragging or scrolling outside blocking UI works identically to Task 4.4 (`minRadius = 0.45`, `maxRadius = 2.5`).
  - Clicking on the customization panel sets `isPointerPressedOnUI = true` and calls `CancelActiveDrag(snapTargetsToCurrent: true)` — dragging off the panel while holding the button never becomes an orbit drag, and pending camera smoothing halts immediately.
  - An **actual scroll event** over blocking UI (or while `isPointerPressedOnUI` is true) suppresses zoom and calls `SnapSmoothingTargetsToCurrent()`, halting pending orbit/zoom smoothing from prior viewport interaction. Merely hovering over the panel without clicking or scrolling does **not** interrupt normal camera settling.
  - If an active orbit drag enters or releases over the blocking panel, the drag is canceled and pending smoothing halts immediately, requiring a fresh left-button press outside the panel.
  - When `EventSystem.current == null` (UI absent or disabled), `IsPointerOverBlockingUI()` returns `false`, preserving standalone camera operation.
  - Only `RaycastResult.module is GraphicRaycaster` hits block camera input; decorative elements (titles, hints, swatches, labels) keep `Raycast Target = false`, while `CustomizationPanel` background keeps `Raycast Target = true` to block empty gaps between buttons.

---

## 14. Code Walkthrough

- **[MaterialCustomizationController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Materials/MaterialCustomizationController.cs) (`523` lines):**
  - `L9–L21`: `ChassisColorPreset` struct (`DisplayName`, `RestoreOriginalColor`, `SwatchColor`).
  - `L64–L108`: Serialized `productRoot`, `targetMaterials`, and the 5 default `colorPresets`.
  - `L118–L124`: `OnPresetChanged` and `OnInitializationStateChanged` events.
  - `L157–L169`: `Start()` -> `Initialize()`, `OnDestroy()` -> `RestoreOriginalMaterialsAndCleanup()`.
  - `L176–L251`: `ApplyPreset(int)` (reuses clones, preserves alpha, invokes `OnPresetChanged`) and `RestoreOriginalColors()`.
  - `L258–L447`: 4-phase all-or-nothing `Initialize()` (validate materials & `_BaseColor` -> scan `sharedMaterials` by reference, require every distinct target material to match at least one active slot, & check `HasPropertyBlock()` -> clone via `new Material(original)` -> assign clones to approved slots only).
  - `L453–L521`: `RestoreOriginalMaterialsAndCleanup()` and `LogInitErrorOnce()`.
- **[MaterialCustomizationUI.cs](../../../unity-projects/module2-viewer/Assets/Scripts/UI/MaterialCustomizationUI.cs) (`365` lines):**
  - `L12–L33`: `ColorPresetButtonBinding` struct (`PresetIndex`, `Button`, `SwatchImage`, `SelectionOutline`, `LabelText`, `SelectedBadge`).
  - `L76–L100`: `OnEnable()`, `Start()`, `OnDisable()` lifecycle binding/unbinding.
  - `L102–L212`: `BindListeners()` (disables buttons on missing controller, diagnoses null/duplicate buttons, duplicate/out-of-range indices, and incomplete preset coverage) and `UnbindListeners()`.
  - `L224–L363`: `HandlePresetChanged()`, `HandleInitializationStateChanged()`, `RefreshInteractabilityAndVisuals()`, `DisableAllConfiguredButtons()`, `InitializeButtonVisualsFromPresets()`, and `RefreshSelectionVisuals()`.
- **[OrbitCameraController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Camera/OrbitCameraController.cs) (`926` lines):**
  - `L119–L124`: `isPointerPressedOnUI` flag and reusable `uiPointerEventData` / `uiRaycastResults` buffers.
  - `L195–L203`: Live `IsPointerOverBlockingUI(mouse.position.ReadValue())` passed to `ProcessOrbitDragInput` and `ProcessZoomScrollInput`.
  - `L314–L370`: UI-isolated drag start, UI-press latch, release-over-UI smoothing halt, and active-drag-entering-UI cancellation.
  - `L405–L427`: UI-isolated scroll check (halts pending smoothing via `SnapSmoothingTargetsToCurrent()` only on an actual scroll event over UI, not passive hover).
  - `L865–L924`: `IsPointerOverBlockingUI(Vector2)`, `CancelActiveDrag(bool)`, and `SnapSmoothingTargetsToCurrent()`.
- **[Module2CustomizationSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2CustomizationSetup.cs) (`1025` lines):**
  - `L28–L68`: Shared center-left layout constants (`320 × 380`, padding `18`, `40` px buttons, `24 × 24` swatches, font sizes `22`/`14`/`16`/`12`/`13`) and `DESIGN.md` palette.
  - `L70–L173`: `[MenuItem("Prethesis/Module 2/Setup Material Customization", priority = 50)]` additive setup with immediate root tracking, Undo/Redo grouping, and best-effort exception rollback.
  - `L179–L394`: `RunPreflightValidation()` and `IsExistingSetupComplete()` (verifies Edit Mode, `Module2Scene.unity`, `ProductRoot`/`CameraTarget`/`Main Camera`/`OrbitCameraController`, `M_ChassisShell.mat` + 8 slots, `LegacyRuntime.ttf`, exact target list, 5 unique indices/buttons, and active `EventSystem` + `InputSystemUIInputModule`).
  - `L396–L662`: `ConfigureCustomizationController()`, `BuildCustomizationCanvas()`, `CreatePresetButton()`, `CreateTextElement()`, and `BuildCompatibleEventSystem()`.
  - `L664–L985`: `[MenuItem("Prethesis/Module 2/Apply Customization Layout Refinement", priority = 51)]` and `RefineTextElement()` for in-place, Undo-aware, idempotent layout refinement.

---

## 15. Unity Editor Setup Summary (Executed & Verified)

The customization hierarchy in [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity) was generated additively via **`Prethesis → Module 2 → Setup Material Customization`**, refined in place via **`Prethesis → Module 2 → Apply Customization Layout Refinement`**, inspected in Game View across desktop resolutions, and saved manually (`Ctrl + S`) outside Play Mode.

---

## 16. Verification Results (Agent Static Checks vs. Student Runtime Verification)

To preserve strict experimental honesty (`AGENTS.md` §4.4 and §6.5), static repository/scene inspections performed by the agent are separated from manual Unity Editor and Play Mode observations confirmed by the student (**`31/31`** checks passed across two stages).

### 16.1. Agent-Performed Static & Repository Checks (Verified)
- **Repository & Scene Serialization Check:** Confirmed branch `feature/phase4-module2-viewer`, Tasks 4.1–4.4 committed (`903ef03`), and verified `Module2Scene.unity` contains exactly `1` `MaterialCustomizationManager` (`MaterialCustomizationController` `guid: f6a5cd56bf6a82142935884daceeeb90`, `productRoot: {fileID: 209943462}`, `M_ChassisShell.mat` `guid: fa1b8d2879d25804696b9afb5a4a042b`), `1` `CustomizationCanvas`, `1` `CustomizationPanel` (`Anchor/Pivot (0, 0.5)`, `AnchoredPosition (32, 0)`, `SizeDelta (320, 380)`, `MaterialCustomizationUI` `guid: bef0b280be570224ca810960ad5af015`), and `1` `EventSystem` (`InputSystemUIInputModule`), with `Main Camera` (`OrbitCameraController` `guid: 75d057322e23ac846991d6e5597d69a8`, `FOV = 45°`, `minRadius = 0.45`, `maxRadius = 2.5`) and `M_ChassisShell.mat` on disk completely preserved.
- **`.meta` & Syntax Checks:** Verified all new script and folder `.meta` files exist (`Module2CustomizationSetup.cs.meta`, `Materials.meta`, `MaterialCustomizationController.cs.meta`, `UI.meta`, `MaterialCustomizationUI.cs.meta`); balanced braces/parentheses/brackets across all 4 C# files (`523`, `365`, `926`, `1025` lines); zero absolute local URI links in documentation.

### 16.2. Stage 1 — Student-Confirmed Acceptance Testing (`24/24` Passed)

| # | Acceptance Criterion | Status |
|---|---|---|
| 1 | Initial PC case appearance matches accepted Task 4.2 scene on Play Mode entry | Passed (Student-confirmed) |
| 2 | All 5 color presets selectable (`Original White`, `Graphite Black`, `Titanium Gray`, `Midnight Blue`, `Crimson Red`) | Passed (Student-confirmed) |
| 3 | Immediate real-time color update on click | Passed (Student-confirmed) |
| 4 | Only the 8 approved `M_ChassisShell` slots change color | Passed (Student-confirmed) |
| 5 | `Original White` restores exact original `(0.84, 0.84, 0.85)` appearance | Passed (Student-confirmed) |
| 6 | Metallic (`0.12`), Smoothness (`0.52`), and surface shading preserved across colors | Passed (Student-confirmed) |
| 7 | Custom `Prethesis/URP Lit Double Sided` VFACE lighting on top frame & inner walls preserved | Passed (Student-confirmed) |
| 8 | Glass, ROG logo, rear PCIe bracket (`Cube.063`), dark base (`Cube.003`), internal hardware textures, RGB, and lighting untouched | Passed (Student-confirmed) |
| 9 | UI selected-state feedback (cyan border, bold label, `Active` badge, `Active:` readout) updates accurately | Passed (Student-confirmed) |
| 10 | UI & camera input isolation: click/scroll on panel does not orbit/zoom; drag starting on panel never becomes orbit; orbit drag entering or releasing on panel cancels cleanly; passive hover does not cancel settling | Passed (Student-confirmed) |
| 11 | Orbit (360° yaw, floor constraint) & zoom (`0.45–2.5`) regressions pass outside UI | Passed (Student-confirmed) |
| 12 | Panel layout readable at tested desktop resolutions | Passed (Student-confirmed) |
| 13 | Original `M_ChassisShell.mat` asset remains unmodified after exiting Play Mode (`git status` clean for `.mat`) | Passed (Student-confirmed) |
| 14 | Repeated preset clicks reuse runtime clone and cleanup restores original material on exit | Passed (Student-confirmed) |
| 15 | Zero new Console errors or warnings under normal configuration | Passed (Student-confirmed) |
| 16 | Scene & serialized references persist after saving and reopening `Module2Scene.unity` | Passed (Student-confirmed) |
| 17 | **Additive Helper Setup:** Running `Prethesis → Module 2 → Setup Material Customization` succeeded cleanly on `Module2Scene.unity` | Passed (Student-confirmed) |
| 18 | **Serialized Wiring Check:** All references on `MaterialCustomizationManager` and `CustomizationPanel` (`MaterialCustomizationUI`) automatically assigned | Passed (Student-confirmed) |
| 19 | **Non-Destructive Preservation:** `ProductRoot`, `CameraTarget`, `Main Camera`, and `OrbitCameraController` (`Min Radius = 0.45`, `Max Radius = 2.5`) untouched | Passed (Student-confirmed) |
| 20 | **Idempotency (Repeat Execution):** Running `Setup Material Customization` a second time reported setup already complete and created zero duplicates | Passed (Student-confirmed) |
| 21 | **Setup Undo/Redo Verification:** `Ctrl + Z` / `Ctrl + Y` cleanly reverted and restored the generated hierarchy and serialized references *(Note: normal Undo/Redo was verified; deliberately injected mid-construction exception rollback was not separately runtime-tested)* | Passed (Student-confirmed) |
| 22 | **Pending Zoom Interruption on UI Scroll:** Actual scroll over `CustomizationPanel` halted pending viewport zoom smoothing | Passed (Student-confirmed) |
| 23 | **Unavailable UI State (Separate Invalid-Config Test):** Missing `Product Root` intentionally logged 1 clear error, disabled customization, locked all 5 preset buttons (`interactable = false`), and displayed `Active: Unavailable` *(separate from normal zero-error verification #15)* | Passed (Student-confirmed) |
| 24 | **Standalone Camera Without UI:** Orbit and zoom remained functional when `CustomizationCanvas` / `EventSystem` were absent or disabled | Passed (Student-confirmed) |

### 16.3. Stage 2 — Student-Confirmed Final UI/UX Fine-Tuning Regression Testing (`7/7` Passed, Center-Left `320 × 380` Layout)

| # | UI/UX Regression Criterion | Status |
|---|---|---|
| U1 | `Prethesis → Module 2 → Apply Customization Layout Refinement` updated existing `CustomizationPanel` in place, preserving GameObject identities and serialized references | Passed (Student-confirmed) |
| U2 | Repeated refinement execution created no unintended changes | Passed (Student-confirmed) |
| U3 | Layout refinement Undo/Redo (`Ctrl + Z` / `Ctrl + Y`) worked cleanly | Passed (Student-confirmed) |
| U4 | Layout and typography were satisfactory at QHD (`2560 × 1440`), Full HD (`1920 × 1080`), and `1280 × 800` | Passed (Student-confirmed) |
| U5 | Center-left placement provided acceptable visual separation from the PC case at initial framing | Passed (Student-confirmed) |
| U6 | Enlarged `320 × 380` panel background blocked camera input, including spaces between buttons | Passed (Student-confirmed) |
| U7 | All 5 presets, selected-state feedback, orbit, zoom (`0.45–2.5`), and normal zero-error Console behavior remained operational | Passed (Student-confirmed) |

> **Scope of Runtime Evidence:** All `31/31` runtime results above are manual student observations in Unity Editor on Windows. Automated tests, profiler/FPS measurements, injected mid-construction exception rollback tests, and browser/WebGL runtime tests were not performed in Task 4.5.

---

## 17. Suggested Hands-on Experiments (Optional Student Exploration)

1. **Verifying Persistent Asset Safety:** In Play Mode, select `Crimson Red`, then click `Assets/Materials/Module2/M_ChassisShell.mat` in the Project window. Observe that the disk asset's `_BaseColor` is still silver-gray `(0.84, 0.84, 0.85)`, while `Cube.007`'s `MeshRenderer` shows `M_ChassisShell (Runtime Clone)`.
2. **Observing PBR Lighting Response Across Dark vs. Light Albedo:** Compare `Graphite Black` (`#30343B`) against `Original White` while orbiting around the top frame and side shroud: notice specular highlights remain crisp (`_Smoothness = 0.52`, `_Metallic = 0.12`) even as diffuse albedo darkens.
3. **Testing Drag-Boundary Input Isolation:** Start a left-button drag on a color button and drag onto the 3D viewport (camera must stay still); then start an orbit drag on the 3D viewport and cross onto the panel (orbit must cancel immediately).

---

## 18. Known Limitations and Deferred Work

- **Single Customization Group & Fixed Palette:** Only `M_ChassisShell` (8 verified slots) is customized via 5 fixed presets rather than an arbitrary color picker; trim (`Material.002`), rear PCIe bracket (`M_RearPcieBracket`), and internal components are intentionally excluded.
- **No Advanced PBR Controls:** Metallic, Smoothness, Emission, and transparency controls are deferred optional features (`FR-M2-06`).
- **Fixed `CameraTarget` & Close-Up Overlay Overlap:** Zooming close (`r = 0.45`) or orbiting may cause the rendered PC case to overlap the center-left overlay panel; camera framing is preserved intentionally.
- **Single-Scene Editor Workflow & Minor Helper Notes:** `Module2CustomizationSetup.cs` uses `FindObjectsByType` under the project's single-scene workflow (`Module2Scene.unity` only), and `ApplyCustomizationLayoutRefinement()` invokes `LayoutRebuilder.ForceRebuildLayoutImmediate()` even on no-op runs (without dirtying the scene). Deliberately injected mid-construction exception rollback was not separately runtime-tested.
- **Scene Regeneration Conflict:** Running `Module2SceneSetup.cs` (`Create Inspection Scene`) would overwrite `MaterialCustomizationManager`, `CustomizationCanvas`, and `EventSystem` in `Module2Scene.unity`.
- **Browser / WebGL / Iframe Verification (Deferred to Tasks 4.6–4.8):** uGUI responsive layout, browser pointer/wheel input inside an iframe, and WebGL compilation/rendering of `Prethesis/URP Lit Double Sided` (`#pragma target 3.0` + `VFACE`) remain unverified until the Web Build and browser tests.
- **Inherited Task 4.3/4.4 Limitations:** Extreme yaw input (> `180°`) shortest-path `Mathf.LerpAngle` behavior, static cached product bounds (restarting Play Mode after Inspector edits), heuristic scroll fallback (`120f`), and per-frame `[-5, +5]` scroll clamping remain documented.

---

## 19. Conceptual Knowledge Check & Separate Answer Key

### Questions
1. Why does `MaterialCustomizationController` create one managed runtime clone via `new Material(original)` instead of mutating `sharedMaterial` directly or accessing `renderer.material` on all 8 chassis renderers?
2. Why should we **not** convert `new Color32(0x30, 0x34, 0x3B, 0xFF)` with `.linear` before calling `SetColor("_BaseColor", color)` in Unity's Linear color space?
3. Why did we avoid using `MaterialPropertyBlock` for this chassis configurator in URP?
4. Why does `OrbitCameraController` use `EventSystem.current.RaycastAll` with the live `Mouse.current.position` instead of relying only on `EventSystem.current.IsPointerOverGameObject()`?
5. Why must `M_ChassisShell`'s runtime clone keep the `Prethesis/URP Lit Double Sided` shader instead of switching back to standard `Universal Render Pipeline/Lit`?

### Separate Answer Key
1. Mutating `sharedMaterial` affects all renderers sharing that material and can persist unintended asset edits in the Unity Editor; accessing `renderer.material` allocates 8 separate duplicate clones. Creating one managed clone per distinct material leaves the original `.mat` asset untouched, shares one instance across all 8 renderers, and enables deterministic cleanup in `OnDestroy()`.
2. For non-HDR `[MainColor]` properties like `_BaseColor`, Unity expects an sRGB `Color` in `Material.SetColor` and performs the sRGB-to-Linear conversion automatically when uploading to the GPU; calling `.linear` manually applies a duplicate conversion and overly darkens the swatch.
3. In URP, `MaterialPropertyBlock` breaks **SRP Batcher** compatibility on affected renderers, and per-renderer overrides are unnecessary when all 8 chassis renderers share one uniform chassis color.
4. Depending on `Update()` execution order between `InputSystemUIInputModule` and `OrbitCameraController`, `IsPointerOverGameObject()` can reflect previous-frame pointer state; `RaycastAll` with the live mouse position evaluates exact current-frame UI hits while reducing avoidable per-frame allocations by reusing `PointerEventData` and the results list.
5. `Cube.007`'s outer top frame has inverted vertex normals in the source FBX; `Prethesis/URP Lit Double Sided` flips `normalWS` via `IS_FRONT_VFACE` so overhead studio lights illuminate the top frame correctly in every customized color.
