# Phase 4 – Task 4.8: Browser Testing, Rendering & Iframe Lifecycle Evaluation

- **Module:** Module 02 – Graphical Applications (`modules/module2-graphical-application/` integrated at `#/module2`)
- **Status:** Completed (`[x]` — Reduced Pre-thesis Functional Evaluation Scope Approved & Completed: Chrome 21/21 Reused from Task 4.7 + Edge 10/10 Confirmed in Task 4.8; Quantitative Benchmarks Deferred Outside Revised Pre-thesis Scope)
- **Branch:** `feature/phase4-module2-viewer`
- **Verified Repository Checkpoint:** Commit `a4be6dc` (`feat(module2): integrate Unity Web viewer into portal`)
- **Last Updated:** 2026-12-14

---

## 1. Research Objectives

Task 4.8 concludes **Phase 4: Module 2 – Graphical Applications** under a **student-approved reduced pre-thesis evaluation scope** focused on theoretical investigation, practical browser functional verification, technology feasibility, and documented limitations (prioritizing completion of the remaining platform prototypes over exhaustive quantitative benchmarking):

1. Verify functional compatibility across the two approved desktop browsers (**Google Chrome `158.0.8127.108`** via the documented **21/21** manual acceptance tests from Task 4.7, and **Microsoft Edge `159.0.4402.55`** via **10/10** student-performed manual functional tests in Task 4.8). **Mozilla Firefox** is formally *Not Tested — outside the approved evaluation scope*, and **Apple Safari** is *Not Tested — unavailable in the current test environment*. Because both tested browsers share the Chromium/Blink/V8 engine, this evaluation does **not** establish compatibility across Gecko or WebKit, and untested browsers are **not** treated as failed or incompatible.
2. Preserve the designed quantitative experimental methodology (isolated-profile cold/warm-cache startup, `requestAnimationFrame` interval sampling, active GPU/canvas auditing, and L1/L2 iframe lifecycle memory checkpoints) as **optional future research material** (*Not Measured — Deferred outside the revised pre-thesis evaluation scope*).
3. Synthesize consolidated Module 2 research findings across Tasks 4.1–4.8 covering implementation feasibility, interaction capabilities, rendering quality, deployment size and compression trade-offs, Web Portal integration, browser compatibility, and known limitations.

---

## 2. Theoretical Foundations

### 2.1. Browser Engines and JavaScript Engines
A web browser pairs a **rendering/layout engine** (DOM, CSS, compositing, WebGL host) with a **JavaScript/WebAssembly engine** (parsing, JIT/tiering, garbage collection, Wasm compilation):
- **Google Chrome & Microsoft Edge:** Blink + **V8** (both Chromium-based, though release versions, defaults, and browser UI/policies can differ).
- **Mozilla Firefox:** Gecko + **SpiderMonkey** (outside approved scope; *Not Tested*).
- **Apple Safari:** WebKit + **JavaScriptCore** (unavailable on Windows; *Not Tested*).

### 2.2. WebGL 2.0 and WebAssembly Compatibility
Unity Web builds compile C# (via IL2CPP) and the C++ engine into `wasm32` bytecode targeting **WebAssembly 2023** (`webWasm2023: 1`) and issue graphics commands via **WebGL 2.0** (aligned with OpenGL ES 3.0 / GLSL ES 3.00). Shader compilation behavior, extension availability, and WebAssembly memory limits remain browser- and driver-dependent.

### 2.3. Browser-Dependent Graphics Drivers and Hardware Acceleration
On Windows, Chromium browsers typically translate WebGL 2.0 through **ANGLE** onto Direct3D 11 and the active GPU driver. On dual-GPU laptops (Intel UHD + NVIDIA RTX), OS graphics policies and the WebGL `powerPreference` hint (`HighPerformance`) influence adapter selection; the active WebGL GPU must be inspected separately per browser rather than inferred from installed hardware.

### 2.4. HTTP Cache, IndexedDB, Cache API, and Unity Data Caching
- **HTTP Cache:** Caches HTTP responses (`.html`, `.loader.js`, `.wasm.unityweb`, etc.) and supports conditional revalidation (`HTTP 304 Not Modified`).
- **IndexedDB & Cache API:** Persistent origin-scoped client storage. With `webGLDataCaching: 1`, Unity caches asset payloads in browser storage independently of the HTTP cache. Clearing only the HTTP cache does not clear Unity's persistent Data Cache.

### 2.5. Document Loading vs. Unity Runtime Initialization
The iframe `load` event and Unity runtime readiness are **distinct readiness conditions** with no universal guaranteed ordering between dynamically injected loader fetching and document `load`. Unity readiness requires fetching `*.loader.js`, reading/decompressing `.framework.js.unityweb`, `.wasm.unityweb`, and `.data.unityweb`, compiling WebAssembly, creating the WebGL 2.0 context, and resolving `createUnityInstance()`. Note that observing `#viewer-status-pill[data-state="ready"]` in the DOM measures **Route-to-observed-Ready Time**, not the exact internal timestamp when the `createUnityInstance()` Promise resolved.

### 2.6. Cold-Cache vs. Warm-Cache Startup
- **Cold-Cache (Module 2 Assets, Localhost):** Starts from an isolated browser profile with an empty Module 2 HTTP cache and empty Unity persistent storage (IndexedDB/Cache API), with HTTP caching **enabled** so the cold run populates the cache for the subsequent warm run. Localhost cold-cache measures loopback/local HTTP serving + JS decompression + Wasm compilation + scene initialization—**not** cold loading of the entire website or remote Internet bandwidth/latency.
- **Warm-Cache (Module 2 Assets, Localhost):** Preserves the cache populated by the paired cold run, closes the previous runtime, and performs a fresh portal initialization (never reusing a retained hidden Unity iframe).

### 2.7. Frame Rate, Frame Interval, Refresh Rate, and Frame Pacing
- **Refresh Rate ($f_{\text{display}}$):** Hardware display scanout rate (`144 Hz`, ~`6.94 ms` per vsync).
- **Frame Interval ($\Delta t_i$):** Elapsed milliseconds between consecutive `requestAnimationFrame` callback timestamps ($t_i - t_{i-1}$).
- **Frame Pacing:** Consistency of $\Delta t_i$. Occasional spikes degrade perceived smoothness even when mean frame rate looks high.

### 2.8. Mean, Median, Percentiles, Variability, and Repeated Measurements
Frame intervals are right-skewed. Reporting **mean**, **median (P50)**, **nearest-rank P95**, **maximum**, **count $> 33.33\text{ ms}$**, and **percentage $> 33.33\text{ ms}$** across **3 repetitions** captures both typical cadence and tail stutters.

