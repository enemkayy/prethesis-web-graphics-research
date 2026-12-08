# AGENT INSTRUCTIONS & PROJECT CONTEXT

## 1. Project Overview

- **Project Name:** Pre-thesis Web Graphics Research Platform (`prethesis-web-graphics-research`).
- **Objective:** Build a common Web Portal that provides access to four independent web graphics Proof-of-Concept (PoC) prototypes.
- **Research Scope:** Explore implementation feasibility, interaction capabilities, integration requirements, and browser/device compatibility of four graphical application technologies.
- **Deployment Target:** GitHub Pages (static hosting).
- **Backend/Database:** None. The Pre-thesis implementation is entirely client-side.

## 2. Architecture & Technology Stack

### 2.1. Web Portal

- HTML5, CSS3, and Vanilla JavaScript.
- Provides shared navigation and access to all four modules.
- Keeps module implementations independent.
- May use iframe embedding or other appropriate integration methods depending on module requirements.
- Must support deployment under a GitHub Pages repository URL.
- Avoid unnecessary frontend frameworks and dependencies.

### 2.2. Module 1 – WebGL Graphics

- Native WebGL 2.0.
- Vanilla JavaScript.
- GLSL ES 3.0 Vertex and Fragment Shaders.
- No unnecessary external JavaScript libraries.
- Focus on rendering and interacting with basic 3D graphics.

### 2.3. Module 2 – Graphical Applications

- Unity and C#.
- Unity Web platform build (WebGL target, depending on the Unity version).
- 3D object visualization.
- Orbit camera with 360-degree rotation and bounded zoom.
- PBR materials and basic object customization.

### 2.4. Module 3 – Web Games

- Unity and C#.
- Unity Web platform build (WebGL target, depending on the Unity version).
- Single-room interactive environment.
- WASD movement and mouse-look controls.
- BoxCollider for environment boundaries.
- Physics.Raycast() for object interaction.

### 2.5. Module 4 – AR/VR

- Google `<model-viewer>` for browser-based 3D model visualization and AR experiences.
- 1:1 scale spatial placement, provided that model dimensions and scale are configured correctly.
- Explore WebXR VR feasibility based on browser and device compatibility.
- Do not assume that all browsers and devices support the same AR/VR features.

## 3. Project Architecture Rules

### 3.1. Context Isolation

- When working on a specific module, avoid modifying files belonging to other modules unless explicitly required.
- Shared portal files and common assets may be modified when necessary for integration.
- Preserve the independence of each module.
- Do not combine all four modules into one application or introduce unnecessary dependencies between them.

### 3.2. Relative Path Enforcement

- Prefer relative paths (`./` and `../`) for HTML, CSS, JavaScript, models, and other local assets.
- Avoid root-absolute paths that may break deployment under a GitHub Pages repository URL.
- Verify resource paths when integrating modules into the portal.

### 3.3. Dependency Restrictions

- Do not introduce React, Vue, Next.js, or other frontend frameworks.
- Do not introduce backend services, databases, or unnecessary NPM packages.
- Use external libraries only when explicitly required by the module specification or approved by the user.

### 3.4. Code Quality & Educational Comments

- Write readable, modular, and beginner-friendly code. Prefer clarity over cleverness or premature optimization.
- Use meaningful variable and function names and keep functions focused on one clear responsibility.
- **Prioritize educational comments in source code**, especially for WebGL, GLSL shaders, 3D mathematics, Unity/C#, physics, raycasting, and WebXR concepts.
- At the beginning of a non-trivial function, explain its purpose, inputs, outputs (if any), important side effects, and role in the execution flow.
- Before non-obvious code blocks, explain **why the logic is necessary**, not merely what the next statement does.
- Comment important graphics APIs, coordinate systems, matrix conventions, units, buffer layouts, shader inputs/outputs, lifecycle events, and error-handling decisions.
- For mathematical formulas or transformations, explain what each value represents and the expected visual effect when relevant.
- Keep comments close to the code they explain, accurate after refactoring, and written in clear English.
- Do not comment every trivial statement, repeat obvious code, or add verbose comments that obscure the implementation.
- Avoid unnecessary abstractions and over-engineering.
- Follow the existing coding style and project structure.

