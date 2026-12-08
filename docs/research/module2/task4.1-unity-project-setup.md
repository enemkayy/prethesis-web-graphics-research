# Module 2 Research Notes — Task 4.1: Unity Environment & Project Setup

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Phase & Task:** Phase 4 – Task 4.1
- **Technologies:** Unity 6.6 (`6000.6.3f1`), Universal Render Pipeline (URP `17.6.0`), Input System Package (`1.20.0`), C# / `.NET Standard 2.1`, Visual Studio Integration (`2.0.28`)
- **Date Verified:** 2026-12-08
- **Status:** Completed (`[x]`) — environment, Visual Studio integration, Play Mode, and Git ignore rules verified; Web platform Build Profile selection and Web build deferred to Task 4.6

---

## 1. Task Objectives

The objective of **Task 4.1** is to establish and verify a clean, reproducible Unity development foundation for Module 2 before writing custom C# scripts or building the inspection scene:

1. Verify the installed Unity Editor version, Web Build Support module (`WebGLSupport`), External Script Editor setup, and project directory structure (`unity-projects/module2-viewer/`).
2. Inspect the generated Unity project configuration (`Assets/`, `Packages/`, `ProjectSettings/`), Universal Render Pipeline (URP) setup, New Input System setup, and initial test scene (`SampleScene.unity`, `TestCube`, `TestMaterial.mat`) read-only.
3. Verify Git source-control tracking and `.gitignore` behavior (ensuring `Assets/`, `.meta` files, `Packages/`, and `ProjectSettings/` are trackable while caches and IDE artifacts are ignored, with zero nested `.git` repositories).
4. Record core Unity Editor and rendering concepts to support subsequent C# implementation tasks and Chapters 3–4 of the pre-thesis report.

---

## 2. Verified Development Environment

The following configuration was collected from the student's environment and independently verified against local files and disk paths:

