# Phase 5 – Task 5.2: Single-Room Interactive Environment (Stages A, B & C)

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.2 (Stage A: Room Blockout — Completed; Stage B1: Asset Audit — Completed; Stage B2.1: Blender Prep — Completed; Stage B2.2: Unity Validation, URP Materials & Prefabs — Completed; Stage B3: Furniture Placement — Completed; Stage C: Visual & Lighting Refinement — Completed)
- **Development Branch:** `feature/phase5-module3-webgame`
- **Target Scene:** `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity`
- **Engine Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, URP `17.6.0`, Input System `1.20.0`, Linear Color Space; Blender `5.2.2 LTS` (offline asset prep)
- **Last Updated:** 2026-12-21
- **Status:** **Task 5.2 COMPLETED (`[x]` in `TASKS.md`)** — Stages A, B1, B2.1, B2.2, B3, and C are all verified and accepted; ready to proceed to **Task 5.3 (WASD Character Movement)**. *(Sections 1–13 below preserve historical checkpoint observations recorded at each intermediate stage.)*

---

## 1. Research Objectives and Scope

### 1.1. Stage A Objectives

Task 5.2 follows an approved **Hybrid Approach**: construct the enclosed architectural shell using exact metric Unity primitives (**Stage A — Room Blockout**), then populate the interior with individually selected, properly licensed furniture and workspace objects (**Stage B — Furniture & Assets**).

Stage A aims to:

1. Create a clean production scene (`Assets/Scenes/Module3Scene.unity`) while preserving `SampleScene.unity` and `SetupVerificationLogger.cs` as immutable Task 5.1 verification artifacts.
2. Construct a watertight, dimensionally exact **6 m × 6 m × 3 m** interior workspace room from six Unity `Cube` primitives with zero gaps, zero overlapping volumes, and zero rotations.
3. Establish a maintainable parent-child scene hierarchy separating architectural geometry (`RoomRoot`), lighting (`Lighting`), and the temporary inspection camera (`Main Camera`).
4. Apply minimal neutral URP Lit graybox materials and a temporary interior preview light to inspect spatial scale, corner seams, and interior visibility.
5. Connect core 3D environment fundamentals—grayboxing, coordinate spaces, metric scaling, pivots, visual vs. collision geometry, and enclosed-room lighting—directly to the actual scene configuration.

### 1.2. Scope Boundaries

- **In Scope (Stage A):**
  - Creating `Assets/Scenes/Module3Scene.unity` via the Unity Editor.
  - Six structural `Cube` primitives (`Floor`, `NorthWall`, `SouthWall`, `EastWall`, `WestWall`, `Ceiling`).
  - Identity-transform organizational containers (`RoomRoot`, `Walls`, `Lighting`).
  - Three basic neutral URP Lit graybox materials (`Mat_Graybox_Floor`, `Mat_Graybox_Wall`, `Mat_Graybox_Ceiling`).
  - One temporary interior `Point Light` (`RoomLight`) and temporary interior inspection `Main Camera`.
  - Play Mode visual and Console check by the student, followed by an agent YAML/Git audit.
- **Out of Scope / Deferred:**
  - External furniture assets, workspace props, textures, and licensing documentation (**Task 5.2 — Stage B**).
  - WASD character locomotion (**Task 5.3**).
  - First-person mouse-look camera controls and browser Pointer Lock (**Task 5.4**).
  - Dedicated `BoxCollider` boundary configuration, physics layers, and movement collision testing (**Task 5.5**; default primitive `BoxCollider` components may remain attached during Stage A).
  - `Physics.Raycast()` object selection, movement, rotation, and placement (**Task 5.6**).
  - Unity Web build export and portal integration (**Tasks 5.7–5.9**).

---

## 2. Technical Rationale and Core Concepts

### 2.1. Why Start with a Hybrid Approach and Stage A Grayboxing?

**Grayboxing** (also called *blockout* or *whiteboxing*) builds playable architecture from simple, untextured geometric primitives before importing final art assets. Separating Stage A (primitive shell) from Stage B (licensed furniture) offers three practical research advantages:

