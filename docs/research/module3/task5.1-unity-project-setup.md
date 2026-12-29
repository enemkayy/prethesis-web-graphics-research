# Phase 5 – Task 5.1: Unity Environment Verification and Project Setup

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.1
- **Development Branch:** `feature/phase5-module3-webgame`
- **Target Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, Universal Render Pipeline (URP `17.6.0`), Input System Package (`1.20.0`), C# / `.NET Standard 2.1`, Visual Studio Community 2026 (`com.unity.ide.visualstudio` `2.0.28`)
- **Last Updated:** 2026-12-20
- **Status:** Completed (`[x]`) — Independent Unity project (`unity-projects/module3-game/`) created by the student, Play Mode & Console verification confirmed by the student, and project settings, scene serialization, `.meta` pairing, and Git ignore rules independently audited by the agent.

---

## 1. Research Objectives and Scope

### 1.1. Research Objectives

Task 5.1 establishes a clean, independent, and reproducible Unity development foundation for **Module 3 – Web Games** before implementing the interactive workspace room or gameplay scripts:

1. Audit the repository state, branch isolation, `.gitignore` rules, Module 3 placeholder page, portal route (`#/module3`), and GitHub Pages deployment workflow.
2. Verify the local Unity development environment (Unity Hub, Unity Editor `6000.6.3f1`, `WebGLSupport` module, Visual Studio integration, and host hardware/storage).
3. Select and justify a consistent Unity technology stack aligned with Module 2 while maintaining strict project independence (`unity-projects/module3-game/`).
4. Provide a repeatable, beginner-friendly manual setup procedure for creating the project and validating minimal rendering, lighting, C# compilation, and Play Mode execution.
5. Document foundational Unity and game-loop concepts that underpin subsequent first-person navigation, collision, and raycast interaction tasks.

### 1.2. Scope Boundaries

- **In Scope (Task 5.1):**
  - Repository and local environment verification.
  - Creating the independent Unity source project at `unity-projects/module3-game/` using the **Universal 3D (URP)** template.
  - Verifying External Script Editor integration (Visual Studio), Input System configuration, and minimal initial scene rendering/lighting/C# compilation in Play Mode.
  - Verifying Git tracking behavior for `Assets/` (with `.meta` files), `Packages/`, and `ProjectSettings/` versus ignored caches and IDE files.
- **Out of Scope / Deferred to Later Tasks:**
  - Constructing the single-room study/workspace environment and importing or building furniture assets (**Task 5.2**).
  - Implementing WASD character movement (**Task 5.3**).
  - Implementing first-person mouse-look camera controls and pointer lock (**Task 5.4**).
  - Configuring `BoxCollider` room perimeter boundaries (**Task 5.5**).
  - Implementing `Physics.Raycast()` object selection, movement, rotation, and placement (**Task 5.6**).
  - Exporting the Unity Web build to `modules/module3-webgame/` (**Task 5.7**).
  - Integrating the exported build into the Web Portal `#/module3` and testing browser gameplay/compatibility (**Tasks 5.8–5.9**).

---

## 2. Verified Environment Information

### 2.1. Repository Preflight Audit (Agent-Verified)

Inspected directly from the local repository on `2026-12-16`:

| Audit Item | Verified State |
|---|---|
| **Current Git Branch** | `feature/phase5-module3-webgame` |
| **HEAD Commit** | `cebcc30` (`Merge pull request #9 from enemkayy/fix/github-pages-deployment`) |
| **Working Tree (Pre-Task)** | Clean (`git status --short` empty before Task 5.1 edits) |
| **Phase 4 Status (`TASKS.md`)** | All 8 Module 2 tasks marked completed (`[x]`) |
| **Phase 5 Status (`TASKS.md`)** | Task 5.1 marked in progress (`[/]`); Tasks 5.2–5.9 unchecked (`[ ]`) |
| **`unity-projects/module3-game/`** | Does **not** exist yet (`Test-Path` = `False`); only `unity-projects/module2-viewer/` exists |
| **Module 3 Placeholder** | `modules/module3-webgame/index.html` present and intact (standalone placeholder page) |
| **Portal Route (`js/router.js`)** | `#/module3` mapped to `./modules/module3-webgame/index.html` |
| **`.gitignore` Rules** | Globally ignores `[Ll]ibrary/`, `[Tt]emp/`, `[Oo]bj/`, `[Ll]ogs/`, `[Uu]ser[Ss]ettings/`, `[Mm]emory[Cc]aptures/`, `.vs/`, `*.csproj`, `*.unityproj`, `*.sln`, `*.slnx`, `*.suo`, `*.user`; preserves `Build/` and `.vsconfig` |
| **Deployment Workflow (`.github/workflows/deploy-pages.yml`)** | Stages entire `modules/` directory (including `modules/module3-webgame/index.html` in `required_files`) and explicitly excludes `unity-projects/` in `excluded_paths` |