| Environment Item | Confirmed Value | Verification Source |
|---|---|---|
| **Operating System** | Windows | Host OS environment |
| **Unity Editor Version** | Unity 6.6 (`6000.6.3f1`, revision `45d8eee7de74`) | `ProjectSettings/ProjectVersion.txt`, `Unity.exe` `ProductVersion` |
| **Unity Executable** | `E:\Program Files\Unity Editors\6000.6.3f1\Editor\Unity.exe` | Verified present on disk (`Test-Path` = `True`) |
| **Web Build Support** | Installed (`PlaybackEngines\WebGLSupport`) | Verified `UnityEditor.WebGL.Extensions.dll`, `WebGLPlayerBuildProgram.exe`, `BuildTools/`, `Variations/` |
| **Unity Source Project Path** | `unity-projects/module2-viewer/` | Verified directory layout (`projectName: module2-viewer`) |
| **Project Template** | Universal 3D (`com.unity.template.urp-blank@17.2.6`) | `ProjectSettings/ProjectSettings.asset` (line 266) |
| **Rendering Pipeline** | Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`) | `Packages/manifest.json`, `Packages/packages-lock.json`, `GraphicsSettings.asset` |
| **Input System** | `com.unity.inputsystem` `1.20.0`; `activeInputHandler: 1` (Input System Package (New) only) | `Packages/manifest.json`, `ProjectSettings/ProjectSettings.asset` (line 897) |
| **API Compatibility Level** | `.NET Standard 2.1` (`apiCompatibilityLevel: 6`) | `ProjectSettings/ProjectSettings.asset` (line 895) |
| **Scripting Backend (Standalone)** | Mono (default; only `Android: 1` override present) | `ProjectSettings/ProjectSettings.asset` (lines 802–803) |
| **Color Space** | Linear (`m_ActiveColorSpace: 1`) | `ProjectSettings/ProjectSettings.asset` (line 49) |
| **External Script Editor** | Visual Studio (`com.unity.ide.visualstudio` `2.0.28`, `.vsconfig`) | `Packages/manifest.json`, `unity-projects/module2-viewer/.vsconfig` |
| **Serialization & VCS Mode** | Force Text (`m_SerializationMode: 2`), Visible Meta Files | `ProjectSettings/EditorSettings.asset`, `ProjectSettings/VersionControlSettings.asset` |
| **AI Coding Agent Context** | Antigravity standalone application (outside IDE) | User-reported workflow environment |

> **Note on Quality Settings (`QualitySettings.asset`):** Two quality tiers are configured by the template: `Mobile` (index `0`, `Mobile_RPAsset`, `m_RenderScale: 0.8`, Forward renderer) and `PC` (index `1`, `PC_RPAsset`, `m_RenderScale: 1.0`, Forward+ renderer with `ScreenSpaceAmbientOcclusion`). Under `m_PerPlatformDefaultQuality`, `Standalone` maps to `1` (`PC`), whereas `WebGL` maps to `0` (`Mobile`). This difference must be evaluated during Task 4.6 (Web Build).

---

## 3. Unity Project Structure

A Unity project separates **authoritative source/configuration folders** (committed to Git) from **regenerable caches and IDE artifacts** (excluded via `.gitignore`):

```text
unity-projects/module2-viewer/
├── Assets/                          # Tracked: scenes, materials, settings, input actions, scripts (+ .meta files)
│   ├── InputSystem_Actions.inputactions
│   ├── Materials/
│   │   └── TestMaterial.mat
│   ├── Scenes/
│   │   └── SampleScene.unity
│   ├── Settings/                    # URP pipeline/renderer assets & Volume profiles
│   └── TutorialInfo/                # Template readme script & editor UI assets
├── Packages/                        # Tracked: package dependencies & exact resolved lockfile
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/                 # Tracked: Editor, Graphics, Quality, Input, Player, Build settings
├── Library/                         # Ignored: imported asset cache & compiled script assemblies (rebuilt automatically)
├── Temp/                            # Ignored: transient build/session files & UnityLockfile while Editor is open
├── Logs/                            # Ignored: Editor and package manager logs
├── UserSettings/                    # Ignored: personal window layouts & search indices
├── Assembly-CSharp.csproj           # Ignored: generated C# project file for IDE
├── Assembly-CSharp-Editor.csproj    # Ignored: generated Editor C# project file for IDE
├── module2-viewer.slnx              # Ignored: Unity 6.6 generated XML solution file (*.slnx)
└── .vsconfig                        # Tracked: documents required Visual Studio workload for reproducibility
```

### Why `.meta` Files Are Mandatory in Unity
Unity does not link assets by file path alone. Every asset and folder under `Assets/` has a paired `.meta` file containing a unique **GUID** (for example, `TestMaterial.mat.meta` stores `guid: 96713ec45ee675949b601706cbb00175`, which `SampleScene.unity` references on `TestCube`'s `MeshRenderer`). Deleting or omitting `.meta` files causes Unity to regenerate new GUIDs on another machine, breaking material, prefab, script, and scene references.

---

## 4. Unity Editor Fundamentals & Core Concepts

### 4.1. Unity Editor Workspace Panels
- **Hierarchy:** Tree of all active and inactive `GameObject` instances in the currently loaded scene (`SampleScene`).
- **Scene View:** Interactive 3D editor viewport used to inspect, translate, rotate, scale, and frame objects without running game logic.
- **Game View:** Simulated runtime output rendered from active `Camera` components (what the player or Web user actually sees).
- **Inspector:** Property editor displaying all `Component` attachments, serialized fields, and material/asset settings for the current selection.
- **Project Window:** Browser for persistent assets stored on disk inside `Assets/` and `Packages/`.
- **Console:** Diagnostic stream for C# compiler errors, runtime exceptions, warnings, and `Debug.Log()` messages.
- **Play Mode vs. Edit Mode:** Entering **Play Mode** starts the runtime simulation loop (`Awake`, `Start`, `Update`, `LateUpdate`, physics). Ordinary scene-object changes made in the Inspector during Play Mode (such as `Transform` edits on `TestCube`) are generally reverted when exiting Play Mode, whereas direct modifications to persistent assets on disk—such as shared `.mat` Material assets, `ScriptableObject` assets, or Prefab assets—may remain persisted after exiting Play Mode.

### 4.2. Scene, GameObject, Component, and Transform
Unity follows a **Composition over Inheritance** architecture:
- **Scene (`SampleScene.unity`):** A serialized container of root `GameObject` hierarchies and scene-level lighting/occlusion/navigation settings.
- **`GameObject`:** An empty entity container (by itself it has no mesh, camera, or behavior). Its capabilities come from attached **Components**.
- **`Component`:** Modular functional blocks attached to a `GameObject`—such as `MeshFilter` (geometry reference), `MeshRenderer` (draws geometry with a `Material`), `BoxCollider` (collision shape), `Camera`, `Light`, or custom `MonoBehaviour` C# scripts.
- **`Transform`:** Every `GameObject` has exactly one `Transform` storing `localPosition`, `localRotation` (Quaternion internally, Euler degrees in Inspector), and `localScale`, plus parent-child hierarchy links.
- **Coordinate Conventions:** Unlike Module 1—which adopts a **right-handed** coordinate convention common in WebGL/OpenGL examples (`-Z` forward into the screen)—Unity uses a **left-handed Y-up world-space convention** (`+X` right, `+Y` up, `+Z` forward). By contrast, Unity's **camera-space (view-space)** convention follows OpenGL's right-handed **`-Z` forward** layout (`Camera.worldToCameraMatrix` negates Z), so an unrotated `Main Camera` points along world `+Z` while objects in front of it have negative Z in camera space.

#### Verified `SampleScene.unity` Hierarchy
Read-only inspection of `Assets/Scenes/SampleScene.unity` (`SceneRoots`) confirms four root GameObjects:
1. **`Main Camera`:** `Transform` at `(0, 0, -4)`, rotation `(0, 0, 0)`; `Camera`, `AudioListener`, `UniversalAdditionalCameraData`.
2. **`Directional Light`:** `Transform` at `(0, 0, 0)`, Euler hint `(100, 0, 0)`; `Light` (Directional, intensity `1`, `5000 K`, soft shadows), `UniversalAdditionalLightData`.
3. **`Global Volume`:** `Transform` at `(0, 0, 0)`; URP `Volume` (`m_IsGlobal: 1`, `weight: 1`) linked to `Assets/Settings/SampleSceneProfile.asset` (Neutral Tonemapping, Bloom `0.25`, Vignette `0.2`, MotionBlur disabled).
4. **`TestCube`:** `Transform` at `(0, 0, 0)`, scale `(1, 1, 1)`; `MeshFilter` (built-in `Cube` mesh), `MeshRenderer` (assigned `TestMaterial.mat`), `BoxCollider` (`Size: (1, 1, 1)`).

### 4.3. Camera and Perspective Projection
In `SampleScene.unity`, `Main Camera` (`Tag: MainCamera`) is configured with:
- **Projection:** Perspective (`orthographic: 0`), meaning apparent size decreases with distance from the camera (matching the perspective projection matrix implemented manually in Module 1).
- **Field of View (Vertical FOV):** `60°` (`field of view: 60`).
- **Clipping Planes:** `near clip plane: 0.3` and `far clip plane: 1000`. Geometry closer than `0.3` units or farther than `1000` units is clipped; keeping `near` as large as practical preserves depth-buffer precision.
- **Placement:** Positioned at `(0, 0, -4)` looking along world `+Z` toward `TestCube` centered at `(0, 0, 0)`—meaning the camera is **4 units away from the center of `TestCube`** (and `3.5` units from the front face of the `1×1×1` cube at `z = -0.5`).
- **URP Camera Data:** `UniversalAdditionalCameraData` has `m_RenderPostProcessing: 1` and `m_ClearDepth: 1`.

### 4.4. URP and Basic PBR Material Concepts
- **Universal Render Pipeline (URP `17.6.0`):** Unity's Scriptable Render Pipeline (SRP) designed to scale across desktop, mobile, and web targets with single-pass forward/forward+ lighting, SRP Batcher optimization, and integrated post-processing (`Volume` profiles).
- **Linear Color Space (`m_ActiveColorSpace: 1`):** Lighting and physically based shading math are computed in linear light intensity space and converted to sRGB for display, providing more physically motivated light intensity addition and specular response than gamma-space blending.
- **Physically Based Rendering (`Universal Render Pipeline/Lit`):** Inspected `Assets/Materials/TestMaterial.mat` uses the URP Lit shader (`_WorkflowMode: 1`, Metallic workflow; `_Surface: 0`, Opaque):
  - **`_BaseColor` (Albedo):** `{r: 0.14509805, g: 0.3882353, b: 0.92156863, a: 1}` (a blue diffuse/base surface reflectance color).
  - **`_Metallic` (`0`):** Controls whether the surface behaves as a dielectric/non-metal (`0`, e.g., painted plastic or matte chassis) or conductor/metal (`1`, tinted specular reflections, minimal diffuse albedo).
  - **`_Smoothness` (`0.5`):** Controls microsurface roughness (`0` = rough/broad highlight, `1` = mirror-smooth/sharp highlight).
  - **`_EmissionColor` (`0, 0, 0, 1`):** Controls self-illumination (unused on `TestMaterial`).

### 4.5. New Input System (`com.unity.inputsystem` `1.20.0`)
- `ProjectSettings/ProjectSettings.asset` sets `activeInputHandler: 1`, meaning **only** the new **Input System Package (`UnityEngine.InputSystem`)** is active.
- Legacy API calls from `UnityEngine.Input` (such as `Input.GetAxis("Mouse X")` or `Input.GetMouseButton(0)`) will throw an `InvalidOperationException` unless `activeInputHandler` is set to `Both (2)` or `Old (0)`.
- Consequently, Module 2 camera and zoom scripts (Tasks 4.3–4.4) must use `UnityEngine.InputSystem` (for example `Mouse.current` or an `InputAction` / `InputSystem_Actions.inputactions` asset).
- The template also generated `Assets/InputSystem_Actions.inputactions` and registered it in `EditorBuildSettings.asset` as the project-wide input actions asset.

---

## 5. Unity Source Control Strategy & Git Verification

### 5.1. Verification Results (`git status` & `git check-ignore`)
Read-only Git inspections were executed against the repository root:

- **Nested `.git` Check:** `Get-ChildItem -Recurse -Filter ".git"` found only the root repository `.git`; no nested `.git` folder exists inside `unity-projects/module2-viewer/`.
- **`.meta` Pairing Check:** Scripted check of every file and directory under `unity-projects/module2-viewer/Assets/` returned **0 missing `.meta` files**.
- **File Size Check:** The largest untracked source asset is `Assets/InputSystem_Actions.inputactions` (`41,005` bytes). No large binary caches or Web build artifacts are untracked.
- **Ignored Directories & IDE Files Verified (`git status -uall` & `git check-ignore -v`):**
  - `Library/` → ignored by `.gitignore:4:[Ll]ibrary/`
  - `Temp/` (including `Temp/UnityLockfile`) → ignored by `.gitignore:5:[Tt]emp/`
  - `Logs/` → ignored by `.gitignore:7:[Ll]ogs/`
  - `UserSettings/` → ignored by `.gitignore:8:[Uu]ser[Ss]ettings/`
  - `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj` → ignored by `.gitignore:11:*.csproj`
  - `module2-viewer.slnx` → ignored by `.gitignore:14:*.slnx` (added under the approved Unity 6.6 `.gitignore` policy)
  - `Obj/` → matches `.gitignore:6:[Oo]bj/` (not yet generated)
- **Intentionally Tracked IDE Environment Descriptor:**
  - `unity-projects/module2-viewer/.vsconfig` (`96` bytes) is kept trackable in Git (not ignored) because it documents the required Visual Studio workload (`Microsoft.VisualStudio.Workload.ManagedGame`) and improves environment reproducibility for contributors opening the project in Visual Studio.
- **Tracked Unity Source Folders Verified:** `Assets/` (with paired `.meta` files), `Packages/`, and `ProjectSettings/` remain visible and trackable in `git status -uall`.

---

## 6. Verification Record: User-Observed vs. Agent-Verified

To preserve strict experimental honesty (`AGENTS.md` §4.4 and §6.5), results observed by the student in the Unity Editor and Visual Studio are separated from checks executed directly by the AI agent:

### 6.1. User-Observed Results (Reported by Student)
- Created and opened `unity-projects/module2-viewer/` in Unity `6000.6.3f1` with the Universal 3D (URP) template and Visual Studio configured as External Script Editor.
- Created `TestCube`, explored `Transform`, configured `Main Camera`, created and applied the blue URP/Lit `TestMaterial`, and explored basic PBR properties.
- **Visual Studio Integration Check:** Successfully opened `Assets/TutorialInfo/Readme.cs` from Unity in Visual Studio; Visual Studio loaded the `module2-viewer` project, recognized Unity API references, and displayed `"No issues found"`.
- **Play Mode & Console Check:** Entered Play Mode in `SampleScene` and rendered `TestCube` with the blue URP/Lit `TestMaterial` applied; Unity Console showed zero errors, warnings, and messages (reported prior to final check and confirmed during final verification).
- **Build Profiles Window Check:** Opened the **Build Profiles** window (`File → Build Profiles`); no custom build profiles have been created yet, the Web platform was not explicitly inspected inside the Build Profile selection dialog, and no Web build has been performed.

### 6.2. Agent-Verified Results (Executed Read-Only on Filesystem & CLI)
- Confirmed Unity binary (`E:\Program Files\Unity Editors\6000.6.3f1\Editor\Unity.exe`, `ProductVersion: 6000.6.3f1_45d8eee7de74`) and `PlaybackEngines\WebGLSupport` directory exist on disk.
- Verified `ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/*.asset`, `QualitySettings.asset`, `SampleScene.unity`, `TestMaterial.mat`, and `Assets/Settings/*` configurations.
- Verified `0` missing `.meta` files in `Assets/`, `0` nested `.git` directories, reasonable file sizes (`≤ 41 KB`), and updated `.gitignore` behavior via `git check-ignore -v` and `git status -uall`: `module2-viewer.slnx`, `*.csproj`, `Library/`, `Temp/`, `Logs/`, and `UserSettings/` are ignored, while `.vsconfig`, `Assets/` (+ `.meta`), `Packages/`, and `ProjectSettings/` remain trackable.

---

## 7. Remaining Limitations & Unverified Conditions

1. **Web Platform Target Selection & Quality Tier Discrepancy (Deferred to Task 4.6):** In `File → Build Profiles`, the Web platform was not explicitly inspected or switched to, and no Web build has been executed yet. In `QualitySettings.asset`, `WebGL` defaults to quality level `0` (`Mobile_RPAsset`, `m_RenderScale: 0.8`, Forward, no SSAO), whereas `Standalone` Editor Play Mode uses `1` (`PC_RPAsset`, `m_RenderScale: 1.0`, Forward+, SSAO enabled). This difference—alongside WebGL compression (`webGLCompressionFormat: 0`, `webGLDecompressionFallback: 0`) and GitHub Pages hosting headers—must be investigated during Task 4.6.
2. **Custom Module 2 Scripts & Scene Assets:** Orbit camera, bounded zoom, desktop PC case reference geometry, and PBR UI customization belong to Tasks 4.2–4.5 and were not created in Task 4.1.

---

## 8. Relevance to Pre-Thesis Report (Chapters 3 & 4)

- **Chapter 3 (System Design & Implementation Methodology):**
  - Contrasts **Module 1** (low-level manual initialization of `<canvas>`, WebGL 2.0 context, GLSL ES 3.0 shaders, and bespoke matrix math) against **Module 2** (engine-driven architecture using Unity `6000.6.3f1`, component composition, pre-configured URP `17.6.0` rendering pipeline, built-in Linear PBR Lit shader, and declarative `InputSystem` event/action abstractions).
  - Documents architectural boundaries: `unity-projects/module2-viewer/` as the reproducible source project vs. `modules/module2-graphical-application/` as the static Web build target.
- **Chapter 4 (Implementation Findings, Testing & Evaluation):**
  - Records early tooling and configuration findings: Unity 6.6's transition to `.slnx` solution files requires adding `*.slnx` to `.gitignore` alongside `*.sln`, while keeping `.vsconfig` tracked documents required IDE workloads; additionally, URP templates map Desktop vs. WebGL targets to different default Render Pipeline assets (`PC_RPAsset` vs. `Mobile_RPAsset`), directly informing rendering fidelity checks in Task 4.6.

---

## 9. Safe Hands-on Experiments (Optional Student Exploration)

These quick, non-destructive experiments require **no permanent edits** (remember to undo or avoid saving `SampleScene` if testing in Edit Mode):

1. **Inspecting Play Mode vs. Edit Mode State Persistence:**
   - *Action:* Enter **Play Mode** in Unity, select `TestCube` in **Hierarchy**, change `Transform → Position Y` to `1.5` in the **Inspector**, then exit **Play Mode**.
   - *Expected Result:* While playing, the cube moves upward in **Game View**; the moment you exit Play Mode, `Position Y` snaps back to `0`.
   - *Why:* Unity serializes scene hierarchy changes only in Edit Mode; Play Mode operates on an in-memory runtime copy of scene objects (though direct edits to persistent disk assets such as `.mat` Materials or `ScriptableObject` assets can still persist after exiting Play Mode).
2. **Observing PBR Metallic vs. Smoothness Response (Temporarily):**
   - *Action:* Select `Assets/Materials/TestMaterial` in **Project**, watch `TestCube` in **Scene View** while dragging **Metallic** from `0` to `1` and **Smoothness** from `0.5` to `0.95`, then reset them back to `0` and `0.5` (note: Material asset changes persist even in Play Mode—always restore or discard!).
   - *Expected Result:* Increasing `Metallic` shifts highlights from white dielectric specular to blue-tinted metallic reflection and darkens diffuse scattering; increasing `Smoothness` sharpens the directional light highlight.
   - *Why:* Under URP Lit's physically based BRDF in Linear color space, metals absorb diffuse light and tint Fresnel reflections using `_BaseColor`, while smoothness tightens the microfacet normal distribution.
3. **Verifying Quality Tier Mapping (`PC` vs. `Mobile`):**
   - *Action:* Open `Edit → Project Settings → Quality` and compare the active checkmarks in the `Standalone` column (`PC`) vs. the `WebGL` column (`Mobile`), inspecting `Render Scale` on `Mobile_RPAsset` (`0.8`) vs. `PC_RPAsset` (`1.0`).
   - *Expected Result:* You will see why a scene rendered in the Windows Editor looks sharper than an unadjusted WebGL build by default.

---

## 10. Knowledge Check & Answer Key

### Questions
1. Why must every file and folder inside `unity-projects/module2-viewer/Assets/` be committed together with its paired `.meta` file?
2. How do Unity's world-space and camera-space coordinate conventions compare with the right-handed coordinate convention adopted in Module 1?
3. Why does `SampleScene.unity` still work with `activeInputHandler: 1` right now, and what will happen in Task 4.3 if we write `Input.GetMouseButton(0)` in a new C# script?
4. Why is `Library/` safe to exclude in `.gitignore` while `Packages/packages-lock.json` and `ProjectSettings/` must be tracked?
5. Based on `QualitySettings.asset`, what subtle visual difference can occur between testing in the Windows Unity Editor and exporting a WebGL build with default settings?

### Separate Answer Key
1. Unity references assets (materials, scenes, scripts, prefabs) via the **GUID** stored inside each `.meta` file rather than by filename alone. Missing `.meta` files force Unity to generate new GUIDs, breaking links across `SampleScene.unity` and prefabs.
2. Unity uses a **left-handed Y-up** world-space convention (`+X` right, `+Y` up, `+Z` forward—so `Main Camera` at `(0, 0, -4)` looks along world `+Z` toward the origin), whereas its **camera-space (view-space)** uses OpenGL's right-handed **`-Z` forward** convention (`worldToCameraMatrix` negates Z). By comparison, Module 1 explicitly adopts a **right-handed Y-up** world/view convention (`-Z` forward into the screen).
3. Currently `SampleScene` has no custom gameplay/camera scripts reading input. Because `activeInputHandler: 1` enables **Input System Package (New) only**, calling legacy `UnityEngine.Input` APIs like `Input.GetMouseButton(0)` throws an `InvalidOperationException` at runtime; scripts must use `UnityEngine.InputSystem`.
4. `Library/` is a machine-local cache derived deterministically from `Assets/`, `Packages/`, and `ProjectSettings/` and can be gigabytes in size; Unity rebuilds it automatically. In contrast, `packages-lock.json` pins exact package versions (e.g., URP `17.6.0`, Input System `1.20.0`) and `ProjectSettings/` stores render pipeline, input, quality, and build configurations.
5. In `QualitySettings.asset`, `Standalone` defaults to the `PC` tier (`PC_RPAsset`, `RenderScale = 1.0`, Forward+, SSAO enabled), whereas `WebGL` defaults to `Mobile` (`Mobile_RPAsset`, `RenderScale = 0.8`, Forward, SSAO disabled), causing lower render resolution and different lighting/AO appearance unless configured intentionally.

### Concepts to Review Before Task 4.2
- Hierarchical parent-child `Transform` relationships in Unity (local vs. world space, pivot/root empty `GameObject` for grouping a composite PC case).
- Unity primitives (`Cube`, `Cylinder`, `Quad`) and how `MeshFilter` + `MeshRenderer` + `Material` slots work.
- Three-point / studio lighting concepts (`Directional Light`, `Point Light` or `Spot Light`, URP ambient/environment lighting) for inspecting a dark/metallic desktop PC case cleanly.