1. **Deterministic Spatial Accuracy:** Architectural dimensions (`6 m × 6 m × 3 m`) are exact mathematical bounds rather than inferred from imported third-party meshes whose origins or units may vary.
2. **Early Ergonomic Validation:** Inspecting room scale and sightlines from realistic human eye height (`y = 1.6 m`) verifies that the room feels proportioned for first-person navigation and future furniture arrangement before committing asset-import effort.
3. **Clean Web Build Baseline:** Six `Cube` primitives represent only `6 × 12 = 72` triangles total (using Unity's single built-in Cube mesh shared across all six `MeshFilter` instances), adding negligible static `.data` payload compared with imported high-poly furniture meshes.

### 2.2. World Space vs. Local Space Coordinates

Unity uses a **left-handed, Y-up** world-space coordinate system (`+X` right, `+Y` up, `+Z` forward):
- **World space** describes an object's absolute position, rotation, and scale relative to the scene origin `(0, 0, 0)`.
- **Local space** describes an object's `Transform` relative to its immediate parent `GameObject`.

In `Module3Scene`, all container GameObjects (`RoomRoot`, `Walls`, and `Lighting`) use **identity transforms**:
- `Position = (0, 0, 0)`
- `Rotation = (0, 0, 0)`
- `Scale = (1, 1, 1)`

Because every parent uses an identity transform, each child wall, floor, and ceiling displays **identical** coordinates in local space and world space. If a parent container were accidentally scaled (e.g., `(2, 1, 1)`) or offset, every child's world dimensions would be silently multiplied or shifted, breaking the metric interior bounds and distorting child colliders.

### 2.3. Metric Scaling and Primitive Geometry

By engine and physics convention in Unity, **1 world unit = 1 meter**. Standardizing on meters ensures that camera eye height (`1.6 m`), future desk height (`~0.75 m`), doorway clearances, and `CharacterController` capsule dimensions (`~1.8 m` tall, `~0.35 m` radius) behave realistically under PhysX gravity (`-9.81 m/s²`).

Unity's built-in **Cube primitive** (`1 × 1 × 1` units) is centered at `(0, 0, 0)` in its own mesh space, spanning `[-0.5, +0.5]` along each local axis. Non-uniformly scaling a `Cube` to `(sx, sy, sz)` yields an axis-aligned rectangular slab of exact physical dimensions `sx × sy × sz` meters.

### 2.4. Parent-Child Transform Relationships

Grouping related GameObjects under empty containers (`RoomRoot`, `Walls`, `Lighting`) provides:
- **Logical organization** in the **Hierarchy** window so architectural shells, lights, and future interactive props remain separated.
- **Transform inheritance** (moving `RoomRoot` later would move the entire room rigidly as a unit—though during authoring we keep `RoomRoot` at `(0, 0, 0)`).
- **Predictable raycasting/layer workflows** in later tasks (e.g., separating static room architecture from movable workspace objects).

### 2.5. Object Pivots and Spatial Alignment

Because a `Cube` primitive's **pivot** lies at its **geometric center** rather than on its bottom or inner face, placing a slab flush against a target surface requires offsetting its center by **half its thickness** along the surface normal:

$$\text{center} = \text{surface} \pm \frac{\text{thickness}}{2}$$

For example, to make the top face of a `0.2 m`-thick `Floor` sit exactly at world `y = 0`, its center must sit at `y = 0 - 0.2 / 2 = -0.1`. Likewise, to keep the `NorthWall`'s interior face at `z = +3.0` with thickness `0.15 m`, its center must sit at `z = 3.0 + 0.15 / 2 = +3.075`.

### 2.6. Visual Geometry vs. Collision Geometry

Each Unity `Cube` primitive starts with two distinct subsystems attached:
- **Visual geometry:** `MeshFilter` (references the built-in Cube mesh triangles) + `MeshRenderer` (draws those triangles using a URP `Material`).
- **Collision geometry:** `BoxCollider` (an analytical box volume used by PhysX for character collision and `Physics.Raycast()` queries).

In Stage A, default `BoxCollider` components remain on the six room slabs because each visual box matches its collision volume exactly (`Size: (1, 1, 1)` scaled by the `Transform`). However, visual meshes and colliders remain conceptually separate: in **Task 5.5**, collision boundaries will be deliberately audited, configured, and tested against character locomotion; and in **Stage B**, complex imported furniture meshes may use simplified `BoxCollider` proxies instead of expensive `MeshCollider` triangles.

### 2.7. Lighting in an Enclosed 3D Environment

An enclosed six-wall room behaves differently from an open exterior template scene (`SampleScene.unity`):
- **Why a Directional Light alone is unsuitable inside a closed box:** A `Directional Light` simulates infinitely distant sunlight parallel across the entire scene. Once `Ceiling` and four walls enclose the space and cast shadows, the `Directional Light` is blocked from hitting the interior floor and walls (leaving only indirect/skybox ambient illumination if unbaked).
- **Temporary Interior Preview Light:** Placing a realtime `Point Light` (`RoomLight`) inside the ceiling space illuminates all six interior faces radially using URP's physically inspired **inverse-square distance attenuation** ($\propto 1/d^2$ windowed smoothly to `Range`).
- **Positioning against inverse-square hotspots:** Placing `RoomLight` too close to `Ceiling` (e.g., `0.25 m`) creates a harsh overexposed hotspot ($1/0.25^2 = 16$) relative to the floor ($1/2.75^2 \approx 0.132$). Lowering the temporary preview light slightly to `y = 2.4 m` (`0.6 m` below the ceiling) yields a much more even graybox inspection view ($1/0.6^2 \approx 2.78$ vs. $1/2.4^2 \approx 0.174$).
- **Observed URP Pipeline Note (from project assets):** Direct inspection of `unity-projects/module3-game/Assets/Settings/` confirms that `PC_RPAsset.asset` enables additional-light shadows (`m_AdditionalLightShadowsSupported: 1`), whereas `Mobile_RPAsset.asset` (default for `WebGL`) disables them (`m_AdditionalLightShadowsSupported: 0`). For Stage A grayboxing, keeping `RoomLight` shadows set to **No Shadows** avoids confusion across tiers while final interior lighting strategy (baked/mixed/realtime) is deferred to visual polish.
- **Unbaked Skybox Ambient Caveat:** In URP's default `Basic (URP)` scene template, the environment lighting source uses the default Skybox probe, so even without lights, enclosed walls may receive subtle flat ambient tint rather than turning completely black.

---

## 3. Room Dimensions and Mathematical Verification

### 3.1. Target Architectural Specification

| Parameter | Value |
|---|---|
| Interior Width (`X` axis) | `6.00 m` (`x ∈ [-3.00, +3.00]`) |
| Interior Depth (`Z` axis) | `6.00 m` (`z ∈ [-3.00, +3.00]`) |
| Interior Height (`Y` axis) | `3.00 m` (`y ∈ [0.00, +3.00]`) |
| Wall Thickness | `0.15 m` |
| Floor Thickness | `0.20 m` |
| Ceiling Thickness | `0.15 m` |
| Exterior Footprint (`X × Z`) | `6.30 m × 6.30 m` (`6.00 + 2 × 0.15`) |
| Total Exterior Height (`Y`) | `3.35 m` (`0.20 + 3.00 + 0.15`, spanning `y ∈ [-0.20, +3.15]`) |
| Rotation of All Six Slabs | `(0, 0, 0)` |

### 3.2. Primitive Transform Table and Exact Axis-Aligned Bounds

Because each `Cube` spans `[pos - scale/2, pos + scale/2]` along X, Y, and Z:

| Object | Position `(X, Y, Z)` | Scale `(X, Y, Z)` | X Bounds `[min, max]` | Y Bounds `[min, max]` | Z Bounds `[min, max]` |
|---|---|---|---|---|---|
| `Floor` | `(0, -0.1, 0)` | `(6.3, 0.2, 6.3)` | `[-3.15, +3.15]` | `[-0.20, 0.00]` | `[-3.15, +3.15]` |
| `NorthWall` | `(0, 1.5, 3.075)` | `(6.3, 3, 0.15)` | `[-3.15, +3.15]` | `[0.00, +3.00]` | `[+3.00, +3.15]` |
| `SouthWall` | `(0, 1.5, -3.075)` | `(6.3, 3, 0.15)` | `[-3.15, +3.15]` | `[0.00, +3.00]` | `[-3.15, -3.00]` |
| `EastWall` | `(3.075, 1.5, 0)` | `(0.15, 3, 6)` | `[+3.00, +3.15]` | `[0.00, +3.00]` | `[-3.00, +3.00]` |
| `WestWall` | `(-3.075, 1.5, 0)` | `(0.15, 3, 6)` | `[-3.15, -3.00]` | `[0.00, +3.00]` | `[-3.00, +3.00]` |
| `Ceiling` | `(0, 3.075, 0)` | `(6.3, 0.15, 6.3)` | `[-3.15, +3.15]` | `[+3.00, +3.15]` | `[-3.15, +3.15]` |

### 3.3. Why This Construction Has Zero Gaps and Zero Intersecting Volumes

1. **Ground Plane Alignment (`y = 0`):** `Floor` spans `y ∈ [-0.20, 0.00]`, placing the walkable surface exactly at `y = 0.00`. All four walls start at `y = 1.5 - 3/2 = 0.00` and end at `y = 1.5 + 3/2 = 3.00`, meeting `Floor` (`y = 0.00`) and `Ceiling` (`y = 3.075 - 0.15/2 = 3.00`) face-to-face with zero overlap and zero gap.
2. **Corner Joinery Strategy (Butt Joints, No Overlap):**
   - `NorthWall` and `SouthWall` extend the **full exterior width** (`scale X = 6.3`, covering `x ∈ [-3.15, +3.15]`), sealing the outer wall corners.
   - `EastWall` and `WestWall` use **interior depth only** (`scale Z = 6.0`, covering `z ∈ [-3.00, +3.00]`), fitting snugly between the inner faces of `SouthWall` (`z = -3.00`) and `NorthWall` (`z = +3.00`).
   - If `EastWall` and `WestWall` had mistakenly used `scale Z = 6.3`, all four corners would have produced `0.15 × 3.0 × 0.15 m` intersecting volumes, causing **Z-fighting** (flickering coplanar faces) on exterior walls.
3. **Top & Bottom Slab Coverage:** Both `Floor` and `Ceiling` span `[-3.15, +3.15]` on X and Z, capping the outer perimeter of all four walls so no diagonal light-leak seams exist from outside.
4. **Top-Down Corner Seam Diagram (`Y ∈ [0, 3]`):**

```text
          z = +3.15  +-------------------------------------------+
                     |                 NorthWall                 | (6.30 x 0.15)
          z = +3.00  +----+---------------------------------+----+
                     |    |                                 |    |
                     |West|       Interior Workspace        |East|
                     |Wall|         6.00 m x 6.00 m         |Wall| (0.15 x 6.00)
                     |    |          (y: 0 -> 3 m)          |    |
          z = -3.00  +----+---------------------------------+----+
                     |                 SouthWall                 | (6.30 x 0.15)
          z = -3.15  +-------------------------------------------+
                    x=-3.15  -3.00                       +3.00  +3.15
```

---

## 4. Scene Hierarchy and Temporary Setup

```text
Module3Scene
├── RoomRoot                 # Empty GameObject | Pos (0,0,0), Rot (0,0,0), Scale (1,1,1)
│   ├── Floor                # Cube primitive   | Pos (0,-0.1,0),   Scale (6.3,0.2,6.3)
│   ├── Walls                # Empty GameObject | Pos (0,0,0), Rot (0,0,0), Scale (1,1,1)
│   │   ├── NorthWall        # Cube primitive   | Pos (0,1.5,3.075),  Scale (6.3,3,0.15)
│   │   ├── SouthWall        # Cube primitive   | Pos (0,1.5,-3.075), Scale (6.3,3,0.15)
│   │   ├── EastWall         # Cube primitive   | Pos (3.075,1.5,0),  Scale (0.15,3,6)
│   │   └── WestWall         # Cube primitive   | Pos (-3.075,1.5,0), Scale (0.15,3,6)
│   └── Ceiling              # Cube primitive   | Pos (0,3.075,0),    Scale (6.3,0.15,6.3)
├── Lighting                 # Empty GameObject | Pos (0,0,0), Rot (0,0,0), Scale (1,1,1)
│   └── RoomLight            # Point Light      | Pos (0,2.4,0),    Range 10, No Shadows
└── Main Camera              # Camera (URP)     | Pos (-2.2,1.6,-2.2), Rot (0,45,0), FOV 60°
```

### Temporary Camera Framing Rationale

- **Position `(-2.2, 1.6, -2.2)`:** Inside the southwest corner, `0.8 m` clear of both `WestWall` (`x = -3.0`) and `SouthWall` (`z = -3.0`), safely outside the camera's `near clip plane` (`0.3 m`). Eye height `y = 1.6 m` previews realistic first-person scale.
- **Rotation `(0, 45, 0)` (with `FOV = 60°`):** Looking diagonally toward the northeast corner (`+X, +Z`, distance `7.35 m`), a standard 16:9 viewport (`~91.5°` horizontal FOV) frames `NorthWall`, `EastWall`, their vertical corner seam, `Floor`, and `Ceiling` simultaneously in **Game View**.

---

## 5. Manual Implementation Procedure (Unity Editor)

*(Follow directly inside `unity-projects/module3-game/` — do **not** edit `.unity` YAML manually.)*

1. **Create `Module3Scene.unity`:** `File → New Scene` → select **Basic (URP)** → **Create** → immediately save via `File → Save As...` to `Assets/Scenes/Module3Scene.unity`. Confirm `Assets/Scenes/SampleScene.unity` and `Assets/Scripts/SetupVerificationLogger.cs` remain untouched.
2. **Remove template exterior light:** Select the default `Directional Light` in **Hierarchy** and delete it (`Delete`) so only the interior preview light illuminates the enclosed blockout.
3. **Create container GameObjects (Identity Transforms):**
   - Right-click empty area of **Hierarchy** → **Create Empty** → rename to `RoomRoot`; confirm Transform `Position (0,0,0)`, `Rotation (0,0,0)`, `Scale (1,1,1)`.
   - Right-click `RoomRoot` → **Create Empty** → rename to `Walls`; confirm identity Transform.
   - Right-click empty area of **Hierarchy** → **Create Empty** → rename to `Lighting`; confirm identity Transform.
4. **Create the six `Cube` primitives** (using the exact values in Section 3.2, all `Rotation = (0,0,0)`):
   - Right-click `RoomRoot` → **3D Object → Cube** → `Floor` and `Ceiling`.
   - Right-click `Walls` → **3D Object → Cube** → `NorthWall`, `SouthWall`, `EastWall`, `WestWall`.
5. **Create neutral graybox URP Lit materials** in `Assets/Materials/` (`Right-click → Create → Material`):
   - `Mat_Graybox_Floor`: Shader `Universal Render Pipeline/Lit`, Base Map `#6E737B` (medium-dark cool gray), Metallic `0`, Smoothness `0.15`.
   - `Mat_Graybox_Wall`: Shader `Universal Render Pipeline/Lit`, Base Map `#C8CDD4` (neutral light gray), Metallic `0`, Smoothness `0.1`.
   - `Mat_Graybox_Ceiling`: Shader `Universal Render Pipeline/Lit`, Base Map `#E2E5E9` (off-white matte), Metallic `0`, Smoothness `0.1`.
   - Assign materials to `Floor`, the four wall objects, and `Ceiling`. (Subtle value contrast makes floor/wall/ceiling boundaries immediately readable without applying final aesthetic polish.)
6. **Add temporary interior light:**
   - Right-click `Lighting` → **Light → Point Light** → rename to `RoomLight`.
   - Set **Transform Position** `(0, 2.4, 0)`, **Rotation** `(0, 0, 0)`, **Scale** `(1, 1, 1)`.
   - Set **Color** `#FFF8EE`, **Mode** `Realtime`, **Range** `10`, **Shadow Type** `No Shadows`.
   - Set **Intensity** starting around `10` (adjust visually in **Game View** depending on Unity 6's active light unit so the walls read clearly without clipping the ceiling).
7. **Position `Main Camera`:**
   - Select `Main Camera` (confirm `UniversalAdditionalCameraData` is attached from the `Basic (URP)` template).
   - Set **Transform Position** `(-2.2, 1.6, -2.2)`, **Rotation** `(0, 45, 0)`, **Scale** `(1, 1, 1)`.
   - Confirm `Field of View` is `60`, `Near Clip Plane` is `0.3`, `Far Clip Plane` is `1000`.
8. **Save & Verify in Play Mode:** Press `Ctrl+S`, clear **Console**, click **Play**, inspect **Game View**, pause/check **Scene View** from inside and outside all four corners for gaps/Z-fighting, confirm **0 Console errors**, then exit Play Mode.

---

## 6. Observed Verification Results

> **Attribution Policy (`AGENTS.md` §4.4 & §6.5):** Agent-verified repository checks are strictly separated from student-observed Unity Editor results. Planned checks are **not** marked passed until actually executed.

### 6.1. Agent-Verified Pre-Implementation Audit (`2026-12-20`)

- **Git Branch & HEAD:** `feature/phase5-module3-webgame`, HEAD `53987d5` (`feat(module3): initialize Unity project and verify scene setup`), following `652acec` (`docs: update project architecture and deployment documentation`).
- **Pre-Task Working Tree:** Clean (`git status --short` empty before Stage A edits).
- **Task 5.1 Status:** Confirmed `[x]` in `TASKS.md`; updated only Task 5.2 to `[/]`.
- **Existing Unity Project (`unity-projects/module3-game/`):** Confirmed `Assets/Scenes/SampleScene.unity`, `Assets/Scripts/SetupVerificationLogger.cs`, `Assets/Materials/`, `Assets/Prefabs/`, and URP pipeline assets (`PC_RPAsset.asset`, `Mobile_RPAsset.asset`) are present.
- **URP Additional Light Shadow Check:** Verified `PC_RPAsset.asset:49` (`m_AdditionalLightShadowsSupported: 1`) vs. `Mobile_RPAsset.asset:49` (`m_AdditionalLightShadowsSupported: 0`).
- **Mathematical Geometry Audit:** Verified all six primitive bounds yield exact `6.00 m × 6.00 m × 3.00 m` interior space with zero gaps and zero overlapping volumes (Section 3.2).
- **Isolation Check:** Zero edits to Module 1, Module 2, Module 4, shared portal files, `SampleScene.unity`, `SetupVerificationLogger.cs`, or `.github/workflows/deploy-pages.yml`.

### 6.2. Agent-Verified Post-Setup Scene & Repository Audit (`2026-12-20`)

Inspected directly from `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity`, `Assets/Materials/*.mat`, paired `.meta` files, and Git CLI:

- **Git Branch & Scope Isolation:**
  - Branch `feature/phase5-module3-webgame`.
  - Modified tracked files: `TASKS.md` (Task 5.2 `[/]`) and `unity-projects/module3-game/ProjectSettings/URPProjectSettings.asset` (Unity Editor automatically appended `m_ProjectSettingFolderPath: URPDefaultResources` when creating URP materials).
  - New untracked files in `unity-projects/module3-game/`: `Assets/Scenes/Module3Scene.unity` (+ `.meta`, `guid: 2ab2681a82e8beb4d8373f5fb8336825`) and three graybox materials (`Mat_Graybox_Floor.mat`, `Mat_Graybox_Wall.mat`, `Mat_Graybox_Ceiling.mat` + `.meta`).
  - Zero modifications to Module 1, Module 2, Module 4, portal shell (`index.html`, `css/`, `js/`), `.gitignore`, or `.github/workflows/deploy-pages.yml`.
- **Task 5.1 Artifacts Preserved:** Confirmed `Assets/Scenes/SampleScene.unity` and `Assets/Scripts/SetupVerificationLogger.cs` remain present and unmodified (`git diff --stat` empty), and are not referenced inside `Module3Scene.unity`.
- **Metadata & Git Boundary Integrity:**
  - `0` nested `.git` directories inside `unity-projects/module3-game/`.
  - `30/30` non-`.meta` items under `Assets/` have paired `.meta` files (`0` missing `.meta`).
- **Serialized Hierarchy & Identity Container Transforms (`Module3Scene.unity`, `SceneRoots` lines 1160–1165):**
  - Root GameObjects: `Main Camera` (`&961739749`), `RoomRoot` (`&2086490594`), `Lighting` (`&2108393263`).
  - `RoomRoot`, `Walls` (`&1407333351`, child of `RoomRoot`), and `Lighting` all use exact identity transforms: `Pos (0, 0, 0)`, `Rot (0, 0, 0, 1)`, `Scale (1, 1, 1)`.
  - `RoomRoot` children: `Walls` (`NorthWall`, `SouthWall`, `EastWall`, `WestWall`), `Floor`, `Ceiling`.
  - `Lighting` child: `RoomLight`.
  - Confirmed absent: `VerificationFloor`, `VerificationCube`, `SetupVerificationLogger`, `Directional Light`.
- **Serialized Room Primitives, Colliders & Mathematical Bounds Check:**
  - All six room slabs use Unity's built-in `Cube` mesh (`fileID: 10202`), exact zero rotations `(0, 0, 0, 1)`, enabled non-trigger `BoxCollider` components (`m_Size: (1, 1, 1)`, `m_Center: (0, 0, 0)`), and exact approved transforms:
    - `Floor` (lines 981–1092): `Pos (0, -0.1, 0)`, `Scale (6.3, 0.2, 6.3)` → `X [-3.15, +3.15]`, `Y [-0.20, 0.00]`, `Z [-3.15, +3.15]`.
    - `NorthWall` (lines 234–345): `Pos (0, 1.5, 3.075)`, `Scale (6.3, 3, 0.15)` → `X [-3.15, +3.15]`, `Y [0.00, +3.00]`, `Z [+3.00, +3.15]`.
    - `SouthWall` (lines 595–706): `Pos (0, 1.5, -3.075)`, `Scale (6.3, 3, 0.15)` → `X [-3.15, +3.15]`, `Y [0.00, +3.00]`, `Z [-3.15, -3.00]`.
    - `EastWall` (lines 869–980): `Pos (3.075, 1.5, 0)`, `Scale (0.15, 3, 6)` → `X [+3.00, +3.15]`, `Y [0.00, +3.00]`, `Z [-3.00, +3.00]`.
    - `WestWall` (lines 483–594): `Pos (-3.075, 1.5, 0)`, `Scale (0.15, 3, 6)` → `X [-3.15, -3.00]`, `Y [0.00, +3.00]`, `Z [-3.00, +3.00]`.
    - `Ceiling` (lines 122–233): `Pos (0, 3.075, 0)`, `Scale (6.3, 0.15, 6.3)` → `X [-3.15, +3.15]`, `Y [+3.00, +3.15]`, `Z [-3.15, +3.15]`.
  - **Mathematical Boundary Result:** Exact `6.00 m × 6.00 m × 3.00 m` interior volume with **`0` geometric gaps** and **`0` intersecting volumes**. *(Note: This verifies mathematical face-to-face contact from serialized transforms; visual light leakage and all-angle visual seams were not independently rendered by the agent.)*
- **Materials & Serialized References (URP/Lit `guid: 933532a4fcc9baf4fa0491de14d08ed7`, `Opaque`, `_Metallic: 0`):**
  - `Mat_Graybox_Floor.mat` (`guid: 0ef76e8a0d111ee4492ab046d19f38b9`): `_BaseColor = (0.43137255, 0.4509804, 0.48235294, 1)` (`#6E737B`), `_Smoothness = 0.15` → assigned to `Floor`.
  - `Mat_Graybox_Wall.mat` (`guid: c0f4c5fc8b43eb5428373c5e2b781192`): `_BaseColor = (0.78431374, 0.8039216, 0.83137256, 1)` (`#C8CDD4`), `_Smoothness = 0.1` → assigned to `NorthWall`, `SouthWall`, `EastWall`, `WestWall`.
  - `Mat_Graybox_Ceiling.mat` (`guid: b0295b24920dbb341a3340862df04a6f`): `_BaseColor = (0.8862745, 0.8980392, 0.9137255, 1)` (`#E2E5E9`), `_Smoothness = 0.1` → assigned to `Ceiling`.
- **Serialized `RoomLight` & `Main Camera` Verification:**
  - `RoomLight` (lines 707–833): child of `Lighting`, `Pos (0, 2.4, 0)`, `Rot (0, 0, 0)`, `m_Type: 2` (Point), `m_Lightmapping: 4` (Realtime), `m_Color: (1, 0.972549, 0.93333334, 1)` (`#FFF8EE`), `m_Intensity: 10`, `m_Range: 10`, `m_Shadows.m_Type: 0` (No Shadows), `UniversalAdditionalLightData` attached.
  - `Main Camera` (lines 346–482): root object, `Tag: MainCamera`, `Pos (-2.2, 1.6, -2.2)`, `Rot (0, 45, 0)`, `Perspective`, `FOV: 60°`, `Near: 0.3`, `Far: 1000`, `AudioListener` and `UniversalAdditionalCameraData` attached.

### 6.3. Student-Observed Play Mode Results (Reported `2026-12-20`)

*(Observed by the student in Unity Editor Play Mode and reviewed through screenshots; not independently executed by the AI agent.)*

- The enclosed room rendered successfully in **Game View** with `Floor`, walls, and `Ceiling` clearly distinguishable.
- Interior lighting (`RoomLight`) was functional and camera framing matched the approved diagonal corner design.
- Unity **Console** displayed **0 logs, 0 warnings, and 0 errors**.
- **Visual Observation Logged:** A noticeable bright region appeared on the ceiling directly above the temporary `Point Light` (`0.6 m` below `Ceiling` at `Intensity = 10` under inverse-square attenuation). Logged for Stage C lighting refinement.

### 6.4. Stage A Final Acceptance Checklist

All Stage A acceptance criteria are satisfied (**Stage A: Completed**). Task 5.2 remains **In Progress (`[/]`)** in `TASKS.md` pending Stage B and Stage C.

| # | Stage A Acceptance Criterion | Status | Verification Attribution |
|---:|---|---|---|
| 1 | `Assets/Scenes/Module3Scene.unity` + `.meta` created while preserving `SampleScene.unity` and `SetupVerificationLogger.cs`. | **Passed** | Student-executed; agent-verified on disk and via `git diff`. |
| 2 | `VerificationFloor`, `VerificationCube`, and `SetupVerificationLogger` absent from `Module3Scene.unity`. | **Passed** | Agent-verified directly in `Module3Scene.unity`. |
| 3 | Exact hierarchy (`RoomRoot`, `Floor`, `Walls` → 4 walls, `Ceiling`, `Lighting` → `RoomLight`, `Main Camera`) with identity container transforms. | **Passed** | Agent-verified directly in `Module3Scene.unity`. |
| 4 | All six room primitives match approved positions, scales, zero rotations, default `BoxCollider`s, and exact `6×6×3 m` interior bounds with `0` geometric gaps or overlaps. | **Passed** | Agent-verified mathematically from serialized transforms. |
| 5 | Neutral URP Lit materials (`Mat_Graybox_Floor`, `Mat_Graybox_Wall`, `Mat_Graybox_Ceiling`) match approved colors/PBR values and serialized GUID references. | **Passed** | Agent-verified directly in `.mat`, `.mat.meta`, and `Module3Scene.unity`. |
| 6 | `RoomLight` and `Main Camera` match approved transforms and component settings. | **Passed** | Agent-verified directly in `Module3Scene.unity`. |
| 7 | Play Mode renders the enclosed room cleanly in **Game View** with **0 Console errors**. | **Passed** | Student-observed (`0 logs, 0 warnings, 0 errors`; ceiling hotspot noted for Stage C). |
| 8 | Metadata integrity (`0` missing `.meta`, `0` nested `.git`) and strict module/portal isolation preserved. | **Passed** | Agent-verified (`30/30` paired `.meta` files, `git status --short`). |

---

## 7. Current Limitations and Remaining Work (Stage B & Stage C)

### 7.1. Observed Stage A Limitations

1. **Ceiling Hotspot from Temporary Point Light:** Student Play Mode screenshots showed a noticeable bright region on `Ceiling` directly above `RoomLight` (`Pos (0, 2.4, 0)`, `Intensity = 10`). Because URP uses inverse-square falloff ($1/d^2$), the ceiling (`d = 0.6 m`) receives significantly higher irradiance than the floor (`d = 2.4 m`). This is acceptable for Stage A grayboxing and will be resolved in **Stage C** (e.g., ceiling fixture geometry, softer multi-light/ambient balance, or baked/mixed lighting evaluation).
2. **Visual Seam / Light-Leakage Scope:** Mathematical face-to-face alignment (`0` gaps, `0` overlaps) is verified from serialized transforms, and the student verified the main interior Game View; full 360° interior/exterior light-leak testing under final lighting remains part of **Stage C**.
3. **Unpopulated Empty Shell:** No workspace furniture or interactive props exist yet (**Stage B**).
4. **Unconfigured `EditorBuildSettings`:** `SampleScene.unity` remains the only scene listed in `EditorBuildSettings.asset`; `Module3Scene.unity` will be registered in the build scene list once Task 5.2–5.7 preparation requires it.
5. **No Player Controls, Dedicated Boundary Tests, or Web Build:** Default `BoxCollider` components are attached, but WASD locomotion (**Task 5.3**), mouse-look (**Task 5.4**), dedicated collision boundary tuning (**Task 5.5**), `Physics.Raycast()` interaction (**Task 5.6**), and WebGL export/portal integration (**Tasks 5.7–5.9**) are not yet implemented.

### 7.2. Remaining Task 5.2 Roadmap

- **Stage B — Furniture & Assets (Next):** Select and verify appropriately licensed workspace furniture/props (e.g., desk, chair, desktop PC case/monitor/accessories aligned with the shared workspace scenario), document asset attribution/licenses, import into `Assets/`, scale to metric room dimensions, and organize under clean scene hierarchy containers.
- **Stage C — Visual & Lighting Refinement:** Replace temporary graybox materials and single preview `Point Light` with cohesive interior materials and balanced lighting that eliminates the ceiling hotspot while staying compatible with WebGL (`Mobile_RPAsset`), then run final Task 5.2 acceptance verification before marking Task 5.2 `[x]`.

---

## 8. Hands-on Experiments (Optional Student Exploration)

*(Perform temporarily without saving permanent destructive changes—or revert with `Ctrl+Z` immediately after observing.)*

1. **Corner Overlap / Z-Fighting Observation:**
   - *Action:* In **Scene View**, orbit to an exterior corner where `NorthWall` meets `EastWall`. Temporarily change `EastWall` `Scale Z` from `6` to `6.3`.
   - *Expected Result:* Flickering diagonal/striping patterns (**Z-fighting**) appear on the outer corner face where the two walls occupy identical coordinates (`x = 3.15, z = 3.075`). Press `Ctrl+Z` to restore `Scale Z = 6`.
   - *Why:* Two coplanar triangles share identical depth-buffer values, so floating-point precision alternates which wall wins the depth test as the camera moves.
2. **Parent Scale Distortion Check:**
   - *Action:* Temporarily change `RoomRoot` `Scale X` from `1` to `1.5`, inspect the room in **Game View**, then press `Ctrl+Z`.
   - *Expected Result:* Every child widens by 1.5× along X—even though each wall's **local** `Scale` in the Inspector still appears unchanged—breaking the `6 m` width and thickening `EastWall`/`WestWall` to `0.225 m`.
   - *Why:* World transform matrices compose parent scale onto children recursively.
3. **Point Light Range & Inverse-Square Falloff Check:**
   - *Action:* Select `RoomLight` and temporarily move its `Position Y` from `2.4` up to `2.95` (`0.05 m` from `Ceiling`), then `Ctrl+Z`.
   - *Expected Result:* A bright blown-out circle appears directly above the light while the lower room dims dramatically relative to the hotspot.
   - *Why:* Physical inverse-square attenuation scales irradiance by $1/d^2$, amplifying proximity to nearby surfaces rapidly.

---

## 9. Knowledge Check

### Questions

1. Why do `EastWall` and `WestWall` use `Scale Z = 6` while `NorthWall` and `SouthWall` use `Scale X = 6.3`?
2. Why is `Floor` placed at `Y = -0.1` instead of `Y = 0` when its height (`Scale Y`) is `0.2`?
3. What happens to the world-space positions and dimensions of the walls if `RoomRoot` has a non-identity `Scale` such as `(1.2, 1, 1)`?
4. Why does replacing the default `Directional Light` with an interior `Point Light` make more sense when grayboxing an enclosed six-wall room?
5. How do a `Cube` primitive's `MeshRenderer` and `BoxCollider` differ conceptually, and why does Stage A keep them aligned?

### Separate Answer Key

1. `NorthWall` and `SouthWall` span the full exterior width (`6.0 + 2 × 0.15 = 6.3 m`) to close the corners. `EastWall` and `WestWall` only need to span the **interior** gap between their inner faces (`z ∈ [-3.0, +3.0]`, length `6.0 m`). Using `6.3` on all four walls would create overlapping `0.15 × 3 × 0.15 m` corner volumes and cause Z-fighting.
2. Unity's `Cube` primitive pivot sits at its geometric center. To align the **top walkable surface** of a `0.2 m`-thick slab with world `y = 0`, its center must shift downward by half its thickness (`0 - 0.2 / 2 = -0.1`).
3. Child transforms inherit their parent's scale matrix. All child wall X offsets and wall thicknesses (`EastWall`/`WestWall`) would silently stretch by `1.2×`, breaking exact metric room bounds even though each wall's local Inspector values look unchanged.
4. A `Directional Light` casts parallel rays from outside the room; once the enclosed `Ceiling` and walls block those rays (with shadows on), the interior loses direct lighting. An interior `Point Light` radiates from inside the room onto all six walls, floor, and ceiling surfaces.
5. `MeshRenderer` (with `MeshFilter`) controls **visual** triangles sent to the GPU, whereas `BoxCollider` controls the **physics** volume used by collisions and `Physics.Raycast()`. Keeping them aligned ensures what the player sees matches where physical contact happens, while future Stage B furniture may intentionally use simpler box colliders than their visual meshes.

---

## 10. References

- **Unity `6000.6` Official Documentation:**
  - *Transforms & Parent-Child Hierarchies:* https://docs.unity3d.com/6000.6/Documentation/Manual/Transforms.html
  - *Primitive and placeholder objects (`Cube` unit dimensions):* https://docs.unity3d.com/6000.6/Documentation/Manual/PrimitiveObjects.html
  - *Introduction to colliders (`BoxCollider`):* https://docs.unity3d.com/6000.6/Documentation/Manual/CollidersOverview.html
  - *Types of lights (`Point Light` vs. `Directional Light`):* https://docs.unity3d.com/6000.6/Documentation/Manual/lighting-light-sources.html
  - *Universal Render Pipeline Lit Shader:* https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.6/manual/lit-shader.html
- **Project Internal References:**
  - [docs/specs/module3-spec.md](../../specs/module3-spec.md)
  - [docs/research/module3/task5.1-unity-project-setup.md](./task5.1-unity-project-setup.md)
  - [docs/research/module3/asset-attribution.md](./asset-attribution.md)
  - [docs/ARCHITECTURE.md](../../ARCHITECTURE.md)

---

## 11. Stage B1 & Stage B2.1 — Asset Selection, Licensing Audit & Blender Preparation

### 11.1. Accepted Stage B1 Findings & Workflow Rationale

During Stage B1 (`2026-12-21`), a read-only binary and licensing audit of the **Office Low Poly Pack** by Victor MEUNIER (`MrEliptik`, `https://mreliptik.itch.io/office-low-poly-pack`, **CC0 1.0 Universal**) examined all 28 `.glb` files in `D:\Dev\Workspace_code\gLTF\` and `office_pack.zip`:

- **License & Provenance:** CC0 1.0 explicitly allows modification, extraction, and redistribution in public WebGL builds without mandatory attribution (voluntary credit documented in [asset-attribution.md](./asset-attribution.md)).
- **Anomalies Diagnosed:**
  1. `desktop.glb` and `mousepad.glb` (`132` bytes each) are valid GLB 2.0 containers with empty scenes (`0` nodes, `0` meshes) inside the original distributed ZIP archive.
  2. `all_objects.glb` (`25.74 MB`, `319,647` tris) contains a separately identifiable desktop PC tower (`node[5]: PC`, `1,688` verts, `1,092` tris, 3 material slots).
  3. `keyboard.glb` (`8.44 MB`, `229,344` verts, `93,348` GLB tris) contains **0 embedded textures**; visual preview inspection in Stage B2.1 proved that `96.5%` of its triangles (`90,110` tris across `GreyLight` + `White`) were 3D extruded Latin and Cyrillic text glyphs sitting atop intact black 3D keycaps (`3,172` tris) and chassis (`60` tris).
  4. Core furniture models were authored ~`1.3×–1.6×` larger than real-world metric scale with unapplied non-uniform Blender node scales and width aligned along glTF `Z`.
- **Approved Blender-to-FBX Rationale:** Using locally installed **Blender `5.2.2 LTS`** (`E:\Program Files\Blender Foundation\Blender 5.2\blender.exe`) to export clean FBX assets avoids installing `com.unity.cloud.gltfast` (zero new Unity packages or WebGL runtime dependencies) while directly resolving `PC` extraction, `keyboard` glyph cleanup, metric scale normalization, pivot alignment, and orientation consistency.

### 11.2. Stage B2.1 Preparation Procedure & FBX Export Settings

Prepared assets were staged outside the Git repository at `D:\Dev\Workspace_code\module3-prepared-assets\` (with Workbench preview renders under `previews\`), keeping every original `.glb` and `office_pack.zip` unmodified.

1. **Pilot Validation (`desk_big.glb` → `DeskBig.fbx`):** Confirmed Blender's glTF importer sets `rotation_mode = 'QUATERNION'` (requiring switching to `'XYZ'` before Euler Z rotation) and verified FBX reimport fidelity before batch processing.
2. **Desktop PC Extraction (`all_objects.glb` → `DesktopPC.fbx`):** Imported `all_objects.glb`, isolated `node[5]` (`PC`), removed all 26 other objects and 43 orphaned data blocks, preserved exact `1,688` vertices / `1,092` triangles and 3 materials (`Black`, `Glass`, `White`).
3. **Keyboard Optimization (`keyboard.glb` → `Keyboard.fbx`):** Visual inspection of `keyboard_before.png` revealed the `GreyLight` and `White` slots were 3D extruded text glyphs. Removing those two material-slot face regions and loose vertices preserved 100% of the chassis (`Grey`, `60` tris) and all 3D keycaps (`Black`, `3,172` tris) with **zero geometry deformation**:
   - **Vertices:** `229,344` → `6,924` (**`-96.98%`**)
   - **Triangles:** `93,342` (Blender) / `93,348` (GLB) → `3,232` (**`-96.54%`**)
   - **File Size:** `8,443,884` B (`.glb`) → `131,820` B (`.fbx`, **`-98.44%`**; note format change GLB → binary FBX)
4. **Standardized FBX 7400 Export Settings:** `use_selection=True`, `object_types={'MESH'}`, `use_mesh_modifiers=True`, `mesh_smooth_type='FACE'`, `add_leaf_bones=False`, `apply_scale_options='FBX_SCALE_ALL'`, `axis_forward='-Z'`, `axis_up='Y'`, `bake_space_transform=True`.

### 11.3. Prepared Asset Statistics, Dimensions & Normalization Results

All 10 exported `.fbx` files were structurally reimported into clean Blender `5.2.2 LTS` scenes (`1` mesh object each, `min Z = 0.0000 m`, centered X/Y origin, zero negative scales). Total combined footprint across the **10 unique prepared meshes** (excluding room geometry, future duplicate speaker instances, and runtime WebGL overhead): **`1,071,960` bytes (`1.022 MiB`)**, **`42,816` vertices** *(corrected from an earlier arithmetic typo of `42,756`; independently verified by summing `re_v` across all 10 entries in `validation_summary.json`)*, and **`20,618` triangles**. *(Note: For `keyboard.glb`, the raw glTF JSON accessor count is `93,348` triangles while Blender's evaluated loop-triangle count is `93,342`; both figures are preserved as observed without assuming the internal cause of the 6-triangle difference.)*

| Prepared FBX | Source GLB | Src Size (B) | FBX Size (B) | Orig → Final Tris | Uniform Scale | Rot Z | Target Unity `W × H × D` (m) | Preserved Material Slots |
|---|---|---:|---:|---|---:|---:|---|---|
| `DeskBig.fbx` | `desk_big.glb` | 75,364 | 49,644 | `1,276 → 1,276` | `0.7871` | `+90°` | `2.476 × 0.750 × 1.052` | `Black`, `White`, `Rubber` |
| `OfficeChair.fbx` | `office_chair.glb` | 681,348 | 501,836 | `8,424 → 8,424` | `0.7002` | `+90°` | `0.663 × 1.126 × 0.730` | `Black`, `GreyMetal`, `Rubber` |
| `Monitor.fbx` | `monitor.glb` | 40,680 | 40,284 | `610 → 610` | `0.6147` | `-90°` | `0.620 × 0.463 × 0.157` | `Black` |
| `DesktopPC.fbx` | `all_objects.glb` (`PC`) | 25,744,228 | 45,388 | `1,092 → 1,092` | `0.5997` | `+90°` | `0.248 × 0.481 × 0.463` | `Black`, `Glass`, `White` |
| `Keyboard.fbx` | `keyboard.glb` | 8,443,884 | 131,820 | `93,342 → 3,232` | `0.7086` | `-90°` | `0.400 × 0.039 × 0.182` | `Grey`, `Black` |
| `WirelessMouse.fbx` | `wireless_mouse.glb` | 103,096 | 71,932 | `1,504 → 1,504` | `0.7990` | `+90°` | `0.063 × 0.034 × 0.116` | `GreyLight`, `Black` |
| `DeskMat.fbx` | `deskmat.glb` | 5,436 | 17,324 | `76 → 76` | `0.5000` | `+90°` | `1.000 × 0.003 × 0.370` | `Black` |
| `LampArchitect.fbx` | `lamp_architect.glb` | 144,672 | 96,316 | `1,948 → 1,948` | `0.6404` | `+90°` | `0.473 × 0.550 × 0.222` | `Grey`, `YellowBulb`, `White` |
| `Mug.fbx` | `mug.glb` | 96,272 | 67,948 | `1,404 → 1,404` | `1.0000` | `0°` | `0.087 × 0.085 × 0.116` | `White` |
| `SpeakerDesktop.fbx` | `speaker_desktop.glb` | 65,288 | 49,468 | `1,052 → 1,052` | `1.0000` | `-90°` | `0.145 × 0.221 × 0.121` | `Wood`, `Black`, `Black_glossy`, `Gold`, `Red` |

### 11.4. Visual Verification, Material Notes & Limitations

- **Agent Structural & Visual Checks:** All 10 FBX files passed automated Blender reimport checks (exact vertex/triangle counts, bottom-center origin, preserved material slots). Workbench preview renders (`previews/*.png`) were visually inspected for `DeskBig`, `OfficeChair`, `Monitor`, `DesktopPC`, `Keyboard` (before & after), `LampArchitect`, and `SpeakerDesktop` — catching and correcting 180° front-facing inversions on `Monitor`, `Keyboard`, and `SpeakerDesktop` (`-90°` Z rotation).
- **Remaining Visual Verification:** Final Unity URP rendering, axis orientation in Unity's left-handed Y-up space, and visual review of the 3 simplest unrendered props (`WirelessMouse`, `DeskMat`, `Mug`) remain to be confirmed during **Stage B2.2** inside Unity Editor.
- **URP Material Reconstruction Notes (Stage B2.2 / Stage C):**
  - `DesktopPC.fbx` (`Glass` slot): audited in Stage B2.2 as a single 2-triangle quad over a hollow low-poly shell; configured as an **opaque dark tinted reflective** URP/Lit material (`M_Office_PCGlass`) rather than transparent glass so culled interior backfaces are not exposed.
  - `LampArchitect.fbx` (`YellowBulb` slot): requires an emissive URP/Lit material in Unity (`M_Office_LampBulbEmissive`, no `Light` component until Stage C).
  - `SpeakerDesktop.fbx` (`Wood` slot): exported as neutral gray without procedural wood; remapped to a warm matte wood URP/Lit material in Unity (`M_Office_SpeakerWood`).
  - `Monitor.fbx` (`Black` slot): single material slot covers stand, bezel, and screen; tuned to dark charcoal (`M_Office_MonitorBody`) so it stays readable under Linear URP lighting.

### 11.5. Stage B2.1 Learning Notes & Knowledge Check

- **Why Inspecting Geometry Before Decimating Matters:** Blindly applying a Collapse Decimate modifier to `keyboard.glb` initially collapsed keycap text into noisy triangles while leaving duplicate split vertices. Visual inspection revealed that 96.5% of the triangles were removable 3D text glyphs—allowing lossless preservation of the actual 3D keycaps at `3,232` triangles.
- **Coordinate System Conversion (Blender Z-Up → Unity Y-Up):** Blender uses right-handed Z-up (`-Y` front), whereas Unity uses left-handed Y-up (`+Z` front). Exporting FBX with `axis_forward='-Z'`, `axis_up='Y'`, and `bake_space_transform=True` bakes the axis conversion cleanly into vertex coordinates so Unity imports assets upright at `Rotation = (0, 0, 0)` and `Scale = (1, 1, 1)`.

#### Stage B2.1 Questions
1. Why did setting `rotation_euler.z` fail during the initial `desk_big.glb` pilot before switching `rotation_mode`?
2. Why was deleting the `GreyLight` and `White` material faces on `keyboard.glb` superior to running an aggressive Collapse Decimate modifier across the entire mesh?
3. Why must transforms (`Ctrl+A → All Transforms`) be applied in Blender before exporting FBX for Unity?
4. Why do `DesktopPC`'s `Glass` slot and `SpeakerDesktop`'s `Wood` slot still need URP material setup in Stage B2.2/C?

#### Stage B2.1 Answer Key
1. Blender's glTF importer sets imported objects to `rotation_mode = 'QUATERNION'`, so modifying `rotation_euler` has no effect until `rotation_mode` is switched to `'XYZ'`.
2. Visual inspection proved `GreyLight` and `White` (`90,110` tris) were 3D extruded Cyrillic/Latin text glyphs sitting on top of intact black keycaps (`3,172` tris). Removing those faces cleanly eliminated 96.5% of the triangles while preserving 100% of the chassis and keycap geometry without shading artifacts.
3. Applying transforms bakes non-uniform scales and rotations directly into mesh vertices so Unity imports the asset with clean `(1, 1, 1)` scale and `(0, 0, 0)` rotation, preventing skewed child transforms or distorted physics colliders.
4. Blender procedural shaders (`Wood`) and glass BSDF materials (`Glass`) do not translate automatically through glTF/FBX into Unity URP shaders, so they must be remapped to native URP/Lit materials in Unity (matte wood albedo for `SpeakerDesktop`, and an opaque dark tinted reflective finish for `DesktopPC`'s single-quad `Glass` slot to avoid exposing hollow culled backfaces).

---

## 12. Stage B2.2 — Unity Asset Validation, URP Materials & Reusable Prefabs

### 12.1. Student-Observed Import & Pilot Verification (`2026-12-21`)

*(Executed and observed by the student in Unity Editor `6000.6.3f1`; not independently run by the agent.)*

- Imported all 10 prepared FBX files into `unity-projects/module3-game/Assets/Models/OfficePack/`.
- Instantiated `DeskBig.fbx` temporarily as `DeskBig_Pilot` in `Module3Scene`:
  - Root transform: `Position (0, 0, 0)`, `Rotation (0, 0, 0)`, `Scale (1, 1, 1)`, upright orientation.
  - Three material slots (`Black`, `Rubber`, `White`) rendered via URP/Lit.
  - Auto-fitted temporary `BoxCollider`: `Center (0, 0.375, 0)`, `Size (2.476136, 0.75, 1.051779)` — matching Blender's normalized `2.476 × 0.750 × 1.052 m` within sub-millimeter precision.
- Deleted `DeskBig_Pilot` and saved `Module3Scene.unity` cleanly.

### 12.2. Agent-Verified Imported FBX & ModelImporter Audit (`2026-12-21`)

- **SHA-256 & File Integrity:** All **10/10** FBX files in `Assets/Models/OfficePack/` matched `D:\Dev\Workspace_code\module3-prepared-assets\` byte-for-byte (`0` hash mismatches, `1,071,960` bytes total), with all 10 paired `.fbx.meta` files plus `Assets/Models.meta` and `Assets/Models/OfficePack.meta` present.
- **ModelImporter Settings (Verified Uniform Across All 10 `.fbx.meta` Files):**
  - `globalScale: 1`, `useFileUnits: 1`, `useFileScale: 1`, `bakeAxisConversion: 0` (axis conversion already baked in Blender).
  - `meshCompression: 0` (Off), `isReadable: 0` (Read/Write Off), `meshOptimizationFlags: -1` (Everything), `addColliders: 0` (Off — no premature colliders).
  - `animationType: 2` (Generic), `importAnimation: 1`, `normalImportMode: 0` (Import), `tangentImportMode: 3` (Calculate Mikktspace), `materialImportMode: 2`, `materialLocation: 1` (InPrefab).
- **`DesktopPC.fbx` Glass Geometry Audit (Blender Read-Only Check):**
  - `Glass` slot consists of a single 2-triangle quad (`4` vertices) at `X = +0.1242 m`, normal `(+1, 0, 0)`, covering an empty low-poly `Black` outer shell (`1,002` faces, outward normals). Making `Glass` transparent under standard URP backface culling would expose a hollow interior and see-through back faces. Therefore, `M_Office_PCGlass` is configured as **Opaque dark tinted reflective glass** (`#161D26`, Metallic `0.15`, Smoothness `0.90`).

### 12.3. Curated URP Material Palette & Prefab Automation (`Assets/Editor/Module3FurnitureAssetSetup.cs`)

An Editor-only C# utility ([Module3FurnitureAssetSetup.cs](../../../unity-projects/module3-game/Assets/Editor/Module3FurnitureAssetSetup.cs)) was authored and refined following an independent code review for safe, repeatable student execution inside Unity Editor without editing serialized YAML or touching `Module3Scene.unity`:

1. **`Tools/Module 3/Stage B2.2/1. Audit Imported OfficePack Assets`:** Computes transform-aware effective bounds in root-local space across all child `MeshFilter`s (without enabling runtime `isReadable`), verifies `MeshTopology.Triangles` before counting triangles, validates root transforms, bottom-centered pivots (`<= 0.005 m`), effective dimensions against Stage B2.1 (`<= 0.005 m`), and material slot coverage, reporting **Found**, **Validated**, and **Failed** counts separately.
2. **`Tools/Module 3/Stage B2.2/2. Create URP Materials & Furniture Prefabs`:** Runs the source FBX validation gate first (aborting if any FBX fails). Conservatively creates missing curated `Universal Render Pipeline/Lit` materials in `Assets/Materials/OfficePack/` (14 materials total), reuses already-matching assets without rewriting them, and prompts for explicit student confirmation via `EditorUtility.DisplayDialog` before overwriting modified materials or prefabs. Instantiates FBX models inside an isolated `EditorSceneManager.NewPreviewScene()` (destroyed and closed in `finally` blocks) so the active production scene (`Module3Scene.unity`) and its dirty state are never modified, saving 10 connected FBX Prefab Variants in `Assets/Prefabs/Furniture/`.
3. **`Tools/Module 3/Stage B2.2/3. Verify Furniture Prefabs`:** Structurally and numerically validates all `MeshFilter`s and `MeshRenderer`s on all 10 prefabs, confirms exact curated material asset references per slot against FBX slot order, checks connected FBX source relationships (`PrefabUtility.GetCorrespondingObjectFromSource`), verifies effective dimensions/pivot alignment, and confirms zero premature `Rigidbody`, `Collider`, or gameplay `MonoBehaviour` components. Visual orientation and shading remain separate manual student checks.

### 12.4. Compilation Issue & Resolution (`CS1061`)

During initial student-side compilation in Unity `6000.6.3f1`, `Assets/Editor/Module3FurnitureAssetSetup.cs` reported one C# compiler error:

- **Error:** `Assets/Editor/Module3FurnitureAssetSetup.cs(623,72): error CS1061: 'ModelImporter' does not contain a definition for 'addColliders'`
- **Root Cause:** Serialized `.fbx.meta` YAML stores the property in plural form (`addColliders: 0`), whereas the Unity `6000.6` C# Scripting API exposes the singular boolean property `ModelImporter.addCollider`.
- **Correction:** Replaced `importer.addColliders` with `importer.addCollider` at line 623 (verified statically: `0` remaining occurrences of `addColliders`, `1` occurrence of `importer.addCollider`).
- **Outcome (Student-Observed):** The corrected script compiled cleanly in Unity `6000.6.3f1` with zero errors and zero warnings and executed all three Stage B2.2 menu commands successfully.

### 12.5. Student-Observed Unity Editor Verification Results (`2026-12-21`)

*(Executed and observed by the student inside Unity Editor `6000.6.3f1`; not independently executed by the agent.)*

1. **Menu `1. Audit Imported OfficePack Assets` (Structural & Numerical FBX Audit):**
   - **Models Found / Validated / Failed:** `10/10` Found, `10/10` Validated, `0` Failed.
   - **Aggregate Unity Imported Geometry (10 unique meshes):** **`37,746` vertices** and **`20,618` triangles**.
     - *Observation:* Unity's imported triangle count (`20,618`) matches Blender's prepared FBX triangle count (`20,618`) exactly, while Unity's imported vertex count (`37,746`) is lower than Blender's reimported vertex count (`42,816`). Unity's `ModelImporter` vertex welding/re-indexing and mesh optimization (`meshOptimizationFlags: -1`) are plausible contributors to this difference, though the exact per-vertex cause has not been experimentally isolated.
   - **Bounds & Pivot Precision:** Dimension tolerance `0.005 m`, pivot tolerance `0.005 m`; maximum reported dimension deviation `0.0005 m`; all 10 models reported bottom pivot `MinY = 0.0000 m` and horizontal center `CenterXZ = (0.0000, 0.0000)`.
   - **Importer Settings Confirmed:** All 10 importers reported `Scale = 1`, `UseUnits = True`, `Read/Write = False`, `Mesh Compression = Off`, and `Generate Colliders = False`.
2. **Menu `2. Create URP Materials & Furniture Prefabs`:**
   - **Materials Created:** `14` (`0` reused, `0` overwritten).
   - **Prefabs Created:** `10` (`0` failed).
   - **Scene Isolation:** Command confirmed that the active scene (`Module3Scene.unity`) was not modified.
3. **Menu `3. Verify Furniture Prefabs`:**
   - **Prefabs Found / Passed / Failed:** `10/10` Found, `10/10` Passed, `0` Failed.
   - Connected FBX source references and curated `Universal Render Pipeline/Lit` material slot references verified for all 10 prefabs.
4. **Unity Console Status:** `0` warnings and `0` errors across the observed compilation, audit, generation, and verification runs.

### 12.6. Agent-Verified Final Repository & Serialized Asset Audit (`2026-12-21`)

*(Verified directly by the agent against disk files, YAML contents, `.meta` GUIDs, and Git status.)*

- **Imported FBX Inventory (`Assets/Models/OfficePack/`):** All **10/10** `.fbx` files (`1,071,960` B total) and paired `.fbx.meta` files present with matching SHA-256 hashes against `D:\Dev\Workspace_code\module3-prepared-assets\`.
- **Curated URP Material Inventory (`Assets/Materials/OfficePack/`):** All **14/14** `.mat` files and paired `.mat.meta` files present:
  - `M_Office_BlackGlossy`, `M_Office_BlackMatte`, `M_Office_GreyFrame`, `M_Office_GreyLight`, `M_Office_GreyMetal`, `M_Office_KeyboardKeycaps`, `M_Office_LampBulbEmissive`, `M_Office_MonitorBody`, `M_Office_PCGlass`, `M_Office_Rubber`, `M_Office_SpeakerGold`, `M_Office_SpeakerRed`, `M_Office_SpeakerWood`, `M_Office_WhiteMatte`.
  - Every material references the `Universal Render Pipeline/Lit` shader GUID (`933532a4fcc9baf4fa0491de14d08ed7`) with `_Surface: 0` (Opaque); only `M_Office_LampBulbEmissive.mat` enables `_EMISSION` in `m_ValidKeywords`.
- **Furniture Prefab Inventory (`Assets/Prefabs/Furniture/`):** All **10/10** `.prefab` files and paired `.prefab.meta` files present and audited at the YAML level:

| Prefab Asset | Connected FBX (`m_SourcePrefab`) | Curated Material Slot Overrides (YAML Verified) | Premature Components |
|---|---|---|---|
| `DeskBig.prefab` | `DeskBig.fbx` (GUID match) | `[0] M_Office_BlackMatte`, `[1] M_Office_WhiteMatte`, `[2] M_Office_Rubber` | None (`0`) |
| `DeskMat.prefab` | `DeskMat.fbx` (GUID match) | `[0] M_Office_Rubber` | None (`0`) |
| `DesktopPC.prefab` | `DesktopPC.fbx` (GUID match) | `[0] M_Office_BlackMatte`, `[1] M_Office_PCGlass`, `[2] M_Office_WhiteMatte` | None (`0`) |
| `Keyboard.prefab` | `Keyboard.fbx` (GUID match) | `[0] M_Office_GreyFrame`, `[1] M_Office_KeyboardKeycaps` | None (`0`) |
| `LampArchitect.prefab` | `LampArchitect.fbx` (GUID match) | `[0] M_Office_GreyFrame`, `[1] M_Office_LampBulbEmissive`, `[2] M_Office_WhiteMatte` | None (`0`) |
| `Monitor.prefab` | `Monitor.fbx` (GUID match) | `[0] M_Office_MonitorBody` | None (`0`) |
| `Mug.prefab` | `Mug.fbx` (GUID match) | `[0] M_Office_WhiteMatte` | None (`0`) |
| `OfficeChair.prefab` | `OfficeChair.fbx` (GUID match) | `[0] M_Office_BlackMatte`, `[1] M_Office_GreyMetal`, `[2] M_Office_Rubber` | None (`0`) |
| `SpeakerDesktop.prefab` | `SpeakerDesktop.fbx` (GUID match) | `[0] M_Office_SpeakerWood`, `[1] M_Office_BlackMatte`, `[2] M_Office_BlackGlossy`, `[3] M_Office_SpeakerGold`, `[4] M_Office_SpeakerRed` | None (`0`) |
| `WirelessMouse.prefab` | `WirelessMouse.fbx` (GUID match) | `[0] M_Office_GreyLight`, `[1] M_Office_BlackMatte` | None (`0`) |

- **Component & Scene Isolation:** All 10 prefabs serialize `m_AddedComponents: []`, `m_AddedGameObjects: []`, and `0` instances of `Rigidbody`, `BoxCollider`, `MeshCollider`, `SphereCollider`, `CapsuleCollider`, `MonoBehaviour`, `Camera`, or `Light`. `Module3Scene.unity` contains `0` references to any `OfficePack` FBX or `Furniture` Prefab GUID.
- **Metadata & Scope Preservation:** All folder `.meta` files (`Editor.meta`, `Materials/OfficePack.meta`, `Models.meta`, `Models/OfficePack.meta`, `Prefabs.meta`, `Prefabs/Furniture.meta`) and script `.meta` files exist. Stage A room geometry, graybox materials (`Mat_Graybox_Floor/Wall/Ceiling.mat`), Task 5.1 artifacts (`SampleScene.unity`, `SetupVerificationLogger.cs`), Modules 1/2/4, the shared portal, and `.github/workflows/deploy-pages.yml` remain untouched.

### 12.7. Student-Provided Manual Visual Inspection & Known Limitations

The student opened all 10 furniture prefabs (`DeskBig`, `DeskMat`, `DesktopPC`, `Keyboard`, `LampArchitect`, `Monitor`, `Mug`, `OfficeChair`, `SpeakerDesktop`, `WirelessMouse`) in Unity Prefab Mode and provided screenshots for review:

- **Observed Visual Result:** All 10 prefabs rendered cleanly in the provided screenshots, with no visible pink missing-shader materials and no major geometry defects.
- **Documented Visual Limitations & Design Decisions:**
  1. **Blank Keyboard Keycaps:** `Keyboard.prefab` retains its recognizable 3D keycap geometry without individual key legends (intentional result of removing 90,110 triangles of 3D extruded text glyphs in Stage B2.1).
  2. **Opaque Reflective PC Side Panel:** `DesktopPC.prefab` intentionally uses an opaque dark reflective URP/Lit material (`M_Office_PCGlass`) rather than physically transparent glass, preventing exposure of hollow culled interior backfaces.
  3. **Simplified Low-Poly Mouse:** `WirelessMouse.prefab` retains a simplified, somewhat angular low-poly silhouette consistent with the source pack.
  4. **Monitor Screen Border Lines (To Reassess):** `Monitor.prefab` exhibits minor discontinuous dark lines around its screen border in the Prefab Mode screenshot. The exact cause has not been established, and static screenshots cannot confirm or exclude Z-fighting. Its appearance will be reassessed under normal first-person scene viewing conditions during **Stage B3** or **Stage C**.
- **Scope Caveat:** These checks do not constitute exhaustive multi-angle/dynamic visual validation, confirmed absence of Z-fighting, or measured WebGL runtime performance (deferred to Task 5.7–5.9).

### 12.8. Stage B2.2 Final Acceptance Checklist & Stage B3 Readiness

| # | Acceptance Criterion | Status | Verification Source |
|---|---|---|---|
| 1 | All 10 FBX assets and paired `.meta` files verified | **PASS** | Agent (SHA-256 & disk audit) |
| 2 | Imported dimensions agree with Stage B2.1 metric dimensions (`<= 0.005 m`) | **PASS** | Student-observed Unity Audit (`max dev 0.0005 m`) |
| 3 | Bottom-centered pivot alignment (`MinY = 0`, `CenterXZ = (0,0)`) verified | **PASS** | Student-observed Unity Audit |
| 4 | All 14 curated URP/Lit materials created and assigned accurately | **PASS** | Student-observed Unity + Agent YAML/GUID audit |
| 5 | All 10 reusable connected FBX prefabs exist with valid references | **PASS** | Student-observed Unity + Agent YAML/GUID audit |
| 6 | Zero premature colliders, Rigidbodies, scripts, cameras, or lights in prefabs | **PASS** | Student-observed Unity + Agent YAML audit |
| 7 | `Module3Scene.unity` and Stage A room/lighting/camera remain untouched | **PASS** | Student-observed Unity + Agent GUID/Git audit |
| 8 | Clean C# compilation (`CS1061` fixed) and `0` Console errors/warnings | **PASS** | Student-observed Unity Console + Agent static check |
| 9 | Manual Prefab Mode visual inspection completed for all 10 prefabs | **PASS** | Student-provided Prefab Mode screenshots (with limitations logged) |
| 10 | Attribution and Stage B2.2 research documentation finalized | **PASS** | Agent (`asset-attribution.md`, `task5.2-single-room-environment.md`) |

- **Stage B2.2 Final Status:** **COMPLETED (10/10 criteria satisfied).**
- **Stage B3 Readiness Assessment:** **READY.** All 10 lightweight, metric-normalized, URP-compatible furniture prefabs are verified and ready for independent placement inside `Module3Scene.unity` under `FurnitureRoot` during Stage B3. None of the documented visual limitations block furniture layout.
- **Task 5.2 Overall Status:** Remains **In Progress (`[/]`)** in `TASKS.md` because **Stage B3 (Furniture Placement)** and **Stage C (Visual & Lighting Refinement)** are not yet completed.

---

## 13. Stage B3 — Furniture Placement & Spatial Layout (`2026-12-21`)

### 13.1. Research Objectives & Spatial Design Rationale

Stage B3 populates the verified `6.0 m × 6.0 m × 3.0 m` graybox room in `Module3Scene.unity` with independent, reusable furniture instances derived from the 10 curated Stage B2.2 prefabs. Key spatial and computer-graphics principles demonstrated:

- **Identity-Transform Grouping (`FurnitureRoot`):** Parenting all 11 furniture instances under a single identity-transform container (`Pos (0,0,0)`, `Rot (0,0,0)`, `Scale (1,1,1)`) guarantees that every child's local coordinates equal its exact world-space coordinates in meters without inherited parent skew or offset drift.
- **Prefab Instancing & Independent Manipulability:** Placing `SpeakerDesktop.prefab` twice (`SpeakerLeft` and `SpeakerRight`) demonstrates asset reuse from one shared prefab source while keeping every object independently selectable, translatable, and rotatable for future `Physics.Raycast()` interaction (Task 5.6).
- **Predictable Metric Placement via Bottom-Centered Pivots:** Because all Stage B2.1/B2.2 prefabs share normalized metric dimensions and bottom-centered origins (`MinY = 0`, `CenterXZ = (0,0)`), resting floor objects requires `Y = 0`, resting desktop props requires `Y = 0.750 m` (exact desk top height), and resting peripherals on the `0.003 m`-thick desk mat requires `Y = 0.753 m`.
- **Ergonomic Workstation Zoning & Open Floor Space:** Positioning the primary workstation against `NorthWall` (`Z = 3.0 m`) leaves over `4.0 m` of open walkable depth to the south and `1.76 m` corridors on both sides of the desk for future first-person WASD locomotion (Task 5.3) and raycast furniture placement (Task 5.6).
- **Visual Iteration & Yaw Corrections:** After initial visual inspection, `DeskBig` was shifted from `Z = 2.35 m` to `Z = 2.43 m` (tightening rear wall clearance), `OfficeChair` was shifted from `Z = 1.20 m` to `Z = 1.40 m` (improving workstation ergonomics), and yaw rotations on `LampArchitect` (`180°`) and `WirelessMouse` (`0°`) were corrected to face the user properly.

### 13.2. Final Scene Hierarchy & Serialized Transform Audit

Audited directly from `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity` (`SceneRoots` contains exactly 4 root objects: `Main Camera`, `RoomRoot`, `Lighting`, `FurnitureRoot`):

```text
Module3Scene
├── Main Camera        (Stage A preserved)
├── RoomRoot           (Stage A preserved: Floor, Walls/*, Ceiling)
├── Lighting           (Stage A preserved: RoomLight)
└── FurnitureRoot      (Identity Transform: Pos (0,0,0), Rot (0,0,0), Scale (1,1,1))
    ├── DeskBig        -> DeskBig.prefab
    ├── OfficeChair    -> OfficeChair.prefab
    ├── Monitor        -> Monitor.prefab
    ├── DesktopPC      -> DesktopPC.prefab
    ├── SpeakerLeft    -> SpeakerDesktop.prefab
    ├── SpeakerRight   -> SpeakerDesktop.prefab
    ├── LampArchitect  -> LampArchitect.prefab
    ├── Mug            -> Mug.prefab
    ├── DeskMat        -> DeskMat.prefab
    ├── Keyboard       -> Keyboard.prefab
    └── WirelessMouse  -> WirelessMouse.prefab
```

| Instance Name | Connected Prefab Source | Serialized Position `(X, Y, Z)` m | Serialized Rotation (Quat → Euler Y) | Scale | Status |
|---|---|---|---|---|---|
| `DeskBig` | `DeskBig.prefab` | `(0, 0, 2.43)` | `(0, 0, 0, 1)` → `(0°, 0°, 0°)` | `(1, 1, 1)` | Exact Match |
| `OfficeChair` | `OfficeChair.prefab` | `(0, 0, 1.40)` | `(0, 0, 0, 1)` → `(0°, 0°, 0°)` | `(1, 1, 1)` | Exact Match |
| `Monitor` | `Monitor.prefab` | `(0, 0.75, 2.68)` | `(0, 1, 0, 0)` → `(0°, 180°, 0°)` | `(1, 1, 1)` | Exact Match |
| `DesktopPC` | `DesktopPC.prefab` | `(0.91, 0.75, 2.48)` | `(0, 1, 0, 0)` → `(0°, 180°, 0°)` | `(1, 1, 1)` | Exact Match |
| `SpeakerLeft` | `SpeakerDesktop.prefab` | `(-0.45, 0.75, 2.67)` | `(0, 1, 0, 0)` → `(0°, 180°, 0°)` | `(1, 1, 1)` | Exact Match |
| `SpeakerRight` | `SpeakerDesktop.prefab` | `(0.45, 0.75, 2.67)` | `(0, 1, 0, 0)` → `(0°, 180°, 0°)` | `(1, 1, 1)` | Exact Match |
| `LampArchitect` | `LampArchitect.prefab` | `(-0.91, 0.75, 2.62)` | `(0, 1, 0, 0)` → `(0°, 180°, 0°)` | `(1, 1, 1)` | Exact Match |
| `Mug` | `Mug.prefab` | `(-0.82, 0.75, 2.16)` | `(0, 0, 0, 1)` → `(0°, 0°, 0°)` | `(1, 1, 1)` | Exact Match |
| `DeskMat` | `DeskMat.prefab` | `(0, 0.75, 2.18)` | `(0, 0, 0, 1)` → `(0°, 0°, 0°)` | `(1, 1, 1)` | Exact Match |
| `Keyboard` | `Keyboard.prefab` | `(-0.15, 0.753, 2.18)` | `(0, 1, 0, 0)` → `(0°, 180°, 0°)` | `(1, 1, 1)` | Exact Match |
| `WirelessMouse` | `WirelessMouse.prefab` | `(0.28, 0.753, 2.18)` | `(0, 0, 0, 1)` → `(0°, 0°, 0°)` | `(1, 1, 1)` | Exact Match |

### 13.3. Placement Mathematics, Estimated Clearances & Static AABB Analysis

Using the verified Stage B2.1/B2.2 normalized dimensions (including the student-measured `DeskBig` pilot bounds `2.476136 × 0.750 × 1.051779 m` and `OfficeChair` depth `0.730 m`; all yaw rotations are `0°` or `180°`, so X and Z extents do not swap):

- **NorthWall Rear Clearance (`DeskBig`):**
  - `DeskBig` rear face: $Z_{\max} = 2.43 + \frac{1.051779}{2} = 2.9558895\text{ m}$.
  - Interior `NorthWall` plane: $Z = 3.0\text{ m}$.
  - Estimated rear clearance: $3.0 - 2.9558895 = 0.0441105\text{ m}$ ($\approx 4.41\text{ cm}$).
- **Desk-to-Chair AABB Clearance:**
  - `DeskBig` front face: $Z_{\min} = 2.43 - \frac{1.051779}{2} = 1.9041105\text{ m}$.
  - `OfficeChair` rear AABB face: $Z_{\max} = 1.40 + \frac{0.730}{2} = 1.7650\text{ m}$.
  - Estimated desk-to-chair gap: $1.9041105 - 1.7650 = 0.1391105\text{ m}$ ($\approx 13.9\text{ cm}$).
- **Open Walkable Floor Space Reserved:**
  - South of `OfficeChair` (`Z = 1.035 m` to `SouthWall Z = -3.0 m`): **`4.035 m`** clear depth across the full `6.0 m` room width.
  - West and East corridors flanking `DeskBig` (`|X| = 1.2381 m` to `±3.0 m`): **`1.762 m`** wide on each side.
- **Room Containment & Footprint Checks:**
  - All **11/11** furniture AABBs fall strictly inside the `[-3.0, +3.0] × [0.0, 3.0] × [-3.0, +3.0]` room interior (`InRoom = True`).
  - All **9/9** desktop objects fall strictly inside `DeskBig`'s horizontal footprint (`X ∈ [-1.2381, +1.2381]`, `Z ∈ [1.9041, 2.9559]`; smallest edge margin is `0.091 m` at the front of `DeskMat` and `0.092 m` at the left of `LampArchitect`).
  - Both `Keyboard` and `WirelessMouse` fall strictly inside `DeskMat`'s horizontal footprint (`X ∈ [-0.500, +0.500]`, `Z ∈ [1.995, 2.365]`) with bottoms at `Y = 0.753 m` matching `DeskMat`'s `0.750 + 0.003 = 0.753 m` top plane.
- **Pairwise 3D AABB Overlap Check:** `0` strict 3D AABB overlaps (`> 0.0001 m`) across all $\binom{11}{2} = 55$ pairs. Closest horizontal separation among neighboring desktop props is `0.0675 m` (`6.75 cm`) between `Monitor` and `SpeakerLeft`/`SpeakerRight`.
- **Methodological Limitation:** These clearances are **static axis-aligned bounding-box (AABB) estimates** calculated from normalized Stage B2.1/B2.2 dimensions and serialized transforms. They do not constitute triangle-level mesh-to-mesh intersection testing, exact physical surface contact verification, or runtime Unity physics collision testing (deferred to Task 5.5).

### 13.4. Scene Geometry Inventory (Static Asset Counts)

| Inventory Metric | Value | Source / Calculation |
|---|---|---|
| Unique furniture prefab assets | **10** | `Assets/Prefabs/Furniture/*.prefab` |
| Instantiated furniture objects | **11** | 9 single instances + 2 `SpeakerDesktop` (`SpeakerLeft`, `SpeakerRight`) |
| Unique furniture vertices (Unity imported) | **37,746** | Stage B2.2 student-observed Unity Audit |
| Unique furniture triangles | **20,618** | Verified identically in `validation_summary.json` and Stage B2.2 Unity Audit |
| Instanced furniture vertex total | **39,436** | `37,746 + 1,690` (second `SpeakerDesktop` instance per Unity Audit; Blender `re_v = 1,694`) |
| Instanced furniture triangle total | **21,670** | `20,618 + 1,052` (independently recomputed from `validation_summary.json`) |
| Architectural cubes (6 primitives) | **72 tris** | `6 × 12` triangles (`Floor`, 4 walls, `Ceiling`) |
| **Total architectural + furniture triangles** | **21,742** | `21,670 + 72` static scene triangle inventory |

> **Important Scope Caveat:** These figures represent **static mesh-instance inventory totals** only. They are **not** measured GPU vertex processing counts, draw calls, frustum-culled per-frame triangles, frame rate (FPS), or WebGL runtime performance.

### 13.5. Student Implementation Procedure & Play Mode Verification

*(Executed and observed by the student in Unity Editor `6000.6.3f1`; not independently run by the agent.)*

1. Created an empty identity-transform `FurnitureRoot` GameObject at the root of `Module3Scene.unity`.
2. Instantiated all 10 verified prefabs from `Assets/Prefabs/Furniture/` beneath `FurnitureRoot`, duplicating `SpeakerDesktop` into `SpeakerLeft` and `SpeakerRight` (11 total instances).
3. Configured exact metric positions and yaw rotations, visually inspected the layout in Scene View, refined `DeskBig`/`OfficeChair` Z-spacing and `LampArchitect`/`WirelessMouse` yaw angles, and saved `Module3Scene.unity`.
4. **Student-Observed Play Mode & Console Evidence:**
   - The enclosed room and furnished workstation (desk, chair, monitor, desktop PC, architect lamp, left/right speakers, desk mat, keyboard, mouse, and mug) rendered cleanly through the existing `Main Camera`.
   - No visible pink missing-shader materials or major geometry defects in the provided screenshots.
   - **Unity Console:** `0` logs, `0` warnings, `0` errors.

### 13.6. Agent-Verified Final Repository & Scene Integrity Audit

*(Verified directly by the agent on serialized scene YAML, asset metadata, and Git status.)*

- **Furniture Hierarchy & Components:** Exactly `1` `FurnitureRoot` (identity transform, `Transform` component only) and `11` connected `PrefabInstance` blocks (`m_AddedComponents: []`, `m_AddedGameObjects: []`, `m_RemovedComponents: []`, `m_RemovedGameObjects: []`). `SpeakerLeft` and `SpeakerRight` both reference `SpeakerDesktop.prefab`'s exact GUID.
- **Zero Premature Gameplay/Physics Components:** Whole-scene class audit confirms `0` `Rigidbody`, `0` `MeshCollider`/`SphereCollider`/`CapsuleCollider`, `6` `BoxCollider` (Stage A architectural cubes only), `1` `Camera`, `1` `Light`, and only `2` `MonoBehaviour` entries (`UniversalAdditionalCameraData` on `Main Camera` and `UniversalAdditionalLightData` on `RoomLight`).
- **Stage A & Stage B2.2 Preservation:** All 6 architectural cubes retain exact Stage A transforms and graybox materials (`Mat_Graybox_Floor/Wall/Ceiling.mat`); `RoomLight` (`Point`, Intensity `10`, Range `10`, No Shadows) and `Main Camera` (`(-2.2, 1.6, -2.2)`, `45°` Y, FOV `60°`, Near `0.3`, Far `1000`) are unchanged. All 10 FBX files, 14 curated materials, 10 prefabs, `Module3FurnitureAssetSetup.cs`, Task 5.1 artifacts (`SampleScene.unity`, `SetupVerificationLogger.cs`), Modules 1/2/4, portal files, and CI workflow remain untouched.

### 13.7. Known Visual Limitations (Deferred to Stage C)

1. **Ceiling Hotspot:** Temporary `RoomLight` continues to create a strong bright region on the ceiling directly above it.
2. **Weak Grounding & Contact Shadows:** Because `RoomLight` has `No Shadows` and no ambient occlusion/fill balance, furniture lacks strong visual grounding on the floor and desk surface.
3. **Graybox Room Materials:** Floor, walls, and ceiling still use neutral Stage A graybox materials.
4. **Low Desk-to-DeskMat Contrast:** Dark matte desk top and dark rubber desk mat currently have modest visual separation.
5. **Off-Center Camera Framing:** The temporary Stage A corner inspection camera places the workstation toward one side of the frame.
6. **Unresolved Monitor Border Artifact:** The minor discontinuous dark lines around `Monitor`'s screen border noted in Stage B2.2 have not been conclusively resolved and require reassessment during Stage C lighting/viewing refinement.
7. **Unverified Runtime Aspects:** Gameplay collision, WASD movement, dynamic multi-angle inspection, and WebGL performance remain unverified (reserved for Tasks 5.3–5.9).

### 13.8. Stage B3 Acceptance Checklist & Stage C Readiness

| # | Acceptance Criterion | Status | Verification Source |
|---|---|---|---|
| 1 | Single `FurnitureRoot` with identity transform and no extra components | **PASS** | Agent (YAML audit) |
| 2 | Exactly 11 connected furniture instances under `FurnitureRoot` (`SpeakerDesktop` ×2) | **PASS** | Agent (YAML/GUID audit) |
| 3 | All 11 serialized positions, rotations, and unit scales `(1,1,1)` match plan | **PASS** | Agent (YAML audit) |
| 4 | All 11 furniture AABBs inside room interior; desktop/mat footprints valid; `0` strict 3D AABB overlaps | **PASS** | Agent (static AABB math) |
| 5 | Zero premature colliders, Rigidbodies, gameplay scripts, lights, or cameras added | **PASS** | Agent (scene class audit) |
| 6 | Stage A room/camera/light/materials & Stage B2.2/Task 5.1/unrelated modules untouched | **PASS** | Agent (YAML & Git audit) |
| 7 | Play Mode renders furnished room cleanly with `0` Console logs/warnings/errors | **PASS** | Student-observed Unity Play Mode |
| 8 | Stage B3 documentation, clearances, inventory, and limitations recorded | **PASS** | Agent (`task5.2-single-room-environment.md`) |

- **Stage B3 Final Status:** **COMPLETED (8/8 criteria satisfied).**
- **Stage C Readiness Assessment:** **READY.** The enclosed room and complete 11-instance workstation layout are verified, spatially consistent, and structurally isolated for Stage C visual and lighting refinement (upgrading room architectural materials, replacing temporary lighting to eliminate the ceiling hotspot and improve furniture grounding, and reassessing the Monitor border and inspection framing).
- **Task 5.2 Overall Status (at Stage B3 checkpoint):** Remained **In Progress (`[/]`)** in `TASKS.md` pending Stage C.

---

## 14. Stage C — Visual & Lighting Refinement, Final Verification & Task 5.2 Acceptance (`2026-12-21`)

### 14.1. Stage C Research Objectives

Stage C addresses the visual limitations carried forward from Stage A and Stage B3 without modifying the verified architectural geometry, furniture layout, URP Pipeline Assets, or third-party meshes:

1. **Eliminate the Ceiling Hotspot & Establish Grounded Lighting (Stage C1):** Replace the omnidirectional temporary `Point Light` with a single directional-cone realtime `Spot Light` (`RoomLight`) with soft shadows and neutral uniform ambient illumination (`RenderSettings`) so furniture exhibits readable grounding without introducing extra realtime light sources or baked lightmaps.
2. **Refine Architectural & Contrast Materials (Stage C2):** Replace neutral graybox wall, ceiling, and floor materials with warm, low-gloss opaque URP/Lit room finishes under `Assets/Materials/Room/`, and improve visual separation between `DeskBig` and `DeskMat` using a non-destructive scene-instance material override (`M_Room_DeskMat`) that leaves shared `M_Office_Rubber` and `DeskMat.prefab` intact.
3. **Improve Inspection Framing & Reassess Known Visual Artifacts (Stage C3):** Reposition the temporary inspection `Main Camera` for clearer workstation readability, observe rendered Play Mode/Scene View output, and document the `Monitor` border limitation honestly.
4. **Perform Final Structural, Repository & Acceptance Verification (Stage C4):** Confirm that `Module3Scene.unity`, all 11 furniture instances, all Stage A/B2.2/Task 5.1 artifacts, and repository boundaries remain clean and ready for **Task 5.3 (WASD Character Movement)**.

### 14.2. Relevant Lighting & Material Theory

#### Lighting Principles (Theory vs. Unmeasured Runtime Cost)
- **Point Light vs. Spot Light:** A `Point Light` radiates isotropically across a full $4\pi\text{ sr}$ sphere; when positioned near an enclosed ceiling, upward rays strike the ceiling at minimal distance and produce a harsh bright hotspot. A `Spot Light` restricts emission to a forward cone aligned with the light's local `+Z` axis, directing energy downward and forward onto the workstation while preventing direct upward spill onto the ceiling.
- **Distance Attenuation:** Realtime local lights in Unity URP attenuate irradiance approximately inversely with squared distance ($1/d^2$) combined with a smooth windowing function that reaches zero at `Range`. Reducing `Range` (`10 m → 8 m`) and tilting `RoomLight` toward the workstation concentrates useful illumination where needed.
- **Inner and Outer Spotlight Cones:** Angular falloff transitions smoothly from full intensity inside `InnerSpotAngle` to zero at `OuterSpotAngle` (`SpotAngle`). When the angular transition band is narrow (e.g., `103°` to `111.3°`, width `8.3°`), a sharp circular boundary is visible on nearby walls and floor. Widening the transition band (`55°` to `120°`, width `65°`) produces a softer, more natural interior falloff.
- **Direct vs. Ambient Illumination:** Direct light (`RoomLight`) defines shading gradients, highlights, and cast shadows, whereas ambient illumination (`RenderSettings` Environment Lighting) supplies a uniform base luminance to surfaces outside the direct cone or in shadow. Switching Environment Lighting from `Skybox` (which adds cool blue sky tint even inside a closed room) to a flat warm-neutral `Color` (`#A6A09A`) brightens shadowed corners evenly without adding another realtime light.
- **Shadow Mapping & Soft Shadow Filtering:** A realtime shadow-casting `Spot Light` renders scene depth from the light's perspective into a single 2D shadow-map tile in URP's additional-light shadow atlas (whereas a shadow-casting `Point Light` requires six cubemap faces). Soft Shadows apply percentage-closer filtering (PCF) around shadow edges to soften hard pixel stair-stepping.
- **Theoretical Performance Consideration (Not Yet Measured):** Keeping the room to **one** realtime `Spot Light` with flat ambient color is theoretically lighter than multiple overlapping realtime lights or a shadow-casting `Point Light`, because each additional realtime light adds fragment shading work and each shadow caster adds extra geometry depth passes and shadow-atlas memory. *However, no WebGL FPS, frame-time, or GPU benchmark has been performed at this stage; actual runtime performance remains to be measured during Tasks 5.7–5.9.*

#### PBR Material Principles & Override Architecture
- **Base Color (Albedo):** Defines the diffuse reflectance color of non-metallic surfaces under neutral white light. Warm, desaturated tones (`#E5DED2` walls, `#F5F2EB` ceiling, `#837C72` floor) reduce harsh contrast while maintaining clear depth cues between architectural planes and dark furniture.
- **Metallic (`0` for Dielectrics):** Wall plaster, ceiling paint, flooring, and fabric/rubber desk mats are non-metallic dielectrics (`Metallic = 0`), meaning specular reflections remain uncolored (white/neutral) rather than tinted by Base Color.
- **Smoothness:** Controls microsurface roughness (inverse of roughness). Low smoothness values (`0.05` matte ceiling, `0.10` matte desk mat, `0.15` painted walls, `0.25` slightly satin floor) scatter specular highlights broadly and prevent plastic-looking glare under the overhead spotlight.
- **Material Reuse vs. Instance-Level Overrides:** All four walls share one `M_Room_Wall` asset for consistency and easy tuning. Conversely, `M_Office_Rubber` is shared across `DeskBig`, `OfficeChair`, and `DeskMat.prefab`; overriding `DeskMat`'s `MeshRenderer.m_Materials[0]` at the **scene-instance level** with `M_Room_DeskMat` improves desk-to-mat contrast inside `Module3Scene.unity` without altering `DeskBig`, `OfficeChair`, `M_Office_Rubber.mat`, or the reusable `DeskMat.prefab` asset.

### 14.3. Comparative Lighting Experiments (Student-Executed)

*(Experiments conducted and visually evaluated by the student in Unity Editor `6000.6.3f1`; not independently run by the agent.)*

| Experiment | Configuration Tested | Observed Visual Outcome | Decision |
|---|---|---|---|
| **Exp. 1 — Original Point Light** | Stage A `RoomLight`: Point, `(0, 2.4, 0)`, Intensity `10`, Range `10`, No Shadows | Illuminated room, but caused strong ceiling hotspot and weak furniture grounding (no realtime shadows) | Replaced |
| **Exp. 2 — Initial Spot Light** | `RoomLight` converted to downward realtime Spot Light, Soft Shadows, Inner `~103°` / Outer `~111.3°` | Eliminated ceiling hotspot and introduced shadows, but narrow `~8.3°` transition band created a visible harsh circular boundary on walls/floor | Refined |
| **Exp. 3 — Refined Spot Light** | `RoomLight` Spot Light tilted `(65°, 0°, 0°)` at `(0, 2.7, 0)`, Inner `55°` / Outer `120°`, Intensity `6`, Range `8`, Soft Shadows | Wide `65°` angular falloff significantly softened spotlight boundary while preserving furniture shadows | **Retained** |
| **Exp. 4 — Point Fill Light (`RoomFillLight`)** | Added temporary realtime Point Light at `(0, 2.1, 0)`, `#FFF4E5`, Intensity `1.2`, Range `8`, No Shadows | Reintroduced noticeable ceiling hotspot despite low intensity | **Rejected & Deleted** |
| **Exp. 5 — Flat Ambient Lighting** | Environment Lighting switched from `Skybox` to `Color` (`#A6A09A`) | Reduced cool blue ambient cast and lifted shadowed room corners evenly without adding another realtime Light | **Retained** |

### 14.4. Final Serialized Lighting Configuration (Agent-Verified YAML)

Verified directly from `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity`:

#### Environment Lighting (`RenderSettings`)
- `m_AmbientMode`: `3` (`Flat` / `Color` source)
- `m_AmbientSkyColor`: `{r: 0.6509804, g: 0.627451, b: 0.6039216, a: 1}` → exact sRGB hex **`#A6A09A`** (`166, 160, 154`) *(in Unity YAML, `Flat` ambient color is serialized in `m_AmbientSkyColor` as normalized sRGB `[0, 1]` floats)*
- `m_AmbientIntensity`: `1`
- **Baked Lighting Check:** `Assets/Scenes/` contains no `Module3Scene/` lightmap folder or `LightingData.asset` (no baked lightmaps generated).

#### Active Light (`RoomLight` — Only Light in Scene)
- **Light Count & `RoomFillLight` Check:** Exactly **1** `Light` component (`RoomLight`, `m_Enabled: 1`); `RoomFillLight` has **0** occurrences in `Module3Scene.unity`.
- **Transform:** `Position = (0, 2.7, 0)`, `Rotation = Quat(0.53729963, 0, 0, 0.8433915)` → Euler **`(65°, 0°, 0°)`**, `Scale = (1, 1, 1)`.
- **Core Light Settings:**
  - `m_Type`: `0` (**Spot**)
  - `m_Lightmapping`: `4` (**Realtime**)
  - `m_Color`: `{r: 1, g: 0.972549, b: 0.93333334, a: 1}` → exact sRGB hex **`#FFF8EE`**
  - `m_Intensity`: `6`
  - `m_Range`: `8`
  - `m_InnerSpotAngle`: `55` degrees
  - `m_SpotAngle` (Outer): `120` degrees
- **Shadow Settings (`Light` + `UniversalAdditionalLightData`):**
  - `m_Shadows.m_Type`: `2` (**Soft Shadows**)
  - `m_Shadows.m_Strength`: `1`
  - `m_Shadows.m_Resolution`: `-1` (Use Pipeline Settings)
  - `UniversalAdditionalLightData.m_UsePipelineSettings`: `1`
  - `UniversalAdditionalLightData.m_AdditionalLightsShadowResolutionTier`: `2` (**High** tier)
  - **URP Pipeline Asset Shadow Dependency (Verified in `Assets/Settings/`):** Neither URP asset was modified. Under `PC_RPAsset.asset` (Editor/Standalone default), `m_AdditionalLightShadowsSupported: 1` and `TierHigh = 1024` (inside a `2048` atlas), so `RoomLight`'s soft shadows render in Editor Play Mode. Under `Mobile_RPAsset.asset` (WebGL default quality tier), `m_AdditionalLightShadowsSupported: 0` — meaning additional-light shadows will be disabled on WebGL unless reviewed and configured during **Task 5.7 (Unity Web Build)**.

### 14.5. Final Material Configuration & Scene Assignment Mapping (Agent-Verified)

All four newly created materials under `unity-projects/module3-game/Assets/Materials/Room/` (plus `Room.meta` and all four paired `.mat.meta` files) use `Universal Render Pipeline/Lit` (shader GUID `933532a4fcc9baf4fa0491de14d08ed7`) with `_Surface: 0` (Opaque):

| Material Asset | Serialized `_BaseColor` RGBA | Resolved sRGB Hex | `_Metallic` | `_Smoothness` | Assigned Scene Target(s) |
|---|---|---|---:|---:|---|
| `M_Room_Wall.mat` | `(0.898039, 0.870588, 0.823529, 1)` | `#E5DED2` | `0` | `0.15` | `NorthWall`, `SouthWall`, `EastWall`, `WestWall` |
| `M_Room_Ceiling.mat` | `(0.960784, 0.949020, 0.921569, 1)` | `#F5F2EB` | `0` | `0.05` | `Ceiling` |
| `M_Room_Floor.mat` | `(0.513726, 0.486275, 0.447059, 1)` | `#837C72` | `0` | `0.25` | `Floor` |
| `M_Room_DeskMat.mat` | `(0.282353, 0.294118, 0.313726, 1)` | `#484B50` | `0` | `0.10` | `DeskMat` (scene-instance override only) |

*(Note: Unity serializes Inspector sRGB hex values as normalized `[0, 1]` floats in `.mat` `_BaseColor` and converts them to linear space during shader evaluation under Linear Color Space.)*

- **Prefab & Shared Material Integrity:** `DeskMat` in `Module3Scene.unity` carries exactly one material override (`m_Materials.Array.data[0] -> M_Room_DeskMat`), while `Assets/Prefabs/Furniture/DeskMat.prefab` still binds slot `[0]` to `M_Office_Rubber`, and `Assets/Materials/OfficePack/M_Office_Rubber.mat` remains untouched (`_BaseColor: (0.10196, 0.10980, 0.11765, 1)`). All 3 Stage A graybox materials (`Mat_Graybox_Floor/Wall/Ceiling.mat`), all 14 curated `OfficePack` materials, all 10 FBX files, and all 10 reusable prefabs remain intact.

### 14.6. Final Inspection Camera Framing & Transition to Gameplay Tasks

Verified directly from `Module3Scene.unity`:

- **Transform:** `Position = (-1.7, 1.6, 0)`, `Rotation = Quat(0.107963845, 0.29877278, -0.034040865, 0.94758636)` → Euler **`(13°, 35°, 0°)`**, `Scale = (1, 1, 1)`.
- **Camera Component:** `orthographic = 0` (**Perspective**), `field of view = 60°`, `near clip plane = 0.3`, `far clip plane = 1000`.
- **Role & Future Tasks:** `Main Camera` remains a static temporary inspection camera at human standing eye height (`Y = 1.6 m`) aimed toward the workstation. First-person locomotion (`Task 5.3`), mouse-look camera control with browser pointer lock (`Task 5.4`), gameplay collision boundaries (`Task 5.5`), and `Physics.Raycast()` object interaction (`Task 5.6`) are intentionally deferred to their dedicated tasks.

### 14.7. Student-Observed Visual Verification (`2026-12-21`)

*(Observed by the student in Unity Editor `6000.6.3f1` and reviewed via supplied screenshots; not independently executed by the agent.)*

- The furnished workstation renders cleanly under the refined Spot Light and warm neutral ambient illumination.
- The Stage A ceiling hotspot is no longer visibly present in the final lighting configuration.
- Realtime furniture shadows are visible, improving spatial grounding on the floor and desktop.
- Walls, ceiling, and floor exhibit a cohesive warm neutral palette, and `DeskMat` (`M_Room_DeskMat`) is visibly distinguishable from `DeskBig`'s dark matte top.
- The updated `Main Camera` framing provides a closer, well-balanced view of the workstation.
- No pink missing-shader materials or major geometry defects appear in the supplied screenshots.
- **Monitor Close-Up Observation:** A close-up Scene View screenshot still shows minor discontinuous dark lines around the `Monitor` screen border (documented as a known limitation in Section 14.9).

### 14.8. Agent-Verified Final Structural, Inventory & Repository Audit (`2026-12-21`)

*(Verified directly by the agent on serialized YAML, `.meta` files, and Git status.)*

- **Scene Roots & Architecture:** Exactly 4 roots (`Main Camera`, `RoomRoot`, `Lighting`, `FurnitureRoot`). All 6 Stage A room cubes preserve exact `6.0 × 6.0 × 3.0 m` interior transforms and `6` architectural `BoxCollider` components.
- **Furniture Hierarchy & Overrides:** `FurnitureRoot` retains identity transform `(0,0,0) / (0,0,0,1) / (1,1,1)`. All 11 furniture instances remain connected to their original 10 reusable prefabs with exact Stage B3 positions, rotations, and `(1,1,1)` scales. Only `DeskMat` has an added material override (`M_Room_DeskMat`); the other 10 instances have `0` extra overrides, and all 11 have `m_AddedComponents: []`, `m_AddedGameObjects: []`, `m_RemovedComponents: []`, `m_RemovedGameObjects: []`.
- **Zero Premature Gameplay Components:** Whole-scene class inventory confirms `0` `Rigidbody`, `0` extra colliders beyond the `6` architectural `BoxCollider`s, `1` `Camera`, `1` `Light`, and only `2` URP `MonoBehaviour`s (`UniversalAdditionalCameraData` and `UniversalAdditionalLightData`).
- **Preserved Static Geometry Inventory (Unchanged from Stage B3):**
  - Unique furniture prefab assets: `10` | Instantiated furniture objects: `11`
  - Instanced furniture vertices: `39,436` | Instanced furniture triangles: `21,670`
  - Architectural cube triangles: `72` (`6 × 12`) | **Total static architectural + furniture triangles: `21,742`**
  - *Caveat:* These remain **static mesh-instance inventory counts**, not measured GPU vertex workload, draw calls, visible per-frame triangles, FPS, or WebGL performance.
- **Repository Scope Isolation:** Task 5.1 artifacts (`SampleScene.unity`, `SetupVerificationLogger.cs`), URP Pipeline Assets (`PC_RPAsset.asset`, `Mobile_RPAsset.asset`), Modules 1, 2, and 4, shared Web Portal files, and `.github/workflows/deploy-pages.yml` are completely unmodified.

### 14.9. Known Limitations & Non-Blocking Assessment

1. **Monitor Screen Border Artifact (Non-Blocking for PoC):** Minor discontinuous dark lines remain visible around `Monitor`'s screen border in a close-up Scene View screenshot. The unmodified low-poly `Monitor.fbx` asset (`610` tris, single `M_Office_MonitorBody` slot) is intentionally preserved. Static screenshots cannot confirm, eliminate, or rule out Z-fighting, nor has dynamic multi-angle camera inspection been performed yet. **Assessment:** **Non-blocking for Task 5.2** — the artifact is minor at close range and does not impede room architecture, workstation readability, or upcoming gameplay tasks. Dynamic multi-angle observation should be performed naturally once first-person navigation and mouse-look are active in **Tasks 5.3–5.4**.
2. **WebGL Additional-Light Shadow Tier Caveat:** `RoomLight` is a `Spot Light` (URP Additional Light). `PC_RPAsset.asset` has `m_AdditionalLightShadowsSupported: 1`, whereas `Mobile_RPAsset.asset` (WebGL default) has `m_AdditionalLightShadowsSupported: 0`. WebGL shadow rendering must be verified and decided during **Task 5.7 (Unity Web Build)**.
3. **Static Inspection Camera Only:** `Main Camera` is not yet attached to a player controller; runtime navigation, collision boundaries, and raycast interaction remain unimplemented and unverified (Tasks 5.3–5.6).
4. **No Measured Runtime or WebGL Performance:** Frame rate, shadow-map cost, memory footprint, and browser rendering behavior have not been benchmarked yet (Tasks 5.7–5.9).

### 14.10. Stage C Acceptance Checklist

| # | Acceptance Criterion | Status | Verification Source |
|---|---|---|---|
| 1 | Lighting experiments (Exp. 1–5) documented; `RoomFillLight` deleted; single active realtime Spot Light (`RoomLight`) verified | **PASS** | Student experiments + Agent YAML audit |
| 2 | `RoomLight` exact serialized transform, Spot angles (`55°`/`120°`), color `#FFF8EE`, Intensity `6`, Range `8`, Soft Shadows, High tier verified | **PASS** | Agent YAML audit |
| 3 | `RenderSettings` Environment Lighting set to `Color` (`m_AmbientMode: 3`, `#A6A09A`); no baked lightmaps generated | **PASS** | Agent YAML & folder audit |
| 4 | 4 new URP/Lit Opaque materials created under `Assets/Materials/Room/` with `.meta` files and exact Base Color/Metallic/Smoothness | **PASS** | Agent `.mat`/`.meta` audit |
| 5 | Walls, Ceiling, Floor assigned new room materials; `DeskMat` uses scene-instance override (`M_Room_DeskMat`) preserving `DeskMat.prefab` & `M_Office_Rubber` | **PASS** | Agent YAML/GUID audit |
| 6 | Stage A graybox mats (3), OfficePack mats (14), FBX (10), Prefabs (10), URP assets, and Task 5.1 artifacts preserved untouched | **PASS** | Agent disk & Git audit |
| 7 | `Main Camera` updated to `(-1.7, 1.6, 0)`, Rot `(13°, 35°, 0°)`, Perspective, FOV `60°`, Near `0.3`, Far `1000` | **PASS** | Agent YAML audit |
| 8 | Stage A room geometry/colliders and Stage B3 furniture transforms/inventory (`21,742` static tris) preserved with zero premature gameplay components | **PASS** | Agent YAML/class audit |
| 9 | Student-observed visual results acceptable for PoC (hotspot resolved, shadows & contrast visible, Monitor limitation documented as non-blocking) | **PASS** | Student screenshots + Agent assessment |
| 10 | Stage C documentation, theory, limitations, knowledge check, and repository isolation verified | **PASS** | Agent (`task5.2-*.md`, `asset-attribution.md`, Git) |

### 14.11. Overall Task 5.2 Completion Assessment

All six substages of **Task 5.2 — Create a single-room interactive environment** (`Stage A`, `Stage B1`, `Stage B2.1`, `Stage B2.2`, `Stage B3`, and `Stage C`) have been implemented, verified through combined student Unity Editor observation and agent serialized-repository audits, and documented with clear separation between observed evidence, theoretical rationale, and remaining runtime unknowns. No blocking issues remain; **Task 5.2 is marked Completed (`[x]`) in `TASKS.md`**.

### 14.12. Readiness Assessment for Task 5.3 (WASD Character Movement)

- **Status:** **READY.**
- **Rationale:** `Module3Scene.unity` provides a verified `6.0 × 6.0 × 3.0 m` enclosed room with `Floor` at `Y = 0`, architectural `BoxCollider`s on all six enclosing surfaces, over `4.0 m` of open walkable floor space south of the workstation (`Z ∈ [-3.0, +1.035]`) plus `1.76 m` side corridors, clean lighting and materials, and zero conflicting gameplay scripts or rigidbodies. This forms an ideal, uncluttered baseline for introducing a player controller and New Input System WASD movement in **Task 5.3**.

### 14.13. Stage C Knowledge Check

#### Questions
1. Why did converting `RoomLight` from an omnidirectional `Point Light` to a downward-tilted `Spot Light` (`65°` pitch) eliminate the Stage A ceiling hotspot?
2. Why did widening the `Spot Light`'s cone transition from `103° / 111.3°` to `55° / 120°` remove the harsh boundary ring on the room walls and floor?
3. Why was Environment Lighting switched from `Skybox` to a flat warm-neutral `Color` (`#A6A09A`) instead of keeping the temporary `RoomFillLight`?
4. Why was `M_Room_DeskMat` applied as a **scene-instance material override** on `DeskMat` instead of editing `M_Office_Rubber.mat` directly?
5. Why is the verified difference between `PC_RPAsset.asset` (`m_AdditionalLightShadowsSupported: 1`) and `Mobile_RPAsset.asset` (`m_AdditionalLightShadowsSupported: 0`) important for future Task 5.7 (Unity Web Build)?

#### Separate Answer Key
1. A `Point Light` emits light in all directions (`360°`), so upward rays strike the nearby ceiling at very short distance ($1/d^2$ attenuation spikes irradiance). A downward-tilted `Spot Light` restricts emission to a forward cone aimed toward the desk and floor, preventing direct light from hitting the ceiling above it.
2. Angular attenuation interpolates intensity smoothly between `InnerSpotAngle` and `OuterSpotAngle`. A narrow `8.3°` band drops from full brightness to zero almost abruptly, producing a visible hard edge; widening the transition band to `65°` (`55° → 120°`) spreads the falloff gradually across the walls and floor.
3. `RoomFillLight` (a second `Point Light`) reintroduced a ceiling hotspot and added extra realtime per-fragment lighting cost. Flat `Color` ambient lighting removes the cool blue skybox tint and lifts shadowed areas uniformly across the enclosed room without adding another realtime `Light` component.
4. `M_Office_Rubber.mat` is shared by multiple OfficePack prefabs (`DeskBig`, `OfficeChair`, and `DeskMat.prefab`). Editing it directly would unintentionally lighten rubber accents on the desk and chair and mutate the curated Stage B2.2 asset; an instance-level override adjusts only the `DeskMat` instance inside `Module3Scene.unity`.
5. In URP, a `Spot Light` is classified as an **Additional Light**. While Editor/Standalone (`PC_RPAsset`) enables additional-light shadows so `RoomLight`'s soft shadows appear in Editor Play Mode, the WebGL default quality profile (`Mobile_RPAsset`) disables additional-light shadows (`0`), meaning shadows would silently disappear in the WebGL export unless explicitly reviewed in Task 5.7.
