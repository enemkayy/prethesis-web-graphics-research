# System Architecture

## 1. System Overview

### 1.1. Project Introduction

The **Pre-thesis Web Graphics Research Platform** is a web-based research platform developed to explore and demonstrate four graphical application technologies: WebGL Graphics, Graphical Applications, Web Games, and Augmented Reality/Virtual Reality (AR/VR).

The platform provides a common web interface for four independent Proof-of-Concept (PoC) prototypes. The descriptions below define the target architecture and module scope; the implementation and verification status of each module is maintained in the root `TASKS.md`. Routes for modules that are still under development may display placeholder pages.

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
| Deployment | GitHub Actions, GitHub Pages (static hosting) | `_site/` (CI-generated static artifact) | — |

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
   - Embeds the selected independent module in a single shared HTML `<iframe>` (`#module-iframe`), whose source is controlled by the hash router.
   - Each loaded module has its own document and JavaScript global scope, separate from the portal shell. This document-level isolation does **not** imply a security sandbox, separate browser processes, or automatic GPU/WebAssembly resource cleanup.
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

The common Web Portal integrates the four module entry points through a lightweight navigation and presentation mechanism. Completed prototypes provide their runtime experience at these entry points; unfinished modules may expose placeholders.

The portal and individual modules remain loosely coupled:
- A single shared iframe loads the selected module document. Switching to a different module changes its source; navigating to Overview, Documentation, or About hides the module view and can retain the current document and runtime.
- Module CSS and JavaScript globals are scoped to the loaded document rather than the portal shell. The iframe is used for document isolation, not as a guarantee of a security sandbox.
- Portal-level iframe loading and module-level runtime readiness are separate states. In particular, Module 2 has its own Unity initialization, loading, error, and retry states. The iframe load event alone is not proof that a Unity scene is ready for interaction.
- Module 3 will require verification of keyboard focus, pointer lock, cursor release/reacquisition, and route-switch behavior when its Web build is integrated.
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
- **Static Hosting Compatibility:** Hash routing does not require server-side URL rewrite rules. Relative resource paths must still be verified under the repository subpath.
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
- **Excluded Generated Artifacts:** Exclude Unity-generated caches and IDE files (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.vs/`, `*.csproj`, `*.sln`, `*.slnx`, `MemoryCaptures/`, etc.) via `.gitignore`. Do **not** globally ignore `Build/` or `Builds/` directories.
- **Deployment Boundary:** The CI workflow publishes the exported runtime directories, not the editable projects under `unity-projects/`. Unity exports are created and verified before they are committed; the Pages workflow does not invoke the Unity Editor or compile C#.

---

## 4. Deployment Architecture

### 4.1. Deployment Platform

The platform uses **GitHub Pages** for static hosting and a dedicated **GitHub Actions** workflow for deployment. The Pages source is configured as **GitHub Actions**, rather than *Deploy from a branch*.

- **Workflow:** `.github/workflows/deploy-pages.yml` (`Deploy GitHub Pages`).
- **Deployment branch:** `main`. A push to `main`, including a merged pull request, triggers the workflow automatically. Manual execution is available through `workflow_dispatch`.
- **Source entry point:** the root `index.html`.
- **Published entry point:** `_site/index.html` in the generated static artifact.
- **Hosting URL pattern:** `https://<username>.github.io/<repository>/`. The actual deployment URL is supplied by the Pages deployment job.

The repository remains the canonical home for source code, Unity projects, research notes, and test evidence. Only the files needed by the static website and explicitly linked documentation are staged for deployment. The workflow neither compiles Unity source nor requires a server-side application.

### 4.2. Static Artifact and Publication Boundaries

The workflow constructs a clean `_site/` directory on the CI runner using an explicit staging allowlist:

| Included in the Pages artifact | Purpose |
|---|---|
| `index.html` | Web Portal entry point |
| `css/`, `js/` | Portal styles and navigation scripts |
| `assets/` | Shared fonts, icons, and other static assets |
| `modules/` | Module pages, module-specific assets, and exported Unity Web builds |
| `README.md` | Documentation linked by the portal |
| `docs/ARCHITECTURE.md` | Linked architecture documentation |
| `docs/specs/module1-spec.md` through `module4-spec.md` | Linked module specifications |
| `.nojekyll` | Generated marker for the staged static site |

The workflow excludes `unity-projects/`, `docs/research/`, `docs/design-reference/`, `AGENTS.md`, `DESIGN.md`, `PRODUCT.md`, `TASKS.md`, and `.github/` from the staged artifact. Other repository files outside the allowlist are not copied. This keeps development material out of the deployment artifact without deleting it from the source repository; it is not a mechanism for making public repository contents private.

The validation step checks the presence of required portal files, fonts, documentation, module entry points, Module 1 runtime resources, and the currently selected Module 2 Unity Build files. It also verifies that the specified excluded paths are absent. The validation reports the staged file count and size.

Because `modules/` and `assets/` are copied recursively, future Module 3 and Module 4 runtime resources will be included when committed under these directories. Review the explicit `required_files` list when replacing a Unity export or adding new required runtime files. In particular, the current checks for Module 3 and Module 4 entry points do not establish that those prototypes are fully implemented.

### 4.3. Deployment Workflow

The development and deployment sequence is:

1. Develop and test the portal and each module locally with a static HTTP server. For Unity modules, export a verified Web build into its designated `modules/` directory.
2. Review changes, verify relevant tests and relative resource paths, and merge approved commits into `main` using the normal Git workflow.
3. A push to `main` starts the GitHub Actions workflow automatically. For initial configuration or an intentional redeployment, it can also be run manually on `main`.
4. The `build` job checks out the revision, configures Pages, stages and validates `_site/`, then uploads the static artifact using the official Pages actions.
5. After a successful `build` job, the `deploy` job publishes the artifact to the `github-pages` environment and exposes the deployment URL.
6. Inspect the Actions result and verify the deployed website in supported browsers. A successful workflow run confirms publication, not functional correctness of every module.

```text
Approved changes / verified local Unity exports
                      |
                 GitHub main
                      |
     push to main / manual workflow_dispatch
                      |
     build: checkout -> configure Pages
             -> stage _site -> validate
             -> upload Pages artifact
                      |
           deploy: publish artifact
                      |
            GitHub Pages (HTTPS)
                      |
         Browser -> Portal -> Module iframe
```

The workflow uses the `pages` concurrency group with `cancel-in-progress: false` to avoid interrupting an active deployment. It grants `contents: read`, `pages: write`, and `id-token: write` permissions and does not require application-level deployment credentials.

### 4.4. Deployment Considerations and Verification Status

- **Static access:** The site must operate using static resources and browser-side execution, without a backend, database, or server-side routing.
- **Relative addressing:** Keep relative paths for HTML, CSS, JavaScript, models, and Unity loader/asset references so the deployment works under a repository subpath.
- **Unity Web packaging:** Module 2 has a verified local static-HTTP baseline using Gzip compression with Decompression Fallback. Its selected export uses `.unityweb` assets and can load locally without custom compression response headers. This does not establish the published GitHub Pages response headers or imply that Module 3 will inherit the same configuration automatically.
- **Build profile and artifact validation:** During each Unity Web build task, verify the effective build profile, compression/fallback settings, actual exported filenames and sizes, and the artifact allowlist. Preserve any customized Unity HTML/CSS player shell when re-exporting.
- **HTTP response and runtime checks:** Verify deployed resource URLs, HTTP status, content encoding/MIME types where relevant, Unity runtime readiness, controls, error recovery, and iframe behavior. Local browser tests are not a substitute for production-host checks.
- **Secure contexts:** GitHub Pages provides HTTPS hosting, which is useful for AR/WebXR features requiring a secure context. Actual availability also depends on the browser, device, permissions, and platform-specific AR/VR support.
- **Research verification boundary:** Module 1 and Module 2 have completed their documented local functional evaluations. The Pages workflow has been configured and a successful deployment was reported by the student following the deployment fix. This does not establish final end-to-end production verification of all four modules. Remaining module integration, deployed-device/browser checks, and final deployment documentation are tracked in Phases 7 and 8 of `TASKS.md`.

Workflow configuration is the authoritative record of the CI jobs and staged file list:

- [Deployment workflow](https://github.com/enemkayy/prethesis-web-graphics-research/blob/main/.github/workflows/deploy-pages.yml)
- [GitHub Pages documentation](https://docs.github.com/en/pages)

---

## 5. Architectural Scope and Limitations

The architecture is intentionally designed for a research-oriented pre-thesis project:
- No backend servers, databases, or user authentication.
- No automated telemetry ingestion pipelines or heavy continuous profiling suites.
- Focus is placed on examining technical feasibility, observable rendering behavior, interaction fidelity, and browser/device compatibility.
