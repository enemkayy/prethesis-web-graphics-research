# Phase 4 – Task 4.6: Unity Web Build, Compression & Static Hosting Investigation

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Status:** Completed (`[x]` — Four Experimental Builds Audited, Selected Build Exported to `modules/module2-graphical-application/` with 17/17 SHA-256 Matches, and All 9/9 Final Repository-Path Standalone Acceptance Checks Confirmed by Student)
- **Branch:** `feature/phase4-module2-viewer`
- **Verified Environment:** Unity `6000.6.3f1 (45d8eee7de74)`, URP `17.6.0`, Input System `1.20.0`, uGUI `2.6.0`, WebGL Build Support (`WebGLSupport`) installed with Emscripten & IL2CPP toolchains
- **Last Updated:** 2026-12-14

---

## 1. Research Objectives and Task Scope

Task 4.6 investigates the packaging, compilation, compression, rendering quality trade-offs, and static hosting requirements for exporting the verified Module 2 Unity 3D product configurator (`Assets/Scenes/Module2Scene.unity`) as a standalone Unity Web build targeting `modules/module2-graphical-application/`.

### 1.1. Research Objectives

1. Understand Unity's cross-platform Web compilation pipeline (C# managed assemblies, IL2CPP Ahead-of-Time translation, Emscripten, WebAssembly, and the JavaScript loader/framework layer) and how it relates to browser-side WebAssembly execution.
2. Audit the live Unity `6000.6.3f1` environment, Build Profiles, Web Player Settings, URP Quality Level mappings, and custom shader (`Prethesis/URP Lit Double Sided`) for WebGL 2.0 compatibility.
3. Evaluate deployment compression configurations (`Brotli` without fallback vs. `Gzip` with Decompression Fallback) and URP rendering quality settings (`Render Scale` `0.8` vs. `1.0`; `MSAA` `Off` vs. `2x`) across four experimental staging builds (noting that not every variable—such as fallback state, build caching, output filenames, metadata, and screenshot camera pose—was strictly isolated).
4. Export the selected build cleanly into `modules/module2-graphical-application/`, verify byte-level SHA-256 integrity, relative resource paths, `.gitignore` behavior, and GitHub Pages readiness.
5. Verify standalone browser execution from the repository distribution path over a local static HTTP server (`127.0.0.1:8001`) prior to portal iframe integration.

### 1.2. Scope Boundaries

- **In Scope (Task 4.6):** Environment and settings audit, Build Profile override investigation, four-build experimental evaluation, Chrome Console/Network evidence analysis, final export to `modules/module2-graphical-application/`, SHA-256 and static hosting verification, and standalone local HTTP smoke testing.
- **Out of Scope / Deferred:**
  - Web Portal `#/module2` iframe integration, responsive container sizing, custom Web template styling, and portal-level CC BY 4.0 attribution UI (**Task 4.7**).
  - Comprehensive cross-browser evaluation (Firefox, Edge, Safari), iframe lifecycle/memory cleanup, route switching, and quantitative runtime performance profiling (**Task 4.8**).
  - Live GitHub Pages production HTTP header verification (**Phase 8**).
  - Mesh decimation, texture re-authoring, KTX2/Basis Universal transcoding, or Addressables streaming.
  - Preserved unmodified: `Module2Scene.unity` hierarchy, `CUSTOM GAMING PC.fbx`, restored materials/textures, `OrbitCameraController.cs` (Tasks 4.3–4.4), `MaterialCustomizationController.cs` / `MaterialCustomizationUI.cs` (Task 4.5), camera FOV (`45°`), zoom bounds (`0.45`–`2.5`), five color presets, and center-left `320 × 380` customization panel.

---

## 2. Unity Web Architecture and Compilation Pipeline

Unlike desktop standalone builds that compile directly to native x86-64/ARM machine code and call OS graphics APIs (DirectX 12, Vulkan, Metal), a Unity Web build executes inside a browser tab's sandboxed JavaScript and WebAssembly virtual machine.

```text
C# Scripts (Assets/Scripts/*.cs) + Unity Engine Managed APIs
        |
        v  [1. Roslyn C# Compiler (csc)]
Managed CIL Assemblies (.dll)
        |
        v  [2. Managed Code Stripping (UnityLinker)]
Stripped CIL Assemblies
        |
        v  [3. IL2CPP (Intermediate Language to C++ — Build-Time AOT)]
Generated C++ Source Code + Unity C++ Runtime Engine
        |
        v  [4. Emscripten (LLVM/Clang -> wasm32)]
WebAssembly Binary (.wasm) + JS Glue Runtime (.framework.js)
        |
        +---> [5. Asset Serialization & Packaging] ---> Serialized Scene & Assets (.data)
        |
        +---> [6. Web Template & Loader Generation] --> index.html + *.loader.js + TemplateData/
```

In this architecture, the browser does not ship a .NET CLR. Unity compiles C# scripts and engine C++ subsystems into a portable WebAssembly binary at build time, while the browser's own WebAssembly engine validates and compiles that `.wasm` bytecode into host machine code at load/runtime, and JavaScript bridges DOM events, canvas management, WebGL 2.0 API calls, IndexedDB caching, and optional client-side decompression.

---

## 3. IL2CPP Build-Time AOT vs. Browser-Side WebAssembly Compilation

It is important to distinguish two separate compilation stages:

1. **Unity Build-Time Ahead-of-Time (AOT) Compilation (IL2CPP + Emscripten):** Unity Web builds exclusively use the **IL2CPP** scripting backend. First, C# source files (`OrbitCameraController.cs`, `MaterialCustomizationController.cs`, `MaterialCustomizationUI.cs`) compile into Common Intermediate Language (`.dll`). `UnityLinker` strips unreachable managed code (**Managed Stripping Level**), and **Strip Engine Code** removes unused native engine subsystems. IL2CPP translates the remaining CIL into C++, and Emscripten compiles that C++ together with the Unity runtime into portable `wasm32` bytecode (`.wasm`).
2. **Browser-Side WebAssembly Compilation (Load/Runtime):** WebAssembly is a portable bytecode format, not final x86-64 or ARM64 machine code. When the browser loads `.wasm`, its WebAssembly engine (e.g., V8 Liftoff/TurboFan in Chrome) validates and compiles the `.wasm` module into native host instructions using baseline and/or optimizing tiers. When a server provides matching `Content-Type: application/wasm` and native `Content-Encoding` headers, browsers can use streaming compilation (`WebAssembly.instantiateStreaming`); when JavaScript Decompression Fallback is used instead, the browser compiles from an in-memory `ArrayBuffer` after JS decompression finishes.

---

## 4. WebAssembly and JavaScript Runtime

Emscripten outputs two tightly coupled runtime artifacts alongside Unity's loader:

- **WebAssembly Binary (`*.wasm`):** Portable binary instruction module executing in sandboxed linear memory (`WebAssembly.Memory`).
- **JavaScript Framework (`*.framework.js`):** Emscripten glue runtime that instantiates the WebAssembly module and connects WebGL 2.0, Input System DOM listeners, audio, and `requestAnimationFrame` callbacks.
- **Unity Loader (`*.loader.js`):** Lightweight bootstrap script loaded by `index.html`. It checks browser support, fetches `.framework.js`, `.wasm`, and `.data`, reports download progress (`0.0` to `1.0`), optionally executes JavaScript decompression fallback, and invokes `createUnityInstance()`.

### WebAssembly 2023 Feature Set

In Unity `6000.6.3f1`, `Target WebAssembly 2023` (`webWasm2023: 1`) is enabled by default. Per the installed Unity `6000.6` documentation (`class-PlayerSettingsWebGL.html`), WebAssembly 2023 enables sign-extension opcodes, non-trapping float-to-int instructions, bulk memory, JS BigInt integration, `WebAssembly.Table`, native WebAssembly exceptions, and SIMD, with documented browser minimums of **Chrome >= 91**, **Firefox >= 89**, and **Safari >= 16.4**.

---

## 5. WebGL 2.0 and URP Rendering

On the Web platform, URP `17.6.0` targets **WebGL 2.0** (aligned with OpenGL ES 3.0 / GLSL ES 3.00):

- **Shader Cross-Compilation:** Unity translates HLSL shaders (including URP Lit and `Prethesis/URP Lit Double Sided`) into GLSL ES 3.00 during the Web build.
- **API Differences vs. Desktop DX12:** Desktop Windows Editor runs DirectX 12 (`PC_RPAsset`, Forward+, SSAO, 4-cascade soft shadows), whereas WebGL 2.0 lacks compute shaders and uses OpenGL ES 3.0 NDC/texture conventions handled by SRP Core macros.
- **Linear Color Space & Post-Processing:** WebGL 2.0 supports **Linear color space** (`m_ActiveColorSpace: 1`) via sRGB texture/framebuffer formats. Note that enabling HDR on the URP asset (`m_SupportsHDR: 1`) is necessary for HDR Bloom, **but does not by itself guarantee that Bloom executes correctly**—actual Bloom execution also depends on Camera post-processing being enabled, active Volume overrides (`Module2VolumeProfile.asset`), URP post-processing shaders compiling cleanly for WebGL 2.0, and compatible floating-point render target support on the client GPU/browser.

---

## 6. Build Artifacts and Loading Sequence

A Unity Web build using the `Default` template produces 17 files in the following layout:

```text
<build-output>/
├── index.html                                           # Host HTML entry page (relative URLs)
├── TemplateData/                                        # 12 files: style.css, favicon.ico, loading UI graphics
└── Build/
    ├── <BuildName>.loader.js                            # Uncompressed bootstrap (+ JS decompressor if fallback On)
    ├── <BuildName>.framework.js[.unityweb|.gz|.br]      # Emscripten JS glue runtime
    ├── <BuildName>.wasm[.unityweb|.gz|.br]              # Compiled WebAssembly binary
    └── <BuildName>.data[.unityweb|.gz|.br]              # Packed serialized scenes, meshes, textures, shaders
```

### Runtime Startup Sequence

1. Browser loads `index.html` over HTTP(S) and fetches `TemplateData/style.css` and `Build/<BuildName>.loader.js`.
2. `index.html` invokes `createUnityInstance(canvas, config, progressCallback)` with relative `Build/...` URLs.
3. The loader fetches `.framework.js`, `.wasm`, and `.data` (revalidating/reading from browser cache / IndexedDB when **Data Caching** is enabled).
4. With **Decompression Fallback = Enabled** (`.unityweb` files), the JS loader decompresses the Gzip payloads in browser memory when native `Content-Encoding: gzip` is absent.
5. The browser compiles and instantiates the WebAssembly module, mounts the virtual filesystem from `.data`, creates the WebGL 2.0 context, initializes Input System and `Module2Scene.unity`, and starts the `requestAnimationFrame` loop.

---

## 7. Asset Serialization and Build Size

Unity packs assets required for runtime execution into `.data` based on enabled scenes (`Assets/Scenes/Module2Scene.unity`), `Resources` folders, engine-required and URP global resources, `Preloaded Assets`, and other supported Unity asset-inclusion mechanisms. Editor-only scripts under `Assets/Editor/` are excluded from player builds, whereas non-scene assets can still be included if referenced through any of these mechanisms.

### Four Distinct Size Metrics (Not Interchangeable)

