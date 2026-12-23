# Phase 5 – Task 5.7: Unity Web Build Research, Technical Preflight & Export Plan

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.7 (**Stage A: Research, Technical Analysis & Build Preflight — PASS**; **Stage B.1: Unity Editor Configuration & Pre-Build Verification — FINAL PASS (8/8)**; **Stage B.2: Staging Web Build Export — COMPLETED (0 Errors, 0 Warnings)**; **Stage C Steps 1–2: Artifact Audit & SHA-256 Copy — PASS (17/17)**; **Stage C Step 3: Standalone Browser Smoke Test — PASS (Google Chrome, Student-Observed)**)
- **Development Branch:** `feature/phase5-module3-webgame`
- **Accepted Baseline Commit:** `7262a2d` (`feat(module3): implement and verify raycast-based object interaction`)
- **Target Scene:** `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity` *(verified enabled in `EditorBuildSettings.asset`, `guid: 2ab2681a82e8beb4d8373f5fb8336825`; `SampleScene.unity` disabled)*
- **Final Export Target:** `modules/module3-webgame/` *(verified 17-file distribution copied with 17/17 SHA-256 parity; `14,345,508` B / `14.3455 MB` / `13.6809 MiB` stored)*
- **Engine Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, Universal Render Pipeline (URP `17.6.0`), Input System (`1.20.0`, New Input System only), uGUI (`2.6.0`), Built-in 3D Physics (PhysX), C# / `.NET Standard 2.1`
- **Last Updated:** 2026-12-23
- **Status:** **Completed (`[x]` in `TASKS.md`)** — All six Task 5.7 acceptance criteria (`AC-5.7-01` through `AC-5.7-06`) passed across Stages A, B.1, B.2, and C (artifact audit, Gzip decompression verification, 17/17 SHA-256 copy parity, approved `.gitignore` Burst hygiene, and standalone Google Chrome smoke test). Portal integration (`#/module3`), cross-browser testing, and production GitHub Pages header verification remain deferred to **Tasks 5.8–5.9** and **Phase 8**.

---

## 1. Research Objectives and Learning Outcomes

### 1.1. Research Objectives

Task 5.7 investigates how to compile, package, audit, and verify the interactive first-person Unity study/workspace room (`unity-projects/module3-game/Assets/Scenes/Module3Scene.unity`) as a self-contained **Unity Web build** suitable for static hosting and subsequent portal integration.

Specifically, **Stage A (Research, Technical Analysis & Build Preflight)** addresses six goals before any Unity Editor change or export occurs:

1. **Audit the Live Repository & Toolchain:** Verify Git state, Unity Editor version, URP and Input System packages, scene build lists, Build Profiles, Web Player Settings, source asset sizes, `.gitignore` rules, and GitHub Pages deployment artifact boundaries, strictly separating repository-verified facts from live Unity Editor settings requiring student confirmation.
2. **Ground Unity Web Build Theory in Unity `6000.6` Documentation:** Explain the IL2CPP + Emscripten + WebAssembly + WebGL 2.0 build/runtime pipeline, build artifacts, Unity 6 Build Profile override precedence, compression and Decompression Fallback, WebAssembly linear memory, native multithreading (`SharedArrayBuffer` / `COOP`+`COEP`), and URP WebGL shader/rendering constraints.
3. **Evaluate Module 2 Lessons Critically (Without Blind Copying):** Review Module 2's verified Task 4.6 Web build configuration and Task 4.7/4.8 research summary to determine which decisions carry over cleanly to Module 3 and which require independent evaluation given Module 3's different lighting, asset footprint, physics, and input architecture.
4. **Assess Module 3 Web-Specific Compatibility Risks:** Inspect all seven accepted runtime C# scripts and `Module3Scene.unity` to identify concrete Web browser risks involving keyboard focus, Pointer Lock (`WebGLInput.stickyCursorLock`), Escape/click reacquisition, focus-loss cleanup, single-threaded PhysX queries, `MaterialPropertyBlock`s, URP transparent preview materials, and uGUI HUD scaling.
5. **Propose a Safe, Justified Build Configuration & Staging Procedure:** Produce a complete Build Profile configuration table and an external-staging export workflow that prevents accidental overwriting of unrelated portal or module files.
6. **Define Stage B and Stage C Verification Gates:** Establish beginner-friendly Unity Editor instructions (Stage B) and an objective artifact audit + standalone local HTTP browser smoke test protocol (Stage C) before formal Task 5.7 acceptance.

### 1.2. Learning Outcomes

After studying this document and executing Stages B–C, the student should be able to:

- Trace how C# gameplay scripts, URP shaders, PhysX colliders, and serialized scenes are transformed from an editable Unity project into `.loader.js`, `.framework.js`, `.wasm`, and `.data` web artifacts.
- Explain why Unity 6 Build Profile Player Settings overrides take precedence over global `ProjectSettings.asset`, and prevent mismatched compression/fallback exports.
- Distinguish stored archive size, network transfer size, decompressed payload size, and runtime WASM/GPU memory consumption.
- Diagnose why an enclosed URP interior lit solely by an Additional Light (`RoomLight` Spot Light) behaves differently under `Mobile_RPAsset` than under desktop `PC_RPAsset`—and how that differs from Module 2's Directional Main Light scene.
- Reason about browser Pointer Lock security policies, `WebGLInput.stickyCursorLock`, keyboard focus boundaries, and static hosting constraints (GitHub Pages without custom `Content-Encoding` or `COOP`/`COEP` headers).

### 1.3. Strict Scope Boundaries

- **In Scope (Task 5.7 — Completed):** Read-only repository/environment audit, Unity `6000.6` Web build research, Module 2 comparison, static script/scene risk analysis, Stage A review refinements, locked-in Option 1 + `Runtime Speed` Build Profile configuration and 8/8 pre-build verification (Stage B.1), external staging Web build export (Stage B.2), artifact audit + Gzip binary/decompression verification + 17/17 SHA-256 copy into `modules/module3-webgame/` + approved `.gitignore` Burst exclusions (Stage C Steps 1–2), standalone Google Chrome local HTTP smoke test (Stage C Step 3), and marking Task 5.7 `[x]` in `TASKS.md`.
- **Out of Scope (Preserved Untouched in Task 5.7):** All runtime C# scripts (`Assets/Scripts/*.cs`), `Module3Scene.unity`, prefabs, materials, `PC_RPAsset.asset`, `PC_Renderer.asset`, Web Portal shell (`index.html`, `css/`, `js/`), `.github/workflows/deploy-pages.yml`, and unrelated modules (`module1-webgl`, `module2-graphical-application`, `module4-webar`).
- **Deferred to Later Tasks / Phases:**
  - Custom responsive Web player shell, `#/module3` iframe integration, `deploy-pages.yml` `required_files` update, and portal-level UI polish (**Task 5.8**).
  - Comprehensive gameplay evaluation, cross-browser compatibility, and iframe focus/pointer-lock/route-switch lifecycle testing (**Task 5.9**).
  - Live GitHub Pages production HTTP header verification (**Phase 8**).

---

## 2. Current Repository & Unity Environment Audit (Read-Only)

Inspected directly from repository files, Git CLI, and non-mutating filesystem checks on `2026-12-22`. Findings are explicitly separated into **independently verified repository/disk facts** versus **live Editor/host conditions requiring student confirmation in Stage B**.

### 2.1. Independently Verified Repository & Disk State

| Audit Area | Verified Value / Evidence | Source |
|---|---|---|
| **Git Branch & Checkpoint** | Branch `feature/phase5-module3-webgame` (ahead 9 of `origin`), HEAD `7262a2d` (`feat(module3): implement and verify raycast-based object interaction`), working tree clean prior to Stage A edits. | `git status -sb`, `git log -n 5` |
| **Unity Editor Version** | `6000.6.3f1 (45d8eee7de74)` | `unity-projects/module3-game/ProjectSettings/ProjectVersion.txt` |
| **Web Build Support on Disk** | `E:\Program Files\Unity Editors\6000.6.3f1\Editor\Data\PlaybackEngines\WebGLSupport` directory exists and contains `Bee`, `BuildTools`, `Variations`, `UnityEditor.WebGL.Extensions.dll`, `WebGLPlayerBuildProgram.exe`. Offline manual folder (`Editor\Data\Documentation\en\Manual`) also present (`webgl-*.html`, `class-PlayerSettingsWebGL.html`). | `Test-Path`, `Get-ChildItem` |
| **URP & Core Packages** | `com.unity.render-pipelines.universal` `17.6.0`; `com.unity.inputsystem` `1.20.0`; `com.unity.ugui` `2.6.0`; `com.unity.ide.visualstudio` `2.0.28`; `com.unity.modules.physics` `1.0.0`. | `unity-projects/module3-game/Packages/manifest.json` |
| **Active Input Handling** | `activeInputHandler: 1` (**Input System Package (New) only**). `EditorBuildSettings.asset:12` links `InputSystem_Actions.inputactions` (`guid: 052faaac586de48259a63d0c4782560b`), while all 7 Module 3 scripts own runtime `InputAction` instances. | `ProjectSettings/ProjectSettings.asset:897`, `EditorBuildSettings.asset:12` |
| **Build Profiles** | **None exist yet.** `unity-projects/module3-game/Assets/Settings/Build Profiles/` does not exist (`0` Build Profile `.asset` files). | `Get-ChildItem Assets/Settings` |
| **Enabled Build Scenes** | **CRITICAL PREFLIGHT FINDING:** Only `Assets/Scenes/SampleScene.unity` (`enabled: 1`, `guid: 99c9720ab356a0642a771bea13969a05`) is registered. **`Assets/Scenes/Module3Scene.unity` exists on disk (with `.meta`) but is NOT yet in the build scene list.** | `ProjectSettings/EditorBuildSettings.asset:7-10` |
| **Quality & URP Pipeline Mapping** | `m_CurrentQuality: 1` (`PC`). `m_PerPlatformDefaultQuality` maps `Standalone: 1` (`PC` -> `PC_RPAsset.asset`) and `WebGL: 0` (`Mobile` -> `Mobile_RPAsset.asset`). `PC` excludes `WebGL`; `Mobile` excludes `Standalone`. | `ProjectSettings/QualitySettings.asset:7-141` |
| **Desktop (`PC_RPAsset`) vs. Web (`Mobile_RPAsset`) Settings** | **`PC_RPAsset` / `PC_Renderer`:** Forward+ (`m_RenderingMode: 2`), SSAO active (`Intensity: 0.4`), `Render Scale: 1.0`, `MSAA: 1` (Off), `MainLightShadows: 1` (2048px, 4 cascades), `AdditionalLightsRenderingMode: 1` (Per Pixel, limit `4`), `AdditionalLightShadows: 1` (Atlas `2048`, tiers `256/512/1024`), `ShadowDistance: 50`, `SoftShadows: 1`, `SoftShadowQuality: 3` (High), `HDR: 1`.<br>**`Mobile_RPAsset` / `Mobile_Renderer` (unmodified template defaults prior to Stage B.1):** Forward (`m_RenderingMode: 0`), no SSAO, **`Render Scale: 0.8`**, **`MSAA: 1` (Off)**, `MainLightShadows: 1` (1024px, 1 cascade), `AdditionalLightsRenderingMode: 1` (Per Pixel, limit `4`), **`AdditionalLightShadows: 0` (DISABLED)**, `AdditionalLightsShadowmapResolution: 2048` (tiers `256/512/1024`), `ShadowDistance: 50`, **`SoftShadows: 0` (DISABLED)**, `SoftShadowQuality: 2` (Medium), `HDR: 1`, `UseSRPBatcher: 1`. | `Assets/Settings/PC_RPAsset.asset`, `PC_Renderer.asset`, `Mobile_RPAsset.asset`, `Mobile_Renderer.asset` |
| **URP Global Shader Stripping** | `m_StripRuntimeDebugShaders: 1`, `m_StripUnusedPostProcessingVariantsAndResources: 1`, `m_StripUnusedVariants: 1`, `m_StripScreenCoordOverrideVariants: 1`. In `GraphicsSettings.asset`: `m_LightmapStripping: 0` (Auto), `m_FogStripping: 0` (Auto), `m_InstancingStripping: 0` (Strip Unused), `m_BrgStripping: 0` (Strip Unused). | `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/GraphicsSettings.asset` |
| **Scene Lighting & Camera (`Module3Scene.unity`)** | Single light in scene: `RoomLight` (**Spot Light**, `m_Type: 0`, Pos `(0, 2.7, 0)`, Euler `(65, 0, 0)`, `Intensity: 6`, `Range: 8`, `SpotAngle: 120°`, `InnerSpotAngle: 55°`, **Soft Shadows** `m_Shadows.m_Type: 2`, `Strength: 1`, `Resolution: -1`). Attached `UniversalAdditionalLightData`: `m_UsePipelineSettings: 1`, `m_AdditionalLightsShadowResolutionTier: 2` (High -> `1024` per pipeline tier table), `m_SoftShadowQuality: 0` (Use Pipeline Settings). Zero Directional Light; flat ambient color (`m_AmbientMode: 3`). `Main Camera`: Perspective `FOV: 60°`, `Near: 0.05`, `Far: 1000`, **`m_RenderPostProcessing: 0`** (disabled), `m_Antialiasing: 0`, `AudioListener` present. `PlayerInteraction.logSameFrameSyncVerification: 0`. | `Assets/Scenes/Module3Scene.unity` |
| **Current Global Web Player Settings** | `m_ActiveColorSpace: 1` (Linear); `apiCompatibilityLevel: 6` (`.NET Standard 2.1`); `stripEngineCode: 1`; `managedStrippingLevel: {}` (default); `StripUnusedMeshComponents: 0`; **`webGLCompressionFormat: 0` (Brotli)**; **`webGLDecompressionFallback: 0` (Disabled)**; `webGLDataCaching: 1`; `webProgressiveAssetLoading: 0` (Disabled); `webGLThreadsSupport: 0`; `webWasm2023: 1`; `webGLLinkerTarget: 1` (`wasm32`); `webGLExceptionSupport: 1` (Explicitly Thrown Only); `webGLDebugSymbols: 0`; `webGLNameFilesAsHashes: 0`; `webGLInitialMemorySize: 32`; `webGLMaximumMemorySize: 2048`; `webGLMemoryGrowthMode: 2` (Geometric, step `0.2`, cap `96`); `webGLPowerPreference: 2` (HighPerformance); `webGLTemplate: APPLICATION:Default` (`960 × 600`); `runInBackground: 0`. | `ProjectSettings/ProjectSettings.asset:46-916` |
| **Module 3 Source Asset Footprint** | Entire `Assets/` directory: **`1,786,650` B (`1.704 MiB`)**. All 10 FBX models under `Assets/Models/OfficePack/`: **`1,071,960` B (`1.022 MiB`)** (`21,670` furniture triangles + `72` room cube triangles = `~21,742` tris). Zero custom bitmap textures; all 20 active materials use built-in `Universal Render Pipeline/Lit` (zero custom shaders). | `Get-ChildItem` size audit |
| **Existing `modules/module3-webgame/`** | Contains **1 file only**: `index.html` (`4,719` bytes — Phase 2 dark-theme prototype placeholder referencing `../../css/fonts.css`). Zero `Build/` or `TemplateData/` folders yet. | `Get-ChildItem modules/module3-webgame` |
| **Source/Build Separation, `.gitignore`, Git LFS & Pages Boundaries** | - `git check-ignore -v` confirms `modules/module3-webgame/Build/*` is **not ignored** (trackable for GitHub Pages), while `unity-projects/module3-game/Library/` and `Temp/` are ignored.<br>- **`.gitignore` Hygiene Gap Identified:** `.gitignore:25-26` ignores Unity Web Burst artifacts (`lib_burst_generated.cpp`/`.wasm`) only under `/unity-projects/module2-viewer/Data/Plugins/`, **not** under `/unity-projects/module3-game/Data/Plugins/`. Monitor during Stage B.<br>- `.gitattributes` does **not** exist (`0` Git LFS tracking rules).<br>- `.github/workflows/deploy-pages.yml` recursively copies `modules/` into `_site/`, explicitly excludes `unity-projects/`, and currently requires `modules/module3-webgame/index.html` (Module 3 `Build/` filenames will be added to `required_files` in Task 5.8).<br>- Existing repo module sizes: `module1-webgl` `0.230 MiB`, `module2-graphical-application` `43.189 MiB`, `module3-webgame` `0.005 MiB`, `module4-webar` `0.004 MiB`. | `.gitignore`, `.github/workflows/deploy-pages.yml`, `git check-ignore`, `Test-Path .gitattributes` |

