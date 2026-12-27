# Phase 5 – Task 5.8: Web Portal Integration (`#/module3`)

- **Module:** Module 03 – Web Games (`modules/module3-webgame/` integrated at portal route `#/module3`)
- **Phase & Task:** Phase 5 – Task 5.8 (*Integrate the build into the Web Portal*)
- **Stage Summary:** **Stage A – Research, Architecture Analysis & Integration Plan (`PASS with refinements`)**; **Stage B – Incremental Implementation, P3 BFCache Failure-State Fix & Verification (`ACCEPTED` — Static Audits PASS, 7/7 Mocked JS Runtime Tests PASS)**; **Stage C – Student Manual Browser Verification in Google Chrome (`COMPLETED` — 15/15 Executed: 14 PASS, 1 Accepted with Known Limitation)**
- **Development Branch:** `feature/phase5-module3-webgame`
- **Accepted Baseline Commit:** `c2e1e96` (`feat(module3): export and verify standalone Unity Web build`)
- **Unity Build Baseline (Preserved Byte-for-Byte):** Unity `6000.6.3f1 (45d8eee7de74)`, URP `17.6.0` (`Mobile_RPAsset` Option 1), Input System `1.20.0` (New Input System only), uGUI `2.6.0`, Built-in 3D Physics (PhysX), WebGL 2.0, `wasm32` / WebAssembly 2023, Gzip + Decompression Fallback (`.unityweb`), Single-Threaded (`webGLThreadsSupport: 0`), Release (`Runtime Speed`), `17` files (`14,345,508` B / `13.6809 MiB` Task 5.7 baseline -> `14,371,641` B / `13.7059 MiB` after Stage B shell refinement; all 4 `Build/` binaries verified `4/4` SHA-256 unchanged against `c2e1e96`)
- **Last Updated:** 2026-12-28
- **Status:** **Completed (`[x]` in `TASKS.md`)** — Portal integration verified across automated static/SHA-256 checks, 7/7 mocked JS runtime lifecycle tests, and 15/15 student-performed Google Chrome checks (`14` PASS, `1` accepted with a documented keyboard-accessibility limitation on embedded HTML controls after Unity initialization). Multi-browser compatibility testing remains deferred to **Task 5.9**, and live GitHub Pages deployment verification remains in **Phase 8**.

---

## 1. Research Objectives, Learning Outcomes & Epistemic Discipline

### 1.1. Research Objectives

Task 5.8 investigates how to integrate the verified standalone Unity Web Game (`modules/module3-webgame/`) into the shared **Graphics Research Hub** Web Portal (`#/module3`) while preserving the accepted Task 5.7 gameplay, physics, lighting, and compiled `Build/` artifacts byte-for-byte.

Specifically, **Stage A** accomplishes four research goals before any integration code is written:

1. **Repository & Architecture Audit:** Verify the live Git state, accepted Task 5.7 baseline (`c2e1e96`), portal hash-routing architecture (`js/router.js`, `index.html`, `css/main.css`, `js/sidebar.js`), Module 3's exported `Default` template shell, Module 2's verified Task 4.7 integration pattern, and GitHub Pages CI staging/validation boundaries (`.github/workflows/deploy-pages.yml`).
2. **Authoritative Web Platform & Unity `6000.6` Analysis:** Investigate iframe browsing-context isolation, relative URL resolution under GitHub Pages subpaths, keyboard focus transfer across iframe boundaries, W3C Pointer Lock 2.0 (`sandbox` vs. Permissions Policy, transient activation, `Escape`, Fullscreen interaction, focus loss), responsive canvas/backing-buffer synchronization (`matchWebGLToCanvasSize`), uGUI `CanvasScaler` HUD behavior, and Unity WebAssembly iframe teardown (`pagehide`/`pageshow` BFCache, cooperative `Quit()`).
3. **Module 2 vs. Module 3 Differential Integration Design:** Identify which verified patterns from Module 2 (Task 4.7) transfer cleanly and where Module 3's first-person keyboard + Pointer Lock interaction model, violet identification hue (`#9A8CFF`), and voluntary CC0 1.0 asset attribution require targeted adaptations—without rebuilding Unity.
4. **Incremental Execution & Verification Plan:** Define Stage B's surgical implementation steps, Stage C's measurable integration acceptance criteria and cross-module regression tests (Module 1 and Module 2), and clear boundaries separating Task 5.8 from Task 5.9 (*Test gameplay and browser compatibility*) and Phase 8 (*Deployment*).

### 1.2. Learning Outcomes

After studying this Stage A document and executing Stages B–C, the student should be able to:

- Explain why an `<iframe>` provides DOM/CSS/JS document isolation without guaranteeing an independent OS process, isolated GPU memory budget, or immediate WebAssembly heap reclamation.
- Trace how relative URLs (`./`, `../`, `Build/...`, `TemplateData/...`, `../../css/fonts.css`) resolve consistently across both `http://127.0.0.1:8001/` and GitHub Pages repository subpaths (`https://<user>.github.io/<repo>/`).
- Distinguish between **iframe focus** (`document.activeElement` across nested browsing contexts), **Unity keyboard capture** (`WebGLInput.captureAllKeyboardInput`), and **HTML5 Pointer Lock** (`requestPointerLock()`, `WebGLInput.stickyCursorLock`, transient activation, `Escape` release).
- Explain why `pointer-lock` should **not** be placed in `<iframe allow="...">` (it is not a recognized Chromium Permissions-Policy token) and how unsandboxed vs. sandboxed (`allow-pointer-lock`) iframes govern Pointer Lock.
- Calculate how Unity's `matchWebGLToCanvasSize` and uGUI `CanvasScaler` (`Scale With Screen Size`, `1920 × 1080`, `Match = 0.5`) maintain exact crosshair-to-raycast alignment across responsive iframe sizes and fullscreen mode.
- Trace all portal route-switch lifecycle paths (`#/module3` ↔ `#/`, `#/module3` ↔ `#/module2`, `#/module3` ↔ `#/module1`, `Reload module`, `F5`, and BFCache).

### 1.3. Epistemic Separation (Fact vs. Documentation vs. Hypothesis vs. Runtime Check)

Throughout this document, claims are explicitly categorized into four evidentiary tiers:

| Category | Meaning | Examples in This Document |
|---|---|---|
| **Repository-Verified Fact** | Directly observed by inspecting files, Git history, YAML/HTML/CSS/JS source, or SHA-256 digests in this workspace. | `c2e1e96` file sizes & SHA-256 hashes; `#module-iframe` attributes in `index.html:1665-1678`; `js/router.js:47-55` route table; `Module3Scene.unity` `CanvasScaler` values. |
| **Documented Platform Behavior** | Defined by authoritative Unity `6000.6` documentation, W3C/WHATWG web standards, or MDN Web Docs. | `matchWebGLToCanvasSize` default `true`; `WebGLInput.captureAllKeyboardInput` default `true`; W3C Pointer Lock 2.0 `sandbox="allow-pointer-lock"` rule; `pagehide`/`pageshow` BFCache semantics. |
| **Implementation Hypothesis** | Engineering inference drawn from documented behavior + source inspection, **not yet proven** in an embedded browser run. | Whether the first click on an unfocused `#module-iframe` immediately acquires Pointer Lock or requires two clicks; whether Chromium `Escape` exits Pointer Lock only or both Pointer Lock and Fullscreen; whether `PromptPanel` stays comfortably legible at embedded `620px` height. |
| **Condition Requiring Runtime Testing** | Concrete scenario that **must** be executed and observed in Stage C (local HTTP Chrome) or Task 5.9 (multi-browser) before making any completion claim. | Embedded Pointer Lock acquire/release/reacquire; WASD + `E`/`R`/`Q` focus boundaries; `#/module3` ↔ `#/module2` Unity-to-Unity transition stability; Module 1 & Module 2 regression; DevTools zero-404 / zero-blocking-error audit. |

---

## 2. Project Context & Repository Audit (Verified `2026-12-23`)

All items below were verified directly via read-only Git, PowerShell SHA-256, and source-file inspection prior to making any Stage B edits.

### 2.1. Git State & Accepted Task 5.7 Baseline

| Audit Item | Repository-Verified Fact | Evidence Source |
|---|---|---|
| **Active Branch** | `feature/phase5-module3-webgame` (`ahead 10` of `origin/feature/phase5-module3-webgame`) | `git branch --show-current`, `git status` |
| **HEAD Commit** | `c2e1e96` — `feat(module3): export and verify standalone Unity Web build` (28 files changed) | `git log -n 5 --oneline`, `git show --stat c2e1e96` |
| **Working Tree (Pre-Stage A)** | Clean (`nothing to commit, working tree clean`) | `git status` |
| **Task 5.7 Status** | Completed (`[x]` in `TASKS.md:69`); all 6 acceptance criteria (`AC-5.7-01` – `AC-5.7-06`) passed in standalone Google Chrome | `TASKS.md:69`, `docs/research/module3/task5.7-unity-web-build-export.md` |

### 2.2. Exported Module 3 Web Build Structure (`modules/module3-webgame/`)

Currently `modules/module3-webgame/` contains **17 files** totaling **`14,345,508` bytes** (`14.3455 MB` decimal / `13.6809 MiB` binary):

- **4 Compiled Unity `Build/` Artifacts (Immutable Baseline — Must Remain Byte-for-Byte Identical):**

| File under `modules/module3-webgame/Build/` | Exact Size (Bytes) | Share of Stored Dist. | Baseline SHA-256 Digest (`c2e1e96`) |
|---|---:|---:|---|
| `module3-webgame.wasm.unityweb` | `9,904,248` | `69.04%` | `790585A097C91490CC22339B3C4F62719DA031FBC8283BE973C29831B520F28A` |
| `module3-webgame.data.unityweb` | `4,297,417` | `29.96%` | `D11EFC39697E23368B26430A07D557E64AAA6A33A585E7A5063EA680FC022514` |
| `module3-webgame.framework.js.unityweb` | `74,512` | `0.52%` | `2ECBEC7B91403867E01A8F17DDAE238EF7AEF0601EA7B2CFBC243EA9BCB85C12` |
| `module3-webgame.loader.js` | `48,772` | `0.34%` | `AD911359453D08144DF046627E69F907304A69F3CB880AE2D4E4B654432595EC` |

- **2 Web Player Shell Files (Default Unity Template — Targeted for Stage B Refinement):**
  - `modules/module3-webgame/index.html` (`6,445` B) — Unmodified Unity `6000.6.3f1` `APPLICATION:Default` template.
  - `modules/module3-webgame/TemplateData/style.css` (`1,666` B, 18 lines) — Unmodified Default template stylesheet.