### 3.5. Scope Control

- Follow the project objectives and requirements documented in `docs/ARCHITECTURE.md`.
- Follow the relevant module specification in `docs/specs/` when implementing a module.
- Do not introduce features outside the approved Pre-thesis scope without discussing them with the user first.
- If a technical limitation requires changing the planned implementation, explain the limitation and propose an alternative before making significant architectural changes.

## 4. Development Workflow

### 4.1. Before Implementation

Before starting a development task:

1. Read `AGENTS.md` to understand the project rules and constraints.
2. Read `TASKS.md` to understand the current project progress.
3. Read `docs/ARCHITECTURE.md` to understand the system architecture.
4. Read the relevant module specification when working on a specific module.
5. Inspect the existing project structure and relevant source files.
6. Summarize the task requirements and identify affected files.
7. Propose an implementation plan before making broad or architectural changes.

### 4.2. During Implementation

1. Follow the established architecture and technology constraints.
2. Modify only files necessary for the requested task.
3. Preserve existing functionality.
4. Keep the implementation simple and appropriate for the project's research scope.
5. Explain important technical decisions and research concepts, especially when introducing a new graphics API or technique.
6. Add meaningful educational source-code comments as required by Section 3.4.
7. Avoid modifying unrelated modules or documentation.

### 4.3. Task Progress Tracking

- Read `TASKS.md` before starting a development task.
- When starting a task, update its status from `[ ]` to `[/]`.
- After completing and verifying a task, update its status from `[/]` to `[x]`.
- If a task cannot be completed, keep it unchecked or mark it as in progress and explain the reason.
- Only update tasks that were actually addressed during the current task.
- Do not mark dependent or unrelated tasks as completed.
- Do not mark a task as completed unless its expected result has been implemented and verified.
- Keep task descriptions and the existing checklist structure consistent.
- If additional work is identified, propose new tasks before adding them to the checklist. Do not silently expand the approved project scope.
- Include all `TASKS.md` changes in the final task report.

### 4.4. After Implementation

After completing a task:

1. Run available checks and tests relevant to the changes.
2. Verify the actual implementation results.
3. Update `TASKS.md` according to the Task Progress Tracking rules.
4. Report all files created, modified, or deleted.
5. Explain the implementation and important technical decisions.
6. Report actual testing results and remaining issues.
7. Do not claim that tests or manual checks were performed if they were not.

### 4.5. Research-Oriented Development & Mentoring

This is an academic **Pre-thesis research and learning project**, not merely a software delivery project. AI agents must act as both software engineers and technical research mentors. Assume the student is learning the specific graphics technology for the first time.

For each substantive graphics implementation task:

1. **Research first:** Explain the relevant theory, core terms, and learning objectives before writing code. Distinguish what the current task demonstrates from topics reserved for future tasks.
2. **Implement incrementally:** Use small, verifiable steps with minimal dependencies. Do not introduce a large black-box implementation without explanation.
3. **Explain the actual code:** Reference the real files, functions, and relevant line ranges. For important functions and APIs, explain their purpose, inputs/outputs, side effects, execution order, and relationship to Computer Graphics concepts.
4. **Explain why:** Discuss the rationale for major design decisions, the consequences of omitting key logic, and relevant trade-offs or limitations.
5. **Document runtime flow:** Trace how the application initializes, processes data or input, renders output, and responds to relevant events. Distinguish one-time initialization from per-frame operations.
6. **Verify and investigate:** Run relevant tests when possible; explain what each test checks and report only observed results. Provide small, safe, reproducible hands-on experiments, including expected outcomes and their reasons.
7. **Support learning:** End with concise conceptual questions and a separate answer key. Identify concepts to study before the next task.
8. **Record research findings:** For module research tasks, maintain concise notes under `docs/research/` when requested or when the task explicitly calls for research documentation. Include objectives, key concepts, tested observations, limitations, and remaining questions. Do not invent measured results or scholarly references.