### 2.2. Host & Live Editor Items Requiring Student Confirmation (Stage B Preflight)

Because the AI agent operates in a read-only workspace sandbox without attaching to a running Unity Editor instance (`Unity.exe` inspection is outside workspace file-read permissions, and machine-local settings live inside ignored `Library/` / Unity Hub state), the following items must be confirmed directly by the student in Stage B:

1. **Active Unity Hub / Editor Session:** Confirm `unity-projects/module3-game/` opens cleanly in Unity `6000.6.3f1` with **0 Console errors**.
2. **Web Build Support Activation in Editor:** Although `WebGLSupport` binaries exist on disk, confirm `File > Build Profiles > Platforms > Web` shows the platform ready to switch/build (no "Install with Unity Hub" prompt or broken Emscripten/IL2CPP toolchain error).
3. **Current Active Build Target:** Confirm whether the project is still on `Windows, Mac, Linux` (Standalone) before switching to the new `Module3-Web` Build Profile.
4. **Machine-Local Web Build Options:** Confirm `WebGL.UserBuildSettings.codeOptimization` and any cached local build paths inside `Library/` once `Module3-Web` is created and activated.
5. **Local Browser & Static Server Readiness:** Confirm local Python (`python -m http.server`) and desktop browser (Chrome/Edge) availability on the host machine prior to Stage C smoke testing (previously audited in Task 4.8 as Python `3.14.4`, Chrome `158.0.8127.108`, Edge `159.0.4402.55`, Windows 11 Home `10.0.26300`).

---

## 3. Unity Web Build Fundamentals (Unity `6000.6` Theory & Official References)

This section synthesizes official Unity `6000.6` Web platform documentation and distinguishes **documented platform behavior** from **Module 3 hypotheses requiring Stage B/C measurement**.

### 3.1. C# Compilation via IL2CPP & the WebAssembly Build Pipeline

Unity Web builds do **not** embed a desktop .NET/Mono runtime inside the browser. Instead, Unity exclusively uses the **IL2CPP** (Intermediate Language to C++) scripting backend combined with **Emscripten** (an LLVM/Clang toolchain) to perform **build-time Ahead-of-Time (AOT)** compilation:

```text
C# Runtime Scripts (Assets/Scripts/*.cs) + Engine/Package Managed Assemblies
       │
       ▼  [1. Roslyn C# Compiler (csc)]
Managed CIL Assemblies (.dll)
       │
       ▼  [2. Managed Code Stripping (UnityLinker)]
Stripped CIL Assemblies (unreachable C# classes/methods removed)
       │
       ▼  [3. IL2CPP (Build-Time AOT Translator)]
Generated C++ Source Files + Unity C++ Runtime Engine (PhysX, URP, Input System)
       │
       ▼  [4. Emscripten (LLVM/Clang -> wasm32) + Strip Engine Code]
WebAssembly Bytecode (.wasm) + JavaScript Glue Runtime (.framework.js)
       │
       ├─► [5. Scene & Asset Serialization] ──► Packed Data Archive (.data)
       │
       └─► [6. Web Template & Bootstrap]    ──► index.html + *.loader.js + TemplateData/
```

**Critical Distinction — Build-Time AOT vs. Browser-Side Wasm Compilation:**
- **Build time (IL2CPP + Emscripten):** Translates C# and Unity C++ engine code into portable `wasm32` bytecode (`.wasm`).
- **Load/runtime (Browser Wasm Engine, e.g., V8 Liftoff/TurboFan in Chrome/Edge):** Validates and compiles that portable `.wasm` bytecode into native host CPU instructions (x86-64/ARM64) inside the browser's sandbox.

### 3.2. Unity Web Builds, WebAssembly, JavaScript Loaders & WebGL 2.0

A Unity Web build combines three web standards:
1. **WebAssembly (`.wasm`):** Executes compiled game logic, PhysX collision/raycast calculations, animation, and engine loops at near-native CPU speed inside contiguous linear memory (`WebAssembly.Memory`).
2. **JavaScript Glue & Loader (`*.loader.js` + `*.framework.js`):** Bridges sandboxed WebAssembly to browser APIs—fetching/caching assets, decompressing payloads when Decompression Fallback is enabled, attaching DOM keyboard/mouse/Pointer Lock listeners for Unity's New Input System, managing `AudioContext`, and driving Unity's main loop via `window.requestAnimationFrame()`.
3. **WebGL 2.0:** Graphics rendering API exposed on HTML `<canvas>` (aligned with OpenGL ES 3.0 / GLSL ES 3.00). Unity translates URP HLSL shaders into GLSL ES 3.00 at build time and issues draw calls through the WebGL 2.0 context (on Windows Chromium browsers, translated via ANGLE onto Direct3D 11).

### 3.3. Purpose of `.loader.js`, `.framework.js`, `.wasm`, and `.data`

| Exported File | Role in Browser Startup & Runtime | Compression Behavior |
|---|---|---|
| `<BuildName>.loader.js` | Uncompressed bootstrap script loaded by `index.html`. Detects WebGL 2.0 / browser features, manages HTTP/IndexedDB fetching, reports `0.0–1.0` progress, runs the optional JS decompressor, and exposes `createUnityInstance()`. | Always **uncompressed** (grows slightly when Decompression Fallback embeds the JS decompressor). |
| `<BuildName>.framework.js[ext]` | Emscripten-generated JS runtime glue connecting the `.wasm` module to WebGL 2.0, DOM input/Pointer Lock, audio, filesystem mounting, and JS plugins. | Compressed (`.gz`, `.br`, or `.unityweb` with fallback). |
| `<BuildName>.wasm[ext]` | Compiled WebAssembly binary containing IL2CPP-translated C# scripts plus non-stripped Unity C++ engine subsystems (URP, PhysX, Input System, uGUI). | Compressed (`.gz`, `.br`, or `.unityweb` with fallback). |
| `<BuildName>.data[ext]` | Virtual filesystem archive containing serialized enabled scenes (`Module3Scene.unity`), meshes (10 OfficePack FBXs), materials, URP shaders/variants, built-in `LegacyRuntime.ttf` font data, and `Preloaded Assets`. | Compressed (`.gz`, `.br`, or `.unityweb` with fallback). |
| *(Optional)* `.symbols.json` / `.mem` | `.symbols.json`: emitted only if Debug Symbols are enabled for stack demangling. `.mem`: emitted only for multithreaded Wasm builds (`webGLThreadsSupport: 1`). Neither is expected for our proposed single-threaded Release build. | Conditional. |

### 3.4. Unity 6 Build Profiles & Player Settings Override Precedence

In Unity 6 (`6000.x`), **Build Profiles** (`File > Build Profiles`) replace the legacy single global Build Settings view with version-controllable `.asset` profiles (e.g., `Assets/Settings/Build Profiles/Module3-Web.asset`). Per Unity `6000.6` documentation (*Introduction to build profiles*):

1. **Build Profile Platform Settings / Build Options (Highest Priority for build-panel fields):** Settings directly owned by the Build Profile's `WebGLPlatformSettings` block (such as `m_Development`, `m_CodeOptimization`, `m_WebGLTextureSubtarget`).
2. **Build Profile Player Settings Overrides (`m_PlayerSettingsYaml`):** If a Build Profile uses **Customize player settings**, Unity captures an embedded YAML snapshot of Player Settings inside the profile `.asset`. **During a build from that profile, the profile's embedded `m_PlayerSettingsYaml` overrides global `ProjectSettings/ProjectSettings.asset`.**
3. **Global `ProjectSettings/ProjectSettings.asset` (Fallback):** Used only when the Build Profile does not override Player Settings or when building from the default platform profile without overrides.

### 3.5. Development Build vs. Release Build

| Aspect | Development Build (`m_Development: 1`) | Release Build (`m_Development: 0`) |
|---|---|---|
| **Compiler Optimization & Minification** | Reduced optimizations; readable symbol info and `DEVELOPMENT_BUILD` define enabled; Profiler hooks compiled in. | Full Emscripten optimization (`Runtime Speed` or `Disk Size` / `LTO`); smaller `.wasm` and `.framework.js`. |
| **Download & Memory Footprint** | Substantially larger `.wasm` / `.framework.js` and higher runtime memory overhead. | Minimized payload and cleaner runtime overhead appropriate for static hosting. |
| **Use in Task 5.7** | Useful only if debugging a browser-only crash or attaching Unity Profiler over WebSocket. | **Recommended** for the exported Module 3 Web build in `modules/module3-webgame/`. |

### 3.6. Gzip vs. Brotli Compression & Decompression Fallback

| Format | Serialized Value | Documented Trade-offs | Server Requirement (Fallback Off) | Static Hosting Compatibility (Python `http.server` / GitHub Pages) |
|---|---|---|---|---|
| **Brotli (`.br`)** | `0` | Typically yields the smallest compressed archive; requires HTTPS (or `localhost`). *(Relative build-time compression duration is unmeasured for Module 3.)* | `Content-Encoding: br` + `Content-Type: application/wasm` for `.wasm.br`. | **Fails without fallback** on Python `http.server` and standard GitHub Pages (neither lets users configure custom `Content-Encoding` headers for `.br` sidecars). |
| **Gzip (`.gz`)** | `1` | Typically larger archive than Brotli; supported over HTTP and HTTPS. *(Relative build-time compression duration is unmeasured for Module 3.)* | `Content-Encoding: gzip`. | **Fails without fallback** on standard Python `http.server` / GitHub Pages because `.gz` files are not served with `Content-Encoding: gzip` + correct inner MIME type. |
| **Disabled** | `2` | Largest stored/download size; avoids decompression CPU work at startup (total load time depends on bandwidth vs. CPU). | Standard static MIME types (`application/wasm`). | Works natively, but increases Git repository and GitHub Pages download size substantially. |

**Decompression Fallback (`webGLDecompressionFallback: 1`) & Progressive Asset Loading Incompatibility:**
- Documented Unity behavior: renames compressed payloads to `*.unityweb` and embeds a JavaScript software decompressor inside `*.loader.js`.
- **Progressive Asset Loading Compatibility Constraint (Unity `6000.6` Review Refinement):** Per Unity `6000.6` documentation, **Progressive Asset Loading** (`webProgressiveAssetLoading`) is **incompatible with Decompression Fallback** (and with `Name Files As Hashes`). Enabling Progressive Asset Loading disables Decompression Fallback, so `Progressive Asset Loading` must be explicitly verified as **Disabled (`0`)** if exposed in the Unity `6000.6.3f1` Inspector and audited in serialized settings.
- **Verification Discipline:** Because `.unityweb` is a generic extension used whenever Decompression Fallback is enabled (for either Gzip or Brotli payloads), `.unityweb` filenames alone do **not** prove Gzip compression. Stage C must verify **both** the effective serialized Player Settings (`webGLCompressionFormat: 1`, `webGLDecompressionFallback: 1`, `webProgressiveAssetLoading: 0`) **and** the actual binary payload format (RFC 1952 Gzip header magic bytes `0x1F 0x8B` plus successful `gzip` decompression check).
- **Trade-off:** Enables reliable loading on plain static hosts (`python -m http.server`, standard GitHub Pages) without custom `Content-Encoding` headers, at the cost of a larger `*.loader.js` and client-side JS decompression instead of browser-native streaming decompression (`WebAssembly.instantiateStreaming`).
- **Important Caveat:** Decompression Fallback mitigates missing `Content-Encoding` headers; it does not eliminate browser WebGL 2.0, WebAssembly 2023, or tab-memory requirements.

### 3.7. WebAssembly Linear Memory, Memory Growth & Browser Limits

- Unity Web allocates a contiguous `WebAssembly.Memory` buffer (the **Unity Heap**) for C++ engine allocations, IL2CPP managed heap, and CPU-side asset data.
- **Memory Growth Modes (`webGLMemoryGrowthMode`):**
  - `None` (`0`): Fixed heap at `Initial Memory Size` (crashes with OOM if exceeded).
  - `Linear` (`1`): Grows by fixed increments (`Linear Memory Growth Step`, default `16 MB`).
  - `Geometric` (`2`, Unity `6000.6` default): Grows proportionally (`step = 0.2`, capped at `96 MB` per growth step) between `Initial Memory Size` (default `32 MB`) and `Maximum Memory Size` (default `2048 MB`).
