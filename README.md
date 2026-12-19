# Pre-thesis Web Graphics Research Platform

A web-based research platform developed as part of a Computer Science pre-thesis project. The platform explores four graphical application technologies through independent Proof-of-Concept (PoC) prototypes integrated into a common Web Portal.

## 1. Project Overview

The project investigates the implementation feasibility and practical capabilities of four technologies:

1. **WebGL Graphics** – Browser-based 2D/3D graphics rendering using native WebGL 2.0 and GLSL ES 3.0 shaders.
2. **Graphical Applications** – Interactive 3D visualization and object customization using Unity and C#.
3. **Web Games** – Browser-based interactive game experiences developed with Unity and C#.
4. **AR/VR** – Browser-based 3D model visualization, Augmented Reality (AR) spatial placement, and an investigation of WebXR-based Virtual Reality (VR).

The common Web Portal provides entry points for four independent prototypes. The module descriptions represent the approved research scope; unfinished modules may display placeholder pages. See [TASKS.md](https://github.com/enemkayy/prethesis-web-graphics-research/blob/main/TASKS.md) in the source repository for current implementation and verification progress.

## 2. Project Objectives

- Develop a unified web interface for accessing four graphical application prototypes.
- Explore different technologies and approaches for browser-based graphics applications.
- Implement representative interactive features for each module.
- Investigate module integration and browser/device compatibility.
- Evaluate the feasibility and limitations of each approach.

## 3. Technology Stack

| Component                         | Technologies                       | Web / Build Directory                    | Unity Source Project            |
| --------------------------------- | ---------------------------------- | ---------------------------------------- | ------------------------------- |
| Web Portal                        | HTML5, CSS3, Vanilla JavaScript    | `/` (`index.html`, `css/`, `js/`)        | —                               |
| Module 1 – WebGL Graphics         | JavaScript, WebGL 2.0, GLSL ES 3.0 | `modules/module1-webgl/`                 | —                               |
| Module 2 – Graphical Applications | Unity, C#, Unity Web build         | `modules/module2-graphical-application/` | `unity-projects/module2-viewer/` |
| Module 3 – Web Games              | Unity, C#, Unity Web build         | `modules/module3-webgame/`               | `unity-projects/module3-game/`  |
| Module 4 – AR/VR                  | Google `<model-viewer>`, WebXR     | `modules/module4-webar/`                 | —                               |
| Deployment                        | GitHub Actions, GitHub Pages      | `_site/` (CI-generated static artifact)  | —                               |

## 4. Project Structure

```text
prethesis-web-graphics-research/
├── .github/
│   └── workflows/
│       └── deploy-pages.yml
├── AGENTS.md
├── DESIGN.md
├── PRODUCT.md
├── TASKS.md
├── README.md
├── index.html
├── css/
├── js/
├── assets/
│   ├── fonts/
│   └── models/
├── docs/
│   ├── ARCHITECTURE.md
│   ├── research/
│   │   ├── module1/
│   │   ├── module2/
│   │   └── module3/                   # Research notes in progress
│   └── specs/
│       ├── module1-spec.md
│       ├── module2-spec.md
│       ├── module3-spec.md
│       └── module4-spec.md
├── modules/
│   ├── module1-webgl/
│   ├── module2-graphical-application/
│   ├── module3-webgame/
│   └── module4-webar/
└── unity-projects/                     # Editable Unity source projects
    ├── module2-viewer/                 # Module 2 source -> exports to modules/module2-graphical-application/
    └── module3-game/                   # Module 3 target source path (setup in Phase 5)
```

This tree describes the intended project structure; planned directories may not exist yet. The CI-generated `_site/` directory is constructed during deployment and is not an editable application source directory.

For the complete architecture and module responsibilities, see [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## 5. Getting Started

### Prerequisites

- A modern web browser with WebGL 2.0 support.
- A local development environment or static HTTP server.
- Unity Editor with Web Build Support and a C# script editor for developing and exporting Modules 2 and 3. Unity is not required to run an existing exported Web build in a supported browser.

### Running the Web Portal Locally

1. Clone or download this repository and open its root directory.
2. Start a local static HTTP server. For example, from the repository root with Python installed:

   ```powershell
   python -m http.server 8001 --bind 127.0.0.1
   ```

3. Open `http://127.0.0.1:8001/` in a supported browser. Navigate using the portal or open `#/module1` through `#/module4`.

Serve the project over HTTP rather than opening `index.html` through `file://` when testing module loading, Unity Web builds, and browser APIs. Mobile AR/WebXR testing requires an appropriate secure context and compatible hardware; use the HTTPS deployment when required.

### Module Development

Each module's browser entry point is maintained independently under `modules/`. For Unity-based modules, editable source projects are kept separate from exported Web builds:

- **Module 1:** Develop and test the native WebGL implementation in `modules/module1-webgl/`.
- **Module 2:** Develop the Unity source project in `unity-projects/module2-viewer/` and export its Web build to `modules/module2-graphical-application/`.
- **Module 3:** Develop the Unity source project in `unity-projects/module3-game/` and export its Web build to `modules/module3-webgame/`.
- **Module 4:** Develop the browser-based AR/VR prototype in `modules/module4-webar/`.

For Unity source projects, commit `Assets/` (including `.meta` files), `Packages/`, and `ProjectSettings/`, while excluding generated Unity caches and IDE artifacts via `.gitignore` (do not globally ignore `Build/` directories). Commit the verified exported Web build files under `modules/` separately from the Unity source projects. The deployed Pages artifact contains the runtime distribution, not the editable Unity projects. Refer to `AGENTS.md` Section 6 and the corresponding module specification in `docs/specs/`.

## 6. Deployment

The platform uses **GitHub Pages** with a dedicated **GitHub Actions** workflow, [`deploy-pages.yml`](https://github.com/enemkayy/prethesis-web-graphics-research/blob/main/.github/workflows/deploy-pages.yml), to publish a static site. The workflow stages only the website, module distributions, shared assets, and the documentation explicitly linked from the portal.

### Deployment Configuration

In the GitHub repository, open **Settings → Pages → Build and deployment → Source** and select **GitHub Actions**. This is the existing deployment configuration; it does not need to be changed for each merge.

The workflow runs automatically on every push to `main`, including a merge into `main`. Manual execution (`workflow_dispatch`) is available in **Actions → Deploy GitHub Pages → Run workflow** (select `main`) when needed.

### Deployment Pipeline

1. Develop and verify the relevant changes locally. Export Unity Web builds locally before committing them; GitHub Actions does not build Unity projects.
2. Merge approved changes into `main`.
3. The workflow stages and validates a clean `_site/` directory, then uploads it as a Pages artifact.
4. The deploy job publishes the artifact and reports the deployment URL.
5. Check the Actions result and verify the live site, required module assets, and relevant browser interactions. A successful deployment job alone does not establish functional correctness of all modules.

### Published Files

| Included in the static artifact | Kept out of the static artifact |
|---|---|
| `index.html`, `css/`, `js/`, `assets/` | Unity source projects (`unity-projects/`) |
| `modules/` (including Unity Web runtime builds) | Research notes and design references |
| `README.md`, `docs/ARCHITECTURE.md`, four module specifications | Internal development files such as `AGENTS.md`, `DESIGN.md`, `PRODUCT.md`, `TASKS.md`, and `.github/` |
| Generated `.nojekyll` | Other files not included by the staging allowlist |

Internal documentation remains available in the [source repository](https://github.com/enemkayy/prethesis-web-graphics-research). Some repository-only links in this README are therefore not part of the published website.

Keep all runtime asset references relative. Module 2's local Web build has been verified using Gzip compression with Decompression Fallback; actual production HTTP headers and end-to-end behavior still require verification. Module 3's effective Web build configuration and integration will be verified in its own tasks.

When introducing new runtime assets or replacing a Unity Web export, review the workflow's `required_files` validation list. The `modules/` and `assets/` directories are staged recursively, but checking their entry points alone does not verify gameplay or runtime loading.

The deployment workflow was configured following the earlier Pages deployment fix. Final whole-platform integration and production deployment verification remain part of Phases 7 and 8 in `TASKS.md`.

See [GitHub Pages documentation](https://docs.github.com/en/pages) for hosting configuration and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for deployment boundaries and verification requirements.

## 7. Project Documentation

| File                   | Description                                                           |
| ---------------------- | --------------------------------------------------------------------- |
| `PRODUCT.md`           | Canonical product purpose, target users, constraints, and principles. |
| `DESIGN.md`            | Visual design system, tokens, layout specifications, and UI rules.    |
| `AGENTS.md`            | Project context, architecture constraints, and AI Agent instructions. |
| `TASKS.md`             | Development checklist and project progress tracking.                  |
| `docs/ARCHITECTURE.md` | Overall system architecture and module integration approach.          |
| `docs/specs/`          | Technical specifications for individual modules.                      |
| `docs/research/`       | Task-level research notes, learning material, observed test results, and known limitations (source repository only). |
| `.github/workflows/deploy-pages.yml` | Static artifact staging, validation, and GitHub Pages deployment. |
| `docs/research/module2/asset-attribution.md` | Module 2 third-party 3D asset attribution (`CUSTOM GAMING PC (FBX file)` by `Yolala3D \| Y3D`, CC BY 4.0) and modification notices. |

## 8. Project Scope

This project focuses on research and functional PoC implementations. It does not aim to deliver a production-ready commercial platform.

Backend services, database management, authentication, telemetry servers, and complex business functionality are outside the current scope.

AR/VR capabilities may vary depending on browser support, device hardware, and platform limitations.

---

**Project Type:** Computer Science Pre-thesis  
**Repository:** `prethesis-web-graphics-research`
