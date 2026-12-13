# Phase 4 – Task 4.7: Unity Web Portal Integration (`#/module2`)

- **Module:** Module 02 – Graphical Applications (`modules/module2-graphical-application/` integrated into portal route `#/module2`)
- **Status:** Completed (`[x]` — Portal Integration & Responsive Unity Web Shell Verified, 4/4 `Build/` SHA-256 Matches Against `ff96d34`, All 21/21 Student Manual Browser Acceptance Checks Passed, 4 Chrome Screenshots Accepted)
- **Branch:** `feature/phase4-module2-viewer`
- **Baseline Build Checkpoint:** Commit `ff96d34` (`experiment-render-scale-1-msaa-2x`, Unity `6000.6.3f1`, URP `17.6.0`, Input System `1.20.0`, WebGL 2.0, Gzip + Decompression Fallback)
- **Last Updated:** 2026-12-14

---

## 1. Research Objectives

Task 4.7 integrates the verified Task 4.6 Unity Web build (`modules/module2-graphical-application/`) into the shared Web Portal (`#/module2`) using strict relative paths while preserving the four generated Unity `Build/` runtime binaries byte-for-byte.

1. Audit the existing Web Portal routing, shared iframe lifecycle, and Module 1 reference presentation before modifying code.
2. Replace Unity's fixed `960 × 600` desktop `Default` Web template layout with a responsive, dark-navy scientific player shell aligned with `DESIGN.md` that works both inside `#/module2` and standalone.
3. Implement honest Unity initialization progress reporting (`createUnityInstance` `onProgress`), loader/runtime error recovery (`Retry`), preserved warning banners, fullscreen access, and cooperative `pagehide` teardown.
4. Provide user-visible **CC BY 4.0** 3D model attribution, modification disclosures, trademark notices, and desktop mouse-input compatibility notes without obstructing the 3D viewport or Unity's `320 × 380` customization panel.

---

## 2. Existing Portal Architecture Audit

Pre-implementation inspection of `index.html`, `js/router.js`, `js/sidebar.js`, `css/main.css`, and `modules/module1-webgl/index.html` established:

- **Route Already Wired:** `js/router.js` (`ROUTES["/module2"]`, lines 38–46) already maps `#/module2` to `./modules/module2-graphical-application/index.html` using relative paths. Because Task 4.6 replaced the Phase 2 placeholder `index.html`, `#/module2` already loaded the Unity build—making a second routing system unnecessary.
- **Single Shared Iframe (`index.html`, lines 1665–1678):** The portal renders one `#module-iframe` element (`min-height: 540px` desktop, `440px` mobile in `css/main.css`) with `allow="xr-spatial-tracking; fullscreen; gamepad; accelerometer; gyroscope; magnetometer;"` and `allowfullscreen`, without a restrictive `sandbox` attribute that would break Unity WebGL or fullscreen.
- **Existing Request Lifecycle (`js/router.js`, lines 248–485):** Each iframe navigation creates a numbered `request` object with `cancelCurrentRequest()`, stale `load` filtering, `verifyLoadedDocument()`, a `20000 ms` timeout, and `Reload module` / `Retry module` handlers.
- **Identified Integration Deficiencies Addressed in Task 4.7:**
  1. `ROUTES["/module2"].tags` listed `["Unity", "C#", "Unity Web build"]` instead of the explicit technology labels `["Unity", "C#", "WebGL 2.0", "WebAssembly"]`.
  2. The exported `modules/module2-graphical-application/index.html` and `TemplateData/style.css` used Unity's white-background `960 × 600` fixed desktop box, generic footer, `alert()` error handling, zero `script.onerror` handling, no interaction hints, and no visible CC BY 4.0 attribution.

---

## 3. Iframe and Document-Context Fundamentals

- **Parent Document vs. Nested Browsing Context:** The Web Portal (`index.html`) is the top-level document; `#module-iframe` creates a nested browsing context with its own `window`, `document`, CSS cascade, and JavaScript global scope.
- **DOM, CSS, and JS Isolation:** Styles in `css/main.css` do not bleed into the Unity shell, and Unity's Emscripten/WebAssembly globals (`createUnityInstance`, `Module`) do not pollute the portal's `window`.
- **Document Isolation vs. Security Sandbox:** Same-origin iframe isolation provides **architectural separation**, not a security sandbox. Adding an overly restrictive `sandbox` attribute (e.g., omitting `allow-scripts` or `allow-same-origin`) would break Unity WebAssembly instantiation, IndexedDB Data Caching, or Fullscreen APIs.
- **Memory & Process Caveat:** Iframe isolation does **not** guarantee an independent browser OS process, independent GPU memory budget, or immediate WebAssembly/WebGL resource reclamation upon DOM hiding or navigation.

---

## 4. Hash-Based Routing