- **11 Static Template Assets (`TemplateData/`):** `favicon.ico` (`2,305` B) plus 10 default Unity PNG icons/bars (`unity-logo-*.png`, `progress-bar-*.png`, `fullscreen-button.png`, `MemoryProfiler.png`, `webmemd-icon.png`). Retaining these intact keeps the distribution at 17 files cleanly (matching Module 2's Task 4.7 approach) without deleting exported files.

#### Concrete Deficiencies Identified in the Current `Default` Template (`modules/module3-webgame/index.html` & `TemplateData/style.css`)

1. **Fixed `960 × 600` Desktop Box Overflows Portal Iframe:** Lines 118–119 of `index.html` hard-code `fullscreenContainer.style.width = "960px"; fullscreenContainer.style.height = "600px";` and `TemplateData/style.css:3` centers `#unity-container` via `position: absolute; left: 50%; top: 50%; transform: translate(-50%, -50%)` on an unstyled white `<body>`. Combined with `#unity-footer` (`38px`), the total fixed height (`638px`) exceeds the current default `.module-iframe` `min-height: 540px`, clipping top/bottom edges and breaking visual cohesion with the dark navy portal (`DESIGN.md`).
2. **Non-Tab-Focusable Canvas (`tabindex="-1"`):** Line 13 sets `<canvas id="unity-canvas" width="960" height="600" tabindex="-1">`, omitting keyboard tab focusability and an accessible `aria-label`.
3. **Premature Loading-Bar Dismissal & Missing Failure Recovery:**
   - Lines 130–135 hide `#unity-loading-container` when `progress >= 1` inside the progress callback rather than waiting for the `createUnityInstance()` Promise to resolve (Wasm compilation/scene startup can still be running at `progress === 1`).
   - No `script.onerror` handler if `Build/module3-webgame.loader.js` fails to load.
   - No `try/catch` around `createUnityInstance()` for synchronous throws.
   - Promise rejection invokes a blocking browser `alert(message)` (line 142) instead of a structured dark-theme error overlay with a `Retry Initialization` button.
   - `unityShowBanner()` uses `div.innerHTML = msg` (line 46) instead of safe `textContent`.
4. **No Lifecycle Teardown (`pagehide` / `pageshow`):** No BFCache-aware cooperative `unityInstance.Quit()` or defensive Pointer Lock cleanup when the iframe document unloads during portal route transitions.
5. **Missing User Guidance, Controls Summary & Academic Provenance:** Displays Unity's generic `module3-game` footer in Arial instead of concise first-person control hints (`Click: Lock Mouse · WASD: Move · E: Select/Place · R: Rotate · Q: Cancel · Esc: Unlock`), desktop-input compatibility disclosure, and voluntary CC0 1.0 asset attribution (`Office low poly pack` by Victor MEUNIER / `MrEliptik`).

### 2.3. Portal Routing, Shared Iframe & Styling Audit

| File & Line Range | Repository-Verified Current State | Integration Assessment for `#/module3` |
|---|---|---|
| `js/router.js:47-55` | `ROUTES["/module3"]` already wires `badge: "03"`, `title: "Web Games"`, `iframeSrc: "./modules/module3-webgame/index.html"`, `tags: ["Unity", "C#", "Unity Web build"]`. | Route & relative `iframeSrc` are **already active**. Only `tags` (align to `["Unity", "C#", "WebGL 2.0", "WebAssembly"]`, matching Module 2 at line 44) and optionally `summary` need minor metadata refinement. Zero router logic changes needed. |
| `js/router.js:248-485` | Single shared `#module-iframe` with numbered `request` objects, `cancelCurrentRequest()`, stale `load` filtering (`previousDocument`, `targetHref`), `verifyLoadedDocument()`, `20000 ms` timeout, `Reload module`, and `Retry module`. | Reuse completely unchanged. |
| `js/router.js:529-605` | Navigating to `#/`, `#/docs`, `#/about` sets `moduleView.hidden = true` (retains iframe). Navigating to another module replaces `#module-iframe` `src`. Every non-first route change runs `mainEl.focus({ preventScroll: true })` (line 602). | Reuse unchanged; note critical focus implication: `mainEl.focus()` places initial keyboard focus in the **parent** portal document upon entering `#/module3`. |
| `index.html:1665-1678` | `#module-iframe` has `allow="xr-spatial-tracking; fullscreen; gamepad; accelerometer; gyroscope; magnetometer;"` and `allowfullscreen`, with **no `sandbox` attribute**. | **No edit needed.** Unsandboxed same-origin iframe permits Pointer Lock by default and Fullscreen via `allow="... fullscreen"` + `allowfullscreen`. Do **not** add `pointer-lock` to `allow` (Section 3.3). |
| `index.html:327-370`, `1103-1257` | Sidebar nav link and Overview card (`data-module="03"`, violet `#9A8CFF`, one-point perspective room + raycast SVG) already link to `#/module3`. | **No edit needed.** Preserves full consistency with Module 2's card and avoids touching unrelated portal markup. |
| `css/main.css:1131-1139`, `1928-1931` | `.module-view[data-module="03"]` defines violet `--module-accent: var(--color-module-webgame)` (`#9A8CFF`), but lacks the `min-height: 620px` (desktop) / `480px` (`<= 767px`) iframe rules added for `[data-module="02"]`. | Add parallel `[data-module="03"]`-scoped height rules matching Module 2 without modifying Module 1, 2, or 4 rules. |
| `js/sidebar.js:167-176` | Parent document `keydown` handler only intercepts `Escape` when the mobile/tablet off-canvas drawer is open (`if (!isOpen) return;`). | **No conflict** with desktop Pointer Lock `Escape` release. |

### 2.4. GitHub Pages Deployment Workflow Audit (`.github/workflows/deploy-pages.yml`)

- **Staging Copy (Lines 45–50):** Runs `cp -a modules "${STAGE_DIR}/"`, which recursively stages all 17 files inside `modules/module3-webgame/` while excluding `unity-projects/` and `docs/research/` (lines 115–131).
- **CI Validation Gap (Line 104):** `required_files` currently validates only `"modules/module3-webgame/index.html"`, whereas Module 2 (lines 97–103) explicitly validates its `index.html`, `TemplateData/style.css`, `TemplateData/favicon.ico`, and all 4 `Build/` files.
- **Required Stage B Update:** Add Module 3's 6 runtime files (`TemplateData/style.css`, `TemplateData/favicon.ico`, and the 4 `Build/module3-webgame.*` files) to `required_files` in `.github/workflows/deploy-pages.yml` so CI catches accidental deletion, rename, or partial export before publishing to GitHub Pages.

### 2.5. Module 3 Scene, HUD & Asset Attribution Audit

- **Accepted Runtime Scripts (`Assets/Scripts/*.cs` — Preserved Untouched):**
  - `MouseLook.cs:272-274` sets `WebGLInput.stickyCursorLock = false;` (`#if UNITY_WEBGL && !UNITY_EDITOR`), calls `Cursor.lockState = CursorLockMode.Locked` on `lockCursorAction.WasPressedThisFrame()` (`<Mouse>/leftButton`) when `Application.isFocused` (`L219-222`), defers `Cursor.visible = false` until `Cursor.lockState == CursorLockMode.Locked` is actually observed (`L231-237`), and releases lock on `OnApplicationFocus(false)` (`L157-163`).
  - `PlayerMovement.cs:122-238` polls `<Keyboard>/w,a,s,d` via New Input System without gating on `Cursor.lockState`.
  - `PlayerInteraction.cs:213-219`, `259-266` observes `Application.isFocused && Cursor.lockState == CursorLockMode.Locked`; whenever unfocused or unlocked, calls `ResetInteractionState("Click to lock cursor")` (cancels held object, destroys preview ghost, clears highlights).
- **HUD Layout (`Module3Scene.unity` — Preserved Untouched):**
  - `InteractionCanvas`: `Screen Space - Overlay`, `CanvasScaler` = `Scale With Screen Size`, `ReferenceResolution = 1920 × 1080`, `MatchWidthOrHeight = 0.5`.
  - `Crosshair`: `8 × 8` px, anchored center `(0.5, 0.5)`, `AnchoredPosition = (0, 0)`.
  - `PromptPanel`: `540 × 44` px, anchored bottom-center `(0.5, 0)`, `AnchoredPosition = (0, 72)`, `LegacyRuntime.ttf` at `22` px.
- **Asset Attribution (`docs/research/module3/asset-attribution.md`):**
  - **Office low poly pack** by **Victor MEUNIER (`MrEliptik`)** (`https://mreliptik.itch.io/office-low-poly-pack`, `https://www.victormeunier.com`), licensed under **CC0 1.0 Universal** (`https://creativecommons.org/publicdomain/zero/1.0/`). Attribution is not legally mandatory under CC0 1.0 but is retained voluntarily in the player footer as good academic practice alongside modification notes and desktop-input compatibility disclosures.

---

## 3. Technical Research & Platform Analysis

### 3.1. Unity Web Build Integration Through an `<iframe>`

- **Documented Behavior (HTML Living Standard / MDN `<iframe>`):** Embedding `modules/module3-webgame/index.html` inside `#module-iframe` creates a **nested browsing context** with its own `window`, `document`, CSS cascade, DOM event tree, and JavaScript global scope.
  - Portal styles (`css/main.css`) do not leak into the Unity player shell, and Unity/Emscripten globals (`createUnityInstance`, `unityFramework`) do not collide with the portal shell (`js/router.js`, `js/sidebar.js`).
- **Critical Isolation Distinction (Documented & Architecture Rule):** Same-origin iframe isolation provides **architectural modularity**, **not** a security sandbox, separate OS renderer process, independent GPU memory pool, or guaranteed automatic WebAssembly/WebGL cleanup on hide or unload.
- **Dual Readiness States (Repository-Verified + Documented):**
  1. **Portal Document Readiness (`js/router.js`):** Fires when `#module-iframe`'s `load` event completes and `verifyLoadedDocument()` confirms HTTP `< 400`. Proves only that `modules/module3-webgame/index.html` loaded.
  2. **Unity Runtime Readiness (`modules/module3-webgame/index.html`):** Confirmed **only** when `window.createUnityInstance(canvas, config, updateProgress)` resolves its Promise after fetching `module3-webgame.loader.js`, decompressing the 3 `.unityweb` Gzip payloads (`14.28 MB` -> `45.82 MB`), compiling `module3-webgame.wasm`, initializing WebGL 2.0, and loading `Module3Scene.unity`.

### 3.2. Relative URL Resolution Under GitHub Pages Repository Subpaths

- **Documented Behavior (WHATWG URL Standard / GitHub Pages):** A GitHub Pages project site is hosted under a repository subpath: `https://<username>.github.io/<repository>/`. Root-absolute URLs (`/css/fonts.css`, `/modules/...`, `/Build/...`) resolve against the origin root (`https://<username>.github.io/...`) and return `404`.
- **Verified Relative Resolution Chain for Module 3:**

| Context | Base URL (GitHub Pages Example) | Relative Reference | Resolved URL |
|---|---|---|---|
| Portal (`index.html`, `js/router.js`) | `https://<user>.github.io/<repo>/` | `./modules/module3-webgame/index.html` | `https://<user>.github.io/<repo>/modules/module3-webgame/index.html` |
| Module 3 Shell (`index.html`) | `.../modules/module3-webgame/index.html` | `../../css/fonts.css` | `https://<user>.github.io/<repo>/css/fonts.css` |
| Shared Fonts (`css/fonts.css`) | `.../css/fonts.css` | `../assets/fonts/IBMPlexSans-*.woff2` | `https://<user>.github.io/<repo>/assets/fonts/IBMPlexSans-*.woff2` |
| Module 3 Shell (`index.html`) | `.../modules/module3-webgame/index.html` | `TemplateData/style.css` | `.../modules/module3-webgame/TemplateData/style.css` |
| Module 3 Shell (`index.html`) | `.../modules/module3-webgame/index.html` | `Build/module3-webgame.loader.js` | `.../modules/module3-webgame/Build/module3-webgame.loader.js` |
| Unity Loader (`loader.js`) | `.../modules/module3-webgame/index.html` | `Build/module3-webgame.{data,framework.js,wasm}.unityweb` | `.../modules/module3-webgame/Build/module3-webgame.*.unityweb` |

- **Hash Routing Compatibility:** Because `#/module3` lives exclusively in the URL fragment (`window.location.hash`), it is never sent to the static host and never alters the document's base path for relative asset resolution.

### 3.3. Keyboard Focus, WASD Input, Pointer Lock, `Escape`, Fullscreen & Focus Loss Inside an Iframe

This is the **primary technical differentiator** between Module 3 (first-person interactive Web Game) and Module 2 (mouse-driven 3D configurator).

#### A. Keyboard Focus Across Iframe Boundaries & `WebGLInput.captureAllKeyboardInput`

- **Documented Behavior (MDN / Unity `6000.6` `WebGLInput`):**
  - Keyboard events (`keydown`, `keyup`) are dispatched exclusively to the browsing context that holds active focus.
  - Upon route navigation to `#/module3`, `js/router.js:602` focuses `mainEl` in the **parent portal document**. Therefore, immediately after loading `#/module3`, pressing `W/A/S/D` or `E/R/Q` targets the parent portal, **not** Unity.
  - Inside Unity Web, `WebGLInput.captureAllKeyboardInput` defaults to `true` (meaning Unity captures keyboard events directed at the **iframe's `window`/`document`** once the iframe is focused, without requiring the canvas to retain element focus over sibling HTML elements inside the same iframe). It does **not** steal keyboard events while focus resides in the parent portal document.
- **Interaction & Shell Design Implication:**
  - Clicking `#unity-canvas` transfers focus into the iframe browsing context and simultaneously initiates Module 3's click-to-lock flow.
  - Changing `#unity-canvas` from `tabindex="-1"` to `tabindex="0"` and calling `canvas.focus({ preventScroll: true })` on canvas `pointerdown` (without calling `preventDefault()`, preserving browser user-gesture propagation and Unity's own listeners) ensures focus returns cleanly to the canvas after clicking the shell's `Fullscreen` button or footer links.
  - **Condition Requiring Runtime Testing:** Verify (1) whether pressing `W/A/S/D` before clicking the iframe safely does nothing (no unintended movement while focus is in parent portal), (2) whether clicking the canvas focuses the iframe and enables `W/A/S/D` + `E`/`R`/`Q`, and (3) whether `WebGLInput.captureAllKeyboardInput = true` causes any issue with keyboard activation of the shell's HTML `Fullscreen` button once focused inside the iframe.

#### B. Pointer Lock Inside an Iframe: `sandbox` vs. Permissions Policy (`allow`)

- **Documented Behavior (W3C Pointer Lock 2.0 / MDN / Chromium):**
  - **Unsandboxed Same-Origin Iframe:** Pointer Lock (`element.requestPointerLock()`) is **allowed by default** when triggered by **transient user activation** (e.g., a mouse click) inside an active document.
  - **Sandboxed Iframe Rule:** Adding a `sandbox` attribute blocks Pointer Lock unless `allow-pointer-lock` is explicitly included (`sandbox="allow-scripts allow-same-origin allow-pointer-lock ..."`). Because `#module-iframe` (`index.html:1665-1678`) intentionally omits `sandbox`, Pointer Lock is not blocked by sandboxing.
  - **Important Chromium Pitfall Avoided:** `pointer-lock` is **NOT** a recognized HTTP/iframe `Permissions-Policy` directive in Chromium/Blink—adding `pointer-lock` to `<iframe allow="...">` produces a console warning (`Unrecognized feature: 'pointer-lock'`). Therefore, `#module-iframe`'s existing `allow` attribute **must not** be modified to add `pointer-lock`.
- **Implementation Hypothesis Requiring Runtime Testing (1-Click vs. 2-Click Focus+Lock):**
  - In Task 5.7 standalone Chrome, a single click on `#unity-canvas` reliably acquired Pointer Lock.
  - Inside `#module-iframe`, when focus initially sits on the parent portal's `mainEl`, the first click on `#unity-canvas` both activates/focuses the iframe and fires `mousedown` -> Unity `lockCursorAction.WasPressedThisFrame()`. Depending on Chromium's timing between iframe focus activation, `Application.isFocused` update, and Unity's `requestAnimationFrame` `Update()`, the first click may lock immediately **or** may focus on click 1 and lock on click 2. Stage C must explicitly test and record the actual observed click count!

#### C. `Escape`, Fullscreen + Pointer Lock Interaction, and Focus-Loss Cleanup

- **Documented Behavior (MDN Pointer Lock API & Fullscreen API / Unity `MouseLook.cs`):**
  - **Embedded `Escape`:** Pressing `Escape` is intercepted by the browser to release Pointer Lock (`document.pointerLockElement` -> `null`, firing `pointerlockchange`). Because `MouseLook.cs:273` sets `WebGLInput.stickyCursorLock = false`, Unity synchronizes `Cursor.lockState` to `None`, `MouseLook.Update()` restores `Cursor.visible = true`, and `PlayerInteraction.Update()` calls `ResetInteractionState("Click to lock cursor")` (destroying any held preview ghost and clearing highlights).
  - **Fullscreen via Shell Button:** `#module-iframe` already grants `allow="... fullscreen;"` and `allowfullscreen`. Clicking `#unity-fullscreen-button` invokes `activeUnityInstance.SetFullscreen(1)` targeting `fullscreenElementID: "unity-fullscreen-container"`. Because the user clicks the HTML button while unlocked and clicks the canvas **after** entering fullscreen to lock the cursor, this avoids MDN's documented simultaneous `requestFullscreen()` + `requestPointerLock()` transient-activation conflict.
  - **Fullscreen + Pointer Lock `Escape` Behavior (Condition Requiring Runtime Testing):** When **both** Fullscreen and Pointer Lock are active simultaneously, browser handling of `Escape` varies by engine/version (some browsers exit Pointer Lock first and require a second `Escape` to exit Fullscreen; Chromium may exit both or exit Pointer Lock while holding/re-pressing exits Fullscreen). Stage C must observe and document the actual Chrome behavior and verify that Unity's HUD, cursor visibility, and canvas layout recover cleanly afterward.
  - **Focus Loss (`Alt+Tab`, Tab Switch, Clicking Portal Sidebar/Header):** Moving focus out of `#module-iframe` exits Pointer Lock automatically and triggers `OnApplicationFocus(false)` in both `MouseLook.cs` and `PlayerInteraction.cs`, cleanly restoring cursor visibility and cancelling any held object without altering the original prop's `Transform`.
  - **Preserved Unlocked WASD Behavior (Known Design Trade-off):** Because `PlayerMovement.cs` intentionally does not gate WASD on `Cursor.lockState == CursorLockMode.Locked`, if the user presses `Escape` while focus remains inside the iframe, WASD keys may still move the player until focus moves to the parent portal (by clicking the sidebar/header). This is expected behavior from the preserved Task 5.7 build and should be verified and documented transparently rather than silently modified.

### 3.4. Responsive Unity Canvas Sizing, Backing Buffer & HUD Alignment

- **Documented Behavior (Unity `6000.6` Web Templates & MDN `devicePixelRatio`):**
  - Keeping `config.matchWebGLToCanvasSize` at its default (`true`) synchronizes the WebGL 2.0 drawing buffer (`canvas.width × canvas.height`) with the CSS layout dimensions (`clientWidth × clientHeight`) scaled by `window.devicePixelRatio` (`1.25` expected at Windows 125% scaling / 100% browser zoom).
  - Leaving `config.devicePixelRatio` unset preserves native crispness without artificial downsampling (matching Module 2).
- **HUD Scaling & Crosshair Alignment Analysis (Verified `Module3Scene.unity` + Analytical Calculation):**
  - `Crosshair` (`8 × 8` px) is anchored at `(0.5, 0.5)`, `AnchoredPosition (0, 0)`, matching `playerCamera.ViewportPointToRay(0.5, 0.5, 0)` across **every** aspect ratio when the WebGL buffer matches the CSS aspect ratio (zero CSS stretching!).
  - `InteractionCanvas` uses `Scale With Screen Size` (`1920 × 1080`, `Match = 0.5`), giving scale factor $s = \sqrt{(W_{\text{css}} \cdot H_{\text{css}}) / (1920 \cdot 1080)}$:

| Representative Viewport State | Approx. Canvas CSS Box *(Hypothesis)* | Computed uGUI Scale $s$ | `PromptPanel` (`540 × 44`) Rendered CSS | `Crosshair` (`8 × 8`) Rendered CSS | Expected Readability / Visual Check |
|---|---:|---:|---:|---:|---|
| Desktop Portal (Sidebar Expanded) | `~1050 × 520` px | `~0.513` | `~277 × 23` px | `~4.1 × 4.1` px | Fits cleanly; verify `LegacyRuntime.ttf` legibility in Stage C |
| Desktop Portal (Sidebar Collapsed) | `~1160 × 520` px | `~0.540` | `~291 × 24` px | `~4.3 × 4.3` px | Slightly larger/clearer; verify smooth resize |
| Fullscreen (`1920 × 1080` @ 125% DPI = `1536 × 864` CSS) | `1536 × 864` px | `0.800` | `432 × 35` px | `6.4 × 6.4` px | Crisp full-screen HUD; verify in Stage C |
| Narrow / Tablet-Mobile (`<= 768px`) | `~390 × 360` px | `~0.260` | `~140 × 11` px | `~2.1 × 2.1` px | No horizontal overflow; small HUD acceptable given desktop-only disclosure |

- **Canvas Backing-Buffer vs. URP Render Scale Note:** `Mobile_RPAsset.asset` (`Render Scale = 1.0`, `MSAA = 2x`, `Additional Light Shadows = On` [`1024` Atlas], `Soft Shadows = Medium`) remains untouched. Responsive sizing does not prove identical FPS or internal render-target dimensions across arbitrary monitor sizes; rendering smoothness and HUD clarity require Stage C visual verification.

### 3.5. Unity WebAssembly Runtime & Iframe Lifecycle During Portal Route Transitions

```mermaid
sequenceDiagram
    actor User
    participant Portal as Portal Router (js/router.js)
    participant Iframe as Module 3 Shell (index.html)
    participant Loader as Unity Loader (.loader.js)
    participant Runtime as Unity WebGL 2.0 / WASM

    User->>Portal: Navigate to #/module3
    Portal->>Portal: Update sidebar, breadcrumb, violet badge 03, tags
    Portal->>Iframe: Set #module-iframe src="./modules/module3-webgame/index.html"
    Portal->>Portal: Show #module-frame-loading + focus mainEl (parent)
    par Portal document readiness
        Iframe-->>Portal: iframe "load" event
        Portal->>Portal: verifyLoadedDocument() -> Hide #module-frame-loading
    and Unity runtime initialization
        Iframe->>Loader: Inject Build/module3-webgame.loader.js
        alt Loader fails (script.onerror)
            Iframe->>User: Show #unity-error-container + Retry Initialization
        else Loader succeeds
            Iframe->>Runtime: createUnityInstance(canvas, config, updateProgress)
            loop Unity progress callbacks (0.0 .. 1.0)
                Runtime-->>Iframe: onProgress(progress)
                Iframe->>User: Update progress bar & percentage
            end
            alt Sync throw or Promise rejection
                Runtime-->>Iframe: Error / reject(err)
                Iframe->>User: Show wrapped/scrollable error + Retry
            else Promise resolves
                Runtime-->>Iframe: resolve(unityInstance)
                Iframe->>User: Hide overlay, enable Fullscreen, status "WebGL 2.0 Ready"
            end
        end
    end
    User->>Iframe: Click #unity-canvas (transfers focus + requests Pointer Lock)
    Iframe->>Runtime: Focus iframe canvas + MouseLook locks cursor
    Runtime-->>Iframe: document "pointerlockchange" (passive UI badge updates)
    User->>Portal: Navigate away
    alt To Overview (#/), #/docs, #/about
        Portal->>Portal: Hide #module-view (retains iframe; mainEl.focus blurs iframe)
        Iframe->>Runtime: Browser exits Pointer Lock + OnApplicationFocus(false) cleanup
    else To #/module2, #/module1, #/module4, or Reload
        Portal->>Iframe: Replace #module-iframe src (unloads Module 3 document)
        alt Non-persisted pagehide (persisted === false)
            Iframe->>Iframe: Defensive exitPointerLock() if locked
            Iframe->>Runtime: Cooperative Quit().catch(() => {}) (best-effort)
        else BFCache persisted pagehide (persisted === true)
            Iframe->>Iframe: Retain runtime; pageshow syncs UI on restore
        end
    end
```

- **Four Lifecycle Pathways & Honest Limitations:**
  1. **Hide/Return (`#/module3` ↔ `#/`):** `#module-view` sets `hidden = true`, retaining the iframe so returning to `#/module3` is instant without re-decompressing `45.88 MB`. *Limitation:* Retains Wasm linear heap (`32–2048 MB` range) and WebGL context while hidden.
  2. **Module Replacement (`#/module3` ↔ `#/module2` or `#/module1`):** The shared `#module-iframe` displays only one active module document at a time. Navigating away unloads the outgoing module document (triggering non-persisted `pagehide`, setting `isDisposing = true`, defensively exiting any active Pointer Lock, and invoking best-effort cooperative `Quit().catch(() => {})`), while teardown and resource reclamation remain best-effort and are not guaranteed by browsers to complete immediately during unload.
  3. **Late Resolution Guard:** If the user switches away while `createUnityInstance()` is mid-flight, `isDisposing` triggers immediate `unityInstance.Quit().catch(() => {})` on resolution.
  4. **BFCache Restoration (`pagehide`/`pageshow` with `event.persisted === true`):** Relevant mainly to standalone tab Back/Forward navigation; avoids destroying a BFCache-preserved runtime and resynchronizes UI state on `pageshow`.

### 3.6. Module 2 Lessons vs. Module 3-Specific Differences

| Integration Dimension | Module 2 Verified Pattern (Task 4.7) | Module 3 Integration Strategy (Task 5.8) | Reason for Reuse vs. Adaptation |
|---|---|---|---|
| **Portal Routing & Iframe** | Single shared `#module-iframe` via `js/router.js`; update route `tags` & `summary` only. | **Reuse directly.** Update `ROUTES["/module3"].tags` to `["Unity", "C#", "WebGL 2.0", "WebAssembly"]` and refine `summary`. | Preserves strict architectural isolation and avoids duplicate routing or `postMessage` coupling. |
| **Iframe Min-Height (`css/main.css`)** | `[data-module="02"]` scoped `620px` desktop / `480px` mobile (`<= 767px`). | **Mirror with `[data-module="03"]`-scoped rules** (`620px` desktop / `480px` mobile). | Prevents nested vertical scrolling on desktop without affecting Module 1, 2, or 4. |
| **3-Band Responsive Player Shell** | `.viewer-toolbar` + `#unity-container`/`#unity-fullscreen-container`/`#unity-canvas` + `.viewer-footer`. | **Reuse structure**, styled with Module 3 **Violet (`#9A8CFF`)** accent, Focus Cyan (`#5EE1F0`) focus rings, `#0D1626` stage, and **no `backdrop-filter` blur**. | Matches `DESIGN.md` tokens (Module 3 hue `#9A8CFF`, No-Glow / No-Blur guidance) while keeping familiar instrument layout. |
| **Input Model & Focus** | Mouse-only (orbit drag + scroll + uGUI buttons); `tabindex="0"` on canvas. | **Adapt for First-Person Keyboard + Pointer Lock:** `tabindex="0"`, `pointerdown` `canvas.focus({ preventScroll: true })`, passive `pointerlockchange` / `pointerlockerror` listeners, concise FPS control hints. | Module 3 requires iframe keyboard focus (`WASD`, `E`, `R`, `Q`) and Pointer Lock (`Click` / `Esc`), unlike Module 2. |
| **Loading, Error & Teardown** | `script.onerror`, `try/catch`, real `0–100%` progress, wrapped/scrollable error + `Retry`, `textContent` banner, BFCache-aware `pagehide`/`pageshow` `Quit()`. | **Reuse completely**, plus defensive `document.exitPointerLock()` on non-persisted `pagehide` and passive `pointerlockerror` warning banner. | Proven robust in Module 2 (21/21 Chrome + 10/10 Edge); adds Pointer Lock safety for Module 3. |
| **Asset Attribution Footer** | Mandatory **CC BY 4.0** attribution (`Yolala3D \| Y3D`) + trademark notice + mouse-only disclosure. | Voluntary **CC0 1.0** academic credit (`Office low poly pack` by Victor MEUNIER / `MrEliptik`), Blender/URP prep note, and desktop keyboard + Pointer Lock disclosure. | Reflects verified `docs/research/module3/asset-attribution.md` provenance accurately. |
| **CI Artifact Validation (`deploy-pages.yml`)** | Validates all 7 required Module 2 files (`index.html`, `style.css`, `favicon.ico`, 4 `Build/*`). | **Add Module 3's 6 missing runtime files** to `required_files`. | Ensures GitHub Actions CI catches missing/renamed Module 3 Web build files before Pages deployment. |
| **Unity Rebuild Required?** | **No** (4/4 `Build/` SHA-256 preserved). | **No** (4/4 `Build/` SHA-256 preserved against `c2e1e96`). | All integration work lives in HTML/CSS/JS shell, portal metadata/CSS, and CI validation (justification in Section 4.5). |

---

## 4. Proposed Integration Design (`#/module3`)

### 4.1. Module 3 Web Player Shell (`modules/module3-webgame/index.html` & `TemplateData/style.css`)

1. **Compact Instrument Toolbar (`.viewer-toolbar`):**
   - **Left:**
     - `#viewer-status-pill` (`data-state="loading" | "ready" | "error"`, `role="status"`, `aria-live="polite"`) — preserves the exact `data-state` contract used by Module 2 (`Loading Unity WebGL…` → `Initializing Unity…` → `WebGL 2.0 Ready` / `Initialization Failed`).
     - Passive `#pointer-lock-pill` (`data-locked="false" | "true"`, hidden until Unity is ready) — strictly **read-only** observer of `document.pointerLockElement === canvas` (`Mouse: Unlocked` / `Mouse: Locked`), never calling `requestPointerLock()` itself so it never fights `MouseLook.cs`.
     - `.interaction-hint`: `Click viewport: Lock · WASD: Move · E: Select / Place · R: Rotate · Q: Cancel · Esc: Unlock`.
   - **Right:**
     - `#unity-fullscreen-button` (disabled until Unity resolves and `document.fullscreenEnabled || document.webkitFullscreenEnabled` is truthy), triggering `activeUnityInstance.SetFullscreen(1)`.
2. **Responsive 3D Stage (`#unity-container` → `#unity-fullscreen-container` → `#unity-canvas`):**
   - `flex: 1 1 auto`, `min-height: 420px` desktop (`360px` at `<= 768px`), dark navy stage background (`#0D1626`) avoiding any white flash before the first rendered frame.
   - `<canvas id="unity-canvas" tabindex="0" aria-label="Interactive 3D workspace room WebGL game canvas">` fills `100% × 100%` with no fixed `960 × 600` CSS override; `matchWebGLToCanvasSize` and `devicePixelRatio` remain at Unity defaults.
   - `canvas.addEventListener("pointerdown", () => { canvas.focus({ preventScroll: true }); })` (no `preventDefault()`, passive focus assurance).
   - Overlays:
     - `#unity-loading-container` (solid translucent `rgba(13, 22, 38, 0.94)`, zero `backdrop-filter`, violet `#9A8CFF` progress fill, real `0–100%` Unity progress, hides **only** on Promise resolve).
     - `#unity-error-container` (`role="alert"`, `overflow-wrap: anywhere`, `max-height: 160px; overflow-y: auto` so long URLs/messages never clip `#unity-retry-button`).
     - `#unity-warning` (safe `textContent` rendering; surfaces Unity warnings and any passive `pointerlockerror` advisory without swallowing Console logs).
3. **Compact Attribution & Compatibility Footer (`.viewer-footer`):**
   - Voluntary CC0 1.0 academic credit for **Office low poly pack** by **Victor MEUNIER (`MrEliptik`)** with links to itch.io and CC0 1.0 (`target="_blank" rel="noopener noreferrer"`), brief note on Blender FBX/URP preparation and original room/interaction system, plus explicit desktop keyboard + mouse Pointer Lock compatibility disclosure (touch/mobile controls not implemented).
4. **Defensive Teardown & BFCache Safety:**
   - `pagehide`: if `event.persisted`, retain runtime; otherwise set `isDisposing = true`, defensively call `document.exitPointerLock()` if locked, disable fullscreen button, and run cooperative `activeUnityInstance.Quit().catch(() => {})`.
   - `pageshow`: if `event.persisted`, clear `isDisposing` and resynchronize status pill, pointer-lock pill, overlays, and fullscreen button.

### 4.2. Portal & CI Changes (Minimal, Context-Isolated)

- **`js/router.js` (`ROUTES["/module3"]`, lines 47–55):**
  - Update `tags` to `["Unity", "C#", "WebGL 2.0", "WebAssembly"]`.
  - Refine `summary` to: `"Explore an interactive single-room 3D workspace with first-person WASD movement, mouse-look controls, and raycast object placement."`
- **`css/main.css` (parallel to Module 2 rules at lines 1131–1134 and 1928–1931):**
  - Add `.module-view[data-module="03"] .module-frame-shell, .module-view[data-module="03"] .module-iframe { min-height: 620px; }` (desktop) and `min-height: 480px;` (`@media (max-width: 767px)`).
- **`.github/workflows/deploy-pages.yml` (`required_files`, after line 104):**
  - Add Module 3's 6 runtime files (`TemplateData/style.css`, `TemplateData/favicon.ico`, and the 4 `Build/module3-webgame.*` files).

### 4.3. Potential Keyboard Input & Pointer Lock Risks (Tracked for Stage C)

| Risk ID | Risk Description | Likelihood / Impact | Proposed Mitigation (No Unity Rebuild) | Stage C Verification Gate |
|---|---|---|---|---|
| **RK-5.8-01** | **Initial Focus Mismatch:** `js/router.js:602` focuses `mainEl` on route change, so WASD does not move the player until the user clicks inside `#module-iframe`. | High (Expected by design) / Low | Clear toolbar hint + in-game `"Click to lock cursor"` prompt + `canvas.focus({ preventScroll: true })` on `pointerdown`. | Confirm clicking canvas establishes focus and enables WASD + E/R/Q cleanly. |
| **RK-5.8-02** | **1-Click vs. 2-Click Pointer Lock Inside Iframe:** First click on an unfocused iframe might focus first and require a second click to lock Pointer Lock. | Medium / Medium | Preserve `MouseLook.cs` (which defers `Cursor.visible = false` until locked, preventing invisible unlocked cursor); avoid interfering with pointer events (`no preventDefault()`). | Test and record exact observed click count from fresh `#/module3` load and after clicking sidebar/toolbar. |
| **RK-5.8-03** | **Fullscreen + Pointer Lock `Escape` Interaction:** Pressing `Escape` while in both Fullscreen and Pointer Lock may exit one or both modes depending on browser policy. | Medium / Low–Medium | Keep Fullscreen button and canvas lock as separate user clicks; passively update `#pointer-lock-pill` on `pointerlockchange`. | Test Fullscreen -> Lock -> `Escape` -> re-lock / exit Fullscreen and verify clean visual/HUD recovery. |
| **RK-5.8-04** | **Keyboard Accessibility & Input Capture (`WebGLInput.captureAllKeyboardInput = true`):** Once focused inside `#module-iframe`, Unity captures iframe keyboard events, which could interfere with `Tab` navigation or `Enter`/`Space` activation of the shell's HTML `Fullscreen` button (or risk a focus trap). | Medium / Medium | Native `<button type="button">` controls with Focus Cyan (`#5EE1F0`) `:focus-visible` outlines, canvas `pointerdown` focus scoped strictly to `#unity-canvas` (never stealing focus from toolbar clicks), and `#unity-retry-button` active only before Unity starts. **Do not silently accept any keyboard accessibility regression**—if Stage C detects a keyboard focus trap or broken `Enter`/`Space` activation, report it and evaluate the smallest necessary fix. | Explicitly test `Tab` navigation, `Enter`/`Space` on `Fullscreen` and `Retry Initialization`, and focus recovery to the parent portal in Stage C. |
| **RK-5.8-05** | **Unity-to-Unity Route Switch (`#/module3` ↔ `#/module2`):** Switching rapidly or repeatedly between two Unity WebGL builds could expose stale iframe load callbacks or sluggish WebGL context teardown. | Low–Medium / Medium | Reuse `js/router.js` request cancellation + Module 3 `pagehide` cooperative `Quit()` + defensive `exitPointerLock()`. | Execute `#/module3` -> `#/module2` -> `#/module3` and rapid switch checks in Stage C; confirm zero stuck overlays or console errors. |
| **RK-5.8-06** | **Embedded HUD Legibility (`PromptPanel` & `Crosshair`):** At embedded `620px` height (`~520px` stage), `Scale With Screen Size (1920 × 1080, Match = 0.5)` renders `LegacyRuntime.ttf` around `~11.3` CSS px. | Low–Medium / Low | Provide `min-height: 620px` desktop iframe + clean `Fullscreen` button for full-resolution play; do not stretch canvas CSS aspect ratio. | Visually inspect crosshair centering and `PromptPanel` text legibility in expanded sidebar, collapsed sidebar, and fullscreen views. |

### 4.4. Complete Affected Files Inventory (Planned Stage B Scope)

| File Path | Action | Scope / Justification |
|---|---|---|
| `modules/module3-webgame/index.html` | **Modify** | Replace Default `960 × 600` template with responsive dark-navy player shell, honest loading/error/retry UI, passive Pointer Lock indicator, focus helper, CC0 footer, and BFCache-aware `pagehide`/`pageshow` teardown. |
| `modules/module3-webgame/TemplateData/style.css` | **Modify** | Replace 18-line Default stylesheet with responsive `DESIGN.md`-aligned dark scientific stylesheet using Module 3 violet `#9A8CFF` accent and `#5EE1F0` focus rings. |
| `js/router.js` | **Modify** | Update `ROUTES["/module3"].tags` (`["Unity", "C#", "WebGL 2.0", "WebAssembly"]`) and `summary` only (lines 47–55). |
| `css/main.css` | **Modify** | Add `[data-module="03"]`-scoped `min-height: 620px` (desktop) and `480px` (`<= 767px`) rules mirroring `[data-module="02"]`. |
| `.github/workflows/deploy-pages.yml` | **Modify** | Add Module 3's 6 runtime files (`TemplateData/style.css`, `TemplateData/favicon.ico`, 4 `Build/module3-webgame.*`) to `required_files`. |
| `docs/research/module3/task5.8-web-portal-integration.md` | **Create (Stage A) / Update (Stages B–C)** | Research analysis, implementation walkthrough, SHA-256 verification, browser test results, and knowledge check. |
| `TASKS.md` | **Modify** | Updated Task 5.8 to `[/]` in Stage A; update to `[x]` only after Stage C acceptance passes. |

**Explicitly Untouched Files (Strict Preservation Guarantee):**
- `index.html`, `js/sidebar.js`, `css/fonts.css`
- All 4 compiled binaries in `modules/module3-webgame/Build/` (4/4 SHA-256 parity against `c2e1e96`)
- All 11 `TemplateData/` icons/favicon in `modules/module3-webgame/TemplateData/`
- Entire `unity-projects/module3-game/` source project (all C# scripts, `Module3Scene.unity`, prefabs, materials, `Mobile_RPAsset.asset`, `PC_RPAsset.asset`, `Module3-Web.asset`, `ProjectSettings/`)
- Sibling modules: `modules/module1-webgl/`, `modules/module2-graphical-application/`, `modules/module4-webar/`

### 4.5. Justification: Why No Unity Rebuild Is Necessary

A Unity rebuild is **not necessary** for Task 5.8 for four concrete reasons:

1. **Accepted Runtime Baseline Already Web-Ready:** Commit `c2e1e96` passed 6/6 Task 5.7 acceptance criteria with Gzip + Decompression Fallback (`.unityweb`), `WebGLInput.stickyCursorLock = false`, `OnApplicationFocus(false)` cleanup, `Mobile_RPAsset` Option 1 lighting/shadows, and `Scale With Screen Size` HUD with center-anchored crosshair.
2. **All Task 5.8 Changes Are Host-Shell, Portal & CI Concerns:** Responsive canvas sizing (`matchWebGLToCanvasSize` is already `true` by default), dark-navy player chrome, `script.onerror` / Retry UI, passive `pointerlockchange` observation, `pagehide`/`pageshow` cooperative `Quit()`, route metadata, iframe height, and CI file checks reside entirely in HTML, CSS, JavaScript, and GitHub Actions YAML—outside `.wasm`/`.data`/`.framework.js`.
3. **Preserves Byte-for-Byte Integrity:** Avoiding a rebuild preserves all 4 `Build/` binaries byte-identical to `c2e1e96` (verifiable via SHA-256) and eliminates unnecessary ~8-minute recompilation risk.
4. **Explicit Escalation Gate:** A Unity rebuild will **only** be proposed (with prior review and approval) if Stage C runtime testing reveals an actual defect inside the compiled C#/Unity runtime that cannot be resolved at the HTML/CSS/JS shell layer.
5. **Future Export Preservation Note:** As in Module 2, because `index.html` and `TemplateData/style.css` are refined post-export while `ProjectSettings` keeps `webGLTemplate: APPLICATION:Default`, any future Unity re-export into `modules/module3-webgame/` must back up and reapply these two shell files (or migrate them into a source-level `Assets/WebGLTemplates/` template in a separately approved task).

---

## 5. Stage B Implementation, Code Walkthrough & Static Verification Results

### 5.0. Stage A Review Refinements Incorporated

Independent review of Stage A returned **PASS with refinements**. All four required refinements were incorporated into Stage B implementation and the expanded Stage C verification plan:

1. **Keyboard Accessibility & Input Capture:** Added explicit `:focus-visible` (`#5EE1F0`) treatment on `.viewer-btn`, `.viewer-footer a`, and `#unity-canvas` (`outline-offset: -2px`), scoped `canvas.focus({ preventScroll: true })` strictly to canvas `pointerdown` events (preserving toolbar/footer focus), and extended Stage C to test `Tab` traversal, `Enter`/`Space` activation of `Fullscreen` and `Retry Initialization`, and focus recovery to the parent portal without silently accepting a keyboard focus trap or accessibility regression.
2. **Unlocked WASD Behavior Reconciliation:** Preserved `PlayerMovement.cs` untouched (no Unity rebuild) and split Stage C verification into two separate observations: (a) WASD while unlocked (`Escape`) with iframe focus retained vs. (b) WASD after focus returns to the parent portal—explicitly reconciling the result with earlier Task 5.7 `MV-06` test expectations.
3. **Lifecycle & Retry Safety:** Treated `pagehide` `Quit()` strictly as best-effort cleanup (not guaranteed memory reclamation); added `isLoadingScript`, `isInitializing`, `isDisposing`, and `isRetrying` guards plus single-use `retryButton.disabled = true` reload handling so loader errors, synchronous exceptions, Promise rejections, late resolutions, or repeated clicks cannot spawn concurrent or duplicate Unity instances; extended Stage C to verify hide/return and rapid switches including held-object cleanup and absence of stale keyboard movement.
4. **Responsive Layout Integrity:** Configured `.viewer-shell` with `min-height: 100%` (without capping total height at `100%`) and `min-width: 0` / `overflow-wrap: break-word` across flex children so `620px` desktop and `480px` narrow (`<= 767px`) iframe heights keep toolbar controls, 3D stage, and CC0 footer accessible without clipping or unintended horizontal overflow, while preserving desktop-first controls (no touch controls).

---

### 5.1. Stage B — Code Walkthrough of Implemented Changes *(Completed)*

#### A. Portal Route Metadata — `js/router.js` (Lines 47–55, `654` lines total)
- Updated `ROUTES["/module3"].summary` to explicitly describe first-person WASD movement, mouse-look controls, and raycast object placement.
- Updated `ROUTES["/module3"].tags` from `["Unity", "C#", "Unity Web build"]` to `["Unity", "C#", "WebGL 2.0", "WebAssembly"]` (matching Module 2 at lines 38–46).
- All routing, request cancellation, `verifyLoadedDocument()`, timeout, and iframe lifecycle logic in `js/router.js` remains completely unchanged.

#### B. Module 3-Scoped Iframe Heights — `css/main.css` (Lines 1141–1147 & 1941–1944, `2,006` lines total)
- Desktop (`lines 1144–1147`): Added `.module-view[data-module="03"] .module-frame-shell, .module-view[data-module="03"] .module-iframe { min-height: 620px; }` directly beneath Module 3's violet `--module-accent` block.
- Narrow viewports (`@media (max-width: 767px)`, `lines 1941–1944`): Added `.module-view[data-module="03"] .module-frame-shell, .module-view[data-module="03"] .module-iframe { min-height: 480px; }`.
- Zero edits to Module 1, Module 2, or Module 4 CSS selectors.

#### C. Module 3 Responsive Web Player Shell — `modules/module3-webgame/index.html` (`702` lines, `25,600` B)
- **Lines 1–12:** Document metadata and strictly relative resources (`TemplateData/favicon.ico`, `../../css/fonts.css`, `TemplateData/style.css`).
- **Lines 15–98 (`.viewer-toolbar`):** Displays `#viewer-status-pill` (`data-state="loading" | "ready" | "error"`), passive `#pointer-lock-pill` (`hidden` until Unity resolves), concise first-person interaction hint (`Click viewport: Lock · WASD: Move · E: Select / Place · R: Rotate · Q: Cancel · Esc: Unlock`), and accessible `#unity-fullscreen-button` (disabled until ready).
- **Lines 101–176 (`#unity-container` → `#unity-fullscreen-container` → `#unity-canvas`):**
  - `<canvas id="unity-canvas" tabindex="0" aria-label="Interactive 3D study room WebGL game canvas">` fills 100% of the stage with default `matchWebGLToCanvasSize` (`true`) and native `devicePixelRatio`.
  - `#unity-loading-container` (real `0–100%` progress bar, hides only on `createUnityInstance()` Promise resolve), `#unity-error-container` (with `#unity-retry-button`), and `#unity-warning` (`aria-live="polite"`).
- **Lines 179–211 (`.viewer-footer`):** Voluntary **CC0 1.0** academic credit for *Office low poly pack* by **Victor MEUNIER (`MrEliptik`)** with itch.io & CC0 1.0 links, Blender FBX/URP preparation note, and desktop keyboard + Pointer Lock compatibility disclosure (no touch controls).
- **Lines 214–700 (Runtime Controller IIFE):**
  - `buildUrl` / `loaderUrl` / `config` & lifecycle guards (`lines 249–277`): Preserves exact Task 5.7 relative `Build/module3-webgame.*` paths, `fullscreenElementID: "unity-fullscreen-container"`, and explicit state flags (`activeUnityInstance`, `isLoadingScript`, `isInitializing`, `isDisposing`, `isRetrying`, `hasInitFailed`, `lastFatalErrorMessage`).
  - `setStatus(state, label)` (`lines 285–292`): Updates `#viewer-status-pill` state/label.
  - `syncPointerLockIndicator()` (`lines 300–324`): Strictly passive read-only observer of `document.pointerLockElement === canvas`; never calls `requestPointerLock()`.
  - `releasePointerLockSafely()` (`lines 330–345`): Defensive `document.exitPointerLock()` invoked only during non-persisted `pagehide` teardown.
  - `updateProgress(progress)` (`lines 353–369`): Clamps `0.0–1.0` Unity progress and updates bar/ARIA/text without hiding the overlay early.
  - `showFatalError(message)` (`lines 377–397`): Sets `hasInitFailed = true` and `lastFatalErrorMessage`, transitions UI cleanly to `#unity-error-container`, enables `#unity-retry-button`, disables fullscreen, and hides `#pointer-lock-pill`.
  - `unityShowBanner(msg, type)` (`lines 405–427`): Renders Unity warnings/errors via `textContent` (never `innerHTML`) without suppressing Console output.
  - `syncFullscreenButton()` (`lines 433–451`): Enables `#unity-fullscreen-button` only when `activeUnityInstance` is active, not disposing, and Fullscreen API is supported.
  - `startUnityRuntime()` (`lines 458–535`): Guards against failed-document re-entry and concurrent/duplicate instantiation (`hasInitFailed || isInitializing || activeUnityInstance || isDisposing || isRetrying`), catches synchronous `createUnityInstance()` throws via `try/catch`, handles Promise rejection, and immediately calls best-effort `unityInstance.Quit().catch(() => {})` on late resolution during disposal/retry.
  - `loadUnityScript()` (`lines 541–577`): Guards against failed-document re-entry and duplicate `<script>` injection (`hasInitFailed || isLoadingScript || ...`), removes failed `<script>` tags on `script.onerror`, and surfaces `#unity-error-container`.
  - Event wiring (`lines 583–698`): Scoped `canvas` `pointerdown` focus helper (`focus({ preventScroll: true })`, no `preventDefault()`); passive `pointerlockchange` & `pointerlockerror` listeners; `fullscreenButton` click handler; single-use guarded `retryButton` reload (`isRetrying = true; retryButton.disabled = true; window.location.reload()`); BFCache-aware `pagehide` (`lines 636–652`, defensive `exitPointerLock()` + best-effort `Quit()`) and `pageshow` (`lines 659–696`, explicitly preserving `#unity-error-container` and `Retry Initialization` when `hasInitFailed === true` without re-initializing Unity, while preserving healthy `activeUnityInstance` and in-flight guards).

#### C.1. Stage B Re-Review Correction (P3 — BFCache Restoration After Failed Initialization)
- **Root Cause Identified:** In the initial Stage B draft, a persisted `pageshow` event checked `else if (!isInitializing && !isLoadingScript)` and called `loadUnityScript()`. After a failed initialization (`script.onerror`, sync throw, or rejected `createUnityInstance()` Promise), `activeUnityInstance` was `null` and both in-flight flags were `false`, causing BFCache restoration to re-invoke `createUnityInstance()` inside the same failed document instead of preserving the error UI and explicit `window.location.reload()` retry path.
- **Minimal Correction Applied (`modules/module3-webgame/index.html`):** Added `hasInitFailed` and `lastFatalErrorMessage` (`lines 276–277`), set them inside `showFatalError()` (`lines 378–379`), blocked re-entry in both `startUnityRuntime()` (`line 460`) and `loadUnityScript()` (`line 543`), and added an explicit `if (hasInitFailed)` branch in the persisted `pageshow` handler (`lines 665–680`) that retains the error overlay, error text, `error` status pill, and enabled `Retry Initialization` button without re-invoking Unity.

#### D. Module 3 Responsive Stylesheet — `modules/module3-webgame/TemplateData/style.css` (`401` lines, `8,644` B)
- `:root` (`lines 17–38`): `DESIGN.md` dark navy palette, Module 3 violet (`--module-accent: #9a8cff`), Focus Cyan (`--focus-ring: #5ee1f0`), and self-hosted `IBM Plex Sans` / `IBM Plex Mono`.
- `.viewer-shell` (`lines 65–71`): Flex column with `min-height: 100%` (avoiding height-capped clipping on narrow viewports) and responsive wrapping `.viewer-toolbar` (`lines 74–191`) with `.lock-pill` states (`lines 95–145`).
- `#unity-container` / `#unity-fullscreen-container` / `#unity-canvas` (`lines 194–234`): `min-height: 420px` desktop (`360px` at `<= 768px`, `lines 388–401`), `#unity-canvas:focus-visible` (`outline: 2px solid var(--focus-ring); outline-offset: -2px`), and `:fullscreen` rules (`lines 229–234`).
- `.viewer-overlay` / `.overlay-card` / `#unity-warning` (`lines 237–353`): Solid translucent `rgba(13, 22, 38, 0.94)` with **zero `backdrop-filter` blur**, `overflow-wrap: anywhere`, and scrollable `max-height: 160px` error text so `#unity-retry-button` is never clipped.
- `.viewer-footer` (`lines 356–385`): Compact CC0 credit & input compatibility strip with high-contrast violet links and Focus Cyan `:focus-visible` outlines.

#### E. GitHub Pages CI Validation — `.github/workflows/deploy-pages.yml` (Lines 104–110, `159` lines total)
- Added Module 3's 6 runtime files (`TemplateData/style.css`, `TemplateData/favicon.ico`, and the 4 `Build/module3-webgame.*` files) to `required_files` alongside `modules/module3-webgame/index.html`.
- Staging allowlist (`cp -a modules`), `excluded_paths`, and all Module 1/2/4 entries remain untouched.

---

### 5.2. Stage B — Actual Automated Static & Mocked-Runtime Verification Results (Agent-Executed `2026-12-23`)

#### A. Static Integrity & Scope Audits

| # | Static Audit Check | Actual Observed Result | Verdict |
|---:|---|---|---|
| **1** | **4/4 `Build/` SHA-256 Parity vs. `c2e1e96`** | `module3-webgame.data.unityweb` (`4,297,417` B), `module3-webgame.framework.js.unityweb` (`74,512` B), `module3-webgame.loader.js` (`48,772` B), `module3-webgame.wasm.unityweb` (`9,904,248` B): **`4/4` SHA-256 MATCH**; `git diff c2e1e96 -- modules/module3-webgame/Build` is empty (`True`). | **PASS** |
| **2** | **Module 3 Distribution Size Delta** | `17` files totaling **`14,371,641` B** (`14.3716 MB` / `13.7059 MiB`). Net delta vs. Task 5.7 (`14,345,508` B) is **`+26,133` B** (`+25.52 KiB`, `+0.182%`), exclusively from refined `index.html` (`25,600` B, `702` lines) and `TemplateData/style.css` (`8,644` B, `401` lines). | **PASS** |
| **3** | **Relative Paths & Forbidden Patterns** | `7/7` local relative references in `modules/module3-webgame/index.html` (`TemplateData/favicon.ico`, `../../css/fonts.css`, `TemplateData/style.css`, 4 `Build/module3-webgame.*` files) exist on disk. **`0`** matches for root-absolute URLs (`href="/`, `src="/`, `url(/`), `file://`, `localhost`, `127.0.0.1`, `innerHTML`, or `alert(`. | **PASS** |
| **4** | **JavaScript Syntax Validation (`node --check`)** | `js/router.js`: `exit=0`. Extracted inline `<script>` from `modules/module3-webgame/index.html` (post-P3 fix): `exit=0`. | **PASS** |
| **5** | **CI Workflow `required_files` Parity** | `40` entries in `.github/workflows/deploy-pages.yml` `required_files`: **`39/39` repository files exist on disk** (`1` expected CI-generated file: `.nojekyll`, created via `touch "${STAGE_DIR}/.nojekyll"` at line 62). | **PASS** |
| **6** | **Git Scope & Context Isolation** | `git status --short` shows only the 5 approved implementation files (`js/router.js`, `css/main.css`, `.github/workflows/deploy-pages.yml`, `modules/module3-webgame/index.html`, `modules/module3-webgame/TemplateData/style.css`), `TASKS.md` (Task 5.8 `[/]`), and this research doc. **`0`** edits to `index.html`, `js/sidebar.js`, `Build/`, `unity-projects/`, or Modules 1/2/4. | **PASS** |

#### B. Mocked JavaScript Runtime Lifecycle Verification (`node` VM Harness on Extracted `index.html` Script)

Executed against the real inline `<script>` extracted from `modules/module3-webgame/index.html` inside an isolated Node.js `vm` mocked-DOM harness (kept outside the Git repository in scratch storage — zero repository test artifacts added):

| # | Mocked Lifecycle Scenario | Assertions Verified | Verdict |
|---:|---|---|---|
| **1** | **Loader failure followed by Retry** | `script.onerror` removes failed `<script>`, shows `#unity-error-container`, hides loading overlay, sets status `"error"`, enables `#unity-retry-button`; clicking Retry invokes `window.location.reload()` once and disables button. | **PASS** |
| **2** | **Synchronous initialization exception** | Synchronous `throw` inside `createUnityInstance()` is caught, transitions to `#unity-error-container` with exact message, hides loading overlay, sets status `"error"`. | **PASS** |
| **3** | **Initialization Promise rejection** | Rejected `createUnityInstance()` Promise transitions to `#unity-error-container` with rejection message, hides loading overlay, sets status `"error"`. | **PASS** |
| **4** | **Failed initialization + persisted `pagehide`/`pageshow`** | Verified across **all 3 failure modes** (Promise rejection, loader `onerror`, and synchronous throw): persisted `pagehide` → persisted `pageshow` makes **`0` additional `createUnityInstance()` calls** and injects **`0` additional loader scripts**, retaining `#unity-error-container`, `"error"` status, disabled fullscreen, hidden lock pill, and enabled `Retry Initialization`. | **PASS** |
| **5** | **Successful initialization + persisted `pagehide`/`pageshow`** | Healthy `activeUnityInstance` is preserved (`Quit()` called `0` times, `createUnityInstance()` called `1` time), UI stays `"ready"` with fullscreen & lock pill active and `SetFullscreen(1)` functional; also verified in-flight initialization is not duplicated on persisted `pageshow`. | **PASS** |
| **6** | **Repeated Retry clicks** | 3 consecutive clicks on `#unity-retry-button` trigger `window.location.reload()` **strictly `1` time** (`retryButton.disabled === true`). | **PASS** |
| **7** | **Non-persisted `pagehide` (`persisted === false`)** | Defensively invokes `document.exitPointerLock()` (`1` call when locked), invokes best-effort `Quit()` (`1` call), disables fullscreen & hides lock pill; also verified late Promise resolution after non-persisted `pagehide` immediately invokes `Quit()` (`1` call). | **PASS** |

---

### 5.3. Stage C — Actual Browser Integration Verification Results (Google Chrome, Student-Performed)

Served locally from the repository root over static HTTP (`python -m http.server 8001 --bind 127.0.0.1`) and executed manually by the student in **Google Chrome** across all five test groups (`15/15` tests executed: **`14` PASS**, **`1` ACCEPTED WITH KNOWN LIMITATION**, **`0` Failed**, **`0` Pending**).

Verified URLs:
- Portal Overview: `http://127.0.0.1:8001/`
- Module 3 Integrated: `http://127.0.0.1:8001/#/module3`
- Module 3 Standalone: `http://127.0.0.1:8001/modules/module3-webgame/index.html`
- Regression Routes: `http://127.0.0.1:8001/#/module2` and `http://127.0.0.1:8001/#/module1`

#### Measurable Task 5.8 Acceptance Criteria (`AC-5.8-01` – `AC-5.8-08`)

| ID | Measurable Acceptance Criterion | Verification Owner & Final Verdict |
|---|---|---|
| **AC-5.8-01** | **Artifact & Source Integrity:** All 4 `Build/` files match `c2e1e96` (`4/4` SHA-256); zero edits to `unity-projects/`, `index.html`, `js/sidebar.js`, or Modules 1/2/4. | Agent (Static & SHA-256 Audit) — **PASSED** |
| **AC-5.8-02** | **Relative Paths, JS Syntax & CI Parity:** Zero root-absolute/hardcoded URLs; `node --check` passes; `39/39` tracked `required_files` in `deploy-pages.yml` exist (`.nojekyll` CI-generated). | Agent (Static & CI Audit) — **PASSED** |
| **AC-5.8-03** | **Portal Route, Shell & Dual Readiness (`#/module3`):** Direct URL, Overview card, and sidebar open `#/module3` with violet badge `03`, breadcrumb `Overview / Web Games`, tags `Unity`, `C#`, `WebGL 2.0`, `WebAssembly`; loading progress, runtime readiness, Network, and Console verified cleanly. | Student (Chrome, Tests 1–3) — **PASSED** |
| **AC-5.8-04** | **Error, Retry & Keyboard Accessibility:** Loader failure handling and Retry recovery passed (Test 4), and mouse-based Fullscreen activation plus parent portal focus recovery worked cleanly; however, `Tab` navigation and keyboard activation of `Fullscreen` via `Enter`/`Space` remained limited after Unity initialization (Test 5 — accepted limitation within desktop-first pre-thesis scope; see Section 5.4). | Student (Chrome, Tests 4–5) & Agent (7/7 Mocked Runtime) — **PASSED WITH ACCEPTED LIMITATION** |
| **AC-5.8-05** | **Responsive Layout (`620px` Desktop / `480px` Narrow), Fullscreen & HUD Alignment:** Responsive layout across desktop and narrow viewports, fullscreen display, HUD readability, and crosshair alignment verified cleanly without introducing touch controls. | Student (Chrome, Tests 10–11) — **PASSED** |
| **AC-5.8-06** | **Embedded Input, Pointer Lock, Gameplay & Focus Cleanup:** Embedded Pointer Lock, mouse-look, WASD movement, `BoxCollider` boundaries, raycast interaction, focus-loss cleanup, and fullscreen gameplay passed in Google Chrome *(granular initial click count and split unlocked-WASD sub-observations were not separately recorded; `PlayerMovement.cs` remains preserved untouched)*. | Student (Chrome, Tests 6–10) — **PASSED** |
| **AC-5.8-07** | **Iframe Lifecycle, Rapid Switching & Cross-Module Regression:** Hide/return (`#/module3` ↔ `#/`), module switching (`#/module3` ↔ `#/module2` / `#/module1`), rapid navigation, reload behavior, and Module 1 + Module 2 functional regressions all passed *(real browser BFCache restoration was not separately instrumented; BFCache failure/success state transitions were verified via 7/7 mocked JS runtime tests in Stage B)*. | Student (Chrome, Tests 12–15) & Agent (7/7 Mocked Runtime) — **PASSED** |
| **AC-5.8-08** | **Standalone Parity & Attribution Visibility:** `modules/module3-webgame/index.html` operates standalone with visual/functional parity, voluntary CC0 1.0 credit, and desktop input disclosure visible without obstructing the 3D viewport. | Student (Chrome, Test 15) — **PASSED** |

#### Student Manual Browser Verification Results (Stage C — Google Chrome)

| # | Test Category | Recorded Outcome (Google Chrome, Student-Observed) | Final Status |
|---:|---|---|---|
| **1** | **Direct & Portal Navigation (`#/module3`)** | Portal loading and navigation from direct URL, Overview card, and sidebar link verified cleanly. | **PASS** |
| **2** | **Dual Readiness & Real Progress** | Portal document load and Unity runtime readiness verified cleanly (`WebGL 2.0 Ready`). | **PASS** |
| **3** | **DevTools Network & Console Audit** | Network and Console verification passed with no blocking errors or missing required assets. | **PASS** |
| **4** | **Loader Failure Handling & Retry Recovery** | Loader failure UI and `Retry Initialization` recovery verified cleanly. | **PASS** |
| **5** | **Keyboard Accessibility (`Tab`, `Fullscreen`, Parent Focus Recovery)** | Mouse-based fullscreen activation and portal focus recovery worked cleanly. `Tab` navigation and keyboard activation of the embedded HTML `Fullscreen` button via `Enter`/`Space` remained limited after Unity initialization. Accepted within desktop-first pre-thesis scope (Section 5.4). | **ACCEPTED WITH KNOWN LIMITATION** |
| **6** | **Embedded Focus & Pointer Lock** | Embedded Pointer Lock acquisition and mouse-look entry passed *(exact initial 1-click vs. 2-click count was not separately logged)*. | **PASS** |
| **7** | **Core Embedded Gameplay Smoke Check** | Embedded WASD movement, `BoxCollider` boundaries, mouse-look, and `Physics.Raycast()` interaction (`E`/`R`/`Q`) passed. | **PASS** |
| **8** | **Unlocked WASD Behavior After Pointer Lock Release** | Embedded movement and Pointer Lock release flow passed *(separate sub-observations of unlocked WASD while iframe focus remained vs. parent portal focus were not separately logged; `PlayerMovement.cs` remains preserved unmodified)*. | **PASS** |
| **9** | **Focus-Loss Cleanup While Holding** | Focus-loss cleanup and safe interaction reset passed cleanly. | **PASS** |
| **10** | **Fullscreen & Fullscreen Gameplay** | Fullscreen entry, gameplay, and exit recovery passed cleanly. | **PASS** |
| **11** | **Responsive Layout (`620px` Desktop & `480px` Narrow)** | Responsive layout across desktop and narrow widths passed cleanly without introducing touch controls. | **PASS** |
| **12** | **Hide/Return Lifecycle (`#/module3` ↔ `#/`)** | Hide/return route lifecycle passed cleanly. | **PASS** |
| **13** | **Module Switching, Rapid Navigation & Reload** | Module switching (`#/module3` ↔ `#/module2` / `#/module1`), rapid navigation, and reload behavior passed cleanly. | **PASS** |
| **14** | **Module 1 & Module 2 Functional Regression** | Module 1 (WebGL 2.0) and Module 2 (Unity PC viewer) functional regression checks passed cleanly. | **PASS** |
| **15** | **Standalone Parity, Attribution & Back Navigation** | Module 3 standalone parity, voluntary CC0 1.0 credit, and Back navigation passed *(whether Chrome restored from BFCache / `PageTransitionEvent.persisted === true` was not separately logged; BFCache state-machine logic was verified in Stage B via 7/7 mocked JS runtime tests)*. | **PASS** |

> **Evidence Attribution & Non-Fabrication Note:** All **15/15** Stage C checks above are **student-performed manual browser tests in Google Chrome** (`14` PASS, `1` ACCEPTED WITH KNOWN LIMITATION, `0` Failed). They are strictly distinguished from the **agent-executed Stage B automated checks** (static/relative-path audit, `4/4` `Build/` SHA-256 parity, `node --check`, `deploy-pages.yml` validation, and **7/7** Node.js mocked-DOM runtime lifecycle tests). Unrecorded details—including exact initial Pointer Lock click count, granular unlocked-WASD behavior while iframe focus is retained, whether Back navigation triggered real BFCache restoration, browser build numbers, FPS, and memory timings—are intentionally not fabricated.

---

### 5.4. Accepted Limitation & Known Scope Boundaries

1. **Accepted Keyboard Accessibility Limitation on Embedded HTML Controls (Test 5 / `AC-5.8-04`):**
   - **Observed Behavior:** After Unity initializes inside `#module-iframe`, mouse-based activation of `#unity-fullscreen-button` and focus recovery back to the parent Web Portal operate cleanly, whereas `Tab` navigation and keyboard activation (`Enter`/`Space`) of embedded HTML controls (`Fullscreen`) remain limited.
   - **Causal Discipline:** Unity's default WebGL keyboard capture (`WebGLInput.captureAllKeyboardInput = true`) is a **possible contributing factor, not a confirmed root cause** (no targeted runtime event-interception instrumentation was conducted to prove causality).
   - **Scope Decision:** This limitation is **accepted within the current desktop-first pre-thesis prototype scope**. Full keyboard accessibility compliance for the embedded Unity shell is **not** claimed, and Unity is **not** rebuilt or modified to alter `WebGLInput.captureAllKeyboardInput` in Task 5.8.
2. **Evidence Separation (Browser Verification vs. Mocked-Runtime Verification):**
   - BFCache failure-preservation and retry/teardown edge cases (including P3 failed-init `pageshow` non-reinitialization, synchronous throw handling, repeated Retry clicks, and late Promise resolution during disposal) were verified via **agent-executed mocked JavaScript runtime tests (7/7 PASS)** in Stage B rather than instrumented live browser BFCache captures.
   - Live browser execution in Stage C verified end-to-end Google Chrome behavior across all five test groups without fabricating unlogged sub-metrics (such as initial Pointer Lock click count or granular unlocked-WASD retention state).
3. **Single-Browser & Local Static Hosting Scope:**
   - Stage C verified local static HTTP execution (`127.0.0.1:8001`) in **Google Chrome** only. Cross-browser compatibility evaluation (e.g., Microsoft Edge and documented Firefox/Safari status) and deeper gameplay/lifecycle evaluation remain deferred to **Task 5.9**.
   - Live GitHub Pages production HTTPS serving, CDN caching, and response headers remain deferred to **Phase 8**.
4. **Desktop-First Controls & Future Export Preservation:**
   - Module 3 remains desktop-oriented (keyboard + mouse Pointer Lock); touch/mobile controls are intentionally out of scope.
   - Because `modules/module3-webgame/index.html` and `TemplateData/style.css` were refined post-export without changing Unity's `APPLICATION:Default` template, any future Unity re-export into `modules/module3-webgame/` must back up and reapply these two shell files (or migrate them into a source-level `Assets/WebGLTemplates/` template in an approved future task).

### 5.5. Scope Boundary: Task 5.8 vs. Task 5.9 vs. Phase 8

| Scope Dimension | Task 5.8 (*Web Portal Integration*) | Task 5.9 (*Gameplay & Browser Compatibility*) | Phase 8 (*Deployment*) |
|---|---|---|---|
| **Primary Goal** | Integrate `#/module3` cleanly into the portal, align shell/CSS/CI, and verify embedded functional correctness in Chrome. | Evaluate gameplay depth, edge cases, and cross-browser compatibility (e.g., Chrome + Edge; document Firefox/Safari scope status). | Deploy to live GitHub Pages (`main` → Actions) and verify production HTTPS URLs & headers. |
| **Browser Matrix** | Primary desktop browser (**Google Chrome**, local HTTP `127.0.0.1:8001`). | Multi-browser functional evaluation (**Chrome + Edge** minimum; document untested engines transparently). | Live HTTPS deployment verification on supported browsers. |
| **Gameplay Coverage** | Core embedded smoke flow (Pointer Lock, WASD/collision, representative `E`/`R`/`Q` pickup/rotate/place/cancel, `Escape`, focus loss). | Comprehensive gameplay evaluation across all 8 interactable props, multi-surface placements, repeated route-switch stability, and browser-specific Pointer Lock/Fullscreen quirks. | End-to-end production sanity verification across all four modules. |
| **Research Artifact** | `docs/research/module3/task5.8-web-portal-integration.md` | `docs/research/module3/task5.9-gameplay-and-browser-testing.md` (consolidated Phase 5 evaluation) | Final deployment verification notes (Phase 8). |

---

## 6. Suggested Hands-on Student Experiments *(Optional Study Exercises — Not Separately Logged)*

The student may run three safe, read-only DevTools experiments (requiring zero repository edits) to observe iframe integration mechanics directly:

1. **Parent vs. Iframe Focus Inspection:** Navigate to `#/module3` via the sidebar, open DevTools Console on the `top` (portal) context, and run `document.activeElement`. *Expected:* `<main id="main">`, proving why pressing `W/A/S/D` immediately after navigation does not move the player until `#unity-canvas` is clicked. Then click the canvas and re-run `document.activeElement` in `top`. *Expected:* `<iframe id="module-iframe">`, proving browser focus transferred into the nested browsing context.
2. **Backing-Buffer Synchronization Under Sidebar Collapse:** Switch DevTools Console context to `module-iframe`, inspect `const c = document.querySelector('#unity-canvas'); [c.clientWidth, c.clientHeight, c.width, c.height, window.devicePixelRatio]`, then click the portal's sidebar collapse toggle and re-run. *Expected:* Both CSS (`clientWidth`) and WebGL drawing-buffer (`width ≈ clientWidth * devicePixelRatio`) update automatically via Unity's `matchWebGLToCanvasSize`, keeping the room aspect ratio undistorted and the crosshair centered.
3. **Passive `pointerlockchange` Observation Across `Escape` & Sidebar Click:** In the `module-iframe` Console context, inspect `document.pointerLockElement` before clicking (`null`), after clicking the canvas (`<canvas id="unity-canvas">`), and after pressing `Escape` (`null`), comparing against the toolbar's passive lock pill and Unity's `"Click to lock cursor"` prompt. *Expected:* Browser DOM state, shell indicator, and Unity's `Cursor.lockState` (`stickyCursorLock = false`) stay synchronized cleanly.

---

## 7. Conceptual Knowledge Check (Stage A Study Review)

### Questions

1. Why does `#module-iframe` in `index.html` allow HTML5 Pointer Lock for Module 3 **without** adding `pointer-lock` to its `allow="..."` attribute—and what happens if you do add `pointer-lock` to `allow`?
2. Why does pressing `W/A/S/D` immediately after clicking the "Web Games" sidebar link **not** move the player in Module 3, even though `WebGLInput.captureAllKeyboardInput` defaults to `true`?
3. Why does Module 3's center crosshair remain mathematically aligned with `Physics.Raycast()` across expanded-sidebar, collapsed-sidebar, narrow, and fullscreen viewports **without** rebuilding Unity?
4. Why must Task 5.8 update `.github/workflows/deploy-pages.yml` even though `cp -a modules "${STAGE_DIR}/"` already copies `modules/module3-webgame/` recursively?
5. What is the behavioral difference in `js/router.js` between leaving `#/module3` for `#/` (Overview) versus leaving `#/module3` for `#/module2` (Graphical Applications)?

### Answer Key

1. Under W3C Pointer Lock 2.0, Pointer Lock is permitted by default inside **unsandboxed** same-origin iframes (and gated by `sandbox="allow-pointer-lock"` only when the `sandbox` attribute is present). Because `#module-iframe` omits `sandbox`, Pointer Lock is already permitted. Conversely, `pointer-lock` is not a recognized Chromium Permissions-Policy directive, so adding it to `allow="..."` triggers a Console warning (`Unrecognized feature: 'pointer-lock'`).
2. `js/router.js:602` calls `mainEl.focus({ preventScroll: true })` on route transitions, placing keyboard focus in the **parent portal document**. `WebGLInput.captureAllKeyboardInput = true` only captures keyboard events routed to the **iframe's** browsing context; keyboard input will not reach Unity until the user clicks inside `#module-iframe` to transfer browser focus.
3. Because `Crosshair` is anchored strictly at viewport center `(0.5, 0.5)` (`AnchoredPosition = (0, 0)`), `PlayerInteraction` casts `playerCamera.ViewportPointToRay(0.5, 0.5, 0)`, and keeping Unity's default `matchWebGLToCanvasSize: true` without fixed `960 × 600` CSS stretching ensures the WebGL drawing buffer always matches `#unity-canvas`'s live CSS aspect ratio.
4. Recursive copying stages whatever files happen to exist, whereas the `required_files` array in `deploy-pages.yml` is the CI integrity gate that fails the workflow if an expected build binary or template file is accidentally missing, renamed, or excluded before publishing to GitHub Pages.
5. Navigating `#/module3` → `#/` hides `#module-view` (`hidden = true`) while retaining `#module-iframe` and its Unity runtime in memory for instant return (moving focus to `mainEl`, which exits Pointer Lock and triggers `OnApplicationFocus(false)`). Navigating `#/module3` → `#/module2` replaces `#module-iframe`'s `src` so the shared iframe displays only one active module document at a time, unloading Module 3's document (triggering non-persisted `pagehide`, defensive `exitPointerLock()`, and best-effort cooperative `Quit()`), while teardown and resource reclamation remain best-effort and are not guaranteed to complete immediately.

### Essential Concepts to Study Before Task 5.9 (Gameplay & Browser Compatibility)

- **Cross-Browser Pointer Lock & Fullscreen Policies:** Differences in how Chromium (Chrome, Edge), Gecko (Firefox), and WebKit (Safari) handle Pointer Lock transient activation, `Escape` release during Fullscreen, and keyboard focus across iframe boundaries.
- **Browser Engine & Hardware-Acceleration Variability:** Observing rendering behavior, input responsiveness, and lifecycle stability across supported desktop browsers without extrapolating untested engines.

---

## 8. Authoritative Technical References

- **Unity `6000.6` Official Documentation:**
  - *Web templates* (`webgl-templates.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-templates.html
  - *Input in Unity Web* (`webgl-input.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-input.html
  - *WebGLInput Scripting API (`captureAllKeyboardInput`, `stickyCursorLock`)*: https://docs.unity3d.com/6000.6/Documentation/ScriptReference/WebGLInput.html
  - *Deploy a Web application* (`webgl-deploying.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-deploying.html
  - *Memory in Unity Web* (`webgl-memory.html`): https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-memory.html
- **W3C / MDN Web Platform Documentation:**
  - W3C Pointer Lock 2.0 Specification: https://w3c.github.io/pointerlock/
  - MDN Web Docs — *Pointer Lock API*: https://developer.mozilla.org/en-US/docs/Web/API/Pointer_Lock_API
  - MDN Web Docs — *`<iframe>`: The Inline Frame element* (`allow`, `sandbox`, `allowfullscreen`): https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/iframe
  - MDN Web Docs — *Fullscreen API*: https://developer.mozilla.org/en-US/docs/Web/API/Fullscreen_API
  - MDN Web Docs — *`Window: pagehide` & `pageshow` events / `PageTransitionEvent.persisted` (BFCache)*: https://developer.mozilla.org/en-US/docs/Web/API/Window/pagehide_event
  - MDN Web Docs — *`Window.devicePixelRatio`*: https://developer.mozilla.org/en-US/docs/Web/API/Window/devicePixelRatio
- **Project Specifications, Baseline & Prior Research:**
  - [Module 3 Specification](../../specs/module3-spec.md)
  - [System Architecture](../../ARCHITECTURE.md)
  - [Task 5.7 Unity Web Build Export Report](./task5.7-unity-web-build-export.md)
  - [Module 3 Asset Attribution Record](./asset-attribution.md)
  - [Module 2 Web Portal Integration Report (Task 4.7)](../module2/task4.7-web-portal-integration.md)
  - [Module 2 Browser Testing & Evaluation Report (Task 4.8)](../module2/task4.8-browser-testing-and-evaluation.md)