> **Note on `.gitignore` for Future Web Builds (Task 5.7):** `.gitignore` currently contains two Module 2–specific lines for Unity Web Burst artifacts (`/unity-projects/module2-viewer/Data/Plugins/lib_burst_generated.cpp` and `.wasm`). Those are not triggered during Task 5.1, but if equivalent Burst artifacts are generated under `unity-projects/module3-game/Data/Plugins/` during Task 5.7, `.gitignore` should be reviewed and updated with approval at that stage.

### 2.2. Local Development Machine & Toolchain Audit (Agent-Verified)

| Environment Item | Verified Value | Verification Source |
|---|---|---|
| **Operating System** | Microsoft Windows 11 Home (64-bit, `10.0.26300`) | `Win32_OperatingSystem` |
| **CPU** | 11th Gen Intel Core i5-11400H @ 2.70 GHz (6 cores / 12 threads) | `Win32_Processor` |
| **System RAM** | ~24 GB installed (`24,939,832` KB visible; `10,374,748` KB free at audit) | `Win32_OperatingSystem` |
| **GPUs** | NVIDIA GeForce RTX 3050 Ti Laptop GPU (~4 GB VRAM, driver `32.0.16.1692`) + Intel UHD Graphics (driver `30.0.100.9864`) | `Win32_VideoController` |
| **Available Storage** | `D:\` (workspace): `216.73` GiB free · `E:\` (Unity/VS): `87.68` GiB free · `C:\`: `62.22` GiB free | `Get-PSDrive` |
| **Unity Hub** | `3.22.2` (`E:\Program Files\Unity Hub\Unity Hub.exe`) | File `VersionInfo` |
| **Unity Editor** | Unity `6000.6.3f1` (`6000.6.3f1_45d8eee7de74`) at `E:\Program Files\Unity Editors\6000.6.3f1\Editor\Unity.exe` | File `VersionInfo` |
| **Web Build Support** | Installed (`Editor\Data\PlaybackEngines\WebGLSupport` with `UnityEditor.WebGL.Extensions.dll`, `WebGLPlayerBuildProgram.exe`, `BuildTools/`, `Variations/`) | Directory listing |
| **Visual Studio IDE** | Visual Studio Community 2026 (`18.10.12224.181`) at `E:\Program Files\Microsoft Visual Studio\2026\Community` | `vswhere.exe` |
| **VS Game Dev Workload** | `Microsoft.VisualStudio.Workload.ManagedGame` installed | `vswhere.exe -requires` |
| **.NET SDK** | `10.0.401` | `dotnet --version` |

### 2.3. Verified Module 2 Reference Stack

Inspected from `unity-projects/module2-viewer/ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, and `docs/research/module2/task4.1-unity-project-setup.md`:

- **Unity Editor:** `6000.6.3f1 (45d8eee7de74)`
- **Template:** Universal 3D (`com.unity.template.urp-blank@17.2.6`)
- **Rendering Pipeline:** `com.unity.render-pipelines.universal` `17.6.0`
- **Input System:** `com.unity.inputsystem` `1.20.0` (`activeInputHandler: 1` — New Input System only)
- **IDE Integration:** `com.unity.ide.visualstudio` `2.0.28` + `.vsconfig`
- **Color Space / API Level:** Linear (`m_ActiveColorSpace: 1`) / `.NET Standard 2.1`

---

## 3. Technology Selection and Rationale

Module 3 will reuse the exact verified toolchain from Module 2—**Unity `6000.6.3f1`**, **Universal Render Pipeline (URP)**, and the **New Input System (`UnityEngine.InputSystem`)**—inside a **brand-new, independent Unity project** (`unity-projects/module3-game/`).

### Rationale for Stack Consistency Across Modules 2 and 3

1. **Controlled Cross-Module Comparison:** Keeping the engine version, rendering pipeline, and input framework constant isolates the research variables between Module 2 (object-centric inspection and PBR customization) and Module 3 (first-person locomotion, collision boundaries, and raycast spatial interaction) rather than confounding findings with engine or pipeline differences.
2. **Direct Reuse of Verified Web Build Lessons:** Module 2 (Task 4.6) already verified `WebGLSupport` (`IL2CPP` + Emscripten + WebAssembly 2023 + WebGL 2.0), Unity 6 Build Profile override behavior (`m_PlayerSettingsYaml`), `Mobile_RPAsset` quality tier adjustments (`Render Scale = 1.0`, `MSAA = 2x`), and `Gzip + Decompression Fallback` (`.unityweb`) for GitHub Pages static hosting. Reusing the same toolchain avoids repeating low-level environment troubleshooting.
3. **Zero Unnecessary Upgrades or Risk:** Unity `6000.6.3f1` with `WebGLSupport` and Visual Studio Community 2026 are already installed and verified on disk. Avoiding mid-thesis engine upgrades prevents breaking API changes or unexpected WebGL regressions.
4. **Architectural Independence Preserved:** Reusing the same *technology stack* does **not** mean copying `unity-projects/module2-viewer/`. Creating a fresh Universal 3D project ensures Module 3 has no leftover Module 2 assets (such as the 29.5 MB PC case FBX, orbit scripts, or customization UI), preserving strict context isolation (`AGENTS.md` §3.1).