- **Browser Constraints:** 32-bit Wasm addressing (`wasm32`) and browser tab/address-space limits cap practical memory (Unity recommends keeping `Maximum Memory Size` at `2048 MB` for broad Chrome/Firefox stability). In addition, decoded GPU buffers/textures live outside the Wasm heap in the browser's GPU process, and Wasm linear memory typically retains its high-water capacity until the runtime unloads.
- **WebAssembly 2023 (`webWasm2023: 1`):** Default in Unity `6000.6.3f1`; enables SIMD, bulk memory, native Wasm exceptions, BigInt, `WebAssembly.Table`, sign-extension, and non-trapping float-to-int conversions (documented browser baseline: Chrome >= 91, Firefox >= 89, Safari >= 16.4).

### 3.8. Native Multithreading & Cross-Origin Isolation (`COOP` / `COEP`)

- Managed C# threads (`System.Threading`) are not supported on Unity Web.
- Unity's optional **Native C/C++ Multithreading** (`webGLThreadsSupport: 1`) uses Web Workers + `SharedArrayBuffer` for native C++ and Burst/Jobs execution.
- Modern browsers strictly gate `SharedArrayBuffer` behind **cross-origin isolation**, requiring HTTP response headers:
  - `Cross-Origin-Opener-Policy: same-origin` (`COOP`)
  - `Cross-Origin-Embedder-Policy: require-corp` (`COEP`)
- Standard **GitHub Pages** and default Python `http.server` do **not** allow configuring custom `COOP`/`COEP` response headers. Keeping `webGLThreadsSupport: 0` (single-threaded main loop via `requestAnimationFrame`) is therefore mandatory for standard GitHub Pages compatibility.

### 3.9. Shader Compatibility, Stripping & Web-Specific URP Constraints

- **WebGL 2.0 / GLSL ES 3.00 Constraints:** WebGL 2.0 has **no compute shader support** (WebGPU is experimental and out of scope). Consequently, desktop URP features that depend on compute shaders or higher-tier graphics APIs (e.g., GPU Resident Drawer, compute-based post-processing/probes, Forward+ cluster compute paths) are unsuitable for WebGL 2.0; URP's **Forward** renderer (`Mobile_Renderer.asset`, `m_RenderingMode: 0`) is the standard WebGL 2.0 path.
- **Shader Stripping:** `UniversalRenderPipelineGlobalSettings.asset` already enables `Strip Unused Variants`, `Strip Unused Post-Processing Variants`, and `Strip Runtime Debug Shaders`. Because Module 3 uses **zero custom shaders** (all materials use `Universal Render Pipeline/Lit`) and **zero `Shader.Find()` runtime lookups**, shader variant explosion risk is low, though unused URP post-processing shaders referenced by `UniversalRenderPipelineGlobalSettings` may still emit non-blocking WebGL compilation warnings (as observed in Module 2).
- **Documented Behavior vs. Hypotheses Requiring Measurement:**
  - *Documented:* IL2CPP/Emscripten pipeline, Build Profile override precedence, Gzip+Fallback `.unityweb` output, `COOP`/`COEP` requirement for threads, WebGL 2.0 lack of compute shaders, `Mobile_RPAsset` disabling Additional Light Shadows when `m_AdditionalLightShadowsSupported == 0`.
  - *Hypotheses Requiring Stage B/C Measurement:* Exact Module 3 `.wasm` and `.data` file sizes (hypothesized to be `.wasm`-dominated and significantly smaller overall than Module 2's `43.171 MiB` because Module 3's `Assets/` is `1.704 MiB` with zero bitmap textures), actual WebGL 2.0 rendering fidelity of `RoomLight` Spot Light shadows if enabled on `Mobile_RPAsset`, actual startup latency, and actual browser Pointer Lock / keyboard interaction behavior in Chrome.

### 3.10. Official Technical References