| Metric | Definition | Why It Differs from the Others |
|---|---|---|
| **Stored Build Size** | Total bytes on disk (`index.html`, `TemplateData/`, `Build/*`), reported in bytes, **MiB** (`1,048,576` B), and decimal **MB** (`1,000,000` B). | Reflects compressed repository/host storage size. |
| **Network Transfer Size** | Actual bytes transmitted over HTTP (DevTools Network `Transferred` column). | Varies with HTTP `304 Not Modified` cache hits, IndexedDB caching, and server transfer encoding. |
| **Decompressed Asset Size** | Uncompressed payload size of `.data`, `.wasm`, and `.framework.js` in memory. | Larger than compressed `.unityweb`/`.br` files; affects startup peak memory. |
| **Runtime Memory (WASM Heap + GPU/Browser)** | Linear `WebAssembly.Memory` heap + decoded GPU buffers/textures + JS heap. | Can exceed `.data` size substantially (e.g., 1.03M-triangle vertex/index buffers, MSAA render targets, mipmapped textures). |

### Module 2 Asset Complexity Context (Observed in Repository)

- `CUSTOM GAMING PC.fbx`: `29,483,212` bytes (`28.117 MiB` / `29.483 MB`) on disk; `1,032,815` instanced triangles, `1,484,167` instanced vertices across `377` unique meshes (`isReadable: 0`, `meshCompression: 0`).
- `15` external textures under `Assets/Models/PCCase/textures/`: ~`6.16 MB` on disk (`maxTextureSize: 2048`, `isReadable: 0`, no WebGL import overrides).

---

## 8. Compression and HTTP Response Headers

Unity Web supports three compression formats (`WebGLCompressionFormat`):

| Format | Serialized Value | Trade-offs | Server Requirement (Without Fallback) |
|---|---:|---|---|
| **Brotli** | `0` | Smallest stored archive size; slower build-time compression. | HTTPS (or `localhost`) **and** `Content-Encoding: br`. |
| **Gzip** | `1` | Moderate archive size; widely supported over HTTP and HTTPS. | `Content-Encoding: gzip`. |
| **Disabled** | `2` | Largest stored/download size; avoids decompression work, though total startup time still depends on network bandwidth vs. CPU speed (uncompressed builds do **not** always start faster over slower connections). | Standard static serving (`Content-Type: application/wasm` for `.wasm`). |

### Native Browser Decompression vs. Decompression Fallback

- **Native Decompression (Fallback = Off):** Requires the host to send matching `Content-Encoding: br` or `gzip` headers so the browser's native C++ network stack decompresses transparently and can stream-compile WebAssembly.
- **Decompression Fallback (Fallback = On):** Embeds a JavaScript decompressor into `*.loader.js` and renames compressed files to `*.unityweb`. This mitigates the lack of custom `Content-Encoding` headers on simple static servers (such as Python `http.server` and standard GitHub Pages), **without constituting a universal hosting guarantee** (execution still depends on browser WebAssembly/WebGL 2.0 support, valid static serving, and sufficient tab memory). Between this project's `baseline-brotli-no-fallback` (`27,907` bytes) and `baseline-gzip-fallback` (`48,779` bytes) builds, the observed `*.loader.js` size difference was **`+20,872` bytes (`+20.383 KiB`)**; this represents the measured loader difference between those two deployment configurations rather than an independently isolated measurement of the JavaScript decompressor alone.

---

## 9. Browser Memory and Execution Constraints

- **Single-Threaded Main Loop:** With `webGLThreadsSupport: 0` (Native Multithreading disabled), Unity runs on the main browser thread via `requestAnimationFrame`. This avoids `SharedArrayBuffer` and its required `COOP`/`COEP` headers, which standard GitHub Pages does not allow customizing.
- **WebAssembly Linear Memory Growth:** Configured at Unity `6000.6.3f1` defaults (`Initial Memory Size = 32 MB`, `Maximum Memory Size = 2048 MB`, `Memory Growth Mode = Geometric` with step `0.2` and cap `96 MB`).
- **Unmeasured Runtime Memory:** Exact runtime WASM heap and GPU memory consumption were not profiled in Task 4.6 and remain deferred to Task 4.8.

---

## 10. Web Platform Settings Audit & Build Profile Override Discovery

### 10.1. Build Profile Override Discovery (Task 4.6 Finding)

During the first baseline build attempt, the student configured **Gzip** and **Decompression Fallback = Enabled** in global `Edit > Project Settings > Player > Web > Publishing Settings` (`ProjectSettings/ProjectSettings.asset`). However, the newly created and active **`Module2-Web` Build Profile** (`Assets/Settings/Build Profiles/Module2-Web.asset`) stored its own embedded `m_PlayerSettingsYaml` override snapshot captured when the profile was created, which still retained:
- `webGLCompressionFormat: 0` (**Brotli**)
- `webGLDecompressionFallback: 0` (**Disabled**)

Consequently, the first build exported `.br` files (`baseline-brotli-no-fallback`) instead of `.unityweb` files. Once the student updated the **Build Profile's** Player Settings overrides to `Gzip` (`1`) and `Decompression Fallback = Enabled` (`1`), subsequent builds exported `.unityweb` files as intended.

**Technical Takeaway:** In Unity 6 Build Profiles, when a profile defines Player Settings overrides (`m_PlayerSettingsYaml`), those profile-specific values take precedence over global `ProjectSettings/ProjectSettings.asset` during builds executed from that profile. Both `Assets/Settings/Build Profiles/Module2-Web.asset` and its `.meta` files (`Build Profiles.meta`, `Module2-Web.asset.meta`) are present and suitable for version control.

### 10.2. Verified Final Project & Build Profile Settings

Verified directly from live `Assets/Settings/Build Profiles/Module2-Web.asset`, `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/QualitySettings.asset`, and `Assets/Settings/Mobile_RPAsset.asset`:

| Setting | Verified Serialized Value | Source File |
|---|---|---|
| **Unity / URP / Input System** | `6000.6.3f1` / `17.6.0` / `1.20.0` | `ProjectVersion.txt`, `Packages/manifest.json` |
| **Build Profile** | `Module2-Web` (`m_BuildTarget: 20` = WebGL) | `Assets/Settings/Build Profiles/Module2-Web.asset` |
| **Enabled Scene** | `Assets/Scenes/Module2Scene.unity` only (`m_OverrideGlobalSceneList: 0`, `SampleScene.unity` disabled) | `Module2-Web.asset`, `EditorBuildSettings.asset` |
| **Scripting Backend / Graphics API** | `IL2CPP` / `WebGL 2.0` (Automatic) | `Module2-Web.asset` |
| **Color Space** | `Linear` (`m_ActiveColorSpace: 1`) | `Module2-Web.asset`, `ProjectSettings.asset` |
| **Web Quality Level / Pipeline** | `Mobile` (`WebGL: 0`) -> `Mobile_RPAsset.asset` (`Forward`, `m_RenderingMode: 0`) | `QualitySettings.asset`, `Mobile_RPAsset.asset`, `Mobile_Renderer.asset` |
| **Render Scale / MSAA / Upscaling** | `m_RenderScale: 1` (`1.0`) / `m_MSAA: 2` (`2x`) / `m_UpscalingFilter: 0` (`Automatic`) | `Mobile_RPAsset.asset` |
| **HDR / Tonemapping / Bloom** | `m_SupportsHDR: 1` / `Neutral` (`mode: 1`) / `Bloom intensity: 0.18` (`threshold: 1.05`) | `Mobile_RPAsset.asset`, `Module2VolumeProfile.asset` |
| **Compression / Fallback** | `Gzip` (`webGLCompressionFormat: 1`) / `Enabled` (`webGLDecompressionFallback: 1`) | `Module2-Web.asset`, `ProjectSettings.asset` |
| **Development Build / Code Optimization** | `Disabled` (`m_Development: 0`) / `Runtime Speed` (`m_CodeOptimization: 0`) | `Module2-Web.asset` (`WebGLPlatformSettings`) |
| **Data Caching / Multithreading / Wasm 2023** | `Enabled` (`1`) / `Disabled` (`0`) / `Enabled` (`1`) | `Module2-Web.asset` |
| **Initial / Max Memory / Growth** | `32 MB` / `2048 MB` / `Geometric` (`2`, step `0.2`, cap `96 MB`) | `Module2-Web.asset` |
| **Web Template** | `APPLICATION:Default` (`960 × 600`) | `Module2-Web.asset` |

---

## 11. URP and Custom Shader Compatibility Investigation

- **Quality Mapping:** `QualitySettings.asset` maps `WebGL` to `Mobile` (`Mobile_RPAsset.asset`, Forward renderer, no SSAO, 1024px 1-cascade shadows) and excludes `WebGL` from `PC` (`PC_RPAsset.asset`). Adjusting `Mobile_RPAsset.asset` to `Render Scale = 1.0` and `MSAA = 2x` improved Web sharpness without switching away from the WebGL-friendly Forward renderer.
- **Custom Shader (`Prethesis/URP Lit Double Sided`):** Static review confirmed `#pragma target 3.0` and URP Core `GLES3.hlsl` definitions for `FRONT_FACE_TYPE` / `FRONT_FACE_SEMANTIC` / `IS_FRONT_VFACE`. Student runtime verification in Chrome confirmed that double-sided chassis surfaces, restored textures, tempered glass, RGB emission, and live `_BaseColor` cloning render properly without pink error shaders or inverted dark faces.

---

## 12. GitHub Pages Constraints, Asset Licensing & Deployment Boundaries

### 12.1. GitHub & GitHub Pages Hosting Verification

| Constraint | Official GitHub Policy / Limit | Task 4.6 Verification Status |
|---|---|---|
| **Single-File Git Limit** | Hard block at **100 MiB** (warning at **50 MiB**). | **Verified:** Largest exported file is `experiment-render-scale-1-msaa-2x.data.unityweb` at `35,238,989` bytes (`33.607 MiB` / `35.239 MB`) — well below both `50 MiB` and `100 MiB`. |
| **Published Site Size vs. Repo Size** | **Published GitHub Pages site limit:** `1 GB`. **Repository size recommendations:** recommended `< 1 GB`, strongly advised `< 5 GB`. | **Verified (Local):** Exported Module 2 distribution is `43.171 MiB` (`45.268 MB`); total tracked web portal + modules + docs before Module 2 was `4.21 MiB`; `unity-projects/` is `35.14 MiB`. Total repository remains well under `1 GB`. |
| **Custom `Content-Encoding` Headers** | Standard GitHub Pages does not allow custom `Content-Encoding: br`/`gzip` headers for Unity sidecar files. | **Mitigated (Local):** Exported build uses `Gzip` + `Decompression Fallback` (`.unityweb`), verified on local Python `http.server`. **Production GitHub Pages headers remain untested until Phase 8.** |
| **Custom `COOP`/`COEP` Headers** | Not configurable on standard GitHub Pages. | **Verified:** `webGLThreadsSupport: 0` (single-threaded); no `COOP`/`COEP` dependency. |
| **Relative Paths & No Hardcoded URLs** | Required for `https://<user>.github.io/<repo>/` subpath deployment. | **Verified:** `modules/module2-graphical-application/index.html` uses only relative paths (`TemplateData/...`, `Build/...`), with `0` `localhost`, `127.0.0.1`, `file:///`, or root-absolute URLs. |
| **Git LFS & `.gitignore`** | LFS pointers break static Pages serving; `Build/` must not be ignored. | **Verified:** `0` Git LFS pointer files; `git check-ignore` confirmed `0` required distribution files ignored. |

### 12.2. Asset License & Attribution Verification