---

## 4. Unity Project Setup Procedure (Manual)

> **Important:** Do **not** copy `unity-projects/module2-viewer/`. Create a clean project via Unity Hub so all GUIDs, scenes, and settings are generated cleanly for Module 3.

### Step 1 — Create the Project in Unity Hub

1. Open **Unity Hub (`3.22.2`)**.
2. Click **New project**.
3. At the top, verify **Editor version** is set to **`6000.6.3f1`**.
4. Under **All templates**, select **Universal 3D** (URP 3D template).
5. Configure **Project Settings**:
   - **Project name:** `module3-game`
   - **Location:** `D:\Dev\Workspace_code\prethesis-web-graphics-research\unity-projects`
     *(Verify the resulting full path is `D:\Dev\Workspace_code\prethesis-web-graphics-research\unity-projects\module3-game`.)*
   - **Connect to Unity Cloud:** Disabled / unchecked (not needed for this offline client-side prototype).
   - **Use Unity Version Control:** Disabled / unchecked (Git is already initialized at the repository root).
6. Click **Create project** and wait for Unity Editor `6000.6.3f1` to finish importing default packages and open the workspace.

### Step 2 — Verify External Script Editor & C# Integration

1. In Unity Editor, open **Edit → Preferences → External Tools**.
2. Confirm **External Script Editor** is set to **Visual Studio Community 2026** (or the detected Visual Studio installation).
3. Confirm **Generate .csproj files for:** leaves default project generation enabled so IntelliSense resolves Unity APIs cleanly.
4. Close the Preferences window.

### Step 3 — Verify Project Settings (Read-Only Check)

1. Open **Edit → Project Settings → Player → Other Settings**:
   - Confirm **Color Space** is **Linear**.
   - Confirm **Active Input Handling** is **Input System Package (New)** (`activeInputHandler: 1`).
   - Confirm **Api Compatibility Level** is **.NET Standard 2.1**.
2. Open **Edit → Project Settings → Editor**:
   - Confirm **Asset Serialization → Mode** is **Force Text**.
3. Open **Edit → Project Settings → Version Control**:
   - Confirm **Mode** is **Visible Meta Files**.
4. Open **Edit → Project Settings → Quality**:
   - Note the default quality mapping (`Standalone` → `PC`, `WebGL` → `Mobile`). **Do not** switch platforms or run a Web build yet (reserved for Task 5.7).

### Step 4 — Organize Initial Project Folders

In the **Project** window under `Assets/`, create clean top-level folders (Right-click `Assets` → **Create → Folder**):

- `Assets/Scripts`
- `Assets/Materials`
- `Assets/Prefabs`

*(Keep the template-generated `Assets/Scenes/` and `Assets/Settings/` folders intact.)*

### Step 5 — Set Up a Minimal Verification Scene

Use the default `Assets/Scenes/SampleScene.unity` (do **not** build the full workspace room yet):

1. In **Hierarchy**, confirm `Main Camera`, `Directional Light`, and `Global Volume` exist.
2. Add minimal test geometry to confirm rendering and lighting:
   - Right-click in **Hierarchy** → **3D Object → Plane**; rename to `VerificationFloor`; set **Transform Position** to `(0, 0, 0)`, **Scale** to `(1, 1, 1)`.
   - Right-click in **Hierarchy** → **3D Object → Cube**; rename to `VerificationCube`; set **Transform Position** to `(0, 0.5, 0)`, **Scale** to `(1, 1, 1)`.
