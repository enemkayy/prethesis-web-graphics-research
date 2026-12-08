# System Architecture

## 1. System Overview

### 1.1. Project Introduction

The **Pre-thesis Web Graphics Research Platform** is a web-based research platform developed to explore and demonstrate four graphical application technologies: WebGL Graphics, Graphical Applications, Web Games, and Augmented Reality/Virtual Reality (AR/VR).

The platform provides a common web interface through which users can access and interact with four independent Proof-of-Concept (PoC) prototypes.

The primary objective is to investigate the implementation feasibility, interaction capabilities, integration requirements, and browser/device compatibility of these technologies within a shared web environment.

### 1.2. Project Objectives

The project has the following objectives:

- Develop a common Web Portal that provides access to all four graphical application modules.
- Implement four independent PoC prototypes using technologies appropriate to each module.
- Investigate how different graphics technologies can be presented and accessed through a unified web interface.
- Evaluate the technical feasibility, interaction capabilities, and compatibility limitations of each prototype.
- Deploy the platform using GitHub Pages for online demonstration and evaluation.

### 1.3. Technology Stack

| Component | Technologies | Web / Runtime Path | Unity Source Project |
|---|---|---|---|
| Web Portal | HTML5, CSS3, Vanilla JavaScript | `/` (`index.html`, `css/`, `js/`) | — |
| Module 1 – WebGL Graphics | JavaScript, WebGL 2.0, GLSL ES 3.0 | `modules/module1-webgl/` | — |
| Module 2 – Graphical Applications | Unity, C#, Unity Web build | `modules/module2-graphical-application/` | `unity-projects/module2-viewer/` |
| Module 3 – Web Games | Unity, C#, Unity Web build | `modules/module3-webgame/` | `unity-projects/module3-game/` |
| Module 4 – AR/VR | Google `<model-viewer>`, WebXR | `modules/module4-webar/` | — |
| Deployment | GitHub Pages (static hosting) | Repository Root | — |

The platform is designed as a client-side application and does not require a backend server or database.

---

## 2. System Architecture

### 2.1. Architectural Overview

The system follows a **modular architecture** consisting of one common Web Portal and four independent graphical application modules.

The Web Portal acts as the central entry point of the platform. It provides the shared user interface, navigation, and module selection functionality.

Each module is implemented independently using its designated technologies and can be developed, tested, and maintained separately.

The relationship between the components can be summarized as follows:

```text
                  Web Graphics Research Platform
                                |
                     Common Web Portal
                     (HTML / CSS / JS)
                                |
                Client-Side Hash Router (js/router.js)
                                |
         +----------------------+----------------------+
         |                      |                      |
   Overview Dashboard      Module View           Static Views
      (Hero, Cards)       (Iframe Container)    (Docs, About)
                                |
         +-------------+--------+--------+-------------+
         |             |                 |             |
      Module 1      Module 2          Module 3      Module 4
       WebGL        Graphical         Web Game       AR/VR
                   Application
         |             |                 |             |
       Native        Unity             Unity      model-viewer
       WebGL         + C#              + C#       + WebXR study
```

### 2.2. Web Portal Architecture

The Web Portal serves as the primary research workspace. It follows the **Modern Scientific Dashboard** layout design specified in `DESIGN.md`.

#### 2.2.1. View Architecture

The portal provides two main view types alongside lightweight static informational views:

1. **Overview Dashboard (`#/`):**
   - **Fixed Left Sidebar:** Platform identity mark, primary navigation links (Overview, Modules, Documentation, About), and bottom project metadata.
   - **Top Header:** Clean utility bar displaying the current view title/breadcrumbs and repository link.
   - **Welcome Hero Section:** Concise introduction outlining the academic pre-thesis research goals, technology stack, and an "Explore Modules" action.
   - **Module Cards Grid:** Four structured cards displaying module index badges ("01"–"04"), titles, descriptions, technical line-art illustrations, technology tags, and launch affordances.
   - **Project Footer:** Understated academic metadata (Pre-thesis project status, technologies, static GitHub Pages deployment).

2. **Module View (`#/module1` – `#/module4`):**
   - Embeds the selected independent module within the shared content area using an HTML `<iframe>`.
   - Provides separate browsing contexts for each module, isolating DOM, CSS, and JavaScript global scopes at the document level (note that iframe isolation does **not** guarantee independent browser process memory or automatic GPU/WebAssembly resource cleanup).
   - Displays a contextual breadcrumb (e.g. `Overview / WebGL Graphics`) in the header allowing one-click return to the Overview Dashboard.

