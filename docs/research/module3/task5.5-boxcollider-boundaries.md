# Phase 5 – Task 5.5: Configure `BoxCollider` Boundaries (Stages A, B, C & D)

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.5 (Stage A: Research, Baseline Verification, Geometry Analysis & Collider Design — Completed; Stage B: Manual Pilot on `DesktopPC` & `DeskBig` — Completed & Audited; Stage C: Automated Editor Tool Execution & Idempotency — Completed & Audited; Stage D: Near-Plane Clipping Fix, Manual Visual/Play Mode Verification, Repository Audit & Final Acceptance — Completed)
- **Development Branch:** `feature/phase5-module3-webgame`
- **Accepted Baseline Commit:** `fef3109` (`feat(module3): implement and verify mouse-look camera controls`)
- **Target Scene:** `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity` *(updated only at `Main Camera` `near clip plane: 0.3 -> 0.05`)*
- **Target Prefabs:** `unity-projects/module3-game/Assets/Prefabs/Furniture/*.prefab` (all 10 connected FBX prefab variants configured and audited: `24` unique `BoxCollider`s → `25` in scene)
- **Editor Utility Script:** `unity-projects/module3-game/Assets/Editor/Module3FurnitureColliderSetup.cs` (`guid: d26c9688c3fdb564bb0dfd471d21650b`)
- **Engine Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, Built-in 3D Physics (PhysX), Universal Render Pipeline (URP `17.6.0`), Input System (`1.20.0`); Blender `5.2.2 LTS` (read-only offline mesh inspection)
- **Last Updated:** 2026-12-22
- **Status:** **Task 5.5 COMPLETED (`[x]` in `TASKS.md`)** — All four stages (Stages A, B, C, and D) and all **9/9** acceptance criteria (`TC-5.5-00` through `TC-5.5-08`) have passed across student-observed Unity Editor `6000.6.3f1` verification (automated audit/setup/idempotency, manual visual inspection, Play Mode collision/corridor/`StepOffset`/controls testing, and the `Main Camera` near-clipping fix `0.3 m -> 0.05 m`) and independent agent repository/YAML/`.meta` auditing (`78/78` paired `.meta` files); ready to proceed to **Task 5.6 (`Physics.Raycast()` Object Interaction)**. *(Quantitative physics/depth-precision profiling and WebGL browser rendering/runtime verification remain deferred to Tasks 5.7–5.9.)*

---

## 1. Research Objectives and Scope

### 1.1. Research Objectives

Task 5.5 establishes accurate, lightweight, static collision boundaries across the furnished `6 × 6 × 3 m` study/workspace room so the first-person `Player` cannot walk through solid furniture while preserving realistic empty spaces and preparing clean hit surfaces for future raycast interaction. Specifically, Stage A aims to:

1. **Verify the Accepted Task 5.4 Baseline:** Audit the Git state, serialized `Module3Scene.unity`, all 10 furniture prefabs, all 10 FBX `ModelImporter` `.meta` files, `DynamicsManager.asset`, `PlayerMovement.cs`, and `MouseLook.cs` without modifying any Unity asset.
2. **Establish Collision Geometry & Unity PhysX Theory:** Document the theoretical principles behind visual vs. collision geometry, primitive colliders vs. `MeshCollider`s, AABBs vs. OBBs, local vs. world bounds, grouped static colliders vs. `Rigidbody`-owned compound bodies, `CharacterController` clearance mechanics, and `Physics.Raycast()` resolution.
3. **Measure Actual Imported Furniture Geometry (Non-Mutating):** Inspect all 10 prepared `.fbx` models under `Assets/Models/OfficePack/` using read-only binary FBX parsing and Blender `5.2.2 LTS` welded sub-mesh analysis in Unity's verified local coordinate convention, without changing FBX import settings, pivots, scales, or Read/Write flags.
4. **Design Prefab-Level `BoxCollider` Specifications:** Produce a complete numerical `BoxCollider` design covering all 10 unique furniture prefabs (and all 11 scene instances), balancing geometric fidelity, preserved empty volumes (e.g., under-desk legroom, lamp arch, monitor underside), and raycast usability for Task 5.6.
5. **Analyze Spatial Safety & Navigability:** Transform every planned collider into `Module3Scene.unity` world space to verify room containment, desktop support heights, pairwise separations, corridors, spawn clearance, and `CharacterController` negotiability.
6. **Prepare a Safe Stage B Manual Pilot:** Author beginner-friendly Unity Editor instructions for configuring `DesktopPC.prefab` (single root `BoxCollider`) and `DeskBig.prefab` (multi-part child `BoxCollider`s) in Prefab Mode, plus a pending Play Mode verification checklist.

### 1.2. Stage A Scope Boundaries

- **In Scope (Stage A):**
  - Read-only verification of repository baseline, scene YAML, prefabs, FBX `.meta` files, physics settings, and runtime scripts.
  - Collision theory research grounded in installed Unity `6000.6.3f1` official documentation.
  - Non-mutating sub-part geometry extraction and mathematical world-space clearance analysis.
  - Research documentation (`docs/research/module3/task5.5-boxcollider-boundaries.md`) and updating Task 5.5 to `[/]` in `TASKS.md`.
- **Out of Scope / Deferred:**
  - Modifying `Module3Scene.unity`, furniture `.prefab` files, `.fbx` models, materials, lighting, `PlayerMovement.cs`, `MouseLook.cs`, input assets, or `ProjectSettings/*.asset`.
  - Executing Stage B manual prefab edits or Stage C remaining prefab setup / Editor automation (requires student review and explicit approval).
  - Adding `Rigidbody` components, physics-driven furniture, interaction layers, crosshair UI, or `Physics.Raycast()` selection/movement/rotation/placement (**Task 5.6**).
  - WebGL build export, portal integration, and cross-browser testing (**Tasks 5.7–5.9**).

---

## 2. Collision Geometry Theory

### 2.1. Visual Mesh Geometry vs. Collision Geometry

Real-time 3D engines separate **rendering geometry** from **physics collision geometry** because the two subsystems optimize for opposite goals:

- **Visual geometry (`MeshFilter` + `MeshRenderer`):** Built from hundreds or thousands of triangles (`21,670` furniture triangles across the 11 instances in `Module3Scene.unity`) to depict smooth silhouettes, curved armrests, bevels, keycaps, and decorative casters on the GPU.
- **Collision geometry (`Collider` components):** Consumed by the CPU physics engine (NVIDIA PhysX in Unity's Built-in 3D Physics) for broadphase culling, capsule sweeps (`CharacterController.Move()`), contact generation, and scene queries (`Physics.Raycast()`). Visual fidelity such as individual keyboard keycaps (`3,172` tris), caster wheel hubs, or recessed lamp screws has negligible impact on first-person walking feel, so approximating furniture with simple analytical volumes avoids unnecessary triangle-level intersection work.

### 2.2. Primitive Colliders vs. `MeshCollider` Trade-Offs

Per Unity `6000.6` documentation (*Introduction to primitive collider shapes*, *Introduction to Mesh colliders*, and *Collider types and performance*), the available 3D collider shapes carry distinct theoretical trade-offs (ordered from generally lowest to highest theoretical CPU cost):

| Collider Shape | Mathematical Representation | Strengths | Limitations & Browser/WebGL Relevance |
|---|---|---|---|
| **SphereCollider** | Center point + radius (4 floats) | Simplest distance-to-center test; rotation-invariant. | Poor fit for flat walls, desks, screens, and rectangular props. |
| **CapsuleCollider** | Line segment + radius | Smooth sliding around vertical edges; ideal for characters (`CharacterController`). | Rounded endcaps do not fit flat tabletops or boxy furniture well. |
| **BoxCollider** | Analytical cuboid (local center + size, oriented by `Transform`) | Exact match for rectangular architecture and boxy props; closed solid volume (cannot trap rays inside one-sided faces); clean composition into multi-box approximations. | Sharp corners; approximating curved silhouettes (chair backrest, mug, lamp shade) introduces small corner overhangs. |
| **Convex `MeshCollider`** | Pre-cooked convex hull (triangle polyhedron enclosing the mesh) | Fits irregular convex silhouettes; supports dynamic `Rigidbody`. | Fills in all concavities ("shrink-wraps" the empty space under a desk or arch of an architect lamp); requires mesh cooking; higher theoretical cost than a few primitives. |
| **Non-Convex (Concave) `MeshCollider`** | Pre-cooked BVH over mesh triangles | Matches visual triangles closely for static geometry. | Highest theoretical CPU/memory cost; requires mesh cooking (adds cooked physics data to builds or risks runtime cooking spikes); **one-sided collision faces** (objects can pass through from backfaces); **cannot** collide with other concave `MeshCollider`s and **cannot** be used with non-kinematic `Rigidbody` or `Is Trigger`. |

**Theoretical WebGL Trade-Off Note (No Unmeasured Performance Claims):** For a browser-based Unity WebGL game running on a single-threaded WebAssembly main loop (unless threads are explicitly configured), minimizing physics broadphase/narrowphase complexity and avoiding cooked triangle-mesh physics payloads (`21,670` furniture triangles) is theoretically advantageous compared with attaching `MeshCollider`s to every imported FBX. Approximating all 11 furniture instances with **25 analytical `BoxCollider`s** replaces 21,670 triangles with simple cuboid tests and preserves concave openings (under the desk, under the monitor screen, inside the lamp arch). *Note: No CPU frame-time, PhysX profiler, or WebGL benchmark has been measured yet; actual runtime behavior will be evaluated qualitatively in Editor Play Mode (Stage C) and in browser testing (Tasks 5.7–5.9).*

---

## 3. Bounding Box Mathematics

### 3.1. Axis-Aligned Bounding Boxes (AABB)

An **Axis-Aligned Bounding Box (AABB)** is a cuboid whose six faces are strictly parallel to the coordinate axes of its reference frame ($X$, $Y$, $Z$). In Unity, `UnityEngine.Bounds` represents an AABB using four interrelated `Vector3` properties:

- **Center ($\vec{c}$):** Geometric midpoint of the box.
- **Size ($\vec{s} = (s_x, s_y, s_z)$):** Full width, height, and depth along each axis.
- **Extents ($\vec{e}$):** Half-size along each axis:
  $$\vec{e} = \frac{\vec{s}}{2}$$
- **Minimum ($\vec{b}_{\min}$) and Maximum ($\vec{b}_{\max}$) corners:**
  $$\vec{b}_{\min} = \vec{c} - \vec{e}, \qquad \vec{b}_{\max} = \vec{c} + \vec{e}$$

Equivalently, given a mesh's vertex set $\{ \vec{v}_1, \dots, \vec{v}_n \}$, its tight AABB is defined by per-axis extrema:

$$\vec{b}_{\min} = \left(\min_i x_i,\ \min_i y_i,\ \min_i z_i\right), \qquad \vec{b}_{\max} = \left(\max_i x_i,\ \max_i y_i,\ \max_i z_i\right)$$
$$\vec{s} = \vec{b}_{\max} - \vec{b}_{\min}, \qquad \vec{c} = \frac{\vec{b}_{\min} + \vec{b}_{\max}}{2}$$

Because all 10 normalized `OfficePack` meshes have bottom-centered pivots ($\min_i y_i = 0$ and horizontal midpoint $(0, 0)$ in XZ), a single root-level AABB `BoxCollider` always has $\vec{c} = (0,\ s_y / 2,\ 0)$ and $\vec{s} = (s_x,\ s_y,\ s_z)$.

### 3.2. Oriented Bounding Boxes (OBB) and Collider Rotation

An **Oriented Bounding Box (OBB)** is a cuboid aligned to an arbitrary orthogonal local basis $(\hat{u}_x, \hat{u}_y, \hat{u}_z)$ defined by a `Transform`'s rotation matrix $R$, rather than the world axes.

In Unity, a `BoxCollider` component itself has only `Center` and `Size`—it has **no rotation field of its own**. Instead, the `BoxCollider` is always axis-aligned in **its own GameObject's local space**, and becomes an **OBB in parent/world space** whenever its GameObject (or any ancestor) is rotated.

- **Why this matters for `LampArchitect` and `OfficeChair`:**
  - `LampArchitect`'s lower and upper twin struts run diagonally at `+50°` and `-33°` in the XY plane. An axis-aligned box enclosing the lower arm spans `0.241 × 0.262 m` in XY (`0.063 m²` area), mostly empty air. Rotating a dedicated child GameObject (`Col_LowerArm`) by `(0, 0, 50°)` allows a tight OBB of `0.353 × 0.043 m` (`0.015 m²` area)—eliminating ~76% of the wasted 2D silhouette area.
  - `OfficeChair`'s backrest reclines backward by `~8.25°` around local X. Rotating `Col_Backrest` by `(-8°, 0, 0)` reduces its depth thickness from `0.223 m` (axis-aligned) to `0.161 m` (**27% less volume**).
- **World-Space Broadphase Note:** PhysX still wraps every rotated OBB inside a loose world-space AABB (`Collider.bounds`) for broadphase culling, then performs exact OBB narrowphase intersection and ray-OBB intersection using the collider's world transform.

### 3.3. Mesh-Local vs. World-Space Bounds

Unity exposes three distinct `Bounds` properties that beginners frequently confuse:

| API Property | Coordinate Space | Changes with `Transform`? | Safe to Copy into `BoxCollider` `Center`/`Size`? |
|---|---|---|---|
| `Mesh.bounds` | **Mesh-local space** (vertex space of `MeshFilter.sharedMesh`) | **No** (invariant to GameObject position, rotation, and scale) | **Yes** (only when the `BoxCollider` is on the same GameObject with identity local child offset). |
| `Renderer.bounds` | **World-space AABB** enclosing the rendered object | **Yes** (shifts with position, inflates on rotation, scales with lossyScale) | **No!** Copying `Renderer.bounds.center` puts a world position (e.g., `(0.91, 0.99, 2.48)`) into local `Center`, launching the collider meters away; rotating by 45° inflates `Renderer.bounds.size` by up to $\sqrt{2}\times$. |
| `Collider.bounds` | **World-space AABB** enclosing the physics collider | **Yes** (returns zero-sized bounds if the collider is disabled) | **No** (read-only world AABB computed by PhysX from local `Center`/`Size` + world `Transform`). |

---

## 4. Unity Collider Types and Coordinate Systems

### 4.1. `BoxCollider` Local `Center`, `Size`, and Parent-Child Transform Inheritance

A `BoxCollider` evaluates its physical box in the local space of the GameObject it is attached to, and then transforms that box through the parent-child hierarchy to world space:

$$\mathbf{M}_{\text{world}} = \mathbf{M}_{\text{FurnitureRoot}} \cdot \mathbf{M}_{\text{PrefabRoot}} \cdot \mathbf{M}_{\text{CollidersContainer}} \cdot \mathbf{M}_{\text{ChildCollider}}$$

For Module 3:
- `FurnitureRoot` has an **identity Transform**: `Position (0,0,0)`, `Rotation (0,0,0)`, `Scale (1,1,1)`.
- Every furniture scene instance has **unit scale `(1,1,1)`** and clean yaw rotation (`0°` or `180°`).
- For multi-collider prefabs (`DeskBig`, `OfficeChair`, `Monitor`, `LampArchitect`), placing an empty container child named `Colliders` at **identity Transform `(0,0,0) / (0,0,0) / (1,1,1)`** ensures that every child collider (`Col_*`) operates directly in the prefab root's metric coordinate system (`1 unit = 1 meter`).
- **Two Clean Ways to Position a Child `BoxCollider`:**
  1. **Axis-aligned child (`Local Rotation = (0,0,0)`):** Keep `Local Position = (0,0,0)`, `Local Scale = (1,1,1)`, and enter the exact local coordinates in `BoxCollider.Center` and `BoxCollider.Size` (simple to verify against prefab-local coordinates and easy to inspect in `Edit Collider`).
  2. **Rotated OBB child (`Local Rotation != (0,0,0)`):** Place the child GameObject's `Local Position` at the sub-part's center, set `Local Rotation` to the part's tilt angle (e.g., `(-8°, 0, 0)` or `(0, 0, 50°)`), keep `Local Scale = (1,1,1)`, set `BoxCollider.Center = (0,0,0)`, and set `BoxCollider.Size` to the oriented dimensions. Setting `Center = (0,0,0)` guarantees the box rotates cleanly around its own geometric midpoint!

> **Never use non-uniform `Transform.localScale` on rotated child colliders or parents of rotated colliders:** Non-uniform scale combined with rotation introduces shear, which PhysX primitive boxes cannot represent faithfully. Keep all furniture and collider GameObjects at `Local Scale = (1, 1, 1)` and control box dimensions strictly through `BoxCollider.Size`.

### 4.2. Static Colliders, `Rigidbody` Ownership, and Compound Colliders

Unity `6000.6` classifies 3D colliders into three primary types based on `Rigidbody` ownership (*Introduction to collider types*):

1. **Static Collider:** A GameObject with a `Collider` and **no `Rigidbody`** (and no `ArticulationBody` on itself or any parent). Does not respond to physics forces; blocks `CharacterController` sweeps and dynamic bodies, and participates in `Physics.Raycast()` queries.
2. **Dynamic Collider:** A `Collider` attached to (or child of) a non-kinematic `Rigidbody` (`isKinematic = false`). Simulated by gravity, forces, impulses, and collision resolution.
3. **Kinematic Collider:** A `Collider` attached to (or child of) a kinematic `Rigidbody` (`isKinematic = true`). Immovable by forces, moves via script (`Rigidbody.MovePosition` / `MoveRotation`), can wake sleeping dynamic bodies and trigger collision/trigger callbacks.

#### Crucial Architectural Distinction: Grouped Static `BoxCollider`s vs. Compound Colliders

In official Unity `6000.6` terminology (*Introduction to compound colliders*):
> *"A compound collider is a collection of colliders on the same **Rigidbody** GameObject. Compound colliders collectively behave like a single Rigidbody collider."*

- **What Task 5.5 Implements (Grouped Static `BoxCollider`s):** None of the 10 furniture prefabs carry a `Rigidbody`. Therefore, attaching multiple `BoxCollider` children under `DeskBig/Colliders/`, `OfficeChair/Colliders/`, `Monitor/Colliders/`, and `LampArchitect/Colliders/` creates **hierarchically grouped static colliders**—**not** `Rigidbody`-owned compound physics bodies. Each `BoxCollider` is registered individually in PhysX's static acceleration structure (`m_IncrementalStaticBroadphase: 1` verified in `DynamicsManager.asset`).
- **Why Static Colliders Are Correct Here:**
  - Module 3 furniture does not fall, tumble, bounce, or get pushed around by simulated forces; it acts as immovable architectural/workspace boundaries during Task 5.5 and will be moved explicitly by script in Task 5.6.
  - Official Unity `6000.6` guidance (*Move static colliders to prevent performance issues*) explicitly recommends **not** adding a `Rigidbody` solely to move a static object occasionally when physics simulation is unnecessary.
  - Because static-vs-static pairs generate **no collision contact callbacks or depenetration forces** (*Interaction between collider types*), minor internal joint overlaps between child boxes of the same static prefab (e.g., where `OfficeChair`'s backrest meets its seat or `LampArchitect`'s arm joins its elbow) are completely harmless and prevent raycast seam gaps.
- **Forward Compatibility Note (`m_AutoSyncTransforms: 0`):** Verified in `ProjectSettings/DynamicsManager.asset` (line 22), `m_AutoSyncTransforms` is disabled (`0`). When Task 5.6 moves a furniture root's `Transform` via script, PhysX updates static collider poses at the next physics step—or immediately if Task 5.6 calls `Physics.SyncTransforms()` before performing a same-frame raycast/overlap validation.

---

## 5. `CharacterController` Collision Considerations

Verified directly in `Module3Scene.unity` (`CharacterController &1898920106`) and `ProjectSettings/DynamicsManager.asset`:

| Parameter | Verified Value | Physical Meaning & Impact on Task 5.5 |
|---|---|---|
| `Height` | `1.80 m` | Total inner capsule height (`local Y ∈ [0.00, 1.80]`). Upright `Player` cannot pass beneath `DeskBig`'s tabletop (`Y_bottom = 0.6966 m`). |
| `Radius` | `0.30 m` | Nominal horizontal capsule radius (`0.60 m` inner diameter). |
| `Center` | `(0, 0.9, 0)` | Places inner capsule bottom at `local Y = 0.00 m` and top at `local Y = 1.80 m`. |
| `Skin Width` | `0.03 m` | Outer contact shell around the capsule (`10%` of `Radius`, matching Unity's official recommendation) preventing numerical snagging and jitter. Adds `0.03 m` around the capsule vertically (explaining Task 5.3's observed grounded height `Y ≈ 0.03 m`) and horizontally → **effective clearance radius `0.33 m` (`0.66 m` diameter)**. |
| `Default Contact Offset` | `0.01 m` | Project-wide PhysX `DynamicsManager.m_DefaultContactOffset` (`1 cm`), giving colliders a thin contact generation margin around analytical faces. |
| `Step Offset` | `0.20 m` | Maximum vertical step height the capsule can climb automatically while moving horizontally. Any standalone low obstacle `< 0.20 m` high without an upper blocking collider above it could be stepped onto by the Player. |
| `Slope Limit` | `45°` | Maximum climbable incline angle (vertical `BoxCollider` sides are `90°`, so the Player slides smoothly along walls and furniture faces instead of climbing them). |
| `Min Move Distance` | `0` | Ensures even small `Move()` steps maintain stable grounding and collision contact. |

### `Step Offset` Safety Evaluation for Low Furniture Parts

- **`DeskBig` legs:** Extend continuously from `Y = 0.0000 m` to `Y = 0.6966 m` (far above `Step Offset = 0.20 m`) → Player cannot step onto desk legs.
- **`OfficeChair` caster base (`Col_Base`, `Y ∈ [0.0000, 0.0774 m]`):** Although `0.0774 m < 0.20 m`, `Col_Base` protrudes at most `7.2 mm` (`0.0072 m`) ahead of `Col_Seat` (`Z_max = +0.3648` vs `+0.3577`) and sits *inside* the horizontal footprint of `Col_Armrest_Left/Right` (`X = ±0.2933` vs `±0.3314`) and `Col_Backrest` (`Z_min = -0.1972` vs `-0.376`). Because the `1.80 m`-tall capsule strikes `Col_Seat`, `Col_Armrest`, or `Col_Backrest` well before its lower hemisphere can step over `Col_Base`, unintended chair-climbing is not expected—and is explicitly included as a Play Mode test case in Section 13.
- **Desktop props (`Y ≥ 0.750 m`):** Elevated on `DeskBig` well above `Step Offset` (`0.20 m`), completely unreachable by ground-level stepping.

---

## 6. Baseline Verification (Stage A — Agent-Verified)

Verified directly by the agent on `2026-12-21` using Git CLI and non-mutating Python parsing of `Module3Scene.unity`, all 10 `.prefab` files, all 10 `.fbx.meta` files, `DynamicsManager.asset`, `ProjectVersion.txt`, `PlayerMovement.cs`, and `MouseLook.cs`:

| Check Area | Expected Baseline | Observed Repository State | Status |
|---|---|---|---|
| **Git Branch & HEAD** | `feature/phase5-module3-webgame`, HEAD `feat(module3): implement and verify mouse-look camera controls`, clean tree | Branch `feature/phase5-module3-webgame`, HEAD `fef3109` (`feat(module3): implement and verify mouse-look camera controls`), working tree clean prior to Task 5.5 | **PASS** |
| **Unity & Physics Backend** | Unity `6000.6.3f1`, default 3D PhysX settings | `ProjectVersion.txt` = `6000.6.3f1 (45d8eee7de74)`; `DynamicsManager.asset`: `m_Gravity = (0, -9.81, 0)`, `m_DefaultContactOffset = 0.01`, `m_QueriesHitBackfaces = 0`, `m_QueriesHitTriggers = 1`, `m_AutoSyncTransforms = 0`, `m_IncrementalStaticBroadphase = 1` | **PASS** |
| **Room Interior Dimensions** | `6 × 6 × 3 m` interior (`X, Z ∈ [-3, +3]`, `Y ∈ [0, 3]`) | Verified exact transforms on `Floor`, `Ceiling`, `NorthWall`, `SouthWall`, `EastWall`, `WestWall` | **PASS** |
| **Architectural `BoxCollider`s** | 6 enabled non-trigger `BoxCollider`s (`Center (0,0,0)`, `Size (1,1,1)`) on the 6 room slabs | `class 65 (BoxCollider) = 6` total in scene; all 6 on room slabs (`m_Enabled: 1`, `m_IsTrigger: 0`, `Center (0,0,0)`, `Size (1,1,1)`) | **PASS** |
| **`FurnitureRoot` Transform** | Identity Transform `(0,0,0) / (0,0,0,1) / (1,1,1)` | `Transform &1639736275`: `Pos (0,0,0)`, `Rot (0,0,0,1)`, `Scale (1,1,1)` | **PASS** |
| **Furniture Prefabs (10)** | 10 connected FBX prefab variants under `Assets/Prefabs/Furniture/`, 0 premature colliders/Rigidbodies | All 10 `.prefab` files link exact `.fbx` GUIDs, `m_AddedComponents: []`, `m_AddedGameObjects: []`, `hasColOrRB = False`, curated URP material overrides intact | **PASS** |
| **FBX Importer Settings (10)** | Uniform import settings (`addColliders: 0`, `isReadable: 0`, `globalScale: 1`) | All 10 `.fbx.meta` files confirm `globalScale: 1`, `useFileUnits: 1`, `useFileScale: 1`, `bakeAxisConversion: 0`, `isReadable: 0`, `addColliders: 0`, `meshCompression: 0` | **PASS** |
| **Scene Furniture Instances (11)** | 11 independent instances under `FurnitureRoot`; `SpeakerLeft` & `SpeakerRight` share `SpeakerDesktop.prefab` | `class 1001 (PrefabInstance) = 11`, all parented to `FurnitureRoot (&1639736275)`, `m_AddedComponents: []`, `m_AddedGameObjects: []`; `SpeakerLeft` and `SpeakerRight` both reference `SpeakerDesktop.prefab` (`guid: ba6ccf3cb6fab014ea7eea0ccbcaa26e`); exact Stage B3 transforms & `DeskMat` material override preserved | **PASS** |
| **Zero Premature Physics** | 0 furniture colliders, 0 `Rigidbody` | Whole-scene counts: `BoxCollider = 6` (architecture only), `MeshCollider = 0`, `SphereCollider = 0`, `CapsuleCollider = 0`, `Rigidbody = 0` | **PASS** |
| **`Player` `CharacterController`** | `Height 1.8`, `Radius 0.3`, `Center (0, 0.9, 0)`, `Skin Width 0.03`, `Step Offset 0.2` | `CharacterController &1898920106`: `m_Enabled: 1`, `m_Height: 1.8`, `m_Radius: 0.3`, `m_Center: (0, 0.9, 0)`, `m_SkinWidth: 0.03`, `m_StepOffset: 0.2`, `m_SlopeLimit: 45`, `m_MinMoveDistance: 0` | **PASS** |
| **Scripts & Sensitivity** | `PlayerMovement.cs` (`moveSpeed: 2`) & `MouseLook.cs` (`mouseSensitivity: 0.12`) unchanged | Verified in `Module3Scene.unity` (`&1898920107` `moveSpeed: 2`; `&1898920108` `mouseSensitivity: 0.12`, `minPitch: -80`, `maxPitch: 80`, `cameraTransform: {fileID: 961739753}`) and source files (`MouseLook.cs:42 = 0.12f`) | **PASS** |

- **Baseline Discrepancies Found:** **None (`0`).**

---

## 7. Geometry Measurement Methodology

To obtain accurate sub-part `BoxCollider` dimensions without fabricating sub-mesh geometry from overall AABBs and without mutating any FBX import setting (`isReadable` remains `0`):

1. **Read-Only Binary FBX Header Inspection:** A temporary scratch Python parser inspected the FBX 7400 binary `GlobalSettings` and `Vertices` nodes of the actual imported `.fbx` files in `unity-projects/module3-game/Assets/Models/OfficePack/`. All 10 files store vertices in standard **Right-Handed Y-Up** FBX space (`UpAxis = +Y`, `FrontAxis = +Z`, `CoordAxis = +X`, `UnitScaleFactor = 100.0`, zero model pre-rotation/translation/scale).
2. **Coordinate Handedness Verification (RH FBX → LH Unity):** Because all 10 `.fbx.meta` files have `bakeAxisConversion: 0`, Unity's FBX importer converts Right-Handed Y-Up FBX coordinates $(x_{\text{fbx}}, y_{\text{fbx}}, z_{\text{fbx}})$ into Left-Handed Y-Up Unity local coordinates via:
   $$(x_{\text{unity}},\ y_{\text{unity}},\ z_{\text{unity}}) = (-x_{\text{fbx}},\ +y_{\text{fbx}},\ +z_{\text{fbx}})$$
   This exact sign mapping was cross-checked against four independent verified scene references in `Module3Scene.unity`:
   - `OfficeChair` (`Rot Y = 0°`, facing `+Z` toward `DeskBig`): backrest lies at $Z \in [-0.365, -0.142]$ and front of seat extends to $Z = +0.358$ → confirms $Z_{\text{unity}} = +Z_{\text{fbx}}$.
   - `WirelessMouse` (`Rot Y = 0°`) and `SpeakerDesktop` (`Rot Y = 180°`): scroll wheel lies at $+Z$, speaker rear wire terminals lie at $-Z$ → confirms $Z_{\text{unity}} = +Z_{\text{fbx}}$.
   - `LampArchitect` (placed on left rear desk corner `X = -0.91` with `Rot Y = 180°`): shade sits at $X_{\text{fbx}} \in [+0.059, +0.236]$ → under $X_{\text{unity}} = -X_{\text{fbx}}$, shade sits at $X_{\text{unity}} \in [-0.236, -0.059]$, which after `Rot Y = 180°` projects **inward** over the workspace (`X_world ≈ -0.76 m`), matching the Stage B3 visual orientation adjustment.
   - `DeskBig` overall bounds: exact match (`2.47614 × 0.75000 × 1.05178 m`) to the student-measured Stage B2.2 Unity auto-fitted pilot `BoxCollider` (`Size: 2.476136, 0.75, 1.051779`).
3. **Read-Only Welded Sub-Part & OBB Extraction (Blender `5.2.2 LTS` Headless):** Each `.fbx` file was loaded into an ephemeral in-memory Blender session (`--background`, never saving), vertices were welded in-memory (`dist = 1e-4 m`) solely to separate physical sub-parts into connected mesh islands, and each sub-part's exact Unity-space AABB—plus rotated OBB projections for angled arms (`LampArchitect`) and reclined backrest (`OfficeChair`)—was recorded.
4. **Rounding & Flush-Contact Normalization:** Sub-part values were rounded cleanly to `0.0001 m` (`0.1 mm`) while enforcing exact flush contact at `Y = 0.0000 m` (floor/desk base) and `Y = 0.7500 m` (desk tabletop surface). Because right-handed to left-handed mirroring of asymmetric sub-parts (`DeskBig` legs' `2.34 cm` X-asymmetry, `LampArchitect` shade/arms) relies on Unity's importer sign convention, **visual inspection with `Edit Collider` in Unity Prefab Mode is required during Stage B/C** to confirm 100% alignment directly inside Unity Editor.

---

## 8. Furniture-Specific Collider Design Decisions

### Summary Overview (10 Unique Prefabs → 11 Scene Instances → 25 Static `BoxCollider`s)

| Prefab | Instances | Strategy | Collider Count | Volume Reduction vs. Single AABB | Primary Rationale |
|---|---:|---|---:|---:|---|
| `DeskBig` | 1 | Multi-box (tabletop + 4 legs) | **5** | **-92.1%** (`0.154` vs `1.953 m³`) | Preserves full `2.13 × 0.70 × 0.73 m` open under-desk legroom while keeping tabletop (`Y = 0.7500 m`) flush for desktop props and raycasts. |
| `OfficeChair` | 1 | Multi-box (base, stem, seat, reclined backrest, 2 armrests) | **6** | **-71.4%** (`0.156` vs `0.545 m³`) | Avoids a monolithic block; captures true `0.663 m` armrest width and `8°` reclined backrest without wrapping empty air above the seat or around the central stem. |
| `Monitor` | 1 | Multi-box (screen, stand base, stand neck) | **3** | **-75.7%** (`0.011` vs `0.045 m³`) | Preserves open clearance beneath left/right screen edges (`Y < 0.088 m`) and eliminates invisible block protrusion in front of the display. |
| `LampArchitect` | 1 | Multi-box with 2 rotated OBB arms (base, lower arm, upper arm, head) | **4** | **-80.6%** (`0.011` vs `0.058 m³`) | Tightly follows the articulated Z-shape via oriented child boxes (`+50°`, `-33°`), preserving open space inside the lamp arch while staying raycastable on every segment. |
| `DesktopPC` | 1 | Single root `BoxCollider` | **1** | 0% (tight natural box) | Nearly exact rectangular ATX tower; tiny rubber feet (`1.2 cm`) and top studs (`0.3 cm`) do not warrant separate colliders. |
| `SpeakerDesktop` | 2 (`SpeakerLeft`, `SpeakerRight`) | Single root `BoxCollider` | **1** (`×2 = 2`) | 0% (tight natural box) | Compact rectangular cabinet; rear wire binding posts protrude only `3.6 mm`; single prefab change propagates identically to both speaker instances. |
| `Keyboard` | 1 | Single root `BoxCollider` | **1** | 0% (compact low wedge) | Low-profile `3.9 cm`-tall rectangular peripheral; per-keycap colliders would add pointless complexity. |
| `WirelessMouse` | 1 | Single root `BoxCollider` | **1** | 0% (tiny compact prop) | Palm-sized `6.3 × 3.4 × 11.6 cm` prop; single fitted box ensures reliable Task 5.6 raycast selection. |
| `Mug` | 1 | Single root `BoxCollider` | **1** | 0% (tiny compact prop) | Small `8.7 × 8.5 × 11.6 cm` decorative cup + handle; splitting handle from cylinder adds negligible benefit for a `11.6 cm` object. |
| `DeskMat` | 1 | Single root `BoxCollider` | **1** | 0% (exact flat mat) | Exact `1.000 × 0.003 × 0.370 m` slab sitting flush between `DeskBig` (`Y = 0.750`) and `Keyboard`/`WirelessMouse` (`Y = 0.753`) for Task 5.6 raycasting. |
| **Total** | **11** | **6 single-root + 4 multi-child** | **25** (in scene) | — | Replaces `21,670` furniture triangles with `25` analytical boxes (`31` total including 6 room slabs). |

### Detailed Adjustments & Justifications

1. **`DeskBig` (5 boxes — Tabletop + 4 Legs):** Welded mesh analysis confirmed exactly 5 geometric islands: a `5.33 cm`-thick tabletop (`Y ∈ [0.6967, 0.7500]`) and 4 legs (`Y ∈ [0.0000, 0.7054]`). Leg colliders are trimmed vertically by `8.8 mm` to `Y ∈ [0.0000, 0.6966]` so they meet the underside of `Col_Tabletop` (`Y ∈ [0.6966, 0.7500]`) flush with zero self-overlap. Inspection also revealed a slight `2.34 cm` horizontal asymmetry in the original source mesh (`left legs X ≈ -1.0918 m`, `right legs X ≈ +1.1152 m`); exact measured centers are specified and flagged for visual confirmation in the Stage B pilot.
2. **`OfficeChair` (6 boxes — Base, Stem, Seat, Reclined Backrest, Left & Right Armrests):** A 3-box simplification (base, seat, backrest) would either omit the armrests (allowing `6.5 cm` visual clipping on each side) or inflate the seat box unnecessarily. Adding two small armrest boxes (`0.065 × 0.261 × 0.336 m`) and separating `Col_Stem` from `Col_Base` accurately matches the chair silhouette while keeping only 6 boxes total (ignoring individual wheel casters). Rotating `Col_Backrest` by `(-8°, 0, 0)` matches the `8.25°` recline angle and shrinks backrest volume by 27%.
3. **`Monitor` (3 boxes — Screen, Stand Base, Stand Neck):** Splitting the stand into `Col_StandBase` (`Y: 0..0.0248 m`) and `Col_StandNeck` (`Y: 0.0248..0.2572 m`, width `0.0471 m`, tucked behind the panel at `Z = -0.0436 m`) is superior to a 2-box design, which would place a `15.7 cm`-deep invisible solid block protruding `7 cm` in front of the screen.
4. **`LampArchitect` (4 boxes — Base, Rotated Lower Arm, Rotated Upper Arm, Head):** Using 2 oriented child `BoxCollider`s (`Col_LowerArm` at `Rot Z = +50°`, `Col_UpperArm` at `Rot Z = -33°`, `Size Z = 0.0279 m` matching the pivot joint width for clean raycast targeting) avoids huge axis-aligned empty boxes around the diagonal twin struts and reduces total collider volume by 80.6% compared to a single AABB.
5. **Simple Desktop Props (`DesktopPC`, `SpeakerDesktop`, `Keyboard`, `WirelessMouse`, `Mug`, `DeskMat`):** Each object's silhouette is either genuinely cuboid or sufficiently small (`<= 11.6 cm`) that a single root `BoxCollider` provides accurate blocking and clean raycast hitboxes with zero unnecessary child hierarchy overhead.

---

## 9. Numerical Collider Specification Tables

> **Coordinate Convention:** All coordinates are in **prefab-local Unity space** (`+X` right, `+Y` up, `+Z` forward; `1 unit = 1 meter`) assuming `Local Scale = (1, 1, 1)` on every prefab root, `Colliders` container, and child collider node. For multi-collider prefabs, `Colliders` is an empty child GameObject directly under the prefab root with identity transform `Pos (0,0,0)`, `Rot (0,0,0)`, `Scale (1,1,1)`. All colliders have **`Enabled = true`** and **`Is Trigger = false`**.

### 9.1. Multi-Collider Prefabs (4 Prefabs → 18 `BoxCollider`s)

| Target Prefab | Collider GameObject Location | Purpose | Child Local Pos / Rot / Scale | `BoxCollider` Center `(X, Y, Z)` | `BoxCollider` Size `(X, Y, Z)` | Enabled / Is Trigger | Geometry Source | Confidence & Manual Inspection | Expected Approximation Limitations |
|---|---|---|---|---|---|---|---|---|---|
| **`DeskBig`** *(Pilot #2)* | `Colliders/Col_Tabletop` | Tabletop blocking & desktop prop support plane (`Y = 0.7500`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.7233, 0.0000)` | `(2.4761, 0.0534, 1.0518)` | `true` / `false` | Welded FBX `isl[4]` (`Black` top) + B2.2 Unity bounds | **High** — verify top/edge fit in Prefab Mode (`Edit Collider`) | Exact rectangular prism; `<0.1 mm` vertical rounding (`0.6966..0.7500`). |
| **`DeskBig`** *(Pilot #2)* | `Colliders/Col_Leg_FrontLeft` | Front-left leg boundary (`-X, -Z`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(-1.0918, 0.3483, -0.3985)` | `(0.0772, 0.6966, 0.0701)` | `true` / `false` | Welded FBX `isl[0]` + RH→LH `(-x,y,z)` | **High (verify X sign)** — confirm visual leg alignment in Prefab Mode | Box wraps cylindrical leg + foot pad; trimmed flush at `Y = 0.6966`. |
| **`DeskBig`** *(Pilot #2)* | `Colliders/Col_Leg_FrontRight` | Front-right leg boundary (`+X, -Z`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(+1.1152, 0.3483, -0.3985)` | `(0.0772, 0.6966, 0.0701)` | `true` / `false` | Welded FBX `isl[2]` + RH→LH `(-x,y,z)` | **High (verify X sign)** — confirm `2.34 cm` mesh asymmetry visually | Same as above; slightly offset in source mesh (`+1.1152` vs `-1.0918`). |
| **`DeskBig`** *(Pilot #2)* | `Colliders/Col_Leg_BackLeft` | Back-left leg boundary (`-X, +Z`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(-1.0918, 0.3483, +0.3992)` | `(0.0772, 0.6966, 0.0701)` | `true` / `false` | Welded FBX `isl[1]` + RH→LH `(-x,y,z)` | **High (verify X sign)** — confirm visual leg alignment in Prefab Mode | Box wraps cylindrical leg + foot pad; trimmed flush at `Y = 0.6966`. |
| **`DeskBig`** *(Pilot #2)* | `Colliders/Col_Leg_BackRight` | Back-right leg boundary (`+X, +Z`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(+1.1152, 0.3483, +0.3992)` | `(0.0772, 0.6966, 0.0701)` | `true` / `false` | Welded FBX `isl[3]` + RH→LH `(-x,y,z)` | **High (verify X sign)** — confirm `2.34 cm` mesh asymmetry visually | Same as above. |
| **`OfficeChair`** | `Colliders/Col_Base` | 5-star wheelbase & casters footprint | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.0387, 0.0838)` | `(0.5867, 0.0774, 0.5620)` | `true` / `false` | Welded FBX `isl[2..7]` (`Y ≤ 0.12 m`) | **High** — verify footprint & `StepOffset` test in Play Mode | Square box covers 5-star radial spokes & wheels (empty corners between spokes). |
| **`OfficeChair`** | `Colliders/Col_Stem` | Central gas-lift column | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.2072, 0.0513)` | `(0.0755, 0.2596, 0.0755)` | `true` / `false` | Welded FBX `isl[2]` (`0.12 < Y ≤ 0.36`) | **High** — verify vertical connection between base and seat | Box wraps cylindrical hydraulic stem (`Y = 0.0774..0.3370`). |
| **`OfficeChair`** | `Colliders/Col_Seat` | Seat cushion body | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.3867, 0.0913)` | `(0.5327, 0.0994, 0.5327)` | `true` / `false` | Welded FBX `isl[1]` (seat mesh) | **High** — verify cushion edges in Prefab Mode | Rounded front/back cushion edges approximated by flat box faces. |
| **`OfficeChair`** | `Colliders/Col_Backrest` | Reclined backrest & headrest (OBB) | `(0.0000, 0.7515, -0.2429)` / `(-8, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.0000, 0.0000)` | `(0.5327, 0.7700, 0.1605)` | `true` / `false` | Welded FBX `isl[0]` + `-8°` X-tilt OBB projection | **Medium-High** — verify `-8°` recline tilt direction in Prefab Mode | Curved lumbar/headrest contours cause `~1.1–1.8 cm` corner overhang at top/rear; `6.4 cm` benign static joint overlap with `Col_Seat`. |
| **`OfficeChair`** | `Colliders/Col_Armrest_Left` | Left armrest & support (`-X`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(-0.2990, 0.4630, 0.0970)` | `(0.0649, 0.2613, 0.3358)` | `true` / `false` | Welded FBX `isl[8]` (`X < -0.26`) | **High** — verify armrest outer width in Prefab Mode | Encloses open C-loop beneath armrest pad (`Y = 0.332..0.594`). |
| **`OfficeChair`** | `Colliders/Col_Armrest_Right` | Right armrest & support (`+X`) | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(+0.2990, 0.4630, 0.0970)` | `(0.0649, 0.2613, 0.3358)` | `true` / `false` | Welded FBX `isl[8]` (`X > +0.26`) | **High** — verify armrest outer width in Prefab Mode | Symmetric mirror of `Col_Armrest_Left`. |
| **`Monitor`** | `Colliders/Col_Screen` | Thin display panel & bezel | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.2755, -0.0125)` | `(0.6200, 0.3744, 0.0398)` | `true` / `false` | Welded FBX `isl[1]` (screen island) | **High** — verify Z offset matches rear bulge of screen | Rear panel taper approximated by uniform `3.98 cm` depth. |
| **`Monitor`** | `Colliders/Col_StandBase` | Flat desktop stand base | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.0124, 0.0000)` | `(0.2666, 0.0248, 0.1569)` | `true` / `false` | Welded FBX `isl[0]` (`Y ≤ 0.03 m`) | **High** — verify flush desk contact (`Y = 0`) | Oval/rounded foot corners approximated by flat rectangle. |
| **`Monitor`** | `Colliders/Col_StandNeck` | Rear vertical support column | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(0.0000, 0.1410, -0.0436)` | `(0.0471, 0.2323, 0.0591)` | `true` / `false` | Welded FBX `isl[0]` (`Y > 0.03 m`) | **High** — verify rear column alignment | Slightly angled neck approximated by upright box (`1.8 cm` benign joint overlap with `Col_Screen`). |
| **`LampArchitect`** | `Colliders/Col_Base` | Weighted circular base & bracket | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(+0.0111, 0.0468, 0.0000)` | `(0.2220, 0.0936, 0.2220)` | `true` / `false` | Welded FBX `isl[2,4]` + RH→LH `(-x,y,z)` | **Medium-High (verify X sign)** — verify in Prefab Mode | Square box encloses cylindrical base (`Ø 22.2 cm`) and top bracket (`Y = 0.0936`). |
| **`LampArchitect`** | `Colliders/Col_LowerArm` | Lower angled twin struts + elbow (OBB) | `(+0.1234, 0.2042, 0.0000)` / `(0, 0, 50)` / `(1, 1, 1)` | `(0.0000, 0.0000, 0.0000)` | `(0.3528, 0.0433, 0.0279)` | `true` / `false` | Welded FBX `isl[5,6,7]` + `+50°` Z-OBB fit | **Medium (verify Z rotation & X sign)** — inspect in Prefab Mode | Combines parallel twin rods + elbow into one thin OBB; benign static joint overlaps at ends. |
| **`LampArchitect`** | `Colliders/Col_UpperArm` | Upper angled twin struts (OBB) | `(+0.0848, 0.4001, 0.0000)` / `(0, 0, -33)` / `(1, 1, 1)` | `(0.0000, 0.0000, 0.0000)` | `(0.3303, 0.0409, 0.0279)` | `true` / `false` | Welded FBX `isl[8,9]` + `-33°` Z-OBB fit | **Medium (verify Z rotation & X sign)** — inspect in Prefab Mode | Z width padded by `+6 mm`/side (`0.0158 → 0.0279 m`, matching joint width) for reliable Task 5.6 raycasting. |
| **`LampArchitect`** | `Colliders/Col_Head` | Conical lamp shade, bulb & pivot | `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)` | `(-0.1354, 0.4693, 0.0000)` | `(0.2021, 0.1614, 0.1826)` | `true` / `false` | Welded FBX `isl[0,1,3]` + RH→LH `(-x,y,z)` | **Medium-High (verify X sign)** — verify shade side in Prefab Mode | Axis-aligned box approximates conical tilted shade & bulb. |

### 9.2. Single-Collider Prefabs (6 Prefabs → 7 Scene `BoxCollider`s Including Dual Speakers)

| Target Prefab | Collider Location | Purpose | Child Local Transform | `BoxCollider` Center `(X, Y, Z)` | `BoxCollider` Size `(X, Y, Z)` | Enabled / Is Trigger | Geometry Source | Confidence & Manual Inspection | Expected Approximation Limitations |
|---|---|---|---|---|---|---|---|---|---|
| **`DesktopPC`** *(Pilot #1)* | Prefab Root (`DesktopPC`) | ATX tower solid boundary & raycast target | N/A (on root) | `(0.0000, 0.2405, 0.0000)` | `(0.2485, 0.4810, 0.4635)` | `true` / `false` | FBX vertices + B2.2 Unity Audit | **High** — verify tight shell wrap in Stage B Pilot | Includes `1.2 cm` bottom feet and `0.3 cm` top pins inside main cuboid. |
| **`SpeakerDesktop`** *(×2: `SpeakerLeft`, `SpeakerRight`)* | Prefab Root (`SpeakerDesktop`) | Bookshelf speaker boundary & raycast target | N/A (on root) | `(0.0000, 0.1104, 0.0000)` | `(0.1446, 0.2208, 0.1210)` | `true` / `false` | FBX vertices + B2.2 Unity Audit | **High** — verify propagation to both `SpeakerLeft` & `SpeakerRight` | Includes `3.6 mm` rear binding posts inside overall cuboid. |
| **`Keyboard`** | Prefab Root (`Keyboard`) | Desktop keyboard raycast & collision volume | N/A (on root) | `(0.0000, 0.0195, 0.0000)` | `(0.4000, 0.0390, 0.1820)` | `true` / `false` | FBX vertices + B2.2 Unity Audit | **High** — verify top keycap envelope in Prefab Mode | Flat box wraps slightly sloped wedge and individual 3D keycaps. |
| **`WirelessMouse`** | Prefab Root (`WirelessMouse`) | Mouse raycast & collision volume | N/A (on root) | `(0.0000, 0.0170, 0.0000)` | `(0.0631, 0.0340, 0.1160)` | `true` / `false` | FBX vertices + B2.2 Unity Audit | **High** — verify tight fit in Prefab Mode | Box corners extend slightly beyond rounded palm arch (`~1–2 cm` tiny volume). |
| **`Mug`** | Prefab Root (`Mug`) | Mug raycast & collision volume | N/A (on root) | `(0.0000, 0.0427, 0.0000)` | `(0.0874, 0.0854, 0.1163)` | `true` / `false` | FBX vertices + B2.2 Unity Audit | **High** — verify cup + `-Z` handle inclusion | Encloses circular cup and hollow interior + side space beside handle. |
| **`DeskMat`** | Prefab Root (`DeskMat`) | Flat desk mat raycast volume (`3 mm` thick) | N/A (on root) | `(0.0000, 0.0015, 0.0000)` | `(1.0000, 0.0030, 0.3704)` | `true` / `false` | FBX vertices + B2.2 Unity Audit | **High** — verify zero overlap with `DeskBig` (`Y=0.750`) & peripherals (`Y=0.753`) | Thin `3 mm` box (`< 10 mm` defaultContactOffset); suitable for static raycast targeting from above, not intended for dynamic resting Rigidbodies. |

---

## 10. Spatial Clearance Analysis

> **Methodology Distinction:** All figures below are **static mathematical 3D OBB/AABB estimates** computed from the serialized `Module3Scene.unity` Transforms and Section 9 collider specifications using exact Separating Axis Theorem (SAT) projection. They are **not** PhysX runtime contact observations (which remain pending Stage C Play Mode testing).

### 10.1. Room Containment, Corridors & Player Navigability

Player `CharacterController` envelope: `Radius = 0.30 m`, `Skin Width = 0.03 m` → **effective horizontal clearance radius `0.33 m` (`0.66 m` diameter)**, `Height = 1.80 m`.

| Spatial Measurement | Estimated Geometry Value | Player Capsule Margin (`Ø 0.66 m`) | Assessment |
|---|---|---|---|
| **All 25 Furniture Colliders Inside `6 × 6 × 3 m` Room** | `25/25` strictly inside `X, Z ∈ [-3, +3]`, `Y ∈ [0, 3]` (`0` protrusions) | N/A | **PASS (Safe)** |
| **DeskBig Tabletop → `NorthWall` (`Z = +3.000 m`)** | `0.0441 m` (`4.41 cm`; back legs: `0.1357 m`) | `-0.616 m` | **Intentionally non-traversable** (tight rear wall placement; prevents getting trapped behind desk). |
| **DeskBig Front (`Z = 1.9041`) → `OfficeChair` Base Front (`Z = 1.7648`)** | `0.1393 m` (`13.93 cm`; to seat front: `0.1465 m`) | `-0.521 m` | **Intentionally non-traversable** (realistic seated workstation spacing; furniture NOT repositioned). |
| **West Corridor (`WestWall X = -3.000` → `DeskBig X = -1.2381`)** | `1.7619 m` | `+1.102 m` spare (`2.67×` Player Ø) | **Easily navigable**. |
| **East Corridor (`DeskBig X = +1.2381` → `EastWall X = +3.000`)** | `1.7619 m` | `+1.102 m` spare (`2.67×` Player Ø) | **Easily navigable**. |
| **Chair Flanking Corridors (`WestWall`/`EastWall` → `OfficeChair` Armrests `X = ±0.3314`)** | `2.6686 m` each side | `+2.009 m` spare (`4.04×` Player Ø) | **Easily navigable**. |
| **South Open Floor (`SouthWall Z = -3.000` → `OfficeChair` Backrest `Z = 1.0240`)** | `4.0240 m` depth × `6.00 m` width | `+3.364 m` spare | **Spacious primary navigation zone**. |
| **Under-Desk Empty Space (`DeskBig`)** | `2.1298 m` wide (`X ∈ [-1.0532, +1.0766]`) × `0.6966 m` high × `0.7276 m` deep | Height `0.697 m < 1.80 m` Player height | **Preserved empty volume** (blocks upright `Player` at tabletop, remains open for sightlines & raycasts). |
| **Player Spawn Clearance (`(0, 0.02/0.03, -1.5)`)** | `1.500 m` center to `SouthWall`, `3.000 m` to side walls, `2.524 m` to `OfficeChair` backrest | Outer-skin clearances: `1.170 m` (South), `2.670 m` (West/East), `2.194 m` (Chair) | **Completely clear spawn**. |

### 10.2. Desktop Support Levels, Adjacent Separations & Overlap Audit

- **Tabletop & DeskMat Support Levels:**
  - `DeskBig.Col_Tabletop` top face sits at exact world **`Y = 0.7500 m`**.
  - Seven props resting directly on `DeskBig` (`Monitor`, `DesktopPC`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`, `Mug`, `DeskMat`) have collider bottom planes at exact **`Y = 0.7500 m`** (flush contact, `0` penetration).
  - `DeskMat` spans `Y ∈ [0.7500, 0.7530 m]` (`3 mm` thickness); `Keyboard` and `WirelessMouse` start at exact **`Y = 0.7530 m`** (flush contact on `DeskMat`, `0.30 cm` clear above `DeskBig`).
- **Cross-Instance 3D OBB SAT Overlap Audit (All 25 Furniture Colliders):**
  - **Strict cross-instance overlaps (`> 0.2 mm`):** **`0`** across all cross-instance pairs!
  - **Closest Horizontal Desktop Separations:**
    - `Monitor.Col_Screen` ↔ `SpeakerLeft` / `SpeakerRight`: **`6.77 cm`** (`0.0677 m`).
    - `LampArchitect.Col_Head` ↔ `SpeakerLeft`: **`16.78 cm`** (`0.1678 m`).
    - `Keyboard` ↔ `WirelessMouse`: **`19.85 cm`** (`0.1985 m`).
    - `Monitor.Col_StandBase` ↔ `DeskMat`: **`23.63 cm`** (`0.2363 m`).
    - `LampArchitect` left outer edge (`X = -1.1634`) ↔ `DeskBig` left edge (`X = -1.2381`): **`7.47 cm`** inset margin.
- **Intra-Instance Joint Overlaps (Benign Static Colliders):**
  - `DeskBig`: `0` internal overlaps (legs trimmed flush at `Y = 0.6966 m`).
  - `OfficeChair`: `Col_Seat` ↔ `Col_Backrest` (`63.5 mm` at lumbar joint).
  - `Monitor`: `Col_Screen` ↔ `Col_StandNeck` (`18.4 mm` at VESA mount).
  - `LampArchitect`: `Base ↔ LowerArm` (`38.3 mm`), `LowerArm ↔ UpperArm` (`27.9 mm`), `UpperArm ↔ Head` (`30.5 mm`) at mechanical pivot hinges.
  - *Note:* Because these belong to static colliders without `Rigidbody` components, internal joint overlaps produce zero physics forces and prevent raycast misses through joints.

---

## 11. Prefab Hierarchy & Future Raycast Considerations (Task 5.6)

### 11.1. Recommended Prefab Variant Hierarchy Convention

All colliders are authored on the **reusable connected FBX Prefab Variants** under `Assets/Prefabs/Furniture/`, never unpacked and never edited directly as scene-only overrides:

```text
# Pattern A: Simple Single-Collider Prefabs
# (DesktopPC, SpeakerDesktop, Keyboard, WirelessMouse, Mug, DeskMat)
DesktopPC (Prefab Variant Root — linked to DesktopPC.fbx)
├── MeshFilter (from FBX)
├── MeshRenderer (curated URP material overrides preserved)
└── BoxCollider (added component on root; Enabled=true, IsTrigger=false)

# Pattern B: Multi-Collider Prefabs
# (DeskBig, OfficeChair, Monitor, LampArchitect)
DeskBig (Prefab Variant Root — linked to DeskBig.fbx)
├── MeshFilter (from FBX)
├── MeshRenderer (curated URP material overrides preserved)
└── Colliders (Empty GameObject | Local Pos (0,0,0), Rot (0,0,0), Scale (1,1,1))
    ├── Col_Tabletop        (BoxCollider)
    ├── Col_Leg_FrontLeft   (BoxCollider)
    ├── Col_Leg_FrontRight  (BoxCollider)
    ├── Col_Leg_BackLeft    (BoxCollider)
    └── Col_Leg_BackRight   (BoxCollider)
```

### 11.2. Preservation Guarantees

Editing the `.prefab` asset in **Prefab Mode** (rather than unpacking or editing FBX import settings) preserves:
1. **FBX Prefab Variant Connections & GUIDs:** `m_SourcePrefab` continues pointing to `Assets/Models/OfficePack/*.fbx`; `.prefab.meta` GUIDs remain unchanged, so all 11 `PrefabInstance` links in `Module3Scene.unity` update automatically.
2. **Material Overrides:** Both prefab-level `OfficePack` material overrides and `Module3Scene.unity`'s scene-instance override (`DeskMat` → `M_Room_DeskMat`) remain completely intact.
3. **Instance-Level Transforms & Dual Speaker Independence:** All 11 serialized scene positions/rotations remain untouched; editing `SpeakerDesktop.prefab` propagates its `BoxCollider` to both `SpeakerLeft` and `SpeakerRight` while preserving their independent GameObject names, transforms, and future selectability.

### 11.3. Forward Compatibility with `Physics.Raycast()` (Task 5.6)

Per Unity `6000.6` `RaycastHit.transform` documentation:
- When **no `Rigidbody`** is attached to the furniture root, hitting `DeskBig/Colliders/Col_Leg_FrontLeft` returns `hit.collider = Col_Leg_FrontLeft`'s `BoxCollider` and `hit.transform = Col_Leg_FrontLeft`'s `Transform` (NOT `DeskBig`!).
- Our consistent `PrefabRoot → [Colliders → Col_*]` hierarchy makes resolving any hit back to the movable furniture root deterministic in Task 5.6:
  - **Preferred Task 5.6 pattern:** Attach a lightweight interaction component (e.g., `InteractableObject`) to each furniture root (or prefab root) in Task 5.6, and call `hit.collider.GetComponentInParent<InteractableObject>()`. Because `GetComponentInParent<T>()` checks the hit GameObject first and then walks upward (`Col_Leg_FrontLeft` → `Colliders` → `DeskBig`), it resolves **both Pattern A (root collider) and Pattern B (child colliders)** identically in one line of code!
  - **Fallback hierarchy invariant:** Walking upward until `current.parent == furnitureRoot` also always identifies the exact furniture instance root (`DeskBig`, `SpeakerLeft`, `SpeakerRight`, etc.).
- **No Premature Implementation:** No `Rigidbody`, interaction scripts, custom physics layers, or raycast code are added in Task 5.5.

---

## 12. Stage B Manual Pilot Procedures & Serialized Audit Results

> **Stage B Status:** **COMPLETED & AUDITED (`2026-12-22`)** — Student manually configured `DesktopPC.prefab` and `DeskBig.prefab` in Unity Prefab Mode and visually inspected both; independent agent YAML audit confirmed zero discrepancies. Both pilot prefabs are preserved untouched by Stage C.

### 12.0. Stage B Manual Implementation Audit (Agent-Verified YAML, `2026-12-22`)

Inspected directly from `unity-projects/module3-game/Assets/Prefabs/Furniture/DesktopPC.prefab`, `DeskBig.prefab`, and `git diff --stat`:

- **Git Scope Isolation:** Only `DesktopPC.prefab` (`+31/-1` lines) and `DeskBig.prefab` (`+311/-1` lines) changed inside `unity-projects/module3-game/`. `Module3Scene.unity`, all 8 remaining furniture prefabs, FBX files, materials, `PlayerMovement.cs`, `MouseLook.cs`, and `ProjectSettings` remained completely untouched.
- **`DesktopPC.prefab` (1 Root `BoxCollider`):**
  - Connected FBX Prefab Variant link preserved (`m_SourcePrefab` → `DesktopPC.fbx`, `guid: 1e70adf64224525468b53cd38a8e510b`); all 3 curated URP material overrides (`M_Office_BlackMatte`, `M_Office_PCGlass`, `M_Office_WhiteMatte`) preserved; `m_RemovedComponents: []`, `m_AddedGameObjects: []`.
  - Exactly **1** `BoxCollider` (`&8157900990246856485`) on root `DesktopPC`: `m_Enabled: 1`, `m_IsTrigger: 0`, `m_ProvidesContacts: 0`, `m_Material: None`.
  - Serialized bounds: `m_Center: (0, 0.24049999, 0)`, `m_Size: (0.2484461, 0.48099998, 0.46349615)` — Unity's exact auto-fitted mesh bounds, agreeing with the Stage A 4-decimal specification `(0, 0.2405, 0)` / `(0.2485, 0.4810, 0.4635)` within `0.054 mm` (`0.000054 m`). Preserved untouched.
- **`DeskBig.prefab` (5 Child `BoxCollider`s under `Colliders`):**
  - Connected FBX Prefab Variant link preserved (`m_SourcePrefab` → `DeskBig.fbx`, `guid: da8a026327cd0014c887a8a05d24b509`); all 3 curated URP material overrides (`M_Office_BlackMatte`, `M_Office_WhiteMatte`, `M_Office_Rubber`) preserved; `m_AddedComponents: []` on root (zero duplicate or root colliders).
  - Exactly **1** added child container `Colliders` (`Pos (0,0,0)`, `Rot (0,0,0,1)`, `Scale (1,1,1)`), containing exactly **5** child GameObjects (all active, identity local Transform, `m_Enabled: 1`, `m_IsTrigger: 0`, `m_ProvidesContacts: 0`, `m_Material: None`, zero extra components):
    - `Col_Tabletop`: `Center (0, 0.7233, 0)`, `Size (2.4761, 0.0534, 1.0518)` — Exact Match.
    - `Col_Leg_FrontLeft`: `Center (-1.0918, 0.3483, -0.3985)`, `Size (0.0772, 0.6966, 0.0701)` — Exact Match.
    - `Col_Leg_FrontRight`: `Center (1.1152, 0.3483, -0.3985)`, `Size (0.0772, 0.6966, 0.0701)` — Exact Match.
    - `Col_Leg_BackLeft`: `Center (-1.0918, 0.3483, 0.3992)`, `Size (0.0772, 0.6966, 0.0701)` — Exact Match.
    - `Col_Leg_BackRight`: `Center (1.1152, 0.3483, 0.3992)`, `Size (0.0772, 0.6966, 0.0701)` — Exact Match.
- **Empirical Coordinate Mapping Confirmation:** Passing student Prefab Mode visual inspection on `DeskBig.prefab` (including the asymmetric `-1.0918` vs. `+1.1152` X leg centers) confirms Unity `6000.6.3f1`'s RH-FBX → LH-Unity `(-x, +y, +z)` import mapping for the `OfficePack` FBX models.
- **Discrepancies Found:** **None (`0`).**

### 12.1. Pilot 1 — `DesktopPC.prefab` (Single Root `BoxCollider`)

1. Open `unity-projects/module3-game/` in Unity Editor `6000.6.3f1` and confirm `Assets/Scenes/Module3Scene.unity` is loaded.
2. In the **Project** window, navigate to `Assets/Prefabs/Furniture/` and double-click **`DesktopPC.prefab`** to enter **Prefab Mode** (the Hierarchy will show a blue prefab icon next to `DesktopPC` and a breadcrumb bar `Scenes > DesktopPC` at the top of Scene View).
3. Select the root **`DesktopPC`** GameObject in the **Hierarchy** window.
4. Confirm in **Inspector** that `Transform` is `Position (0, 0, 0)`, `Rotation (0, 0, 0)`, `Scale (1, 1, 1)` and `MeshRenderer` retains its 3 curated materials (`M_Office_BlackMatte`, `M_Office_PCGlass`, `M_Office_WhiteMatte`).
5. Click **Add Component** → type **`Box Collider`** → click **Box Collider**.
   - *Note:* Unity automatically computes an initial fit from the root `MeshFilter`! Compare Unity's auto-filled values with our measured specification below.
6. Set the **Box Collider** Inspector properties to:
   - **Enabled:** Checked (`true`)
   - **Is Trigger:** Unchecked (`false`)
   - **Provides Contacts:** Unchecked (`false`)
   - **Material:** `None (Physics Material)`
   - **Center:** `X = 0`, `Y = 0.2405`, `Z = 0`
   - **Size:** `X = 0.2485`, `Y = 0.481`, `Z = 0.4635`
7. Click the **Edit Collider** button in the `Box Collider` Inspector header. Orbit around `DesktopPC` in **Scene View** (ensure **Gizmos** is enabled in the top-right Scene View toolbar) and verify the green wireframe box wraps the PC tower tightly from the bottom feet (`Y = 0`) to the top studs (`Y = 0.481`) with zero floating gaps or protruding faces. Click **Edit Collider** again to exit edit mode.
8. Save the prefab (`Ctrl+S` or click **Save** in the Scene View top bar if Auto Save is off), then click the **`<` (Back)** arrow at the top-left of the Hierarchy to exit Prefab Mode back to `Module3Scene`.
9. **Verify Propagation:** In `Module3Scene` Hierarchy, select `FurnitureRoot → DesktopPC`. Confirm in Inspector that the new **Box Collider** appeared automatically on the scene instance (regular font—not bold override—confirming prefab inheritance), while `Position (0.91, 0.75, 2.48)` and `Rotation (0, 180, 0)` stayed unchanged.

### 12.2. Pilot 2 — `DeskBig.prefab` (Multi-Box Child Colliders)

1. In the **Project** window (`Assets/Prefabs/Furniture/`), double-click **`DeskBig.prefab`** to open **Prefab Mode**.
2. Confirm the root **`DeskBig`** GameObject has `Position (0, 0, 0)`, `Rotation (0, 0, 0)`, `Scale (1, 1, 1)`, its 3 curated materials, and **zero** `BoxCollider` components directly on the root.
3. Create the identity collider container:
   - Right-click **`DeskBig`** in Hierarchy → **Create Empty** → rename to **`Colliders`**.
   - Verify `Colliders` Transform is `Position (0, 0, 0)`, `Rotation (0, 0, 0)`, `Scale (1, 1, 1)`.
4. Create **five** empty child GameObjects under **`Colliders`** (`Right-click Colliders → Create Empty`), each with `Position (0, 0, 0)`, `Rotation (0, 0, 0)`, `Scale (1, 1, 1)`, and add one **Box Collider** (`Enabled = true`, `Is Trigger = false`) to each with these exact Inspector values:

| Child Name under `DeskBig/Colliders` | `BoxCollider` Center `(X, Y, Z)` | `BoxCollider` Size `(X, Y, Z)` | Visual Part to Confirm |
|---|---:|---:|---|
| **`Col_Tabletop`** | `(0, 0.7233, 0)` | `(2.4761, 0.0534, 1.0518)` | Full black tabletop slab (`Y = 0.6966` to `0.7500`) |
| **`Col_Leg_FrontLeft`** | `(-1.0918, 0.3483, -0.3985)` | `(0.0772, 0.6966, 0.0701)` | Front-left leg (`-X, -Z`) flush under tabletop |
| **`Col_Leg_FrontRight`** | `(1.1152, 0.3483, -0.3985)` | `(0.0772, 0.6966, 0.0701)` | Front-right leg (`+X, -Z`) flush under tabletop |
| **`Col_Leg_BackLeft`** | `(-1.0918, 0.3483, 0.3992)` | `(0.0772, 0.6966, 0.0701)` | Back-left leg (`-X, +Z`) flush under tabletop |
| **`Col_Leg_BackRight`** | `(1.1152, 0.3483, 0.3992)` | `(0.0772, 0.6966, 0.0701)` | Back-right leg (`+X, +Z`) flush under tabletop |

5. **Inspect Alignment in Scene View:**
   - Select **`Colliders`** (or multi-select all 5 `Col_*` children) so all 5 green `BoxCollider` gizmos appear simultaneously.
   - Orbit underneath the desk: confirm the central space between the four legs and beneath the tabletop is completely open (no solid block filling the legroom).
   - **Critical X-Asymmetry Check:** Inspect all four legs closely from top-down and front orthographic Scene View (`Shift`-click the Scene Gizmo axes). Confirm each leg's green wireframe wraps its white/rubber cylindrical leg cleanly! *(If left/right leg boxes ever appear shifted by `~2.3 cm` due to any unexpected importer sign behavior, note the exact visual offset before adjusting and report it during review.)*
   - Select `Col_Tabletop`, click **Edit Collider**, and confirm the top face lies flush with the black desktop surface (`Y = 0.7500`).
6. **Save Safely & Verify Propagation:**
   - Press `Ctrl+S` to save `DeskBig.prefab` (confirm the blue Prefab Variant link to `DeskBig.fbx` remains intact in Hierarchy; **never** right-click → *Prefab → Unpack*).
   - Click **`<`** to return to `Module3Scene`.
   - Expand `FurnitureRoot → DeskBig` in the Scene Hierarchy and verify `Colliders` and its 5 `Col_*` children propagated automatically while `DeskBig` kept `Position (0, 0, 2.43)`, `Rotation (0, 0, 0)`, `Scale (1, 1, 1)`.
   - Press `Ctrl+S` in `Module3Scene` only if Unity marks the scene dirty (usually prefab-only edits do not dirty the scene unless an override changed).

### 12.3. How to Safely Revert Mistakes in Prefab Mode

- **Before Saving:** Press `Ctrl+Z` (Undo) step-by-step, or click **`<`** to exit Prefab Mode and choose **Discard Changes** in the prompt.
- **After Saving an Accidental Change on a Scene Instance:** Select the scene instance (`FurnitureRoot → DeskBig`), click the **Overrides** dropdown in the Inspector top-right, and choose **Revert All** (be careful on `DeskMat` later—do NOT revert `DeskMat`'s intentional `M_Room_DeskMat` material override!).
- **After Saving a Broken Prefab Asset:** Because Git tracks `Assets/Prefabs/Furniture/*.prefab`, any unwanted prefab edit can be reviewed via `git diff` or restored cleanly after consulting with the student/agent.

### 12.4. Stage C Automated Editor Utility (`Assets/Editor/Module3FurnitureColliderSetup.cs`)

Following completion and audit of the Stage B manual pilot, an Editor-only utility script ([Module3FurnitureColliderSetup.cs](../../../unity-projects/module3-game/Assets/Editor/Module3FurnitureColliderSetup.cs), namespace `Prethesis.Module3.Editor`) was authored to configure the remaining **8 furniture prefabs** (`18` unique `BoxCollider`s; `19` scene colliders due to the duplicated `SpeakerDesktop` instance) and provide deterministic read-only verification commands without modifying `DesktopPC.prefab`, `DeskBig.prefab`, or `Module3Scene.unity`.

#### Key Safety & Design Guarantees

1. **Editor-Only Boundary:** Resides under `Assets/Editor/` so Unity excludes it from runtime and WebGL player builds.
2. **Pilot Preservation:** `DesktopPC.prefab` and `DeskBig.prefab` are flagged `isManualPilot: true`, audited in read-only mode by Commands 1 and 3, and explicitly skipped by Command 2.
3. **Isolated Prefab Variant Editing with Pre-Save Gate & Exception Safety:** Uses official Unity `6000.6` `PrefabUtility.LoadPrefabContents()` → apply colliders → **pre-save validation inside the isolated prefab contents** (hierarchy, active states, `BoxCollider` parameters, material snapshot preservation, and aggregate `Mesh.bounds` envelope) → `PrefabUtility.SaveAsPrefabAsset()` → `PrefabUtility.UnloadPrefabContents()` inside `try / catch (Exception) / finally`. If pre-save validation fails or an exception occurs, the prefab is unloaded **without saving** and the exact error is reported. Global `AssetDatabase.SaveAssets()` is intentionally omitted so only targeted `.prefab` assets are written to disk, keeping `Module3Scene.unity`, `.prefab.meta` GUIDs, FBX `m_SourcePrefab` connections, and existing URP material overrides intact.
4. **Idempotent, Active-State & Override-Aware Verification:**
   - Re-running Command 2 detects already-valid prefabs via `ValidatePrefabAsset()` and skips them (`[ALREADY VALID]`) without rewriting assets or creating duplicate colliders.
   - If any target prefab contains unexpected existing colliders, Rigidbodies, MonoBehaviours, or child GameObjects that do not match the Stage A specification, Command 2 logs `[SKIPPED - UNEXPECTED STATE]` and refuses to overwrite silently.
   - Verification explicitly flags inactive prefab roots, inactive `Colliders` containers, inactive scene containers/instances/architectural slabs, and a missing `Assets/Materials/Room/M_Room_DeskMat.mat` override asset.
5. **Aggregate Unity `Mesh.bounds` Envelope Cross-Check (and Scope Boundary):** Validates every prefab's root-local `BoxCollider` union bounds (transforming rotated OBB corners for `OfficeChair.Col_Backrest`, `LampArchitect.Col_LowerArm`, and `LampArchitect.Col_UpperArm`) against Unity's imported `MeshFilter.sharedMesh.bounds` (`isReadable = false` safe) to catch gross sign flips, axis swaps, or detached colliders. **Important Limitation:** Aggregate `Mesh.bounds` envelope validation evaluates only the combined outer AABB and **cannot independently prove exact alignment of every individual sub-collider** (such as internal leg offsets, stem/seat junctions, or rotated arm angles); manual Prefab Mode/Scene View visual inspection and Play Mode runtime testing remain mandatory.
6. **Strict Scope Discipline:** Adds only enabled, non-trigger static primitive `BoxCollider`s (`providesContacts = false`, `sharedMaterial = null`); never adds `Rigidbody`, `MeshCollider`, `SphereCollider`, `CapsuleCollider`, custom physics layers, or runtime scripts.

#### Unity Editor Menu Commands & Execution Order

Run inside **Unity Editor `6000.6.3f1`** with `Assets/Scenes/Module3Scene.unity` open (do **not** modify or save unrelated assets):

1. Wait for automatic C# compilation to complete (Unity generates `Assets/Editor/Module3FurnitureColliderSetup.cs.meta`) and confirm **0 errors** and **0 warnings** in **Console**.
2. **`Tools → Module 3 → Task 5.5 → 1. Audit Pilot Prefabs (DesktopPC & DeskBig)`**
   - *Expected Console Result:* `Passed=2/2 | Failed=0 | Pilot BoxColliders=6/6` (`DesktopPC`: `1/1`, `DeskBig`: `5/5`, EnvelopeDelta within tolerance, zero modifications).
3. **`Tools → Module 3 → Task 5.5 → 2. Configure Remaining 8 Furniture Prefabs`**
   - *Expected Console Result (First Run):* `Configured=8 | AlreadyValid=0 | SkippedUnexpected=0 | Failed=0` (`OfficeChair`: `6/6`, `Monitor`: `3/3`, `LampArchitect`: `4/4`, `DeskMat`: `1/1`, `Keyboard`: `1/1`, `WirelessMouse`: `1/1`, `Mug`: `1/1`, `SpeakerDesktop`: `1/1`), with `DesktopPC` and `DeskBig` logged as `[PRESERVED PILOT]`.
   - *Optional Idempotency Check (Second Run):* Re-running the same command logs `Configured=0 | AlreadyValid=8 | SkippedUnexpected=0 | Failed=0` with zero duplicate colliders.
4. **`Tools → Module 3 → Task 5.5 → 3. Verify All Furniture Prefabs & Scene Colliders`**
   - *Expected Console Result:*
     - **Part A (Unique Prefab Assets):** `PrefabsPassed=10/10 | UniquePrefabBoxColliders=24/24`.
     - **Part B (`Module3Scene.unity`):** `FurnitureInstances=11/11 | FurnitureBoxColliders=25/25 | ArchitecturalBoxColliders=6/6 | TotalSceneBoxColliders=31/31 (excluding 1 CharacterController) | Rigidbodies=0` (including confirmation that `SpeakerLeft` and `SpeakerRight` both link to `SpeakerDesktop.prefab` and `DeskMat` retains its `M_Room_DeskMat` scene-instance override).
     - **Overall:** `PASS (PrefabFailures=0, SceneIssues=0)`.

#### Agent-Executed Static Verification (Pre-Unity Compilation)

- Verified against Unity `6000.6.3f1` local ScriptReference that `Collider.providesContacts`, `Collider.sharedMaterial`, `Collider.isTrigger`, `BoxCollider.center`, `BoxCollider.size`, `PrefabUtility.LoadPrefabContents`, `PrefabUtility.SaveAsPrefabAsset`, `PrefabUtility.UnloadPrefabContents`, `PrefabUtility.GetCorrespondingObjectFromSource`, and `SceneManager.GetSceneByPath` all exist with exact signatures.
- Verified balanced syntax (`330` `{`/`}`, `581` `(`/`)`), exact `24` `BoxColliderSpec` definitions (`6` Root + `18` Child), `3` `[MenuItem]` commands, zero `AddComponent<Rigidbody>` / `AddComponent<MeshCollider>` / `SaveScene` / `UnpackPrefab` calls.
- **Attribution Boundary:** The AI agent did **not** run Unity Editor. C# compilation inside Unity `6000.6.3f1`, execution of the 3 menu commands, manual visual inspection of the 8 newly configured prefabs (especially rotated OBBs on `OfficeChair` and `LampArchitect`), and Play Mode collision/StepOffset testing remain **pending student execution**.

---

## 13. Stage D — Verification Results, Camera Clipping Diagnosis, Repository Audit & Acceptance Gate (`2026-12-22`)

> **Verification Attribution Policy (`AGENTS.md` §4.4 & §6.5):** Student-observed Unity Editor results are strictly separated from independent agent-verified YAML/repository audits, and **collision blocking behavior** is strictly distinguished from **camera frustum rendering behavior**. Unreported manual inspection or movement scenarios are **not** marked passed.

### 13.1. Student-Observed Unity Editor Verification Results (`6000.6.3f1`)

*(Executed and observed by the student in Unity Editor `6000.6.3f1`; not independently run by the AI agent.)*

1. **Automated Menu Execution & Idempotency:**
   - **Command 1 (`1. Audit Pilot Prefabs`):** `Passed=2/2`, `Failed=0`, `Pilot BoxColliders=6/6`.
   - **Command 2 (`2. Configure Remaining 8 Furniture Prefabs` — First Run):** `Configured=8`, `AlreadyValid=0`, `SkippedUnexpected=0`, `Failed=0`.
   - **Command 2 (`2. Configure Remaining 8 Furniture Prefabs` — Second Run / Idempotency Test):** `Configured=0`, `AlreadyValid=8`, `SkippedUnexpected=0`, `Failed=0` (confirming zero duplicate colliders and repeatable idempotent execution).
   - **Command 3 (`3. Verify All Furniture Prefabs & Scene Colliders`):**
     - Unique furniture prefabs: **`10/10`**; unique prefab `BoxCollider`s: **`24/24`**.
     - Scene furniture instances: **`11/11`**; scene furniture `BoxCollider`s: **`25/25`** (including duplicated `SpeakerDesktop` on `SpeakerLeft` and `SpeakerRight`).
     - Architectural `BoxCollider`s: **`6/6`**.
     - Total scene `BoxCollider`s: **`31/31`** (excluding `1` `CharacterController`); `Rigidbodies = 0`; `PrefabFailures = 0`, `SceneIssues = 0`.
2. **Manual Visual Inspection & Play Mode Runtime Observations (`6000.6.3f1`):**
   - **Visual Collider Inspection (`TC-5.5-06`):** All furniture colliders (both Stage B manual pilots and the 8 Stage C automated prefabs, propagated to all 11 scene instances) were visually inspected in Unity Editor and aligned acceptably with their intended geometry.
   - **Room Boundaries & Near-Plane Fix (`TC-5.5-02`):** All four walls and room corners blocked Player movement properly with zero wall-clipping artifacts after reducing `Main Camera` `Near Clipping Plane` from `0.3 m` to `0.05 m`. Observed grounded `Player` vertical height remained stable at **`Y ≈ 0.02999987 m`**, and observed wall-contact horizontal position against `EastWall` (`X = 3.0 m`) was approximately **`X ≈ 2.696614 m`** (observed center-to-wall distance **`~0.303386 m`**).
   - **Furniture Collision & Corridors (`TC-5.5-03`, `TC-5.5-04`, `TC-5.5-05`):** `DeskBig` blocked movement cleanly while both side corridors (`1.76 m`) remained navigable; `OfficeChair` blocked movement from multiple directions with no unintended `StepOffset` climbing onto `Col_Base` or abnormal vertical motion; narrow gaps (`13.9 cm` desk–chair and `4.4 cm` desk–north wall) prevented traversal cleanly without abnormal jitter or snagging.
   - **Controls & Console Regression (`TC-5.5-08`):** WASD locomotion (`2 m/s`), MouseLook (`0.12`, clamped pitch `±80°`), click-to-lock / `Escape`-to-unlock cursor management, and Unity Console (`0` errors, `0` warnings) passed regression testing.

### 13.2. Runtime Rendering Issue Diagnosed & Resolved: Near Clipping Plane Wall Clipping

#### Symptom Observed (Rendering vs. Collision Distinction)
When walking up to a room wall in Play Mode, the `Player` stopped physically at the wall boundary (**collision worked properly**), yet part of the wall disappeared from the rendered Game View, exposing the exterior skybox behind it (**rendering artifact, not a collider failure**).

#### Technical Diagnosis (Observed Contact Distance & Perspective Frustum Geometry)
- **Analytical Estimate vs. Observed PhysX Contact Distance:** The `0.33 m` radius (`Radius 0.30 m + Skin Width 0.03 m`) used in Section 10 is a **conservative analytical clearance assumption**, not a guaranteed PhysX resting contact distance. Because Unity's `CharacterController` allows contact penetration up to `Skin Width` (`0.03 m`), the actual student-observed `Player` position pressed against the interior `EastWall` plane (`X = 3.0 m`) was approximately **`X ≈ 2.696614 m`**, yielding an observed camera-center-to-wall distance of approximately **`0.303386 m`** (only `~3.4 mm` beyond the `0.30 m` capsule radius).
- **Perspective Frustum Corner Distance:** Under the previous Unity template default `Near Clipping Plane = 0.30 m`, `Vertical FOV = 60°` ($\tan 30° \approx 0.5774$), and a standard `16:9` aspect ratio ($a = 1.7778$), the distance from the camera eye to a corner of the near clipping rectangle is:

$$d_{\text{near corner}} = n \sqrt{1 + \tan^2\!\left(\frac{\text{FOV}_v}{2}\right) + \left(a \tan\!\left(\frac{\text{FOV}_v}{2}\right)\right)^2} \approx 0.30 \times \sqrt{1 + 0.3333 + 1.0535} \approx 0.463\text{ m}$$

Even at a moderate horizontal grazing angle along a wall (`0°` pitch), the near plane's side edges reach `~0.43 m` from the camera eye—far exceeding the observed `~0.303386 m` center-to-wall distance (and even exceeding the conservative `0.33 m` analytical clearance). Consequently, the near clipping plane penetrated *behind* the wall's interior face, causing the GPU to clip wall triangles nearer than `0.30 m` and reveal the skybox even though the `BoxCollider` physically blocked the `Player`.

#### Corrective Configuration & Preserved Invariants
- **Change Applied (`Module3Scene.unity`, line 824):** Reduced `Main Camera` `Near Clipping Plane` from **`0.3 m`** to **`0.05 m`**.
  - At `n = 0.05 m`, the maximum near-plane corner distance shrinks to $0.05 \times 1.545 \approx 0.077\text{ m}$—staying well inside the observed `~0.303386 m` center-to-wall contact distance at any viewing angle.
  - **Depth-Precision Caveat:** Reducing `Near` from `0.3 m` to `0.05 m` while keeping `Far = 1000 m` raises the Far/Near ratio from `3,333:1` to `20,000:1`. While no depth-fighting artifacts were visually observed in desktop Unity Editor `6000.6.3f1` Play Mode, this ratio does **not** guarantee uniform depth-buffer precision across every rendering backend or GPU; quantitative depth-precision evaluation and WebGL browser rendering verification remain unmeasured (deferred to Tasks 5.7–5.9).
- **Preserved Unchanged:** `Far Clipping Plane = 1000 m`, `Vertical FOV = 60°`, `orthographic = 0`, `Player → Main Camera` hierarchy (`localPosition = (0, 1.6, 0)`), `CharacterController`, `PlayerMovement.cs`, and `MouseLook.cs`.
- **Observed Outcome (Student-Confirmed):** Re-testing all four walls and corners in Play Mode eliminated the wall-clipping artifact while preserving grounded height (`Y ≈ 0.02999987 m`) and zero Console errors/warnings.

### 13.3. Independent Agent Repository, YAML & Metadata Audit (`2026-12-22`)

Verified directly by the agent on disk and via Git CLI:

- **Unity `Assets/` `.meta` Integrity:** **`78/78`** non-`.meta` items have paired `.meta` files (**`0` missing `.meta`**, **`0` orphan `.meta`**, **`0` nested `.git`**). Confirmed Unity generated `Assets/Editor/Module3FurnitureColliderSetup.cs.meta` (`guid: d26c9688c3fdb564bb0dfd471d21650b`).
- **All 10 Furniture Prefabs (`Assets/Prefabs/Furniture/*.prefab`):**
  - Every prefab (`10/10`) retains its exact connected `m_SourcePrefab` FBX GUID and curated URP/Lit material overrides (`DeskBig`: 3, `DeskMat`: 1, `DesktopPC`: 3, `Keyboard`: 2, `LampArchitect`: 3, `Monitor`: 1, `Mug`: 1, `OfficeChair`: 3, `SpeakerDesktop`: 5, `WirelessMouse`: 2).
  - Exact **`24/24`** unique `BoxCollider`s serialized (`DeskBig: 5`, `DesktopPC: 1`, `OfficeChair: 6`, `Monitor: 3`, `LampArchitect: 4`, `DeskMat: 1`, `Keyboard: 1`, `WirelessMouse: 1`, `Mug: 1`, `SpeakerDesktop: 1`), all `m_Enabled: 1`, `m_IsTrigger: 0`, `m_ProvidesContacts: 0`, `m_Material: None`, `lScale: (1, 1, 1)`, and `0` disallowed components (`Rigidbody`, `MeshCollider`, `SphereCollider`, `CapsuleCollider`, `MonoBehaviour`).
  - Exact serialized OBB quaternions verified:
    - `OfficeChair/Colliders/Col_Backrest`: `quat(-0.069756, 0, 0, 0.997564)` → **`rotX = -8.00°`**.
    - `LampArchitect/Colliders/Col_LowerArm`: `quat(0, 0, 0.422618, 0.906308)` → **`rotZ = +50.00°`**.
    - `LampArchitect/Colliders/Col_UpperArm`: `quat(0, 0, -0.284015, 0.958820)` → **`rotZ = -33.00°`**.
- **Exact `Module3Scene.unity` Diff Audit (`+1/-1` line only):**
  - Line `824` (`Camera &961739752`): `near clip plane: 0.3` → `near clip plane: 0.05`.
  - Confirmed `far clip plane: 1000`, `field of view: 60`, `orthographic: 0`, `RoomRoot`, `Lighting`, `FurnitureRoot` (11 instances & `DeskMat`'s `M_Room_DeskMat` override), `Player`, `CharacterController`, `PlayerMovement`, and `MouseLook` have **0** other modifications.
- **Editor-Only Isolation & Hardened Script Check:**
  - `Assets/Editor/Module3FurnitureColliderSetup.cs` resides strictly under `Assets/Editor/` (excluded from runtime/WebGL builds), retains pre-save isolated validation, exception handling with guaranteed `UnloadPrefabContents`, zero global `AssetDatabase.SaveAssets()`, active-state checks, and missing `M_Room_DeskMat.mat` failure detection.
  - Zero changes to `PlayerMovement.cs`, `MouseLook.cs`, FBX files, materials, `ProjectSettings`, `SampleScene.unity`, Modules 1/2/4, Web Portal files, or CI workflows.

### 13.4. Final Task 5.5 Verification & Acceptance Checklist (9/9 PASS)

| Test ID | Target Scope | Observed / Verified Evidence | Verification Attribution | Status |
|---|---|---|---|---|
| **TC-5.5-00** | Stage C Compilation, Setup, Idempotency & Full Menu Audit | Pilot `2/2` (`6/6`), Setup `Configured=8`, Idempotency `AlreadyValid=8`, Full Verify `10/10` prefabs (`24/24`), `11/11` scene (`25/25`), `6/6` arch, `31/31` total, `1` CC, `0` RB, `0` errors/warnings. | Student-observed Unity `6000.6.3f1` Console | **PASS** |
| **TC-5.5-01** | Prefab, Scene, Material & Metadata Integrity | `10/10` FBX links & materials intact, `24/24` unique `BoxCollider`s, OBB quaternions exact (`-8°`, `+50°`, `-33°`), `Module3Scene.unity` diff strictly `+1/-1` (`near clip plane: 0.05`), `78/78` `.meta` paired. | Agent-verified YAML, `.meta` & Git diff | **PASS** |
| **TC-5.5-02** | Room Architectural Boundaries & Wall Rendering | All four walls and corners block movement cleanly with zero wall-clipping after `0.3 m -> 0.05 m` near-plane fix; grounded `Y ≈ 0.02999987 m`, wall contact `X ≈ 2.696614 m` (`~0.303386 m` from `X = 3.0 m`). | Student-observed Play Mode; Agent-verified `Module3Scene.unity:824` | **PASS** |
| **TC-5.5-03** | `DeskBig` Blocking & `1.76 m` West/East Corridors | `DeskBig` blocks movement properly and both side corridors remain comfortably navigable. | Student-observed Play Mode | **PASS** |
| **TC-5.5-04** | `OfficeChair` Blocking & `StepOffset` (`0.20 m`) Non-Climbing | `OfficeChair` blocks movement from multiple directions without unintended climbing onto `Col_Base` or abnormal vertical movement. | Student-observed Play Mode | **PASS** |
| **TC-5.5-05** | Non-Traversable Narrow Gaps (`13.9 cm` & `4.4 cm`) | Narrow desk–chair and desk–north wall gaps prevent traversal cleanly without abnormal jitter or snagging. | Student-observed Play Mode | **PASS** |
| **TC-5.5-06** | Visual Alignment of All Furniture Colliders | All furniture colliders (Stage B pilots + 8 Stage C automated prefabs) visually inspected and confirmed aligned acceptably with intended geometry. | Student-observed Prefab Mode / Scene View | **PASS** |
| **TC-5.5-07** | Dual Speaker Propagation (`SpeakerLeft` & `SpeakerRight`) | Both `SpeakerLeft` and `SpeakerRight` inherit `SpeakerDesktop.prefab`'s fitted `BoxCollider` while keeping separate transforms and identities. | Student-observed Command 3; Agent-verified YAML | **PASS** |
| **TC-5.5-08** | Full WASD + MouseLook Controls & Console Regression | WASD locomotion, MouseLook (`0.12`), cursor lock/unlock, and Console (`0` errors, `0` warnings) passed regression testing. | Student-observed Play Mode & Console | **PASS** |

**Final Task 5.5 Gate Decision (`AGENTS.md` §6.5):** **COMPLETED (9/9 acceptance criteria PASS; marked `[x]` in `TASKS.md`).**

---

## 14. Known Limitations & Readiness Assessment for Task 5.6

### 14.1. Remaining Limitations

1. **Qualitative Manual Editor Verification Only (No Quantitative Telemetry):** Visual alignment and Play Mode collision/corridor/`StepOffset`/controls checks were verified qualitatively in desktop Unity Editor `6000.6.3f1`; they do not constitute automated collision-sweep telemetry or quantitative CPU/PhysX profiler benchmarks.
2. **Aggregate Envelope Verification Boundary:** `Module3FurnitureColliderSetup.cs`'s `Mesh.bounds` check validates only the combined outer root-local AABB against the imported mesh's AABB (complemented by the student's manual visual inspection in `TC-5.5-06`).
3. **Curved & Cylindrical Silhouette Approximations:** Cylindrical desk legs, 5-star chair base, curved chair headrest (`~1.1–1.8 cm` OBB corner overhang), conical lamp shade, rounded mouse, and cylindrical mug are approximated by primitive `BoxCollider`s.
4. **Thin `DeskMat` Collider (`3 mm`):** `Size Y = 0.003 m` is thinner than PhysX's `defaultContactOffset` (`0.01 m`); appropriate for static raycast selection from above (Task 5.6), not intended for dynamic Rigidbodies.
5. **Unmeasured Depth Precision & WebGL Browser Rendering/Performance:** Raising `Far / Near` to `20,000:1` (`1000 / 0.05`) resolved desktop Editor wall clipping with no observed visual artifacts, but quantitative depth-buffer precision across graphics APIs and actual WebGL browser rendering, physics performance, and iframe behavior remain unmeasured until **Tasks 5.7–5.9**.
6. **Narrow Ergonomic Gaps Intentionally Preserved:** The `13.9 cm` desk-to-chair gap and `4.4 cm` desk-to-north-wall gap remain intentionally narrower than the Player capsule diameter; furniture was not repositioned solely to make every gap walkable.

### 14.2. Readiness Assessment for Task 5.6 (`Physics.Raycast()` Object Interaction)

**Assessment: READY.**

- **Verified Collider & Hierarchy Foundation:** All 11 furniture instances under `FurnitureRoot` carry verified, visually inspected, enabled, non-trigger static `BoxCollider`s (`25` furniture colliders + `6` architectural = `31` total) following the deterministic `PrefabRoot` / `PrefabRoot/Colliders/Col_*` convention, allowing Task 5.6 raycasts (`Physics.Raycast()`) to resolve any child hit cleanly back to the movable furniture root via `hit.collider.GetComponentInParent<T>()`.
- **Clean Physics State:** `0` `Rigidbody` components, `0` premature interaction scripts, `0` custom physics layers, and preserved `m_AutoSyncTransforms = 0` (reminding Task 5.6 to call `Physics.SyncTransforms()` whenever moving a static furniture Transform and querying/validating collisions in the same frame).
- **Verified Camera & Locomotion:** Calibrated `0.12` MouseLook sensitivity, verified `0.05 m` near clip plane, and verified `CharacterController` wall/furniture blocking provide a clean, stable first-person inspection foundation for raycast-based selection, movement, rotation, and placement in **Task 5.6**.

---

## 15. Knowledge Check

### Conceptual Questions

1. Why is copying world-space `Renderer.bounds.center` and `Renderer.bounds.size` directly into a `BoxCollider`'s local `Center` and `Size` a bug?
2. Why does `LampArchitect` use rotated child GameObjects (`Col_LowerArm` at `Rot Z = +50°`, `Col_UpperArm` at `Rot Z = -33°`) instead of putting all four `BoxCollider` components directly on the `LampArchitect` root?
3. What is the technical difference in Unity between the **grouped static `BoxCollider`s** designed in Task 5.5 and a **`Rigidbody`-owned compound collider**?
4. Why does the `Player` (`CharacterController` with `Radius = 0.30 m`, `Skin Width = 0.03 m`) require more than `0.60 m` of corridor width to pass comfortably, and why must we check `Step Offset = 0.20 m` against low furniture colliders like `OfficeChair.Col_Base`?
5. When Task 5.6 runs `Physics.Raycast()` and hits `DeskBig/Colliders/Col_Leg_FrontLeft` (with no `Rigidbody` on `DeskBig`), what does `hit.transform` return, and how does our hierarchy design let Task 5.6 resolve the furniture root cleanly?

### Separate Answer Key

1. `BoxCollider.center` and `BoxCollider.size` are evaluated in the **GameObject's local space**, whereas `Renderer.bounds` is a **world-space AABB**. Copying world `center` shifts the collider far away whenever the object is not at `(0,0,0)`, and copying world `size` inflates the collider whenever the object is rotated or scaled.
2. A `BoxCollider` component has no rotation property of its own—it is always axis-aligned to its GameObject's local axes. Placing each angled lamp strut on its own rotated child GameObject creates an **Oriented Bounding Box (OBB)** that tightly hugs the diagonal bars (eliminating ~80% of wasted empty volume) and gives each collider a clear, individually inspectable name in the Hierarchy.
3. In Unity, a **compound collider** specifically requires a shared **`Rigidbody`** on the parent GameObject so all child colliders act as one simulated dynamic/kinematic rigid body. Because Task 5.5 furniture has **no `Rigidbody`**, its child `BoxCollider`s are **grouped static colliders** registered individually in PhysX's static broadphase—avoiding unnecessary rigid-body simulation overhead while still blocking the `CharacterController` and answering raycasts.
4. `Skin Width` (`0.03 m`) adds a contact shell around the `0.30 m` capsule radius, making the effective horizontal diameter `2 × (0.30 + 0.03) = 0.66 m` (plus PhysX contact offset tolerances). `Step Offset` (`0.20 m`) allows the `CharacterController` to climb automatically onto obstacles shorter than `0.20 m`; therefore, we must verify that low parts like `OfficeChair.Col_Base` (`0.077 m`) are shielded by taller colliders (`Col_Seat`, `Col_Armrest`, `Col_Backrest`) so the Player cannot unintentionally step up onto the chair base.
5. Without a `Rigidbody`, `RaycastHit.transform` returns the **hit child collider's `Transform`** (`Col_Leg_FrontLeft`), not the `DeskBig` root. Because every multi-collider prefab nests its `Col_*` children consistently under `PrefabRoot/Colliders/` (and single-collider prefabs put the `BoxCollider` on `PrefabRoot`), Task 5.6 can call `hit.collider.GetComponentInParent<InteractableComponent>()` (or walk up to the direct child of `FurnitureRoot`) to resolve any child hit reliably to the exact furniture instance root.

### Concepts to Review Before Stage B & Task 5.6

- Using **Prefab Mode** (`Edit Collider` handles, Scene View Gizmos, and **Overrides → Revert**) without breaking FBX Prefab Variant links.
- Unity **Physics Debugger** (`Window → Analysis → Physics Debugger`) for visualizing live runtime collision geometry.
- `Physics.Raycast()`, `RaycastHit`, `LayerMask`, and `Physics.SyncTransforms()` (given `m_AutoSyncTransforms: 0`) ahead of Task 5.6.

---

## 16. Official References

- **Unity `6000.6` Official Documentation (Verified Against Local Installation `6000.6.3f1`):**
  - *Box Collider Component Reference:* https://docs.unity3d.com/6000.6/Documentation/Manual/class-BoxCollider.html
  - *Introduction to Primitive Collider Shapes:* https://docs.unity3d.com/6000.6/Documentation/Manual/primitive-colliders-introduction.html
  - *Introduction to Mesh Colliders:* https://docs.unity3d.com/6000.6/Documentation/Manual/mesh-colliders-introduction.html
  - *Introduction to Compound Colliders:* https://docs.unity3d.com/6000.6/Documentation/Manual/compound-colliders-introduction.html
  - *Introduction to Collider Types (Static, Dynamic, Kinematic):* https://docs.unity3d.com/6000.6/Documentation/Manual/collider-types-introduction.html
  - *Interaction Between Collider Types:* https://docs.unity3d.com/6000.6/Documentation/Manual/collider-types-interaction.html
  - *Collider Types and Performance:* https://docs.unity3d.com/6000.6/Documentation/Manual/physics-optimization-cpu-collider-types.html
  - *Move Static Colliders to Prevent Performance Issues:* https://docs.unity3d.com/6000.6/Documentation/Manual/physics-optimization-cpu-static-colliders.html
  - *Character Controller Component Reference:* https://docs.unity3d.com/6000.6/Documentation/Manual/class-CharacterController.html
  - *Scripting API — `Bounds`, `Mesh.bounds`, `Renderer.bounds`, `Collider.bounds`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Bounds.html
  - *Scripting API — `Physics.Raycast` & `RaycastHit.transform`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.Raycast.html
- **Computer Graphics & Real-Time Collision Reference:**
  - Ericson, C. (2004). *Real-Time Collision Detection* (Chapter 4: Bounding Volumes — AABBs and OBBs). Morgan Kaufmann.
- **Project Internal References:**
  - [docs/specs/module3-spec.md](../../specs/module3-spec.md)
  - [docs/research/module3/task5.2-single-room-environment.md](./task5.2-single-room-environment.md)
  - [docs/research/module3/task5.3-wasd-character-movement.md](./task5.3-wasd-character-movement.md)
  - [docs/research/module3/task5.4-mouse-look-camera-controls.md](./task5.4-mouse-look-camera-controls.md)
  - [docs/research/module3/asset-attribution.md](./asset-attribution.md)
  - [Module3FurnitureColliderSetup.cs](../../../unity-projects/module3-game/Assets/Editor/Module3FurnitureColliderSetup.cs)