### 2.9. JavaScript Heap vs. WebAssembly Linear Memory
- **JS Heap:** Garbage-collected browser JS objects.
- **WebAssembly Linear Memory:** Contiguous `WebAssembly.Memory` backing Unity's C++ and IL2CPP heap (`Initial = 32 MB`, `Max = 2048 MB`, `Geometric` growth). Allocated capacity can remain elevated after internal frees.

### 2.10. Browser Process Memory vs. GPU Memory
- **Tab/Renderer Process Memory** (Task Manager *Memory footprint*) captures OS-level process memory across JS, Wasm, and browser overhead.
- **Browser-Wide GPU Process Memory** (Task Manager *GPU Process*) is an aggregate browser indicator, **not** isolated per-tab VRAM. Standard WebGL 2.0 exposes no portable VRAM query.

### 2.11. DPR, Canvas Backing Resolution, URP Render Scale, and MSAA
Unity's default `matchWebGLToCanvasSize` synchronizes `<canvas>` CSS dimensions and backing resolution with `window.devicePixelRatio` (`1.25` expected at 125% Windows scaling / 100% zoom). While `Mobile_RPAsset.asset` configures `Render Scale = 1.0` and `MSAA = 2x`, internal URP offscreen render-target dimensions and effective hardware MSAA sample counts are **not** directly proved by `canvas.width` or `GL_SAMPLES` alone.

### 2.12. Hidden Iframe Retention, Document Replacement, Cooperative `Quit()`, GC, and BFCache
- **Hidden Iframe (`#/module2` -> `#/`):** Retains the shared iframe and Unity runtime in memory.
- **Document Replacement (`#/module2` -> `#/module1`):** Navigates `#module-iframe` to a new document, which on non-persisted `pagehide` attempts cooperative `Quit().catch(() => {})`. Browsers do **not** guarantee that `pagehide` callbacks or asynchronous `Quit()` promises complete before teardown, nor do they guarantee immediate memory reclamation.
- **BFCache:** Back/Forward Cache (`event.persisted === true`), distinct from same-document hash routing.

### 2.13. Benchmark Measurement Overhead and Limitations
Open DevTools panels, Network logging, and JS sampling add CPU/memory overhead. Profiling setup must remain identical across comparable trials.

---

## 3. Test Environment (Verified Non-Destructive Audit)

Audited on `2026-12-14` without installing new software or collecting personal/account identifiers:

| Component | Verified Observed Value |
|---|---|
| **Operating System** | Microsoft Windows 11 Home, DisplayVersion `26H2`, Version `10.0.26300`, Build `26300.10251` |
| **CPU** | 11th Gen Intel(R) Core(TM) i5-11400H @ 2.70 GHz (`6` cores, `12` logical processors) |
| **Installed Physical RAM** | `23.78 GiB` (`25,538,387,968` bytes — 24 GB installed) |
| **Installed GPU 1 (Integrated)** | `Intel(R) UHD Graphics`, Driver `30.0.100.9864` (drives `1920 × 1080 @ 144 Hz` panel) |
| **Installed GPU 2 (Discrete)** | `NVIDIA GeForce RTX 3050 Ti Laptop GPU`, Driver `32.0.16.1692` |
| **Active WebGL GPU Adapter** | *Not Measured — Deferred outside the revised pre-thesis evaluation scope* (do **not** infer from hardware list) |
| **Display Resolution & Refresh** | `1920 × 1080` @ `144 Hz` |
| **Display Scaling (Windows)** | `125%` (`AppliedDPI: 120`; expected `devicePixelRatio = 1.25` at 100% browser zoom) |
| **Active Power Scheme** | `Balanced` (`381b4222-f694-41f0-9685-ff5bb260df2e`) — keep unchanged |
| **Google Chrome** | **Installed** — `158.0.8127.108` (`C:\Program Files\Google\Chrome\Application\chrome.exe`) |
| **Microsoft Edge** | **Installed** — `159.0.4402.55` (`C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe`) |
| **Mozilla Firefox** | **Not Tested** *(Not installed — outside the approved experimental scope; not treated as failed or incompatible)* |
| **Apple Safari** | **Not Tested** *(Unavailable in the current Windows test environment; not treated as failed or incompatible)* |
| **Python / Node.js** | `Python 3.14.4` / `Node.js v24.14.1` |
| **External Automation Tools** | Playwright CLI, Puppeteer, ChromeDriver: **Not globally installed** |
| **Unity & Web Build Baseline** | Unity `6000.6.3f1`, URP `17.6.0`, Input System `1.20.0`, WebGL 2.0, Gzip + Decompression Fallback |

---

## 4. Accepted Application Baseline (Independently Verified)

Verified on `2026-12-14` at commit `a4be6dc`:

- **Integrated Route:** `#/module2` (`./modules/module2-graphical-application/index.html`)
- **Distribution Size:** `17` files, **`45,286,239` bytes (`43.188 MiB` / `45.286 MB`)**
- **Unity Build Configuration:** IL2CPP, WebGL 2.0, Linear color space, `Mobile_RPAsset` (`Forward`), `Render Scale = 1.0`, configured `MSAA = 2x`, HDR enabled, Gzip + Decompression Fallback, Data Caching enabled, Native Multithreading disabled, WebAssembly 2023 enabled, `Initial = 32 MB`, `Max = 2048 MB`, `Geometric` growth.
- **Four `Build/` Runtime Artifacts (SHA-256 Verified — 4/4 MATCH):**
  - `experiment-render-scale-1-msaa-2x.data.unityweb` (`35,238,989` B): `860D7544CFE88CDC721E89781924625DA442BBB15CE928D29BE8ECC91F36716A`
  - `experiment-render-scale-1-msaa-2x.framework.js.unityweb` (`74,512` B): `EE52CBB3B2EA36D094F3A93AD50DE008212F72783C12BA9A64E598D1FD73985F`
  - `experiment-render-scale-1-msaa-2x.loader.js` (`48,779` B): `08AE6B457EE2772C6780A2C13B154FF6F0339527F180C4977023118471B384DD`
  - `experiment-render-scale-1-msaa-2x.wasm.unityweb` (`9,885,252` B): `95269C592E99CB4178D36E41828B638FCE32D6F0DB10604B90D86C11253033BE`

---

## 5. Experimental Controls and Methodology *(Optional Future Methodology — Not Executed in Task 4.8)*