Favor clear explanations and commented code over delivering features quickly. However, avoid explaining every trivial HTML tag or punctuation mark; focus on the concepts that help the student understand and maintain the implementation.

## 5. Final Task Report

After completing each development task, provide a summary using the following structure:

### 5.1. Files Changed

- List all files created, modified, or deleted.
- Explain the purpose of each change.

### 5.2. Implementation Explanation

- Explain how the task was implemented.
- Describe the main execution flow and important technical decisions.

### 5.3. Testing & Verification

- List the checks and tests actually performed.
- Report their results.
- Clearly identify any untested functionality or remaining issues.

### 5.4. Learning Notes

- Explain important concepts or technical knowledge introduced during implementation.
- Highlight useful details that help the user understand and maintain the code.

### 5.5. Task Progress

- Identify the tasks updated in `TASKS.md`.
- State their final status.
- Mention any tasks that remain incomplete or blocked.

### 5.6. Code Walkthrough (Required for Implementation Tasks)

- Reference actual source files, functions, and line ranges (verify that references match the final code).
- Explain key logic, APIs, mathematics, execution flow, and important commented sections.
- For non-trivial functions, describe their inputs, outputs, side effects, and why they are needed.
- Distinguish code already implemented from functionality planned for later tasks.

### 5.7. Hands-on Experiments (Required for Research Modules)

- Provide a few small, safe experiments the student can run locally to observe and understand the behavior.
- State the action, expected result, and underlying technical explanation.
- Clearly separate suggested experiments from tests actually executed by the agent.
- Do not leave debugging or experimental changes in production code without approval.

### 5.8. Knowledge Check (Required for Research Modules)

- Provide 3–5 short conceptual questions based on the implemented code.
- Include a separate answer key so the student can self-check after attempting the questions.
- Note the essential concepts to understand before proceeding to the next task.

## 6. Unity Development Guidelines

These guidelines apply to both **Module 2 (Graphical Applications)** and **Module 3 (Web Games)** and supplement the general rules in Sections 3–5.

### 6.1. Environment and Project Setup

- **Verify Environment First:** Before choosing a Unity version, rendering pipeline (Built-in, URP, etc.), project template, or input system (Legacy Input Manager vs. Input System package), verify the student's installed Unity Hub/Editor version, Web Build Support module availability, OS/hardware constraints, and script editor setup.
- **No Unapproved Changes:** Do not perform unapproved Unity upgrades, package installations, rendering pipeline changes, or architectural modifications. Explain trade-offs and confirm with the user before changing project configuration.
- **Project & Build Paths:** Keep Unity source projects separated from exported Web builds:
  - Unity source projects: `unity-projects/module2-viewer/` (Module 2) and `unity-projects/module3-game/` (Module 3).
  - Exported Web builds: `modules/module2-graphical-application/` (Module 2) and `modules/module3-webgame/` (Module 3).
- **Asset Licensing & Attribution:** Verify license terms (e.g., CC0, CC-BY, MIT) before importing any external 3D model, texture, or material, and document source attribution and license details in the module's research notes. Do not depend on unverified external assets.

### 6.2. AI Agent and User Responsibilities

