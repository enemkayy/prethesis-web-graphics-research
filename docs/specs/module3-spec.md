# Module 3 Specification – Web Games

## 1. Overview

- **Module Name:** Web Games
- **Identifier:** `module3-webgame`
- **Official Route:** `#/module3`
- **Unity Source Project:** `unity-projects/module3-game/`
- **Physical Directory (Exported Web Build):** `modules/module3-webgame/`
- **Entry Point:** `modules/module3-webgame/index.html`

This module investigates browser-based interactive game experiences using Unity, focusing on first-person movement and raycast-based spatial object interaction within a focused single-room environment.

---

## 2. Technology Stack

- **Engine & Framework:** Unity (Unity Web platform build / WebGL target; exact version, rendering pipeline, and input system to be confirmed after environment verification)
- **Scripting Language:** C#
- **Export Target:** WebGL 2.0 Web Build (HTML5, JavaScript loader, WebAssembly)
- **Frontend Container:** HTML5, CSS3, Vanilla JavaScript

---

## 3. Core Objectives & Implementation Scope

1. **Interactive Environment:**
   - Construct a single-room 3D architectural interior environment representing a study/workspace room.
   - Configure collision boundaries using Unity `BoxCollider` components to constrain player movement within the room perimeter.

2. **Player Controls:**
   - Implement first-person character movement using standard WASD keyboard inputs.
   - Implement first-person mouse-look camera controls with browser pointer lock integration.
   - *Optional:* A **top-down camera mode** remains optional and should not be implemented automatically before core features are verified.

3. **Physics & Raycast-Based Object Interaction:**
   - Implement object interaction using appropriate `Physics.Raycast()`-based mechanisms from the player camera.
   - Core object interaction requirements include **selection, movement, rotation, and placement** of interactive room/workspace objects.
   - Provide clear visual feedback (e.g., crosshair indication, selection highlight, or placement state cue) during interaction.

4. **Export & Packaging:**
   - Export a self-contained Unity Web build targeting standard desktop web browsers into `modules/module3-webgame/`.
   - Verify build size, compression settings, static hosting headers, and deployment file boundaries during the Web Build task rather than assuming them resolved.

---

## 4. Integration Requirements

- **Sandboxed Execution:** The game loads within an HTML `<iframe>` inside the main portal, scoping DOM, CSS, JavaScript globals, pointer lock, and keyboard capture to the module document. Note that iframe document isolation does not guarantee independent browser process memory or automatic GPU/WebAssembly resource cleanup when switching routes.
- **Source vs. Build Separation:** Track required Unity source files (`Assets/`, `.meta` files, `Packages/`, `ProjectSettings/`) under `unity-projects/module3-game/` while excluding generated caches and IDE artifacts via `.gitignore` (without globally ignoring `Build/`). Keep exported Web distribution files self-contained in `modules/module3-webgame/`.
- **Relative Path Enforcement:** All loader, data, and wasm files must be referenced relatively to ensure functionality under GitHub Pages hosting.
- **Scope Limit:** The implementation is strictly limited to a small, single-room demonstration prototype rather than a multi-level or complex commercial game.