The portal uses client-side hash routing (`window.location.hash` + `hashchange` event in `js/router.js`):
- Navigating to `#/module2` never triggers a server-side HTTP route lookup, allowing direct links, browser Back/Forward history, and page reloads (`F5`) to work identically on static hosts (Python `http.server` and GitHub Pages subpaths like `https://<user>.github.io/<repo>/#/module2`).
- Unknown hash routes redirect cleanly to `#/` via `window.location.replace("#/")`.

---

## 5. Unity Web Player Shell Architecture

The refined shell (`modules/module2-graphical-application/index.html` + `TemplateData/style.css`) uses a three-band vertical flex layout (`min-height: 100dvh; height: 100%`) that fills both the portal iframe and standalone browser tabs:
1. **Compact Instrument Toolbar (`.viewer-toolbar`):** Runtime status pill (`Loading Unity WebGL…` / `WebGL 2.0 Ready` / `Initialization Failed`), concise interaction hint (`Left-drag: Orbit · Scroll: Zoom · Left Panel: Chassis Color`), and `Fullscreen` button. Deliberately omits a duplicate page `<h1>` because the portal header already displays `Graphical Applications`.
2. **Responsive 3D Stage (`#unity-container` -> `#unity-fullscreen-container` -> `#unity-canvas`):** Implemented CSS minimum-height rules set `#unity-container` / `#unity-fullscreen-container` to `min-height: 420px` on desktop and `360px` at `<= 768px` (background `#1E293B` matching Unity Main Camera), paired with Module 2–scoped iframe rules in `css/main.css` (`min-height: 620px` desktop, `480px` at `<= 767px`). These values are **minimum heights**, not fixed rendered dimensions. On tested desktop viewports, this accommodated the toolbar, 3D stage, and footer without unnecessary nested vertical scrolling; narrow viewports allow intentional scrolling inside the iframe, while untested viewport sizes may still behave differently.
3. **Attribution & Input Compatibility Footer (`.viewer-footer`):** Placed below the 3D stage (not overlapping the 3D PC case or Unity's `320 × 380` center-left customization panel in tested views), accessible both inside the portal and standalone. Ordinary portal page scrolling or narrow-viewport iframe scrolling may be needed to bring the footer into view.

---

## 6. CSS Canvas Size and Backing-Buffer Resolution

A `<canvas>` has two distinct dimensions:
- **CSS Layout Size (`clientWidth × clientHeight`):** Controlled by CSS (`width: 100%; height: 100%` inside `#unity-fullscreen-container`).
- **WebGL Drawing-Buffer Size (`canvas.width × canvas.height`):** Physical pixel resolution allocated for the GPU framebuffer.

If a fixed `960 × 600` buffer is stretched solely via CSS, the 3D image distorts or blurs. Unity's WebGL runtime keeps `matchWebGLToCanvasSize` enabled by default (`true` when omitted from `config`), synchronizing the WebGL drawing buffer with the canvas CSS layout box and `window.devicePixelRatio` (with `CSS dimensions × devicePixelRatio` as the expected relationship rather than an independently profiled exact runtime formula across all conditions).

---

## 7. Aspect Ratio, DPR, Render Scale, and Rendering Implications

- **Aspect Ratio:** Unity's `Main Camera` (`FOV = 45°`) derives its projection aspect ratio from the synchronized drawing buffer, while `CustomizationCanvas` (`CanvasScaler: Scale With Screen Size`, `1920 × 1080`, `Match = 0.5`) scales the `320 × 380` center-left panel proportionally. Responsive canvas sizing alone does **not** prove customization-panel readability at every arbitrary aspect ratio; student visual review confirmed acceptable legibility in the tested Chrome views while noting slight text softness at smaller embedded sizes.
- **Device Pixel Ratio (DPR):** No artificial `config.devicePixelRatio` cap was introduced; native browser DPR is preserved. Preserving DPR does **not** guarantee identical visual sharpness or identical internal render-target dimensions across all viewports, displays, or runtime conditions.
- **Interaction with URP Render Scale (`1.0`) & MSAA (`2x`):** The accepted Task 4.6 `Mobile_RPAsset.asset` configuration (`Render Scale = 1.0`, configured `MSAA = 2x`) is preserved unchanged. Effective runtime MSAA sample counts, GPU workload, and FPS changes were **not** measured in Task 4.7 and are deferred to Task 4.8.

---

## 8. Loading and Initialization Lifecycle

Two distinct readiness conditions occur when opening `#/module2` (and their relative timing is not strictly serialized—the dynamically injected Unity loader script can begin fetching before or after the iframe's `load` event fires):
1. **Portal Iframe Document Load (`js/router.js`):** Displays `#module-frame-loading` until the iframe's `load` event fires and `verifyLoadedDocument()` confirms HTTP `< 400`. This proves only that `modules/module2-graphical-application/index.html` was fetched—**not** that Unity initialized.
2. **Unity Runtime Instantiation (`modules/module2-graphical-application/index.html`):** Displays `#unity-loading-container` immediately, injects `Build/experiment-render-scale-1-msaa-2x.loader.js`, and invokes `createUnityInstance(canvas, config, updateProgress)` inside a `try/catch` block (catching synchronous throws as well as Promise rejections). The progress bar reflects only real Unity-reported `progress` (`0.0`–`1.0`) with neutral initialization wording (avoiding undocumented stage-threshold guesses). The loading overlay hides **only** when the `createUnityInstance()` promise resolves.
3. **Failure & Recovery:** Loader failures (`script.onerror`), synchronous `createUnityInstance()` throws, and Promise rejections all transition the UI to `#unity-error-container` with `overflow-wrap: anywhere` and scrollable error descriptions (`max-height: 160px; overflow-y: auto`) so long unbroken URLs or exception strings never clip the `Retry Initialization` button.

---

## 9. Runtime Shutdown and Iframe Lifecycle

- **Portal Strategy (`js/router.js`):** The portal maintains a **single shared `#module-iframe`**:
  - Switching `#/module2` -> `#/module1` (or `#/module3`, `#/module4`) navigates `#module-iframe` to the new module's `index.html`, unloading the Module 2 document so multiple Unity iframes never accumulate.
  - Switching `#/module2` -> `#/` (Overview), `#/docs`, or `#/about` hides `#module-view` (`hidden = true`) while retaining the single iframe so returning to `#/module2` restores the viewer immediately without re-downloading/re-decompressing `43.188 MiB`. **Resource Trade-off:** Hiding the iframe may retain WebAssembly linear memory and WebGL/GPU resources in the background while on non-module routes.
  - Clicking `Reload module` forces a fresh navigation (`startModuleRequest(config, { force: true })`), cancelling any pending request first.
- **BFCache-Aware `pagehide` / `pageshow` Handling (`modules/module2-graphical-application/index.html`, lines 469–504):**
  - On `pagehide`: checks `event.persisted`. If `event.persisted === true`, the browser is preserving the document in its Back/Forward Cache (BFCache), so the shell does **not** set `isDisposing = true`, does **not** clear `activeUnityInstance`, and does **not** call `Quit()`. For ordinary teardown (`event.persisted === false`), it sets `isDisposing = true`, disables fullscreen, and invokes cooperative `activeUnityInstance.Quit().catch(() => {})` (and if initialization was still pending, the late `.then()` handler immediately quits the resolved instance).
  - On `pageshow`: if `event.persisted === true`, resets `isDisposing = false` and synchronizes status/overlays/fullscreen button state with `activeUnityInstance` (or calls `loadUnityScript()` only if neither active nor initializing, preventing duplicate Unity instances).
- **Acceptance & Limitations:** The student reported the BFCache restoration test (#19) as **Passed** (no independently captured `PageTransitionEvent.persisted` diagnostic log was recorded). Retaining an `activeUnityInstance` reference does **not** guarantee that the underlying WebGL context is always healthy, browsers do **not** guarantee completion of asynchronous `Quit()` promises during teardown, and this mechanism does **not** claim measured resource reclamation or elimination of memory leaks (deferred to Task 4.8).

---

## 10. Input, Focus, and Accessibility Considerations

- **Implemented Focus & Input Behavior:** `#unity-canvas` sets `tabindex="0"` and an `aria-label`. Within the tested Chrome scenarios, mouse-drag orbit, scroll-wheel zoom, Unity `320 × 380` panel input isolation, and outer portal scrolling/sidebar navigation worked as expected.
- **Accessibility & Mobile Limitations:** This does **not** claim complete keyboard accessibility for the 3D Unity canvas or full mobile interaction support. On narrow viewports (`<= 768px`), `.viewer-footer` discloses that desktop mouse-drag orbit and scroll-wheel zoom are supported while touch camera controls are not implemented.

---

## 11. Relative Path and Static Hosting Requirements

- Portal route `#/module2` references `./modules/module2-graphical-application/index.html`.
- Inside `modules/module2-graphical-application/index.html`, all local references are strictly relative:
  - `../../css/fonts.css` (shared self-hosted IBM Plex Sans & Mono)
  - `TemplateData/favicon.ico`, `TemplateData/style.css`
  - `Build/experiment-render-scale-1-msaa-2x.loader.js`, `.data.unityweb`, `.framework.js.unityweb`, `.wasm.unityweb`
- Zero root-absolute (`/Build/...`) or hardcoded `localhost`/`127.0.0.1` URLs exist, preserving compatibility with GitHub Pages repository subpaths.

---

## 12. Technical Design Decisions and Trade-offs

| Decision | Choice Made | Rationale & Trade-off |
|---|---|---|
| **Portal Routing** | Reuse existing `js/router.js` (`#/module2`); update only `ROUTES["/module2"].tags` & `summary`, plus Module 2–scoped iframe height in `css/main.css`. | Avoids duplicating routing or introducing parent-child `postMessage` complexity; static checks confirm `0` edits to Module 1/3/4 files, and Module 1 functional regression testing passed during student acceptance testing (#15), while comprehensive cross-browser regression testing remains deferred to Task 4.8. |
| **Web Shell Customization** | Refine `modules/module2-graphical-application/index.html` and `TemplateData/style.css` directly without rebuilding Unity. | Keeps all four `Build/` binaries byte-identical to Task 4.6. **Future Export Preservation Note:** If Unity is re-exported into this directory in a later phase, back up `index.html` and `TemplateData/style.css` first (or convert them into a custom `Assets/WebGLTemplates/` template after approval) so Unity's Default template does not overwrite the portal shell. |
| **No Custom HTML Color Panel** | Keep Unity's accepted `320 × 380` center-left uGUI customization panel. | Avoids redundant controls and preserves verified Task 4.5 material cloning and UI/camera input isolation. |
| **Attribution Placement** | Dedicated compact `.viewer-footer` below the 3D stage. | Visible in both portal and standalone modes without obstructing the 3D PC case or Unity UI. |

---

## 13. Implementation Walkthrough

### 13.1. `js/router.js` (Lines 38–46) & `css/main.css` (Lines 1131–1134, 1928–1931)

- `js/router.js` (lines 38–46): Updated `ROUTES["/module2"].tags` to `["Unity", "C#", "WebGL 2.0", "WebAssembly"]` and refined `summary` to mention PBR material properties. No routing or lifecycle logic was altered.
- `css/main.css` (lines 1131–1134, 1928–1931): Added `.module-view[data-module="02"]`-scoped `min-height: 620px` (desktop) and `480px` (`<= 767px`) on `.module-frame-shell` / `.module-iframe` to avoid unnecessary nested vertical scrolling on desktop without affecting Modules 1, 3, or 4.

### 13.2. `modules/module2-graphical-application/index.html` (510 Lines)

- **Lines 1–10:** Document metadata and relative stylesheets (`../../css/fonts.css`, `TemplateData/style.css`).
- **Lines 12–79:** `.viewer-toolbar` with `#viewer-status-pill`, interaction hint, and `#unity-fullscreen-button` (disabled until Unity initializes).
- **Lines 82–156:** `#unity-container` -> `#unity-fullscreen-container` -> `#unity-canvas` (`tabindex="0"`), `#unity-loading-container` (real progress bar), `#unity-error-container` (with `#unity-retry-button`), and `#unity-warning`.
- **Lines 159–187:** `.viewer-footer` displaying verified **CC BY 4.0** attribution (`CUSTOM GAMING PC (FBX file)` by `Yolala3D | Y3D`, Sketchfab link, CC BY 4.0 link, modification notice, third-party trademark disclosure, and desktop mouse-input note).
- **Lines 190–508 (Runtime Controller IIFE):**
  - `config` (lines 217–234): Preserves exact Task 4.6 relative URLs (`Build/experiment-render-scale-1-msaa-2x.*`), `fullscreenElementID: "unity-fullscreen-container"`, and default `matchWebGLToCanvasSize` / DPR.
  - `setStatus(state, label)` (lines 246–253): Updates toolbar pill state (`loading`/`ready`/`error`).
  - `updateProgress(progress)` (lines 260–276): Clamps Unity's `0.0`–`1.0` progress, updates progress bar width, `aria-valuenow`, and neutral initialization label.
  - `showFatalError(message)` (lines 282–296): Hides loading UI, disables fullscreen, and displays `#unity-error-container` with `Retry`.
  - `unityShowBanner(msg, type)` (lines 304–326): Renders Unity warning/error messages via `textContent` without suppressing Console warnings.
  - `syncFullscreenButton()` (lines 332–346): Keeps fullscreen button state synchronized with `activeUnityInstance` and browser Fullscreen API availability.
  - `startUnityRuntime()` (lines 353–417): Guards against duplicate initialization (`isInitializing`, `activeUnityInstance`, `isDisposing`), wraps `window.createUnityInstance(canvas, config, updateProgress)` in `try/catch` for synchronous throws, handles Promise resolve/reject, hides loading only on resolve, and quits late instances if `isDisposing` became true.
  - `loadUnityScript()` (lines 423–445): Injects `loaderUrl` once and handles `script.onerror`.
  - `pagehide` & `pageshow` listeners (lines 469–504): BFCache-aware lifecycle handling (`event.persisted` check) plus cooperative `Quit()` on non-persisted teardown.

### 13.3. `modules/module2-graphical-application/TemplateData/style.css` (363 Lines)

- Defines `DESIGN.md` color/font tokens (`:root`, lines 15–34), full-height flex `.viewer-shell` (lines 56–64), dark `.viewer-toolbar` (lines 67–150), responsive `#unity-container` / `#unity-fullscreen-container` / `#unity-canvas` (`min-height: 420px` desktop, `360px` on `<= 768px`, lines 153–189), `:fullscreen` rules (lines 192–197), bounded/scrollable `.overlay-card` & `.overlay-description` with `overflow-wrap: anywhere` (lines 200–277), bounded `#unity-warning` banner with wrapping (lines 280–311), `.viewer-footer` (lines 314–343), and `@media (max-width: 768px)` adjustments (lines 346–362).

---

## 14. Runtime Sequence Diagram

```mermaid
sequenceDiagram
    actor User
    participant Portal as Portal Router (js/router.js)
    participant Iframe as Module 2 Shell (index.html)
    participant Loader as Unity Loader (.loader.js)
    participant Runtime as Unity WebGL 2.0 / WASM

    User->>Portal: Navigate to #/module2
    Portal->>Portal: Update sidebar, header, breadcrumb, tags
    Portal->>Iframe: Set #module-iframe src="./modules/module2-graphical-application/index.html"
    Portal->>Portal: Show #module-frame-loading
    par Document load readiness (Portal)
        Iframe-->>Portal: iframe "load" event
        Portal->>Portal: verifyLoadedDocument() -> Hide #module-frame-loading
    and Unity runtime initialization (Module 2 Shell)
        Iframe->>Loader: Inject Build/experiment-render-scale-1-msaa-2x.loader.js
        alt Loader script fails (onerror)
            Iframe->>User: Show #unity-error-container + Retry
        else Loader script loads
            Iframe->>Runtime: createUnityInstance(canvas, config, updateProgress)
            loop While Unity reports progress (0.0 .. 1.0)
                Runtime-->>Iframe: onProgress(progress)
                Iframe->>User: Update progress bar & percentage
            end
            alt Synchronous throw or Promise rejection
                Runtime-->>Iframe: Error / reject(err)
                Iframe->>User: Show #unity-error-container (wrapped/scrollable) + Retry
            else Initialization succeeds
                Runtime-->>Iframe: Promise resolve(unityInstance)
                Iframe->>User: Hide loading overlay, enable Fullscreen, status "WebGL 2.0 Ready"
            end
        end
    end
    User->>Portal: Navigate to #/module1 or click Reload
    Portal->>Iframe: Navigate #module-iframe away
    alt Non-persisted teardown (persisted === false)
        Iframe->>Runtime: Conditional best-effort Quit() (no immediate memory-release guarantee)
    else Preserved in BFCache (persisted === true)
        Iframe->>Iframe: Retain runtime; pageshow synchronizes shell state on restore
    end
```

---

## 15. Responsive UI Design, Visual Review Evidence, and Asset Attribution

- **Visual Alignment:** Uses the `DESIGN.md` deep navy palette (`#0D1626`, `#111C30`, `#263856`), Scan Cyan Module 2 accent (`#38C6D9`), `#1E293B` stage matching Unity's camera clear color, and self-hosted `IBM Plex Sans` / `IBM Plex Mono`. Zero decorative telemetry, fake FPS counters, or duplicated HTML color controls were added.
- **Verified Attribution (`docs/research/module2/asset-attribution.md`):** Displays `CUSTOM GAMING PC (FBX file)` by `Yolala3D | Y3D`, Sketchfab link, **CC BY 4.0** link, modification summary, and explicit statement that CC BY 4.0 applies to the 3D model only while third-party hardware logos remain property of their respective trademark owners.
- **Accepted Visual Review Evidence (4 Student-Provided Chrome Screenshots):**
  1. **Integrated Viewer — Expanded Sidebar:** Module 2 aligns visually with Graphics Research Hub (dark navy palette, toolbar, `WebGL 2.0 Ready` status, visible PC case and customization panel, no Unity Default template white margins, attribution footer below the 3D stage).
  2. **Integrated Viewer — Collapsed Sidebar:** Viewer expands cleanly into the wider horizontal area with no obvious aspect-ratio distortion, visible customization panel, and no apparent horizontal overflow.
  3. **Fullscreen Mode:** 3D viewport fills the fullscreen display unobstructed by portal navigation or external toolbar/footer elements, allowing larger inspection of hardware details with customization controls visible.
  4. **Standalone Viewer:** Same `index.html` entry point operates cleanly outside the portal with toolbar, status pill, responsive canvas, fullscreen access, and attribution intact.
- **Accepted Visual Limitations (Pre-thesis Scope):** Unity customization-panel text appears somewhat small/soft at certain embedded viewport sizes; some geometric edges and shadows still show visible aliasing; ordinary portal scrolling or narrow-viewport iframe scrolling may be required to view all content; touch camera controls are not implemented. These are accepted without modifying Unity assets or rendering settings.

---

## 16. Artifact Integrity Verification (Build/ Binaries Unchanged)

All four Unity runtime files under `modules/module2-graphical-application/Build/` remain **byte-for-byte identical** to commit `ff96d34` (independently verified against `ff96d34` via SHA-256):

| File under `modules/module2-graphical-application/Build/` | Size (Bytes) | SHA-256 (Verified Against `ff96d34`) | Status |
|---|---:|---|---|
| `experiment-render-scale-1-msaa-2x.data.unityweb` | `35,238,989` | `860D7544CFE88CDC721E89781924625DA442BBB15CE928D29BE8ECC91F36716A` | **MATCH** |
| `experiment-render-scale-1-msaa-2x.framework.js.unityweb` | `74,512` | `EE52CBB3B2EA36D094F3A93AD50DE008212F72783C12BA9A64E598D1FD73985F` | **MATCH** |
| `experiment-render-scale-1-msaa-2x.loader.js` | `48,779` | `08AE6B457EE2772C6780A2C13B154FF6F0339527F180C4977023118471B384DD` | **MATCH** |
| `experiment-render-scale-1-msaa-2x.wasm.unityweb` | `9,885,252` | `95269C592E99CB4178D36E41828B638FCE32D6F0DB10604B90D86C11253033BE` | **MATCH** |

- **Distribution Size Comparison (Module Distribution Only — Distinct from Total Git Change Set & Runtime Memory):**
  - Historical Task 4.6 baseline (`ff96d34`): `17` files, `45,268,169` bytes (`43.171 MiB` / `45.268 MB`).
  - Accepted Task 4.7 distribution: `17` files, `45,286,239` bytes (`43.188 MiB` / `45.286 MB`).
  - Net increase: **`+18,070` bytes (~`17.65 KiB`, ~`+0.0399%`)**, coming exclusively from the customized HTML/CSS web shell (`index.html` `18,603` B, `TemplateData/style.css` `7,656` B), while all four compiled Unity `Build/` artifacts remain byte-identical.

---

## 17. Browser Verification Procedures and Acceptance Checklist

Serve the repository root locally (reusing port `8001` if already running):

```powershell
cd "D:\Dev\Workspace_code\prethesis-web-graphics-research"
python -m http.server 8001 --bind 127.0.0.1
```

Test URLs:
- Portal Overview: `http://127.0.0.1:8001/`
- Module 2 Integrated Route: `http://127.0.0.1:8001/#/module2`
- Module 2 Standalone: `http://127.0.0.1:8001/modules/module2-graphical-application/index.html`

| # | Manual Acceptance Test (Student-Performed) | Expected Result | Status |
|---:|---|---|---|
| 1 | Direct navigation to `http://127.0.0.1:8001/#/module2`. | Portal activates Module 2 sidebar item, breadcrumb (`Overview / Graphical Applications`), tags (`Unity`, `C#`, `WebGL 2.0`, `WebAssembly`), and loads Unity shell. | **Passed** |
| 2 | Navigation from Overview card and sidebar link. | Opens `#/module2` cleanly without duplicate iframes or duplicate loading overlays. | **Passed** |
| 3 | Unity loading progress & initialization. | Progress bar reflects real Unity progress (`0%` -> `100%`), hides only after Unity starts, status pill switches to `WebGL 2.0 Ready`. | **Passed** |
| 4 | Loading failure & Retry behavior (DevTools block `.loader.js` test). | Displays `#unity-error-container` with clear message and `Retry Initialization` recovers once unblocked. | **Passed** |
| 5 | Responsive viewport sizing (desktop, collapsed sidebar, tablet width, narrow width). | Canvas fills stage cleanly with no white margins, no horizontal overflow, no CSS distortion, and legible `320 × 380` Unity customization panel. | **Passed** |
| 6 | Fullscreen button inside `#/module2`. | Expands `#unity-fullscreen-container` cleanly and exits via `Esc` without breaking layout. | **Passed** |
| 7 | PC case appearance & rendering parity. | `#1E293B` background, lighting, tempered glass, RGB, restored textures, and double-sided shader match Task 4.6. | **Passed** |
| 8 | Orbit camera & bounded zoom (`0.45`–`2.5`). | Left-drag 360° orbit, floor protection, and scroll-wheel zoom work smoothly inside the iframe. | **Passed** |
| 9 | Five chassis color presets + `Original White`. | Updates only the 8 approved `M_ChassisShell` slots in real time and restores original Base Color. | **Passed** |
| 10 | UI/camera input isolation. | Clicking/scrolling on the Unity customization panel does not move the camera. | **Passed** |
| 11 | Portal focus, sidebar toggle, and scrolling. | Sidebar collapse/drawer, keyboard navigation, and outer portal scrolling remain responsive. | **Passed** |
| 12 | Leave `#/module2` (`#/` or `#/module1`) and return to `#/module2`. | No duplicate Unity iframes; returning from `#/` restores cleanly, returning from `#/module1` re-initializes cleanly. | **Passed** |
| 13 | Rapid route switching (`#/module2` -> `#/module1` -> `#/module2`). | Stale callbacks are ignored; active module displays without stuck overlays. | **Passed** |
| 14 | Browser Back, Forward, and `F5` reload. | Restores `#/module2` cleanly and re-initializes Unity without unhandled errors. | **Passed** |
| 15 | Module 1 regression (`#/module1`). | WebGL 2.0 playground renders and interacts normally. | **Passed** |
| 16 | Standalone compatibility (`modules/module2-graphical-application/index.html`). | Opens with full styling, fonts, responsive canvas, fullscreen, and attribution outside the portal. | **Passed** |
| 17 | Asset attribution & compatibility notice. | `Yolala3D \| Y3D`, Sketchfab link, CC BY 4.0 link, modification & trademark notes, and mouse-only note are visible without obstructing 3D viewport. | **Passed** |
| 18 | DevTools Console & Network check. | Zero `404` errors on required files; no new function-blocking errors (previously documented non-blocking URP/AudioContext/gzip advisories remain documented). | **Passed** |
| 19 | BFCache / document Back-Forward restoration (standalone tab: navigate away and press Back). | Student-reported **Passed** (no independently captured `PageTransitionEvent.persisted` diagnostic log was recorded; distinct from same-document hash routing). | **Passed** |
| 20 | Long error message wrapping (narrow viewport with long unbroken error URL/string). | Error text wraps cleanly (`overflow-wrap: anywhere`), scrolls if long, and never clips or pushes `Retry Initialization` off-screen. | **Passed** |
| 21 | Responsive vertical layout & scrolling check (desktop vs. narrow widths). | Desktop Module 2 iframe (`min-height: 620px`) avoids unnecessary nested vertical scrolling; narrow viewports allow accessible vertical scrolling without horizontal overflow. | **Passed** |

> **Verification Attribution Note:** All **21/21** checks above are **student-performed manual browser acceptance tests** (Passed: 21/21, Failed: 0, Pending: 0), not agent-executed automated tests. No additional browser version strings, viewport measurements, BFCache diagnostic logs, Console dumps, or Network timings were fabricated.

---

## 18. Hands-on Learning Experiments

1. **Backing-Buffer Sync Check *(Suggested — Not Measured)*:** In DevTools Console (switched to the `module-iframe` execution context), inspect `document.querySelector('#unity-canvas').clientWidth` vs. `document.querySelector('#unity-canvas').width`, then collapse/expand the portal sidebar and re-check. *Expected:* Both values update together (`width ≈ clientWidth * devicePixelRatio`), demonstrating Unity's `matchWebGLToCanvasSize` synchronization.
2. **Loader Failure Recovery Test *(Student-Confirmed via Acceptance Test #4)*:** Temporarily block `*experiment-render-scale-1-msaa-2x.loader.js` in DevTools Network and reload `#/module2`; confirm `#unity-error-container` displays and `Retry Initialization` recovers once unblocked.
3. **Iframe Document-Load vs. Unity-Init Timing *(Suggested — Not Measured)*:** Reload `#/module2` and observe that the portal's `#module-frame-loading` overlay and Module 2's `#unity-loading-container` represent separate readiness states (document fetch vs. `createUnityInstance()` completion).

---

## 19. Known Limitations and Deferred Work

1. **No Quantitative Performance Metrics:** No FPS or frame-time statistics were collected *(deferred to Task 4.8)*.
2. **No Measured Runtime Memory:** No WebAssembly heap or GPU memory consumption was profiled *(deferred to Task 4.8)*.
3. **No Cold-Cache Startup Benchmark:** No controlled cold-cache Internet loading benchmark was run *(deferred to Task 4.8 / Phase 8)*.
4. **Single-Browser Preliminary Scope:** Only Chrome was tested; Firefox, Edge, and Safari evaluation is deferred to **Task 4.8**.
5. **No Quantitative Lifecycle Stress Testing:** Repeated route-switch memory/context stress testing is deferred to **Task 4.8**.
6. **Persistent Non-Blocking Unity Warnings:** Previously documented URP shader warnings (`GaussianDepthOfField`, `BokehDepthOfField`, `PaniniProjection`, `FSR`), `Content-Encoding: gzip` advisory, and `AudioContext` autoplay notice remain present.
7. **Minor Visual Softness & Aliasing:** Unity customization-panel text appears slightly soft at smaller embedded viewport sizes, and some geometric edges/shadows show visible aliasing *(accepted for pre-thesis scope)*.
8. **Desktop-Oriented Mouse Controls:** Orbit and zoom require desktop mouse drag and scroll wheel; touch camera controls are not implemented.
9. **Intentional Narrow-Viewport Scrolling:** Narrow screens may require vertical scrolling inside the iframe (and ordinary portal page scrolling) to access all content and attribution.
10. **Future Unity Re-Export Preservation:** Because `modules/module2-graphical-application/index.html` and `TemplateData/style.css` were customized directly without rebuilding Unity, a future Unity Web export into this directory may overwrite them unless backed up and reapplied or migrated into a source-level custom Unity Web Template in a future approved task.
11. **Untested Production Deployment Headers:** Live GitHub Pages deployment and HTTP response headers remain unverified until **Phase 8**.

---

## 20. Knowledge Check

### Questions

1. Why does the portal's iframe `load` event **not** prove that the Unity WebGL application is ready for user interaction?
2. Why is omitting a fixed CSS `960 × 600` size while preserving Unity's `matchWebGLToCanvasSize` better than stretching a fixed-size canvas with CSS?
3. Why does iframe document isolation **not** guarantee immediate WebAssembly/GPU memory release when leaving `#/module2`?
4. What happens if a user navigates away from `#/module2` while `createUnityInstance()` is still running or after Unity has initialized?
5. Why should `modules/module2-graphical-application/index.html` use `../../css/fonts.css` and `Build/...` instead of `/css/fonts.css` and `/modules/...`?

### Answer Key

1. The iframe `load` event only signals document-level loading completion—it does **not** establish Unity runtime readiness, and there is no guaranteed universal ordering between dynamically injected loader fetching, WebAssembly compilation, and the iframe's `load` event. Unity readiness is confirmed only when `createUnityInstance()` resolves.
2. Stretching a fixed `960 × 600` backing buffer via CSS distorts the aspect ratio and blurs rendering. Letting the canvas fill its responsive container while `matchWebGLToCanvasSize` synchronizes the WebGL drawing buffer keeps the camera aspect ratio accurate.
3. Same-origin iframes often share the browser tab's renderer process and GPU driver allocations. Hiding an iframe keeps its context alive, and even navigating it away relies on asynchronous browser garbage collection and WebGL context teardown rather than guaranteed instant reclamation.
4. Behavior depends on the navigation path: (a) navigating to Overview, Documentation, or About hides `#module-view` while retaining the shared iframe, so Unity initialization may continue; (b) navigating to another module (`#/module1`, `#/module3`, `#/module4`) replaces the iframe document; (c) on non-persisted page teardown (`pagehide` with `event.persisted === false`), the shell sets `isDisposing = true` and attempts best-effort `Quit()`, and if `createUnityInstance()` resolves late while callbacks still execute, the guard immediately attempts `Quit()`; (d) on persisted `pagehide` (`event.persisted === true`), the runtime is preserved for potential BFCache restoration, and persisted `pageshow` synchronizes the restored shell state.
5. Root-absolute paths (`/css/fonts.css`) resolve against the domain root (`https://<user>.github.io/css/fonts.css`), which breaks on GitHub Pages project sites hosted under a repository subpath (`https://<user>.github.io/<repo>/`). Relative paths (`../../css/fonts.css`, `Build/...`) resolve correctly in both local servers and GitHub Pages subpaths.

---

## 21. References

- **Unity `6000.6.3f1` Installed Offline Manual (`Editor/Data/Documentation/en/Manual/`):**
  - *Unity - Manual: Web templates* (`webgl-templates.html`)
  - *Unity - Manual: Deploy a Web application* (`webgl-deploying.html`)
  - *Unity - Manual: Web Build folder* (`webgl-building.html`)
  - *Unity - Manual: Memory in Unity Web* (`webgl-memory.html`)
- **Unity Online Documentation (Unity 6000.6):**
  - Unity Manual — Web Templates: https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-templates.html
  - Unity Manual — Deploy a Web application: https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-deploying.html
- **MDN Web Docs (Online Standard Web Platform References):**
  - `<iframe>`: The Inline Frame element — https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/iframe
  - `Window: hashchange` event — https://developer.mozilla.org/en-US/docs/Web/API/Window/hashchange_event
  - `Window: pagehide` event — https://developer.mozilla.org/en-US/docs/Web/API/Window/pagehide_event
  - `Window: pageshow` event — https://developer.mozilla.org/en-US/docs/Web/API/Window/pageshow_event
  - `PageTransitionEvent.persisted` (BFCache) — https://developer.mozilla.org/en-US/docs/Web/API/PageTransitionEvent/persisted
  - Fullscreen API — https://developer.mozilla.org/en-US/docs/Web/API/Fullscreen_API
  - `Window.devicePixelRatio` — https://developer.mozilla.org/en-US/docs/Web/API/Window/devicePixelRatio
  - `overflow-wrap` CSS property — https://developer.mozilla.org/en-US/docs/Web/CSS/overflow-wrap
- **Project Specifications & Attribution:**
  - [Module 2 Specification](../../specs/module2-spec.md)
  - [Task 4.6 Unity Web Build Report](./task4.6-unity-web-build.md)
  - [Module 2 Asset Attribution](./asset-attribution.md) (CC BY 4.0: https://creativecommons.org/licenses/by/4.0/)