Reviewed [asset-attribution.md](./asset-attribution.md):
- `CUSTOM GAMING PC (FBX file)` by `Yolala3D | Y3D` (https://sketchfab.com/3d-models/custom-gaming-pc-fbx-file-00bb790319c045058290dfbb4873f3ac) is documented with **CC BY 4.0** license details, modification disclosures, and third-party hardware trademark cautions.
- The research repository documentation is complete; **user-visible CC BY 4.0 attribution in the Web Portal UI** (`#/module2` info bar or `#/about` / `#/docs`) remains scheduled for **Task 4.7** so the default Unity Web template is not redesigned prematurely in Task 4.6.

---

## 13. Build Profile Decisions and Rationale

The final selected build configuration (`experiment-render-scale-1-msaa-2x`) retains the `Gzip + Decompression Fallback` baseline for static hosting compatibility while applying two targeted URP rendering quality improvements (`Render Scale = 1.0`, `MSAA = 2x`) inside `Mobile_RPAsset.asset`. Rationale:
1. Preserves single-threaded WebGL 2.0 + Linear PBR + `Module2-Web` Build Profile reproducibility.
2. Adds only `+325` bytes (`+0.000718%`) to stored distribution size compared to the `Render Scale = 0.8 / MSAA = Off` Gzip baseline while visibly improving 3D product sharpness and geometric edge quality in student inspection.
3. Keeps largest file (`33.607 MiB`) safely below GitHub's `50 MiB` warning and `100 MiB` hard limit.

---

## 14. Beginner-Friendly Unity Editor Build Instructions (Reference Record)

*(Executed and confirmed by the student during Task 4.6.)*
1. Save `Assets/Scenes/Module2Scene.unity` and open `File > Build Profiles`.
2. Select `Web`, create/activate `Module2-Web`, and verify only `Module2Scene.unity` is enabled.
3. In the `Module2-Web` Build Profile's **Player Settings** override (not only global Project Settings), configure `Compression Format = Gzip`, `Decompression Fallback = Enabled`, `Development Build = Off`, `Code Optimization = Runtime Speed`, `Color Space = Linear`, `WebAssembly 2023 = Enabled`, `Native Multithreading = Disabled`, `WebGL Template = Default`.
4. In `Assets/Settings/Mobile_RPAsset.asset`, verify `Render Scale = 1.0`, `Anti Aliasing (MSAA) = 2x`, `HDR = Enabled`.
5. Export to an external staging folder outside the Git repository before auditing artifacts and copying the verified build to `modules/module2-graphical-application/`.

---

## 15. Actual Build Artifact and Size Analysis (Four-Build Audit)

All four staging builds under `D:\Dev\Workspace_code\tmp-module2-web-build\` were independently inspected and remeasured on `2026-12-14`. **Zero discrepancies** were found against the student's measurements.

### 15.1. Four-Build Summary Comparison

| Build Directory | Compression | Fallback | Render Scale | MSAA | Files | Total Bytes | Total MiB | Total MB (Decimal) | Largest File | Largest MiB |
|---|---|---|---|---|---:|---:|---:|---:|---|---:|
| `baseline-brotli-no-fallback` | Brotli | Off | `0.8` | Off | 17 | `33,141,144` | `31.606` | `33.141` | `baseline-gzip-fallback.data.br` | `24.623` |
| `baseline-gzip-fallback` | Gzip | On | `0.8` | Off | 17 | `45,267,844` | `43.171` | `45.268` | `baseline-gzip-fallback.data.unityweb` | `33.606` |
| `experiment-render-scale-1` | Gzip | On | `1.0` | Off | 17 | `45,267,903` | `43.171` | `45.268` | `experiment-render-scale-1.data.unityweb` | `33.606` |
| `experiment-render-scale-1-msaa-2x` *(Selected)* | Gzip | On | `1.0` | `2x` | 17 | `45,268,169` | `43.171` | `45.268` | `experiment-render-scale-1-msaa-2x.data.unityweb` | `33.607` |

*(Note: The first build directory was named `baseline-brotli-no-fallback` after the Build Profile override discovery, while its internal build filenames retained the prefix `baseline-gzip-fallback.*` with `.br` extensions.)*

### 15.2. Core Runtime Artifact Breakdown Across Builds

| Artifact Role | `baseline-brotli-no-fallback` | `baseline-gzip-fallback` | `experiment-render-scale-1` | `experiment-render-scale-1-msaa-2x` |
|---|---:|---:|---:|---:|
| `Build/*.data.*` | `25,819,388` B (`24.623 MiB`) | `35,238,708` B (`33.606 MiB`) | `35,238,755` B (`33.606 MiB`) | `35,238,989` B (`33.607 MiB`) |
| `Build/*.wasm.*` | `7,207,380` B (`6.873 MiB`) | `9,885,252` B (`9.427 MiB`) | `9,885,252` B (`9.427 MiB`) | `9,885,252` B (`9.427 MiB`) |
| `Build/*.framework.js.*` | `65,894` B (`0.063 MiB`) | `74,512` B (`0.071 MiB`) | `74,512` B (`0.071 MiB`) | `74,512` B (`0.071 MiB`) |
| `Build/*.loader.js` | `27,907` B (`0.027 MiB`) | `48,779` B (`0.047 MiB`) | `48,779` B (`0.047 MiB`) | `48,779` B (`0.047 MiB`) |
| `index.html` | `6,461` B (`0.006 MiB`) | `6,479` B (`0.006 MiB`) | `6,491` B (`0.006 MiB`) | `6,523` B (`0.006 MiB`) |
| `TemplateData/*` (12 files) | `14,114` B (`0.013 MiB`) | `14,114` B (`0.013 MiB`) | `14,114` B (`0.013 MiB`) | `14,114` B (`0.013 MiB`) |

### 15.3. Final Export & SHA-256 Integrity Verification

The selected build (`experiment-render-scale-1-msaa-2x`, `17` generated files, `45,268,169` bytes / `43.171 MiB` / `45.268 MB`) was copied unmodified into `modules/module2-graphical-application/`, replacing only the Phase 2 placeholder `index.html` (`4,772` bytes). All **17/17 files passed SHA-256 verification (`0` mismatches)**:

| Relative Path in `modules/module2-graphical-application/` | Size (Bytes) | Size (MiB) | SHA-256 Prefix (First 16 Hex) | Status |
|---|---:|---:|---|---|
| `Build/experiment-render-scale-1-msaa-2x.data.unityweb` | `35,238,989` | `33.607` | `860D7544CFE88CDC` | MATCH |
| `Build/experiment-render-scale-1-msaa-2x.wasm.unityweb` | `9,885,252` | `9.427` | `95269C592E99CB41` | MATCH |
| `Build/experiment-render-scale-1-msaa-2x.framework.js.unityweb` | `74,512` | `0.071` | `EE52CBB3B2EA36D0` | MATCH |
| `Build/experiment-render-scale-1-msaa-2x.loader.js` | `48,779` | `0.047` | `08AE6B457EE2772C` | MATCH |
| `index.html` | `6,523` | `0.006` | `67EBD025BE6AFDFF` | MATCH |
| `TemplateData/unity-logo-light.png` | `3,077` | `0.003` | `002990AEA0D94683` | MATCH |
| `TemplateData/unity-logo-dark.png` | `3,042` | `0.003` | `C1B72D26C096487D` | MATCH |
| `TemplateData/favicon.ico` | `2,305` | `0.002` | `9C13BEB90EE8F705` | MATCH |
| `TemplateData/webmemd-icon.png` | `1,670` | `0.002` | `C56F549460CEDDA` | MATCH |
| `TemplateData/style.css` | `1,666` | `0.002` | `6ECC2390EB4FADD5` | MATCH |
| `TemplateData/unity-logo-title-footer.png` | `1,151` | `0.001` | `9E8B3BDB67C2446D` | MATCH |
| `TemplateData/MemoryProfiler.png` | `665` | `0.001` | `0CE87BE20D0C24AB` | MATCH |
| `TemplateData/fullscreen-button.png` | `175` | `0.000` | `21221581673A54B8` | MATCH |
| `TemplateData/progress-bar-empty-light.png` | `109` | `0.000` | `143696C060AD43D6` | MATCH |
| `TemplateData/progress-bar-empty-dark.png` | `96` | `0.000` | `BBEE7131AFE8A336` | MATCH |
| `TemplateData/progress-bar-full-light.png` | `84` | `0.000` | `12395EA785480C5C` | MATCH |
| `TemplateData/progress-bar-full-dark.png` | `74` | `0.000` | `3306A6244DCB3926` | MATCH |

---

## 16. Experimental Evaluation & Browser Observations

### 16.1. Compression Configuration Comparison

- **Size Difference:** `baseline-gzip-fallback` (`45,267,844` B) is `12,126,700` bytes larger than `baseline-brotli-no-fallback` (`33,141,144` B)—approximately **`+36.59%`** relative to the Brotli baseline.
- **Methodological Note:** Because **both** the compression algorithm (`Brotli` -> `Gzip`) **and** `Decompression Fallback` (`Off` -> `On`) changed between these two builds, this result compares two complete deployment configurations rather than isolating the compression algorithm alone.
- **Build Duration Caveat:** The student recorded `1,539.005 s` for the first build and `19.809 s` for the second build. This difference is heavily confounded by cold vs. incremental IL2CPP/Emscripten/Bee build caching and build-state differences; it **cannot** be used to conclude that Gzip is inherently faster to build than Brotli.

### 16.2. Rendering Quality Experiments (Render Scale & MSAA)

- **Distribution Size Impact:**
  - `baseline-gzip-fallback` -> `experiment-render-scale-1` (`Render Scale 0.8 -> 1.0`): **`+59` bytes** (`+47` B in `.data.unityweb`, `+12` B in `index.html`).
  - `experiment-render-scale-1` -> `experiment-render-scale-1-msaa-2x` (`MSAA Off -> 2x`): **`+266` bytes** (`+234` B in `.data.unityweb`, `+32` B in `index.html`).
  - Total (`baseline-gzip-fallback` -> `experiment-render-scale-1-msaa-2x`): **`+325` bytes** (~**`0.000718%`**).
  - *Attribution Caveat:* Exact byte-level deltas should not be attributed solely to rendering parameters, because output build filenames embedded in `index.html` and serialized asset metadata also differ between builds.
- **Why Rendering Changes Barely Affect Package Size:** `Render Scale` and `MSAA` are serialized pipeline configuration fields in `Mobile_RPAsset.asset` rather than new meshes or textures. Their primary cost occurs at **runtime** on the GPU (render-target pixel count, fragment shading work, and multisample framebuffer bandwidth), not in static download storage.
- **Theoretical Pixel Count:** Increasing `Render Scale` from `0.8` to `1.0` at a fixed output canvas resolution scales internal render-target pixel count by $(1.0 / 0.8)^2 = 1.5625$ (**`+56.25%`**). However, this does **not** imply a proportional `+56.25%` increase in total frame time or decrease in FPS, because real frame time also includes CPU/WASM scripting, draw-call submission, vertex processing, and browser compositing.
- **Qualitative Student Visual Observations (Staging Builds in Chrome):**
  - `Render Scale = 1.0` visibly improved perceived sharpness of the motherboard, GPU, cables, and chassis details.
  - `MSAA = 2x` provided an additional apparent improvement in geometric edge quality.
  - Customization panel uGUI text sharpness did not noticeably improve from 3D `Render Scale` / `MSAA` alone.
  - Interactive orbit, zoom, and color customization remained satisfactory on the tested machine.
  - *Observation Caveat:* These are qualitative visual inspections with minor camera pose differences between comparison screenshots; no FPS, GPU frame time, runtime memory, or effective hardware MSAA sample counts were measured.

### 16.3. Confirmed Student Final Rendering Verification (Staging Build — 10/10 Passed)

Manual student checks performed on `experiment-render-scale-1-msaa-2x` over local Python HTTP server in Chrome:

1. Accepted rendering configuration (`Mobile_RPAsset`, `Render Scale = 1.0`, `MSAA = 2x`) — **Passed**
2. Satisfactory visual quality — **Passed**
3. Orbit camera interaction — **Passed**
4. Bounded zoom interaction (`0.45`–`2.5`) — **Passed**
5. Five color presets and `Original White` restoration — **Passed**
6. UI/camera input isolation (`320 × 380` center-left panel) — **Passed**
7. Lighting, geometry, textures, and custom double-sided shader compatibility — **Passed**
8. No newly observed function-blocking runtime errors — **Passed**
9. Successful reload and runtime initialization — **Passed**
10. Build-size and individual-file-limit verification — **Passed**

### 16.4. Browser Console & Network Evidence (Chrome)

- **Runtime Initialization Evidence:** Confirmed Unity `6000.6.3f1`, WebAssembly runtime initialization, WebGL 2.0 context creation, OpenGL ES 3.0-compatible graphics environment, Input System initialization, PhysX single-threaded backend, cache revalidation, and successful JS Gzip decompression fallback over Python `http.server`.
- **Earlier Gzip Baseline Network Observation (Not Applied to Experiment B):** On a local reload of `baseline-gzip-fallback`, DevTools Network showed `.framework.js.unityweb` (`HTTP 304`, `17 ms`), `.wasm.unityweb` (`HTTP 200`, `107 ms`), `.data.unityweb` (`HTTP 304`, `27 ms`), ~`9,887 kB` transferred, Network Finish `321 ms`. This represents a **local cached reload**, not a cold-cache Internet load benchmark, not total application startup time, and not a measurement of Experiment B.
- **Persistent Non-Blocking Warnings Observed:**
  - Unity loader recommendation to configure server `Content-Encoding: gzip` (expected under Python `http.server` with Decompression Fallback).
  - Browser `AudioContext` autoplay restriction; Experiment B additionally logged `Audio context resumed after 5.053 seconds.`
  - URP post-processing shader warnings for `GaussianDepthOfField`, `BokehDepthOfField`, `PaniniProjection`, and `Edge Adaptive Spatial Upsampling (FSR)`. `Module2VolumeProfile.asset` contains only `Neutral` Tonemapping and `Bloom` (no Depth of Field or Panini overrides), and the FSR warning does **not** imply FSR upscaling is actively executing. These warnings were non-blocking and were intentionally left un-suppressed to avoid modifying URP stripping or shader assets.

---

## 17. Final Standalone Verification Checklist (Repository Distribution Path)

Serve the repository root on **port `8001`** (avoiding conflict with any existing staging server on port `8000`):

```powershell
cd "D:\Dev\Workspace_code\prethesis-web-graphics-research"
python -m http.server 8001 --bind 127.0.0.1
```

Open: `http://127.0.0.1:8001/modules/module2-graphical-application/index.html`

| # | Repository-Path Standalone Acceptance Criterion | Status | Observed Result |
|---:|---|---|---|
| 1 | Application loads cleanly from `modules/module2-graphical-application/index.html` over HTTP `127.0.0.1:8001`. | **Passed** | Student-confirmed manual check. |
| 2 | Zero missing required runtime resources (`Build/*`, `TemplateData/*`; no unexpected `404` responses). | **Passed** | Student-confirmed manual check. |
| 3 | Relative path resolution works under the `/modules/module2-graphical-application/` subdirectory. | **Passed** | Student-confirmed manual check. |
| 4 | PC case appearance, `#1E293B` background, lighting, tempered glass, RGB emission, restored textures, and double-sided shader render properly. | **Passed** | Student-confirmed manual check. |
| 5 | 360° horizontal orbit, bounded vertical pitch, floor clearance, and bounded zoom (`0.45`–`2.5`) operate smoothly. | **Passed** | Student-confirmed manual check. |
| 6 | All 5 chassis color presets update only the 8 approved `M_ChassisShell` slots, and `Original White` restores original Base Color. | **Passed** | Student-confirmed manual check. |
| 7 | UI/camera input isolation works on the `320 × 380` center-left panel (clicks/scrolls on UI do not move the camera). | **Passed** | Student-confirmed manual check. |
| 8 | Browser reload (`F5`) re-initializes the viewer cleanly. | **Passed** | Student-confirmed manual check. |
| 9 | DevTools Console & Network show expected JS fallback execution and zero new function-blocking errors. | **Passed** | Student-confirmed manual check (previously noted non-blocking warnings remain documented). |

> **Verification Attribution Note:** All 9/9 checks above (and the 10/10 staging rendering checks in Section 16.3) are **student-performed manual acceptance checks**, not agent-executed automated browser tests. No additional Console logs, Network timings, FPS values, screenshots, or runtime memory metrics were fabricated.

---

## 18. Known Limitations and Deferred Work

1. **No Measured Performance Metrics:** No quantitative FPS, frame-time, or GPU timing statistics were collected *(deferred to Task 4.8)*.
2. **No Measured Runtime Memory:** No WASM heap or GPU memory profiling was performed *(deferred to Task 4.8)*.
3. **No Effective MSAA Sample-Count Verification:** `MSAA = 2x` is verified in `Mobile_RPAsset.asset`, but effective WebGL 2.0 hardware multisample count was not queried at runtime *(deferred to Task 4.8)*.
4. **No Cold-Cache Internet Benchmark:** Recorded Network timings reflect a local cached reload of the Gzip baseline only *(deferred to Task 4.8 / Phase 8)*.
5. **Persistent Non-Blocking Warnings:** `Content-Encoding: gzip` advisory, `AudioContext` autoplay notice, and URP `GaussianDepthOfField`/`BokehDepthOfField`/`PaniniProjection`/`FSR` shader warnings remain present *(observed limitation; non-blocking)*.
6. **Untested Production Hosting Headers:** Real GitHub Pages HTTP headers (`Content-Type`, caching, `Content-Encoding`) remain unverified until **Phase 8** deployment.
7. **Single-Browser Scope:** Only Chrome was tested in Task 4.6; Firefox, Edge, and Safari compatibility evaluation is deferred to **Task 4.8**.
8. **Iframe & Portal Lifecycle Deferred:** Portal `#/module2` iframe embedding, responsive canvas sizing, CC BY 4.0 UI attribution, and route-switch memory behavior are deferred to **Tasks 4.7–4.8**.
9. **Fixed Default Web Template:** The exported `index.html` uses Unity's fixed `960 × 600` desktop `Default` template layout *(portal-oriented refinement deferred to Task 4.7)*.

---

## 19. Conceptual Knowledge Check

### Questions

1. Why did the first Web build output `.br` files even after the student changed global `Project Settings > Player > Web > Publishing Settings` to `Gzip` and `Decompression Fallback = Enabled`?
2. Why is the `+36.59%` size difference between `baseline-brotli-no-fallback` and `baseline-gzip-fallback` a **deployment-configuration comparison** rather than an isolated Brotli-vs-Gzip algorithm benchmark?
3. Why did increasing `Render Scale` (`0.8` -> `1.0`) and `MSAA` (`Off` -> `2x`) change the distribution size by only `+325` bytes (`0.000718%`), even though `Render Scale = 1.0` increases internal pixel count by `+56.25%`?
4. How does Unity's **IL2CPP build-time AOT compilation** differ from **browser-side WebAssembly compilation**?
5. Why can the local Chrome Network measurement (`321 ms`, `HTTP 304` on `.data` and `.framework.js`) **not** be reported as Experiment B's cold-cache Internet load time?

### Answer Key

1. Because the active Unity 6 Build Profile (`Module2-Web.asset`) stored its own Player Settings override snapshot (`m_PlayerSettingsYaml`) with `webGLCompressionFormat: 0` (Brotli) and `webGLDecompressionFallback: 0` (Off), which took precedence over global `ProjectSettings.asset` during the build.
2. Because two variables changed simultaneously: the compression algorithm (`Brotli` -> `Gzip`) and `Decompression Fallback` (`Off` -> `On`). The observed `+20,872`-byte difference in `*.loader.js` (`27,907` B vs. `48,779` B) reflects the difference between those two deployment configurations rather than an isolated measurement of the decompressor alone.
3. `Render Scale` and `MSAA` are lightweight serialized fields inside `Mobile_RPAsset.asset` rather than new mesh or texture assets. Their cost occurs at **runtime** on the GPU (render-target pixel shading and multisample memory bandwidth), not in static download storage.
4. IL2CPP + Emscripten runs at **build time** to translate C# CIL and Unity C++ engine code into portable `wasm32` bytecode (`.wasm`). Browser-side WebAssembly compilation runs at **load/runtime** inside the browser's JS/Wasm engine (e.g., V8) to validate and compile that portable `.wasm` bytecode into native machine code for the user's CPU.
5. Because that measurement was recorded on an earlier build (`baseline-gzip-fallback`), over `127.0.0.1` loopback with no Internet latency/bandwidth constraints, during a cached reload (`HTTP 304 Not Modified`), and measures network finish rather than full WASM compilation and scene startup time.

---

## 20. References

- **Unity `6000.6.3f1` Installed Offline Manual (`Editor/Data/Documentation/en/Manual/`):**
  - *Unity - Manual: Web Build folder* (`webgl-building.html`)
  - *Unity - Manual: Deploy a Web application* (`webgl-deploying.html`)
  - *Unity - Manual: Web Player settings* (`class-PlayerSettingsWebGL.html`)
  - *Unity - Manual: Introduction to build profiles* (`build-profiles.html`)
  - *Unity - Manual: Memory in Unity Web* (`webgl-memory.html`)
  - *Unity - Manual: IL2CPP scripting back end* (`scripting-backends-il2cpp.html`)
- **Unity `6000.6.3f1` Installed Offline ScriptReference (`Editor/Data/Documentation/en/ScriptReference/`):**
  - `WebGLCompressionFormat.html`, `WebGLExceptionSupport.html`, `WebGLMemoryGrowthMode.html`, `WebGLPowerPreference.html`, `WebGLLinkerTarget.html`, `WebGLTextureSubtarget.html`
- **Unity Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.6.0`):**
  - Project-local serialized pipeline configuration (`Assets/Settings/Mobile_RPAsset.asset`, `Assets/Settings/PC_RPAsset.asset`) and URP Core GLES3 shader API macros (`com.unity.render-pipelines.core`, `ShaderLibrary/API/GLES3.hlsl`).
- **GitHub Documentation (Web Search Verified):**
  - GitHub Docs — *About large files on GitHub* (100 MiB file block, 50 MiB warning, repository size recommendations): https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github
  - GitHub Docs — *GitHub Pages limits* (1 GB published site limit, 100 GB/month soft bandwidth limit): https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits
- **Asset Licensing:**
  - Creative Commons — *Attribution 4.0 International (CC BY 4.0)*: https://creativecommons.org/licenses/by/4.0/
  - Project attribution record: [asset-attribution.md](./asset-attribution.md)