1. **Constant Build & Host:** Accepted `modules/module2-graphical-application/` served via `python -m http.server 8001 --bind 127.0.0.1` on the audited Windows 11 laptop.
2. **Unchanged System Settings:** Do **not** alter Windows graphics preferences, NVIDIA Control Panel settings, power mode (`Balanced`), browser hardware acceleration, or application rendering settings.
3. **Browser Display State:** Browser zoom `100%`, consistent maximized desktop window, Sidebar Expanded for primary benchmarks, one active Unity tab only, minimal background load.
4. **Reproducible Trial Reset (Without Adding a Camera-Reset Feature):** Before each rendering trial, click the portal's **`Reload module`** button (or `F5` on `#/module2`), wait for `WebGL 2.0 Ready`, and run the rAF sampler's **5-second preparation countdown** as warm-up. This deterministically restores the default camera pose and `Original White`.
5. **Consistent Profiling Setup:** Keep DevTools configuration identical across comparable trials.

---

## 6. Measurement Tools and Their Limitations *(Optional Future Methodology — Not Executed in Task 4.8)*

### 6.1. Startup Timing
- **Primary Method:** Temporary DevTools Console snippet (Section 18.1) executed in the **parent portal document** on `#/` (Overview) before triggering `#/module2`. Reports **`Route-to-observed-Ready Time` (ms)** alongside DevTools Network transfer evidence (`200`/`304`, transferred bytes).
- **Boundary Honesty:** DOM observation of `#viewer-status-pill[data-state="ready"]` occurs shortly after `createUnityInstance()` resolves and updates the DOM—it is **not** claimed to be the exact internal Promise resolution timestamp. Standalone startup timing is optional.

### 6.2. Frame Timing
- **Primary Method:** Temporary DevTools Console `requestAnimationFrame` sampler (Section 18.3) run inside the `module-iframe` context for 30 s after a 5 s countdown, supplemented by Chrome/Edge DevTools Performance / Frame Rendering Stats for qualitative inspection.
- **Boundary Honesty:** Browser `requestAnimationFrame` cadence measures main-thread callback spacing, **never** verified Unity Engine FPS or isolated GPU execution time.

### 6.3. Runtime Memory
- **Tools:** Browser Task Manager (`Shift + Esc`) for **Tab/Renderer Process Memory footprint** and browser-wide **GPU Process Memory**; Chromium `performance.memory.usedJSHeapSize` (if exposed) strictly as **JS Heap**. Private WASM internals are not scraped; unavailable WASM/VRAM metrics are recorded as `N/A`. Never force manual GC (`gc()`).

### 6.4. Temporary Instrumentation Policy
All snippets run strictly from DevTools Console/Snippets—zero changes to repository source or `Build/` files.

---

## 7. Browser Compatibility Test Matrix

Approved scope: **Google Chrome** (host-audited version `158.0.8127.108`; **21/21** manual acceptance tests reused from [Task 4.7](./task4.7-web-portal-integration.md) — **not** newly executed Task 4.8 trials) and **Microsoft Edge** (host-audited version `159.0.4402.55`; **10/10** student-performed manual functional tests executed in Task 4.8). **Mozilla Firefox** (*Not Tested — outside approved evaluation scope*) and **Apple Safari** (*Not Tested — unavailable in the current test environment*) are not treated as failed or incompatible. *(Browser versions reflect the local environment audit rather than independently captured test-session user-agent logs.)*

