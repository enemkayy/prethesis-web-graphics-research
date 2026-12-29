# Phase 5 – Task 5.9: Gameplay & Browser Compatibility Testing

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` → `modules/module3-webgame/`, integrated at `#/module3`)
- **Phase & Task:** Phase 5 – Task 5.9 (*Test gameplay and browser compatibility*)
- **Current Stage:** **Stage A — Research, Existing Implementation Audit & Evaluation Plan (`ACCEPTED`)**; **Stage B — Student Manual Verification in Google Chrome & Microsoft Edge (`COMPLETED` — `32/32` browser-specific gameplay executions accepted)**; **Stage C — Evaluation & Finalization (`COMPLETED`)**
- **Development Branch:** `feature/phase5-module3-webgame`
- **Accepted Baseline Commit:** `cf092fa` *(clean working tree verified prior to Task 5.9 edits; Tasks 5.1–5.8 completed and committed; `4/4` compiled `Build/` binaries verified SHA-256 identical to `cf092fa`)*
- **Target Build Baseline (Preserved Byte-for-Byte):** Unity `6000.6.3f1 (45d8eee7de74)`, URP `17.6.0` (`Mobile_RPAsset` Option 1), Input System `1.20.0` (New Input System only), uGUI `2.6.0`, Built-in 3D Physics (PhysX), WebGL 2.0, `wasm32` / WebAssembly 2023, Gzip + Decompression Fallback (`.unityweb`), Data Caching (`webGLDataCaching: 1`), Single-Threaded (`webGLThreadsSupport: 0`), Release (`Runtime Speed`), `17` files (`14,371,641` B / `13.7059 MiB` stored)
- **Prior Stage C Evidence Baseline:** Task 5.8 Stage C (Google Chrome): `15/15` executed (`14` PASS, `1` accepted keyboard accessibility limitation on embedded HTML controls after Unity initialization)
- **Last Updated:** 2026-12-29
- **Status:** **Completed (`[x]` in `TASKS.md`)** — All eight measurable acceptance criteria (`AC-5.9-01`–`AC-5.9-08`) are satisfied (`AC-5.9-07` accepted with the preserved Task 5.8 keyboard accessibility limitation; optional `BC-10` cold/warm startup observation `Not Executed (Optional)`). Phase 5 (Module 3 – Web Games) is complete at local static-HTTP verification scope; live GitHub Pages deployment verification remains in **Phase 8**.

---

## 1. Research Objectives, Learning Outcomes & Epistemic Discipline

### 1.1. Research Objectives

Task 5.9 concludes **Phase 5 (Module 3 – Web Games)** by designing and (in Stage B, following review) executing a structured, reproducible **functional gameplay evaluation** and **desktop browser compatibility evaluation** across both standalone (`modules/module3-webgame/index.html`) and Web Portal-integrated (`#/module3`) execution contexts.

Specifically, **Stage A** investigates and establishes five research foundations before any live browser testing begins:

1. **Desktop Browser Compatibility Requirements for Unity Web:** Document the baseline platform requirements for Unity `6000.6` Web builds—64-bit browser execution, WebGL 2.0, WebAssembly (`wasm32`) and WebAssembly 2023 features, HTML5 standards compliance, and static-hosting constraints (Gzip + Decompression Fallback without custom `Content-Encoding` or `COOP`/`COEP` headers).
2. **Browser Input, Focus, Pointer Lock, Fullscreen & User Activation Policies:** Explain how browser security models—transient vs. sticky user activation, activation consumption, iframe focus transfer, W3C Pointer Lock 2.0, `Escape` escape-hatch guarantees, Fullscreen API permissions, and Unity's `WebGLInput` settings—govern first-person browser gameplay.
3. **Browser-Engine Differences (Chromium vs. Gecko vs. WebKit):** Analyze architectural and behavioral divergences across **Chromium (Blink + V8)**, **Gecko (SpiderMonkey)**, and **WebKit (JavaScriptCore)**, establishing strict non-generalization boundaries when only Chromium-family browsers (Google Chrome and Microsoft Edge) are locally available.
4. **Functional Gameplay Evaluation vs. Performance Evaluation:** Distinguish systematic verification of gameplay correctness, physics/collider invariants, interaction state machines, and lifecycle stability from quantitative performance benchmarking, while specifying an optional, reproducible lightweight startup-observation protocol separating cold-cache and warm-cache localhost loading.
5. **WebGL Runtime Lifecycle, Caching & Cleanup Limitations:** Analyze HTTP caching vs. Unity IndexedDB `Data Caching`, shared `#module-iframe` retention vs. document replacement, cooperative `unityInstance.Quit()` during `pagehide`, BFCache restoration (`PageTransitionEvent.persisted`), non-shrinking WebAssembly linear memory high-water marks, and opaque browser GPU memory.

### 1.2. Learning Outcomes

After studying this document and executing Stage B, the student should be able to:

- Explain why a Unity Web game that passes in Unity Editor Play Mode still requires dedicated desktop browser testing for Pointer Lock, keyboard focus boundaries, `Escape` handling, Fullscreen transitions, and iframe route lifecycles.
- Distinguish **Chromium-family parity** (Google Chrome and Microsoft Edge sharing Blink, V8, and ANGLE) from **cross-engine compatibility** (Gecko/Firefox and WebKit/Safari) without over-generalizing test results.
- Audit an actual Unity scene and prefab hierarchy against test expectations—identifying exact component wiring (including which desktop props carry `InteractableObject` versus fixed obstacle props) directly from source files rather than assumptions.
- Separate **functional gameplay evaluation** (does every movement, boundary, raycast, rotation, placement, cancellation, and focus-cleanup invariant hold?) from **performance evaluation** (startup latency, frame pacing, memory footprint), and separate **cold-cache** from **warm-cache** localhost loading cleanly.
- Interpret WebGL/WebAssembly teardown limitations honestly (why `iframe` hiding retains memory, why `pagehide` `Quit()` is best-effort, and why HTTP cache clearing alone does not clear Unity's IndexedDB `UnityCache`).

### 1.3. Evidentiary Separation Policy

Every technical claim in this document is categorized into one of four explicit evidentiary tiers:

| Tier | Definition | Examples in This Document |
|---|---|---|
| **Implementation Fact (Repository-Verified)** | Directly observed in Unity C# scripts, `.prefab` YAML, `Module3Scene.unity`, `ProjectSettings/*.asset`, `modules/module3-webgame/index.html`, `js/router.js`, or host OS/browser filesystem inspection. | Exact `6` `InteractableObject` instances + `2` fixed desktop props (`Monitor`, `DesktopPC`); `31` scene `BoxCollider`s; `MouseLook.cs:273` `stickyCursorLock = false`; Chrome `159.0.8154.113` and Edge `159.0.4402.78` installed on Windows 11 `10.0.26300`. |
| **Documented Platform Behavior** | Specified by authoritative Unity `6000.6` documentation, W3C/WHATWG specifications, or MDN Web Docs. | Unity 6 requires 64-bit browsers with WebGL 2.0 & WebAssembly; WebAssembly 2023 feature-level prerequisites (Chrome 91+, Firefox 89+, Safari 16.4+ — not full-prototype compatibility guarantees); transient user activation consumption by `requestFullscreen()`; `pointer-lock` is not a Chromium Permissions-Policy directive. |
| **Hypothesis (Unproven Runtime Inference)** | Engineering expectation inferred from code + specifications that has **not** yet been observed in the target browser/context. | Gecko (Firefox) and WebKit (Safari) Pointer Lock, Fullscreen, and IndexedDB-in-iframe behavior (untested on this Windows host); live GitHub Pages CDN/HTTPS response behavior (deferred to Phase 8); quantitative cold/warm startup latency (`BC-10` not executed). |
| **Measured / Observed Result** | Recorded strictly from an executed test or audit, with explicit attribution (Student-Observed vs. Agent-Verified). | Accepted Task 5.6 Play Mode `13/13 PASS`; Task 5.7 standalone Chrome smoke test; Task 5.8 Stage C Chrome `15/15` (`14` PASS, `1` accepted keyboard accessibility limitation); **Task 5.9 Stage B Student Manual Verification: `32/32` browser-specific gameplay executions accepted (`16/16` Chrome, `16/16` Edge), preserving the accepted Task 5.8 keyboard accessibility limitation; Agent `4/4` `Build/` SHA-256 parity audit PASS; `BC-10` `Not Executed (Optional)`** (zero fabricated FPS, startup timing, GPU memory, or live-session version logs). |

> **Source-Configured Numerical Parameters vs. Manual Browser Observations:** Serialized Unity values verified in source code and scene YAML—such as `moveSpeed = 2 m/s`, pitch bounds `[-80°, +80°]`, `rotationStepDegrees = 45°`, `maxInteractionDistance = 3.0 m`, `Main Camera Near = 0.05 m`, `StepOffset = 0.20 m`, and `DeskBig`/`DeskMat` top elevations (`0.750 m` / `0.753 m`)—are **implementation facts**, **not** independently measured browser results. During Stage B manual browser testing, testers verify the corresponding **observable functional behaviors** (e.g., consistent locomotion without diagonal speed boost, bounded vertical look without camera inversion, discrete yaw steps returning to the original heading after `8` taps, out-of-range vs. in-range reach, flush visual seating atop `DeskBig` and `DeskMat` without clipping) and must **not** report configured numerical constants as measured browser outputs unless an explicit measurement method is executed.

---

## 2. Theoretical & Web Platform Research

### 2.1. Desktop Browser Compatibility Requirements (Unity Web, WebGL 2.0 & WebAssembly)

Per Unity `6000.6` official Web documentation (*Browser compatibility*, *Web graphics*, *Web Player settings*):

1. **WebGL 2.0 Mandatory (WebGL 1.0 Removed):** Unity 6 Web builds render exclusively through **WebGL 2.0** (aligned with OpenGL ES 3.0 / GLSL ES 3.00). Legacy WebGL 1.0 support is deprecated/removed. On Windows Chromium browsers (Chrome and Edge), WebGL 2.0 commands are translated through **ANGLE** onto Direct3D 11 and the host GPU driver.
2. **64-Bit Browser & WebAssembly 2023 (`webWasm2023: 1`):** Module 3 is compiled with `IL2CPP` + Emscripten targeting `wasm32` (`webGLLinkerTarget: 1`) with **WebAssembly 2023** enabled (`Module3-Web.asset` verified in Task 5.7). WebAssembly 2023 uses native Wasm exceptions, SIMD, BigInt integration, bulk memory operations, and non-trapping float-to-int conversions. Documented **feature-level minimum browser versions** for WebGL 2.0 + WebAssembly 2023 language features are **Google Chrome 91+**, **Microsoft Edge 91+**, **Mozilla Firefox 89+**, and **Apple Safari 16.4+** (macOS; Safari 15 introduced WebGL 2.0 while Safari 16.4 added full WebAssembly 2023 feature coverage). **Important Qualification:** These version thresholds represent **feature-level prerequisites only**, **not** guarantees that the entire Unity `6000.6` Module 3 prototype (including Pointer Lock, Fullscreen, URP WebGL 2.0 shaders, and embedded iframe behavior) is compatible with or verified on those historical browser versions.
3. **Static Hosting Packaging Constraints:** Module 3 exports with **Gzip compression + Decompression Fallback** (`webGLCompressionFormat: 1`, `webGLDecompressionFallback: 1`, `webProgressiveAssetLoading: 0`, producing `.unityweb` payloads) and **single-threaded execution** (`webGLThreadsSupport: 0`). This eliminates server-side `Content-Encoding: gzip/br` and cross-origin isolation (`COOP`/`COEP` for `SharedArrayBuffer`) requirements so the build loads over plain local static HTTP (`python -m http.server`) and standard GitHub Pages.
4. **Desktop Input Baseline:** Unity officially supports desktop Chrome, Edge, Firefox (Windows/macOS/Linux), and Safari (macOS). Module 3 additionally depends on a physical desktop **keyboard** (`WASD`, `E`, `R`, `Q`, `Escape`) and **mouse with HTML5 Pointer Lock**; touch/mobile controls are intentionally out of scope.

### 2.2. Browser Keyboard Focus, Pointer Lock, Fullscreen API & User Activation

First-person browser games interact with four tightly coupled web-platform security mechanisms:

| Mechanism | Documented Standard / Unity Behavior | Concrete Impact on Module 3 (`#/module3`) |
|---|---|---|
| **Browsing-Context Keyboard Focus** | Keyboard events (`keydown`/`keyup`) dispatch strictly to the focused browsing context (`document.activeElement` chain). | `js/router.js:602` calls `mainEl.focus({ preventScroll: true })` on route navigation, so initial keyboard focus resides in the **parent portal**. Clicking `#unity-canvas` transfers focus into `#module-iframe` (reinforced by `pointerdown` → `canvas.focus({ preventScroll: true })` in `modules/module3-webgame/index.html:584-590`). |
| **Unity Keyboard Capture (`WebGLInput.captureAllKeyboardInput`)** | Defaults to `true` in Unity Web: once the iframe document holds focus, Unity captures keyboard events directed to the iframe window/document (it does **not** steal keys from the parent portal). | Explains why `WASD`/`E`/`R`/`Q` work reliably once the iframe is focused, and is a **possible contributing factor** (not proven root cause) to the accepted Task 5.8 limitation where `Tab` and `Enter`/`Space` on the embedded HTML `Fullscreen` button remain limited after Unity initialization. |
| **User Activation (Transient vs. Sticky)** | MDN / HTML Living Standard: **Transient activation** (`navigator.userActivation.isActive`) is granted briefly by trusted discrete user events (`click`, `mousedown`, `pointerdown`, non-reserved `keydown` — not `mousemove`/`wheel`) and is **consumed** by sensitive APIs such as `requestFullscreen()`. **Sticky activation** (`hasBeenActive`) persists for the session (e.g., unlocking `AudioContext`). | Both `requestPointerLock()` and `requestFullscreen()` require fresh transient activation. Module 3 separates these actions into distinct user gestures: clicking `#unity-fullscreen-button` enters Fullscreen while unlocked, and clicking `#unity-canvas` requests Pointer Lock afterward—avoiding the documented activation-consumption failure where calling `requestFullscreen()` before `requestPointerLock()` in the same click handler fails. |
| **HTML5 Pointer Lock 2.0 & `Escape` Bail-Out** | Unsandboxed same-origin iframes allow `requestPointerLock()` by default (`sandbox` requires `allow-pointer-lock`; `pointer-lock` is **not** a recognized Chromium `Permissions-Policy` `allow` token). Browsers reserve `Escape` as an unconditional user exit from Pointer Lock and may throttle rapid automated re-lock loops. | `#module-iframe` (`index.html:1665-1678`) is unsandboxed and grants `allow="... fullscreen;"` + `allowfullscreen`. `MouseLook.cs:273` sets `WebGLInput.stickyCursorLock = false` so browser `Escape` immediately syncs Unity `Cursor.lockState` to `None`, restoring cursor visibility (`L204-216`) and triggering `PlayerInteraction.ResetInteractionState()` (`L259-266`). |

### 2.3. Browser-Engine Differences: Chromium vs. Gecko vs. WebKit

A desktop browser pairs a **layout/rendering/WebGL host engine** with a **JavaScript/WebAssembly engine**. Differences across engine families directly affect Unity Web games:

| Engine Family | Representative Browsers | JS / Wasm Engine | Documented Behavioral Differences Relevant to Module 3 | Local Host Status (`2026-12-28`) |
|---|---|---|---|---|
| **Chromium** | Google Chrome, Microsoft Edge | Blink + **V8** (ANGLE → Direct3D 11 on Windows) | Both browsers share the Chromium rendering, WebGL/ANGLE, V8 Wasm, and Pointer Lock core, though release versions, browser chrome, permission UI, and default policies can differ slightly. Chromium supports Promise-returning `requestPointerLock()` and may enforce brief post-`Escape` re-lock throttling under rapid repeated lock/escape loops; `pointer-lock` in `<iframe allow>` triggers an unrecognized-feature warning. | **Available & Required:** Chrome `159.0.8154.113` and Edge `159.0.4402.78` installed on Windows 11. |
| **Gecko** | Mozilla Firefox | Gecko + **SpiderMonkey** | Independent WebGL/ANGLE/shader translation path, SpiderMonkey Wasm tiering, and strict event-driven `pointerlockchange`/`pointerlockerror` handling with historically strict Fullscreen + Pointer Lock anti-spoofing focus policies. `Escape` exit behavior when combining Fullscreen and Pointer Lock can differ from Chromium. | **Not Installed** on current Windows host (`Not Available / Untested` unless installed before Stage B). |
| **WebKit** | Apple Safari (macOS) | WebKit + **JavaScriptCore** | Independent WebGL 2.0 (Metal backend on macOS) and JavaScriptCore Wasm engine. Unity documentation notes **IndexedDB limitations inside `<iframe>` contexts in Safari** (directly relevant to `webGLDataCaching: 1`), and WebKit exhibits stricter transient-activation / Pointer Lock sequencing inside Fullscreen windows. Safari 16.4+ is a documented feature-level prerequisite for WebAssembly 2023 (not a full-prototype compatibility guarantee). | **Unavailable** on Windows 11 host (`Unavailable / Untested`). |

> **Strict Non-Generalization Rule:** Because **Google Chrome** and **Microsoft Edge** both run on the **Chromium (Blink + V8)** engine, passing results across Chrome and Edge confirm **Chromium-family desktop compatibility** and check for browser-wrapper/version divergences between Chrome and Edge—they **never** establish compatibility on **Gecko (Firefox)** or **WebKit (Safari)**. Untested browsers are recorded transparently as unavailable/untested, never as passed or failed.

### 2.4. Functional Gameplay Evaluation vs. Performance Evaluation

| Evaluation Dimension | Functional Gameplay Evaluation (**Primary Scope of Task 5.9**) | Performance Evaluation (**Optional Lightweight Observation Only**) |
|---|---|---|
| **Core Research Question** | Does every gameplay mechanic, physics boundary, placement invariant, focus/Pointer Lock rule, UI state, and iframe lifecycle transition behave accurately and reliably across tested browsers? | How fast does the runtime start under cold vs. warm caches, how steady is visual frame pacing, and how does browser process memory evolve across transitions? |
| **Primary Verification Evidence** | Deterministic pass/fail behavioral checklists (movement, collisions, pitch clamping, all props, SAT mat transitions, unshrunk OBB rejection, cancellation, focus loss, Pointer Lock/Fullscreen recovery, route switching, Console/Network error checks). | Reproducible timing/resource measurements under controlled isolated profiles (cold vs. warm localhost startup, optional Task Manager memory snapshots, qualitative smoothness observations). |
| **Hardware & Variance Sensitivity** | Low — functional invariants (e.g., `DeskBig` edge rejection, `Escape` cancelling held preview, zero `404`s) must hold regardless of laptop CPU/GPU tier. | High — depends heavily on CPU/GPU adapter (Intel UHD vs. NVIDIA RTX), Windows power plan, display refresh (`144 Hz`), DevTools overhead, and cache state. |
| **Task 5.9 Scope Discipline** | **Mandatory** across Chrome and Edge (standalone + portal-integrated). | **Optional & Lightweight:** Only a clean, reproducible localhost cold-cache vs. warm-cache startup protocol is specified (Section 5.3). Heavy rAF/memory stress benchmarking is **not** required to pass Task 5.9, and **zero** performance numbers are fabricated or assumed prior to measurement. |

### 2.5. WebGL Runtime Lifecycle, Browser Caching & Resource-Cleanup Limitations

1. **Two-Layer Browser Caching (HTTP Cache vs. Unity IndexedDB `Data Caching`):**
   - **HTTP Cache:** Caches fetched static responses (`index.html`, `style.css`, `module3-webgame.loader.js`, and `.unityweb` files) and supports conditional revalidation (`HTTP 304 Not Modified`) or memory/disk cache reuse.
   - **Unity IndexedDB Data Caching (`webGLDataCaching: 1`):** Unity's loader caches decompressed/downloaded build asset payloads inside browser **IndexedDB** (`UnityCache`) independently of the HTTP cache. **Critical methodological implication:** Checking DevTools *"Disable cache"* or clearing only the HTTP cache does **not** produce a true cold-cache Unity load—only a fresh isolated browser profile (`--user-data-dir`) or explicit clearing of origin storage (HTTP cache + IndexedDB) guarantees a genuine cold-cache baseline.
2. **Iframe Retention vs. Document Replacement (`js/router.js`):**
   - **Hide/Return (`#/module3` ↔ `#/` or `#/docs` / `#/about`):** `js/router.js:531-565` hides `#module-view` (`hidden = true`) while keeping `#module-iframe` mounted. Returning to `#/module3` is instant without re-downloading/decompressing `45.88 MB`, **at the trade-off** of retaining the Unity WebAssembly linear heap and WebGL context while hidden.
   - **Module Switching / Reload (`#/module3` ↔ `#/module2` or `#/module1`, `Reload module`):** Replacing `#module-iframe`'s `src` unloads Module 3's document, firing `pagehide` (`event.persisted === false`). `modules/module3-webgame/index.html:636-652` sets `isDisposing = true`, defensively calls `releasePointerLockSafely()`, and calls cooperative `instanceToQuit.Quit().catch(() => {})`.
3. **Cleanup & Memory Limitations (Documented Behavior):**
   - **Best-Effort `Quit()`:** Browsers do **not** guarantee that asynchronous `Quit()` promises finish executing before document teardown completes.
   - **Non-Shrinking WebAssembly Linear Memory:** `WebAssembly.Memory` grows geometrically from `32 MB` up to `2048 MB` (`webGLMemoryGrowthMode: 2`, step `0.2`, cap `96 MB`) and typically retains its allocated high-water capacity until the browsing context/instance is destroyed and garbage-collected by the browser.
   - **Opaque GPU Process Memory & Context Loss:** Decoded meshes, shadow atlases (`1024 × 1024`), and MSAA render targets live in the browser's GPU process outside JS/Wasm heaps. Standard WebGL 2.0 exposes no per-tab VRAM query, and heavy GPU pressure or switching can theoretically trigger `webglcontextlost` (browsers vary in context limits across tabs/iframes, which is why repeated `#/module3` ↔ `#/module2` Unity-to-Unity switching must be explicitly tested).

---

## 3. Existing Implementation Audit (Repository-Verified)

All findings below were independently verified directly from the repository at branch `feature/phase5-module3-webgame`, commit `cf092fa` (`2026-12-28`). Zero Unity or portal files were modified during this audit.

### 3.1. Player Movement & Mouse-Look Behavior

| Subsystem | Verified Source File & Key Functions / Lines | Verified Serialized Settings (`Module3Scene.unity`) | Key Behavioral & Browser Notes |
|---|---|---|---|
| **WASD Character Movement** | `unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs` (`266` lines): `Awake()` (`L58-62`), `InitializeMoveAction()` (`L174-187`), `Update()` (`L119-165`), `ComputeHorizontalVelocity()` (`L198-235`), `UpdateVerticalVelocity()` (`L245-264`). Execution order `0` (default). | `moveSpeed: 2` (`2.0 m/s`); `GroundedVerticalVelocity = -2f`; `Physics.gravity.y = -9.81 m/s²`; `CharacterController`: `Height 1.8 m`, `Radius 0.3 m`, `Center (0, 0.9, 0)`, `SkinWidth 0.03 m` (`0.33 m` effective clearance radius), `StepOffset 0.2 m`, `SlopeLimit 45°`, `MinMoveDistance 0`. | Reads `<Keyboard>/w,a,s,d` via owned `2DVector` composite with `Vector2.ClampMagnitude(rawInput, 1f)` diagonal normalization; moves relative to `transform.forward`/`transform.right` via a single `CharacterController.Move()` per frame. **Important Audit Fact:** Intentionally does **not** gate on `Cursor.lockState == CursorLockMode.Locked` or `Application.isFocused`. Consequently, whether pressing `WASD` after `Escape` moves the player while `#module-iframe` retains focus is treated as an explicit Stage B **runtime observation to record** (`GP-13`), preserving `PlayerMovement.cs` untouched. |
| **Mouse-Look Camera & Pointer Lock** | `unity-projects/module3-game/Assets/Scripts/MouseLook.cs` (`433` lines): `[DefaultExecutionOrder(-10)]` (`L24`), `Awake()` (`L72-86`), `ConfigureWebCursorLockPolicy()` (`L270-275`), `Start()` (`L93-96`), `OnApplicationFocus()` (`L157-163`), `Update()` (`L181-262`), `RequestCursorLock()` (`L383-387`), `ReleaseCursorLock()` (`L394-400`), `ApplyLookRotation()` (`L408-412`). | `mouseSensitivity: 0.12`, `minPitch: -80`, `maxPitch: 80`, `cameraTransform` → child `Main Camera` (`localPos (0, 1.6, 0)`, `FOV 60°`, `Near 0.05 m`, `Far 1000 m`). | Runs **before** `PlayerMovement` (`-10 < 0`) so yaw updates align same-frame WASD. Sets `WebGLInput.stickyCursorLock = false` under `#if UNITY_WEBGL && !UNITY_EDITOR`. Uses `<Mouse>/delta` (not multiplied by `Time.deltaTime`), applies yaw to `Player` root (`Quaternion.Euler(0, yaw, 0)`) and clamped pitch to child `Main Camera` (`Quaternion.Euler(pitch, 0, 0)`), discards transition-frame delta (`ignoreNextLookDelta`), and defers `Cursor.visible = false` until `Cursor.lockState == CursorLockMode.Locked` is actually observed. |

### 3.2. Room & Furniture Collision Boundaries (`Module3Scene.unity` & `Assets/Prefabs/Furniture/*.prefab`)

- **Architectural Shell (`RoomRoot`, `6` `BoxCollider`s):** Exact `6.00 m × 6.00 m × 3.00 m` interior (`X, Z ∈ [-3.00, +3.00]`, `Y ∈ [0.00, +3.00]`) formed by six zero-rotation `Cube` primitives (`Floor`, `Ceiling`, `NorthWall`, `SouthWall`, `EastWall`, `WestWall`) with `BoxCollider` (`Enabled = true`, `Is Trigger = false`).
- **Furniture Boundaries (`FurnitureRoot`, `11` Scene Instances across `10` Prefabs, `25` Static `BoxCollider`s):**
  - Total scene colliders: **`31` static `BoxCollider`s** (`6` architectural + `25` furniture) + **`1` `CharacterController`** (`Player` at spawn `(0, 0.02, -1.5)`), **`0` `Rigidbody`s**, **`0` `MeshCollider`s**.
  - `DynamicsManager.asset`: `m_AutoSyncTransforms = 0`, `m_QueriesHitTriggers = 1` (all Module 3 queries explicitly pass `QueryTriggerInteraction.Ignore`), `m_DefaultContactOffset = 0.01 m`.
  - `Main Camera` `near clip plane = 0.05 m` (verified fix from Task 5.5 Stage D preventing wall/desk clipping when walking flush against boundaries with `0.33 m` effective capsule radius).
  - `OfficeChair` (`6` boxes including `-8°` reclined `Col_Backrest` OBB and `7.74 cm` `Col_Base`) prevents stepping onto the chair despite `StepOffset = 0.20 m` because upper seat/armrest/backrest colliders intercept the `1.80 m` capsule first.

### 3.3. Complete Inventory of All 11 Furniture Instances — Critical Audit Clarification (8 Desktop Props = 6 Wired `InteractableObject`s + 2 Fixed Desktop Anchors)

> **Critical Source-File Audit Finding (Reconciling the "8 Interactable Objects" Prompt Reference):**
> Direct inspection of all `10` prefabs under `unity-projects/module3-game/Assets/Prefabs/Furniture/*.prefab` and `Module3Scene.unity` confirms that **`DeskBig` holds `8` desktop props**, of which **exactly `6` instances carry `InteractableObject`** (`guid: 64f076e60263542488adc346e6a4af80`) and **`2` heavy desktop anchors (`Monitor` and `DesktopPC`) are intentionally fixed (non-interactable)** per accepted Task 5.6 (Section 4.3 & Section 21.3). Neither `Monitor.prefab` nor `DesktopPC.prefab` has `InteractableObject` attached in the compiled Task 5.7/5.8 build, and **no Unity assets may be modified in Task 5.9**.
>
> Consequently, the Task 5.9 Gameplay Evaluation Matrix (Section 4) explicitly covers **all `8` desktop props** accurately: full pickup/rotate/placement/cancellation testing on all **`6` wired `InteractableObject`s**, plus explicit non-interactable, raycast-occlusion, and unshrunk OBB-obstacle verification on the **`2` fixed desktop anchors (`Monitor`, `DesktopPC`)** alongside the **`3` fixed support/floor pieces (`DeskBig`, `DeskMat`, `OfficeChair`)**.

| # | Scene Instance | Prefab Source | `BoxCollider` Layout | `InteractableObject` Wired? | HUD `DisplayName` / `CanRotate` | `PlacementSurface` Wired? | Initial World Pose `(X, Y, Z)` / Yaw | Supported Behavior in Compiled Build |
|---:|---|---|---|:---:|---|:---:|---|---|
| **1** | **`Mug`** | `Mug.prefab` | `1` root box (`0.087 × 0.085 × 0.116 m`) | **Yes** | `"Mug"` / `true` *(C# default)* | No | `(-0.82, 0.750, 2.16)` / `0°` | **Interactable:** Hover, pick up (`E`), rotate `45°` (`R`), place on `DeskBig` (`0.750 m`) & `DeskMat` (`0.753 m`), cancel (`Q`). |
| **2** | **`Keyboard`** | `Keyboard.prefab` | `1` root box (`0.400 × 0.039 × 0.182 m`) | **Yes** | `"Keyboard"` / `true` *(C# default)* | No | `(-0.15, 0.753, 2.18)` / `180°` | **Interactable:** Wide rectangular footprint; exercises `45°` rotated edge containment & 2D SAT `DeskMat` corner-poke elevation. |
| **3** | **`WirelessMouse`** | `WirelessMouse.prefab` | `1` root box (`0.063 × 0.034 × 0.116 m`) | **Yes** | `"Wireless Mouse"` / `true` *(C# default)* | No | `(+0.28, 0.753, 2.18)` / `0°` | **Interactable:** Smallest prop (`3.4 cm` tall); exercises precision center-screen targeting, tight clearance & longer HUD prompt. |
| **4** | **`SpeakerLeft`** | `SpeakerDesktop.prefab` *(shared)* | `1` root box (`0.145 × 0.221 × 0.121 m`) | **Yes** | `"SpeakerLeft"` *(blank → `gameObject.name`)* / `true` (`1`) | No | `(-0.45, 0.750, 2.67)` / `180°` | **Interactable:** Shared prefab instance #1; independent highlight, preview, rotation, and placement from `SpeakerRight`. |
| **5** | **`SpeakerRight`** | `SpeakerDesktop.prefab` *(shared)* | `1` root box (`0.145 × 0.221 × 0.121 m`) | **Yes** | `"SpeakerRight"` *(blank → `gameObject.name`)* / `true` (`1`) | No | `(+0.45, 0.750, 2.67)` / `180°` | **Interactable:** Shared prefab instance #2; tests independent state and `6.77 cm` clearance beside fixed `Monitor`. |
| **6** | **`LampArchitect`** | `LampArchitect.prefab` | `4` child boxes (`Col_Base` `+0.0111 m` X offset; `+50°` & `-33°` rotated arm OBBs; `Col_Head`) | **Yes** | `"LampArchitect"` / `true` (`1`) | No | `(-0.91, 0.750, 2.62)` / `180°` | **Interactable:** Multi-collider root resolution (`GetComponentInParent`), non-central base containment (`BaseSupportVerticalBand = 0.02 m`), and 4-OBB overhang collision against `NorthWall` / props. |
| **7** | **`Monitor`** | `Monitor.prefab` | `3` child boxes (`Screen`, `StandBase`, `StandNeck`) | **No (Fixed Desktop Anchor)** | — | No | `(0.00, 0.750, 2.68)` / `180°` | **Non-Interactable:** Must **not** highlight or pick up; acts as solid raycast occluder and unshrunk OBB placement obstacle. |
| **8** | **`DesktopPC`** | `DesktopPC.prefab` | `1` root box (`0.248 × 0.481 × 0.463 m`) | **No (Fixed Desktop Anchor)** | — | No | `(+0.91, 0.750, 2.48)` / `180°` | **Non-Interactable:** Must **not** highlight or pick up; acts as solid raycast occluder and unshrunk OBB placement obstacle. |
| **9** | **`DeskBig`** | `DeskBig.prefab` | `5` child boxes (`Col_Tabletop` + `4` legs) | No | — | **Yes (`Col_Tabletop` only)** | `(0.00, 0.000, 2.43)` / `0°` | **Primary Placement Surface:** `allowPlacement = true`, `isOverlaySurface = false`, top `Y = 0.7500 m`, area `2.476 × 1.052 m`. Legs reject placement. |
| **10** | **`DeskMat`** | `DeskMat.prefab` | `1` root box (`1.000 × 0.003 × 0.370 m`) | No | — | **Yes (Root)** | `(0.00, 0.750, 2.18)` / `0°` | **Overlay Placement Surface:** `allowPlacement = true`, `isOverlaySurface = true`, top `Y = 0.7530 m` (`3 mm` step above `DeskBig`). |
| **11** | **`OfficeChair`** | `OfficeChair.prefab` | `6` child boxes (`Base`, `Stem`, `Seat`, `-8°` `Backrest`, `2` armrests) | No | — | No | `(0.00, 0.000, 1.40)` / `0°` | **Fixed Floor Obstacle:** Constrains player navigation; rejects raycast selection and object placement. |

### 3.4. Selection, Pickup, Rotation, Placement Validation & Cancellation Logic

Audited directly across `PlayerInteraction.cs` (`799` lines, `[DefaultExecutionOrder(10)]`), `InteractableObject.cs` (`726` lines), `InteractionHUD.cs` (`180` lines), `PlacementSurface.cs` (`224` lines), and `PlacementValidator.cs` (`774` lines):

1. **Center-Screen Hover & Selection (`PlayerInteraction.EvaluateCenterScreenHover`, `L343-376`):** Casts `playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))` up to `maxInteractionDistance = 3.0 m` against solid mask `raycastLayerMask.m_Bits = 19` (excludes `Ignore Raycast` and `UI`; includes walls and fixed furniture so occlusion always blocks selection). Resolves single-root and multi-child hits via `hit.collider.GetComponentInParent<InteractableObject>()`. Applies `_BaseColor` cyan hover tint (`(0.30, 0.82, 1.0)`, strength `0.35`) via lossless `MaterialPropertyBlock` (`InteractableObject.ApplyHighlight`, `L342-398`).
2. **Pickup & Collider-Free Ghost Preview (`TryBeginHolding`, `L387-448`; `InteractableObject.CreatePlacementPreview`, `L215-307`):** Pressing `E` (`WasPressedThisFrame()`) creates a collider-free, shadow-free `__PlacementPreview_<Name>` ghost using shared URP transparent materials (`M_Interaction_PreviewValid` green / `M_Interaction_PreviewInvalid` red), tints the stationary original prop amber (`(1.0, 0.80, 0.25)`, strength `0.45`), preserves initial yaw (`candidateYawDegrees`), and evaluates initial placement without permitting same-frame commit.
3. **Yaw Rotation (`UpdateHoldingState`, `L312-315`):** Pressing `R` increments `candidateYawDegrees = Mathf.Repeat(candidateYawDegrees + 45f, 360f)` cleanly around world `+Y` (zero pitch/roll) before evaluating placement on the same frame.
4. **7-Stage Spatial Validation (`PlacementValidator.Evaluate`, `L118-357`):**
   - *(1)* Occlusion-safe `TryFindNearestNonSelfHit` (`RaycastNonAlloc`, dynamic buffer growth `16 → 128`, fails closed on saturation; ignores only held object + player). No hit within `3.0 m` hides ghost (`HasPreviewPose = false`, `"Aim at desk surface"`).
   - *(2)* Pivot-aware candidate pose subtracting rotated `LocalSupportCenterXZ` and `LocalBottomY`.
   - *(3)* Requires `PlacementSurface.AllowPlacement` and `Vector3.Dot(normal, Vector3.up) >= 0.95f` (`≤ 18.2°`), resolving primary tabletop `DeskBig/Col_Tabletop` even when aiming on `DeskMat`.
   - *(4)* Exact 2D Separating Axis Theorem (`IntersectsOrientedRect2D`, conservative `SatSeparationEpsilon = 1e-5f`) elevates `candidatePosition.y` to `0.753 m` whenever any portion of the rotated base touches/crosses `DeskMat`.
   - *(5)* Exact un-inset 4-corner local tabletop containment (`PlacementSurface.ContainsWorldPointXZ`, `TabletopBoundaryToleranceMeters = 0.001 m`).
   - *(6)* 5 downward support probes (center + 4 corners, `1 mm` probe edge inset, `MaxSupportHeightDeltaMeters = 0.005 m`).
   - *(7)* Full, **unshrunk (`0 m` shrink)** OBB overlap test (`TryOverlapBoxNonAllocComplete`, buffer `32 → 128`) across **every** `LocalBoxColliderInfo` owned by the object: permits flush bottom contact on approved surfaces (`boxWorldMinY >= surfaceTopY - 0.002 m`) and rejects penetration (`"Penetrating surface"`) or overlap with any other prop, wall, leg, or `Player`'s `CharacterController` (`"Blocked by obstacle"`).
5. **Atomic Placement Commit (`CommitValidPlacement`, `L481-528`):** Pressing `E` when `eval.IsValid` atomically updates `placedObject.transform.SetPositionAndRotation(...)`, executes **one** explicit `Physics.SyncTransforms()` (`L514`) because `m_AutoSyncTransforms = 0`, destroys the ghost, restores original `MaterialPropertyBlock` state, and refreshes hover without same-frame re-pickup.
6. **Cancellation & Focus-Loss Cleanup (`CancelHolding`, `L607-620`; `ResetInteractionState`, `L679-684`):** Pressing `Q` (Priority 1 over `R` and `E`), pressing `Escape` (detected when `Cursor.lockState != CursorLockMode.Locked` at `L259-266`), losing focus (`OnApplicationFocus(false)`, `L213-219`), or disabling/destroying the component destroys `previewRoot`, clears highlight tint, leaves the original `Transform` completely untouched, and updates `InteractionHUD`.

### 3.5. Web Player Shell, Pointer Lock, Fullscreen, Retry & Shared Iframe Lifecycle

Audited directly across `modules/module3-webgame/index.html` (`702` lines), `modules/module3-webgame/TemplateData/style.css` (`401` lines), `js/router.js` (`654` lines), `index.html:1665-1678`, `css/main.css` (`lines 1141-1147`, `1941-1944`), and `js/sidebar.js:167-176`:

- **Shared Portal Iframe (`index.html:1665-1678`, `js/router.js:47-55`, `248-605`):** Single unsandboxed `#module-iframe` with `allow="xr-spatial-tracking; fullscreen; gamepad; accelerometer; gyroscope; magnetometer;"` and `allowfullscreen`; `ROUTES["/module3"]` points to `./modules/module3-webgame/index.html` (`min-height: 620px` desktop / `480px` at `<= 767px`); `startModuleRequest()` cancels stale loads, verifies HTTP `< 400` (`verifyLoadedDocument()`), enforces `20000 ms` timeout, and supports `Reload module` / `Retry module`. `js/sidebar.js:167-176` only intercepts `Escape` when the mobile drawer is open (`if (!isOpen) return;`), so desktop Pointer Lock `Escape` is unaffected.
- **Module 3 Shell (`modules/module3-webgame/index.html`):**
  - Strictly relative asset paths (`TemplateData/favicon.ico`, `../../css/fonts.css`, `TemplateData/style.css`, `Build/module3-webgame.*`).
  - Passive `#pointer-lock-pill` (`syncPointerLockIndicator`, `L300-324`) observes `pointerlockchange` / `pointerlockerror` without calling `requestPointerLock()`.
  - `canvas` (`tabindex="0"`) focuses via `pointerdown` → `canvas.focus({ preventScroll: true })` (`L584-590`) without `preventDefault()`.
  - `#unity-fullscreen-button` (`L611-617`) invokes `activeUnityInstance.SetFullscreen(1)` targeting `fullscreenElementID: "unity-fullscreen-container"`.
  - `#unity-error-container` & single-use `#unity-retry-button` (`showFatalError`, `L377-397`; `L621-629`) handle `script.onerror`, synchronous throws, and rejected `createUnityInstance()` Promises, performing clean `window.location.reload()` and preserving error state across persisted BFCache `pageshow` (`hasInitFailed`, `L665-680`).
  - Non-persisted `pagehide` (`L636-652`) sets `isDisposing = true`, calls `releasePointerLockSafely()`, and runs best-effort `instanceToQuit.Quit().catch(() => {})`.

### 3.6. Accepted Limitations & Previously Unrecorded Granular Observations

1. **Accepted Task 5.8 Keyboard Accessibility Limitation (Preserved — Do Not Modify Unity):** After Unity initializes inside `#module-iframe`, mouse-based activation of `#unity-fullscreen-button` and parent portal focus recovery work cleanly, whereas `Tab` navigation and keyboard activation (`Enter`/`Space`) of embedded HTML controls (`Fullscreen`) remain limited. Accepted within desktop-first pre-thesis scope (not claimed as WCAG/full keyboard accessibility compliant).
2. **Granular Observations Not Separately Logged in Task 5.8 Stage C (Targeted Explicitly in Task 5.9 Stage B):**
   - Exact **1-click vs. 2-click** Pointer Lock acquisition count when clicking `#unity-canvas` from an unfocused iframe (initial `#/module3` load and after clicking the portal sidebar/header).
   - Separate sub-observations of **unlocked WASD behavior**: *(a)* pressing `WASD` after `Escape` while iframe focus remains vs. *(b)* pressing `WASD` after clicking the parent portal header/sidebar.
   - Exact **Fullscreen + Pointer Lock `Escape` sequence** (whether one `Escape` exits Pointer Lock only or both Pointer Lock and Fullscreen in Chrome and Edge).
   - Browser-specific **immediate click-to-reacquire** behavior after `Escape` in **both** standalone and portal-integrated contexts across Chrome and Edge.
   - Complete end-to-end verification in **the browser** (not just Unity Editor Play Mode) across all **`6` wired `InteractableObject`s** plus explicit negative verification on the **`2` fixed desktop anchors (`Monitor`, `DesktopPC`)**.
   - **Cross-browser verification in Microsoft Edge** (Task 5.7 and Task 5.8 were executed in Google Chrome only) and explicit session browser versions/console logs.

---

## 4. Gameplay Evaluation Matrix & Stage B Results (`32/32` Accepted)

### 4.1. Evidence Reuse, Attribution & Non-Duplication Policy

Task 5.9 builds on accepted Tasks 5.1–5.8 evidence without redundantly re-auditing static build integrity or Unity Editor compilation:

- **Reused Accepted Evidence (Not Redundantly Re-Tested Unless Regressed):**
  - **Tasks 5.1–5.6 (Unity Editor `6000.6.3f1`):** Clean C# compilation, `31` static `BoxCollider` dimensions, `86/86` `.meta` pairing, and `TC-5.6-07a` verbatim Console `Physics.SyncTransforms()` proof (`Mug` & `SpeakerLeft` PASS).
  - **Task 5.7 (`c2e1e96`):** 17-file artifact audit, Gzip magic-byte (`0x1F 0x8B`) decompression audit (`14.35 MB` → `45.88 MB`), GitHub file-size limit checks, and standalone Chrome baseline smoke check.
  - **Task 5.8 (`cf092fa`):** `4/4` `Build/` SHA-256 parity, relative-path & `deploy-pages.yml` CI parity, `7/7` mocked JS runtime lifecycle tests (including BFCache failure preservation and repeated Retry clicks), and Chrome `15/15` integration checks (`14` PASS, `1` accepted keyboard accessibility limitation).
- **New Verification Executed in Task 5.9 Stage B (Student-Performed Manual Browser Testing):**
  1. Complete **in-browser gameplay matrix (`GP-01`–`GP-16`)** executed manually by the student in **both Google Chrome (`16/16` accepted)** and **Microsoft Edge (`16/16` accepted)** — **`32/32` browser-specific gameplay test executions accepted** (with the previously accepted Task 5.8 keyboard accessibility limitation preserved honestly in `GP-16`).
  2. Explicit student confirmation of **9 matching browser behavioral observations** across Chrome and Edge (Section 4.3), resolving previously unrecorded Task 5.8 granular details (1-click Pointer Lock, immediate post-`Escape` reacquisition, split unlocked-WASD focus behavior, and `Escape` exiting both Fullscreen and Pointer Lock).
  3. **Strict Attribution & Non-Fabrication Boundary:** All `32/32` gameplay results reflect **student-observed manual browser execution**, not automated agent browser execution. No additional unrecorded granular timings, FPS counts, GPU memory readings, or live-session User-Agent version captures are invented.

### 4.2. Final Gameplay Evaluation Matrix (`GP-01` – `GP-16`)

*Execution Mode Legend: **Portal (`#/module3`)** = `http://127.0.0.1:8001/#/module3`; **Standalone** = `http://127.0.0.1:8001/modules/module3-webgame/index.html`.*
*Scene-Reset & Measurement Policy: Module reloads (`Reload module` or `F5`) were permitted between object groups (`GP-04`–`GP-08`) to restore the clean initial scene arrangement. Source-configured values cited in parentheses (e.g., `2 m/s`, `±80°`, `45°`, `0.750 m`/`0.753 m`, `3.0 m`, `0.05 m`, `0.20 m`) remain repository-verified settings for context only—Stage B verified **observed functional browser behavior**, not independent numerical measurements of those constants.*

| Test ID | Gameplay Area | Context | Concise Test Procedure & Verified Observable Pass Condition | Chrome (Student-Observed) | Edge (Student-Observed) |
|---|---|---|---|---|---|
| **GP-01** | **WASD Movement & Diagonal Normalization** | Portal (`#/module3`) | Focus/lock canvas. Press `W`, `A`, `S`, `D` individually, opposite pairs (`W+S`, `A+D`), and diagonals (`W+D`, `W+A`, `S+D`) while turning yaw. **Verified:** Smooth camera-relative locomotion (source-configured `moveSpeed = 2 m/s`, observed functionally), opposite pairs cancel cleanly, diagonals show no noticeable speed surge, player remains grounded on `Floor`. | **PASS** | **PASS** |
| **GP-02** | **Room & Furniture `BoxCollider` Boundaries** | Portal (`#/module3`) | Walk into all 4 room walls (`NorthWall`, `SouthWall`, `EastWall`, `WestWall`), corners, `DeskBig` front/sides, and `OfficeChair` from all sides (source-configured `StepOffset = 0.20 m`, `Near = 0.05 m`). **Verified:** Solid blocking with smooth wall sliding, no visible camera clipping into walls or desk, player cannot step onto `OfficeChair` or leave the room. | **PASS** | **PASS** |
| **GP-03** | **Mouse-Look & Vertical Pitch Clamping** | Portal (`#/module3`) | While locked, sweep mouse `360°` horizontally (left/right), pitch fully upward toward `Ceiling`, and pitch fully downward toward `Floor` (source-configured clamp `[-80°, +80°]`). **Verified:** Non-inverted smooth yaw and pitch, clear upper/lower vertical pitch stops preventing camera flip/inversion or unintended roll (exact angle not independently measured), no sudden camera jump on initial lock frame. | **PASS** | **PASS** |
| **GP-04** | **Interactable Objects — `Mug` (Single Root, `DeskBig`)** | Portal (`#/module3`) | Confirm `Mug` is out of reach from spawn, then walk close to the desk (source-configured reach `3.0 m`). Hover `Mug` → cyan tint + `[E] Pick up Mug` → `E` pickup (amber original, translucent ghost) → `R` discrete yaw rotation (source-configured `45°` step) → valid `E` placement on **both** `DeskBig` tabletop and `DeskMat` overlay (source-configured tops `0.750 m` / `0.753 m`) → pick up again and cancel with `Q`. **Verified:** Flush visual seating on both surfaces without mat clipping or sinking, clean ghost destruction, original tint restored, no same-frame re-pickup, and `Q` leaves original pose/heading untouched. | **PASS** | **PASS** |
| **GP-05** | **Interactable Objects — `Keyboard` & `WirelessMouse` (`DeskMat` Props)** | Portal (`#/module3`) | For **both** `Keyboard` and `WirelessMouse`: hover (cyan tint + HUD labels `Keyboard` / `Wireless Mouse`) → `E` pickup → `R` discrete rotation → valid `E` placement on **both** `DeskBig` tabletop and `DeskMat` overlay (including rotating `Keyboard` diagonally across the `DeskMat` edge/corner and placing `WirelessMouse` closely beside `Keyboard`) → pick up and cancel with `Q`. **Verified:** Accurate crosshair targeting on small `WirelessMouse`, no visible `DeskMat` clipping/Z-fighting on diagonal `Keyboard` edge crossings, clean non-overlapping lateral clearance, and clean `Q` cancellation restoring original pose/heading. | **PASS** | **PASS** |
| **GP-06** | **Interactable Objects — `SpeakerLeft` & `SpeakerRight` (Shared Prefab)** | Portal (`#/module3`) | For **both** `SpeakerLeft` and `SpeakerRight`: hover → `E` pickup → `R` discrete rotation → valid `E` placement on **both** `DeskBig` tabletop and `DeskMat` overlay (including near fixed `Monitor`) → pick up and cancel with `Q`. **Verified:** Distinct HUD labels (`SpeakerLeft` / `SpeakerRight`), independent hover/selected highlights and previews (interacting with one never tints or moves the other), flush visual placement on both surfaces, obstacle blocking against `Monitor`, and clean `Q` cancellation. | **PASS** | **PASS** |
| **GP-07** | **Interactable Objects — `LampArchitect` (Multi-Collider & Rotated OBBs)** | Portal (`#/module3`) | Aim separately at `Col_Base`, tilted lower/upper arms, and overhanging `Col_Head`; pick up (`E`), inspect multi-mesh ghost alignment, rotate (`R`) near `NorthWall` and `DeskBig` edge, place (`E`) validly on **both** `DeskBig` tabletop and `DeskMat` overlay, then pick up and cancel with `Q`. **Verified:** All 4 child collider parts resolve to `LampArchitect`; base stays contained on tabletop while overhanging upper geometry rejects `NorthWall`/prop collisions; flush seating on both surfaces; `Q` cancels cleanly without moving the original. | **PASS** | **PASS** |
| **GP-08** | **Fixed Desktop Anchors (`Monitor`, `DesktopPC`) & Occlusion** | Portal (`#/module3`) | Aim directly at `Monitor` (screen, neck, base) and `DesktopPC`, pressing `E`; also aim at wired interactables (`SpeakerLeft`/`SpeakerRight`/`Mug`) *through* `Monitor`, `DesktopPC`, `OfficeChair`, or `DeskBig`, and attempt placing a held prop overlapping `Monitor` or `DesktopPC`. **Verified:** Neither `Monitor` nor `DesktopPC` highlights or picks up; both cleanly occlude props behind them and reject overlapping placement (`Blocked by obstacle`). | **PASS** | **PASS** |
| **GP-09** | **Invalid Placement Scenarios Across Surfaces & Obstacles** | Portal (`#/module3`) | While holding `Keyboard` or `Mug`, aim at: *(a)* empty air / out of reach, *(b)* `Floor`, walls, `OfficeChair`, `DeskBig` legs/side edges, *(c)* overhanging `DeskBig` front/side/rear edges, *(d)* overlapping another prop or `Player`'s own body (`CharacterController`), pressing `E` on each. **Verified:** *(a)* ghost hidden (`Aim at desk surface`); *(b–d)* red ghost + red crosshair + reason text (`Aim at desk surface`, `Surface not horizontal`, `Extends beyond desk edge`, `Blocked by obstacle`); `E` never commits invalid placement. | **PASS** | **PASS** |
| **GP-10** | **Full Rotation Wrap (`8` Taps), Cancellation (`Q`) & Repeated Pickup/Placement** | Portal (`#/module3`) | Pick up `Mug` or `SpeakerLeft`, tap `R` `8` consecutive times (verifying the ghost completes one full visual revolution back to its starting heading, consistent with source-configured `45°` steps), press `Q` to cancel (verify original pose/heading untouched and ghost destroyed). Then perform **3 consecutive** pickup → rotate → valid place cycles on the same object, immediately hovering its new pose and verifying its vacated old spot can accept placement. **Verified:** Zero stale ghost, zero tint drift, immediate post-commit hover/re-pickup (`Physics.SyncTransforms()`), old footprint cleanly freed. | **PASS** | **PASS** |
| **GP-11** | **External Focus Loss While Holding an Object (Without Pressing `Escape`)** | Portal (`#/module3`) | Pick up `LampArchitect` or `Mug` while Pointer Lock is active (ghost visible), then trigger **true external window/tab focus loss** without pressing `Escape` first (`Alt+Tab` / browser tab switch). **Verified:** Pointer Lock releases automatically, `#pointer-lock-pill` updates to `Mouse: Unlocked`, ghost preview is destroyed, amber highlight clears, original prop remains untouched at its resting pose, HUD shows `"Click to lock cursor"`. | **PASS** | **PASS** |
| **GP-12** | **Pointer Lock Acquisition, `Escape` Release, Sidebar Focus Transfer & Reacquisition** | Portal + Standalone | Verified initial Pointer Lock acquisition, `Escape` release (Idle & Holding), post-`Escape` sidebar focus transfer & canvas reacquisition, and immediate post-`Escape` reacquisition. **Observed (Both Chrome & Edge):** Initial Pointer Lock acquired in **`1` click**; immediate reacquisition after `Escape` **succeeded** cleanly; cursor visibility, `#pointer-lock-pill`, and Unity HUD stayed synchronized. | **PASS** | **PASS** |
| **GP-13** | **Unlocked WASD Runtime Observation (Iframe Focus vs. Parent Portal Focus)** | Portal (`#/module3`) | *(a)* Lock cursor, press `Escape` (exiting Pointer Lock while leaving focus inside `#module-iframe`), then press `W/A/S/D`. *(b)* Click portal header/sidebar (transferring focus to parent portal), then press `W/A/S/D` and `E/R/Q`. **Observed (Both Chrome & Edge):** *(a)* **Movement continues** while `#module-iframe` retains focus (consistent with unmodified `PlayerMovement.cs` lacking a `Cursor.lockState` gate); *(b)* **No movement** once focus transfers to parent portal. | **PASS** *(Runtime behavior recorded)* | **PASS** *(Runtime behavior recorded)* |
| **GP-14** | **Fullscreen Interaction, `Escape` Behavior & Recovery** | Portal + Standalone | Click `#unity-fullscreen-button` (mouse click), click canvas to lock inside fullscreen, walk + pick up/place an object, press `Escape`, and verify layout/HUD recovery. **Observed (Both Chrome & Edge):** Pressing **`Escape` while both Fullscreen and Pointer Lock are active exits both modes** cleanly; undistorted canvas aspect ratio, centered crosshair, legible HUD, and clean layout & toolbar recovery confirmed. | **PASS** | **PASS** |
| **GP-15** | **Repeated Module Switching, Loading & Reload Stability** | Portal (`#/module3`) | Repeated cycles of `#/module3` ↔ `#/` (Overview hide/resume), `#/module3` ↔ `#/module2` (Unity-to-Unity replacement), `#/module1`, `Reload module`, and `F5`. **Verified (Both Chrome & Edge):** Zero stuck loading overlays, zero orphaned Pointer Lock, zero duplicate canvases, zero unhandled Console exceptions; Module 1 & Module 2 remain functional. | **PASS** | **PASS** |
| **GP-16** | **Standalone Parity, Error/Retry UI & Known Limitation Check** | Standalone + Portal | Standalone `modules/module3-webgame/index.html` layout/CC0 footer/gameplay parity, loader failure + `Retry Initialization` recovery, DevTools Console/Network check, and re-confirmation of the accepted Task 5.8 keyboard accessibility limitation on embedded HTML controls after Unity initialization. **Verified (Both Chrome & Edge):** Standalone parity **PASS**; loader failure & Retry recovery **PASS**; Task 5.8 keyboard accessibility limitation preserved honestly without modifying Unity (full keyboard accessibility compliance is **not** claimed). | **ACCEPTED (With Known Limitation)** | **ACCEPTED (With Known Limitation)** |

- **Gameplay Matrix Totals:** **Google Chrome: `16/16` accepted** (`15` PASS, `1` ACCEPTED with preserved Task 5.8 keyboard accessibility limitation); **Microsoft Edge: `16/16` accepted** (`15` PASS, `1` ACCEPTED with preserved Task 5.8 keyboard accessibility limitation); **Combined Total: `32/32` browser-specific gameplay test executions accepted (`0` Failed, `0` Pending)**.

### 4.3. Confirmed Matching Browser Observations Summary (Student-Observed)

The student explicitly confirmed identical runtime behavior across Google Chrome and Microsoft Edge for all nine key interaction and lifecycle behaviors below:

| Observed Behavior | Google Chrome (Student-Observed) | Microsoft Edge (Student-Observed) |
|---|---|---|
| Initial Pointer Lock acquisition | **1 click** | **1 click** |
| Immediate Pointer Lock reacquisition after `Escape` | **Successful** | **Successful** |
| `WASD` after `Escape` while iframe retains focus | **Movement continues** | **Movement continues** |
| `WASD` after focus transfers to parent portal | **No movement** | **No movement** |
| `Escape` while Fullscreen and Pointer Lock are active | **Exits both modes** | **Exits both modes** |
| Focus-loss cleanup while holding | **PASS** | **PASS** |
| Loader failure and `Retry Initialization` recovery | **PASS** | **PASS** |
| Repeated module switching and reload stability | **PASS** | **PASS** |
| Standalone execution and gameplay parity | **PASS** | **PASS** |

---

## 5. Browser Compatibility Matrix & Evaluation Summary

### 5.1. Host Environment Audit vs. Live Session Version Boundary

| Environment Component | Stage A Host-Audited Value (`2026-12-28`, Non-Destructive Disk Audit) | Live Test-Session Capture Status |
|---|---|---|
| **Operating System** | Microsoft Windows 11 Home, Version `10.0.26300`, Build `26300` | Host-audited OS environment |
| **Local Static Server** | `python -m http.server 8001 --bind 127.0.0.1` (`Python 3.14.4`) | Local static HTTP serving |
| **Node.js (Reference)** | `v24.14.1` | Used for Stage B Task 5.8 mocked tests only |
| **Google Chrome (Required)** | **Installed** — `159.0.8154.113` (`C:\Program Files\Google\Chrome\Application\chrome.exe`) — **Chromium (Blink + V8)** | **Stage A host-audited version** *(live-session version string / User-Agent was not independently re-captured during Stage B execution)* |
| **Microsoft Edge (Required)** | **Installed** — `159.0.4402.78` (`C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe`) — **Chromium (Blink + V8)** | **Stage A host-audited version** *(live-session version string / User-Agent was not independently re-captured during Stage B execution)* |
| **Mozilla Firefox (Optional)** | **Not Installed** on this Windows host — **Gecko (SpiderMonkey)** | **Not Available / Untested** |
| **Apple Safari (Optional)** | **Unavailable** on Windows 11 (macOS-only) — **WebKit (JavaScriptCore)** | **Unavailable / Untested** |

### 5.2. Final Cross-Browser Compatibility Matrix (`BC-01` – `BC-10`)

> **Non-Double-Counting & Engine Transparency Notice:**
> 1. **Summary View Only (Not Additional Independent Executions):** Rows `BC-01`–`BC-09` synthesize the **`32/32` student-performed browser gameplay executions (`GP-01`–`GP-16` × 2 browsers)** from Section 4 into browser-compatibility categories; they are **not** counted as additional independent test runs.
> 2. **Chromium-Only Coverage (Strict Non-Generalization):** Google Chrome and Microsoft Edge both run on the **Chromium** engine (Blink + V8 + ANGLE). Confirmed parity across Chrome and Edge validates **Chromium-family desktop compatibility** across two browser distributions and **does not** establish compatibility on **Gecko (Mozilla Firefox)** or **WebKit (Apple Safari)**.
> 3. **Browser Version Provenance:** Listed Chrome (`159.0.8154.113`) and Edge (`159.0.4402.78`) versions reflect the Stage A host disk audit (`2026-12-28`) rather than independently captured live-session User-Agent logs.

| ID | Compatibility Dimension | Summarized Evidence | Execution Mode | Google Chrome (Host-Audited `159.0.8154.113`, Chromium) | Microsoft Edge (Host-Audited `159.0.4402.78`, Chromium) | Mozilla Firefox (Gecko — Optional) | Apple Safari (WebKit — Optional) |
|---|---|---|---|---|---|---|---|
| **BC-01** | **WebGL 2.0 + Wasm 2023 + `.unityweb` Gzip Fallback Init** | `GP-15`, `GP-16` (+ Task 5.7/5.8 Chrome baseline) | Portal + Standalone | **PASS** | **PASS** | `Not Available / Untested` *(not installed on host)* | `Unavailable / Untested` *(Windows host; macOS only)* |
| **BC-02** | **URP `Mobile_RPAsset` Rendering, Option 1 Shadows & Transparent Ghosts** | `GP-04`–`GP-09`, `GP-16` | Portal + Standalone | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-03** | **WASD Locomotion & `BoxCollider` Room/Furniture Boundaries** | `GP-01`, `GP-02` | Portal (`#/module3`) | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-04** | **Mouse-Look, Pitch Clamping & Pointer Lock Acquire/Release/Reacquire** | `GP-03`, `GP-12` (`1` click lock; immediate re-lock succeeded) | Portal + Standalone | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-05** | **All 6 Wired `InteractableObject`s + 2 Fixed Desktop Anchors** | `GP-04`–`GP-10` | Portal (`#/module3`) | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-06** | **External Focus-Loss Cleanup & Split Unlocked-WASD Runtime Observation** | `GP-11`, `GP-13` (iframe focus → movement continues; parent focus → no movement) | Portal (`#/module3`) | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-07** | **Fullscreen Mode, `Escape` Behavior & Responsive Canvas/HUD** | `GP-14` (`Escape` exits both Fullscreen and Pointer Lock) | Portal + Standalone | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-08** | **Repeated Module Switching, `Reload module` & Cross-Module Stability** | `GP-15` | Portal (`#/module3`) | **PASS** | **PASS** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-09** | **Error/Retry Recovery, Standalone Parity & Preserved Keyboard Accessibility Limitation** | `GP-16` (+ Task 5.8 #4–#5 Chrome baseline; full keyboard accessibility not claimed) | Portal + Standalone | **ACCEPTED (With Known Limitation)** | **ACCEPTED (With Known Limitation)** | `Not Available / Untested` | `Unavailable / Untested` |
| **BC-10** | **Optional Lightweight Cold-Cache vs. Warm-Cache Startup Observation (Section 5.3 — Non-Gating)** | Optional protocol not executed in Stage B | Portal (`#/module3`) | **Not Executed (Optional)** | **Not Executed (Optional)** | `Not Available / Untested` | `Unavailable / Untested` |

### 5.3. Optional Lightweight Performance Observation Protocol (Cold-Cache vs. Warm-Cache — `Not Executed (Optional)`)

No numerical startup timings, FPS counts, or GPU memory benchmarks were executed in Task 5.9 Stage B (`BC-10` is **strictly optional and NOT a completion requirement**). The reproducible isolated-profile cold-cache vs. warm-cache protocol below is preserved as optional reference methodology for future benchmarking without fabricating any measurements:

1. **Scope Honesty:** Measures **localhost static HTTP startup** (loopback transfer + JS Gzip decompression + Wasm compilation + scene init), **not** remote GitHub Pages Internet bandwidth, FPS, or GPU VRAM. Do **not** fabricate or estimate unmeasured FPS or GPU memory metrics.
2. **Cold-Cache Trial (Isolated Profile):**
   - Launch Chrome or Edge with a fresh temporary `--user-data-dir` outside the repository (e.g., `D:\Dev\Workspace_code\tmp-browser-profiles\m3-chrome-cold`) directly to `http://127.0.0.1:8001/` (Overview).
   - Open DevTools → **Network** and ensure **Disable cache** is **UNCHECKED** (so the cold run populates both HTTP cache and Unity's IndexedDB `UnityCache` for the paired warm run).
   - Record wall-clock elapsed time (via a lightweight DevTools Console timestamp or stopwatch from clicking **Web Games** / `#/module3` until `#viewer-status-pill` reaches `WebGL 2.0 Ready`), HTTP status codes (`200`), and DevTools transferred bytes.
3. **Warm-Cache Trial (Preserved Cache, Fresh Tab — No Hidden Iframe Reuse):**
   - Close the tab (or restart the browser using the **same** `--user-data-dir`) so the hidden `#module-iframe` is **not** reused.
   - Open a fresh tab to `http://127.0.0.1:8001/`, navigate to `#/module3`, and record elapsed time to `WebGL 2.0 Ready`, observed HTTP cache statuses (`304` / disk cache / IndexedDB reuse), and transferred bytes.
4. **Qualitative Gameplay Smoothness Note:** Record only honest qualitative observations—never claim a numeric FPS unless actually measured.

| Browser | Trial Type | Isolated Profile / Cache State | Observed Route-to-Ready Time (s) | Observed HTTP Statuses (`.wasm`/`.data`) | DevTools Transferred Size | Qualitative Smoothness Note | Status |
|---|---|---|---|---|---|---|---|
| Google Chrome (Host-Audited `159`) | Cold-Cache (Localhost) | Fresh `--user-data-dir` (empty HTTP + IndexedDB) | — | — | — | — | **Not Executed (Optional)** |
| Google Chrome (Host-Audited `159`) | Warm-Cache (Localhost) | Same profile, fresh tab (HTTP + IndexedDB populated) | — | — | — | — | **Not Executed (Optional)** |
| Microsoft Edge (Host-Audited `159`) | Cold-Cache (Localhost) | Fresh `--user-data-dir` (empty HTTP + IndexedDB) | — | — | — | — | **Not Executed (Optional)** |
| Microsoft Edge (Host-Audited `159`) | Warm-Cache (Localhost) | Same profile, fresh tab (HTTP + IndexedDB populated) | — | — | — | — | **Not Executed (Optional)** |

---

## 6. Known Limitations & Explicit Scope Boundaries

1. **Chromium-Only Test Coverage (Engine Generalization Limit):** Verification was performed on **Google Chrome** and **Microsoft Edge** (host-audited versions `159.0.8154.113` and `159.0.4402.78` on Windows 11). Because both share **Chromium (Blink + V8 + ANGLE)**, **Gecko (Mozilla Firefox)** and **WebKit (Apple Safari)** remain **untested**; Safari's documented IndexedDB-in-iframe caveats and Gecko's Fullscreen/Pointer Lock heuristics are not covered by Chromium results.
2. **Accepted Keyboard Accessibility Limitation (Preserved Across Chrome & Edge):** Consistent with Task 5.8, after Unity initializes inside `#module-iframe`, mouse-based activation of `#unity-fullscreen-button` and parent portal focus recovery function cleanly, whereas `Tab` traversal and `Enter`/`Space` keyboard activation of embedded HTML controls (`Fullscreen`) remain limited. Full keyboard accessibility compliance is **not** claimed, and Unity was intentionally not rebuilt to alter `WebGLInput.captureAllKeyboardInput`.
3. **Observed Unlocked-Iframe WASD Behavior (`PlayerMovement.cs` Preserved Unmodified):** Stage B confirmed in both Chrome and Edge that pressing `WASD` after `Escape` while `#module-iframe` retains focus **continues moving the player**, whereas transferring focus to the parent portal (clicking the sidebar/header) stops in-game movement completely. Preserved intentionally from Tasks 5.3–5.4.
4. **Combined Fullscreen + Pointer Lock `Escape` Behavior:** Stage B confirmed in both Chrome and Edge that pressing `Escape` when both Fullscreen and Pointer Lock are active **exits both modes** simultaneously; clean layout and HUD recovery were observed, though users expecting a two-step exit must re-enter Fullscreen manually.
5. **Six Wired Interactable Objects vs. Two Fixed Desktop Anchors:** Only `6` of the `8` desktop props (`Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`) are wired as `InteractableObject`s; `Monitor` and `DesktopPC` remain intentionally fixed anchors/occluders per accepted Task 5.6.
6. **Desktop-Only Input Design:** Physical keyboard (`WASD`, `E`, `R`, `Q`, `Escape`) and mouse Pointer Lock are required; touch and mobile controls are intentionally out of scope.
7. **Best-Effort Lifecycle Cleanup & Unmeasured Quantitative Performance:** Cooperative `unityInstance.Quit()` during non-persisted `pagehide` is best-effort and not guaranteed by browsers to complete before unload; `WebAssembly.Memory` high-water marks and browser GPU process VRAM cannot be deterministically verified as freed via WebGL 2.0 APIs. Optional performance observations (`BC-10`) were **Not Executed (Optional)**, and no FPS, startup latency, or memory numbers are claimed.
8. **Local Static HTTP vs. Production GitHub Pages:** All Phase 5 browser verification ran on local static HTTP (`127.0.0.1:8001`). Production HTTPS hosting, CDN headers, and deployed URL verification belong exclusively to **Phase 8**.
9. **Expected Non-Blocking Browser Advisories:** Non-blocking Console notices (`Content-Encoding` Decompression Fallback advisory, `AudioContext` autoplay notice prior to first click, and unused URP post-processing shader advisories) remain distinguished from blocking errors.

---

## 7. Measurable Acceptance Criteria (`AC-5.9-01` – `AC-5.9-08`) & Artifact Integrity Audit

### 7.1. Final Acceptance Criteria Verdict Table (`8/8` Satisfied)

| ID | Measurable Acceptance Criterion | Verification Basis & Attribution | Final Verdict |
|---|---|---|---|
| **AC-5.9-01** | **Immutable Baseline & Scope Compliance:** Zero edits to Unity C# scripts, scenes, prefabs, assets, project settings, or the `4` compiled `Build/` files (`4/4` SHA-256 unchanged vs. `cf092fa`). Zero new features or mobile controls added. | Agent static / Git / `4/4` SHA-256 audit (`2026-12-29`, Section 7.2) | **PASSED** |
| **AC-5.9-02** | **Core First-Person Locomotion, Boundaries & Mouse-Look (`GP-01`–`GP-03`):** Camera-relative WASD locomotion (no diagonal speed surge), wall/furniture `BoxCollider` boundaries (`OfficeChair` non-climbable, no visible camera clipping), and smooth clamped vertical mouse-look without inversion pass via functional observation in **both** Google Chrome and Microsoft Edge *(source-configured constants `2 m/s`, `±80°`, `0.05 m`, `0.20 m` are not claimed as independently measured browser values)*. | Student manual testing (Chrome + Edge, `GP-01`–`GP-03` PASS) | **PASSED** |
| **AC-5.9-03** | **Complete Object Coverage (`GP-04`–`GP-08`):** All **`6` wired `InteractableObject`s** (`Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`) pass hover, pickup, discrete yaw rotation (`R`), valid flush placement on **both** supported surfaces (`DeskBig` & `DeskMat`), and `Q` cancellation; both **fixed desktop anchors (`Monitor`, `DesktopPC`)** pass non-interactable, occlusion, and obstacle checks in **both** Chrome and Edge *(module reloads permitted between object groups to restore the initial layout)*. | Student manual testing (Chrome + Edge, `GP-04`–`GP-08` PASS) | **PASSED** |
| **AC-5.9-04** | **Placement Validation, Cancellation & Repeatability (`GP-09`–`GP-10`):** Invalid targets (empty air, non-surfaces, edge overhangs, obstacle/Player overlaps) are rejected with accurate visual feedback; `8`-tap full rotation wrap and `Q` cancellation restore untouched originals; `3` consecutive pickup/place cycles succeed with immediate re-hover and vacated-spot reuse in **both** Chrome and Edge. | Student manual testing (Chrome + Edge, `GP-09`–`GP-10` PASS) | **PASSED** |
| **AC-5.9-05** | **Focus Loss, Pointer Lock, Unlocked WASD & Fullscreen Recovery (`GP-11`–`GP-14`):** True external focus-loss cleanup while holding, Pointer Lock `1`-click acquire / `Escape` release / immediate reacquire, observed unlocked-WASD runtime behavior split across iframe focus (movement continues) vs. parent portal focus (no movement; `PlayerMovement.cs` preserved), and Fullscreen gameplay/recovery (`Escape` exits both modes) are verified and recorded cleanly in **both** Chrome and Edge. | Student manual testing (Chrome + Edge, `GP-11`–`GP-14` PASS + matching observations recorded) | **PASSED** |
| **AC-5.9-06** | **Portal Lifecycle, Repeated Switching & Cross-Module Stability (`GP-15`):** Repeated hide/return (`#/module3` ↔ `#/`), Unity-to-Unity switching (`#/module3` ↔ `#/module2`), Module 1 switching (`#/module1`), `Reload module`, and `F5` pass without stuck overlays, orphaned Pointer Lock, or blocking Console errors in **both** Chrome and Edge. | Student manual testing (Chrome + Edge, `GP-15` PASS) | **PASSED** |
| **AC-5.9-07** | **Cross-Browser Matrix, Standalone Parity & Transparent Engine Reporting (`GP-16`, `BC-01`–`BC-09`; `BC-10` Optional):** Both required Chromium browsers (Chrome + Edge) pass standalone and portal-integrated functional checks (`BC-01`–`BC-09`) with non-double-counted reporting; Firefox/Safari are reported transparently as unavailable/untested without generalizing Chromium results; Stage A host-audited versions are distinguished from live-session captures; accepted Task 5.8 keyboard accessibility limitation is preserved honestly; optional `BC-10` marked `Not Executed (Optional)`. | Student manual testing (`GP-16` Accepted with Known Limitation) + Agent audit | **PASSED WITH ACCEPTED LIMITATION** |
| **AC-5.9-08** | **Research Documentation & Honest Evidence Separation:** `docs/research/module3/task5.9-gameplay-and-browser-testing.md` records all Stage B results with explicit attribution (student-observed vs. agent-verified vs. source-configured vs. documented), zero fabricated metrics, updated known limitations, and consolidated Phase 5 research summary. | Agent closeout audit (`2026-12-29`) | **PASSED** |

### 7.2. Agent-Verified Compiled Build Artifact Integrity (`4/4` SHA-256 Parity vs. `cf092fa`)

Verified directly by the AI agent on `2026-12-29` against baseline commit `cf092fa` on branch `feature/phase5-module3-webgame`:

| Compiled File (`modules/module3-webgame/Build/`) | Exact Bytes | Matches `cf092fa` | SHA-256 Digest |
|---|---:|:---:|---|
| `module3-webgame.data.unityweb` | `4,297,417` | **TRUE** | `D11EFC39697E23368B26430A07D557E64AAA6A33A585E7A5063EA680FC022514` |
| `module3-webgame.framework.js.unityweb` | `74,512` | **TRUE** | `2ECBEC7B91403867E01A8F17DDAE238EF7AEF0601EA7B2CFBC243EA9BCB85C12` |
| `module3-webgame.loader.js` | `48,772` | **TRUE** | `AD911359453D08144DF046627E69F907304A69F3CB880AE2D4E4B654432595EC` |
| `module3-webgame.wasm.unityweb` | `9,904,248` | **TRUE** | `790585A097C91490CC22339B3C4F62719DA031FBC8283BE973C29831B520F28A` |

---

## 8. Manual Testing Protocol (Stage B Reference — Executed)

### 8.1. Preparation (Local Static HTTP Server)

1. Open a Windows PowerShell terminal at the repository root:
   ```powershell
   cd D:\Dev\Workspace_code\prethesis-web-graphics-research
   python -m http.server 8001 --bind 127.0.0.1
   ```
2. Keep the terminal running throughout testing. Verify URLs:
   - **Portal Overview:** `http://127.0.0.1:8001/`
   - **Module 3 Integrated:** `http://127.0.0.1:8001/#/module3`
   - **Module 3 Standalone:** `http://127.0.0.1:8001/modules/module3-webgame/index.html`
3. Keep browser zoom at **`100%`**, one active Unity tab at a time, and DevTools **Console** + **Network** ready to inspect for errors or `404` responses.
4. *(Note on Browser Version Logging: Host-installed browser versions were audited in Stage A [`Chrome 159.0.8154.113`, `Edge 159.0.4402.78`]; live test-session version strings were not independently captured during Stage B.)*

### 8.2. Step-by-Step Execution Order (Completed in Google Chrome and Microsoft Edge)

1. **Load & Pointer Lock Click-Count Check (`GP-12` part 1, `BC-01`, `BC-02`):**
   - Open `http://127.0.0.1:8001/`, click **Web Games (`03`)** in the sidebar, and wait for `#viewer-status-pill` to turn green (`WebGL 2.0 Ready`).
   - Check DevTools **Network** (`0` `404`s) and **Console** (note any expected non-blocking notices vs. errors).
   - **Do NOT click anywhere inside the iframe first.** Press `W` once — confirm the player does **not** move while the parent portal holds focus.
   - Now click the 3D viewport once: observe whether **1 click** locks the cursor immediately (`Mouse: Locked` pill + cursor hides + `"Click to lock cursor"` disappears) or if **2 clicks** are needed. *(Observed in Stage B: **`1` click** in both Chrome and Edge.)*
2. **Locomotion, Boundaries & Mouse-Look (`GP-01`, `GP-02`, `GP-03`):**
   - Test `W/A/S/D`, opposite pairs (`W+S`, `A+D`), diagonals (`W+D`, etc.), full horizontal yaw turning, and full up/down pitch (confirming crisp vertical pitch stops without camera inversion; do not claim measured degrees or m/s).
   - Walk into all 4 walls, corners, `DeskBig`, and `OfficeChair` (confirm you slide along walls, see no wall/desk clipping, and cannot step onto the chair).
3. **Complete 8-Prop Desktop Check (`GP-04`–`GP-10`):**
   - Click **`Reload module`** (or `F5`) between object groups (`GP-04`–`GP-08`) whenever helpful to restore the initial desk layout cleanly.
   - From spawn, confirm props are out of reach; then walk up to the desk.
   - Test each of the **`6` wired `InteractableObject`s** in turn (`Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`):
     - Hover (cyan tint + exact HUD name) → `E` pick up (amber original + translucent ghost) → `R` discrete rotation (`8` taps = full visual revolution on at least one prop in `GP-10`) → valid `E` placement on **both** `DeskBig` tabletop and `DeskMat` overlay (visually flush with no mat clipping) → immediate re-hover → pick up again and press `Q` to confirm clean cancellation leaving original pose/heading untouched.
     - For **`Keyboard`**, rotate diagonally and slide a corner over `DeskMat`'s edge to verify visually flush seating on the mat with no clipping.
     - For **`LampArchitect`**, verify aiming at `Col_Base`, tilted arms, and `Col_Head` all target `"LampArchitect"`, and test rotating near `NorthWall` / desk edge.
   - Test the **`2` fixed desktop anchors (`Monitor`, `DesktopPC`)**: verify aiming at them and pressing `E` does **not** highlight or pick them up, and confirm they block raycasts to props behind them and reject overlapping ghost placements (`Blocked by obstacle`).
   - Test invalid placements (`Floor`, walls, `OfficeChair`, `DeskBig` edge overhang, empty air, overlapping another prop, overlapping your own body), pressing `E` to confirm rejection, then press `Q` to cancel and confirm the original prop stays untouched.
   - Run **3 consecutive** pickup → rotate → valid place cycles on one prop (`Mug` or `SpeakerLeft`), verifying the vacated old spot can accept placement cleanly afterward.
4. **External Focus Loss, `Escape` Release, Sidebar Focus Transfer & Unlocked WASD (`GP-11`, `GP-12` part 2, `GP-13`):**
   - **True External Focus Loss While Holding (`GP-11`):** Pick up `LampArchitect` or `Mug` while Pointer Lock is active (ghost visible). **Without pressing `Escape` first**, trigger focus loss via `Alt+Tab` to another desktop app, return, and confirm Pointer Lock released, ghost disappeared, and original prop stayed untouched. Repeat by holding a prop and switching browser tabs via keyboard (`Ctrl+Tab` or `Ctrl+T`).
   - **`Escape` Release, Sidebar Transfer & Reacquisition (`GP-12`):** Press `Escape` while Idle → click `#unity-canvas` immediately (`< 0.5 s`) and record whether lock reacquires immediately or requires waiting briefly. Next, pick up a prop, press `Escape` (confirming `Escape` releases Pointer Lock and cancels the ghost), then click the **portal sidebar or header** (moving focus back to parent portal), then click `#unity-canvas` and record reacquisition behavior. *(Observed in Stage B: immediate reacquisition **succeeded** in both Chrome and Edge.)*
   - **Split Unlocked-WASD Runtime Observation (`GP-13`):** Lock cursor, press `Escape` (without clicking outside the iframe), press `W/A/S/D`, and record the actual observed behavior. Next, click the portal header or sidebar, press `W/A/S/D` and `E/R/Q`, and confirm zero in-game movement/interaction. *(Observed in Stage B: **movement continues** while iframe retains focus; **no movement** after focus transfers to parent portal, in both Chrome and Edge.)*
5. **Fullscreen Gameplay & `Escape` Recovery (`GP-14`):**
   - Click the toolbar **`Fullscreen`** button (with the mouse), click inside the fullscreen canvas to lock the cursor, move and pick up/place a prop, then press **`Escape` once** — record whether the first `Escape` exits Pointer Lock only or both Pointer Lock and Fullscreen, and verify toolbar, canvas, and crosshair recover cleanly. *(Observed in Stage B: **`Escape` exits both Fullscreen and Pointer Lock** in both Chrome and Edge.)*
6. **Repeated Route Switching & Reload Stability (`GP-15`):**
   - Repeat cycles of `#/module3` → `#/` (Overview) → `#/module3` → `#/module2` (wait Ready) → `#/module1` → `#/module3` (wait Ready), confirming Module 1 and Module 2 remain interactive.
   - Click **`Reload module`** repeatedly (waiting for `WebGL 2.0 Ready` each time), then press `F5` once. Confirm zero stuck overlays or Console errors.
7. **Standalone Parity & Retry Check (`GP-16`):**
   - Open `http://127.0.0.1:8001/modules/module3-webgame/index.html` directly; verify responsive layout, CC0 footer, Pointer Lock, basic movement/interaction, and zero blocking Console errors.
   - Simulate loader failure (DevTools → **Network** → block `module3-webgame.loader.js`) → refresh (`F5`) → confirm `#unity-error-container` appears cleanly → unblock URL → click **`Retry Initialization`** → confirm full recovery to `WebGL 2.0 Ready`.
8. **Optional Cold/Warm Startup Observation (`BC-10` — Not Required for Completion):**
   - **Not Executed (Optional)** in Stage B; skipping `BC-10` does not block Task 5.9 completion.

---

## 9. Consolidated Phase 5 (Module 3 – Web Games) Research Findings & Completion Summary

This section synthesizes the verified engineering and research findings across **Phase 5 (Tasks 5.1–5.9)** for the pre-thesis evaluation of **Unity Web Games**, explicitly preserving epistemic separation across four evidentiary sources: **source-verified parameters**, **student-observed Unity Editor / browser behavior**, **agent-executed static & mocked-runtime checks**, and **documented platform behavior**.

### 9.1. Implementation Feasibility of a Unity Web-Based First-Person Game

- **Feasibility Verdict (Demonstrated Within Desktop Pre-Thesis Scope):** Building and integrating an interactive first-person 3D single-room Web Game using **Unity `6000.6.3f1`**, **URP `17.6.0`**, **New Input System `1.20.0`**, **Built-in 3D PhysX**, and **uGUI `2.6.0`** compiled to **WebGL 2.0 + WebAssembly 2023 (`wasm32`)** is technically feasible for static hosting without a backend server, database, or custom HTTP response headers.
- **Asset & Build Footprint Discipline (*Agent-Verified*):** Keeping the prototype focused on a `6 m × 6 m × 3 m` grayboxed room (`72` tris) plus `10` Blender-normalized CC0 furniture meshes (`11` scene instances, `21,670` furniture tris, zero bitmap textures, `20` native `URP/Lit` materials) yielded a compact **`14,371,641` B (`13.7059 MiB`)** stored distribution (`17` files, expanding to **`45.88 MB`** decompressed)—`68.3%` smaller than Module 2 (`43.19 MiB`) and dominated by the compiled engine/runtime binary (`module3-webgame.wasm.unityweb`, `9.45 MiB`, `69.0%` of stored size) rather than scene data (`4.10 MiB`, `30.0%`).

### 9.2. `CharacterController` Movement & `BoxCollider` Boundaries

- **Source-Verified Parameters:** `PlayerMovement.cs` (`order 0`) drives a `CharacterController` (`Height = 1.8 m`, `Radius = 0.3 m`, `SkinWidth = 0.03 m`, `StepOffset = 0.2 m`, `SlopeLimit = 45°`, `moveSpeed = 2.0 m/s`, `GroundedVerticalVelocity = -2.0 m/s`) via single-call `CharacterController.Move()` per frame, preceded by `MouseLook.cs` (`order -10`, `mouseSensitivity = 0.12`, pitch clamp `[-80°, +80°]`, `Main Camera Near = 0.05 m`). Scene boundaries consist of **`31` static `BoxCollider`s** (`6` room slabs + `25` furniture boxes across `10` prefabs, including rotated OBB children on `OfficeChair` [`-8°` backrest] and `LampArchitect` [`+50°`/`-33°` arms]), **`1` `CharacterController`**, **`0` `Rigidbody`s**, and **`0` `MeshCollider`s**.
- **Student-Observed Runtime Behavior:** Across Unity Editor Play Mode (Tasks 5.3–5.5) and both Chrome and Edge in the browser (Task 5.9 `GP-01`–`GP-03`), camera-relative WASD locomotion, diagonal normalization, smooth wall sliding, non-climbability of `OfficeChair`, near-plane no-clipping, and bounded vertical pitch without camera inversion operated cleanly.

### 9.3. Center-Screen `Physics.Raycast()` Interaction, Six Movable Objects & Two Fixed Anchors

- **Source-Verified Parameters:** `PlayerInteraction.cs` (`order +10`) casts `Camera.ViewportPointToRay(0.5, 0.5, 0)` up to `maxInteractionDistance = 3.0 m` against solid mask `raycastLayerMask.m_Bits = 19` (`QueryTriggerInteraction.Ignore`) so walls and fixed furniture always occlude line of sight, resolving both single-root and multi-child collider prefabs uniformly via `hit.collider.GetComponentInParent<InteractableObject>()`.
- **Six Movable Objects + Two Fixed Anchors (*Source-Verified & Student-Observed*):** Of the `8` desktop props resting on `DeskBig`, **`6` carry `InteractableObject`** (`Mug`, `Keyboard`, `WirelessMouse`, shared-prefab `SpeakerLeft` & `SpeakerRight`, and 4-collider `LampArchitect`) and **`2` (`Monitor`, `DesktopPC`) are intentionally fixed non-interactable anchors** (alongside fixed `DeskBig`, `DeskMat`, and `OfficeChair`). Stage B confirmed in both Chrome and Edge (`GP-04`–`GP-08`) that all `6` movable objects support full manipulation while `Monitor` and `DesktopPC` reject selection, occlude props behind them, and block overlapping placements.

### 9.4. Rotation, Spatial Placement Validation, Cancellation & Visual Feedback

- **Source-Verified Parameters:** `InteractableObject.cs` applies lossless `_BaseColor` cyan/amber tints via `MaterialPropertyBlock` and constructs collider-free, shadow-free `__PlacementPreview_*` ghosts using shared URP transparent green/red materials (`M_Interaction_PreviewValid`, `M_Interaction_PreviewInvalid`) paired with color-coded `InteractionHUD` crosshair/prompt feedback. `PlacementValidator.cs` validates candidate poses using `MinSurfaceNormalDot = 0.95f`, `45°` discrete Y-axis yaw steps (`R`), exact 2D SAT intersection (`SatSeparationEpsilon = 1e-5f`) for `DeskMat` (`0.753 m`) over `DeskBig/Col_Tabletop` (`0.750 m`), exact 4-corner local tabletop containment (`±0.001 m`), `5` downward support probes (`MaxSupportHeightDeltaMeters = 0.005 m`), and full unshrunk OBB `OverlapBoxNonAlloc` checks (reserving `0.002 m` vertical tolerance strictly for approved bottom-face support contact). On valid commit (`E`), `PlayerInteraction.CommitValidPlacement()` invokes a single explicit `Physics.SyncTransforms()` (`m_AutoSyncTransforms = 0`), previously proved same-frame in Unity Console (`TC-5.6-07a` `Mug` & `SpeakerLeft` PASS).
- **Student-Observed Browser Behavior:** Chrome and Edge (`GP-04`–`GP-11`) verified visually flush placement across `DeskBig` and `DeskMat` (including diagonal `Keyboard` edge crossings without mat clipping), accurate invalid-placement rejection, `8`-tap full rotation wrap, lossless `Q` cancellation, `3×` consecutive pickup/place cycles with immediate re-hover, and automatic ghost/highlight cleanup on `Escape` and external focus loss (`Alt+Tab` / tab switch).

### 9.5. Unity Web Export, Static Hosting & Web Portal Iframe Integration

- **Source-Verified & Agent-Verified Engineering Decisions:**
  - **Static Hosting Packaging (Task 5.7):** Unity 6 `Module3-Web` Build Profile (`Release` + `Runtime Speed` + `Managed Code Variant = Release`), **Gzip + Decompression Fallback (`.unityweb`)**, `webProgressiveAssetLoading: 0`, `webGLDataCaching: 1`, and **Single-Threaded (`webGLThreadsSupport: 0`)** enable serving on plain static hosts (`python -m http.server`, standard GitHub Pages) without custom `Content-Encoding` or `COOP`/`COEP` headers. `Mobile_RPAsset.asset` (Option 1: Forward, `Render Scale = 1.0`, `MSAA = 2x`, Additional Light Shadows `1024` Atlas, `Medium` Soft Shadows) restores `RoomLight` Spot Light shadows under WebGL 2.0.
  - **Portal Shell & Lifecycle (Task 5.8):** Embedded in the portal's shared unsandboxed `#module-iframe` (`#/module3`, `allow="... fullscreen;"` — omitting invalid `pointer-lock` Permissions-Policy token), paired with a dark-navy responsive shell (`modules/module3-webgame/index.html`, `TemplateData/style.css`), strictly relative URLs, passive `pointerlockchange` badge, `Fullscreen` button, `script.onerror`/Promise-rejection Retry UI (`hasInitFailed` BFCache-safe, verified by **7/7 agent-executed mocked JS runtime tests**), non-persisted `pagehide` defensive `exitPointerLock()` + best-effort `Quit()`, and `deploy-pages.yml` CI file validation.
- **Documented Platform Behavior vs. Student-Observed Browser Input Constraints:**
  - Because `js/router.js:602` focuses parent `mainEl` on route change, keyboard events do not reach `#module-iframe` until the user interacts with the canvas (`GP-13`: **no movement** under parent focus).
  - Separating Fullscreen (`#unity-fullscreen-button`) and Pointer Lock (`#unity-canvas` click) respected browser transient user-activation rules. In both Chrome and Edge, initial Pointer Lock succeeded in **`1` click**, immediate reacquisition after `Escape` **succeeded**, `WASD` **continued moving** after `Escape` while `#module-iframe` retained focus, and `Escape` while both Fullscreen and Pointer Lock were active **exited both modes** cleanly (`GP-12`–`GP-14`).

### 9.6. Observed Chromium Compatibility & Consolidated Limitations

- **Observed Chromium Compatibility (*Student-Observed*):** **`32/32` gameplay test executions accepted** (`16/16` Google Chrome, `16/16` Microsoft Edge) across portal-integrated and standalone execution, with `100%` behavioral parity across all `9` confirmed interaction/lifecycle observations (Section 4.3), clean loader-failure Retry recovery, and stable repeated route switching (`#/module3` ↔ `#/` ↔ `#/module2` ↔ `#/module1`) and reloads.
- **Consolidated Limitations (Preserved Transparently for Pre-Thesis Evaluation):**
  1. **Browser Engine Coverage:** Chrome and Edge share **Chromium (Blink + V8 + ANGLE)**; **Gecko (Firefox)** and **WebKit (Safari)** remain **untested** and cannot be extrapolated from Chromium results.
  2. **Keyboard Accessibility:** Embedded HTML controls (`#unity-fullscreen-button`) have limited `Tab`/`Enter`/`Space` keyboard activation after Unity initializes (accepted Task 5.8 limitation preserved in Chrome and Edge; mouse activation and parent portal focus recovery work cleanly).
  3. **Input Modality:** Desktop keyboard + mouse Pointer Lock only; mobile/touch controls are out of scope.
  4. **Lifecycle & Performance Scope:** `pagehide` `Quit()` is best-effort; WebAssembly linear memory high-water marks and GPU process VRAM are opaque to standard WebGL 2.0; optional cold/warm startup measurements (`BC-10`) were not executed; production GitHub Pages HTTPS verification remains deferred to **Phase 8**.

### 9.7. Phase 5 Completion Status (`9/9` Tasks Completed)

All nine Phase 5 tasks (`5.1`–`5.9`) in `TASKS.md` are now verified and marked `[x]` at local static-HTTP scope. **Phase 6 (Module 4 – AR/VR)** remains pending (`[ ]`) and untouched.

---

## 10. Conceptual Knowledge Check

### Questions

1. Why do passing tests in **Google Chrome** and **Microsoft Edge** **not** guarantee that Module 3 will behave identically in **Mozilla Firefox** or **Apple Safari**?
2. Why does clearing only the browser's HTTP cache (or ticking *"Disable cache"* in DevTools Network) **not** produce a true cold-cache startup measurement for Module 3?
3. When auditing `Module3Scene.unity` and `Assets/Prefabs/Furniture/*.prefab`, why did we find **`6`** interactable desktop objects instead of **`8`**—and why must `Monitor` and `DesktopPC` still be tested in Task 5.9?
4. Why does `PlayerMovement.cs` not gate `WASD` on `Cursor.lockState == CursorLockMode.Locked`, why must post-`Escape` WASD behavior still be recorded as a live browser observation (`GP-13`), and why does clicking the portal sidebar after `Escape` stop in-game keyboard input?
5. Why does Module 3 separate entering Fullscreen (`#unity-fullscreen-button`) and acquiring Pointer Lock (clicking `#unity-canvas`) into two separate user clicks rather than calling both inside a single click handler?

### Answer Key

1. Chrome and Edge share the **Chromium** rendering, WebGL/ANGLE, V8 WebAssembly, and Pointer Lock core. Firefox runs on **Gecko + SpiderMonkey** and Safari runs on **WebKit + JavaScriptCore (Metal)**—independent engines with different shader translation paths, Fullscreen/Pointer Lock security heuristics, and Safari's documented IndexedDB-in-iframe caveats.
2. Module 3 builds with `webGLDataCaching: 1`, which stores Unity asset payloads in browser **IndexedDB** (`UnityCache`) independently of the HTTP cache. A genuine cold-cache baseline requires a fresh isolated profile (`--user-data-dir`) or clearing both HTTP cache and origin IndexedDB storage.
3. `DeskBig` holds `8` desktop props total, but accepted Task 5.6 intentionally attached `InteractableObject` to `6` movable desktop accessories (`Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`) while keeping `Monitor` and `DesktopPC` as fixed workstation anchors. Testing `Monitor` and `DesktopPC` in Task 5.9 verifies negative selection (cannot be picked up), raycast occlusion (blocking selection of props behind them), and unshrunk OBB placement blocking.
4. `PlayerMovement.Update()` reads `<Keyboard>/w,a,s,d` without checking `Cursor.lockState == CursorLockMode.Locked` (preserved intentionally from Tasks 5.3–5.4), and `WebGLInput.captureAllKeyboardInput` (`true`) captures keyboard events routed to `#module-iframe` while it holds focus. However, actual browser focus retention after `Escape` is a runtime browser behavior that must be observed rather than assumed (`GP-13`). Clicking the portal sidebar after `Escape` explicitly moves browser focus to the parent portal document, so keyboard events no longer reach the iframe.
5. Under browser User Activation rules, `Element.requestFullscreen()` consumes transient user activation; calling `requestPointerLock()` afterward in the same handler fails, and browsers differ in sequencing both requests simultaneously. Separating them into two discrete user gestures guarantees fresh transient activation for each API across browsers.

### Essential Concepts Carrying Forward Into Phase 6

- **Honest Evidence Discipline:** Distinguish Chromium-verified behavior from untested Gecko/WebKit engines, and record exact observed edge cases (click counts, `Escape` sequencing, unlocked-WASD focus split) verbatim rather than assuming ideal behavior.
- **Preparing for Phase 6 (Module 4 – AR/VR):** Just as Module 3 depends on desktop WebGL 2.0 + Pointer Lock + keyboard focus, Module 4 (`<model-viewer>` and WebXR) introduces mobile-device ARCore/ARKit and HTTPS secure-context constraints where device/browser compatibility diverges even more sharply across engines.

---

## 11. Authoritative References

- **Unity `6000.6` Official Documentation:**
  - *Browser compatibility (Unity Web)*: https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-browsercompatibility.html
  - *Web Player settings (WebGL 2.0, WebAssembly 2023, Compression, Data Caching, Memory)*: https://docs.unity3d.com/6000.6/Documentation/Manual/class-PlayerSettingsWebGL.html
  - *Input in Unity Web* & `WebGLInput` API (`stickyCursorLock`, `captureAllKeyboardInput`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-input.html and https://docs.unity3d.com/6000.6/Documentation/ScriptReference/WebGLInput.html
  - *Memory in Unity Web*: https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-memory.html
  - *Deploy a Web application*: https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-deploying.html
- **W3C / WHATWG / MDN Web Platform Documentation:**
  - W3C Pointer Lock 2.0 Specification: https://w3c.github.io/pointerlock/
  - MDN Web Docs — *Pointer Lock API*: https://developer.mozilla.org/en-US/docs/Web/API/Pointer_Lock_API
  - MDN Web Docs — *Fullscreen API*: https://developer.mozilla.org/en-US/docs/Web/API/Fullscreen_API
  - MDN Web Docs — *User activation (`UserActivation.isActive` / `hasBeenActive`)*: https://developer.mozilla.org/en-US/docs/Web/Security/User_activation
  - MDN Web Docs — *`<iframe>`: The Inline Frame element*: https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/iframe
  - MDN Web Docs — *`Window: pagehide` & `pageshow` events (BFCache)*: https://developer.mozilla.org/en-US/docs/Web/API/Window/pagehide_event
  - MDN Web Docs — *`HTMLCanvasElement: webglcontextlost` event*: https://developer.mozilla.org/en-US/docs/Web/API/HTMLCanvasElement/webglcontextlost_event
- **Project Internal Specifications & Accepted Baseline Evidence:**
  - [Module 3 Technical Specification](../../specs/module3-spec.md)
  - [System Architecture](../../ARCHITECTURE.md)
  - [Task 5.2 Single-Room Environment](./task5.2-single-room-environment.md)
  - [Task 5.5 BoxCollider Boundaries](./task5.5-boxcollider-boundaries.md)
  - [Task 5.6 Raycast-Based Object Interaction](./task5.6-raycast-object-interaction.md)
  - [Task 5.7 Unity Web Build Export](./task5.7-unity-web-build-export.md)
  - [Task 5.8 Web Portal Integration](./task5.8-web-portal-integration.md)
  - [Module 2 Browser Testing & Evaluation Reference (Task 4.8)](../module2/task4.8-browser-testing-and-evaluation.md)
