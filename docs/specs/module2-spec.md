# Module 2 Specification – Graphical Applications

## 1. Overview

- **Module Name:** Graphical Applications
- **Identifier:** `module2-graphical-application`
- **Official Route:** `#/module2`
- **Unity Source Project:** `unity-projects/module2-viewer/`
- **Physical Directory (Exported Web Build):** `modules/module2-graphical-application/`
- **Entry Point:** `modules/module2-graphical-application/index.html`

This module investigates interactive 3D object inspection and material customization using Unity and C#, exported as a client-side Unity Web build and integrated into the common Web Portal.

---

## 2. Technology Stack

- **Engine & Framework:** Unity (specific Unity version, rendering pipeline, project template, and input system to be confirmed only after local environment verification)
- **Scripting Language:** C#
- **Export Target:** Unity Web Build (WebGL 2.0, HTML5, JavaScript loader, WebAssembly)
- **Frontend Container:** HTML5, CSS3, Vanilla JavaScript (shared Web Portal iframe host)

---

## 3. Functional Requirements & Scope

Prioritize **Core Functional Requirements** for the initial pre-thesis demonstration. Optional features must **not** be implemented automatically; evaluate them only after all core requirements are verified and if time permits.

### 3.1. Core Functional Requirements

- **FR-M2-01 – Interactive 3D Viewing:**
  - Display a **desktop PC case** as the primary reference object inside a clean 3D inspection scene with appropriate lighting so geometry, contours, and surface reflections are clearly visible.
  - The implementation must **not** require a specific external PC case 3D model before Unity environment and asset availability (including licensing) have been verified. A placeholder, modular primitive assembly, or verified-license model may be selected once checked.
- **FR-M2-02 – Orbit Camera Control:**
  - Implement mouse-driven orbit camera rotation centered on the target reference object.
  - Support continuous **360-degree horizontal rotation** (yaw) and **bounded vertical rotation** (pitch clamped to prevent flipping over the poles or clipping below the floor plane).
- **FR-M2-03 – Camera Zoom:**
  - Implement **bounded camera-distance zoom** using mouse-wheel input, clamping distance between configured minimum and maximum limits so the camera cannot clip into the object or retreat excessively far.
- **FR-M2-04 – Material Customization:**
  - Configure Physically Based Rendering (PBR) materials on the reference object.
  - Provide interactive UI controls for **basic color customization** (such as preset chassis/panel color swatches) that update the rendered object's PBR material appearance in real time.

### 3.2. Optional Features (Deferred Unless Approved)

- **FR-M2-05 – Model Switching:** Switch between multiple reference models or workspace variants.
- **FR-M2-06 – Advanced Material Customization:** Adjust additional PBR material parameters, including metallic, smoothness, and emission controls.
- **Camera Reset (Minor Usability Enhancement):** Restore the orbit camera's default yaw, pitch, and zoom distance, if time permits.

### 3.3. Core Technical Scope

1. **Unity Source Project (`unity-projects/module2-viewer/`):**
   - Set up the Unity project and C# scripts after verifying the local Unity environment.
   - Build a simple 3D inspection scene with balanced lighting and the desktop PC case reference object.
2. **Camera & Material Scripts:**
   - Implement C# orbit camera rotation (360-degree yaw, bounded pitch) and bounded mouse-wheel zoom.
   - Configure PBR materials and connect basic color customization UI controls.
3. **Export, Integration & Browser Verification:**
   - Export a self-contained Unity Web build into `modules/module2-graphical-application/`.
   - Integrate the build into the existing Web Portal (`#/module2`) and verify rendering and interaction in a supported browser.

---

## 4. Integration & Deployment Requirements

- **Sandboxed Document Execution:** The module loads inside an HTML `<iframe>` at `modules/module2-graphical-application/index.html` via route `#/module2`. Document-level isolation keeps DOM, CSS, and JavaScript globals separate from the portal shell, but **does not** guarantee independent browser process memory or automatic GPU/WebAssembly resource cleanup when switching portal routes.
- **Relative Path Enforcement:** All HTML entry references and Unity Web build files (`Build/*.loader.js`, `Build/*.framework.js*`, `Build/*.wasm*`, `Build/*.data*`) must use relative paths (`./`, `../`) to remain compatible with GitHub Pages repository subpaths.
- **Source vs. Build Boundaries:** Track required Unity source files (`Assets/`, `.meta` files, `Packages/`, `ProjectSettings/`) under `unity-projects/module2-viewer/` while excluding Unity-generated caches and IDE artifacts via `.gitignore` (without globally ignoring `Build/`). Keep exported Web distribution files self-contained in `modules/module2-graphical-application/`.
- **Deployment Checks (To Be Verified):** Build size, compression format (Brotli/Gzip vs. uncompressed or decompression fallback), static hosting headers, and repository deployment file boundaries must be verified during the Web Build task rather than assumed resolved in advance.

---

## 5. Research & Learning Requirements

Module 2 is an academic research prototype designed for a student learning Unity for the first time. Implementation must prioritize conceptual clarity, beginner-friendly Unity Editor guidance, readable C# code, and verifiable experiments.

The implementation must:

1. Explain Unity core architecture (Scenes, GameObjects, Components, Transforms, Prefabs, Materials) and relevant `MonoBehaviour` lifecycle methods (`Awake`, `Start`, `Update`, `LateUpdate`).
2. Explain orbit camera mathematics (spherical coordinates or Euler yaw/pitch clamping, zoom distance clamping, target framing) and input handling.
3. Explain PBR material fundamentals (albedo/base color, metallic, smoothness, lighting response) and safe runtime material updates.
4. Explain Unity Web Build packaging (WebAssembly, loader script, data bundle, compression, canvas sizing) and portal iframe integration trade-offs.
5. Include meaningful educational comments in C# scripts, step-by-step Unity Editor configuration instructions, code walkthroughs with exact file/line references, hands-on experiments, and knowledge checks as required by `AGENTS.md` Sections 3.4, 4.5, and 6.
6. Document environment versions, setup choices, asset licenses/attributions, browser test observations, and limitations under `docs/research/module2/`.

---

## 6. Verification & Acceptance Criteria

Module 2 is considered complete when:

- The local Unity environment has been verified and the Unity source project in `unity-projects/module2-viewer/` compiles with zero Unity Console errors.
- The 3D inspection scene displays the desktop PC case reference object with clear lighting and legible PBR surfaces in Unity Editor Play Mode.
- Orbit camera controls provide smooth 360-degree horizontal rotation and bounded vertical rotation without pole flipping or floor clipping.
- Mouse-wheel zoom operates smoothly and strictly respects minimum and maximum distance bounds.
- Basic PBR material color customization visibly updates the target object at runtime without runtime errors.
- A Unity Web build exports cleanly into `modules/module2-graphical-application/` using relative paths, and build size, compression, static hosting headers, and deployment file boundaries have been checked and documented.
- The exported build loads and responds interactively both standalone (`modules/module2-graphical-application/index.html`) and inside the Web Portal iframe (`#/module2`) over a local static HTTP server.
- Portal navigation, reload, and sidebar interactions do not break the portal or cause unhandled errors in tested scenarios.
- All code walkthroughs, asset attributions (if external assets are used), research notes in `docs/research/module2/`, and actual observed test results are documented.

Record the Unity version, rendering pipeline, browsers, and devices actually tested. Do not claim Unity Editor, Web build, or browser verification results that have not been executed and observed.