| # | Compatibility Test Area | Chrome (Task 4.7 Reuse) | Edge (Task 4.8 Manual) | Firefox | Safari |
|---:|---|---|---|---|---|
| 1 | Module 2 initialization (`#/module2`) | **Passed** *(Task 4.7 #1–#3)* | **Passed** *(Edge #1)* | Not Tested | Not Tested |
| 2 | PC case, texture, lighting, glass & RGB rendering | **Passed** *(Task 4.7 #7)* | **Passed** *(Edge #2)* | Not Tested | Not Tested |
| 3 | Orbit camera (360° yaw & clamped pitch) | **Passed** *(Task 4.7 #8)* | **Passed** *(Edge #3)* | Not Tested | Not Tested |
| 4 | Bounded zoom (`0.45`–`2.5`) & floor protection | **Passed** *(Task 4.7 #8)* | **Passed** *(Edge #4)* | Not Tested | Not Tested |
| 5 | Five chassis color presets & `Original White` | **Passed** *(Task 4.7 #9)* | **Passed** *(Edge #5)* | Not Tested | Not Tested |
| 6 | Customization panel & camera input isolation | **Passed** *(Task 4.7 #10)* | **Passed** *(Edge #6)* | Not Tested | Not Tested |
| 7 | Fullscreen & responsive layout | **Passed** *(Task 4.7 #5–#6, #21)* | **Passed** *(Edge #7)* | Not Tested | Not Tested |
| 8 | Navigation between Overview (`#/`), Module 1 (`#/module1`) & Module 2 (`#/module2`) | **Passed** *(Task 4.7 #2, #12–#13, #15)* | **Passed** *(Edge #8)* | Not Tested | Not Tested |
| 9 | Module reload (`Reload module`) | **Passed** *(Task 4.7 #14)* | **Passed** *(Edge #9)* | Not Tested | Not Tested |
| 10 | Console & Network (no function-blocking errors) | **Passed** *(Task 4.7 #18)* | **Passed** *(Edge #10)* | Not Tested | Not Tested |

> **Scope & Evidence Qualification:**
> - All Chrome and Edge entries reflect **student-performed manual browser checks**, not agent-executed automated tests.
> - Additional Chrome checks documented in [Task 4.7](./task4.7-web-portal-integration.md) (standalone mode, loader-failure Retry, long error wrapping, asset attribution, and student-reported BFCache restoration without independently captured `PageTransitionEvent.persisted` logs) are **not** extrapolated to Edge beyond Edge's 10 confirmed checks above.
> - Previously documented non-blocking Unity warnings (`Content-Encoding: gzip` advisory, `AudioContext` autoplay notice, URP `GaussianDepthOfField`/`BokehDepthOfField`/`PaniniProjection`/`FSR` shader warnings) remain documented.

---

## 8. Cold-Cache and Warm-Cache Methodology (Isolated Profiles) *(Optional Future Methodology — Not Executed in Task 4.8)*

Run **3 independent Cold/Warm pairs per browser** (**12** total startup trials) using fresh temporary browser profiles outside the repository so personal browser profiles and unrelated browsing data are **never** touched:

### 8.1. Creating & Launching Isolated Profiles (Windows PowerShell)

```powershell
# Create temporary profile root outside the repository
New-Item -ItemType Directory -Force "D:\Dev\Workspace_code\tmp-browser-profiles" | Out-Null

# Chrome Pair 1 (repeat with chrome-pair2, chrome-pair3 for Pairs 2 and 3)
& "C:\Program Files\Google\Chrome\Application\chrome.exe" `
  --user-data-dir="D:\Dev\Workspace_code\tmp-browser-profiles\chrome-pair1" `
  --no-first-run "http://127.0.0.1:8001/"

# Edge Pair 1 (repeat with edge-pair2, edge-pair3 for Pairs 2 and 3)
& "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" `
  --user-data-dir="D:\Dev\Workspace_code\tmp-browser-profiles\edge-pair1" `
  --no-first-run "http://127.0.0.1:8001/"
```

### 8.2. Per-Pair Procedure (Keep HTTP Caching Enabled Throughout)

1. **Cold Trial (Empty Module 2 Cache & Unity Storage):**
   - Launch the fresh isolated profile directly to `http://127.0.0.1:8001/` (Overview — do **not** open `#/module2` beforehand).
   - Open DevTools -> **Network** -> confirm **Disable cache** is **UNCHECKED** (so the cold run populates both HTTP cache and Unity IndexedDB/Cache Storage for the warm run).
   - Switch to DevTools **Console** (top-level portal context) and run the Startup Timing Snippet (Section 18.1), which navigates to `#/module2` and logs `Route-to-observed-Ready Time (ms)`.
   - Record elapsed time, HTTP statuses (`200`), and Network transferred bytes.
2. **Warm Trial (Preserved Cache, Fresh Portal Initialization):**
   - Preserve the profile's cache; **close the current tab** (or close and relaunch the same `--user-data-dir` profile) so no hidden Unity iframe is retained.
   - Open a fresh tab to `http://127.0.0.1:8001/` (Overview), confirm **Disable cache** remains **UNCHECKED**, and run the Startup Timing Snippet (Section 18.1) again.
   - Record elapsed time, observed cache reuse (`HTTP 304` / memory or disk cache / IndexedDB revalidation), and transferred bytes.
3. Close the isolated browser window completely before starting the next pair (`pair2`, `pair3`).

> **Scope Clarification:** This protocol measures **Module 2 asset startup over localhost** (portal shell is already loaded on Overview before timing starts), not cold loading of the entire website or remote Internet deployment performance.

---

## 9. Rendering Benchmark Scenarios *(Optional Future Methodology — Not Executed in Task 4.8)*

Each scenario runs for **30 seconds** after a **5-second preparation countdown** following a clean reset (`Reload module` -> `WebGL 2.0 Ready`, default camera pose, `Original White`), with **3 repetitions** per scenario × 2 browsers (**18** individual trials):

- **S1 — Idle Viewer (30 s):** No pointer or keyboard input; camera stationary.
- **S2 — Repeated Orbit Interaction (30 s):** Steady manual left-button 360° horizontal orbit sweeps with gentle pitch variations *(manual input variability caveat recorded)*.
- **S3 — Zoom & Material Customization (30 s):** Standardized cycle: zoom toward `0.45`, click through all 5 presets (`Graphite Black` -> `Titanium Gray` -> `Midnight Blue` -> `Crimson Red` -> `Original White`), zoom toward `2.5`, repeat smoothly for 30 s.

---

## 10. Frame Timing Calculation Methods *(Optional Future Methodology — Not Executed in Task 4.8)*

In the Section 18.3 rAF sampler, the **first `requestAnimationFrame` callback timestamp** $t_0$ after the 5-second countdown establishes the baseline (excluding the initial wait before the first callback). For consecutive callbacks $t_1, t_2, \dots, t_N$ until $t_N - t_0 \ge 30000\text{ ms}$, compute $N$ intervals $\Delta t_i = t_i - t_{i-1}$ ($i = 1 \dots N$):

- **Actual Sampling Duration:** $D = t_N - t_0$ (ms)
- **Interval Count:** $N$
- **Mean Frame Interval:** $\bar{\Delta t} = \frac{1}{N} \sum_{i=1}^{N} \Delta t_i$ (ms)
- **Mean Browser rAF Rate:** $f_{\text{rAF}} = \frac{1000}{\bar{\Delta t}}$ (Hz — *browser callback rate, not verified Unity Engine FPS or GPU time*)
- **Median (P50):** With sorted intervals $\Delta t_{(1)} \le \dots \le \Delta t_{(N)}$, $\Delta t_{((N+1)/2)}$ if $N$ odd, or $\frac{1}{2}(\Delta t_{(N/2)} + \Delta t_{(N/2+1)})$ if $N$ even.
- **Nearest-Rank P95:** $\Delta t_{(\lceil 0.95 \cdot N \rceil)}$ (1-based rank, i.e. 0-based index `Math.ceil(0.95 * N) - 1`).
- **Maximum Interval:** $\Delta t_{(N)}$ (ms)
- **Count $> 33.33\text{ ms}$:** $C_{>33.33} = |\{ i : \Delta t_i > 33.33 \}|$
- **Percentage $> 33.33\text{ ms}$:** $P_{>33.33} = \frac{C_{>33.33}}{N} \times 100\%$

Any trial where `document.hidden` becomes `true` (tab switch/minimize) is **invalidated** and discarded.

---

## 11. Runtime Memory Measurement Approach *(Optional Future Methodology — Not Executed in Task 4.8)*

Conduct detailed memory measurements on **Chrome** (Edge optional) using Browser Task Manager (`Shift + Esc`) after a consistent **5-second stabilization interval** at every checkpoint:
- **Tab / Renderer Process Memory (MB):** Task Manager *Memory footprint* for the portal tab.
- **Browser-Wide GPU Process Memory (MB):** Task Manager *GPU Process* (aggregate across browser, not per-tab VRAM).
- **JS Heap (MB):** `performance.memory.usedJSHeapSize / 1048576` if exposed in Chromium (strictly JS heap, not WASM linear memory).
- **WASM Memory:** Recorded as `N/A` unless cleanly exposed without scraping private Unity internals. Never force manual GC or claim immediate memory reclamation.

---

## 12. Canvas Resolution and DPR Investigation *(Optional Future Methodology — Not Executed in Task 4.8)*

Run the Section 18.2 inspection snippet in **Chrome** and **Edge** separately (after confirming `#viewer-status-pill[data-state="ready"]`) at `100%` browser zoom, Windows `125%` scaling, for both Sidebar Expanded and Sidebar Collapsed (**4** inspections). Record DPR, CSS dimensions, canvas backing dimensions (`canvas.width × height`), WebGL drawing-buffer dimensions (`gl.drawingBufferWidth × drawingBufferHeight`), WebGL version, active renderer, and vendor without creating a second context or altering rendering state. Do **not** infer effective URP MSAA sample counts from `GL_SAMPLES` alone.

---

## 13. Iframe Lifecycle Experiments *(Optional Future Methodology — Not Executed in Task 4.8)*

Preserve `js/router.js` unchanged. Use a consistent **5-second stabilization wait** before reading memory at every checkpoint:

- **Experiment L1 — Hidden Iframe Retention (Chrome, 10 cycles):**
  - Sequence per cycle: `#/module2` -> `#/` (Overview, iframe hidden) -> `#/module2`.
  - Checkpoints: `C0` (baseline on `#/module2` Ready + 5 s), plus intermediate **Overview (hidden)** and **Return (`#/module2`)** readings at cycles **C1, C5, C10** (`7` measurement rows).
- **Experiment L2 — Document Replacement & Reinitialization (Chrome, 10 cycles):**
  - Sequence per cycle: `#/module2` -> `#/module1` (replaces iframe document) -> `#/module2` (wait Ready).
  - Checkpoints: `C0` (baseline on `#/module2` Ready + 5 s), plus intermediate **Module 1 (replaced)** and **Return (`#/module2` Ready)** readings at cycles **C1, C5, C10**, plus post-run **C10 + 15 s** stabilization (`8` measurement rows).

---

## 14. Functional Stability Verification *(Optional Future Methodology — Not Executed in Task 4.8)*

5 consecutive `Reload module` clicks on `#/module2` (waiting for Ready each time) plus rapid `#/module2` -> `#/module1` -> `#/` -> `#/module2` switching to verify zero stuck overlays, zero duplicate iframes, and zero unhandled exceptions.

---

## 15. Raw Measurement Tables (Deferred Quantitative Methodology — Optional Future Work)

> **Revised Scope Notice:** Under the student-approved reduced pre-thesis evaluation scope, all quantitative experiments below (4 GPU/canvas inspections, 12 startup trials across 6 isolated profiles, 18 rAF frame timing trials, and 20 L1/L2 lifecycle stress cycles with 15 memory checkpoints) are **Not Measured — Deferred outside the revised pre-thesis evaluation scope**. The structured tables and Section 18 snippets are preserved as optional future graduation-thesis methodology.

### 15.1. Active GPU & Canvas Resolution Audit (4 Rows — Deferred)

| # | Browser | Sidebar | DPR | CSS (`W × H`) | Backing (`W × H`) | Drawing Buffer (`W × H`) | WebGL Version | Active Renderer | Vendor | Status |
|---:|---|---|---:|---|---|---|---|---|---|---|
| 1 | Chrome `158` | Expanded | — | — | — | — | — | — | — | Not Measured — Deferred |
| 2 | Chrome `158` | Collapsed | — | — | — | — | — | — | — | Not Measured — Deferred |
| 3 | Edge `159` | Expanded | — | — | — | — | — | — | — | Not Measured — Deferred |
| 4 | Edge `159` | Collapsed | — | — | — | — | — | — | — | Not Measured — Deferred |

### 15.2. Cold-Cache & Warm-Cache Startup Timing (12 Trials — Deferred)

| # | Browser | Pair | Mode | Route-to-Observed-Ready (ms) | Transferred Bytes | `.data` Status | `.wasm` Status | Status |
|---:|---|---:|---|---:|---:|---|---|---|
| 1–6 | Chrome `158` | 1–3 | Cold / Warm | — | — | — | — | Not Measured — Deferred outside revised pre-thesis scope |
| 7–12 | Edge `159` | 1–3 | Cold / Warm | — | — | — | — | Not Measured — Deferred outside revised pre-thesis scope |

### 15.3. Rendering Frame-Callback Timing (18 Trials — Deferred)

| # | Browser | Scenarios & Repetitions | Metrics (`Duration`, `N`, `Mean rAF`, `Mean/Median/P95/Max ms`, `>33.33 ms`) | Status |
|---:|---|---|---|---|
| 1–9 | Chrome `158` | S1 Idle, S2 Orbit, S3 Zoom+Mat (3 reps each) | — | Not Measured — Deferred outside revised pre-thesis scope |
| 10–18 | Edge `159` | S1 Idle, S2 Orbit, S3 Zoom+Mat (3 reps each) | — | Not Measured — Deferred outside revised pre-thesis scope |

### 15.4. Iframe Lifecycle & Memory Checkpoints (20 Cycles / 15 Checkpoints — Deferred)

| Browser | Experiment | Checkpoints | Metrics (`Tab Mem`, `GPU Process`, `JS Heap`, `WASM Mem`) | Status |
|---|---|---|---|---|
| Chrome `158` | L1 Hidden (10 cycles) | `C0`, `C1/C5/C10-Overview`, `C1/C5/C10-Return` (7 rows) | — | Not Measured — Deferred outside revised pre-thesis scope |
| Chrome `158` | L2 Replace (10 cycles) | `C0`, `C1/C5/C10-Mod1`, `C1/C5/C10-Return`, `C10+15s` (8 rows) | — | Not Measured — Deferred outside revised pre-thesis scope |

---

## 16. Consolidated Module 2 Research Results and Discussion (Tasks 4.1–4.8)

### 16.1. Implementation Feasibility
Module 2 demonstrates that an interactive 3D product configurator authored in **Unity `6000.6.3f1`** and **C#** with **URP `17.6.0`** and **Input System `1.20.0`** can be compiled Ahead-of-Time via **IL2CPP + Emscripten** into **WebAssembly 2023** and **WebGL 2.0**, served over plain static HTTP (`python -m http.server`) without custom backend services or custom response headers, and embedded cleanly into a vanilla HTML5/CSS3/JavaScript portal (`#/module2`). Within the tested Windows 11 Chromium environment, all core functional requirements (`FR-M2-01` through `FR-M2-04`) operated reliably.

### 16.2. Interaction Capabilities
All planned inspection and customization features were implemented and verified in both Unity Editor Play Mode and browser testing:
- **360° Horizontal Orbit & Clamped Vertical Pitch (`FR-M2-02`):** Spherical-coordinate camera controller (`OrbitCameraController.cs`) with pole protection (`-80°` to `+80°`), exponential smoothing, and dynamic floor clearance (`floorY = 0`, `clearance = 0.05`).
- **Bounded Mouse-Wheel Zoom (`FR-M2-03`):** Multiplicative dolly zoom (`0.45`–`2.5` world units, constant `45°` FOV) with fail-closed conservative product bounding-sphere clearance.
- **Real-Time PBR Chassis Color Customization (`FR-M2-04`):** Five presets (`Original White`, `Graphite Black`, `Titanium Gray`, `Midnight Blue`, `Crimson Red`) updating only the 8 verified `M_ChassisShell.mat` slots via a single managed runtime clone (`Prethesis/URP Lit Double Sided`), preserving non-target hardware/glass/RGB materials and restoring original `_BaseColor` on `Original White`.
- **UI/Camera Input Isolation:** Live `EventSystem.RaycastAll` filtering prevents clicks and scrolls on the center-left `320 × 380` customization panel from moving the camera.

### 16.3. Rendering Evaluation
Qualitative visual inspection across Tasks 4.2 and 4.6 confirmed that the imported PC case (`1,032,815` instanced triangles, `10/10` restored texture materials across `27/27` slots, tempered glass, studio lighting, RGB emission, and custom double-sided shader) rendered coherently in WebGL 2.0 under `Mobile_RPAsset` (`Forward`, `HDR = On`, `Neutral` Tonemapping, `Bloom = 0.18`). Increasing `Render Scale` (`0.8` -> `1.0`) and configuring `MSAA = 2x` improved perceived sharpness of internal hardware details and geometric edges at negligible package-size cost (`+325` bytes). These are **configured rendering settings** and **qualitative visual observations**—effective hardware MSAA sample counts, GPU timings, and quantitative optimality were **not** measured.

### 16.4. Deployment Size and Compression Trade-offs
Verified Task 4.6 staging measurements ([task4.6-unity-web-build.md](./task4.6-unity-web-build.md)):

| Build Configuration | Stored Size (Bytes) | Stored Size (MiB) |
|---|---:|---:|
| Brotli without Decompression Fallback | `33,141,144` | `31.606` |
| Gzip with Decompression Fallback baseline | `45,267,844` | `43.171` |
| Render Scale `1.0` experiment | `45,267,903` | `43.171` |
| Render Scale `1.0` + configured MSAA `2x` *(Selected)* | `45,268,169` | `43.171` |

The `+12,126,700`-byte (`+36.59%`) difference between the Brotli and Gzip baselines reflects a change in **both** compression format and Decompression Fallback configuration, so it is not attributed solely to the compression algorithm. Selecting **Gzip + Decompression Fallback** (`43.171 MiB`, largest file `33.607 MiB` < GitHub's `50 MiB` warning / `100 MiB` hard limit) was verified locally on `python -m http.server` without custom `Content-Encoding` or `COOP`/`COEP` headers, and is **expected** to remain compatible with standard GitHub Pages static hosting (production GitHub Pages deployment and response headers remain unverified until **Phase 8**).

### 16.5. Portal Integration
Task 4.7 integrated the exported build into `#/module2` by reusing the existing hash router (`js/router.js`) and single shared `#module-iframe` while customizing only `modules/module2-graphical-application/index.html`, `TemplateData/style.css`, and Module 2–scoped iframe min-heights in `css/main.css`:
- Responsive dark scientific shell aligned with `DESIGN.md`, real Unity `onProgress` bar, loader/runtime error recovery with `Retry`, fullscreen access, relative paths, BFCache-aware `pagehide`/`pageshow` handling, visible CC BY 4.0 attribution, and standalone compatibility.
- **Distribution Size Impact:** Grew from `45,268,169` bytes (Task 4.6) to **`45,286,239` bytes** (`43.188 MiB`, net **`+18,070` bytes** / ~`17.65 KiB` / ~`+0.0399%`) without rebuilding Unity or altering any of the four compiled `Build/` artifacts (`4/4` SHA-256 matches).

### 16.6. Browser Evaluation
Student-performed manual acceptance testing confirmed **21/21** criteria on **Google Chrome** (Task 4.7) and **10/10** core functional criteria on **Microsoft Edge** (Task 4.8). These results confirm functional feasibility on Windows 11 Chromium browsers; no relative performance superiority between Chrome and Edge is claimed in the absence of quantitative benchmarks.

### 16.7. Strengths and Trade-offs
- **Strengths:** Unity provides integrated 3D scene authoring, URP PBR material/lighting pipelines, FBX asset import workflows, and built-in camera/UI/input subsystems suited for interactive product configurators.
- **Measured Prototype Distribution Comparison:** Module 2's distribution (`17` files, `45,286,239` bytes / `43.188 MiB`) is approximately **187.8 times as large** on disk as Module 1's distribution (`modules/module1-webgl/`: `7` files, `241,091` bytes / `235.44 KiB`). Because the two prototypes differ in 3D assets (an imported `1.03M`-triangle FBX with 15 textures vs. a procedural low-poly mesh), geometry complexity, rendering architecture (URP PBR vs. custom minimal shaders), and runtime dependencies, this is a **descriptive prototype-level comparison**, not a controlled measurement of Unity engine overhead alone.
- **Conceptual & Practical Trade-offs:** Engine-backed Web builds introduce WebAssembly/JS decompression startup requirements *(conceptual trade-off; not quantitatively timed here)*, static-hosting compression considerations, desktop-oriented mouse input constraints, and iframe lifecycle/memory retention caveats when navigating single-page portals.

---

## 17. Threats to Validity, Known Limitations, and Future Research

1. **Chromium-Only Browser Evaluation:** Only Chrome and Edge (both Chromium/Blink/V8) were tested; Mozilla Firefox (Gecko) and Apple Safari (WebKit) remain *Not Tested*.
2. **No Quantitative Performance or Memory Profiling:** Cross-browser FPS/frame-time comparisons, controlled cold/warm startup benchmarks, runtime WASM heap/GPU memory measurements, and repeated lifecycle stress tests were **deferred outside the revised pre-thesis scope** (protocols preserved in Sections 8–15 & 18 for potential graduation-thesis research).
3. **Desktop-Oriented Mouse Controls:** Touch camera controls are not implemented.
4. **Minor Visual Softness & Aliasing:** Unity customization-panel text appears slightly soft at smaller embedded viewport sizes, and some geometric edges/shadows show visible aliasing.
5. **Persistent Non-Blocking Unity Warnings:** Documented URP post-processing shader warnings, `Content-Encoding: gzip` advisory, and `AudioContext` autoplay notice remain present.
6. **Localhost vs. Production Deployment:** All browser tests ran on `http://127.0.0.1:8001`; live GitHub Pages deployment and HTTP response headers remain unverified until **Phase 8**.
7. **Synthetic Validation Distinction:** Section 18 snippet syntax and synthetic Node.js tests verified script correctness only—they are **not** Unity runtime benchmark results.

---

## 18. Hands-on Learning Instructions (Temporary DevTools Snippets) *(Optional Future Methodology — Not Executed in Task 4.8)*

Run these **temporary, read-only** snippets in DevTools Console during testing—never commit them into repository source files.

### 18.1. Startup Timing Snippet (Run in Parent Portal Document on `#/` Overview)

```javascript
((timeoutMs = 60000) => {
  if (window.__task48StartupActive) {
    console.warn("[Task 4.8] Startup measurement is already running.");
    return;
  }
  const hash = window.location.hash || "#/";
  if (hash !== "#/" && hash !== "#") {
    console.error("[Task 4.8] Navigate to Overview (#/) before starting.");
    return;
  }
  const iframe = document.getElementById("module-iframe");
  if (!iframe) {
    console.error("[Task 4.8] #module-iframe not found.");
    return;
  }
  // Reject if Module 2 is already loaded and Ready in the shared iframe.
  try {
    const existingPill = iframe.contentDocument?.getElementById("viewer-status-pill");
    if (existingPill && existingPill.getAttribute("data-state") === "ready") {
      console.error("[Task 4.8] Retained Module 2 Ready instance detected. Use a fresh tab/profile.");
      return;
    }
  } catch (_e) {}

  window.__task48StartupActive = true;
  const previousDoc = (() => { try { return iframe.contentDocument; } catch (_e) { return null; } })();
  let observer = null;
  let timerId = 0;
  let finished = false;

  function cleanup() {
    window.__task48StartupActive = false;
    iframe.removeEventListener("load", onIframeLoad);
    if (observer) { observer.disconnect(); observer = null; }
    if (timerId) { clearTimeout(timerId); timerId = 0; }
  }

  function finish(status, detail) {
    if (finished) return;
    finished = true;
    const elapsedMs = +(performance.now() - t0).toFixed(2);
    cleanup();
    const result = { status, routeToObservedReadyMs: elapsedMs, detail };
    window.__task48LastStartupResult = result;
    console.table(result);
  }

  function attachToDoc(doc) {
    const pill = doc && doc.getElementById("viewer-status-pill");
    if (!pill) {
      finish("error", "Loaded iframe document does not contain #viewer-status-pill.");
      return;
    }
    const checkState = () => {
      const state = pill.getAttribute("data-state");
      if (state === "ready") finish("ready", "Observed #viewer-status-pill[data-state='ready']");
      else if (state === "error") finish("error", "Observed #viewer-status-pill[data-state='error']");
    };
    checkState();
    if (!finished) {
      observer = new MutationObserver(checkState);
      observer.observe(pill, { attributes: true, attributeFilter: ["data-state"] });
    }
  }

  function onIframeLoad() {
    if (finished) return;
    let doc = null;
    try { doc = iframe.contentDocument; } catch (_e) {}
    if (!doc || doc === previousDoc) return; // Reject stale outgoing document
    if (!String(doc.location?.pathname || "").includes("module2-graphical-application")) return;
    attachToDoc(doc);
  }

  timerId = setTimeout(() => finish("timeout", "Timed out after " + timeoutMs + " ms"), timeoutMs);
  iframe.addEventListener("load", onIframeLoad);

  const t0 = performance.now();
  window.location.hash = "#/module2";
  console.log("[Task 4.8] Started Route-to-observed-Ready timer and navigated to #/module2...");
})();
```

### 18.2. GPU & Canvas Inspection Snippet (Run in `module-iframe` Context After Ready)

```javascript
(() => {
  const pill = document.getElementById("viewer-status-pill");
  if (!pill || pill.getAttribute("data-state") !== "ready") {
    console.error("[Task 4.8] Wait until #viewer-status-pill is 'ready' before inspecting.");
    return;
  }
  const c = document.getElementById("unity-canvas");
  if (!c) {
    console.error("[Task 4.8] #unity-canvas not found.");
    return;
  }
  // When Unity's WebGL 2.0 context is already active, getContext('webgl2') returns the
  // existing context without creating a new one or altering rendering state.
  const gl = c.getContext("webgl2");
  if (!gl) {
    console.table({
      dpr: window.devicePixelRatio ?? "N/A",
      cssWidth: c.clientWidth,
      cssHeight: c.clientHeight,
      backingWidth: c.width,
      backingHeight: c.height,
      drawingBufferWidth: "N/A",
      drawingBufferHeight: "N/A",
      webglVersion: "N/A",
      activeRenderer: "N/A",
      vendor: "N/A",
    });
    return;
  }
  const dbg = gl.getExtension("WEBGL_debug_renderer_info");
  const info = {
    dpr: window.devicePixelRatio ?? "N/A",
    cssWidth: c.clientWidth,
    cssHeight: c.clientHeight,
    backingWidth: c.width,
    backingHeight: c.height,
    drawingBufferWidth: gl.drawingBufferWidth ?? "N/A",
    drawingBufferHeight: gl.drawingBufferHeight ?? "N/A",
    webglVersion: gl.getParameter(gl.VERSION) || "N/A",
    activeRenderer: (dbg && gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL)) || gl.getParameter(gl.RENDERER) || "N/A",
    vendor: (dbg && gl.getParameter(dbg.UNMASKED_VENDOR_WEBGL)) || gl.getParameter(gl.VENDOR) || "N/A",
  };
  window.__task48LastGpuAudit = info;
  console.table(info);
})();
```

### 18.3. Corrected 30-Second Browser `requestAnimationFrame` Sampler (Run in `module-iframe` Context)

```javascript
((durationMs = 30000, countdownSec = 5) => {
  if (window.__task48RafActive) {
    console.warn("[Task 4.8] A rAF sampler is already active.");
    return;
  }
  window.__task48RafActive = true;

  let rafId = 0;
  let countdownTimer = 0;
  let firstTs = null;
  let prevTs = null;
  const deltas = [];
  let invalidated = false;

  function cleanup() {
    window.__task48RafActive = false;
    if (rafId) { cancelAnimationFrame(rafId); rafId = 0; }
    if (countdownTimer) { clearInterval(countdownTimer); countdownTimer = 0; }
    document.removeEventListener("visibilitychange", onVisibilityChange);
  }

  function onVisibilityChange() {
    if (document.hidden) {
      invalidated = true;
      cleanup();
      console.error("[Task 4.8] Trial INVALIDATED: document became hidden during countdown/sampling.");
    }
  }

  function summarize(lastTs) {
    const n = deltas.length;
    if (n === 0) {
      console.error("[Task 4.8] No intervals recorded.");
      return;
    }
    const sorted = [...deltas].sort((a, b) => a - b);
    const actualDurationMs = lastTs - firstTs;
    const meanMs = deltas.reduce((s, v) => s + v, 0) / n;
    const medianMs = n % 2 === 1 ? sorted[(n - 1) / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2;
    const p95Ms = sorted[Math.min(n - 1, Math.ceil(0.95 * n) - 1)];
    const maxMs = sorted[n - 1];
    const over33Count = deltas.filter((d) => d > 33.33).length;
    const over33Pct = (over33Count / n) * 100;
    const summary = {
      actualDurationMs: +actualDurationMs.toFixed(2),
      intervalCount: n,
      meanRafRateHz: +(1000 / meanMs).toFixed(2),
      meanMs: +meanMs.toFixed(2),
      medianMs: +medianMs.toFixed(2),
      p95NearestRankMs: +p95Ms.toFixed(2),
      maxMs: +maxMs.toFixed(2),
      over33_33msCount: over33Count,
      over33_33msPct: +over33Pct.toFixed(2),
    };
    window.__task48LastRafResult = { summary, rawIntervalsMs: deltas };
    console.table(summary);
  }

  function step(now) {
    if (invalidated) return;
    if (firstTs === null) {
      firstTs = now;
      prevTs = now;
      rafId = requestAnimationFrame(step);
      return;
    }
    deltas.push(now - prevTs);
    prevTs = now;
    if (now - firstTs < durationMs) {
      rafId = requestAnimationFrame(step);
    } else {
      cleanup();
      summarize(now);
    }
  }

  document.addEventListener("visibilitychange", onVisibilityChange);
  let remaining = countdownSec;
  console.log("[Task 4.8] Preparation countdown:", remaining, "s...");
  countdownTimer = setInterval(() => {
    remaining -= 1;
    if (remaining > 0) {
      console.log("[Task 4.8] Starting in", remaining, "s...");
    } else {
      clearInterval(countdownTimer);
      countdownTimer = 0;
      console.log("[Task 4.8] Sampling browser rAF intervals for", durationMs / 1000, "s...");
      rafId = requestAnimationFrame(step);
    }
  }, 1000);
})();
```

---

## 19. Knowledge Check

### Questions
1. Why must the rAF sampler use the **first `requestAnimationFrame` callback timestamp** as its baseline rather than `performance.now()` before scheduling `requestAnimationFrame`?
2. Why does the Cold/Warm-Cache protocol keep HTTP caching **enabled** during the Cold trial in a fresh isolated browser profile?
3. Why is `Route-to-observed-Ready Time` not identical to the internal `createUnityInstance()` Promise resolution timestamp?
4. Why can we **not** infer URP's effective MSAA sample count solely from `gl.getParameter(gl.SAMPLES)`?
5. Why are intermediate measurements on Overview (L1) and Module 1 (L2) included alongside C0/C1/C5/C10 return checkpoints?

### Answer Key
1. Because the gap between calling `requestAnimationFrame()` and the first callback firing is an arbitrary partial-vsync wait, not a real frame interval; starting at the first callback ensures every recorded $\Delta t_i$ is strictly between two consecutive callbacks.
2. Keeping HTTP caching enabled in a fresh isolated profile starts from an empty cache while allowing the Cold run to populate both HTTP cache and Unity persistent storage for the paired Warm trial—without deleting personal browser profiles.
3. Because DOM observation via `MutationObserver` on `#viewer-status-pill[data-state="ready"]` fires in a microtask/mutation turn after the Unity shell updates the DOM, adding a small observation delta compared to the internal Promise resolution point.
4. `GL_SAMPLES` queries the default WebGL drawing framebuffer, whereas URP with HDR/post-processing typically renders to internal offscreen MSAA render targets and blits/resolves to the default framebuffer.
5. Intermediate off-module readings reveal whether memory remains elevated while `#module-iframe` is hidden on Overview (L1) versus whether memory drops or trends differently after navigating `#module-iframe` away to Module 1 (L2).

---

## 20. Verified References

- **Unity `6000.6.3f1` Installed Offline Manual (`Editor/Data/Documentation/en/Manual/`):**
  - *Unity - Manual: Memory in Unity Web* (`webgl-memory.html`)
  - *Unity - Manual: Deploy a Web application* (`webgl-deploying.html`)
  - *Unity - Manual: Web Player settings* (`class-PlayerSettingsWebGL.html`)
- **MDN Web Docs (Online Standard References):**
  - `Window.requestAnimationFrame()` — https://developer.mozilla.org/en-US/docs/Web/API/Window/requestAnimationFrame
  - `Performance.now()` — https://developer.mozilla.org/en-US/docs/Web/API/Performance/now
  - `MutationObserver` — https://developer.mozilla.org/en-US/docs/Web/API/MutationObserver
  - `Document: visibilitychange` event — https://developer.mozilla.org/en-US/docs/Web/API/Document/visibilitychange_event
  - `WEBGL_debug_renderer_info` — https://developer.mozilla.org/en-US/docs/Web/API/WEBGL_debug_renderer_info
  - `IndexedDB API` — https://developer.mozilla.org/en-US/docs/Web/API/IndexedDB_API
  - `CacheStorage` — https://developer.mozilla.org/en-US/docs/Web/API/CacheStorage
  - `Window: pagehide` / `pageshow` — https://developer.mozilla.org/en-US/docs/Web/API/Window/pagehide_event
- **Chrome DevTools Documentation:**
  - Analyze runtime performance — https://developer.chrome.com/docs/devtools/performance
  - Inspect network activity — https://developer.chrome.com/docs/devtools/network
  - Fix memory problems — https://developer.chrome.com/docs/devtools/memory-problems
- **Project References:**
  - [Module 2 Specification](../../specs/module2-spec.md)
  - [Task 4.6 Unity Web Build Report](./task4.6-unity-web-build.md)
  - [Task 4.7 Web Portal Integration Report](./task4.7-web-portal-integration.md)
  - [Module 1 Evaluation Reference](../module1/task3.6-integration-and-evaluation.md)

---

## 21. Final Evaluation Checklist (Revised Pre-thesis Scope)

- [x] Final reduced evaluation scope approved: **Chrome** (21/21 reused from Task 4.7) + **Edge** (10/10 confirmed in Task 4.8); **Firefox** & **Safari** recorded as *Not Tested*.
- [x] Artifact integrity verified (`17` files, `45,286,239` bytes, `4/4` `Build/` SHA-256 matches against `a4be6dc`).
- [x] Consolidated Module 2 research findings & trade-offs documented (Section 16).
- [x] Task 4.8 marked `[x]` in `TASKS.md` (Phase 4: **8/8 tasks completed**).
- *Deferred (Optional Future Graduation-Thesis Material — Not Measured):* 4 GPU/canvas inspections, 12 startup trials (6 isolated profiles), 18 rAF frame timing trials, 20 Chrome L1/L2 lifecycle stress cycles (15 memory checkpoints), and WASM/GPU memory profiling.