- **AI Agent Responsibilities:** Author and comment C# scripts, design scene hierarchies and component wiring, write clear beginner-friendly Unity Editor procedures, review project/build settings, and maintain research documentation under `docs/research/module2/` or `docs/research/module3/`.
- **User Responsibilities (Manual Editor Operations):** Create and open Unity projects via Unity Hub, import approved assets or packages, create/edit visual scene layouts and UI in the Unity Editor, assign Inspector values and serialized references, run Play Mode checks, trigger Web Builds, and report Unity Console logs or visual observations.
- **Beginner-Friendly Instructions:** Provide step-by-step Unity Editor instructions naming exact menu paths, Editor windows (`Hierarchy`, `Inspector`, `Project`, `Console`, `Build Settings`/`Build Profiles`), GameObject names, components, property values, and `[SerializeField]` reference bindings.
- **Editor Automation:** Unity Editor scripts, supported command-line operations, and approved automation techniques may be used to reduce repetitive manual setup. Before running automation, the agent must explain what it creates or modifies, provide clear execution and inspection instructions, preserve existing serialized references, and obtain user approval before significant changes. The student should perform essential beginner-level Unity operations manually at least once to understand the underlying concepts; automation should support learning rather than replace it.
- **Unity Educational Focus:** When relevant to the current task, explain Unity-specific concepts concisely—such as MonoBehaviour lifecycle methods (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`), coordinate conventions, orbit/first-person camera mathematics, `Transform` operations, PBR materials, lighting/rendering, and physics/raycasting—following Section 3.4 and Section 4.5.

### 6.3. Scene and Component Management

- **Safe Asset Modification:** Prefer guiding the user through the Unity Editor for creating or editing scenes (`.unity`), prefabs (`.prefab`), materials (`.mat`), and project settings (`ProjectSettings/*.asset`). Avoid blind manual edits to Unity YAML files, which can corrupt serialized data or break GUID/fileID links.
- **Metadata Integrity (`.meta`):** Never move, rename, or delete Unity assets outside the Unity Editor without moving or updating their paired `.meta` files, as changing GUIDs breaks references across scenes and prefabs.
- **Deterministic Wiring:** Explicitly state the target GameObject hierarchy, attached scripts/components, required tags or layers, Inspector defaults, and serialized object references so setup is repeatable and easy to troubleshoot.

### 6.4. Unity Source Control

- **Tracked Source Files:** Commit essential Unity project files under `unity-projects/<project>/`, specifically `Assets/` (with all `.meta` files), `Packages/` (`manifest.json`, `packages-lock.json`), and `ProjectSettings/`.
- **Excluded Caches & IDE Artifacts:** Keep Unity-generated caches and IDE files (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.vs/`, `*.csproj`, `*.sln`, etc.) ignored via `.gitignore`.
- **Preserve Exported `Build/` Directories:** Do not globally ignore `Build/` or `Builds/` in `.gitignore`, because exported Unity Web builds under `modules/module2-graphical-application/` and `modules/module3-webgame/` contain a `Build/` folder required for static hosting.

### 6.5. Testing and Verification

- **Three-Stage Verification (Task-Dependent):** Verification scope depends on the current task—(1) clean C# compilation with zero Unity Console errors, (2) expected interactive behavior in Unity Editor Play Mode, and (3) browser behavior of the exported Web build both standalone and inside the Web Portal iframe. A full Unity Web build is **not** required after every individual C# implementation task; reserve browser/Web-build verification for export, integration, and browser-testing tasks unless explicitly requested.
- **Honest Verification Reporting:** Never claim that Unity compilation, Play Mode tests, or Web builds succeeded unless actually executed and observed (or confirmed via user test output).
- **Task Completion Gate:** Do not mark a `TASKS.md` item as completed (`[x]`) if required manual Unity Editor or browser verification remains pending; keep it `[/]` and list the remaining verification steps.
- **Research Documentation:** Record Unity environment versions, setup decisions, observed test results, browser/device compatibility, asset attributions, and limitations under `docs/research/module2/` or `docs/research/module3/`.

### 6.6. Web Build and Integration

- **Preserved Entry Points & Routes:** Export self-contained Web builds into `modules/module2-graphical-application/` (`#/module2`) and `modules/module3-webgame/` (`#/module3`), preserving each module's `index.html` entry point and relative paths (`./`, `../`) for GitHub Pages subpath compatibility.
- **Deployment Checks Required:** Explicitly verify build size, compression settings (e.g., Brotli/Gzip vs. uncompressed or decompression fallback), static hosting headers, and repository deployment file boundaries during the Web Build task rather than assuming defaults work on GitHub Pages.
- **Iframe Lifecycle Caveat:** Iframe embedding isolates DOM, CSS, and JavaScript globals from the portal shell, but does not guarantee independent browser process memory or automatic GPU/WebAssembly resource cleanup when switching routes; test loading, reloading, and route transitions in the portal.