- **Unity `6000.6` Manual (Official & Offline-Present in Installed Editor):**
  - *Web Build folder* (`webgl-building.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-building.html
  - *Deploy a Web application* (`webgl-deploying.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-deploying.html
  - *Web Player settings* (`class-PlayerSettingsWebGL.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/class-PlayerSettingsWebGL.html
  - *Introduction to build profiles* (`build-profiles.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/build-profiles.html
  - *Memory in Unity Web* (`webgl-memory.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-memory.html
  - *Web graphics* (`webgl-graphics.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-graphics.html
  - *Distribution size and code stripping* (`webgl-distributionsize-codestripping.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-distributionsize-codestripping.html
  - *Input in Unity Web* (`webgl-input.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-input.html
  - *Recommended Player settings to optimize your Web build* (`web-optimization-player.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/web-optimization-player.html
- **Unity `6000.6` Scripting API:**
  - `WebGLInput.stickyCursorLock`, `WebGLInput.captureAllKeyboardInput`, `Cursor.lockState`, `Physics.SyncTransforms`
- **Web Standards & Static Hosting Limits:**
  - MDN Web Docs — *Pointer Lock API*: https://developer.mozilla.org/en-US/docs/Web/API/Pointer_Lock_API
  - GitHub Docs — *About large files on GitHub* (distinct **warning threshold** at `50 MiB` vs. **hard push block limit** at `100 MiB`): https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github
  - GitHub Docs — *GitHub Pages limits* (`1 GB` published site limit): https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits

---

## 4. Review of Lessons Learned from Module 2 (Critical Transfer Analysis)

Inspected directly from `docs/research/module2/task4.6-unity-web-build.md`, `task4.7-web-portal-integration.md`, `task4.8-browser-testing-and-evaluation.md` (Section 16), `unity-projects/module2-viewer/Assets/Settings/Build Profiles/Module2-Web.asset`, `unity-projects/module2-viewer/Assets/Settings/Mobile_RPAsset.asset`, and `modules/module2-graphical-application/`.

| Module 2 Finding / Decision | Observed Module 2 Evidence | Evaluation for Module 3 (Reuse vs. Independent Verification) |
|---|---|---|
| **1. Gzip + Decompression Fallback (`.unityweb`)** | Exported `43.171 MiB` (`45,268,169` B) across 17 files; loaded reliably on `python -m http.server` without custom `Content-Encoding` headers; `*.loader.js` was `48,779` B (`+20,872` B vs. Brotli-no-fallback config). | **Appropriate to adopt for Module 3.** Same static hosting constraints apply (local Python `http.server` and standard GitHub Pages cannot set custom `Content-Encoding: br`/`gzip` headers). *Requires independent Stage B/C verification of actual Module 3 sizes and console logs.* |
| **2. Build Profile Override Trap (`m_PlayerSettingsYaml`)** | Updating only global `ProjectSettings.asset` did **not** change `Module2-Web.asset`, whose embedded `m_PlayerSettingsYaml` snapshot still held `webGLCompressionFormat: 0` (Brotli) and `webGLDecompressionFallback: 0` (Off), causing the first build to emit unexpected `.br` files. | **Directly applicable procedural safeguard.** In Stage B.1, configure **global Web Player Settings FIRST**, then inspect and verify all overrides inside `Module3-Web.asset` immediately after creating the profile. In Stage C, verify **both** serialized settings and actual `.unityweb` Gzip payload headers (`0x1F 0x8B`), not filename suffixes alone. |
| **3. Native Multithreading Disabled (`webGLThreadsSupport: 0`)** | Single-threaded main loop ran reliably without `COOP`/`COEP` headers; PhysX ran single-threaded cleanly. | **Appropriate to adopt for Module 3.** None of Module 3's scripts use multithreaded Jobs/Burst; standard GitHub Pages cannot emit `COOP`/`COEP`. |
| **4. Rendering Quality (`Mobile_RPAsset`: `Render Scale 1.0`, `MSAA 2x`)** | Module 2 used a `Directional Light` (URP Main Light, so `Mobile_RPAsset` kept 1024px 1-cascade shadows), `HDR = On`, `Post-Processing = On` (Neutral Tonemapping + Bloom), `1.03M` triangles + 15 textures. Switching `Render Scale 0.8 -> 1.0` and `MSAA Off -> 2x` cost only `+325` bytes on disk and visibly improved sharpness. | **DO NOT BLINDLY COPY — Independent Module 3 Evaluation & Approved Option 1:** Module 3 differs in three ways:<br>(a) `Module3Scene.unity` has **zero Directional Light** and relies on a single **Spot Light (`RoomLight`)**, classified by URP as an **Additional Light** (`m_AdditionalLightsShadowResolutionTier: 2` [High], `m_SoftShadowQuality: 0` [Use Pipeline Settings]). Unmodified `Mobile_RPAsset.asset` has `m_AdditionalLightShadowsSupported: 0` and `m_SoftShadowsSupported: 0`, which disables all room shadows in WebGL.<br>(b) `Main Camera` has `m_RenderPostProcessing: 0`.<br>(c) Geometry is `~21,742` triangles with zero bitmap textures. **Approved Option 1** configures `Mobile_RPAsset` with `Render Scale = 1.0`, `MSAA = 2x`, `Additional Lights = Per Pixel`, `Additional Light Shadows = Enabled`, `Shadow Atlas Resolution = 1024`, `Soft Shadows = Enabled` (`Medium`). **Fidelity & Performance Caveat:** Enabling Additional Light Shadows restores shadow casting for `RoomLight` under Forward rendering, but does **not** guarantee identical visual fidelity with Desktop Editor (`PC_RPAsset` uses Forward+, SSAO, High soft shadows, DX12), and actual GPU cost / rendering performance remain **unmeasured** until Stage C. |
| **5. Memory Configuration (`Initial 32 MB`, `Max 2048 MB`, `Geometric`)** | Worked cleanly for Module 2 (`35.24 MB` `.data.unityweb`, `1.03M` tris, 15 textures) without OOM in Chrome/Edge. | **Reasonable starting default; runtime memory remains unmeasured.** Module 3 has smaller static assets (`1.704 MiB` `Assets/`), so `32 MB` initial + `Geometric` (`0.2` / `96 MB` cap) up to `2048 MB` is retained as the initial baseline; actual runtime memory behavior and stability during dynamic ghost creation/destruction must be verified in Stage C rather than assumed in advance. |
| **6. Relative Resource Paths & Staging Copy Discipline** | `index.html` used strictly relative `Build/...` and `TemplateData/...` URLs; external staging + 17/17 SHA-256 copy prevented polluting `modules/module2-graphical-application/`. | **Directly adopt — with one improvement.** Module 2 exported from a staging folder named `experiment-render-scale-1-msaa-2x`, embedding that experimental prefix into production `Build/` filenames. For Module 3, name the final staging folder **`module3-webgame`** so exported `Build/` filenames stay clean (`module3-webgame.loader.js`, `module3-webgame.wasm.unityweb`, etc.). |
| **7. Four Distinct Size Metrics (Disk vs. Network vs. Decompressed vs. Runtime Memory)** | Module 2 stored size was `43.171 MiB` (`33.607 MiB` `.data` [77.8%] + `9.427 MiB` `.wasm` [21.8%]); cached local reload transferred ~`9.89 MB` (`HTTP 304`); runtime memory was unmeasured in Task 4.6. | **Directly applicable analytical framework — opposite payload balance expected!** Because Module 3's raw `Assets/` is only `1.704 MiB` (no textures), we hypothesize `.wasm.unityweb` (~`9–10 MiB` range based on shared engine stack, to be measured) will dominate total size rather than `.data.unityweb`. Keep all four size metrics strictly distinct in Stage C reporting. |
| **8. Burst Build Artifact Leak in `.gitignore`** | Module 2 Web build generated `unity-projects/module2-viewer/Data/Plugins/lib_burst_generated.cpp`/`.wasm`, requiring `.gitignore:25-26`. | **Monitor in Stage B.** Check `git status` after Stage B export to see if Unity creates `unity-projects/module3-game/Data/Plugins/lib_burst_generated.*` and propose an approved `.gitignore` entry if triggered. |

---

## 5. Module 3 Web-Specific Compatibility Risk Analysis

All seven accepted runtime scripts under `unity-projects/module3-game/Assets/Scripts/` (`PlayerMovement.cs`, `MouseLook.cs`, `PlayerInteraction.cs`, `InteractableObject.cs`, `InteractionHUD.cs`, `PlacementSurface.cs`, `PlacementValidator.cs`), `SetupVerificationLogger.cs`, `Assets/TutorialInfo/Readme.cs`, and `Assets/Scenes/Module3Scene.unity` were inspected line-by-line.

### 5.1. Static Dependency, Platform API & Shader-Stripping Audit

- **Editor-Only APIs in Runtime Scripts:** **0 blocking references.** None of the 7 runtime scripts import `UnityEditor` or call Editor-only APIs. The only conditional compilation block is `#if UNITY_WEBGL && !UNITY_EDITOR` in `MouseLook.cs:272-274` (`WebGLInput.stickyCursorLock = false;`), which is specifically designed for Web builds.
- **Editor Utility Scripts Isolation:** `Module3FurnitureAssetSetup.cs` and `Module3FurnitureColliderSetup.cs` reside inside `Assets/Editor/` (and `ReadmeEditor.cs` inside `Assets/TutorialInfo/Editor/`), so Unity automatically excludes them from Web player compilation.
- **Unsupported / Restricted Web Platform APIs (`System.Threading`, host-filesystem `System.IO` / `Application.dataPath`, raw sockets in `System.Net`):** **0 occurrences** across all 7 runtime scripts.
- **Dynamic Lookup & Shader-Stripping Audit Observation (`Shader.Find`, `Resources.Load`):** **0 occurrences** across all 7 runtime scripts. Neither `Shader.Find()` nor `Resources.Load()` is universally unsupported on Unity Web when assets/shaders are explicitly retained; rather, their absence is a favorable **dependency and shader-stripping observation** because all active materials (`M_Interaction_PreviewValid`, `M_Interaction_PreviewInvalid`, OfficePack, and Room URP/Lit materials) are statically referenced via serialized fields in `Module3Scene.unity` and prefabs, avoiding accidental shader-stripping misses.
- **Diagnostic Flag Audit:** `PlayerInteraction.logSameFrameSyncVerification` is verified `0` (`false`) in `Module3Scene.unity`, so production Web builds will not emit `TC-5.6-07a` debug logs on every placement.

### 5.2. Detailed Risk Matrix Across Runtime Scripts & Browser Subsystems

| # | Risk Area | Affected Script(s) / Scene Elements | Concrete Technical Analysis (Verified from Code) | Severity | Stage C Verification & Mitigation Policy |
|---|---|---|---|---|---|
| **R1** | **WASD Input & Browser Keyboard Focus** | `PlayerMovement.cs` (`L122-169`, `L181-238`) | `PlayerMovement` reads `<Keyboard>/w,a,s,d` via New Input System without gating on `Cursor.lockState == CursorLockMode.Locked` or `Application.isFocused` (preserved intentionally from Task 5.3/5.4). In WebGL, `WebGLInput.captureAllKeyboardInput` defaults to `true`, so once the page/canvas is focused, WASD works even when the cursor is unlocked—**and** in Task 5.8 (inside an iframe), keyboard focus requires clicking inside the iframe first. If focus leaves the tab mid-key, New Input System resets key state on blur; `TimeManager.asset` caps `Maximum Allowed Timestep = 0.3333 s`, preventing huge `deltaTime` teleport jumps on tab resume. | **Low–Medium** | Test WASD before lock, while locked, after `Escape` unlock, and after tab-switch/focus-loss in Stage C. Do **not** change `PlayerMovement.cs` unless a concrete defect occurs. |
| **R2** | **Cursor Locking & Browser Pointer Lock User-Gesture Policy** | `MouseLook.cs` (`L201-237`, `L270-275`, `L383-387`) | `MouseLook.Awake()` sets `WebGLInput.stickyCursorLock = false` (`#if UNITY_WEBGL && !UNITY_EDITOR`). `Update()` calls `Cursor.lockState = CursorLockMode.Locked` on `lockCursorAction.WasPressedThisFrame()` (`<Mouse>/leftButton`) and defers `Cursor.visible = false` until `Cursor.lockState == CursorLockMode.Locked` is actually observed (`L231-237`). **Key Browser Risk:** Browsers require `canvas.requestPointerLock()` inside a genuine user gesture. Because `Update()` runs on `requestAnimationFrame` rather than synchronously inside DOM `mousedown`, Unity's WebGL runtime relies on its internal gesture/lock bridge—depending on browser/Unity `6000.6` interaction with `stickyCursorLock = false`, the first click may lock immediately **or** may require a second click or fail silently if rejected. | **High (Primary Browser Risk)** | **Must verify directly in Stage C** (Chrome standalone): confirm whether 1 click acquires Pointer Lock reliably, whether cursor hides only when locked, and whether any browser console `Pointer Lock` warning/error appears. Preserve existing code during Stage A; evaluate fix only if Stage C observes a concrete failure. |
| **R3** | **Escape Release, Reacquisition Cooldown Hypothesis & Click-to-Reacquire** | `MouseLook.cs` (`L191-225`, `L394-400`); `PlayerInteraction.cs` (`L259-266`) | Pressing `Escape` in a browser is intercepted directly by the browser to exit HTML5 Pointer Lock (Unity may not even see the `Escape` keydown event). With `WebGLInput.stickyCursorLock = false`, Unity updates `Cursor.lockState` to `None`, which `MouseLook` (`L204-216`) detects cleanly via `wasCursorLocked` -> `ReleaseCursorLock()`, and `PlayerInteraction` (`L259-266`) detects on the same frame -> `ResetInteractionState("Click to lock cursor")`. **Implementation-Specific Cooldown Hypothesis:** Some Chromium implementations have historically enforced a brief (~`1.25 s`) security cooldown immediately after `Escape` exits Pointer Lock where an instant re-click can be rejected (`SecurityError`); this is an **implementation-specific hypothesis, not a universal browser guarantee**. Because `MouseLook` defers `Cursor.visible = false` until lock is observed (`L235`), a rejected re-lock will not hide the cursor. | **Medium–High** | Test `Escape` release both while Idle and while Holding an object, plus immediate and delayed click-to-reacquire in Stage C; record actual observed browser behavior rather than assuming a fixed cooldown duration. |
| **R4** | **Mouse-Delta Scaling Across Browser/DPI** | `MouseLook.cs` (`L42`, `L244-260`) | `<Mouse>/delta` in WebGL reads DOM `MouseEvent.movementX`/`movementY` during Pointer Lock. Effective sensitivity (`mouseSensitivity = 0.12f`) can feel slightly faster or slower in Chrome on Windows `125%` DPI scaling than in the Unity Editor Game View. | **Low–Medium** | Observe look smoothness and pitch clamping (`[-80°, +80°]`) in Stage C; record qualitatively without speculative tuning in Stage A. |
| **R5** | **Focus Loss & Interaction-State Cleanup** | `MouseLook.cs` (`L157-163`); `PlayerInteraction.cs` (`L213-219`, `L259-266`, `L622-634`) | Both scripts implement `OnApplicationFocus(false)` calling `ReleaseCursorLock()` and `ResetInteractionState("Click to lock cursor")` respectively. Cancelling via `CancelHolding()` destroys `previewRoot`, clears `selectedObject` highlight, and restores HUD cleanly without touching the real object's `Transform`. | **Low** | Verify `Alt+Tab`, clicking browser address bar, and switching tabs while Holding an object cleanly cancels the ghost preview and restores the original prop in Stage C. |
| **R6** | **Selection, Pickup, Rotation, Cancellation & Placement State Machine** | `PlayerInteraction.cs` (`L250-530`); `PlacementSurface.cs`; `PlacementValidator.cs` | All keyboard bindings (`E`, `R`, `Q`) use component-owned `InputAction` with `WasPressedThisFrame()`, avoiding browser shortcut conflicts (unlike `Ctrl+...` or `F1–F12`). Static `PlacementSurface.ActiveSurfaceRegistry` populates in `OnEnable()` and clears in `OnDisable()`, compatible with IL2CPP AOT. | **Low** | Run representative end-to-end pickup (`E`), rotate (`R`), valid/invalid placement, cancel (`Q`), and re-pickup cycles across `Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`/`Right`, and `LampArchitect` in Stage C. |
| **R7** | **`Physics.Raycast()`, `RaycastNonAlloc()`, `OverlapBoxNonAlloc()`, `Physics.SyncTransforms()`** | `PlayerInteraction.cs` (`L347`, `L514`); `PlacementValidator.cs` (`L686`, `L751`) | All queries use Unity's built-in 3D PhysX engine, which runs single-threaded inside WebAssembly (`webGLThreadsSupport: 0`). Pre-allocated `NonAlloc` buffers (`16`/`32`, cap `128`) minimize WebGL main-thread GC pressure. Explicit single `Physics.SyncTransforms()` after commit keeps static broadphase accurate with `m_AutoSyncTransforms = 0`. Float32 precision in `wasm32` IEEE-754 matches desktop C# `float` semantics closely, though `1–2 mm` tolerances (`0.001 m` boundary, `0.002 m` contact) should be spot-checked on `DeskMat` (`3 mm`). | **Low** | Verify same-session placement on `DeskBig` and `DeskMat` (`3 mm`), edge rejection, obstacle blocking, and immediate post-placement re-hover/re-pickup in Stage C. |
| **R8** | **`MaterialPropertyBlock` & URP Transparent Preview Materials** | `InteractableObject.cs` (`L215-424`); `M_Interaction_PreviewValid.mat`, `M_Interaction_PreviewInvalid.mat` | Hover/selected highlights use `_BaseColor` via `MaterialPropertyBlock` (supported in URP `17.6.0` on WebGL 2.0; temporarily breaks SRP Batcher only for the 1 highlighted object and restores via `SetPropertyBlock(null, slotIndex)`). Preview materials are serialized on `PlayerInteraction`, ensuring Unity bundles their URP/Lit Transparent (`_SURFACE_TYPE_TRANSPARENT`, `_ALPHAPREMULTIPLY_ON`) shader variants into WebGL 2.0 without `Shader.Find()`. **Minor check:** verify premultiplied alpha transparency renders clearly over `DeskBig` and `DeskMat` under WebGL 2.0 `Mobile_RPAsset`. | **Low–Medium** | Visually inspect hover cyan tint, selected amber tint, transparent green valid ghost, and transparent red invalid ghost in Stage C browser testing (confirm zero pink/missing shaders or opaque black ghosts). |
| **R9** | **URP `Mobile_RPAsset` Interior Lighting & Shadows Parity** | `Module3Scene.unity` (`RoomLight` Spot Light + `UniversalAdditionalLightData`); `Assets/Settings/Mobile_RPAsset.asset`; `Mobile_Renderer.asset` | **Concrete WebGL Visual Discrepancy Addressed by Approved Option 1:** `RoomLight` is a Spot Light (URP Additional Light) using `m_UsePipelineSettings: 1`, `m_AdditionalLightsShadowResolutionTier: 2` (`High` -> `1024`), `m_SoftShadowQuality: 0` (`Use Pipeline Settings`), and `m_Shadows.m_Type: 2` (`Soft Shadows`). Unmodified `Mobile_RPAsset.asset` disables `m_AdditionalLightShadowsSupported` (`0`) and `m_SoftShadowsSupported` (`0`), sets `m_RenderScale: 0.8`, and disables `m_MSAA` (`1`). Approved Option 1 enables Additional Light Shadows (`1024` Atlas), Soft Shadows (`Medium`), `Render Scale = 1.0`, and `MSAA = 2x` on `Mobile_RPAsset.asset` while retaining `Mobile_Renderer.asset` (`Forward`, `ShadowDistance = 50`). **Visual Fidelity Caveat:** Desktop Editor (`PC_RPAsset` / `PC_Renderer`) still uses Forward+, SSAO (`0.4`), `High` soft shadows, tighter shadow biases, and DirectX 12, so Option 1 restores shadow casting for `RoomLight` but does **not** guarantee identical desktop and Web visual fidelity. | **Medium–High (Visual Parity)** | Apply approved Option 1 in Stage B.1, audit serialized `Mobile_RPAsset.asset` + `QualitySettings.asset` before exporting, and visually compare room shadows and edges in Stage C. |
| **R10** | **uGUI Canvas Scaling, Font Rendering & Crosshair Alignment** | `InteractionHUD.cs`; `Module3Scene.unity` (`InteractionCanvas`, `Crosshair`, `PromptPanel`, `PromptText`) | Verified in `Module3Scene.unity`: `InteractionCanvas` uses `Screen Space - Overlay` (`m_RenderMode: 0`), `CanvasScaler` = `Scale With Screen Size` (`1920 × 1080`, `Match = 0.5`). `Crosshair` (`8 × 8` px) is anchored strictly at center `(0.5, 0.5)` with `AnchoredPosition = (0, 0)`, matching `playerCamera.ViewportPointToRay(0.5, 0.5, 0)` across **all** canvas aspect ratios! `PromptPanel` (`540 × 44`, `AnchoredPosition (0, 72)`) is bottom-center anchored `(0.5, 0)` using built-in `LegacyRuntime.ttf` (`FontSize: 22`). **Watch item:** On Unity's `Default` `960 × 600` Web template (`16:10`), `Match = 0.5` scales UI by `~0.527×`, rendering `8 px` crosshair as `~4.2` CSS px and `22 px` font as `~11.6` CSS px—legibility and crispness on `960 × 600` (Task 5.7) and responsive iframe widths (Task 5.8) must be visually checked. | **Low–Medium** | Verify center crosshair alignment on small props (`WirelessMouse`, `Mug`) and prompt text legibility at `960 × 600` and fullscreen in Stage C. |
| **R11** | **AudioContext Autoplay Notice (Non-Blocking)** | `Module3Scene.unity` (`Main Camera` has `AudioListener`) | Although Module 3 has zero audio clips, `Main Camera` includes an `AudioListener` and `com.unity.modules.audio` is enabled. Browsers typically log an informational `AudioContext` autoplay notice until the first click (identical to Module 2, non-blocking). | **Informational** | Expect and document in Stage C console audit without treating it as a runtime error. |

---

## 6. Approved Module 3 Web Build Configuration (Stage B.1 Baseline)

Following independent technical review of Stage A, the student approved **Rendering Quality — Option 1** and **Code Optimization — Runtime Speed (Release Build)** as the initial functional Web build baseline.

### 6.1. Approved Configuration Table

| Setting | Approved Baseline Value | Rationale & Trade-offs | Verification Gate |
|---|---|---|---|
| **Build Profile Name** | `Module3-Web` (`Assets/Settings/Build Profiles/Module3-Web.asset`) | Mirrors Module 2's reproducible, version-controlled Unity 6 Build Profile pattern (`Module2-Web`) while isolating Web settings from Desktop Editor development. | Stage B.1 Pre-Build Audit (`.asset` + `.meta`). |
| **Target Platform** | `Web` (`m_BuildTarget: 20` = WebGL) | Required by `docs/specs/module3-spec.md` and `docs/ARCHITECTURE.md`. | Stage B.1 Pre-Build Audit. |
| **Scene List** | **`Assets/Scenes/Module3Scene.unity` ONLY** (exclude/disable `SampleScene.unity`) | Currently `EditorBuildSettings.asset` enables only `SampleScene.unity`. Enabling only `Module3Scene.unity` prevents exporting the Task 5.1 verification scene and avoids packing unused `SampleScene` assets into `.data`. | Stage B.1 Pre-Build Audit (`EditorBuildSettings.asset` + `Module3-Web.asset`). |
| **Scripting Backend & Graphics API** | `IL2CPP` · `WebGL 2.0` (`Auto Graphics API = Enabled`) | Only supported scripting backend on Unity Web; WebGL 2.0 provides standard desktop browser compatibility without experimental WebGPU instability. | Stage B.1 Pre-Build Audit. |
| **Rendering Pipeline & Quality Settings *(Approved Option 1)*** | Quality Level: **`Mobile`** (`WebGL: 0` -> `Mobile_RPAsset.asset`, Forward `Mobile_Renderer.asset`, Linear color space).<br>**Approved `Mobile_RPAsset.asset` Settings:**<br>- `Render Scale`: **`1.0`** (from `0.8`)<br>- `Anti Aliasing (MSAA)`: **`2x`** (from `Disabled`)<br>- `Additional Lights`: **`Per Pixel`** (`m_AdditionalLightsRenderingMode: 1`, per-object limit `4`)<br>- `Additional Lights -> Cast Shadows`: **`Enabled`** (`m_AdditionalLightShadowsSupported: 1`)<br>- `Shadow Atlas Resolution`: **`1024`** (from `2048`; resolution tiers `Low: 256 / Medium: 512 / High: 1024`, `Shadow Distance: 50`)<br>- `Soft Shadows`: **`Enabled`** (`m_SoftShadowsSupported: 1`), Quality **`Medium`** (`m_SoftShadowQuality: 2`)<br>- Preserve `PC_RPAsset.asset`, `RoomLight`, camera, post-processing (`Off`), materials, and prefabs untouched. | Forward rendering avoids WebGL-unsupported Forward+ / compute paths. Enabling Additional Light Shadows (`1024` Atlas) and `Medium` Soft Shadows restores shadow casting for `RoomLight` (Spot Light, `High` shadow tier) under WebGL 2.0, while `Render Scale = 1.0` and `MSAA = 2x` target cleaner edges. **Caveat:** Does **not** guarantee identical visual fidelity with Desktop Editor (`PC_RPAsset` Forward+, SSAO, High soft shadows, DX12); actual GPU cost and rendering behavior remain **unmeasured** until Stage C. | Stage B.1 Pre-Build Audit (`QualitySettings.asset` + `Mobile_RPAsset.asset`) + Stage C visual check. |
| **Development Build & Managed Code Variant** | **Development Build:** **`Disabled`** (`m_Development: 0`)<br>**Managed Code Variant:** **`Release`** (`managedCodeVariant: {}`, Unity `6000.6` default `ManagedCodeVariant.Release`) | Unity `6000.6` decouples managed-code diagnostics (`ManagedCodeVariant`: `Release` / `Instrumented` / `Checked` / `Debug`) from native `Development Build`. Keeping both `Development Build = Off` and `Managed Code Variant = Release` compiles C# with optimizations enabled and strips diagnostic defines (`DEBUG`, `UNITY_ENABLE_CHECKS`, `UNITY_ASSERTIONS`, `UNITY_INCLUDE_INSTRUMENTATION`, `ENABLE_PROFILER`). | Stage B.1 Pre-Build Audit (PASS). |
| **Code Optimization & Managed Stripping *(Approved)*** | **Code Optimization:** **`Runtime Speed`** (`m_CodeOptimization: 0`)<br>**Strip Engine Code:** **`Enabled`** (`1`)<br>**Managed Stripping Level:** Preserve existing conservative default (`Minimal` / empty per-platform override map `{}`) | Approved initial functional baseline aligned with Module 2 (`Runtime Speed` + conservative stripping avoids unexpected reflection stripping in Input System `1.20.0` / URP `17.6.0`). Do **not** run additional optimization experiments unless actual Stage B.2/C size or runtime evidence warrants them. Relative build duration and `.wasm` size remain **unmeasured** until Stage B.2/C. | Stage B.1 Pre-Build Audit + Stage B.2/C measurement. |
| **Compression, Decompression Fallback & Progressive Asset Loading** | **Compression Format:** **`Gzip`** (`1`)<br>**Decompression Fallback:** **`Enabled`** (`1`) -> outputs `*.unityweb`<br>**Progressive Asset Loading:** **`Disabled`** (`webProgressiveAssetLoading: 0`) | Compatible with local `python -m http.server` and standard GitHub Pages without custom `Content-Encoding` headers. `Progressive Asset Loading` **must remain Disabled** because Unity `6000.6` documents that enabling it disables Decompression Fallback. Must be configured in **both** global Player Settings and `Module3-Web` profile overrides. | Stage B.1 Pre-Build Audit + Stage C Gzip payload (`0x1F 0x8B`) verification. |
| **Data Caching** | **`Enabled`** (`webGLDataCaching: 1`) | Enables browser-side asset caching (IndexedDB) for repeat visits. *(Repeat-load timing is unmeasured in Task 5.7.)* | Stage B.1 Pre-Build Audit + Stage C observation. |
| **WebAssembly Compatibility Options** | - `Target WebAssembly 2023`: **`Enabled`** (`1`)<br>- Linker / Architecture Target: preserve existing **`wasm32`** (`webGLLinkerTarget: 1`)<br>- `Enable Exceptions`: **`Explicitly Thrown Exceptions Only`** (`1`)<br>- `Debug Symbols`: **`Off`** (`0`)<br>- `Name Files As Hashes`: **`Off`** (`0`)<br>- `Show Diagnostics`: **`Off`** (`0`) | Matches Unity `6000.6.3f1` defaults and Module 2 baseline; supports modern desktop browsers (Chrome 91+, Edge 91+, Firefox 89+, Safari 16.4+), keeps deterministic filenames for loader/CI validation, and remains compatible with Decompression Fallback. | Stage B.1 Pre-Build Audit. |
| **Initial & Maximum Memory** | `Initial Memory Size`: **`32 MB`**<br>`Maximum Memory Size`: **`2048 MB`** | Unity `6000.6.3f1` defaults and Module 2 baseline; respects documented Chrome/Firefox `2048 MB` (`2 GiB` in Wasm 64 KiB-page linear addressing) stability guidance. Actual runtime memory consumption remains **unmeasured** in Task 5.7. | Stage B.1 Pre-Build Audit + Stage C stability check. |
| **Memory Growth Strategy** | **`Geometric`** (`2`, step `0.2`, cap `96 MB`) | Preserves Unity `6000.6.3f1`'s existing geometric growth defaults. Runtime heap growth behavior requires Stage C observation. | Stage B.1 Pre-Build Audit. |
| **Native Multithreading** | **`Disabled`** (`webGLThreadsSupport: 0`) | Avoids `SharedArrayBuffer` and mandatory `COOP`/`COEP` headers unsupported on standard GitHub Pages. All Module 3 physics and scripts are single-threaded. | Stage B.1 Pre-Build Audit. |
| **Web Player Template & Canvas Configuration** | **`APPLICATION:Default`** (`960 × 600` default canvas) | Keeps Task 5.7 strictly focused on verifying the clean Unity build and standalone gameplay. Responsive dark-navy portal shell (`index.html` + `TemplateData/style.css`) is reserved for **Task 5.8**. | Stage B.1 Pre-Build Audit. |
| **Output Directory (Staging -> Final)** | **Staging Output (Stage B.2):** `D:\Dev\Workspace_code\tmp-module3-web-build\module3-webgame\`<br>**Final Tracked Distribution (Stage C):** `modules/module3-webgame/`<br>**Editable Unity Project (Separate):** `unity-projects/module3-game/` | Naming the staging folder `module3-webgame` generates clean filenames (`module3-webgame.loader.js`, `module3-webgame.data.unityweb`, `module3-webgame.framework.js.unityweb`, `module3-webgame.wasm.unityweb`). Staging outside Git prevents accidental portal or sibling-module overwrites. | Stage B.2 / Stage C Audit. |

### 6.2. Safe Export Procedure Rationale (Preventing Accidental Overwrites)

Exporting directly from Unity into the Git workspace carries three preventable risks: (1) selecting `modules/` instead of `modules/module3-webgame/` could overwrite sibling modules, (2) a misconfigured Build Profile override immediately overwrites the placeholder `index.html`, and (3) repeated exports with different folder names leave orphaned stale `Build/*` binaries behind.

**Approved Multi-Stage Export Flow:**
1. **Stage B.1 (Unity Editor Configuration & Pre-Build Gate):** Configure global Web settings, `Module3-Web` Build Profile, and `Mobile_RPAsset.asset`, save the project, and pass a read-only agent audit of all serialized Unity settings **before** building.
2. **Stage B.2 (External Staging Export):** Export Unity's Web build into `D:\Dev\Workspace_code\tmp-module3-web-build\module3-webgame\` (outside the Git repository).
3. **Stage C (Artifact Audit -> Clean Replacement -> SHA-256 & Standalone Smoke Verification):** Derive the complete file inventory from the actual staged output and `index.html` loader configuration (without assuming a fixed file count), verify effective Gzip + Fallback settings and real Gzip payload headers (`0x1F 0x8B`), verify relative paths and file sizes against GitHub's **`50 MiB` warning threshold** and **`100 MiB` hard block limit**, verify zero `lib_burst_generated.*` leaks in `unity-projects/module3-game/`, copy cleanly into `modules/module3-webgame/` with **100% SHA-256 parity**, verify `git status` scope isolation, and run the standalone local HTTP browser smoke test.

---

## 7. Stage B.1, Stage B.2 & Stage C Execution Plans

### 7.1. Stage B.1 — Student-Guided Unity Editor Configuration & Pre-Build Verification Gate *(Completed — FINAL PASS)*

> **Important:** Complete Steps 1–5 below inside the Unity Editor, save the project, and **do NOT click Build yet**. Return the requested screenshots and confirmation evidence so the agent can execute the read-only Pre-Build Verification Gate before Stage B.2 export.

#### Step 1 — Project Health Verification
1. Open **Unity Hub** and launch `D:\Dev\Workspace_code\prethesis-web-graphics-research\unity-projects\module3-game` using **Unity `6000.6.3f1`**.
2. In the **Project** window, open `Assets/Scenes/Module3Scene.unity`.
3. Open **Window > General > Console**, click **Clear**, and confirm **0 Errors** (and clean C# compilation).
4. Open **File > Build Profiles** and click **Web** under **Platforms**:
   - Confirm **Web Build Support** is installed and ready (no *"Install with Unity Hub"* prompt).
   - Note which platform is currently marked **Active** (expected: Windows/Standalone prior to Step 4).

#### Step 2 — Build Scene Configuration
1. In **File > Build Profiles**, click **Scene List** (under **Platform Settings** / **Scene List** at the top of the left pane).
2. Click **Add Open Scenes** (while `Module3Scene.unity` is open) or drag `Assets/Scenes/Module3Scene.unity` into the Scene List, and confirm its checkbox is **checked (enabled)**.
3. **Uncheck** (or remove) `Assets/Scenes/SampleScene.unity` so **only `Assets/Scenes/Module3Scene.unity`** is enabled.
   - *Why:* Currently `EditorBuildSettings.asset` only lists `SampleScene.unity`. Excluding `SampleScene.unity` prevents exporting the Task 5.1 cube and avoids packing unused assets into `.data`.
4. Do **not** modify any GameObjects, scripts, materials, lights, or camera settings inside `Module3Scene.unity`.

#### Step 3 — Global Web Player Settings *(Configure BEFORE Creating the Build Profile)*
Configuring global Web Player Settings first ensures any newly created Web Build Profile inherits the intended baseline rather than Brotli defaults.

1. Open **Edit > Project Settings > Player**, and click the **Web** tab (HTML5 globe/5 icon).
2. Expand **Resolution and Presentation**:
   - Confirm **Default Canvas Width** = `960`, **Default Canvas Height** = `600`.
   - Confirm **Web Template** = **`Default`**.
3. Expand **Other Settings**:
   - **Color Space:** Verify **`Linear`** (matches PBR lighting/materials authored in Tasks 5.2–5.6).
   - **Auto Graphics API:** Verify **Checked (Enabled)** (selects **WebGL 2.0** automatically).
   - **Api Compatibility Level:** Verify **`.NET Standard 2.1`**.
   - **Active Input Handling:** Verify **`Input System Package (New)`**.
   - **Strip Engine Code:** Verify **Checked (Enabled)**.
   - **Managed Stripping Level:** Leave at existing conservative default (**`Minimal`**).
4. Expand **Publishing Settings**:
   - **Compression Format:** Change from `Brotli` to **`Gzip`**.
   - **Decompression Fallback:** **Check (Enable)**. *(Allows plain static servers such as Python `http.server` and standard GitHub Pages to load compressed `.unityweb` payloads without custom `Content-Encoding` headers.)*
   - **Data Caching:** Verify **Checked (Enabled)**.
   - **Progressive Asset Loading** *(if exposed in your `6000.6.3f1` Inspector)*: Verify **Unchecked (Disabled)** — enabling it disables Decompression Fallback.
   - **Name Files As Hashes:** Verify **Unchecked (Disabled)**.
   - **Debug Symbols:** Verify **`Off`** (`External` / `Embedded` unchecked).
   - **Enable Exceptions:** Verify **`Explicitly Thrown Exceptions Only`**.
   - **WebAssembly Language Features / Target WebAssembly 2023:** Verify **Checked (Enabled)**, preserving the existing **`wasm32`** target.
   - **Native C/C++ Multithreading** (`Threads Support`): Verify **Unchecked (Disabled)** *(avoids `SharedArrayBuffer` and `COOP`/`COEP` header requirements unsupported on GitHub Pages)*.
   - **Initial Memory Size (MB):** Verify **`32`**.
   - **Maximum Memory Size (MB):** Verify **`2048`**.
   - **Memory Growth Mode:** Verify **`Geometric`**, **Geometric Memory Growth Step** = **`0.2`**, **Geometric Memory Growth Cap (MB)** = **`96`**.

#### Step 4 — Create, Activate & Verify `Module3-Web` Build Profile
1. Open **File > Build Profiles**.
2. Click **Add Build Profile** -> select **Web** -> click **Add Build Profile**.
3. Save/rename the profile asset so its exact path is:
   `Assets/Settings/Build Profiles/Module3-Web.asset`
   *(If Unity saves it in `Assets/Settings/Build Profiles/` with a default name such as `Web.asset`, rename it cleanly inside Unity's **Project** window to `Module3-Web` so Unity keeps its paired `.meta` file synchronized.)*
4. Select **`Module3-Web`** in **Build Profiles** and click **Switch Profile** (wait for Unity to reimport/switch the active platform to Web).
5. Inspect the **`Module3-Web`** Build Profile settings carefully:
   - **Scene List:** Confirm **only `Assets/Scenes/Module3Scene.unity`** is enabled (`Override Global Scene List` unchecked, or if checked, containing only `Module3Scene.unity`).
   - **Development Build:** **Unchecked (Disabled)** (Release Build).
   - **Code Optimization:** **`Runtime Speed`**.
   - **Player Settings Overrides (Module 2 Lesson Safeguard):** Check whether `Module3-Web` shows **Customize player settings** / embedded **Player Settings** overrides. If profile-level Player Settings are active, open them **inside the `Module3-Web` profile** and explicitly confirm:
     - `Compression Format = Gzip`
     - `Decompression Fallback = Enabled`
     - `Progressive Asset Loading = Disabled` (if shown)
     - `Data Caching = Enabled`
     - `Native C/C++ Multithreading = Disabled`
     - `Target WebAssembly 2023 = Enabled`
     - `Name Files As Hashes = Disabled`
     - `Initial = 32`, `Maximum = 2048`, `Memory Growth = Geometric (0.2 / 96)`
     - `Web Template = Default`

#### Step 5 — Configure Web Rendering Quality (`Mobile_RPAsset.asset` — Approved Option 1)
1. Open **Edit > Project Settings > Quality**:
   - Confirm the **Web** (`WebGL`) platform column has **`Mobile`** checked as its active/default quality level (`PC` remains for Standalone Desktop).
   - Confirm **`Mobile`**'s **Render Pipeline Asset** field points to `Assets/Settings/Mobile_RPAsset.asset`.
   - Do **not** modify `PC` or `PC_RPAsset.asset`.
2. In the **Project** window, select **`Assets/Settings/Mobile_RPAsset.asset`** and configure the approved **Option 1** values in the **Inspector**:
   - **Rendering:**
     - Confirm **Renderer List -> Element 0** is `Mobile_Renderer` (Forward rendering path — keeps WebGL 2.0 compatibility without Forward+ compute requirements).
   - **Quality:**
     - **Render Scale:** Change `0.8` -> **`1.0`** *(renders internal color target at 100% of canvas backing resolution rather than 80% upscaled, aiming for sharper geometry and small-prop edges)*.
     - **Anti Aliasing (MSAA):** Change `Disabled` -> **`2x`** *(reduces geometric stair-stepping/jagged edges along desk, monitor, and room lines)*.
   - **Lighting:**
     - **Additional Lights:** Confirm **`Per Pixel`** (Per Object Limit = `4`). *(Required so `RoomLight`, a Spot Light classified as an Additional Light in URP, illuminates all room surfaces per pixel.)*
     - **Cast Shadows (under Additional Lights):** **Check (Enable)**. *(Restores shadow casting for `RoomLight`, which is the only light in `Module3Scene.unity`.)*
     - **Shadow Atlas Resolution (under Additional Lights):** Change `2048` -> **`1024`**. *(Matches `RoomLight`'s `High` shadow resolution tier [`1024`] in a single-additional-light room without allocating a 2048×2048 atlas.)*
     - Verify **Shadow Resolution Tiers** remain `Low = 256`, `Medium = 512`, `High = 1024`.
   - **Shadows:**
     - Confirm **Max Distance** = **`50`** *(covers the entire `6 m × 6 m × 3 m` room)*.
     - **Soft Shadows:** **Check (Enable)**.
     - **Quality (Soft Shadows):** Confirm **`Medium`** *(balances smooth shadow penumbras with WebGL fragment sampling; `RoomLight` inherits this via `Use Pipeline Settings`)*.
3. **Save Project (`File > Save Project`, and `File > Save` if prompted — verify `Module3Scene.unity` has zero unintended changes).**
4. **STOP before building!** Do **not** click **Build** yet.

#### Required Student Configuration Evidence for the Stage B.1 Pre-Build Verification Gate
Once Steps 1–5 are saved, reply with confirmation plus screenshots (or exact Inspector transcriptions) of:
1. **Console Window:** Showing `0` Errors after switching to the `Module3-Web` profile.
2. **Build Profiles Window (`Module3-Web` selected & active):** Showing active status, `Scene List` (`Module3Scene.unity` only), `Development Build = Off`, and `Code Optimization = Runtime Speed`.
3. **Player Settings -> Web -> Publishing Settings** (both global and `Module3-Web` profile overrides if customized): Showing `Gzip`, `Decompression Fallback = On`, `Data Caching = On`, `Progressive Asset Loading = Off` (if visible), `Native Multithreading = Off`, `WebAssembly 2023 = On`, `Name Files As Hashes = Off`, and `32 / 2048 / Geometric (0.2 / 96)`.
4. **Quality Settings Window:** Showing `Web` mapped to `Mobile` (`Mobile_RPAsset`).
5. **`Mobile_RPAsset.asset` Inspector:** Showing `Mobile_Renderer` (Forward), `Render Scale = 1.0`, `MSAA = 2x`, `Additional Lights = Per Pixel`, `Cast Shadows = On`, `Shadow Atlas Resolution = 1024`, `Soft Shadows = On`, and `Quality = Medium`.

The agent will then run the **read-only Stage B.1 Pre-Build Verification Gate** directly on disk covering:
- `Assets/Settings/Build Profiles/Module3-Web.asset` and `Module3-Web.asset.meta`
- Effective scene list and profile-specific `m_PlayerSettingsYaml` overrides
- `ProjectSettings/ProjectSettings.asset`, `EditorBuildSettings.asset`, and `QualitySettings.asset`
- `Assets/Settings/Mobile_RPAsset.asset` (and unchanged `PC_RPAsset.asset`)
- Preservation of all runtime scripts, `Module3Scene.unity`, prefabs, and materials
- `git status` and strict scope isolation

---

### 7.1.1. Actual Stage B.1 Pre-Build Verification Gate Results (Audited `2026-12-23`)

Read-only disk/YAML/Git inspection performed after the student completed Steps 1–5 and saved the project, including the follow-up Managed Code Variant check (**Overall Gate Verdict: FINAL PASS — 8/8 Checks Passed, Zero Blockers**):

| # | Verification Area | Expected | Actual Serialized Value / Evidence | Result |
|---:|---|---|---|---|
| **1** | **`Module3-Web.asset` & `.meta` Pairing** | `Assets/Settings/Build Profiles/Module3-Web.asset` + `.meta` + `Build Profiles.meta` exist with valid GUIDs. | `Module3-Web.asset` (`41,636` B, `m_Name: Module3-Web`), `Module3-Web.asset.meta` (`guid: 2158ea3351f623740baabbca15a88222`), `Build Profiles.meta` (`folderAsset: yes`, `guid: 34a37a41b8a7ac74fbdf55700d4cd414`). | **PASS** |
| **2** | **Build Target, Effective Scene List & Profile Overrides** | `WebGL` target, `Module3Scene.unity` only, Release/`Runtime Speed`, `Gzip` + Fallback + `ProgressiveAssetLoading = 0` inside `Module3-Web.asset`. | `m_BuildTarget: 20` (WebGL); `m_OverrideGlobalSceneList: 0`, `m_Scenes: []` (inherits global list); `WebGLPlatformSettings`: `m_Development: 0`, `m_CodeOptimization: 0` (`Runtime Speed`). Embedded `m_PlayerSettingsYaml`: `webGLCompressionFormat: 1` (Gzip), `webGLDecompressionFallback: 1` (On), `webProgressiveAssetLoading: 0` (Off), `webGLDataCaching: 1`, `webGLThreadsSupport: 0`, `webWasm2023: 1`, `webGLLinkerTarget: 1` (`wasm32`), `webGLInitialMemorySize: 32`, `webGLMaximumMemorySize: 2048`, `webGLMemoryGrowthMode: 2` (`0.2` / `96`), `webGLTemplate: APPLICATION:Default` (`960 × 600`), `webGLNameFilesAsHashes: 0`, `webGLExceptionSupport: 1`, `webGLDebugSymbols: 0`, `stripEngineCode: 1`, `managedStrippingLevel: {}`, `m_ActiveColorSpace: 1`, `activeInputHandler: 1`, `apiCompatibilityLevel: 6`. Full unified diff against `ProjectSettings.asset` confirms **0 functional setting divergences** (only `{fileID: 0}` vs. `{instanceID: 0}` null-reference serialization syntax and benign empty `m_TemplateCustomTags`). *(Live active-profile switch is machine-local in `Library/` and student-confirmed in Unity Editor with 0 Console errors.)* | **PASS** |
| **3** | **`ProjectSettings.asset`, `EditorBuildSettings.asset`, `QualitySettings.asset`** | Global settings aligned with profile; only `Module3Scene.unity` enabled; `WebGL` mapped to `Mobile` (`Mobile_RPAsset`). | `ProjectSettings.asset`: `webGLCompressionFormat: 1`, `webGLDecompressionFallback: 1`, `webProgressiveAssetLoading: 0`, and all baseline fields match `Module3-Web.asset` (plus benign empty `m_TemplateCustomTags`). `EditorBuildSettings.asset`: `SampleScene.unity` `enabled: 0`; `Module3Scene.unity` `enabled: 1` (`guid: 2ab2681a82e8beb4d8373f5fb8336825`, matches `.meta`). `QualitySettings.asset`: `m_PerPlatformDefaultQuality.WebGL: 0` (`Mobile`), `Mobile` `customRenderPipeline` = `guid: 5e6cbd92db86f4b18aec3ed561671858` (matches `Mobile_RPAsset.asset.meta`), `PC` excludes `WebGL`. | **PASS** |
| **4** | **`Mobile_RPAsset.asset` (Option 1) & `Mobile_Renderer.asset` (Forward)** | `Forward`, `Render Scale 1.0`, `MSAA 2x`, `Additional Lights Per Pixel`, `Additional Light Shadows On`, `Atlas 1024`, `Soft Shadows On` (`Medium`). | `Mobile_RPAsset.asset`: `m_RendererDataList[0]` = `guid: 65bc7dbf4170f435aa868c779acfb082` (`Mobile_Renderer.asset`), `m_RenderScale: 1`, `m_MSAA: 2`, `m_AdditionalLightsRenderingMode: 1` (Per Pixel, limit `4`), `m_AdditionalLightShadowsSupported: 1`, `m_AdditionalLightsShadowmapResolution: 1024` (tiers `256/512/1024`), `m_ShadowDistance: 50`, `m_SoftShadowsSupported: 1`, `m_SoftShadowQuality: 2` (`Medium`). `Mobile_Renderer.asset`: `m_RenderingMode: 0` (Forward), `m_RendererFeatures: []`. *(Unity also serialized 4 standard URP v13 default fields matching Module 2's saved asset.)* | **PASS** |
| **5** | **Graphics Settings Missing Default Render Pipeline Asset Warning** | Confirm whether `m_CustomRenderPipeline: {fileID: 0}` affects the approved Web build. | `GraphicsSettings.asset:40` has `m_CustomRenderPipeline: {fileID: 0}` while `m_RenderPipelineGlobalSettingsMap` binds `UniversalRenderPipelineGlobalSettings.asset`. Because `QualitySettings.asset` maps `WebGL` exclusively to `Mobile` (`PC` excludes `WebGL`) and `Mobile` explicitly assigns `Mobile_RPAsset.asset`, per-quality-level RP assignment overrides the global fallback—matching both Unity's URP template and verified Module 2 (`unity-projects/module2-viewer/ProjectSettings/GraphicsSettings.asset:49`). **Accepted as non-blocking**; `GraphicsSettings.asset` intentionally left unmodified. | **PASS (Non-Blocking)** |
| **6** | **Preservation of `PC_RPAsset`, Scripts, Scene, Prefabs & Materials** | Zero modifications to accepted runtime/scene/prefab/material assets or `PC_RPAsset`. | `git status --short` and `git diff --stat` confirm `0` changes to `PC_RPAsset.asset`, `PC_Renderer.asset`, `Assets/Scripts/*.cs`, `Module3Scene.unity`, `Assets/Prefabs/**`, and `Assets/Materials/**`. | **PASS** |
| **7** | **Git Status, Diff & Module Scope Isolation** | Only approved Module 3 config/profile files + Stage B.1 doc + `TASKS.md` (`[/]`) touched. | Modified/untracked files limited strictly to `TASKS.md` (`[/]`), `docs/research/module3/task5.7-unity-web-build-export.md`, `Mobile_RPAsset.asset`, `EditorBuildSettings.asset`, `ProjectSettings.asset`, `Build Profiles.meta`, and `Build Profiles/Module3-Web.asset(.meta)`. Zero edits to `GraphicsSettings.asset`, `modules/`, portal shell, Module 1/2/4, `.gitignore`, or `deploy-pages.yml`. | **PASS** |
| **8** | **Effective Managed Code Variant (`Release`) in `Module3-Web`** | Effective Managed Code Variant in `Module3-Web` is `Release` (decoupled from `Development Build` in Unity `6000.6`). | Serialized `managedCodeVariant: {}` in **both** `Module3-Web.asset:842` (embedded `m_PlayerSettingsYaml`) and `ProjectSettings.asset:819` — matching verified Module 2 (`Module2-Web.asset:843`). Per Unity `6000.6` documentation, an unpopulated `managedCodeVariant` map resolves to the default **`ManagedCodeVariant.Release`** (C# optimizations enabled; none of `DEBUG`, `UNITY_ENABLE_CHECKS`, `UNITY_ASSERTIONS`, `UNITY_INCLUDE_INSTRUMENTATION`, or `ENABLE_PROFILER` defined). Corroborated by `WebGLPlatformSettings` (`Module3-Web.asset:950-965`: `m_Development: 0`, `m_AllowDebugging: 0`, `m_WaitForManagedDebugger: 0`, `m_ConnectProfiler: 0`, `m_BuildWithDeepProfilingSupport: 0`, `m_BuildWithCodeCoverage: 0`, `m_ExplicitNullChecks: 0`, `m_ExplicitDivideByZeroChecks: 0`, `m_ExplicitArrayBoundsChecks: 0`, `m_CodeOptimization: 0`) and student visual confirmation of `Release` in global Player Settings. No modification required. | **PASS** |

---

### 7.2. Stage B.2 — Staging Web Build Export *(Completed — Student-Observed)*

*(Stage B.1 Pre-Build Verification Gate finalized as **FINAL PASS — 8/8**. External staging path `D:\Dev\Workspace_code\tmp-module3-web-build` was verified non-existent / clean before export.)*

#### 7.2.1. Observed Stage B.2 Build Results (`2026-12-23`, Student-Reported)

| Build Metric / Observation | Observed Result (Unity Editor) |
|---|---|
| **Unity Editor Version** | `6000.6.3f1` |
| **Active Build Profile** | `Module3-Web` (`Web` / WebGL, Release, `Runtime Speed`, `Managed Code Variant = Release`) |
| **Export Destination (Staging)** | `D:\Dev\Workspace_code\tmp-module3-web-build\module3-webgame\` |
| **Build Outcome** | **Succeeded** |
| **Total Build Duration** | **`487,959 ms`** (~`488 s` / `8 min 8 s` — cold first Web build compiling IL2CPP/Emscripten caches) |
| **Unity Console Summary** | **4 informational logs, 0 warnings, 0 errors** |
| **Render Pipeline Included** | Unity Console explicitly confirmed **only `Mobile_RPAsset`** was included in the build (`PC_RPAsset` excluded). |

---

### 7.3. Stage C — Artifact Audit & Standalone Browser Verification *(Completed — PASS)*

#### 7.3.1. Actual Stage C Steps 1–2 Artifact Audit & SHA-256 Copy Results (Agent-Verified `2026-12-23`)

##### A. Derived Complete File Inventory (17 Files — Exact Sizes & SHA-256 Digests)

Derived directly from `D:\Dev\Workspace_code\tmp-module3-web-build\module3-webgame\` and cross-checked against generated `index.html` and `TemplateData/style.css`:

| # | Relative Path | Exact Bytes | Decimal MB (`10^6`) | Binary MiB (`2^20`) | SHA-256 Digest |
|---:|---|---:|---:|---:|---|
| 1 | `Build/module3-webgame.wasm.unityweb` | `9,904,248` | `9.9042` | `9.4454` | `790585a097c91490cc22339b3c4f62719da031fbc8283be973c29831b520f28a` |
| 2 | `Build/module3-webgame.data.unityweb` | `4,297,417` | `4.2974` | `4.0983` | `d11efc39697e23368b26430a07d557e64aaa6a33a585e7a5063ea680fc022514` |
| 3 | `Build/module3-webgame.framework.js.unityweb` | `74,512` | `0.0745` | `0.0711` | `2ecbec7b91403867e01a8f17ddae238ef7aef0601ea7b2cfbc243ea9bcb85c12` |
| 4 | `Build/module3-webgame.loader.js` | `48,772` | `0.0488` | `0.0465` | `ad911359453d08144df046627e69f907304a69f3cb880ae2d4e4b654432595ec` |
| 5 | `index.html` | `6,445` | `0.0064` | `0.0061` | `c9033964ec95f8fd472ac6f0f3b07d8a11f600ca3ac2c67fb10f4d30d3263415` |
| 6 | `TemplateData/unity-logo-light.png` | `3,077` | `0.0031` | `0.0029` | `002990aea0d946833cadc1519d5b7e50a4570bd537a0517dd79a59d3eec84da7` |
| 7 | `TemplateData/unity-logo-dark.png` | `3,042` | `0.0030` | `0.0029` | `c1b72d26c096487dabc948b54bc203f8dac7ed4e3f5733918798e858acb4b159` |
| 8 | `TemplateData/favicon.ico` | `2,305` | `0.0023` | `0.0022` | `9c13beb90ee8f70580d52a21d5233970d1c89e71e4a34a462c22610941c3c77f` |
| 9 | `TemplateData/webmemd-icon.png` | `1,670` | `0.0017` | `0.0016` | `c56f5494640cedda273aad38d58e6ab9da625d5b3f4d875c0ff92c6192a569c2` |
| 10 | `TemplateData/style.css` | `1,666` | `0.0017` | `0.0016` | `6ecc2390eb4fadd552622770f677d344c5393620b6c66511c17ff0805eea8aa2` |
| 11 | `TemplateData/unity-logo-title-footer.png` | `1,151` | `0.0012` | `0.0011` | `9e8b3bdb67c2446d16362fe59449d892100931dbbadfe6a9d923a4142b57a79f` |
| 12 | `TemplateData/MemoryProfiler.png` | `665` | `0.0007` | `0.0006` | `0ce87be20d0c24ab6cb73b57de2004da261cc2a641e69319c6ae3fe11fc85483` |
| 13 | `TemplateData/fullscreen-button.png` | `175` | `0.0002` | `0.0002` | `21221581673a54b8139d408d4a3f8d2b879e86827d4b6fc53b995ff7a99ee3e9` |
| 14 | `TemplateData/progress-bar-empty-light.png` | `109` | `0.0001` | `0.0001` | `143696c060ad43d6c30f19ff5f49000927a139a2a1e4c9f45fafaa2b90d7d2be` |
| 15 | `TemplateData/progress-bar-empty-dark.png` | `96` | `0.0001` | `0.0001` | `bbee7131afe8a3365906240d89184dc86234c119467f390bc4bc6802328fdb4d` |
| 16 | `TemplateData/progress-bar-full-light.png` | `84` | `0.0001` | `0.0001` | `12395ea785480c5cdf12fade6e6cbf49666d5bb1cef7240c113dbcba6bdc5c87` |
| 17 | `TemplateData/progress-bar-full-dark.png` | `74` | `0.0001` | `0.0001` | `3306a6244dcb3926fca38a28e3ced589df8ff1beed955eb17c0bbf01c918bc62` |
| — | **Total Distribution (17 files)** | **`14,345,508`** | **`14.3455`** | **`13.6809`** | **17/17 SHA-256 verified in `modules/module3-webgame/`** |

- **Empirical Payload Balance vs. Module 2 (Stage A Hypothesis Confirmed):** Module 3's total stored distribution (`13.6809 MiB`) is **`68.31%` smaller** than Module 2 (`43.171 MiB`), and **`.wasm.unityweb` dominates (`69.04%` of stored size)** over `.data.unityweb` (`29.96%`)—the exact inverse of Module 2 (`77.8%` `.data` vs. `21.8%` `.wasm`), reflecting Module 3's lightweight `1.704 MiB` textureless asset footprint paired with the shared URP + Input System + PhysX WebAssembly engine runtime.

##### B. Binary Gzip Header & Decompression Integrity Audit (Beyond `.unityweb` Extension)

Every `*.unityweb` file was independently inspected at the binary level (RFC 1952 Gzip header magic `0x1F 0x8B` + Deflate `0x08`) and decompressed end-to-end with Python's `gzip.decompress()`:

| `.unityweb` File | First 10 Header Bytes (Hex) | Gzip Magic (`1F 8B 08`) | `gzip` Decompress | Stored Size (B / MiB) | Decompressed Size (B / MB / MiB) | Compression Reduction | Verified Inner Payload Signature |
|---|---|---|---|---:|---:|---:|---|
| `Build/module3-webgame.data.unityweb` | `1F 8B 08 18 DE D6 2B 6B 04 00` | **TRUE** | **PASS** | `4,297,417` (`4.0983`) | `11,176,099` (`11.1761` MB / `10.6584` MiB) | `61.55%` | `UnityWebData1.0\0` (Unity VFS archive) |
| `Build/module3-webgame.framework.js.unityweb` | `1F 8B 08 18 8E D7 2B 6B 04 00` | **TRUE** | **PASS** | `74,512` (`0.0711`) | `322,457` (`0.3225` MB / `0.3075` MiB) | `76.89%` | `var unityFramewo...` (Emscripten JS glue) |
| `Build/module3-webgame.wasm.unityweb` | `1F 8B 08 18 8C D7 2B 6B 04 00` | **TRUE** | **PASS** | `9,904,248` (`9.4454`) | `34,316,717` (`34.3167` MB / `32.7270` MiB) | `71.14%` | `00 61 73 6D 01 00 00 00` (`\0asm` v1 Wasm) |
| **Total Distribution (Effective Decompressed)** | — | **3/3** | **3/3** | **`14,345,508` (`13.6809`)** | **`45,884,604` (`45.8846` MB / `43.7590` MiB)** | **`68.74%`** | **All payloads verified valid** |

##### Four Distinct Size Metrics (Strict Unit & Measurement Separation)

| Size Metric | Measured Value (Module 3) | Measurement Status & Source |
|---|---|---|
| **1. On-Disk Stored Archive Size** | **`14,345,508` B** (`14.3455 MB` decimal / `13.6809 MiB` binary) | **Measured** (Agent filesystem audit across all 17 exported files) |
| **2. Decompressed Payload Size** | **`45,884,604` B** (`45.8846 MB` decimal / `43.7590 MiB` binary) | **Measured** (Agent `gzip.decompress()` across all 3 `.unityweb` files + 14 uncompressed files) |
| **3. Network Transfer Size** | **Not measured as exact byte tally in Task 5.7** *(0 `404`s verified in Chrome DevTools; varies by HTTP headers, `200` vs. `304` cache hits, and `Data Caching`)* | **Deferred / Qualitative only** in Task 5.7 (exact cold vs. cached transfer profiling belongs to Task 5.9 / Phase 8) |
| **4. Runtime Memory Consumption** | **Not measured in Task 5.7** *(encompasses WebAssembly linear heap inside `32–2048 MB` [`2 GiB` ceiling] + separate browser GPU process buffers/shadow maps)* | **Unmeasured** in Task 5.7 (stability confirmed qualitatively in Chrome smoke test) |

##### C. Relative Paths, Integrity, GitHub Limits & Verified Distribution Copy

| Audit Check | Expected | Observed Result | Verdict |
|---|---|---|---|
| **Loader & Template References (`index.html`, `TemplateData/style.css`)** | Strictly relative URLs matching real exported files; zero `localhost`, `127.0.0.1`, `file:///`, `http(s)://`, or root `/` paths. | `index.html` references `TemplateData/favicon.ico`, `TemplateData/style.css`, `Build/module3-webgame.loader.js`, `Build/module3-webgame.data.unityweb`, `Build/module3-webgame.framework.js.unityweb`, `Build/module3-webgame.wasm.unityweb`, `StreamingAssets`. `TemplateData/style.css` references 5 relative PNGs inside `TemplateData/`. Zero forbidden patterns (`[]`). | **PASS** |
| **Empty Files & Git LFS Pointers** | `0` empty files; `0` Git LFS pointers (`version https://git-lfs.github.com/spec/v1`). | `0` empty files; `0` LFS pointers. | **PASS** |
| **GitHub File-Size Limits (`50 MiB` Warning / `100 MiB` Hard Limit)** | All files well below both thresholds. | Largest file is `Build/module3-webgame.wasm.unityweb` at **`9,904,248` B** (**`9.4454 MiB`** binary / **`9.9042 MB`** decimal): **`18.89%`** of GitHub's `50 MiB` warning threshold (`52,428,800` B) and **`9.45%`** of GitHub's `100 MiB` hard push limit (`104,857,600` B). | **PASS** |
| **GitHub Pages Published Site Limit (`1 GB` Decimal / `~0.931 GiB`)** | Combined `modules/` footprint comfortably under GitHub Pages' published site limit. | Combined `modules/` after copy: `module1-webgl` (`241,091` B / `0.2299 MiB`) + `module2-graphical-application` (`45,287,112` B / `43.1892 MiB`) + `module3-webgame` (`14,345,508` B / `13.6809 MiB`) + `module4-webar` (`4,698` B / `0.0045 MiB`) = **`59,878,409` B** (**`59.8784 MB`** decimal = **`5.99%` of `1 GB`**; **`57.1045 MiB`** binary = **`5.58%` of `1 GiB`**). | **PASS** |
| **Clean Copy & SHA-256 Parity (`modules/module3-webgame/`)** | Exact 17-file set copied cleanly; `17/17` SHA-256 match; `0` files ignored by `.gitignore`. | `SRC_COUNT=17`, `DST_COUNT=17`, `SET_EQUAL=True`, **`SHA256_VERIFIED=17/17` (`0` mismatches)**, `GIT_IGNORED_COUNT=0` (re-verified after applying approved `.gitignore` Burst rules). | **PASS** |
| **Runtime Source, Scene, Prefab, Material & Cross-Module Preservation** | Zero edits to runtime code, scene, materials, prefabs, `PC_RPAsset`, other modules, portal shell, or `deploy-pages.yml`. | Confirmed via `git status --short` and `git diff --stat`: `0` edits to `Assets/Scripts/*.cs`, `Module3Scene.unity`, `Assets/Prefabs/**`, `Assets/Materials/**`, `PC_RPAsset.asset`, `PC_Renderer.asset`, `modules/module1-webgl`, `modules/module2-graphical-application`, `modules/module4-webar`, portal shell, or `.github/workflows/deploy-pages.yml`. | **PASS** |

##### D. Git Status, Approved `.gitignore` Update & Build-Time Auto-Serialization Review

1. **Unity Web Burst Artifacts Ignored via Approved `.gitignore` Rules:**
   - Stage B.2 generated `unity-projects/module3-game/Data/Plugins/lib_burst_generated.cpp` (`302` B) and `lib_burst_generated.wasm` (`290,057` B).
   - Following student approval, two narrowly scoped rules mirroring Module 2 (`.gitignore:25-28`) were added to `.gitignore`:
     ```gitignore
     /unity-projects/module3-game/Data/Plugins/lib_burst_generated.cpp
     /unity-projects/module3-game/Data/Plugins/lib_burst_generated.wasm
     ```
   - Re-verified via `git check-ignore` and `git status`: both Burst files are cleanly ignored while **`0` of the 17 exported files** in `modules/module3-webgame/` are ignored.
2. **Temporary PerformanceTest JSON Files Verified Absent:**
   - `unity-projects/module3-game/Assets/Resources/` does **not** exist on disk, and recursive search for `*PerformanceTest*` across `unity-projects/module3-game/Assets/` returned **`0` files**.
3. **Legitimate Unity Build-Time Auto-Serialization Reviewed & Preserved:**
   - **`unity-projects/module3-game/Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`:** Before building, `m_RuntimeSettings.m_List` was empty (`[]`). During the Web player build, URP `17.6.0` filtered its 32 `IRenderPipelineGraphicsSettings` entries and populated `m_RuntimeSettings.m_List` with the **14 runtime-required `rid` entries** (`UniversalRendererResources`, `UniversalRenderPipelineRuntimeShaders`, `UniversalRenderPipelineRuntimeTextures`, `URPDefaultVolumeProfileSettings`, `ShaderStrippingSetting`, `RenderGraphGlobalSettings`, `RenderGraphUtilsResources`, `URPReflectionProbeSettings`, `UniversalRenderPipelineRuntimeXRResources`, `MipGenRenderPipelineRuntimeResources`, `ScreenSpaceReflectionPersistentResources`, `UniversalRenderPipelineRuntimeTerrainShaders`, `LightmapSamplingSettings`, `VrsRenderPipelineRuntimeResources`), excluding 18 editor-only/stripped entries (`UniversalRenderPipelineEditorAssets`, `UniversalRenderPipelineEditorMaterials`, `PostProcessData/*`, `ScreenSpaceAmbientOcclusion*`, `GPUResidentDrawerResources`, `ProbeVolume*`, `RenderingDebuggerRuntimeResources`, `WorldRenderPipelineResources`). **Legitimate URP build-time serialization — preserved.**
   - **`unity-projects/module3-game/ProjectSettings/GraphicsSettings.asset`:** Unity `6000.6.3f1` serialized default engine schema fields (`m_GraphicsStateCollection` / warmup defaults, `m_DefaultLightBaker: 0`, and empty `m_ShaderBuildSettings`) during the build save pass; `m_CustomRenderPipeline: {fileID: 0}` and `m_RenderPipelineGlobalSettingsMap` remain unchanged. **Legitimate Unity `6000.6` schema serialization — preserved.**

#### 7.3.2. Actual Stage C Step 3 Standalone Browser Smoke Test Results (`2026-12-23`, Student-Observed in Google Chrome)

Served locally via `python -m http.server 8001 --bind 127.0.0.1` and tested standalone at `http://127.0.0.1:8001/modules/module3-webgame/index.html` in **Google Chrome** (**not** inside the `#/module3` portal iframe):

| # | Smoke Test Category | Student-Observed Result (Google Chrome Standalone) | Verdict |
|---:|---|---|---|
| **1** | **Load, Runtime Init & Network (`AC-5.7-04`)** | Unity loading bar completed and initialized cleanly (WebGL 2.0 context, New Input System, single-threaded PhysX). DevTools Network showed **0 `404` responses**, and DevTools Console showed **0 function-blocking errors**. Expected non-blocking `Content-Encoding` (Decompression Fallback), `AudioContext` autoplay, and unused URP post-processing shader advisories were observed and did not block tested functionality. | **PASS** |
| **2** | **Scene, Option 1 Lighting/Shadows & uGUI Rendering (`AC-5.7-05`)** | `6 m × 6 m × 3 m` room, all 11 furniture pieces, `RoomLight` Spot Light lighting and Option 1 shadows (`Mobile_RPAsset`), URP/Lit materials, crosshair, and HUD prompt rendered cleanly without pink shaders or clipping artifacts. | **PASS** |
| **3** | **Pointer Lock & Mouse-Look (`AC-5.7-05` — 6/6)** | **6/6 checks passed.** A **single click** acquired HTML5 Pointer Lock cleanly; `Escape` released Pointer Lock cleanly; an **immediate click** successfully reacquired Pointer Lock without an observed cooldown in this Chrome session. *(Observed strictly in standalone Google Chrome — not generalized to Firefox, Safari, Edge, or iframe contexts.)* | **PASS (6/6)** |
| **4** | **WASD Movement & `BoxCollider` Boundaries (`AC-5.7-05` — 6/6)** | **6/6 checks passed.** Camera-relative WASD locomotion, room wall boundaries, furniture collisions, wall sliding, and floor grounding behaved cleanly. | **PASS (6/6)** |
| **5** | **Raycast Interaction & Placement (`AC-5.7-05` — 9/9)** | **9/9 checks passed.** Hover highlight/prompt, pickup (`E`), translucent valid/invalid preview materials, `45°` preview rotation (`R`), valid placement on both `DeskBig` and `3 mm` `DeskMat`, invalid placement rejection, immediate post-placement re-selection (`Physics.SyncTransforms()`), cancellation (`Q`), `Escape` cleanup, and browser focus-loss cleanup all worked as designed. | **PASS (9/9)** |
| **6** | **Fullscreen, Crosshair/HUD & `F5` Reload Stability (`AC-5.7-05`)** | Fullscreen toggle, center crosshair alignment, HUD readability, and `F5` browser reload re-initialization all passed cleanly with zero stale errors. | **PASS** |

---

## 8. Proposed Task 5.7 Acceptance Criteria

Task 5.7 will be eligible for `[x]` completion **only after** all of the following gates pass in Stages B and C:

| ID | Acceptance Criterion | Verification Stage & Owner |
|---|---|---|
| **AC-5.7-01** | `Module3-Web` Build Profile (`Assets/Settings/Build Profiles/Module3-Web.asset` + `.meta`) targets Web (`WebGL`), enables **only** `Assets/Scenes/Module3Scene.unity`, uses `Gzip` + `Decompression Fallback = On` + `Progressive Asset Loading = Off`, Release mode (`Development Build = Off`, `Managed Code Variant = Release`, `Runtime Speed`), single-threaded (`webGLThreadsSupport: 0`), `wasm32`, and approved Option 1 `Mobile_RPAsset.asset` settings (`Render Scale = 1.0`, `MSAA = 2x`, `Additional Lights = Per Pixel`, `Additional Light Shadows = On`, `1024` Atlas, `Soft Shadows = On` [`Medium`]). | Stage B.1 (Student) + Pre-Build YAML Audit (Agent) — **PASSED (8/8)** |
| **AC-5.7-02** | Clean Web build completes with **0 Unity build errors** into external staging folder and exports all required runtime files derived from `index.html`, with `*.unityweb` payloads independently verified as valid Gzip archives (`0x1F 0x8B` magic header + successful `gzip` decompression, not inferred from filenames alone). | Stage B.2 (Student) + Stage C Payload Audit (Agent) — **PASSED** (`0` errors, `0` warnings; 3/3 `.unityweb` Gzip verified) |
| **AC-5.7-03** | Final distribution in `modules/module3-webgame/` passes **100% SHA-256 verification** against the audited staging build, contains zero Git LFS pointers, stays below GitHub's **`50 MiB` warning threshold** and **`100 MiB` hard push limit**, uses strictly relative paths, and is not ignored by `.gitignore`. | Stage C Steps 1–2 (Agent) — **PASSED** (`17/17` SHA-256 parity; max file `9.4454 MiB`; `0` ignored) |
| **AC-5.7-04** | Standalone local HTTP test (`http://127.0.0.1:8001/modules/module3-webgame/index.html`) loads with zero missing resources (`404`) and zero function-blocking Console errors. | Stage C Step 3 (Student, Google Chrome) — **PASSED** |
| **AC-5.7-05** | Standalone browser smoke test confirms room/furniture/lighting rendering, Pointer Lock acquire/Escape/reacquire (recording actual observed behavior), WASD + `BoxCollider` boundaries, focus-loss cleanup, raycast hover/pickup/rotate/cancel/placement, and clean `F5` reload. | Stage C Step 3 (Student, Google Chrome) — **PASSED** (`6/6` Pointer Lock/Mouse-Look, `6/6` WASD/Collision, `9/9` Raycast/Placement, Fullscreen/HUD, `F5` Reload) |
| **AC-5.7-06** | Source/build separation and module isolation remain intact (zero unapproved edits to unrelated modules, portal shell, or `deploy-pages.yml`). | Stage B.1 & Stage C (Agent) — **PASSED** |

---

## 9. Known Limitations & Remaining Scope Boundaries

This section preserves strict separation between **agent-verified repository/artifact checks** (Stage B.1 8/8 YAML/Git audit, Stage C 17-file inventory, stored vs. decompressed sizes, Gzip `0x1F 0x8B 0x08` decompression check, relative URLs, GitHub size compliance, 17/17 SHA-256 copy parity, and `.gitignore` verification), **student-observed Unity Editor & standalone Chrome results** (Stage B.2 `487,959 ms` build with `0` errors/`0` warnings; Stage C standalone Chrome smoke tests), and **untested / deferred environments**:

1. **Single-Browser Standalone Scope (No Generalization Across Browsers):** Stage C Step 3 verified standalone execution in **Google Chrome** on Windows only. Observed Pointer Lock behavior (1-click acquire, `Escape` release, immediate reacquire without observed cooldown) reflects that specific standalone Chrome environment and must **not** be generalized to Firefox, Edge, Safari, or embedded iframe contexts—cross-browser compatibility remains reserved for **Task 5.9**.
2. **Web Portal Iframe Integration Untested (Task 5.8 / Task 5.9):** The exported build uses Unity's default `960 × 600` template and was tested standalone at `/modules/module3-webgame/index.html`. Embedded `#/module3` iframe focus, keyboard capture, Pointer Lock inside an iframe, responsive resizing, `deploy-pages.yml` `required_files` updates, and route-switch teardown remain deferred to **Tasks 5.8 and 5.9**.
3. **Unmeasured Network Transfer & Runtime Memory Metrics:** On-disk stored archive size (`14.3455 MB` / `13.6809 MiB`) and decompressed payload size (`45.8846 MB` / `43.7590 MiB`) are measured, whereas exact cold/cached network transfer byte counts and runtime WASM/GPU memory usage were not quantitatively profiled during Task 5.7.
4. **Desktop vs. Web Rendering Fidelity Difference:** Even with Option 1 enabled on `Mobile_RPAsset.asset`, WebGL 2.0 (`Forward`, no SSAO, `1024` shadow atlas, `Medium` soft shadows) differs from Desktop Editor (`PC_RPAsset` Forward+, SSAO, `High` soft shadows, DirectX 12); visual parity is neither claimed nor required.
5. **Desktop-Only Controls & Non-Blocking Console Advisories:** Module 3 relies on desktop keyboard + mouse Pointer Lock (no mobile/touch controls). Expected non-blocking `Content-Encoding` (Decompression Fallback), `AudioContext` autoplay, and unused URP post-processing shader advisories remain present in local static HTTP runs without blocking gameplay.
6. **Production GitHub Pages Deployment Untested Locally (Phase 8):** Local `python -m http.server` testing verifies Decompression Fallback locally, not live GitHub Pages CDN headers, HTTPS behavior, or remote network latency (**Phase 8**).

---

## 10. Conceptual Knowledge Check

### Questions

1. Why does a Unity Web build still require **browser-side WebAssembly compilation** at load time even though Unity already performed **IL2CPP + Emscripten AOT compilation** at build time?
2. Why did modifying only global `Project Settings > Player > Web > Publishing Settings` fail to switch Module 2's first Web build from Brotli (`.br`) to Gzip + Decompression Fallback (`.unityweb`), and how do we prevent that in Module 3?
3. Why is **Gzip + Decompression Fallback** with **Native Multithreading disabled** recommended for this project's GitHub Pages deployment, and what trade-offs does this choice introduce?
4. Why might `Module3Scene.unity` lose all of its room shadows in a WebGL build under unmodified `Mobile_RPAsset.asset`, even though Module 2 retained shadows on `Mobile_RPAsset.asset`?
5. Why does `MouseLook.cs` set `WebGLInput.stickyCursorLock = false` and defer `Cursor.visible = false` until `Cursor.lockState == CursorLockMode.Locked` is actually observed?

### Answer Key

1. Because IL2CPP + Emscripten compiles C# and Unity C++ into **portable `wasm32` bytecode** (`.wasm`), which is architecture-independent rather than native x86-64 or ARM64 machine code. When the browser downloads `.wasm`, its WebAssembly engine (e.g., V8) must validate and compile that portable bytecode into host-CPU machine instructions before execution.
2. In Unity 6, a Build Profile with customized Player Settings stores an embedded `m_PlayerSettingsYaml` snapshot that takes **precedence** over global `ProjectSettings/ProjectSettings.asset`. In Module 2, `Module2-Web.asset` retained the earlier Brotli/no-fallback snapshot. To prevent this in Module 3, configure global Web Player Settings before creating `Module3-Web`, explicitly inspect/verify the `Module3-Web` profile overrides before building, and audit the staging directory for `.unityweb` extensions before copying into the repository.
3. Standard GitHub Pages and Python `http.server` do not allow custom `Content-Encoding: br`/`gzip` headers (required for native compressed Unity builds) or custom `COOP`/`COEP` headers (required for `SharedArrayBuffer` / WebAssembly multithreading). Gzip + Decompression Fallback (`.unityweb`) with multithreading disabled ensures reliable static hosting, at the trade-off of larger archive size than Brotli, client-side JS decompression overhead (no native streaming Wasm compilation), and single-threaded main-loop execution.
4. Module 2's key light was a **Directional Light** (URP Main Light), and `Mobile_RPAsset.asset` enables `m_MainLightShadowsSupported: 1`. In contrast, `Module3Scene.unity` has **zero Directional Light** and relies exclusively on a **Spot Light (`RoomLight`)**, which URP treats as an **Additional Light**—and unmodified `Mobile_RPAsset.asset` sets `m_AdditionalLightShadowsSupported: 0` and `m_SoftShadowsSupported: 0`.
5. When a user presses `Escape` in a browser, the browser exits HTML5 Pointer Lock directly. With default `stickyCursorLock = true`, Unity keeps `Cursor.lockState` reporting `Locked` internally, which would desynchronize `MouseLook` and `PlayerInteraction` (leaving ghost previews active after `Escape`). Setting `stickyCursorLock = false` keeps `Cursor.lockState` synchronized with the browser's true lock state, and deferring `Cursor.visible = false` until lock is actually observed ensures that an asynchronous or browser-rejected Pointer Lock request (such as an immediate re-click rejected by browser security policy) never leaves the user with an invisible unlocked cursor.

---

## 11. Concepts to Study Before Task 5.8 (Web Portal Integration)

- **Iframe Embedding & Subpath Resolution:** How the portal shell (`js/portal.js`) loads `./modules/module3-webgame/index.html` cleanly under both local `http://127.0.0.1` and GitHub Pages `/<repo>/` subpaths.
- **Iframe Focus, Pointer Lock & Keyboard Boundaries:** How clicking inside an embedded `<iframe>` grants DOM focus and HTML5 Pointer Lock (`allow` / `sandbox` / fullscreen attributes) and how route switches clean up or unload a Unity WebGL canvas.
- **Custom Unity Web Templates vs. Post-Export Shell Wrapper:** Preserving `Build/*` relative loader paths while adapting `index.html` and `TemplateData/style.css` to a responsive dark-navy portal frame without breaking standalone loading.