3. **Static Informational Views (`#/docs`, `#/about`):**
   - Lightweight, text-based static content views for project documentation and about information, rendered cleanly within the portal shell without requiring a separate content management system.

#### 2.2.2. Implementation Principles

The portal is developed using HTML5, CSS3, and Vanilla JavaScript to keep the implementation lightweight, transparent, and completely free of frontend framework dependencies. Relative resource paths are strictly maintained to support GitHub Pages deployment under a repository subpath.

### 2.3. Independent Module Architecture

Each graphical application module is maintained within its own directory under the `modules/` folder. Detailed specifications for each module are documented in `docs/specs/`.

The modules have separate implementations and runtime boundaries. While Modules 2 and 3 may use the same engine technology (Unity), they maintain completely independent Unity source projects (`unity-projects/module2-viewer/` and `unity-projects/module3-game/`) and separate exported runtime instances rather than sharing a single application or runtime state.

The four modules are described below:

#### Module 1 – WebGL Graphics

- **Technologies:** JavaScript, WebGL 2.0, GLSL ES 3.0.
- **Directory:** `modules/module1-webgl/`
- **Specification:** `docs/specs/module1-spec.md`
- **Focus:** Native browser-based 3D graphics rendering using the WebGL 2.0 API, custom vertex and fragment shaders, 3D geometry manipulation, matrix transformations, and interactive controls without external 3D libraries.

#### Module 2 – Graphical Applications

- **Technologies:** Unity, C#, Unity Web build.
- **Unity Source Project:** `unity-projects/module2-viewer/`
- **Exported Web Build Directory:** `modules/module2-graphical-application/`
- **Specification:** `docs/specs/module2-spec.md`
- **Focus:** Interactive 3D inspection and customization of a desktop PC case reference object using Unity, featuring 360-degree horizontal and bounded vertical orbit camera rotation, bounded mouse-wheel zoom, PBR materials, and basic color customization.

#### Module 3 – Web Games

- **Technologies:** Unity, C#, Unity Web build.
- **Unity Source Project:** `unity-projects/module3-game/`
- **Exported Web Build Directory:** `modules/module3-webgame/`
- **Specification:** `docs/specs/module3-spec.md`
- **Focus:** Browser-based interactive game experiences developed with Unity, featuring a single-room 3D workspace environment, WASD character movement, mouse-look camera controls, `BoxCollider` boundaries, and raycast-based object selection, movement, rotation, and placement via `Physics.Raycast()` (top-down camera mode optional).

#### Module 4 – AR/VR

- **Technologies:** Google `<model-viewer>`, WebXR Device API.
- **Directory:** `modules/module4-webar/`
- **Specification:** `docs/specs/module4-spec.md`
- **Naming Rule:** The physical directory path is `modules/module4-webar/`, but all user-facing labels, navigation items, breadcrumbs, and module cards must display **Module 4: AR/VR**.
- **Focus:** Core browser-based 3D model visualization and 1:1 scale WebAR spatial placement on compatible mobile devices (ARCore/ARKit) using Google `<model-viewer>`, alongside a required WebXR VR feasibility investigation (with an optional experimental immersive VR demonstration depending on hardware, browser support, time, and feasibility).

---

## 3. Module Integration & Routing

### 3.1. Integration Approach

The four graphical application modules are integrated into the common Web Portal through a lightweight navigation and presentation mechanism.

The portal and individual modules remain loosely coupled:
- Modules execute within their own document contexts via HTML `<iframe>` elements.
- No styles or global JavaScript variables leak between modules or into the host portal shell.
- Modules can be developed, debugged, and tested standalone by serving their respective `index.html` entry points through a local static HTTP server rather than directly opening HTML files via `file://` (which can restrict ES modules, WebAssembly/asset fetching, Unity Web builds, and WebXR/WebAR APIs).
- **Isolation Limitation:** HTML `<iframe>` document isolation does **not** guarantee independent browser process memory or automatic GPU/WebAssembly resource cleanup when hiding or switching module views. Memory behavior and route-switch lifecycles (especially for Unity WebGL builds) must be observed and verified during integration testing.

### 3.2. Client-Side Hash-Based Routing

The portal navigation is driven by a lightweight client-side router (`js/router.js`) utilizing URL hash routing:

| Route | View Rendered | Target Path / Action |
|---|---|---|
| `#/` or `""` | Overview Dashboard | Restores Hero, Module Cards grid, and Footer |
| `#/module1` | Module 1: WebGL Graphics | Loads `modules/module1-webgl/index.html` into iframe |
| `#/module2` | Module 2: Graphical Applications | Loads `modules/module2-graphical-application/index.html` into iframe |
| `#/module3` | Module 3: Web Games | Loads `modules/module3-webgame/index.html` into iframe |
| `#/module4` | Module 4: AR/VR | Loads `modules/module4-webar/index.html` into iframe |
| `#/docs` | Documentation View | Displays static project documentation within portal content area |
| `#/about` | About View | Displays static research metadata within portal content area |