3. Position `Main Camera` so both objects are clearly framed in **Game View** (e.g., Position `(0, 2, -5)`, Rotation `(15, 0, 0)`).
4. Verify C# script compilation:
   - In `Assets/Scripts/`, Right-click → **Create → Scripting → MonoBehaviour Script** (or **C# Script**); name it `SetupVerificationLogger`.
   - Double-click `SetupVerificationLogger.cs` to verify it opens in **Visual Studio Community 2026** with Unity API IntelliSense working.
   - Inside `Start()`, add a single log line: `Debug.Log("[Module 3] Setup verification scene initialized.");`, save the script, and return to Unity to confirm clean compilation.
   - Attach `SetupVerificationLogger` to `Main Camera` (or a dedicated empty GameObject named `SetupVerifier`).
5. Save the scene (**File → Save**, `Ctrl+S`).

### Step 6 — Run Play Mode Verification

1. Open the **Console** window (`Window → General → Console`) and click **Clear**.
2. Click the **Play** button in the top toolbar.
3. Confirm:
   - `VerificationFloor` and `VerificationCube` render cleanly in **Game View** with directional lighting and shadows.
   - Console outputs `[Module 3] Setup verification scene initialized.`
   - Console reports **0 Errors** and **0 C# compilation issues**.
4. Click **Play** again to exit Play Mode cleanly.

---

## 5. Proposed Project Structure

```text
unity-projects/module3-game/
├── Assets/                          # Tracked (with paired .meta files)
│   ├── Scenes/
│   │   └── SampleScene.unity        # Task 5.1 minimal verification scene (Module3Scene in Task 5.2+)
│   ├── Scripts/                     # C# MonoBehaviour scripts (SetupVerificationLogger in 5.1; movement/look/raycast in 5.3–5.6)
│   ├── Materials/                   # URP Lit materials for room & workspace objects (Task 5.2+)
│   ├── Prefabs/                     # Reusable workspace object prefabs (Task 5.2+)
│   ├── Settings/                    # URP pipeline assets, renderers, Volume profiles, future Web Build Profile
│   └── InputSystem_Actions.inputactions
├── Packages/                        # Tracked: dependency manifest & exact resolved versions
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/                 # Tracked: Player, Graphics, Quality, Input, Physics, Editor settings
├── .vsconfig                        # Tracked (if generated): Visual Studio workload descriptor
├── Library/                         # Ignored via .gitignore (machine-local import/compile cache)
├── Temp/                            # Ignored via .gitignore (active Editor session files)
├── Logs/                            # Ignored via .gitignore (Editor diagnostic logs)
├── UserSettings/                    # Ignored via .gitignore (personal window layouts)
└── *.csproj / *.slnx / *.sln        # Ignored via .gitignore (IDE project/solution files)
```

---

## 6. Relevant Theoretical Foundations

> **Scope Distinction:** The concepts below introduce the core architecture behind Unity and first-person web games. Features such as room modeling, WASD locomotion, mouse-look with pointer lock, `BoxCollider` perimeter boundaries, and `Physics.Raycast()` object manipulation are **not** implemented in Task 5.1; they are built incrementally in **Tasks 5.2–5.6**.

### 6.1. Unity Project Structure (`Assets/`, `Packages/`, `ProjectSettings/`)

- **`Assets/`:** Stores all author-created and imported content (scenes, C# scripts, materials, prefabs, meshes, URP settings). Every asset and folder has a paired `.meta` file holding a unique **GUID** so references remain intact across machines.
- **`Packages/`:** Declares Unity Package Manager (UPM) dependencies in `manifest.json` and pins exact resolved versions in `packages-lock.json` for deterministic reproducibility.
- **`ProjectSettings/`:** Stores engine-wide serialized YAML settings (rendering pipeline, quality tiers, physics layers/gravity, input backend, player/build settings).
- **Generated Directories (`Library/`, `Temp/`, `Logs/`, `UserSettings/`):** Derived machine-local caches and session files that Unity regenerates automatically and that must stay out of Git.

### 6.2. Scenes, GameObjects, Components, and Transforms

Unity uses a **Composition over Inheritance** entity model:
- A **Scene** is a serialized root graph of entities plus environment lighting and physics settings.
- A **`GameObject`** is a lightweight container whose behavior and appearance are defined entirely by attached **Components** (`MeshFilter`, `MeshRenderer`, `Camera`, `Light`, `BoxCollider`, `CharacterController`, or custom `MonoBehaviour` C# scripts).
- Every `GameObject` owns exactly one **`Transform`** component storing `position`, `rotation` (Quaternion internally, Euler angles in the Inspector), and `scale`, as well as parent-child hierarchy relationships.

### 6.3. Unity's Coordinate System

- **World Space:** **Left-handed, Y-up** (`+X` right, `+Y` up, `+Z` forward; 1 Unity unit conventionally equals 1 meter, which is directly relevant when sizing a study/workspace room and player eye height in Tasks 5.2–5.3).
- **Camera (View) Space:** Follows OpenGL's right-handed **`-Z` forward** convention internally (`Camera.worldToCameraMatrix` negates Z), while an unrotated `Main Camera` in world space looks along `+Z`.

### 6.4. Universal Render Pipeline (URP)

URP is Unity's Scriptable Render Pipeline designed to scale cleanly from desktop editors to WebGL 2.0 browsers using single-pass forward/forward+ lighting, SRP Batcher draw-call optimization, Linear PBR (`Universal Render Pipeline/Lit`), and Volume-based post-processing. As established in Module 2 (Tasks 4.1 and 4.6), URP templates map `Standalone` to `PC_RPAsset` (`Render Scale = 1.0`, Forward+) and `WebGL` to `Mobile_RPAsset` (`Render Scale = 0.8`, Forward) by default—a distinction that will be explicitly revisited during Task 5.7.

### 6.5. Orbit Camera (Module 2) vs. First-Person Camera (Module 3)

| Aspect | Orbit Camera (Module 2) | First-Person Camera (Module 3 — Task 5.4) |
|---|---|---|
| **Spatial Role** | Revolves externally around a fixed target pivot (`targetPosition`) at a bounded radius (`distance`). | Mounted at the player's eye height inside the scene, moving with the player rig. |
| **Rotation Axes** | Horizontal yaw + clamped pitch compute spherical coordinates around the object. | Horizontal yaw rotates the player body (`Y` axis); clamped vertical pitch (`~±80°`) tilts the camera (`X` axis) to prevent gimbal flip. |
| **Browser Input Model** | Click-and-drag pointer deltas + scroll-wheel zoom (cursor stays visible for UI buttons). | Continuous mouse-look deltas typically paired with the browser **Pointer Lock API** (`Cursor.lockState = CursorLockMode.Locked`) and an explicit release/escape flow. |

### 6.6. Game-Loop Fundamentals and `MonoBehaviour` Lifecycle

Unity drives interactive frames through a deterministic lifecycle loop:
- **One-Time Initialization:** `Awake()` (object/component initialization before other scripts run) → `OnEnable()` → `Start()` (called once before the first frame update, after all `Awake()` calls finish).
- **Per-Frame Update (`Update`):** Runs once per rendered frame at variable frame rate (`Time.deltaTime` scales movement so speed is frame-rate independent). Ideal for reading player input and triggering raycast actions.
- **Fixed-Timestep Physics (`FixedUpdate`):** Runs at a fixed interval (default `0.02 s` / 50 Hz) synchronized with PhysX simulation. Used for physics-force updates when using `Rigidbody`.
- **Post-Update (`LateUpdate`):** Runs after all `Update()` calls finish—commonly used for camera adjustments that depend on finalized character positions.

### 6.7. `CharacterController` vs. `Rigidbody` (Introductory Design Consideration)

When implementing first-person movement in **Tasks 5.3–5.5**, Unity offers two primary movement approaches:

| Criterion | `CharacterController` | Dynamic `Rigidbody` + `CapsuleCollider` |
|---|---|---|
| **Physics Model** | Kinematic capsule moved explicitly via `Move()` / `SimpleMove()`; does not respond to external physics forces or tumble. | Full PhysX rigid-body dynamics (mass, forces, velocity, momentum, angular rotation unless frozen). |
| **Responsiveness & Control** | Immediate, crisp start/stop movement with built-in slope limit and step-offset handling—well suited for first-person walkthroughs. | Realistic momentum/pushing, but requires tuning drag, frictionless physics materials, and rotation locks to avoid sticking on walls or bouncing. |
| **Collision with `BoxCollider`** | Slides smoothly along static `BoxCollider` walls and floors without passing through them. | Collides via PhysX solver; high velocities or direct `Transform.position` edits can cause tunneling if not moved in `FixedUpdate`. |

**Preliminary Direction for Module 3:** Because Module 3 focuses on clean, predictable first-person indoor navigation and raycast object placement rather than physics-driven tumbling or ragdoll dynamics, **`CharacterController`** is the recommended primary candidate to evaluate in Task 5.3. Final implementation is deferred to Tasks 5.3–5.5.

### 6.8. Unity Editor Execution vs. Unity Web Build Execution

- **Unity Editor Play Mode:** Runs C# scripts directly on the desktop runtime (Mono) with native OS graphics (DirectX 12 on Windows), instant scene inspection, and full file/memory resources.
- **Unity Web Build (Deferred to Task 5.7):** Compiles C# CIL through **IL2CPP** (Ahead-of-Time to C++) and **Emscripten** into portable **WebAssembly (`.wasm`)** plus JavaScript glue (`.framework.js`, `.loader.js`) and serialized assets (`.data`), rendering through **WebGL 2.0** on a single browser main thread (`requestAnimationFrame`). Browser security policies also govern Pointer Lock (requiring an explicit user gesture inside the iframe) and static hosting compression (`Gzip + Decompression Fallback`, verified in Module 2 Task 4.6).

### 6.9. Why Unity Source and Exported Web Distributions Must Remain Separate

Keeping editable Unity source projects in `unity-projects/module3-game/` and static browser builds in `modules/module3-webgame/` ensures:
1. **Deployment Hygiene:** `.github/workflows/deploy-pages.yml` publishes `modules/` while excluding `unity-projects/`, keeping the GitHub Pages artifact lean and free of editor source files.
2. **Reproducibility & Academic Review:** Evaluators can inspect readable C# scripts, scenes, and settings in `unity-projects/module3-game/` while testing the compiled runtime independently in `modules/module3-webgame/`.
3. **Portal Isolation:** The Web Portal (`js/router.js`) only depends on the stable relative entry point `./modules/module3-webgame/index.html`, decoupling portal routing from internal Unity development changes.

---

## 7. Actual Verification Results

To preserve strict experimental honesty (`AGENTS.md` §4.4 and §6.5), checks executed directly by the AI agent on disk/CLI are separated from Editor and Play Mode results observed by the student.

### 7.1. Agent-Verified Preflight Audit (Executed `2026-12-16`)

- Verified Git branch `feature/phase5-module3-webgame`, HEAD `cebcc30`, and clean initial working tree.
- Verified Phase 4 completion (`[x]`) in `TASKS.md`.
- Verified `modules/module3-webgame/index.html` placeholder and `js/router.js` (`#/module3`) route remained intact.
- Verified `.github/workflows/deploy-pages.yml` already stages `modules/` (including `modules/module3-webgame/index.html`) and excludes `unity-projects/`.
- Verified local host hardware (Windows 11 Home, Intel i5-11400H, ~24 GB RAM, RTX 3050 Ti Laptop GPU, `216.73` GiB free on `D:\`), Unity Hub `3.22.2`, Unity Editor `6000.6.3f1 (45d8eee7de74)`, `WebGLSupport` module, Visual Studio Community 2026 (`18.10.12224.181`) with `Microsoft.VisualStudio.Workload.ManagedGame`, and `.NET SDK 10.0.401`.

### 7.2. Agent-Verified Post-Setup Project & Git Audit (Executed `2026-12-20`)

Inspected directly from `unity-projects/module3-game/` and Git CLI:

- **Unity Version & Packages:**
  - `ProjectSettings/ProjectVersion.txt`: `6000.6.3f1 (45d8eee7de74)`.
  - `Packages/manifest.json`: `com.unity.render-pipelines.universal` `17.6.0`, `com.unity.inputsystem` `1.20.0`, `com.unity.ide.visualstudio` `2.0.28`, `com.unity.ugui` `2.6.0`.
  - `.vsconfig`: present and trackable (`Microsoft.VisualStudio.Workload.ManagedGame`).
- **Serialized Project Settings:**
  - `ProjectSettings/ProjectSettings.asset`: `projectName: module3-game` (line 903), `templatePackageId: com.unity.template.urp-blank@17.2.6` (line 266), `m_ActiveColorSpace: 1` (Linear, line 49), `apiCompatibilityLevel: 6` (`.NET Standard 2.1`, line 895), `activeInputHandler: 1` (Input System Package (New) only, line 897).
  - `ProjectSettings/EditorSettings.asset`: `m_SerializationMode: 2` (Force Text, line 7).
  - `ProjectSettings/VersionControlSettings.asset`: `m_Mode: Visible Meta Files` (line 6).
  - `ProjectSettings/QualitySettings.asset`: two URP quality tiers (`Mobile` with `customRenderPipeline` GUID `5e6cbd92db86f4b18aec3ed561671858`; `PC` with `customRenderPipeline` GUID `4b83569d67af61e458304325a23e5dfd`); `m_PerPlatformDefaultQuality` maps `Standalone: 1` (`PC`) and `WebGL: 0` (`Mobile`).
- **Assets Folders, Verification Scene & Script Serialization:**
  - Confirmed `Assets/Scripts/`, `Assets/Materials/`, and `Assets/Prefabs/` exist with paired `.meta` files alongside template `Assets/Scenes/` and `Assets/Settings/`.
  - Confirmed `Assets/Scripts/SetupVerificationLogger.cs` (lines 1–11) defines `SetupVerificationLogger : MonoBehaviour` with `Start()` logging `"[Module 3] Setup verification scene initialized."` and paired `SetupVerificationLogger.cs.meta` (`guid: a213b73cf6792cd4697387e66ee68921`).
  - Confirmed `Assets/Scenes/SampleScene.unity` (`SceneRoots`, lines 674–681) contains 5 root GameObjects:
    1. `Main Camera` at `(0, 2, -5)`, Euler `(15, 0, 0)`, Perspective FOV `60°`, `UniversalAdditionalCameraData` (`m_RenderPostProcessing: 1`), and attached `SetupVerificationLogger` component (`m_Script` GUID `a213b73cf6792cd4697387e66ee68921`, matching `SetupVerificationLogger.cs.meta`).
    2. `Directional Light` at `(0, 3, 0)`, Euler `(50, -30, 0)`, intensity `2`, `5000 K`, soft shadows (`m_Type: 2`).
    3. `Global Volume` (`m_IsGlobal: 1`, `weight: 1`).
    4. `VerificationFloor` at `(0, 0, 0)`, scale `(1, 1, 1)`, built-in Plane mesh (`fileID: 10209`), URP Lit default material, `MeshCollider`.
    5. `VerificationCube` at `(0, 0.5, 0)`, scale `(1, 1, 1)`, built-in Cube mesh (`fileID: 10202`), URP Lit default material, `BoxCollider` (`Size: (1, 1, 1)`).
- **Git Source Control & `.gitignore` Audit:**
  - **Nested `.git` Check:** `0` nested `.git` directories inside `unity-projects/module3-game/`.
  - **`.meta` Pairing Check:** `26` non-`.meta` items under `Assets/` → **`0` missing `.meta` files**.
  - **Trackable Files:** `74` untracked source/config files under `unity-projects/module3-game/` (`Assets/`, `Packages/`, `ProjectSettings/`, `.vsconfig`); largest file is `InputSystem_Actions.inputactions` (`41,005` bytes).
  - **Ignored Generated Artifacts (`git check-ignore -v`):** `Library/` (`.gitignore:4`), `Temp/` (`.gitignore:5`), `Obj/` (`.gitignore:6`), `Logs/` (`.gitignore:7`), `UserSettings/` (`.gitignore:8`), `.vs/` (`.gitignore:10`), `Assembly-CSharp.csproj` & `Assembly-CSharp-Editor.csproj` (`.gitignore:11`), and `module3-game.slnx` (`.gitignore:14`) are all properly ignored.
- **Scope & Isolation Check:** Zero modifications to Module 1, Module 2, `modules/module3-webgame/index.html`, Module 4, portal shell (`index.html`, `css/`, `js/`), `.gitignore`, or `.github/workflows/deploy-pages.yml`. *(Note: `README.md` and `docs/ARCHITECTURE.md` contain separate uncommitted documentation updates already present in the working tree outside Task 5.1.)*

### 7.3. Student-Observed Editor & Play Mode Results (Reported `2026-12-20`)

*(Observed by the student in Unity Editor and reviewed from screenshots; not independently executed by the AI agent.)*

- Created `unity-projects/module3-game/` via Unity Hub using Unity `6000.6.3f1` and **Universal 3D (URP)** template.
- Verified External Script Editor set to **Visual Studio (`18.10.12224`)** with Visual Studio Editor package `2.0.28`.
- Confirmed Project Settings in Editor UI: **Linear** color space, **Input System Package (New)**, **.NET Standard 2.1**, **Force Text**, **Visible Meta Files**, default Standalone quality `PC`, default Web quality `Mobile`.
- Created `Assets/Scripts/`, `Assets/Materials/`, and `Assets/Prefabs/` in Unity Editor; configured `SampleScene.unity` with `VerificationFloor`, `VerificationCube`, and `SetupVerificationLogger.cs` attached to `Main Camera`.
- Entered **Play Mode** in `SampleScene`:
  - Plane and cube rendered correctly with visible directional lighting and shadows.
  - C# script compiled and executed cleanly.
  - Unity Console displayed `"[Module 3] Setup verification scene initialized."` with **1 log, 0 warnings, 0 errors**.

---

## 8. Final Acceptance Checklist

All 7/7 Task 5.1 acceptance criteria are satisfied; Task 5.1 is marked **Completed (`[x]`)** in `TASKS.md`:

| # | Acceptance Criterion | Status | Verification Attribution |
|---:|---|---|---|
| 1 | `unity-projects/module3-game/` created cleanly via Unity Hub using Unity `6000.6.3f1` and **Universal 3D (URP)** template (not copied from Module 2). | **Passed** | Student-executed; agent-verified (`ProjectVersion.txt`, `manifest.json`, `ProjectSettings.asset`). |
| 2 | `Edit → Preferences → External Tools` points to Visual Studio Community 2026, and `SetupVerificationLogger.cs` opens with working IntelliSense and zero compiler errors. | **Passed** | Student-observed; agent-verified `.vsconfig`, `com.unity.ide.visualstudio` `2.0.28`, and script file. |
| 3 | `Project Settings` confirms **Linear** color space, **Input System Package (New)**, **.NET Standard 2.1**, **Force Text** serialization, and **Visible Meta Files**. | **Passed** | Student-observed; agent-verified directly in `ProjectSettings/*.asset`. |
| 4 | Minimal verification scene (`VerificationFloor`, `VerificationCube`, `Main Camera`, `Directional Light`, `Global Volume`) renders cleanly in **Game View** during **Play Mode**. | **Passed** | Student-observed in Play Mode; agent-verified `SampleScene.unity` hierarchy and transforms. |
| 5 | Unity **Console** prints `[Module 3] Setup verification scene initialized.` with **0 Errors**. | **Passed** | Student-observed (`1 log, 0 warnings, 0 errors`); agent-verified script source and GUID binding on `Main Camera`. |
| 6 | Post-creation Git audit confirms `Assets/` (with `.meta` files), `Packages/`, and `ProjectSettings/` are trackable, while `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `.vs/`, `*.csproj`, and `*.slnx` are ignored (with no nested `.git`). | **Passed** | Agent-verified (`74` trackable files, `0` missing `.meta`, `0` nested `.git`, `git check-ignore -v`). |
| 7 | Module 1, Module 2, `modules/module3-webgame/index.html` placeholder, and `.github/workflows/deploy-pages.yml` remain completely unmodified. | **Passed** | Agent-verified via `git status --short`. |

---

## 9. Limitations and Remaining Work

1. **No Gameplay Features Yet:** Room geometry, WASD movement, mouse-look, `BoxCollider` boundaries, and `Physics.Raycast()` interaction are intentionally excluded from Task 5.1 and scheduled for Tasks 5.2–5.6.
2. **No Web Build Yet:** Unity Web platform switching, Build Profile creation, compression/quality configuration, and export to `modules/module3-webgame/` are deferred to Task 5.7.
3. **Future `.gitignore` Check for Burst Artifacts:** During Task 5.7, verify whether Unity Web compilation writes `unity-projects/module3-game/Data/Plugins/lib_burst_generated.*` and add ignore rules if needed.

---

## 10. Knowledge Check

### Questions

1. Why should Module 3 be created as a fresh independent Unity project (`unity-projects/module3-game/`) rather than duplicating `unity-projects/module2-viewer/`?
2. What is the difference between `Update()`, `FixedUpdate()`, and `LateUpdate()` in Unity's `MonoBehaviour` lifecycle, and why does `Time.deltaTime` matter inside `Update()`?
3. How does a first-person camera (Module 3) differ mathematically and ergonomically from an orbit camera (Module 2), particularly in a web browser?
4. Why is `CharacterController` often preferred over a dynamic `Rigidbody` for a first-person indoor walkthrough prototype?
5. Why must `Assets/` (including `.meta` files), `Packages/`, and `ProjectSettings/` be tracked in Git while `Library/` and `*.slnx` are ignored?

### Answer Key

1. Creating a fresh project preserves strict module isolation (`AGENTS.md` §3.1), prevents leftover Module 2 assets (such as the 29.5 MB PC case FBX, orbit scripts, and customization UI) from inflating Module 3 or confusing its architecture, and generates clean GUIDs and settings tailored to Module 3.
2. `Update()` runs once per rendered frame (variable interval), so multiplying movement by `Time.deltaTime` keeps movement speed consistent regardless of frame rate. `FixedUpdate()` runs on a fixed physics timestep (default `0.02 s`) for deterministic PhysX force/velocity updates. `LateUpdate()` runs after all `Update()` methods complete, making it useful for camera updates that follow finalized character movement.
3. An orbit camera computes spherical coordinates around an external target pivot using click-and-drag deltas and bounded scroll zoom, keeping the mouse cursor visible. A first-person camera sits at the player's eye position, rotates the body around world Y (yaw) and tilts the camera locally around X (clamped pitch), and relies on continuous mouse deltas—typically via the browser Pointer Lock API triggered by a user gesture.
4. `CharacterController` uses a kinematic capsule moved explicitly via `Move()`/`SimpleMove()`, giving crisp immediate start/stop control, built-in slope/step handling, and smooth sliding along `BoxCollider` walls without unwanted tipping, bouncing, or physics momentum drift.
5. `Assets/` + `.meta` files preserve every asset's unique GUID reference, `Packages/` pins exact package versions (`manifest.json`, `packages-lock.json`), and `ProjectSettings/` stores pipeline, input, physics, and quality configurations. `Library/` and IDE files (`*.slnx`, `*.csproj`) are large, machine-local caches that Unity regenerates automatically from the tracked source files.

---

## 11. References

- **Unity `6000.6` Official Documentation:**
  - *Unity Manual – Project structure & Version Control:* https://docs.unity3d.com/6000.6/Documentation/Manual/VersionControl.html
  - *Unity Manual – Order of execution for event functions (`MonoBehaviour` lifecycle):* https://docs.unity3d.com/6000.6/Documentation/Manual/execution-order.html
  - *Unity Manual – Universal Render Pipeline (URP):* https://docs.unity3d.com/6000.6/Documentation/Manual/universal-render-pipeline.html
  - *Unity Manual – `CharacterController` component:* https://docs.unity3d.com/6000.6/Documentation/Manual/class-CharacterController.html
  - *Unity Manual – Input System Package:* https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html
  - *Unity Manual – Unity Web builds & deployment:* https://docs.unity3d.com/6000.6/Documentation/Manual/webgl.html
- **Project Internal References:**
  - [docs/specs/module3-spec.md](../../specs/module3-spec.md)
  - [docs/ARCHITECTURE.md](../../ARCHITECTURE.md)
  - [docs/research/module2/task4.1-unity-project-setup.md](../module2/task4.1-unity-project-setup.md)
  - [docs/research/module2/task4.6-unity-web-build.md](../module2/task4.6-unity-web-build.md)