**Routing Advantages:**
- **Static Hosting Compatibility:** Full compatibility with GitHub Pages static hosting without requiring server-side URL rewrite rules.
- **History & Deep Linking:** Seamless browser Back and Forward navigation, with direct bookmarking to specific modules or views.
- **Zero Dependencies:** Implemented using standard `window.location.hash` and the `hashchange` event in Vanilla JavaScript.

### 3.3. Resource and Asset Management

The project uses a shared `assets/` directory:
- `assets/fonts/`: Self-hosted font files (IBM Plex Sans, IBM Plex Mono in WOFF2 format).
- `assets/models/`: Shared 3D models (e.g. glTF/GLB models used by Module 4 and cross-module tests).

Module-specific assets remain strictly within their respective module directories. Relative paths (`./` and `../`) must be used for all asset references.

### 3.4. Unity Source Projects vs. Exported Web Builds

Modules 2 and 3 separate editable Unity source projects from their static, browser-ready Web build exports:

| Module | Unity Source Project | Exported Web Build (Portal Target) |
|---|---|---|
| Module 2 – Graphical Applications | `unity-projects/module2-viewer/` | `modules/module2-graphical-application/` |
| Module 3 – Web Games | `unity-projects/module3-game/` | `modules/module3-webgame/` |

**Source Control Strategy:**
- **Tracked Unity Source Files:** Commit essential project files under `unity-projects/<project>/`, including `Assets/` (and all paired `.meta` files), `Packages/`, and `ProjectSettings/`, so Unity projects remain reproducible and inspectable for academic review.
- **Tracked Exported Web Builds:** Commit exported static Web build outputs under `modules/module2-graphical-application/` and `modules/module3-webgame/` (including their `Build/` subdirectories) so GitHub Pages can serve them directly.
- **Excluded Generated Artifacts:** Exclude Unity-generated caches and IDE files (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.vs/`, `*.csproj`, `*.sln`, `MemoryCaptures/`, etc.) via `.gitignore`. Do **not** globally ignore `Build/` or `Builds/` directories.

---

## 4. Deployment Architecture

### 4.1. Deployment Platform

The platform is deployed using **GitHub Pages**, providing static website hosting.

The repository root `index.html` serves as the main entry point.

The deployment includes:
- Portal HTML, CSS, JavaScript files, and local fonts.
- Module HTML pages and JavaScript resources.
- Exported Unity Web build files.
- Required 3D models and static assets.

### 4.2. Deployment Considerations

- **Static Access:** All resources must be statically accessible without server-side computation.
- **Relative Addressing:** Strictly use relative paths to support GitHub Pages repository subpaths (e.g., `https://<username>.github.io/<repo>/`).
- **Unity Source & Build Separation:** Unity source projects are tracked under `unity-projects/` (`Assets/`, `.meta` files, `Packages/`, `ProjectSettings/`), generated caches and IDE artifacts remain excluded via `.gitignore`, and exported Web builds are placed under `modules/module2-graphical-application/` and `modules/module3-webgame/`.
- **Pending Unity Web Build Deployment Checks:** Build size, compression format (Brotli/Gzip vs. uncompressed or decompression fallback), static hosting HTTP headers (`Content-Encoding`, MIME types on GitHub Pages), and deployment file boundaries (ensuring only intended runtime assets are relied upon by the deployed site) are **not yet resolved** and must be explicitly verified during the Web Build tasks.
- **Secure Contexts for WebXR/AR:** ARCore/WebXR capabilities typically require HTTPS (provided automatically by GitHub Pages).

### 4.3. Deployment Workflow

1. Develop and test the Web Portal locally with a static HTTP server.
2. Implement and verify each module independently.
3. Export Unity projects into their respective Web build directories.
4. Verify hash routing and iframe loading across all module views.
5. Push approved commits to GitHub.
6. Configure GitHub Pages to serve from the repository branch.
7. Verify live portal navigation and prototype responsiveness.

---

## 5. Architectural Scope and Limitations

The architecture is intentionally designed for a research-oriented pre-thesis project:
- No backend servers, databases, or user authentication.
- No automated telemetry ingestion pipelines or heavy continuous profiling suites.
- Focus is placed on examining technical feasibility, observable rendering behavior, interaction fidelity, and browser/device compatibility.
