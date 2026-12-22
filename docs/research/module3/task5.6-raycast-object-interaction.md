# Phase 5 – Task 5.6: Raycast-Based Object Interaction (Stages A, B, C.1, C.2, C.3 & D)

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.6 (**Stage A: Research & Technical Design — COMPLETED & ACCEPTED**; **Stage B: Object Selection, Hover Highlight & Crosshair Feedback — COMPLETED & ACCEPTED**; **Stage C.1: `Mug` Manipulation Pilot — COMPLETED & ACCEPTED (`14/14 PASS`)**; **Stage C.2: `Keyboard` & `WirelessMouse` Placement — COMPLETED & ACCEPTED (`10/10 PASS`)**; **Stage C.3: `SpeakerLeft`, `SpeakerRight` & `LampArchitect` Expansion — COMPLETED & ACCEPTED (`12/12 PASS`)**; **Stage D: Final Comprehensive Verification & Task Closure — COMPLETED & ACCEPTED (`13/13 PASS`)**)
- **Development Branch:** `feature/phase5-module3-webgame`
- **Accepted Baseline Commit:** `f23b4e2` (`feat(module3): configure and verify BoxCollider boundaries`)
- **Target Scene:** `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity` *(All 6 approved interactive objects & 2 placement surfaces wired, verified, and audited; Task 5.5 baseline preserved)*
- **Runtime Scripts (`Assets/Scripts/`):** `InteractableObject.cs`, `InteractionHUD.cs`, `PlayerInteraction.cs`, `PlacementSurface.cs`, `PlacementValidator.cs`
- **Engine Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, Built-in 3D Physics (PhysX), Universal Render Pipeline (URP `17.6.0`), Input System (`1.20.0`, New Input System only), uGUI (`2.6.0`), C#
- **Last Updated:** 2026-12-22
- **Status:** **Task 5.6 COMPLETED & ACCEPTED (`[x]` in `TASKS.md`)** — All stages (A, B, C.1, C.2, C.3, and D) and all **13/13** final acceptance criteria (`TC-5.6-01`–`TC-5.6-12`, including `TC-5.6-07a` & `TC-5.6-07b`) have passed across student-confirmed Unity `6000.6.3f1` Play Mode verification, verbatim `TC-5.6-07a` Console evidence (`Mug` & `SpeakerLeft` `PASS`; `LampArchitect` supplementary `INCONCLUSIVE`), and independent agent repository/architecture/metadata auditing (`86/86` paired `.meta` files, zero blocking discrepancies). **Ready to proceed to Task 5.7 (Unity Web Build Export).**

---

## 1. Research Objectives and Scope Boundaries

### 1.1. Stage A Objectives

Task 5.6 fulfills the Module 3 specification requirement ([docs/specs/module3-spec.md](../../specs/module3-spec.md)) for `Physics.Raycast()`-based interactive object **selection, movement, rotation, valid placement, and clear visual feedback** within the furnished `6 m × 6 m × 3 m` workspace room.

Specifically, **Stage A** aims to:

1. **Audit the Accepted Task 5.5 Baseline:** Verify Git state, `Module3Scene.unity`, `PlayerMovement.cs`, `MouseLook.cs`, all 10 furniture prefabs (`25` scene `BoxCollider`s), `DynamicsManager.asset`, `TagManager.asset`, `ProjectSettings.asset`, and installed packages directly from repository evidence.
2. **Establish Raycast & Spatial Placement Theory:** Document all 11 core graphics/physics concepts grounded in Unity `6000.6.3f1` official documentation—from 3D rays and camera projection spaces to occlusion, child-collider root resolution, placement-surface normals, rotated OBB overlap checks, static collider updates, `Physics.SyncTransforms()`, and state-machine/cursor-lock integration.
3. **Evaluate Gameplay & Interactive Object Scope:** Critically evaluate the preliminary control scheme (`E`, `R`, `Q`, crosshair, prompt) and all 11 furniture instances using exact scene measurements to recommend concrete defaults (`maxInteractionDistance`, `rotationStepDegrees`, placement tolerances) and an incremental object list.
4. **Design Deterministic Placement Validation:** Define a mathematically sound, non-penetrating placement pipeline tailored to `DeskBig` (`Y = 0.7500 m`), the `3 mm` `DeskMat` (`Y = 0.7530 m`), non-central pivots, rotated bounds, and multi-collider prefabs, and compare direct object manipulation vs. a separate visual placement preview.
5. **Specify Architecture & Staged Implementation Roadmap:** Propose clean, beginner-friendly C# responsibilities, scene/prefab wiring, input conflict analysis, state transitions, pseudocode, and explicit acceptance gates for Stages B, C, and D.

### 1.2. Strict Scope Boundaries

- **In Scope (Stage A Only):**
  - Read-only inspection of the repository, Unity project files, and local Unity `6000.6.3f1` documentation.
  - Authoring this research and technical design document (`docs/research/module3/task5.6-raycast-object-interaction.md`).
  - Updating only Task 5.6 in `TASKS.md` from `[ ]` to `[/]`.
- **Out of Scope (Deferred to Later Stages / Tasks):**
  - Creating or modifying C# scripts, scenes, prefabs, materials, or `ProjectSettings/*.asset` (**Stages B–D**, after student approval).
  - Uncontrolled dynamic physics (`Rigidbody` throwing/dropping), inventory systems, snapping grids, stacked-prop cascading physics, or top-down camera mode.
  - WebGL build export, compression verification, portal `#/module3` iframe integration, and browser compatibility testing (**Tasks 5.7–5.9**).

---

## 2. Existing Project Baseline Audit (Agent-Verified)

Inspected directly from files on disk and Git CLI on `2026-12-22` (non-mutating audit):

### 2.1. Git, Engine, Input & Physics Settings

| Audit Area | Verified Repository Evidence | Implications for Task 5.6 |
|---|---|---|
| **Git State** | Branch `feature/phase5-module3-webgame`, HEAD `f23b4e2` (`feat(module3): configure and verify BoxCollider boundaries`), clean working tree prior to Stage A. | Accepted Tasks 5.1–5.5 baseline intact. |
| **Unity & Packages** | `ProjectVersion.txt`: `6000.6.3f1 (45d8eee7de74)`. `manifest.json`: `com.unity.render-pipelines.universal` `17.6.0`, `com.unity.inputsystem` `1.20.0`, `com.unity.ugui` `2.6.0`, `com.unity.modules.physics` `1.0.0`, `com.unity.modules.uielements` `1.0.0`. `Assets/TextMesh Pro/` does **not** exist. | uGUI (`2.6.0`) and Built-in 3D Physics (PhysX) are already installed. Avoid importing TMP Essential Resources unless explicitly approved. |
| **Input System** | `ProjectSettings.asset:897`: `activeInputHandler: 1` (New Input System only). `InputSystem_Actions.inputactions` exists unmodified (maps: `Player`, `UI`). Both `PlayerMovement.cs` and `MouseLook.cs` use component-owned runtime `InputAction` instances with `Awake`/`OnEnable`/`OnDisable`/`OnDestroy` disposal. | Task 5.6 must use `UnityEngine.InputSystem` (never legacy `UnityEngine.Input`) and follow the established component-owned `InputAction` lifecycle without modifying `InputSystem_Actions.inputactions`. |
| **Physics Settings (`DynamicsManager.asset`)** | `m_Gravity = (0, -9.81, 0)`, `m_DefaultContactOffset = 0.01`, `m_QueriesHitBackfaces = 0`, `m_QueriesHitTriggers = 1`, `m_AutoSyncTransforms = 0`, `m_IncrementalStaticBroadphase = 1`, `m_SimulationMode = 0` (`FixedUpdate`). | (1) Pass explicit `QueryTriggerInteraction.Ignore` because global `m_QueriesHitTriggers = 1`. (2) Because `m_AutoSyncTransforms = 0`, call `Physics.SyncTransforms()` once immediately after moving a static collider's `Transform` if same-frame queries depend on it. |
| **Tags & Layers (`TagManager.asset`)** | Built-in layers only (`0: Default`, `1: TransparentFX`, `2: Ignore Raycast`, `4: Water`, `5: UI`); `0` custom user layers; `0` custom tags. Every scene GameObject and prefab collider sits on Layer `0 (Default)`. | Component-based identification (`InteractableObject`, `PlacementSurface`) avoids editing `TagManager.asset` or risking layer-index mismatches. |
| **Player & Camera (`Module3Scene.unity`)** | `Player` root at `(0, 0.02, -1.5)`, `CharacterController` (`Height = 1.8`, `Radius = 0.3`, `Center = (0, 0.9, 0)`, `SkinWidth = 0.03`, `StepOffset = 0.2`, `MinMoveDistance = 0`), `PlayerMovement` (`order 0`, `moveSpeed = 2`), `MouseLook` (`order -10`, `mouseSensitivity = 0.12`, `minPitch = -80`, `maxPitch = 80`). Child `Main Camera` at local `(0, 1.6, 0)`, `FOV = 60°`, `Near = 0.05`, `Far = 1000`. | (1) `Main Camera` (`local Y = 1.6 m`) lies **inside** `Player`'s `CharacterController` capsule (`Y ∈ [0, 1.8]`, `R = 0.3`). (2) `CharacterController` inherits from `Collider`, so `OverlapBox` automatically detects `Player`! (3) Setting `[DefaultExecutionOrder(10)]` on `PlayerInteraction` runs raycasts *after* yaw/pitch and WASD updates on the same frame. |
| **URP Materials (`Assets/Materials/OfficePack/`)** | All furniture materials use `Universal Render Pipeline/Lit` (`Opaque`). Standard matte/glossy materials (e.g., `M_Office_WhiteMatte.mat`) have `m_ValidKeywords: []` (no `_EMISSION` keyword); only `M_Office_LampBulbEmissive.mat` enables `_EMISSION`. | Setting `_EmissionColor` via `MaterialPropertyBlock` will **not** glow on non-emissive URP Lit materials! Use `_BaseColor` tinting via `MaterialPropertyBlock` for hover feedback and dedicated serialized URP Transparent preview materials for placement ghosts. |

### 2.2. Serialized Scene Furniture Transforms, Colliders & World Bounds

Extracted directly from `Module3Scene.unity` and all 10 `Assets/Prefabs/Furniture/*.prefab` files (`25` furniture `BoxCollider`s + `6` room `BoxCollider`s = `31` total; `0` `Rigidbody`s; all `LocalScale = (1, 1, 1)`):

| Scene Instance | Prefab Variant | Pattern / Colliders | World Position `(X, Y, Z)` (m) | Yaw | Local Collider Bounds `W × H × D` (m) | World AABB `X` / `Y` / `Z` (m) | Pivot Notes |
|---|---|---|---:|---:|---|---|---|
| `DeskBig` | `DeskBig` | Multi (`5`: Tabletop + 4 legs) | `(0.00, 0.000, 2.43)` | `0°` | `2.476 × 0.750 × 1.052` | `[-1.238, +1.238]` / `[0.000, 0.750]` / `[1.904, 2.956]` | Tabletop `Y ∈ [0.6966, 0.7500]`; `Area = 2.6044 m²` |
| `DeskMat` | `DeskMat` | Single Root (`1`) | `(0.00, 0.750, 2.18)` | `0°` | `1.000 × 0.003 × 0.370` | `[-0.500, +0.500]` / `[0.750, 0.753]` / `[1.995, 2.365]` | Thin `3 mm` overlay on `DeskBig` |
| `OfficeChair` | `OfficeChair` | Multi (`6`, Backrest `-8°` OBB) | `(0.00, 0.000, 1.40)` | `0°` | `0.663 × 1.144 × 0.741` | `[-0.331, +0.331]` / `[0.000, 1.144]` / `[1.024, 1.765]` | Floor-mounted; `13.9 cm` south of desk |
| `Mug` | `Mug` | Single Root (`1`) | `(-0.82, 0.750, 2.16)` | `0°` | `0.087 × 0.085 × 0.116` | `[-0.864, -0.776]` / `[0.750, 0.835]` / `[2.102, 2.218]` | Bottom-centered (`0.010 m²`) |
| `Keyboard` | `Keyboard` | Single Root (`1`) | `(-0.15, 0.753, 2.18)` | `180°` | `0.400 × 0.039 × 0.182` | `[-0.350, +0.050]` / `[0.753, 0.792]` / `[2.089, 2.271]` | Bottom-centered; sits on `DeskMat` (`0.073 m²`) |
| `WirelessMouse` | `WirelessMouse` | Single Root (`1`) | `(0.28, 0.753, 2.18)` | `0°` | `0.063 × 0.034 × 0.116` | `[+0.249, +0.312]` / `[0.753, 0.787]` / `[2.122, 2.238]` | Bottom-centered; sits on `DeskMat` (`0.007 m²`) |
| `SpeakerLeft` | `SpeakerDesktop` | Single Root (`1`) | `(-0.45, 0.750, 2.67)` | `180°` | `0.145 × 0.221 × 0.121` | `[-0.522, -0.378]` / `[0.750, 0.971]` / `[2.610, 2.731]` | Shared prefab instance #1 (`0.018 m²`) |
| `SpeakerRight` | `SpeakerDesktop` | Single Root (`1`) | `(0.45, 0.750, 2.67)` | `180°` | `0.145 × 0.221 × 0.121` | `[+0.378, +0.522]` / `[0.750, 0.971]` / `[2.610, 2.731]` | Shared prefab instance #2 (`0.018 m²`) |
| `Monitor` | `Monitor` | Multi (`3`: Screen, Base, Neck) | `(0.00, 0.750, 2.68)` | `180°` | `0.620 × 0.463 × 0.157` | `[-0.310, +0.310]` / `[0.750, 1.213]` / `[2.602, 2.759]` | Narrow base (`0.267 × 0.157`) under `0.620` screen |
| `DesktopPC` | `DesktopPC` | Single Root (`1`) | `(0.91, 0.750, 2.48)` | `180°` | `0.248 × 0.481 × 0.463` | `[+0.786, +1.034]` / `[0.750, 1.231]` / `[2.248, 2.712]` | Large tower footprint (`0.115 m²`) |
| `LampArchitect` | `LampArchitect` | Multi (`4`: Base, +50°/+(-33°) OBBs, Head) | `(-0.91, 0.750, 2.62)` | `180°` | `0.490 × 0.550 × 0.222` | `[-1.163, -0.674]` / `[0.750, 1.300]` / `[2.509, 2.731]` | **Non-central base (`+0.0111 X`) + asymmetric overhang (`X ∈ [-0.236, +0.253]`)** |

**Desktop Occupancy & Standing Reach Audit:**
- **Available Tabletop Area:** `DeskBig` tabletop spans `2.4761 × 1.0518 m = 2.6044 m²`. All 8 desktop props combined occupy `0.4464 m²` (**`17.1%`**), leaving **`82.9%` (`~2.16 m²`)** of free tabletop area for rearranging objects.
- **Measured Eye-to-Target Distances (`Eye Y = 1.63 m`):**
  - From **Player Spawn `(0, 1.63, -1.50)`**: props are `3.78 m – 4.26 m` away (far corners `4.71 m`).
  - From **Front-Left / Front-Right of Desk `(±0.70, 1.63, 1.57)`**: props are `1.03 m – 2.02 m` away (far corners `1.73 m – 2.54 m`).
  - From **Behind `OfficeChair` `(0.00, 1.63, 0.69)`**: props are `1.73 m – 2.22 m` away (far corners `2.73 m`).
  - From **East / West Side of Desk `(±1.57, 1.63, 2.43)`**: near props `0.91 m`, opposite props `2.57 m`, opposite desk corner `2.99 m`.

---

## 3. Core Theoretical & Unity `6000.6` Technical Concepts

*(Grounded in the locally installed Unity `6000.6.3f1` Manual and Scripting API.)*

### 3.1. Ray Representation in 3D Space

A mathematical **ray** is a semi-infinite half-line defined by an origin point $\vec{O} \in \mathbb{R}^3$ and a unit direction vector $\hat{d} \in \mathbb{R}^3$ ($\|\hat{d}\| = 1$):

$$\vec{P}(t) = \vec{O} + t\,\hat{d}, \qquad t \ge 0$$

where scalar parameter $t$ represents Euclidean distance (in meters) along the ray from $\vec{O}$. In Unity, `UnityEngine.Ray` stores `origin` and `direction` (automatically normalizing `direction` on assignment), and `ray.GetPoint(distance)` evaluates $\vec{P}(t)$. Limiting a physics raycast by `maxDistance` restricts intersection testing to the finite line segment $t \in [0, d_{\max}]$.

### 3.2. Camera-Based Raycasting & Coordinate Systems

Converting a crosshair or pointer target into a 3D world-space ray connects three Unity coordinate spaces:

| Coordinate Space | Bounds | Meaning | Relevant Camera API |
|---|---|---|---|
| **Screen Space** | `[0, Screen.width] × [0, Screen.height]` (pixels, bottom-left origin) | Depends on current viewport resolution and canvas aspect ratio. | `Camera.ScreenPointToRay(Vector3 pos)` |
| **Viewport Space** | `[0, 1] × [0, 1]` (normalized, bottom-left `(0, 0)`, center `(0.5, 0.5)`, top-right `(1, 1)`) | Resolution-independent normalized camera space. | `Camera.ViewportPointToRay(Vector3 pos)` |
| **World Space** | Metric 3D scene space (`+X` right, `+Y` up, `+Z` forward; `1 unit = 1 m`) | Shared frame for `Transform`s, `Collider`s, and `Physics.Raycast()`. | `new Ray(cam.position, cam.forward)` |

**Subtle Distinction (`ViewportPointToRay` vs. `new Ray(cam.position, cam.forward)`):**
- `playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))` creates a ray originating on the camera's **near clipping plane** (`0.05 m` ahead of the camera eye in `Module3Scene`) pointing straight through the center of the frustum (`cam.forward`).
- `new Ray(cameraTransform.position, cameraTransform.forward)` originates at the exact camera eye (`0.00 m`).
- **Recommendation:** Use `playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))`. It is resolution-independent, directly expresses "ray through center of viewport crosshair," starts on the near plane (`0.05 m`, preventing interaction with anything closer than the camera can render), and remains consistent even if a future perspective projection uses an asymmetric frustum.

### 3.3. `Physics.Raycast()`, Multi-Hit Queries & `RaycastHit`

Unity `6000.6` provides three primary raycast APIs:

| API | Return Behavior | Heap Allocation | Hit Ordering | Best Use in Task 5.6 |
|---|---|---|---|---|
| `Physics.Raycast(ray, out hit, maxDist, mask, queryTrigger)` | Returns `bool` and the single **closest** hit collider. | **Zero** (value-type `out RaycastHit`). | Guaranteed closest. | **Selection / Hover** (only the closest unobstructed collider matters). |
| `Physics.RaycastAll(ray, maxDist, mask, queryTrigger)` | Returns `RaycastHit[]` containing all intersected colliders. | **Allocates new array per call** (GC pressure if called every frame). | **Undefined** (must sort by `hit.distance`). | Avoid in `Update()` per Unity `6000.6` *Optimize raycasts and other physics queries*. |
| `Physics.RaycastNonAlloc(ray, buffer, maxDist, mask, queryTrigger)` | Writes up to `buffer.Length` hits into a pre-allocated `RaycastHit[]`, returns hit count `int`. | **Zero** per frame. | **Undefined** (must sort/scan by minimum `hit.distance`). | **Placement aiming & downward support probes** (lets us skip the selected object's own colliders while still respecting occlusion by every other solid object!). |

**`RaycastHit` Data Structure:** Each hit provides `hit.collider` (the specific `Collider` struck), `hit.transform` (the `Transform` of the hit `Rigidbody` or, if static, the hit `Collider`), `hit.point` (world-space impact point), `hit.normal` (unit outward surface normal at `hit.point`), and `hit.distance` ($t$ from ray origin in meters).

**Important Unity `6000.6` Raycast Guarantees:**
1. **Origin Inside Collider:** Per Unity `6000.6` `Physics.Raycast` documentation, *"Raycasts will not detect Colliders for which the Raycast origin is inside the Collider."* Because `Main Camera` (`local Y = 1.6 m`) sits inside `Player`'s `CharacterController` capsule (`Y ∈ [0, 1.8 m]`, `R = 0.3 m`), center-screen rays starting at the near plane (`0.05 m < 0.30 m`) lie inside the capsule and do **not** hit `Player`—still, explicitly skipping `playerCollider` in non-alloc scans is good defense-in-depth.
2. **Backface Culling:** Because `DynamicsManager.asset` has `m_QueriesHitBackfaces = 0`, rays only strike outward-facing collider surfaces.

### 3.4. Layer Masks, Trigger Filtering, Maximum Distance & Occlusion

- **Layer Masks (`LayerMask`):** A 32-bit bitmask where bit $i$ (`1 << i`) controls whether Layer $i$ participates in the query. Built-in `Physics.DefaultRaycastLayers` includes all layers except Layer `2 (Ignore Raycast)`.
- **Critical Occlusion Pitfall:** A common beginner mistake is placing interactive objects on a custom `"Interactable"` layer and passing `LayerMask.GetMask("Interactable")` to the selection raycast. Because walls, `DeskBig`, `OfficeChair`, and `Monitor` are excluded from that mask, the ray **passes straight through solid walls and furniture**, letting the player select objects through occluders!
  - **Correct Pattern:** Cast against **all solid occluding geometry** (`~LayerMask.GetMask("Ignore Raycast", "UI")`, or `Physics.DefaultRaycastLayers` excluding `UI`), examine the **single closest hit**, and *only then* check whether that hit resolves to an `InteractableObject`. If a wall, desk leg, or monitor blocks the line of sight, the closest hit is the occluder and selection is cleanly prevented.
- **Trigger Filtering (`QueryTriggerInteraction`):** Because `DynamicsManager.asset` sets `m_QueriesHitTriggers = 1`, omitting the `queryTriggerInteraction` argument causes raycasts and `OverlapBox` calls to hit trigger volumes by default. Every Task 5.6 physics query must explicitly pass `QueryTriggerInteraction.Ignore`.
- **Maximum Interaction Distance:** Bounds interaction to realistic physical reach (`3.0 m`, justified quantitatively in Section 4.2) rather than allowing cross-room manipulation from spawn (`~4.0 m`).

### 3.5. Resolving Child Collider Hits to the Furniture Root

Per Unity `6000.6` `RaycastHit.transform` documentation:
- When a GameObject has a `Rigidbody`, `hit.transform` returns the `Rigidbody`'s root `Transform`.
- When **no `Rigidbody`** is attached (all 11 static furniture instances in `Module3Scene`), hitting a child collider such as `LampArchitect/Colliders/Col_Head` returns `hit.collider = Col_Head`'s `BoxCollider` and `hit.transform = Col_Head`—**not** `LampArchitect`!

Because Task 5.5 established two clean prefab patterns—**Pattern A** (root `BoxCollider`) and **Pattern B** (`PrefabRoot/Colliders/Col_*`)—calling:

```csharp
InteractableObject interactable = hit.collider.GetComponentInParent<InteractableObject>();
```

walks upward starting from `hit.collider.gameObject` (`Col_Head -> Colliders -> LampArchitect`), resolving **both Pattern A and Pattern B identically** to the exact furniture instance root in one strongly typed call.

### 3.6. Object Selection, Translation, Rotation & Placement

Spatial manipulation decomposes into three orthogonal operations in world space:
1. **Selection:** Capturing a reference to the target `InteractableObject` plus its original `(position, rotation)` snapshot (`originalPosition`, `originalRotation`) for lossless cancellation.
2. **Translation:** Deriving a candidate horizontal position `(x, z)` from the user's aim ray hit on an approved support surface, adjusted for non-central base pivot offset, and a candidate vertical elevation `y` from the highest approved support surface beneath the object's base footprint.
3. **Vertical-Axis Yaw Rotation (`R`):** Incrementing a scalar `candidateYawDegrees` by `+rotationStepDegrees` (wrapped modulo `360°`) and constructing `Quaternion.Euler(0f, candidateYawDegrees, 0f)`. Using a clean scalar angle preserves zero unintended pitch/roll—matching the exact Quaternion discipline verified in `MouseLook.cs`.

### 3.7. Placement-Surface Detection & Surface-Normal Interpretation

Not every collider struck by the aim ray is a valid desktop support surface (e.g., `NorthWall`, `DeskBig` legs, vertical sides of `Col_Tabletop`, underside of `Col_Tabletop`, `Monitor` screen, `OfficeChair`, or `Floor`). Two conditions together identify a valid supporting top face:

1. **Approved Surface Identity:** The hit collider carries a `PlacementSurface` component with `allowPlacement == true` (initially `DeskBig/Colliders/Col_Tabletop` and `DeskMat`).
2. **Upward Surface Normal Test:** Using the dot product between the hit unit normal $\hat{n}$ and world up $\hat{u} = (0, 1, 0)$:
   $$\hat{n} \cdot \hat{u} = \cos\alpha \ge \cos\alpha_{\max}$$
   With threshold `minSurfaceNormalDot = 0.95f` ($\alpha_{\max} \approx 18.2^\circ$):
   - Horizontal top face of `DeskBig` / `DeskMat`: $\hat{n} = (0, +1, 0) \Rightarrow \hat{n} \cdot \hat{u} = +1.00$ (**Accept**).
   - Vertical edge of tabletop or wall: $\hat{n} = (\pm 1, 0, 0)$ or $(0, 0, \pm 1) \Rightarrow \hat{n} \cdot \hat{u} = 0.00$ (**Reject**).
   - Underside of tabletop or ceiling: $\hat{n} = (0, -1, 0) \Rightarrow \hat{n} \cdot \hat{u} = -1.00$ (**Reject**).

### 3.8. Collider-Based Overlap Detection & Candidate Validation

Unity provides `Physics.CheckBox`, `Physics.OverlapBox`, and `Physics.OverlapBoxNonAlloc` for 3D Oriented Bounding Box (OBB) overlap testing:

- `Physics.CheckBox` returns only `bool`—it **cannot** exclude the selected object's own colliders or distinguish valid bottom contact on `DeskBig`/`DeskMat` from lateral collision with another prop.
- `Physics.OverlapBox` allocates a new `Collider[]` on the managed heap every call.
- **`Physics.OverlapBoxNonAlloc(center, halfExtents, resultsBuffer, orientation, layerMask, QueryTriggerInteraction.Ignore)`** writes overlapping colliders into a pre-allocated `Collider[]` buffer with **zero per-frame heap allocation**, natively supports **arbitrary 3D OBB orientation (`Quaternion`)**, and lets our validator inspect each returned collider individually to:
  1. Skip colliders owned by the selected `InteractableObject` (self-exclusion by reference),
  2. Permit flush bottom contact on an approved `PlacementSurface` while rejecting deeper penetration,
  3. Reject any overlap with other furniture, walls, or `Player`'s `CharacterController` (which inherits from `Collider`!).

### 3.9. Static Collider Transform Updates vs. Kinematic `Rigidbody` Approaches

| Criterion | Static Colliders + Visual Ghost Preview (Recommended) | Static Colliders Moved Directly Every Frame | Kinematic `Rigidbody` (`isKinematic = true`) on Interactive Furniture |
|---|---|---|---|
| **Unity `6000.6` Official Guidance** | Directly follows *Move static colliders to prevent performance issues*: do **not** add a `Rigidbody` solely to move a static object occasionally; avoid per-frame static updates. | Warns against frequent frame-by-frame static Transform updates between physics steps. | Recommended only when moving colliders **frequently** every frame or when collision/trigger callbacks are needed. |
| **Broadphase Churn During Aiming** | **Zero** (ghost has no colliders; actual static collider moves **once** on valid confirm). | High (static collider moves every frame while holding). | Moderate (kinematic body updates in physics step every frame). |
| **Scene / Prefab Disruption** | **Zero** added `Rigidbody`s; preserves Task 5.5's `Rigidbodies = 0` clean static architecture. | Preserves `Rigidbodies = 0`, but requires disabling/re-enabling colliders during carry. | Changes `hit.transform` semantics and adds rigid-body components to static props without needing physics simulation. |
| **Player Collision Safety** | Original collider untouched while aiming; player can never collide with a flying object. | Risk of moving collider shoving/blocking `CharacterController` unless disabled during carry. | Kinematic `Rigidbody` can push or snag `CharacterController` if swept through player. |

**Recommendation:** Keep all furniture as **static `BoxCollider`s** (`0` `Rigidbody`s) and use a **collider-free visual placement preview**, mutating the real object's `Transform` **once** on confirmed placement.

### 3.10. `Physics.SyncTransforms()` & Disabled Auto Sync Transforms

Verified in `ProjectSettings/DynamicsManager.asset:22`: **`m_AutoSyncTransforms = 0`** (`Physics.autoSyncTransforms == false`).

Per Unity `6000.6` official documentation (*Optimize transform value syncing* and `Physics.SyncTransforms`):
- When `Auto Sync Transforms` is disabled (Unity's recommended default), modifying `transform.position` or `transform.rotation` in `Update()` does **not** immediately update PhysX's internal broadphase/narrowphase pose until the next `FixedUpdate` physics step.
- If a physics query (`Physics.Raycast` or `Physics.OverlapBoxNonAlloc`) executes later in the **same frame** (or before the next physics tick on high-FPS displays), PhysX would still see the moved object at its **old** position!
- Enabling global `Auto Sync Transforms` injects implicit sync points before *every* physics query and is discouraged by Unity.
- **Recommended Best Practice:** Keep `m_AutoSyncTransforms = 0` untouched, and call **`Physics.SyncTransforms()` explicitly once** right after committing a confirmed placement (`E`) so the moved object's collider is immediately visible to subsequent raycasts, overlap checks, and `CharacterController.Move()`. Never call `Physics.SyncTransforms()` unconditionally every frame.

### 3.11. Explicit Interaction States, Cancellation & Cursor-Lock Integration

Modeling interaction as an explicit finite state machine (`Unlocked`, `Idle`, `Hovering`, `Holding`) rather than scattered booleans guarantees mutually exclusive behavior:
- Only one object can be held at a time.
- Placement confirmation (`E`) is gated strictly on `Holding && currentEvaluation.IsValid`.
- Cancellation (`Q`), cursor unlock (`Escape` observed via `Cursor.lockState != CursorLockMode.Locked`), focus loss (`OnApplicationFocus(false)`), and component disable/destroy all route through a single idempotent `CancelHolding()` cleanup path.
- `MouseLook.cs` retains **sole ownership** of `Cursor.lockState`, `Cursor.visible`, `<Mouse>/leftButton`, and `<Keyboard>/escape`. `PlayerInteraction.cs` strictly *observes* `Application.isFocused && Cursor.lockState == CursorLockMode.Locked` and never mutates cursor lock state.

---

## 4. Gameplay Design Evaluation & Recommended Defaults

### 4.1. Evaluation of Preliminary Controls

| Preliminary Proposal | Evaluation | Decision & Rationale |
|---|---|---|
| First-person, camera-centered aiming | **Strong fit.** Matches `MouseLook` and avoids mouse-cursor vs. pointer-lock ambiguity. | **Adopt.** Cast ray from `playerCamera.ViewportPointToRay(0.5, 0.5, 0)`. |
| Minimal center-screen crosshair | **Essential.** Gives exact raycast aiming reference on small props (`WirelessMouse` is `6.3 × 3.4 cm`). | **Adopt.** Small `6–8 px` center dot/reticle with color-coded states (idle / hover / valid / invalid / unlocked). |
| Contextual interaction prompt | **Essential.** Makes `E` / `R` / `Q` discoverable without cluttering the screen when idle. | **Adopt.** Compact bottom-center text label showing object name and active keys (hidden when `Idle`). |
| `E` to select or confirm placement | **Clean & ergonomic.** No conflict with WASD or mouse-look; single primary action key. | **Adopt.** Edge-triggered (`WasPressedThisFrame()`); ignores confirm if candidate placement is invalid (keeps holding + shows red feedback). |
| `R` to rotate around vertical `+Y` axis | **Clean & intuitive.** Adjacent to `E`; clear mental model for tabletop rearrangement. | **Adopt.** Rotates candidate yaw by `+45°` per press (configurable in Inspector). |
| `Q` to cancel and restore original Transform | **Essential safety valve.** Separate from `Escape` (which browsers reserve for Pointer Lock exit!). | **Adopt.** Immediately aborts holding and cleans up ghost preview; original Transform remains intact. |
| Mouse movement updates candidate pose | **Natural.** Moving the crosshair across the desk updates the preview smoothly; WASD remains active so the player can walk around the desk while holding an item! | **Adopt.** Preserves full WASD + MouseLook during `Holding`. |
| Preserve `Escape` & cursor-lock behavior | **Mandatory.** Browser Pointer Lock intercepts `Escape` in WebGL (Tasks 5.7–5.9). | **Adopt.** `MouseLook.cs` untouched; if cursor unlocks during `Holding`, auto-cancel safely so no ghost preview is left orphaned. |

### 4.2. Recommended Concrete Default Values (Scene-Derived)

| Parameter | Recommended Default | Justification from Actual `Module3Scene` Dimensions |
|---|---|---|
| `maxInteractionDistance` | **`3.0f` m** | From Player Spawn `(0, 1.63, -1.50)`, props are `3.78–4.26 m` away (correctly out of reach, encouraging walking up to the desk). From any standing spot around the workstation (front-left/right `1.03–2.54 m`, behind chair `1.73–2.73 m`, desk sides `0.91–2.99 m`), all props and virtually the entire tabletop sit comfortably within `3.0 m`. |
| `rotationStepDegrees` | **`45.0f`°** *(alternative: `15°` or `30°`)* | Every `R` tap produces an unmistakable visual rotation even on small items (`Mug`, `WirelessMouse`), `2` taps = `90°`, `4` taps = `180°`, `8` taps = `360°`, and `45°` immediately exercises worst-case diagonal OBB rotation validation. Serialized `[Range(5f, 90f)]` for live Play Mode tuning. |
| `minSurfaceNormalDot` | **`0.95f`** (`≤ 18.2°` slope) | Accepts horizontal tabletops (`dot = 1.0`) while strictly rejecting vertical desk edges/walls (`dot = 0.0`) and tabletop underside (`dot = -1.0`). |
| `supportRayStartOffset` / `supportRayLength` | **`0.05f` m / `0.10f` m** | Probes from `5 cm` above candidate Y down to `5 cm` below—bridges `DeskMat` (`3 mm`) cleanly without falsely hitting the room `Floor` (`75 cm` below). |
| `maxSupportHeightDelta` | **`0.005f` m** (`5 mm`) | Accommodates `DeskMat`'s exact `0.003 m` (`3 mm`) step when sliding across the mat boundary while rejecting desk drop-offs (`750 mm`) and stepping onto adjacent bases (e.g., `Monitor.Col_StandBase` = `24.8 mm`). |
| `surfaceContactTolerance` | **`0.002f` m** (`2 mm`) | Applied **strictly** to bottom-face vertical clearance when distinguishing valid flush contact on an approved `PlacementSurface` (`yMin >= surfaceTopY - 0.002 m`) from deeper penetration into the tabletop—never used to shrink horizontal obstacle checks. |
| `nonSupportObstacleShrink` | **`0.000f` m** *(unshrunk, refined in Section 5.3)* | Revised following Stage A technical review: non-support obstacle overlap checks (`Player`, walls, other furniture) use **full unshrunk (`0 m`)** OBB half-extents rather than `2 mm` shrinking, preventing silent `2–4 mm` interpenetration. |
| `tabletopBoundaryTolerance` | **`0.001f` m** (`1 mm`, *refined in Section 5.3*) | Applied to exact rotated base-corner containment against the supporting `DeskBig.Col_Tabletop` local XZ rectangle (replacing sole reliance on inset 5-point support probes). |

### 4.3. Interactive Object Scope Evaluation

| Object(s) | Collider Complexity | Footprint & Space Impact | Recommended Status | Rationale |
|---|---|---|---|---|
| **`Mug`** | Single root (`1` box) | Tiny (`8.7 × 11.6 cm`), asymmetric handle makes rotation obvious. | **Core — Manual Pilot (Stage B / C.1)** | Ideal first object for manual setup, hover tint, translation, `45°` rotation, and edge-overhang testing. |
| **`Keyboard`** | Single root (`1` box) | Wide (`40.0 × 18.2 cm`), starts on `DeskMat` (`Y = 0.753`). | **Core (Stage B / C.2)** | Tests rotated rectangular bounds, `DeskMat` (`3 mm`) transition, and lateral collision against `WirelessMouse`/`Monitor`. |
| **`WirelessMouse`** | Single root (`1` box) | Smallest prop (`6.3 × 11.6 cm`, `3.4 cm` tall), starts on `DeskMat`. | **Core (Stage B / C.2)** | Stress-tests fine crosshair raycast targeting and tight placement next to `Keyboard`. |
| **`SpeakerLeft` & `SpeakerRight`** | Single root (`1` box), **shared prefab** | Compact (`14.5 × 12.1 cm`), `22.1 cm` tall. | **Recommended Extension — Include (Stage C.3)** | Low risk, realistic desk rearrangement (e.g., `45°` inward toe-in), and proves `InteractableObject` on `SpeakerDesktop.prefab` maintains independent runtime state across two scene instances. |
| **`LampArchitect`** | Multi-child (`4` boxes, 2 rotated OBBs `+50°`/`-33°`) | Base `22.2 × 22.2 cm` (**non-central `+1.11 cm X`**), overhanging head spans `49.0 cm`. | **Recommended Multi-Collider Stress Test (Stage C.3)** | Directly proves child-collider root resolution (`GetComponentInParent`), non-central base support probing, and rotated OBB overlap checks against `NorthWall` (`4.4 cm` behind desk) and `SpeakerLeft`. |
| **`Monitor`** | Multi-child (`3` boxes) | Narrow base (`26.7 × 15.7 cm`), wide overhanging screen (`62.0 cm`). | **Optional (Defer by Default)** | Technically supported by our validator, but initial gap to speakers is tight (`6.77 cm`) and moving a heavy wired display is less natural than rearranging desktop accessories. Can be enabled anytime by adding `InteractableObject`. |
| **`DesktopPC`** | Single root (`1` box) | Large tower (`24.8 × 46.3 cm`, `48.1 cm` tall). | **Optional (Defer by Default)** | Depth (`46.3 cm`) consumes nearly half the desk depth (`105 cm`), making `90°` rotations cramped. Better kept as a fixed workstation anchor unless the student wants it movable. |
| **`DeskBig`, `DeskMat`, `OfficeChair`, Room Slabs** | Fixed architecture / support / floor boundary | Supports props (`DeskBig`, `DeskMat`) or constrains Player (`OfficeChair`, walls). | **Fixed (Non-Interactable)** | Moving `DeskBig` or `DeskMat` while props rest on them would require stacked-object cascade physics (out of scope); moving `OfficeChair` risks floor/player-trapping regressions. |

**Recommended Approved Interactive Set (6 Objects):** `Mug` (pilot), `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, and `LampArchitect`.

---

## 5. Placement Geometry & Validation Design

### 5.1. Direct Object Manipulation vs. Separate Placement Preview

| Dimension | Approach A: Direct Manipulation of Actual Object | Approach B: Separate Visual Placement Preview ("Ghost") *(Recommended)* |
|---|---|---|
| **Original Scene Integrity** | Mutates actual object `Transform` every frame; an aborted script or invalid pose risks leaving the real object intersecting another collider or hovering mid-air. | Original object stays untouched at its valid resting `Transform` until a **valid** `E` confirm; cancellation (`Q`, `Escape`, focus loss, disable) simply destroys/hides the ghost. |
| **Static Collider Broadphase Cost** | Moves static `BoxCollider` every frame (or forces disabling/re-enabling colliders + syncing). | **Zero** physics movement during aiming/rotation; actual `Transform` changes **once** on valid confirm + **one** `Physics.SyncTransforms()`. |
| **Aim Raycast Self-Blocking** | Moving the object under the crosshair blocks the very next frame's raycast unless colliders are disabled or layer-swapped. | Ghost has **zero colliders**; `RaycastNonAlloc` skips `selectedObject.Colliders` by reference so even in-place rotation and micro-nudging (`2–3 cm`) work seamlessly. |
| **Invalid-Pose Visual Clarity** | Either freezes at last valid spot (feels laggy/broken) or clips the real solid furniture through `Monitor`/`NorthWall`. | Translucent red ghost follows the aim cleanly, visually communicating *why* the spot is blocked without corrupting real scene geometry. |
| **Material Safety (URP)** | Requires modifying and restoring live materials on the real prefab renderers during holding. | Uses two dedicated serialized URP Transparent preview materials (`M_Interaction_PreviewValid`, `M_Interaction_PreviewInvalid`) on the ghost; original prefab materials are never modified during placement. |
| **Limitations** | Simpler (no ghost clone helper), but fragile physics & rollback edge cases. | (1) Adds ~35 lines to instantiate/update a visual-only mesh clone. (2) Seeing both the original object at its old spot and the ghost nearby during tiny `2–3 cm` nudges can look slightly overlapping (clearly mitigated by translucent ghost rendering, or optionally hiding the original `MeshRenderer` while holding while keeping its `Transform` untouched—recommended to **keep original visible** so the player sees where `Q` reverts!). |

**Recommendation:** Adopt **Approach B (Separate Visual Placement Preview)** with two serialized URP Transparent materials (`M_Interaction_PreviewValid.mat` and `M_Interaction_PreviewInvalid.mat`), keeping the original object intact and visible until valid confirmation.

### 5.2. Deterministic Multi-Stage Placement Validation Pipeline

Given an `aimRay`, selected `InteractableObject target`, and `candidateYawDegrees`:

1. **Occluded First-Surface Raycast (`Physics.RaycastNonAlloc`):**
   - Cast `aimRay` up to `maxInteractionDistance = 3.0 m` against all solid colliders (`~LayerMask.GetMask("Ignore Raycast", "UI")`, `QueryTriggerInteraction.Ignore`).
   - Sort hits by ascending `hit.distance`. Skip any hit where `target.OwnsCollider(hit.collider)` or `hit.collider == playerCollider`.
   - Take the **very first remaining hit** (`primaryHit`). Because walls, `DeskBig` legs, `OfficeChair`, and other props are NOT skipped, aiming through an occluder stops at the occluder—preventing placement through walls or behind solid objects.
   - Verify `primaryHit.collider.TryGetComponent(out PlacementSurface surface) && surface.AllowPlacement` AND `Vector3.Dot(primaryHit.normal, Vector3.up) >= 0.95f`. If false → **Invalid** (`"Aim at desk surface"`).

2. **Candidate Pose Computation (Pivot- & Rotation-Aware):**
   - Construct `Quaternion candidateRot = Quaternion.Euler(0f, candidateYawDegrees, 0f)`.
   - Compute base horizontal pivot offset in world space:
     $$\vec{\delta}_{\text{xz}} = R_{\text{cand}} \cdot \begin{pmatrix} c_{\text{base}, x} \\ 0 \\ c_{\text{base}, z} \end{pmatrix}$$
     where $(c_{\text{base}, x}, c_{\text{base}, z})$ is the precomputed center of `target`'s bottom-contacting collider(s) (near `localBottomY`, e.g., `(0, 0)` for `Mug`/`Keyboard` and `(+0.0111, 0)` for `LampArchitect.Col_Base`).
   - Initial candidate position:
     $$\vec{p}_{\text{cand}} = \begin{pmatrix} h_x - \delta_x \\ h_y - y_{\text{bottom, local}} \\ h_z - \delta_z \end{pmatrix}$$

3. **Exact Tabletop Containment, 2D SAT `DeskMat` Elevation & Downward Support Verification *(Updated per Approved Section 5.3)*:**
   - Resolve the supporting primary tabletop (`DeskBig.Col_Tabletop`, `Y = 0.7500 m`) even when aiming onto an overlay (`DeskMat`, `Y = 0.7530 m`).
   - Run an exact **2D Oriented-Box SAT** intersection test on the horizontal XZ plane between the candidate's rotated base rectangle and any active overlay (`DeskMat`). Whenever ANY partial edge/corner intersection exists (even if no discrete probe hits the mat), elevate candidate Y to `0.7530 m` (`DeskMat` top) so zero `DeskMat` clipping occurs (accepting an intentional `3 mm` gap over the lower `0.7500 m` tabletop on the portion overhanging off the mat).
   - Transform all **4 exact, un-inset rotated base-footprint corners** into the primary tabletop's local `BoxCollider` coordinate space and enforce containment within `tabletopBoundaryTolerance = 0.001 m` (`1 mm`).
   - Combine exact containment with 5 short downward support raycasts (center + 4 corners, with explicit `RaycastNonAlloc` buffer-saturation expansion and fail-closed handling) to reject any intervening obstacle resting directly beneath the base.

4. **Per-Collider Full Unshrunk OBB Overlap Check (`Physics.OverlapBoxNonAlloc`) *(Updated per Approved Section 5.3)*:**
   - Iterate over **every** `BoxCollider` owned by `target` (precomputed in `Awake()` as root-relative `(relCenter, relRot, scaledSize)`).
   - Use **full, unshrunk OBB half-extents** ($\vec{h} = \vec{s}_{\text{box}} / 2$, **zero global shrink**):
     $$\vec{c}_{\text{world}} = \vec{p}_{\text{cand}} + R_{\text{cand}} \cdot \vec{c}_{\text{rel}}, \qquad R_{\text{world}} = R_{\text{cand}} \cdot R_{\text{rel}}$$
   - Query `Physics.OverlapBoxNonAlloc` with explicit buffer-saturation expansion up to `SafeBufferCap = 128` (failing closed if still saturated).
   - Compute this OBB's exact lowest world Y using the rotation matrix columns $(\hat{u}_x, \hat{u}_y, \hat{u}_z)$ of $R_{\text{world}}$:
     $$y_{\min,\text{obb}} = c_{\text{world}, y} - \left(|u_{x,y}| h_x + |u_{y,y}| h_y + |u_{z,y}| h_z\right)$$
   - For each returned collider `other`:
     1. **Self-exclusion:** If `target.OwnsCollider(other)` → `continue`.
     2. **Valid Support Contact vs. Penetration:** If `other` carries an enabled `PlacementSurface` with `AllowPlacement`:
        - Apply `surfaceContactTolerance = 0.002 m` **exclusively** here: if `y_min_obb >= surf.GetTopSurfaceY() - 0.002f` → valid flush bottom contact, `continue`.
        - Else → **prohibited penetration into supporting surface** → return **Invalid** (`"Penetrating surface"`).
     3. **Any Other Collider:** (`Player`'s `CharacterController`, walls, other furniture props, `DeskBig` legs, `OfficeChair`) → **Invalid** (`"Blocked by obstacle"`).

5. **Atomic Commit on `E` (Only When `IsValid == true`):**
   - Assign `target.transform.SetPositionAndRotation(eval.CandidatePosition, eval.CandidateRotation);`
   - Call **`Physics.SyncTransforms();`** once so PhysX immediately reflects the new static `BoxCollider` pose(s).
   - Destroy/deactivate preview ghost and transition cleanly to `Idle`.

### 5.3. Approved Stage A Decisions & Mandatory Stage C Placement-Design Refinements

Following student-side technical review of Stage A (**Conditional PASS**), the following core decisions are formally locked in:
- Collider-free visual ghost preview for Stage C manipulation; real object's `Transform` stays unmodified until valid placement confirmation.
- Display-only uGUI HUD using `UnityEngine.UI.Text` (`LegacyRuntime.ttf`, zero TMP Essential Resources import).
- Six interactive objects: `Mug` (manual pilot), `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, and `LampArchitect`; `Monitor`, `DesktopPC`, `DeskBig`, `DeskMat`, `OfficeChair`, and all architectural room slabs remain fixed.
- Interaction reach `3.0 m`, configurable rotation step `45°`, `E` select/confirm, `R` rotate, `Q` cancel, preserving existing WASD, `MouseLook`, `Escape`, and cursor-lock behavior.

In addition, **five mandatory technical refinements** are formally recorded as **Stage C implementation requirements** (not implemented during Stage B):

1. **Exact Rotated Base-Footprint Containment Check Against Tabletop Boundaries:**
   - *Limitation of Initial Stage A Draft:* Inset 5-point downward raycasts alone allow up to `5 mm` of corner overhang outside the inset margin and can miss narrow edge overhangs on rotated rectangles.
   - *Approved Stage C Requirement:* Transform all **4 exact (un-inset) rotated corners** of the object's base-support footprint into the supporting `DeskBig.Col_Tabletop` `BoxCollider`'s local coordinate space and verify every corner lies within its exact horizontal bounds:
     $$|x_{\text{local}}| \le \frac{s_x}{2} + \varepsilon_{\text{bound}}, \qquad |z_{\text{local}}| \le \frac{s_z}{2} + \varepsilon_{\text{bound}}$$
     where $(s_x, s_z) = (2.4761,\ 1.0518)\text{ m}$ and $\varepsilon_{\text{bound}} = 0.001\text{ m}$ (`1 mm` numerical tolerance for floating-point boundary precision). Combine this exact rectangular containment test with downward surface verification.
2. **Exact Partial Footprint Intersection with `DeskMat` (2D SAT on Horizontal XZ):**
   - *Limitation of Initial Stage A Draft:* If an elongated or rotated object (such as `Keyboard`, `40 × 18.2 cm`) crosses a corner or edge of `DeskMat` (`100 × 37.04 cm`) such that none of the 5 discrete sample points falls inside `DeskMat`, discrete probing misses the mat and places the object at `Y = 0.750 m`—clipping `3 mm` into `DeskMat`.
   - *Approved Stage C Requirement:* Perform an exact **2D Oriented-Box vs. Oriented-Box Separating Axis Theorem (2D SAT)** intersection test on the horizontal XZ plane between the candidate object's rotated base rectangle and `DeskMat`'s world XZ rectangle (testing at most **4 projection axes**: the 2 horizontal local axes of the candidate base and the 2 horizontal local axes of `DeskMat`, zero heap allocation). If the 2D footprints intersect—even partially at an edge or corner—elevate the candidate placement to `DeskMat`'s top elevation (`0.7530 m`) so zero `DeskMat` clipping occurs.
3. **Explicit Buffer Saturation Handling for `RaycastNonAlloc` and `OverlapBoxNonAlloc`:**
   - *Limitation of Initial Stage A Draft:* Per Unity `6000.6` documentation, `RaycastNonAlloc` and `OverlapBoxNonAlloc` write results in **undefined order**. If `hitCount == buffer.Length` (buffer saturated), the nearest raycast hit or an overlapping obstacle may have been truncated and omitted.
   - *Approved Stage C Requirement:* Never treat a saturated buffer as complete. For `RaycastNonAlloc`, if `hitCount >= buffer.Length`, expand the reusable buffer (e.g., doubling up to a safe cap such as `64`, or falling back once to `Physics.RaycastAll`), and if still saturated, **fail closed** (return `Invalid`). For `OverlapBoxNonAlloc`, if `overlapCount >= buffer.Length`, expand/retry up to a safe cap and **fail closed** (`IsValid = false`, `"Validation buffer saturated"`) if still saturated so an uninspected obstacle is never silently ignored.
4. **Conservative Non-Support Obstacle Overlap vs. Support Contact Tolerance:**
   - *Limitation of Initial Stage A Draft:* Shrinking `OverlapBoxNonAlloc` half-extents by `2 mm` against all colliders explicitly allows up to `2 mm` per side (`4 mm` combined) of geometric overlap and must **not** be described as guaranteeing mathematically zero penetration.
   - *Approved Stage C Requirement:* Test all **non-support obstacles** (`Player`'s `CharacterController`, architectural walls, and other furniture colliders) using **full unshrunk (`0 m` shrink)** OBB half-extents. Apply the small vertical tolerance (`surfaceContactTolerance = 0.002 m`) **exclusively** when distinguishing valid flush bottom contact on an approved `PlacementSurface` ($y_{\min,\text{obb}} \ge y_{\text{top}} - 0.002\text{ m}$) from deeper penetration into the tabletop.
   - *Documented Trade-Off & Limitations:* Unshrunk OBB queries are conservative—placing two props strictly face-to-face with `0.0 mm` gap can trigger a boundary-touch rejection due to floating-point precision, requiring a realistic `~1–2 mm` clearance between neighboring desktop items. In addition, collision accuracy remains bounded by the Task 5.5 primitive `BoxCollider` envelopes around curved silhouettes (`Mug`, `LampArchitect`).
5. **Distinguishing Same-Frame `Physics.SyncTransforms()` Verification from Next-Frame Observations (`TC-5.6-07`):**
   - *Limitation of Initial Stage A Draft:* Because `DynamicsManager.asset` sets `m_AutoSyncTransforms = 0`, Unity automatically syncs transforms at the next `FixedUpdate` tick. Simply noticing on a later frame that hovering detects the moved object does **not** verify that `Physics.SyncTransforms()` executed or worked.
   - *Approved Stage C Requirement:* Split `TC-5.6-07` into two distinct checks:
     - **`TC-5.6-07a` (Same-Frame Sync Proof):** Immediately after committing `SetPositionAndRotation(...)` + `Physics.SyncTransforms()` inside the **same `Update()` call** (before any `FixedUpdate` runs), verify via a deterministic same-frame physics query (or controlled diagnostic check during Stage C testing) that PhysX already sees the moved collider at its new pose and no longer at its old pose.
     - **`TC-5.6-07b` (Next-Frame Qualitative Observation):** In Play Mode, confirm the object renders at its new pose, hovering immediately highlights it at the new spot, and aiming at the old empty spot returns `Idle`.

---

## 6. Proposed Software & Scene Architecture

### 6.1. UI System Comparison & Recommendation

Per Unity `6000.6` *Comparison of UI systems in Unity* (`Manual/UI-system-compare.html`), **uGUI (Unity UI)** is the recommended runtime UI framework for Unity `6.6` (with UI Toolkit as Alternative and IMGUI discouraged for runtime UI).

| Framework | Pros for Module 3 | Cons / Trade-Offs | Recommendation |
|---|---|---|---|
| **uGUI (`Canvas` Screen Space - Overlay + `Image` + `UnityEngine.UI.Text`)** | Officially recommended runtime UI in Unity `6.6`; `com.unity.ugui 2.6.0` already installed; display-only HUD needs **no `EventSystem` or `GraphicRaycaster`** (zero click conflict with `MouseLook`); using built-in `LegacyRuntime.ttf` adds **zero** TMP Essential asset bloat to Git or WebGL `.data`. | `UnityEngine.UI.Text` sits under Unity's `UI -> Legacy -> Text` menu and is slightly softer than TMP SDF text at extreme scaling. *(Optional: student may choose `TextMeshProUGUI` if willing to import TMP Essential Resources once.)* | **Recommended Default (Display-Only uGUI HUD)** |
| **UI Toolkit (`UIDocument` + `.uxml` + `.uss`)** | Clean CSS-like layout and crisp text without importing TMP Essentials. | Adds extra asset types (`PanelSettings`, `ThemeStyleSheet`, `.uxml`, `.uss`) and a web-document workflow unfamiliar compared to GameObject Hierarchy inspection. | Viable alternative if student prefers CSS-style HUD. |
| **IMGUI (`OnGUI`)** | Zero scene objects, single C# script. | Discouraged for runtime UI; awkward DPI/resolution scaling in WebGL iframes; layout/repaint overhead. | Not recommended. |

### 6.2. Proposed Files and Responsibilities

All runtime scripts reside in `unity-projects/module3-game/Assets/Scripts/` under `namespace Prethesis.Module3` (consistent with `PlayerMovement.cs` and `MouseLook.cs`):

| File (Created in Stage B / C) | Type | Stage | Single Responsibility |
|---|---|---|---|
| `Assets/Scripts/InteractableObject.cs` | `MonoBehaviour` | Stage B (extended slightly in C) | Identifies an interactive furniture root, caches its `BoxCollider[]` & `MeshRenderer[]`/`MeshFilter[]`, precomputes its local base-support footprint, manages `MaterialPropertyBlock` hover tinting, and spawns/destroys its visual-only ghost preview. |
| `Assets/Scripts/InteractionHUD.cs` | `MonoBehaviour` | Stage B | Display-only uGUI controller updating the center crosshair (`Image`) color/scale and contextual prompt (`Text`) from explicit state updates pushed by `PlayerInteraction`. |
| `Assets/Scripts/PlayerInteraction.cs` | `MonoBehaviour` (`[DefaultExecutionOrder(10)]`) | Stage B (selection/hover) → Stage C (holding/placement) | Owns runtime `InputAction`s (`E`, `R`, `Q`), observes cursor-lock/focus state, runs center-screen camera raycasting, manages the `InteractionState` FSM, commits valid placements with `Physics.SyncTransforms()`, and drives `InteractionHUD`. |
| `Assets/Scripts/PlacementSurface.cs` | `MonoBehaviour` | Stage C | Lightweight marker component on approved horizontal support colliders (`DeskBig/Colliders/Col_Tabletop`, `DeskMat`) exposing `AllowPlacement` and `GetTopSurfaceY()`. |
| `Assets/Scripts/PlacementValidator.cs` | Plain C# class | Stage C | Focused geometry & PhysX validation helper (pre-allocated `RaycastHit[16]` / `Collider[32]` buffers): occluded surface raycast, 5-point base support probing, `DeskMat` height tolerance, and per-collider rotated OBB `OverlapBoxNonAlloc`. Zero extra Inspector wiring needed. |
| `Assets/Materials/Interaction/M_Interaction_PreviewValid.mat` & `M_Interaction_PreviewInvalid.mat` | URP/Lit Transparent Materials | Stage C | Serialized translucent green (`#33D973`, alpha `0.45`) and red (`#F24040`, alpha `0.45`) materials guaranteeing shader variant inclusion in future WebGL builds without runtime `Shader.Find()`. |

### 6.3. Planned Scene Hierarchy & Component Wiring

```text
Module3Scene
├── RoomRoot                         (Unchanged — 6 architectural BoxColliders, Layer Default)
├── Lighting                         (Unchanged — RoomLight)
├── FurnitureRoot                    (Unchanged identity Transform)
│   ├── DeskBig                      (Fixed)
│   │   └── Colliders/Col_Tabletop   [+ PlacementSurface (Stage C)]
│   ├── DeskMat                      [+ PlacementSurface (Stage C)]
│   ├── Mug                          [+ InteractableObject (Stage B Manual Pilot)]
│   ├── Keyboard                     [+ InteractableObject (Stage B/C)]
│   ├── WirelessMouse                [+ InteractableObject (Stage B/C)]
│   ├── SpeakerLeft                  [+ InteractableObject via SpeakerDesktop.prefab (Stage C)]
│   ├── SpeakerRight                 [+ InteractableObject via SpeakerDesktop.prefab (Stage C)]
│   ├── LampArchitect                [+ InteractableObject (Stage C Multi-Collider OBB Test)]
│   ├── Monitor, DesktopPC, OfficeChair (Fixed by default; untouched)
├── Player                           (Existing: CharacterController, MouseLook [-10], PlayerMovement [0])
│   │                                [+ PlayerInteraction [order +10] (Stage B)]
│   └── Main Camera                  (Unchanged — referenced by MouseLook & PlayerInteraction)
└── InteractionCanvas                (NEW Display-Only uGUI Canvas: Screen Space - Overlay,
    │                                 CanvasScaler Scale With Screen Size 1920x1080; NO GraphicRaycaster,
    │                                 NO EventSystem; + InteractionHUD)
    ├── Crosshair                    (UI Image, centered 8x8 px, raycastTarget = false)
    └── PromptPanel                  (Optional subtle dark pill, anchored bottom-center)
        └── PromptText               (UI Text, centered, raycastTarget = false)
```

*(Note on Prefab vs. Scene Attachment: Attaching `InteractableObject` to the Prefab Variants—`Mug.prefab`, `Keyboard.prefab`, `WirelessMouse.prefab`, `SpeakerDesktop.prefab`, `LampArchitect.prefab`—and `PlacementSurface` to `DeskBig.prefab/Colliders/Col_Tabletop` and `DeskMat.prefab` matches Task 5.5's Prefab Mode convention and propagates automatically to `SpeakerLeft` and `SpeakerRight` while preserving all FBX links and material overrides!)*

### 6.4. Serialized Inspector Fields & Default Values

- **`PlayerInteraction` (on `Player`):**
  - `playerCamera` (`Camera`): Assigned `Main Camera`.
  - `interactionHUD` (`InteractionHUD`): Assigned `InteractionCanvas`.
  - `validPreviewMaterial` / `invalidPreviewMaterial` (`Material`, Stage C): Assigned `M_Interaction_PreviewValid` / `M_Interaction_PreviewInvalid`.
  - `maxInteractionDistance` (`float`, `[Min(0.5f)]`): `3.0f`.
  - `rotationStepDegrees` (`float`, `[Range(5f, 90f)]`): `45.0f`.
  - `raycastLayerMask` (`LayerMask`): Default all solid layers excluding `Ignore Raycast` and `UI` (`~((1 << 2) | (1 << 5))`).
  - `hoverTintColor` (`Color`): Cyan-blue highlight `(0.30, 0.82, 1.0, 1.0)`; `hoverTintStrength = 0.35f`; `selectedTintColor`: Amber `(1.0, 0.80, 0.25, 1.0)`; `selectedTintStrength = 0.45f`.
  - `logSameFrameSyncVerification` (`bool`, default `false`): Opt-in controlled diagnostic for `TC-5.6-07a`.
  - Validation constants inside `PlacementValidator`: `MinSurfaceNormalDot = 0.95f`, `TabletopBoundaryToleranceMeters = 0.001f`, `MaxSupportHeightDeltaMeters = 0.005f` (preserved from Section 4.2), `SurfaceContactToleranceMeters = 0.002f` (support-surface bottom contact & vertical raycast precision only; **0 m shrink** for non-support obstacles), and `SatSeparationEpsilon = 1e-5f` (conservative 2D SAT separation margin).
- **`InteractableObject` (on interactive prefab roots):**
  - `displayName` (`string`): Auto-falls back to `gameObject.name` if left blank (so `SpeakerLeft` and `SpeakerRight` display `"SpeakerLeft"` / `"SpeakerRight"` automatically unless overridden!).
  - `canRotate` (`bool`): `true`.
- **`PlacementSurface` (on `DeskBig/Colliders/Col_Tabletop` & `DeskMat`):**
  - `surfaceName` (`string`): `"Desk Tabletop"` / `"Desk Mat"`.
  - `allowPlacement` (`bool`): `true`.
  - `isOverlaySurface` (`bool`): `false` on `Col_Tabletop`, `true` on `DeskMat`.
- **`InteractionHUD` (on `InteractionCanvas`):**
  - `crosshairImage` (`Image`), `promptText` (`Text`), `promptContainer` (`GameObject`).
  - Colors: `unlockedColor` (muted gray), `idleColor` (white 70%), `hoverColor` (cyan `#4DD2FF`), `validPlaceColor` (green `#33D973`), `invalidPlaceColor` (red `#F24040`).

### 6.5. Input Ownership, Execution Order & Conflict Analysis

| Script | Execution Order | Owned Inputs (`New Input System`) | Cursor Ownership | Conflict Check |
|---|---|---|---|---|
| `MouseLook` *(existing)* | `-10` | `<Mouse>/delta`, `<Mouse>/leftButton`, `<Keyboard>/escape` | **Sole Owner** of `Cursor.lockState` & `Cursor.visible` | Runs first: updates yaw/pitch & cursor lock. |
| `PlayerMovement` *(existing)* | `0` | `<Keyboard>/w,a,s,d` (`2DVector`) | None | Runs second: moves `Player` along updated yaw. |
| `PlayerInteraction` *(planned)* | **`+10`** | `<Keyboard>/e`, `<Keyboard>/r`, `<Keyboard>/q` (`Button`) | **Read-Only Observer** (`Application.isFocused && Cursor.lockState == CursorLockMode.Locked`) | **Zero key conflicts.** Runs third: raycasts from final same-frame `Main Camera` pose with zero 1-frame lag! |

### 6.6. Interaction State Diagram

```mermaid
stateDiagram-v2
    [*] --> Unlocked : Start() / Cursor Unlocked
    Unlocked --> Idle : Cursor observed Locked & Focused
    Idle --> Hovering : Closest unobstructed hit <= 3.0m is InteractableObject
    Hovering --> Idle : Ray misses / occluded / out of range
    Hovering --> Holding : [E] pressed -> cache orig pose, spawn preview ghost
    Holding --> Holding : Aim ray updates candidate pose & valid/invalid tint
    Holding --> Holding : [R] pressed -> candidateYaw += 45 deg
    Holding --> Idle : [E] pressed AND eval.IsValid -> move object, Physics.SyncTransforms(), destroy ghost
    Holding --> Idle : [Q] pressed -> CancelHolding() (destroy ghost, orig untouched)
    Idle --> Unlocked : Escape / Focus Lost / External Unlock
    Hovering --> Unlocked : Escape / Focus Lost -> clear hover highlight
    Holding --> Unlocked : Escape / Focus Lost / OnDisable -> CancelHolding() (safe cleanup)
```

### 6.7. Runtime Execution Flow & High-Level Pseudocode

- **One-Time Initialization (`Awake`):**
  - `InteractableObject.Awake()` caches `BoxCollider[]`, `MeshFilter[]`, `MeshRenderer[]`, original material colors, relative collider transforms, and local base-support rectangle.
  - `PlayerInteraction.Awake()` validates `playerCamera`, caches `Player`'s `CharacterController` (as `playerCollider`), creates `PlacementValidator`, and allocates owned `InputAction`s (`E`, `R`, `Q`).
- **Per-Frame Update (`PlayerInteraction.Update()` at execution order `+10`):**

```text
if (!isConfigurationValid) return;

bool isLocked = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
if (!isLocked):
    if (state == Holding) CancelHolding();
    ClearHover();
    state = Unlocked;
    hud.UpdateDisplay(Unlocked, "Click to look & interact");
    return;

Ray aimRay = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

if (state == Holding):
    if (cancelAction.WasPressedThisFrame()):
        CancelHolding();   // destroy ghost, leave original Transform intact
        state = Idle;
        return;

    if (rotateAction.WasPressedThisFrame() && selectedObject.CanRotate):
        candidateYawDegrees = Repeat(candidateYawDegrees + rotationStepDegrees, 360f);

    PlacementEvaluation eval = validator.Evaluate(
        aimRay, selectedObject, candidateYawDegrees, maxInteractionDistance, raycastLayerMask, playerCollider);

    UpdatePreviewGhost(eval);   // show green if IsValid, red if invalid surface hit, hide if air
    hud.UpdateDisplay(eval.IsValid ? ValidPlacement : InvalidPlacement, BuildHoldingPrompt(eval));

    if (interactAction.WasPressedThisFrame() && eval.IsValid):
        selectedObject.transform.SetPositionAndRotation(eval.CandidatePosition, eval.CandidateRotation);
        Physics.SyncTransforms();   // single explicit sync because m_AutoSyncTransforms == 0
        CleanupPreviewGhost();
        selectedObject = null;
        state = Idle;
    return;

// Otherwise state is Idle or Hovering:
if (Physics.Raycast(aimRay, out RaycastHit hit, maxInteractionDistance, raycastLayerMask, QueryTriggerInteraction.Ignore)):
    InteractableObject candidate = hit.collider.GetComponentInParent<InteractableObject>();
    if (candidate != null):
        SetHover(candidate);   // applies MaterialPropertyBlock _BaseColor tint
        state = Hovering;
        hud.UpdateDisplay(Hovering, "[E] Pick up " + candidate.DisplayName);
        if (interactAction.WasPressedThisFrame()):
            BeginHolding(candidate);   // clear hover, initialize yaw from object, spawn ghost
        return;

ClearHover();
state = Idle;
hud.UpdateDisplay(Idle, "");
```

### 6.8. Focus Loss, Cursor Unlock & Cancellation Safeguards

- **`OnApplicationFocus(false)` / External Unlock / `Escape`:** Immediately triggers `CancelHolding()` and `ClearHover()`, preventing lingering highlights or orphaned ghost previews.
- **`OnDisable()` / `OnDestroy()`:** Cancels any active holding (destroying the temporary ghost GameObject cleanly), clears hover `MaterialPropertyBlock`s, disables/disposes all three owned `InputAction`s (`E`, `R`, `Q`), and never touches `Cursor.lockState`.

---

## 7. Incremental Implementation Roadmap (Stages B, C & D)

*(Web build export, compression verification, portal iframe integration, and cross-browser testing remain strictly reserved for **Tasks 5.7–5.9**.)*

### Stage B — Object Selection, Hover Highlight & Crosshair Feedback

- **Implementation Scope:**
  - Create `InteractableObject.cs`, `InteractionHUD.cs`, and the selection/hover portion of `PlayerInteraction.cs` (supporting `Unlocked`, `Idle`, `Hovering`, occlusion-safe `Physics.Raycast()`, child-collider resolution, `MaterialPropertyBlock` hover tint, and crosshair + prompt UI; no object movement or placement yet).
- **Manual Unity Editor Operations (Student):**
  - Confirm clean C# compilation (`0` errors, `0` warnings).
  - Create display-only `InteractionCanvas` (`Crosshair` `Image` + `PromptText` `Text`, no `EventSystem`/`GraphicRaycaster`) and attach `InteractionHUD`.
  - Attach `PlayerInteraction` to `Player` and wire `Main Camera` and `InteractionHUD`.
  - **Manual Pilot:** Add `InteractableObject` to `Mug.prefab` in Prefab Mode, verify propagation, then add to `Keyboard.prefab` and `WirelessMouse.prefab`.
- **Verification & Acceptance Gate (Stage B):**
  - Crosshair centers cleanly; looking at `Mug`, `Keyboard`, `WirelessMouse` within `3.0 m` highlights the object and displays `"[E] Pick up <Name>"`.
  - Looking from Spawn (`> 3.7 m`) or behind an occluding wall/`Monitor`/`OfficeChair` does **not** select or highlight the object.
  - Pressing `Escape` clears hover highlight and shows unlocked prompt; `0` Console errors/warnings; WASD + MouseLook regression passes.

### Stage C — Object Movement, Rotation & Placement Validation (Staged C.1 / C.2 / C.3)

- **Agreed Incremental Sub-Stages:**
  - **Stage C.1 (`Mug` Pilot):** Author `PlacementSurface.cs`, `PlacementValidator.cs`, and additive manipulation extensions to `InteractableObject.cs`, `InteractionHUD.cs`, and `PlayerInteraction.cs`; create `M_Interaction_PreviewValid.mat` and `M_Interaction_PreviewInvalid.mat`; attach `PlacementSurface` to `DeskBig.prefab/Colliders/Col_Tabletop` and `DeskMat.prefab`; run full manipulation, placement, lifecycle, and `TC-5.6-07a`/`07b` pilot on **`Mug`**.
  - **Stage C.2 (`Keyboard` & `WirelessMouse` Placement Verification):** Verify full pick-up, `45°` rotation, `DeskMat` SAT corner-poke elevation, lateral collision, and cancellation across `Keyboard` and `WirelessMouse` (using their existing Stage B `InteractableObject` components).
  - **Stage C.3 (`SpeakerLeft`, `SpeakerRight` & `LampArchitect` Expansion):** Attach `InteractableObject` in Prefab Mode to `SpeakerDesktop.prefab` (propagating independently to `SpeakerLeft` and `SpeakerRight`) and `LampArchitect.prefab` (multi-collider rotated OBB `+50°`/`-33°` + non-central `Col_Base` pivot test near `NorthWall`/`SpeakerLeft`).
- **Verification & Acceptance Gate (Stage C):**
  - Moving, rotating (`45°`), placing (`E`), and canceling (`Q`) work cleanly across all 6 approved objects (`Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`).
  - Overhanging desk edges, aiming at vertical sides/walls/chair/floor, overlapping another prop, or overlapping `Player` turn the ghost red and block confirmation (`E`) without corrupting scene state.
  - Sliding across `DeskMat` (`Y = 0.753`) ↔ `DeskBig` (`Y = 0.750`) produces zero mat clipping; post-placement raycasts immediately detect the object at its new pose (`TC-5.6-07a` same-frame `Physics.SyncTransforms()` proof + `TC-5.6-07b` next-frame hover verified).

### Stage D — Final Unity Setup, Comprehensive Runtime Verification, Regression Testing & Acceptance

- **Scope:**
  - Execute full Play Mode acceptance matrix across all 6 interactive objects plus edge cases (occlusion, in-place rotation, `DeskMat` boundary, `LampArchitect` overhanging shade near `NorthWall`/`SpeakerLeft`, rapid `E`/`R`/`Q`, `Escape` and `Alt+Tab` mid-hold cancellation).
  - Execute full **Regression Suite** covering Tasks 5.3–5.5:
    - WASD locomotion (`2.0 m/s`, yaw-relative, grounded `Y ≈ 0.03 m`),
    - MouseLook (`0.12` sensitivity, `±80°` pitch clamp, click-to-lock / `Escape`-to-unlock / focus loss),
    - `BoxCollider` boundaries (4 room walls, `DeskBig` + `1.76 m` corridors, `OfficeChair` + `StepOffset` non-climbing, narrow gaps),
    - `Main Camera` `Near = 0.05 m` zero wall-clipping check.
  - Independent agent repository, YAML, prefab, and `.meta` integrity audit (`0` missing `.meta`, `0` unintended edits to other modules/portal/ProjectSettings).
- **Acceptance Gate (Task 5.6 Completion):** All planned test cases (`TC-5.6-01` through `TC-5.6-12` below) pass with `0` Console errors/warnings before updating Task 5.6 to `[x]` in `TASKS.md`.

---

## 8. Planned Acceptance Test Matrix (To Be Executed in Stages B–D)

*(None of these runtime tests have been executed during Stage A.)*

| Test ID | Stage | Scenario & Verification Objective | Expected Pass Criterion |
|---|---|---|---|
| **TC-5.6-01** | B/C/D | Compilation, `.meta` pairing & Inspector wiring | `0` Console errors/warnings; all `.cs.meta` paired; `0` unintended edits to `MouseLook.cs`, `PlayerMovement.cs`, `ProjectSettings`, or other modules. |
| **TC-5.6-02** | B/D | Center-screen hover, crosshair feedback & `3.0 m` reach limit | Looking at interactive objects within `3.0 m` highlights mesh & shows prompt; from Spawn (`> 3.7 m`) no highlight/prompt triggers. |
| **TC-5.6-03** | B/D | Occlusion prevention | Standing behind `OfficeChair`, `Monitor`, `DesktopPC`, or angled behind `DeskBig` prevents selecting occluded props behind them. |
| **TC-5.6-04** | C/D | Child-collider root resolution (`LampArchitect`) | Aiming at any of `LampArchitect`'s 4 child colliders (`Base`, `LowerArm`, `UpperArm`, `Head`) resolves to root `LampArchitect` cleanly. |
| **TC-5.6-05** | C/D | Dual prefab instance independence (`SpeakerLeft` / `SpeakerRight`) | Picking up and moving `SpeakerLeft` leaves `SpeakerRight` stationary and independently interactive. |
| **TC-5.6-06** | C/D | Translation, `R` yaw rotation (`45°`) & in-place rotation | Ghost moves smoothly across desk, rotates `+45°` per `R` press with zero pitch/roll, and can rotate in place over its own prior footprint. |
| **TC-5.6-07a** | C/D | **Same-frame `Physics.SyncTransforms()` proof** | Immediately after `SetPositionAndRotation` + `Physics.SyncTransforms()` within the **same `Update()` frame** (before `FixedUpdate`), a physics query hits the collider at its new pose and misses the vacated pose. |
| **TC-5.6-07b** | C/D | **Next-frame qualitative placement observation** | After pressing `E` when green, real object sits at the new pose, ghost disappears, aiming at new pose highlights it, and aiming at the old empty spot shows `Idle`. |
| **TC-5.6-08** | C/D | Surface normal & desk-edge overhang rejection | Aiming at walls, floor, chair, vertical desk edges, or letting any base corner overhang `DeskBig` turns ghost red and blocks `E`. |
| **TC-5.6-09** | C/D | Overlap rejection (furniture, walls & `Player`) | Candidate overlapping another prop, `NorthWall` (e.g. `LampArchitect` shade), or `Player`'s `CharacterController` turns ghost red and blocks `E`. |
| **TC-5.6-10** | C/D | `DeskMat` (`3 mm`) transition & surface contact vs. penetration | Moving `Mug`/`Keyboard`/`WirelessMouse` onto, off of, and across the `DeskMat` edge places cleanly at `0.750` / `0.753 m` with zero clipping or false blockage. |
| **TC-5.6-11** | C/D | Cancellation (`Q`), `Escape` unlock & `Alt+Tab` focus loss | Pressing `Q`, `Escape`, or losing window focus mid-hold cleanly destroys ghost, leaves original Transform untouched, and preserves `MouseLook` cursor behavior. |
| **TC-5.6-12** | D | Full Tasks 5.3–5.5 regression suite | WASD (`2 m/s`, grounded), MouseLook (`0.12`, `±80°`), room/furniture `BoxCollider` blocking, `0.05 m` near-plane wall check, and `0` Console errors/warnings all pass. |

---

## 9. Knowledge Check

### Conceptual Questions

1. Why does casting the selection raycast against **only** an `"Interactable"` layer create an occlusion bug, and how does our recommended design prevent selecting objects through walls or furniture?
2. Why does hitting `LampArchitect/Colliders/Col_Head` return `Col_Head` in `hit.transform` instead of `LampArchitect`, and how do we resolve both single-collider and multi-collider furniture roots uniformly?
3. Given that `ProjectSettings/DynamicsManager.asset` has `m_AutoSyncTransforms = 0`, what happens if a script moves a static furniture object's `Transform` in `Update()` and performs a `Physics.Raycast()` or `Physics.OverlapBoxNonAlloc()` on the same frame without calling `Physics.SyncTransforms()`?
4. Why does our recommended design use a **collider-free visual preview ghost** while holding an object instead of moving the real static `BoxCollider` every frame?
5. How does the 5-point downward footprint probe handle the `3 mm`-thick `DeskMat` (`Y = 0.753 m`) sitting on `DeskBig` (`Y = 0.750 m`) without letting objects hang off the desk edge (`Y = 0.000 m`) or clip into `DeskMat`?

### Separate Answer Key

1. Filtering the raycast exclusively to an `"Interactable"` layer tells PhysX to ignore walls, `DeskBig`, `OfficeChair`, and `Monitor`, so the ray passes straight through solid occluders and selects hidden objects behind them. Casting against **all solid geometry** and checking whether the **closest unobstructed hit** carries an `InteractableObject` guarantees occluders block selection naturally.
2. Per Unity `6000.6`, `RaycastHit.transform` returns a parent `Rigidbody`'s Transform only when a `Rigidbody` exists; for static colliders (`0` Rigidbodies), it returns the hit child collider's own Transform (`Col_Head`). Calling `hit.collider.GetComponentInParent<InteractableObject>()` checks the hit GameObject first and then walks up the hierarchy, resolving both Pattern A (root collider) and Pattern B (`Colliders/Col_*`) to the furniture root in one call.
3. Because `m_AutoSyncTransforms = 0`, PhysX defers syncing Transform edits until the next `FixedUpdate` step. Same-frame physics queries would still test against the object's **stale old position**. Calling `Physics.SyncTransforms()` explicitly **once** right after committing a valid placement flushes the new pose to PhysX immediately without incurring the cost of global Auto Sync Transforms.
4. Moving a static collider every frame creates unnecessary PhysX broadphase churn (discouraged by Unity `6000.6`), risks blocking the next frame's aim raycast or colliding with `Player`'s `CharacterController`, and can leave real scene geometry penetrating obstacles on invalid poses or mid-hold cancellation. A visual-only ghost keeps real scene geometry and PhysX state completely untouched until a single validated commit on `E`.
5. Each of the 5 rotated base points probes downward by `0.10 m` and requires an approved `PlacementSurface` (`DeskBig` or `DeskMat`) with upward normal (`dot >= 0.95`) and `maxY - minY <= 0.005 m` (`5 mm`). Hanging over the desk edge misses `DeskBig` (or exceeds `5 mm` by `750 mm`) and is rejected; straddling `DeskMat` (`3 mm <= 5 mm`) is accepted and elevates the object to `maxSupportY = 0.753 m` so it rests cleanly atop `DeskMat` with zero penetration.

### Concepts to Review Before Stage B

- `Camera.ViewportPointToRay`, `Physics.Raycast`, and `RaycastHit` fields.
- `MaterialPropertyBlock` with URP/Lit `_BaseColor` (and why `_EmissionColor` requires the `_EMISSION` shader keyword).
- uGUI `Canvas` (`Screen Space - Overlay`, `CanvasScaler`) and disabling `Raycast Target` on non-interactive HUD widgets.

---

## 10. Official References

- **Unity `6000.6` Official Documentation (Verified Against Local Installation `6000.6.3f1`):**
  - *`Ray` Struct Reference:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Ray.html
  - *`Camera.ViewportPointToRay`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Camera.ViewportPointToRay.html
  - *`Physics.Raycast`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.Raycast.html
  - *`Physics.RaycastNonAlloc`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.RaycastNonAlloc.html
  - *`RaycastHit` & `RaycastHit.transform`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/RaycastHit-transform.html
  - *`LayerMask` & `QueryTriggerInteraction`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/QueryTriggerInteraction.html
  - *`Physics.OverlapBoxNonAlloc`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.OverlapBoxNonAlloc.html
  - *`Physics.SyncTransforms`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.SyncTransforms.html
  - *Optimize Transform Value Syncing:* https://docs.unity3d.com/6000.6/Documentation/Manual/physics-optimization-cpu-transform-sync.html
  - *Move Static Colliders to Prevent Performance Issues:* https://docs.unity3d.com/6000.6/Documentation/Manual/physics-optimization-cpu-static-colliders.html
  - *Optimize Raycasts and Other Physics Queries:* https://docs.unity3d.com/6000.6/Documentation/Manual/physics-optimization-raycasts-queries.html
  - *Comparison of UI Systems in Unity (`6000.6`):* https://docs.unity3d.com/6000.6/Documentation/Manual/UI-system-compare.html
  - *`MaterialPropertyBlock`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/MaterialPropertyBlock.html
- **Project Internal References:**
  - [docs/specs/module3-spec.md](../../specs/module3-spec.md)
  - [docs/ARCHITECTURE.md](../../ARCHITECTURE.md)
  - [docs/research/module3/task5.2-single-room-environment.md](./task5.2-single-room-environment.md)
  - [docs/research/module3/task5.3-wasd-character-movement.md](./task5.3-wasd-character-movement.md)
  - [docs/research/module3/task5.4-mouse-look-camera-controls.md](./task5.4-mouse-look-camera-controls.md)
  - [docs/research/module3/task5.5-boxcollider-boundaries.md](./task5.5-boxcollider-boundaries.md)

---

## 11. Stage B Implementation & Code Walkthrough (Object Selection, Hover & Crosshair)

Stage B implements **selection, hover highlighting, and display-only crosshair/prompt feedback** without introducing object movement, rotation, placement validation, or ghost previews (reserved for Stage C).

### 11.1. Stage B Script Responsibilities & Execution Order

```text
Frame Update Execution Order on Player:
  [-10] MouseLook.Update()        -> Owns Cursor.lockState, Escape, left-click lock, yaw & clamped pitch
  [  0] PlayerMovement.Update()   -> Owns WASD locomotion & gravity via CharacterController.Move()
  [+10] PlayerInteraction.Update()-> Observes Cursor.lockState (read-only), casts center-screen ray from
                                     final same-frame Main Camera pose, updates hover/selection (E/Q),
                                     calls InteractableObject.ApplyHighlight()/ClearHighlight(),
                                     pushes state & text to InteractionHUD.UpdateDisplay()
```

| Script (`Assets/Scripts/`, `Prethesis.Module3`) | Lines | Stage B Responsibilities | Explicitly Excluded (Stage C) |
|---|---:|---|---|
| [InteractableObject.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractableObject.cs) | `466` | Furniture root marker, configurable `DisplayName` with `gameObject.name` fallback, cached active `Collider[]` and `Renderer` metadata, non-destructive `MaterialPropertyBlock` `_BaseColor` highlight across multi-material renderers while preserving pre-existing per-renderer and per-material overrides, automatic cleanup on `OnDisable`/`OnDestroy`. | Ghost preview spawning, local base-support footprint math, `Transform` movement/rotation. |
| [InteractionHUD.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractionHUD.cs) | `179` | Display-only uGUI controller (`Image` + legacy `Text`) supporting `Unlocked`, `Idle`, `Hovering`, and `Selected` crosshair colors and contextual prompts; defensively sets `raycastTarget = false`; skips redundant Canvas updates when state/text is unchanged. | Placement valid/invalid colors, rotation/placement prompt strings. |
| [PlayerInteraction.cs](../../../unity-projects/module3-game/Assets/Scripts/PlayerInteraction.cs) | `468` | `[DefaultExecutionOrder(10)]`; `Camera.ViewportPointToRay(0.5, 0.5, 0)`; `3.0 m` configurable reach; solid-occluder `LayerMask` (`~((1 << 2) | (1 << 5))`); `QueryTriggerInteraction.Ignore`; `GetComponentInParent<InteractableObject>()`; component-owned New Input System `E` (select) and `Q` (deselect) actions with full disposal; read-only cursor-lock/focus observation; clean reset on unlock, focus loss, disable, or destroy. | `R` rotation input, `PlacementSurface`, `PlacementValidator`, `Physics.SyncTransforms()`, Transform edits. |

### 11.2. Actual Code Walkthrough (Verified File & Line Ranges)

#### A. `InteractableObject.cs` (`466` lines)
- **Shader Property IDs & State (`L24–L65`):** Uses `Shader.PropertyToID("_BaseColor")` (URP Lit) with `"_Color"` fallback (`L33–L34`). `DisplayName` (`L55`) returns trimmed `displayName` or falls back to `gameObject.name`. Exposes `ColliderCount` (`L60`), `Colliders` (`L65`), and `OwnsCollider(Collider)` (`L109–L124`).
- **One-Time Caching (`Awake` `L76–L80`, `CacheColliders` `L267–L270`, `CacheRenderers` `L277–L306`):** Scans active child/root colliders and renderers once on load using `renderer.sharedMaterials` exclusively (never `renderer.materials`, avoiding runtime material cloning/leaks). Pre-allocates reusable `MaterialPropertyBlock` containers inside `RendererHighlightEntry` (`L436–L464`).
- **Non-Destructive Multi-Material Highlight (`ApplyHighlight` `L153–L219`, `CapturePreHighlightState` `L312–L352`, `ResolveBaselineColor` `L362–L410`, `CopyPropertyBlock` `L416–L430`):**
  - Snapshots pre-existing per-renderer and per-material blocks **once** upon entering highlighted state (`!isHighlighted`, `L165–L169`) so switching directly from Hover (cyan) to Selected (amber) always interpolates from the true original baseline color without compounding tint drift.
  - Respects Unity `6000.6` `Renderer.SetPropertyBlock(block, materialIndex)` precedence (*when both a per-renderer and per-material block exist, only the per-material block is used*): in `ResolveBaselineColor` (`L392–L409`), whenever a per-material block exists (`hasSlotBlock == true`) but does not contain the color property, the baseline color falls back **directly to `sharedMaterial.GetColor(colorPropertyId)`** rather than reading `rendererBlock`; only when no per-material block exists does it check `rendererBlock` before falling back to the shared material. Similarly, `ApplyHighlight` seeds `WorkingBlock` from the slot's existing block if present, else from any pre-existing per-renderer block (`L189–L203`), and blends `Color.Lerp(baseline, tintColor, clampedStrength)` while preserving original alpha (`L209–L212`).
- **Lossless Restoration & Lifecycle Cleanup (`ClearHighlight` `L230–L262`, `OnDisable` `L87–L90`, `OnDestroy` `L97–L100`):** Restores each slot's saved per-material block if one existed before highlight, or passes `SetPropertyBlock(null, slotIndex)` so temporary blocks are completely removed (resuming any pre-existing per-renderer block and SRP Batcher compatibility).

#### B. `InteractionHUD.cs` (`179` lines)
- **Visual States (`InteractionVisualState` enum `L10–L23`):** Explicit `Unlocked`, `Idle`, `Hovering`, and `Selected` states matching actual Stage B capabilities.
- **Validation & Defensive Non-Interactivity (`Awake` `L80–L110`):** Logs clear warnings if `crosshairImage` or `promptText` is missing (never throws `NullReferenceException`), forces `raycastTarget = false` on both graphics, and initializes cleanly to `Unlocked`.
- **State-Driven Updates (`UpdateDisplay` `L120–L158`, `ResolveCrosshairColor` `L163–L177`):** Early-returns when state and prompt text are unchanged (`L124–L129`), updates crosshair color, sets `promptText.text`, and toggles `promptContainer` (or `promptText.gameObject` when no container is wired) so empty prompts leave no visible UI clutter.

#### C. `PlayerInteraction.cs` (`468` lines)
- **Attributes, Constants & Serialized Fields (`L30–L82`):** `[DisallowMultipleComponent]` + `[DefaultExecutionOrder(10)]`; `ViewportCenter = (0.5, 0.5, 0)` (`L36`); `DefaultSolidRaycastMask = ~((1 << 2) | (1 << 5))` (`L45`) explicitly keeping Layer `0 (Default)` walls and furniture as solid occluders; `maxInteractionDistance = 3.0f` (`L56`).
- **Lifecycle & Input Ownership (`Awake` `L104–L114`, `Start` `L120–L128`, `OnEnable` `L134–L143`, `OnDisable` `L150–L156`, `OnDestroy` `L163–L173`, `OnApplicationFocus` `L182–L188`, `InitializeInputActions` `L415–L426`):** Creates owned `<Keyboard>/e` (`InteractSelect`) and `<Keyboard>/q` (`InteractCancel`) button actions, enables/disables them with component state, disposes them in `OnDestroy()`, and clears selection/hover on disable, destroy, or focus loss—never touching `Cursor.lockState`, `Cursor.visible`, or `<Keyboard>/escape`.
- **Per-Frame Update & Occluded Raycast (`Update` `L214–L266`, `EvaluateCenterScreenHover` `L286–L326`, `SetHoveredObject` `L332–L343`, `SelectObject` `L349–L363`, `ClearHover`/`ClearSelection`/`ResetInteractionState` `L368–L397`):**
  1. Checks `Application.isFocused && Cursor.lockState == CursorLockMode.Locked` (`L223–L230`); if unlocked, resets highlights and displays `"Click to lock cursor"`.
  2. Reads edge-triggered `cancelAction.WasPressedThisFrame()` (`Q`) and `selectAction.WasPressedThisFrame()` (`E`) once (`L233–L234`).
  3. While `selectedObject != null` (`L237–L260`): maintains selected amber highlight and accurate Stage B prompt (`"Selected: <Name>  |  [Q] Deselect"`) without modifying the object's `Transform`. Pressing `Q` clears selection immediately and refreshes hover without permitting same-frame re-selection.
  4. When unselected (`L264`, `L286–L326`): constructs `playerCamera.ViewportPointToRay(ViewportCenter)`, executes `Physics.Raycast(centerRay, out hit, maxInteractionDistance, raycastLayerMask, QueryTriggerInteraction.Ignore)`, resolves `hit.collider.GetComponentInParent<InteractableObject>()`, updates hover highlight (`"[E] Select <Name>"`), and selects on `E`.

### 11.3. Agent-Executed Static Verification Results (Stage B Pre-Unity Check)

Verified directly by the AI agent via non-mutating Python AST/syntax inspection on `2026-12-22`:
- **Balanced Syntax:** `InteractableObject.cs` (`50/50` braces, `88/88` parens), `InteractionHUD.cs` (`16/16` braces, `34/34` parens), `PlayerInteraction.cs` (`45/45` braces, `109/109` parens).
- **Strict Scope & API Audit:** Zero legacy `UnityEngine.Input` calls, zero `Cursor.lockState`/`Cursor.visible` mutations, zero `renderer.materials` cloning, zero runtime `Shader.Find()`, zero `Transform` movement/rotation mutations, zero `<Keyboard>/escape` or Stage C `<Keyboard>/r` bindings, and zero premature Stage C types (`PlacementValidator`, `PlacementSurface`, `Physics.SyncTransforms`).
- **Unity `6000.6.3f1` API Match:** Confirmed `Renderer.GetPropertyBlock(block, int)`, `Renderer.SetPropertyBlock(block, int)`, `MaterialPropertyBlock.isEmpty`, `MaterialPropertyBlock.HasColor(int)`, `Camera.ViewportPointToRay(Vector3)`, `Physics.Raycast`, and `QueryTriggerInteraction.Ignore` against local Unity `6000.6.3f1` documentation.
- **Attribution Boundary:** The AI agent did **not** run Unity Editor. C# compilation inside Unity `6000.6.3f1`, `.cs.meta` generation, manual scene/prefab wiring, and Play Mode verification remain **pending student execution**.

---

## 12. Stage B Manual Unity Editor Setup Instructions (Mug Pilot Only)

> **Stop Point:** Configure **`Mug.prefab` ONLY** as the manual pilot first and verify all Stage B tests before expanding `InteractableObject` to `Keyboard.prefab` and `WirelessMouse.prefab`. Do **not** edit `.unity` or `.prefab` YAML manually.

### Step 1 — Verify Clean C# Compilation
1. Open `unity-projects/module3-game/` in **Unity Editor `6000.6.3f1`** with `Assets/Scenes/Module3Scene.unity` loaded.
2. Wait for automatic script compilation to complete (Unity generates `.cs.meta` files for `InteractableObject.cs`, `InteractionHUD.cs`, and `PlayerInteraction.cs`).
3. Open **Console** (`Window → General → Console`) and confirm **0 Errors** and **0 Warnings**.

### Step 2 — Create Display-Only `InteractionCanvas` & Configure `CanvasScaler`
1. Right-click empty space in **Hierarchy** → **UI → Canvas** → rename the new root GameObject to **`InteractionCanvas`**.
2. **Important (Display-Only HUD):** If Unity automatically created an **`EventSystem`** GameObject in the Hierarchy alongside the Canvas, select **`EventSystem`** and **Delete** it (`Delete` key). *(Our HUD has zero clickable buttons, so no EventSystem is needed and removing it guarantees zero pointer interference with `MouseLook`.)*
3. Select **`InteractionCanvas`** in Hierarchy and configure in **Inspector**:
   - **Canvas:**
     - `Render Mode`: **`Screen Space - Overlay`**
     - `Sort Order`: **`0`**
   - **Canvas Scaler:**
     - `UI Scale Mode`: **`Scale With Screen Size`**
     - `Reference Resolution`: **`X = 1920`, `Y = 1080`**
     - `Screen Match Mode`: **`Match Width Or Height`**
     - `Match`: **`0.5`**
   - **Graphic Raycaster:** Click the three-dot menu on **Graphic Raycaster** → **Remove Component** (display-only HUD needs no UI raycasting).

### Step 3 — Create the Centered `Crosshair`
1. Right-click **`InteractionCanvas`** in Hierarchy → **UI → Image** → rename to **`Crosshair`**.
2. Select **`Crosshair`** and configure in **Inspector**:
   - **Rect Transform:**
     - Click the Anchor Preset square (top-left of Rect Transform) → select **middle / center** (`Min (0.5, 0.5)`, `Max (0.5, 0.5)`, `Pivot (0.5, 0.5)`).
     - `Pos X`: **`0`**, `Pos Y`: **`0`**, `Pos Z`: **`0`**
     - `Width`: **`8`**, `Height`: **`8`**
   - **Image:**
     - `Source Image`: **`None`** (or built-in `Knob` if you prefer a circular dot; `None` renders a crisp centered square pixel reticle).
     - `Color`: **`#FFFFFF`** (`R=255, G=255, B=255, A=217`).
     - **`Raycast Target`:** **Unchecked (`false`)**.

### Step 4 — Create the Contextual `PromptPanel` & `PromptText`
1. Right-click **`InteractionCanvas`** → **UI → Image** → rename to **`PromptPanel`**.
2. Select **`PromptPanel`** and configure in **Inspector**:
   - **Rect Transform:**
     - Anchor Preset: **bottom / center** (`Min (0.5, 0)`, `Max (0.5, 0)`, `Pivot (0.5, 0.5)`).
     - `Pos X`: **`0`**, `Pos Y`: **`72`**, `Pos Z`: **`0`**
     - `Width`: **`540`**, `Height`: **`44`**
   - **Image:**
     - `Color`: **`#14181F`** with Alpha **`190`** (`R=20, G=24, B=31, A=190`) for clear readability over both light and dark surfaces.
     - **`Raycast Target`:** **Unchecked (`false`)**.
3. Right-click **`PromptPanel`** → **UI → Legacy → Text** → rename to **`PromptText`**.
   - *(Note: Choose **UI → Legacy → Text**, NOT `Text - TextMeshPro`, so Unity does not prompt to import TMP Essential Resources.)*
4. Select **`PromptText`** and configure in **Inspector**:
   - **Rect Transform:**
     - Anchor Preset: **stretch / stretch** (`Alt+Shift`-click bottom-right stretch preset so `Left=12, Right=12, Top=4, Bottom=4`).
   - **Text:**
     - `Text`: *(leave empty or placeholder `"Click to lock cursor"`)*
     - `Font`: **`LegacyRuntime`** (built-in Unity default).
     - `Font Size`: **`22`**
     - `Alignment`: **Middle Center**
     - `Horizontal Overflow`: **`Overflow`**, `Vertical Overflow`: **`Overflow`**
     - `Color`: **`#FFFFFF`** (`R=255, G=255, B=255, A=255`)
     - **`Raycast Target`:** **Unchecked (`false`)**.

### Step 5 — Attach & Wire `InteractionHUD`
1. Select **`InteractionCanvas`** in Hierarchy → **Add Component** → search and add **`InteractionHUD`**.
2. Wire its serialized references in **Inspector**:
   - `Crosshair Image`: drag **`Crosshair`**
   - `Prompt Text`: drag **`PromptText`**
   - `Prompt Container`: drag **`PromptPanel`**
3. Confirm default **Crosshair State Colors** (or adjust if desired):
   - `Unlocked Crosshair Color`: light gray `(0.75, 0.75, 0.75, 0.45)`
   - `Idle Crosshair Color`: white `(1.0, 1.0, 1.0, 0.85)`
   - `Hover Crosshair Color`: cyan `(0.30, 0.82, 1.0, 1.0)`
   - `Selected Crosshair Color`: amber `(1.0, 0.80, 0.25, 1.0)`

### Step 6 — Attach & Wire `PlayerInteraction` on `Player`
1. Select **`Player`** root in Hierarchy (confirm `CharacterController`, `PlayerMovement`, and `MouseLook` remain intact).
2. Click **Add Component** → search and add **`PlayerInteraction`**.
3. Wire its serialized references and verify defaults in **Inspector**:
   - `Player Camera`: drag child **`Main Camera`** (from `Player → Main Camera`)
   - `Interaction HUD`: drag **`InteractionCanvas`**
   - `Max Interaction Distance`: **`3`** (`3.0 m`)
   - `Raycast Layer Mask`: **`Default`, `TransparentFX`, `Water`** (everything except `Ignore Raycast` and `UI`; matches default `-37`)
   - `Hover Tint Color`: cyan `(0.30, 0.82, 1.0, 1.0)`, `Hover Tint Strength`: **`0.35`**
   - `Selected Tint Color`: amber `(1.0, 0.80, 0.25, 1.0)`, `Selected Tint Strength`: **`0.45`**

### Step 7 — Manual Pilot: Add `InteractableObject` to `Mug.prefab`
1. In **Project**, navigate to `Assets/Prefabs/Furniture/` and double-click **`Mug.prefab`** to open **Prefab Mode**.
2. Select root **`Mug`** in Hierarchy (confirm `MeshFilter`, `MeshRenderer` with `M_Office_WhiteMatte`, and Task 5.5 `BoxCollider` `Center (0, 0.0427, 0)`, `Size (0.0874, 0.0854, 0.1163)` are unchanged).
3. Click **Add Component** → search and add **`InteractableObject`**.
4. Under `Interactable Object → Identity`, leave `Display Name` blank (auto-uses `"Mug"`) or type **`Mug`**.
5. Save the prefab (`Ctrl+S`), click **`<`** to exit Prefab Mode back to `Module3Scene`.
6. In `Module3Scene` Hierarchy, select `FurnitureRoot → Mug` and verify `InteractableObject` propagated automatically (non-bold inherited component) while `Position (-0.82, 0.75, 2.16)` and `Rotation (0, 0, 0)` stayed unchanged.
7. Save `Module3Scene.unity` (`Ctrl+S`), clear **Console**, and execute the Stage B Play Mode verification tests below.

---

## 13. Stage B Verification Results, Repository Audit & Final Acceptance (`2026-12-22`)

> **Verification Attribution Policy (`AGENTS.md` §4.4 & §6.5):** Student-observed Unity Editor `6000.6.3f1` runtime results are strictly separated from independent agent-verified repository, script, YAML, prefab, and `.meta` checks. The AI agent did **not** execute Unity Editor or run Play Mode.

### 13.1. Student-Observed Unity Editor & Play Mode Results (`6000.6.3f1`)

*(Executed and observed manually by the student in Unity Editor `6000.6.3f1`; not independently run by the AI agent.)*

- **Manual Wiring Completed:** Student created the display-only `InteractionCanvas` (`Crosshair`, `PromptPanel`, `PromptText`, no `GraphicRaycaster` or `EventSystem`), wired `InteractionHUD` and `PlayerInteraction` on `Player`, verified the `Mug.prefab` manual pilot first, and then expanded `InteractableObject` in Prefab Mode to `Keyboard.prefab` (`"Keyboard"`) and `WirelessMouse.prefab` (`"Wireless Mouse"`).
- **Mug Pilot Verification (`TC-5.6-B01`–`TC-5.6-B08`):** All Mug pilot tests passed cleanly (clean C# compilation with `0` errors/`0` warnings, centered crosshair, unlocked prompt, hover cyan tint and lossless matte-white restoration, `E` amber selection without Transform mutation, `Q` deselection returning to cyan hover while aimed or matte white when looking away, `3.0 m` near-plane reach cutoff, occlusion blocking, `Escape`/focus-loss cleanup, and baseline navigation/collision regression).
- **Stage B.2 Multi-Object Expansion Results (8/8 Criteria Passed):**
  1. `Keyboard` hover highlighting and contextual prompt (`"[E] Select Keyboard"`) functioned as expected.
  2. `WirelessMouse` hover highlighting and contextual prompt (`"[E] Select Wireless Mouse"`) functioned as expected.
  3. Switching hover across `Mug`, `Keyboard`, and `WirelessMouse` cleanly restored each previously hovered object's original appearance.
  4. Pressing `E` selected the targeted object with amber feedback and preserved selection when looking away.
  5. Pressing `Q` deselected cleanly and refreshed the appropriate hover or idle state.
  6. Sequentially selecting different objects produced zero residual highlights and never allowed multiple simultaneous selections.
  7. Fixed and unconfigured furniture (`DeskBig`, `DeskMat`, `Monitor`, `DesktopPC`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`, `OfficeChair`, and room slabs) could not be highlighted or selected.
  8. Existing WASD locomotion, MouseLook (`0.12`), collision boundaries, `0.05 m` near-plane wall rendering, cursor lock/unlock, and `Escape` continued to work normally with **0 Console errors and 0 warnings**.
- **Visual Acceptance:** Student approved the current crosshair geometry, HUD layout, highlight colors, and interaction feel; these accepted serialized settings are locked in and preserved for Stage C.

### 13.2. Independent Agent Repository, Script, Scene & Prefab Audit (`2026-12-22`)

*(Verified directly by the AI agent against files on disk, `.meta` GUIDs, scene/prefab YAML, and Git CLI.)*

- **Git Scope & Baseline Preservation:**
  - Branch `feature/phase5-module3-webgame`, HEAD `f23b4e2` (`feat(module3): configure and verify BoxCollider boundaries`).
  - Only Stage B files changed/created: `TASKS.md` (Task 5.6 `[/]`), `docs/research/module3/task5.6-raycast-object-interaction.md`, three scripts + Unity-generated `.cs.meta` files (`InteractableObject.cs`, `InteractionHUD.cs`, `PlayerInteraction.cs`), `Module3Scene.unity` (`+360/-0` lines), and three furniture prefabs (`Mug.prefab`, `Keyboard.prefab`, `WirelessMouse.prefab`, `+16/-0` lines each).
  - Zero edits to `PlayerMovement.cs`, `MouseLook.cs`, `InputSystem_Actions.inputactions`, `ProjectSettings/*.asset`, the other 7 furniture prefabs, materials, Modules 1/2/4, Web Portal files, or `.github/workflows/deploy-pages.yml`.
- **C# Script & Precedence Verification:**
  - Confirmed namespace `Prethesis.Module3`, `[DefaultExecutionOrder(10)]` on `PlayerInteraction`, `Camera.ViewportPointToRay(ViewportCenter)`, `3.0 m` reach, solid-occluder `LayerMask`, `QueryTriggerInteraction.Ignore`, `GetComponentInParent<InteractableObject>()`, exclusive selection with `E`/`Q` New Input System actions and full `Dispose()` cleanup, read-only cursor-lock/focus observation, zero Transform mutations, and zero shared-material mutations or `renderer.materials` leaks.
  - **Rechecked `MaterialPropertyBlock` Precedence Correction (`InteractableObject.cs` `L362–L410`, specifically `L392–L409`):** Confirmed present and accurate—when `hasSlotBlock == true` and `!slotBlock.HasColor(colorPropertyId)`, `ResolveBaselineColor()` falls back directly to `sharedMaterial.GetColor(colorPropertyId)` rather than reading `rendererBlock`, matching Unity `6000.6` `Renderer.SetPropertyBlock(block, materialIndex)` precedence.
- **Serialized `Module3Scene.unity` Audit (`+360/-0` lines, zero baseline deletions):**
  - `SceneRoots`: `RoomRoot`, `Lighting`, `FurnitureRoot`, `Player`, `InteractionCanvas`.
  - `Player` (`&1898920104`): exactly **1** enabled `PlayerInteraction` (`&1898920109`, `guid: 17ced4f6439b53542a4b02e97b4dd9d2`), `playerCamera: {fileID: 961739752}` (`Main Camera`), `interactionHUD: {fileID: 1033478184}` (`InteractionCanvas.InteractionHUD`), `maxInteractionDistance: 3`, `raycastLayerMask.m_Bits: 19` (`Default | TransparentFX | Water`, excluding `Ignore Raycast` and `UI`), hover cyan `(0.3, 0.82, 1, 1)` at `0.35`, selected amber `(1, 0.8, 0.25, 1)` at `0.45`.
  - `InteractionCanvas`: `Canvas` (`RenderMode = 0` Screen Space - Overlay, `SortOrder = 0`), `CanvasScaler` (`Scale With Screen Size`, `1920 × 1080`, `Match = 0.5`), `InteractionHUD` (`&1033478184`, `guid: 9b47df80f50783e47b20f48aeb4b44ab`) wired cleanly to `Crosshair` (`&1778041268`, centered `8 × 8`, `m_RaycastTarget: 0`), `PromptPanel` (`&613819759`, bottom-center `Pos (0, 72)`, `540 × 44`, `#14181F` alpha `190`, `m_RaycastTarget: 0`), and `PromptText` (`&1375351946`, stretch-stretch padding `12/4`, built-in `LegacyRuntime` `fileID: 10102`, `Font Size 22`, Middle Center, Overflow/Overflow, White, `m_RaycastTarget: 0`).
  - Confirmed **0 `GraphicRaycaster`**, **0 `EventSystem`**, **0 `InputSystemUIInputModule`**.
  - Confirmed full Task 5.5 preservation: `Main Camera` `near clip plane: 0.05` / `far: 1000` / `FOV: 60`, `CharacterController = 1`, `Rigidbody = 0`, `PlayerMovement` (`moveSpeed: 2`), `MouseLook` (`mouseSensitivity: 0.12`, `minPitch: -80`, `maxPitch: 80`), `6` architectural `BoxCollider`s, and `11` intact furniture `PrefabInstance`s (`DeskMat`'s `M_Room_DeskMat` override preserved; `m_AddedComponents: []` on all 11 instances confirming clean prefab inheritance).
- **Serialized Furniture Prefab & Metadata Audit (`10/10` prefabs, `81/81` `.meta` paired):**
  - Exactly **3** prefabs carry **1** enabled root `InteractableObject` (`guid: 64f076e60263542488adc346e6a4af80`):
    - `Mug.prefab`: `displayName: Mug` (`+16/-0` lines, FBX link & `BoxCollider` intact).
    - `Keyboard.prefab`: `displayName: Keyboard` (`+16/-0` lines, FBX link & `BoxCollider` intact).
    - `WirelessMouse.prefab`: `displayName: Wireless Mouse` (`+16/-0` lines, FBX link & `BoxCollider` intact).
  - All other **7** furniture prefabs (`DeskBig`, `DeskMat`, `DesktopPC`, `LampArchitect`, `Monitor`, `OfficeChair`, `SpeakerDesktop`): `0` `InteractableObject`s, `0` `Rigidbody`s, `0` modifications.
  - Total unique prefab `BoxCollider`s: **`24/24`** → **`25/25`** scene furniture `BoxCollider`s + **`6/6`** architectural `BoxCollider`s = **`31/31`** total scene `BoxCollider`s.
  - Unity `Assets/` metadata integrity: **`81/81`** non-`.meta` items paired (**`0` missing `.meta`**, **`0` orphan `.meta`**, **`0` nested `.git`**).

### 13.3. Final Stage B Acceptance Checklist (PASS)

| Test ID | Target Scope | Verified Evidence | Verification Attribution | Status |
|---|---|---|---|---|
| **TC-5.6-B01** | Compilation, `.meta` Pairing & Scene/Prefab Wiring | `0` Console errors/warnings; `81/81` `.meta` paired; exact `InteractionCanvas`, `PlayerInteraction`, and 3 prefab `InteractableObject`s (`Mug`, `Keyboard`, `Wireless Mouse`); `0` `GraphicRaycaster`/`EventSystem`. | Student-observed Unity Console; Agent-verified YAML, prefabs & `.meta` | **PASS** |
| **TC-5.6-B02** | Centered Crosshair & Unlocked Prompt | Centered gray crosshair and `"Click to lock cursor"` prompt at start; `E`/`Q` ignored while unlocked. | Student-observed Play Mode; Agent-verified `InteractionCanvas` & `PlayerInteraction.cs` | **PASS** |
| **TC-5.6-B03** | Multi-Object Hover Highlight & Restoration (`Mug`, `Keyboard`, `WirelessMouse`) | Cyan hover tint and exact contextual prompts (`Mug`, `Keyboard`, `Wireless Mouse`); switching targets or looking away restores original appearance cleanly with zero residual tint. | Student-observed Play Mode; Agent-verified `InteractableObject.cs` precedence logic | **PASS** |
| **TC-5.6-B04** | Exclusive Select (`E`) & Deselect (`Q`) without Transform Mutation | `E` applies amber selection and persists when looking away; `Q` returns to cyan hover when aimed or original appearance when untargeted; sequential selections never overlap or leave residual tint; zero Transform edits. | Student-observed Play Mode; Agent-verified `PlayerInteraction.cs` | **PASS** |
| **TC-5.6-B05** | `3.0 m` Reach & Near-Plane Origin Enforcement | Out-of-reach from spawn; hover engages accurately at `3.0 m` from camera near plane (`maxInteractionDistance = 3`). | Student-observed Play Mode; Agent-verified `Module3Scene.unity` & `PlayerInteraction.cs` | **PASS** |
| **TC-5.6-B06** | Occlusion Prevention & Fixed Furniture Immunity | Solid occluders block selection behind them; unconfigured/fixed furniture (`DeskBig`, `DeskMat`, `Monitor`, `DesktopPC`, `SpeakerLeft`/`Right`, `LampArchitect`, `OfficeChair`, walls) cannot be selected. | Student-observed Play Mode; Agent-verified `raycastLayerMask.m_Bits: 19` & 7 untouched prefabs | **PASS** |
| **TC-5.6-B07** | `Escape` & Focus-Loss Cleanup | `Escape` and window focus loss clear highlights/selection cleanly without breaking `MouseLook` lock/unlock lifecycle. | Student-observed Play Mode; Agent-verified `OnApplicationFocus`/`OnDisable` cleanup | **PASS** |
| **TC-5.6-B08** | Tasks 5.3–5.5 Regression, Console & Scope Isolation | WASD (`2 m/s`), MouseLook (`0.12`), `31` `BoxCollider`s (`25` furniture + `6` arch), `1` `CharacterController`, `0` `Rigidbody`s, `Near = 0.05 m`, `0` Console errors/warnings, strict module/portal isolation. | Student-observed Play Mode & Console; Agent-verified `git diff` & YAML | **PASS** |

**Stage B Final Verdict:** **PASS** *(Task 5.6 remains **`[/]`** in `TASKS.md` pending Stage C and Stage D).*

---

## 14. Stage B Known Limitations, Stage C Readiness Assessment, Experiments & Knowledge Check

### 14.1. Known Stage B Limitations (Intentional Scope Boundaries)
1. **Selection & Visual Feedback Only (No Manipulation Yet):** Pressing `E` enters a verified `Selected` state without moving, rotating, spawning a ghost preview, or committing a new placement—all spatial manipulation and placement validation remain reserved for **Stage C**.
2. **Partial Interactive Set Wired:** Only `Mug`, `Keyboard`, and `WirelessMouse` currently have `InteractableObject` attached; expanding to `SpeakerDesktop.prefab` (`SpeakerLeft` & `SpeakerRight`) and `LampArchitect.prefab` (multi-collider rotated OBB + non-central pivot test) is scheduled for **Stage C**.
3. **Serialized `raycastLayerMask` Note (`m_Bits = 19`):** Unity serialized the Inspector selection (`Default`, `TransparentFX`, `Water`) as `m_Bits = 19`. This accurately covers all existing scene geometry (Layer `0: Default`) while excluding `Ignore Raycast` and `UI`, though if custom user physics layers are ever added in `TagManager.asset`, those bits would need to be enabled on `PlayerInteraction`.
4. **Desktop Editor Verification Only:** All Stage B runtime observations are qualitative desktop Unity Editor `6000.6.3f1` Play Mode checks; WebGL build export, browser Pointer Lock, iframe keyboard focus, and HUD scaling across browser viewports remain deferred to **Tasks 5.7–5.9**.

### 14.2. Readiness Assessment for Stage C (Object Movement, Rotation & Placement Validation)

**Assessment: READY.** Stage B establishes a clean, audited, regression-free foundation for Stage C:
- **Verified Raycast & Input Pipeline:** Execution ordering (`MouseLook -10` → `PlayerMovement 0` → `PlayerInteraction +10`), `Camera.ViewportPointToRay(0.5, 0.5, 0)`, solid-occluder raycasting, `QueryTriggerInteraction.Ignore`, `GetComponentInParent<InteractableObject>()`, and read-only cursor-lock observation are verified in Play Mode.
- **Verified Non-Destructive Visual & HUD Infrastructure:** `InteractableObject` multi-material `MaterialPropertyBlock` highlighting (including the exact per-material precedence fallback) and the accepted display-only `InteractionCanvas` / `InteractionHUD` settings require only additive Stage C states (`ValidPlacement`, `InvalidPlacement`) without disturbing existing layout or colors.
- **Locked Stage C Design Requirements:** All five technical refinements from Section 5.3 (exact rotated tabletop-local containment, 2D SAT partial `DeskMat` intersection, explicit `RaycastNonAlloc`/`OverlapBoxNonAlloc` buffer-saturation retry/fail-closed handling, conservative unshrunk non-support obstacle overlap vs. bottom-face support contact tolerance, and separated `TC-5.6-07a`/`07b` sync verification) are documented and ready to implement cleanly in `PlacementSurface.cs`, `PlacementValidator.cs`, and additive extensions to `InteractableObject.cs`, `InteractionHUD.cs`, and `PlayerInteraction.cs`.

### 14.3. Optional Safe Hands-on Experiments (Student Exploration in Play Mode)
*(Play Mode Inspector adjustments automatically revert when exiting Play Mode.)*
1. **Live Reach Tuning:** While standing at Spawn (`~3.84 m` from `Mug`) in Play Mode, temporarily change `PlayerInteraction → Max Interaction Distance` from `3` to `5`, aim at `Mug` to verify hover activates at `3.84 m`, then reset to `3` to observe immediate range cutoff.
2. **Shared Material Asset Integrity Check:** While hovering or selecting `Mug` (tinted cyan/amber), inspect `Assets/Materials/OfficePack/M_Office_WhiteMatte.mat` and `DeskBig`'s white legs in Game View. Confirm `DeskBig`'s white legs stay pure white (proving `MaterialPropertyBlock` isolates the tint strictly to `Mug` without mutating the shared material asset).
3. **Occlusion Layer Mask Experiment:** Temporarily inspect `PlayerInteraction → Raycast Layer Mask` in the Inspector to observe how keeping `Default` enabled ensures `OfficeChair`, `Monitor`, and `DeskBig` naturally block selection rays.

### 14.4. Stage B Knowledge Check

#### Conceptual Questions
1. Why does `InteractableObject.cs` use `renderer.sharedMaterials` and `MaterialPropertyBlock` instead of modifying `renderer.materials[i].color` directly?
2. According to Unity `6000.6` documentation, what happens if a `Renderer` already has a per-renderer `MaterialPropertyBlock` and a script calls `renderer.SetPropertyBlock(block, materialIndex)` for a specific material slot—and how does `InteractableObject.cs` preserve existing overrides?
3. Why does `PlayerInteraction.cs` declare `[DefaultExecutionOrder(10)]` when `MouseLook.cs` uses `-10` and `PlayerMovement.cs` uses `0`?
4. Why is the actual effective eye-to-target reach of `Camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))` with `maxInteractionDistance = 3.0f` approximately `3.05 m` from the camera position in `Module3Scene`?
5. Why did we remove `GraphicRaycaster` and omit `EventSystem` on `InteractionCanvas` in Stage B?

#### Separate Answer Key
1. Reading `renderer.materials` silently clones every material on the heap (risking memory leaks if not manually destroyed), while editing `sharedMaterials` mutates the project's shared `.mat` asset across every object using it (e.g., tinting `Mug` would also tint `DeskBig`'s white legs). `MaterialPropertyBlock` overrides `_BaseColor` per renderer/slot with zero material cloning and zero asset mutation.
2. Unity `6000.6` states that when both a per-renderer and per-material block exist, **only the per-material block is used**. Accordingly, `InteractableObject.ResolveBaselineColor()` falls back directly to the shared material's color whenever a per-material block exists without the color property (never reading the ignored per-renderer block), and only reads the per-renderer block when no per-material block exists. `InteractableObject` snapshots both blocks before highlighting, seeds the temporary per-material `WorkingBlock` from the active pre-existing block so unrelated shader overrides remain active during highlight, and restores saved slot blocks or passes `null` on `ClearHighlight()` so the original per-renderer block resumes cleanly.
3. Execution order `-10 → 0 → +10` guarantees `MouseLook` updates camera orientation/cursor lock first, `PlayerMovement` moves `Player` and `Main Camera` second, and `PlayerInteraction` casts its ray third from the **final same-frame camera pose**, eliminating 1-frame crosshair lag without modifying `MouseLook.cs` or `PlayerMovement.cs`.
4. `Camera.ViewportPointToRay` places `ray.origin` on the camera's **near clipping plane**, which sits `0.05 m` ahead of `Main Camera`'s world position in `Module3Scene` (`near clip plane = 0.05`). Adding `maxInteractionDistance = 3.00 m` from that origin reaches `0.05 + 3.00 = 3.05 m` from the camera eye.
5. `InteractionCanvas` is strictly display-only (crosshair + prompt text, zero buttons). Omitting `GraphicRaycaster` and `EventSystem` (and disabling `Raycast Target` on the `Image` and `Text`) eliminates unnecessary UI raycast overhead and guarantees the HUD can never intercept left-clicks intended for `MouseLook`'s cursor locking.

---

## 15. Stage C.1 Implementation & Code Walkthrough (Object Manipulation & Validated Placement)

Stage C.1 implements the complete interactive manipulation pipeline (**pickup → collider-free visual ghost preview → aim-driven candidate translation → `45°` Y-axis rotation → validated placement confirmation with single `Physics.SyncTransforms()` → safe cancellation**), incorporating all five approved Section 5.3 refinements while preserving Stage B's accepted highlight behavior, HUD settings, and `MouseLook`/`PlayerMovement` baseline.

### 15.1. Stage C.1 Script Responsibilities & State Flow

| Script (`Assets/Scripts/`, `Prethesis.Module3`) | Lines | Stage C.1 Role | Key Safety Guarantees |
|---|---:|---|---|
| [PlacementSurface.cs](../../../unity-projects/module3-game/Assets/Scripts/PlacementSurface.cs) *(new)* | `224` | `[RequireComponent(typeof(BoxCollider))]` marker on `DeskBig/Colliders/Col_Tabletop` (`isOverlaySurface = false`) and `DeskMat` (`isOverlaySurface = true`); static `ActiveSurfaces` registry; exact `GetTopSurfaceY()`, `ContainsWorldPointXZ()`, and `GetWorldHorizontalRect()`. | Zero custom layers or `TagManager.asset` edits; scale-aware local-space containment without hardcoded world coordinates. |
| [PlacementValidator.cs](../../../unity-projects/module3-game/Assets/Scripts/PlacementValidator.cs) *(new)* | `774` | Plain C# helper owned by `PlayerInteraction`: occlusion-safe nearest-hit raycast, pivot/rotation-aware pose, conservative exact 2D SAT `DeskMat` intersection (`+1e-5 m` separation margin), exact un-inset tabletop-local 4-corner containment (`0.001 m`), 5-point downward support verification enforcing the approved `0.005 m` (`5 mm`) height-delta limit, and full unshrunk OBB `OverlapBoxNonAlloc` checks. | Explicit `RaycastNonAlloc`/`OverlapBoxNonAlloc` buffer expansion (`16/32 -> 128`) with fail-closed saturation guard; **0 m shrink** for non-support obstacles; `0.002 m` tolerance strictly for support-surface bottom contact & vertical raycast precision. |
| [InteractableObject.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractableObject.cs) *(extended)* | `726` | Preserves Stage B `MaterialPropertyBlock` precedence fix; adds `canRotate`, one-time precomputation of root-relative `LocalBoxColliderInfo[]` and bottom base-support footprint (`LocalBottomY`, `LocalSupportCenterXZ`, `LocalSupportHalfExtentsXZ`), plus `CreatePlacementPreview()` (returns `null` if material is missing or zero active mesh renderers exist) and `ApplyPreviewMaterial()`. | Ghost preview contains **only** `MeshFilter` + `MeshRenderer` (`ShadowCastingMode.Off`, `receiveShadows = false`)—zero colliders, zero Rigidbodies, zero scripts, zero material cloning, and never returns an empty invisible ghost. |
| [InteractionHUD.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractionHUD.cs) *(extended)* | `180` | Preserves all Stage B fields and colors; appends `ValidPlacement` (green) and `InvalidPlacement` (red) enum states and crosshair colors. | Zero breaking changes to serialized Stage B scene references or `540 × 44` `PromptPanel` layout. |
| [PlayerInteraction.cs](../../../unity-projects/module3-game/Assets/Scripts/PlayerInteraction.cs) *(extended)* | `799` | `[DefaultExecutionOrder(10)]`; owns `E` (pick up/confirm), `R` (`+45°` yaw), `Q` (cancel); deterministic precedence (`Q > R > E`); prevents same-frame pickup+placement; commits valid `Transform` atomically + calls `Physics.SyncTransforms()` **once**; includes opt-in `TC-5.6-07a` same-frame diagnostic; tracks explicit `isHoldingObject` + `HasUsablePreview()` lifecycle guards to prevent orphaned ghosts or invisible placements if either the held object or preview is destroyed/disabled. | Original object stays visible & stationary until valid `E` commit; preview hidden in empty space, red on invalid physical surfaces; failed preview creation blocks entry into Holding; never touches `Cursor.lockState` or `Escape`. |

```mermaid
stateDiagram-v2
    [*] --> Unlocked : Start() / Cursor Unlocked
    Unlocked --> Idle : Focused & CursorLockMode.Locked
    Idle --> Hovering : Closest unobstructed hit <= 3.0m is InteractableObject
    Hovering --> Idle : Miss / occluded / out of range
    Hovering --> HoldingValid : [E] Pickup (if initial pose valid; no same-frame confirm)
    Hovering --> HoldingInvalid : [E] Pickup (if initial pose invalid; no same-frame confirm)
    HoldingValid --> HoldingInvalid : Aim moves to air / invalid surface / edge / obstacle
    HoldingInvalid --> HoldingValid : Aim or [R] 45 deg yaw reaches valid pose
    HoldingValid --> HoldingValid : [R] +45 deg yaw (stays valid)
    HoldingInvalid --> HoldingInvalid : [R] +45 deg yaw (stays invalid) or [E] blocked
    HoldingValid --> Idle : [E] Commit Transform + Physics.SyncTransforms() + Destroy Ghost (then refresh hover)
    HoldingValid --> Idle : [Q] Cancel / External Destroy or Disable (Destroy Ghost, original untouched, refresh hover)
    HoldingInvalid --> Idle : [Q] Cancel / External Destroy or Disable (Destroy Ghost, original untouched, refresh hover)
    Idle --> Unlocked : Escape / Focus Lost
    Hovering --> Unlocked : Escape / Focus Lost -> ClearHover()
    HoldingValid --> Unlocked : Escape / Focus Lost / OnDisable -> CancelHolding()
    HoldingInvalid --> Unlocked : Escape / Focus Lost / OnDisable -> CancelHolding()
```

### 15.2. Actual Code Walkthrough (Verified File & Line Ranges)

#### A. `PlacementSurface.cs` (`224` lines)
- **Registry & Lifecycle (`L26–L101`):** `OnEnable()` registers into static `ActiveSurfaceRegistry`; `OnDisable()` unregisters cleanly (zero per-frame `FindObjectsByType` scans).
- **Exact Geometric Queries (`GetTopSurfaceY` `L117–L126`, `ContainsWorldPointXZ` `L144–L165`, `GetWorldHorizontalRect` `L178–L222`):**
  - `GetTopSurfaceY()` computes `transform.TransformPoint(center + (0, size.y * 0.5f, 0)).y` (`0.7500 m` for `DeskBig.Col_Tabletop`, `0.7530 m` for `DeskMat`).
  - `ContainsWorldPointXZ()` converts any world corner via `transform.InverseTransformPoint(worldPoint)`, subtracts `surfaceBoxCollider.center`, and checks exact `|x_local| <= size.x / 2 + tolLocalX` and `|z_local| <= size.z / 2 + tolLocalZ` (`0.001 m` world tolerance converted cleanly by `lossyScale`).
  - `GetWorldHorizontalRect()` outputs `(centerXZ, axisX, axisZ, halfExtentsXZ)` in world XZ for exact 2D SAT.

#### B. `PlacementValidator.cs` (`774` lines)
- **Buffers & Approved Constants (`L73–L114`):** Pre-allocated `raycastBuffer[16]`, `overlapBuffer[32]`, `SafeBufferCap = 128`; `MinSurfaceNormalDot = 0.95f`, `TabletopBoundaryToleranceMeters = 0.001f`, `MaxSupportHeightDeltaMeters = 0.005f` (preserved from Stage A Section 4.2), `SurfaceContactToleranceMeters = 0.002f`, `SatSeparationEpsilon = 1e-5f`, zero global overlap shrink.
- **Main Validation Pipeline (`Evaluate` `L131–L393`):**
  1. Nearest unobstructed non-self raycast (`L151–L169`, `TryFindNearestNonSelfHit` `L671–L735`) — skips only `target.OwnsCollider()` and `playerCollider`; hides preview if `!hasHit`.
  2. Pivot- and yaw-aware initial candidate pose (`L173–L180`) using `Quaternion.Euler(0f, candidateYawDegrees, 0f)`, `LocalSupportCenterXZ`, and `LocalBottomY`.
  3. Approved `PlacementSurface` and upward normal dot test (`L183–L214`, `ResolvePrimaryTabletop` `L492–L527`) — returns red `HasPreviewPose = true` on invalid physical surfaces; enforces `MaxSupportHeightDeltaMeters = 0.005f` (`5 mm`) for overlay-to-tabletop resolution.
  4. **Conservative Exact 2D SAT Overlay Elevation (`L216–L271`, `IntersectsOrientedRect2D` `L404–L437`, `IsSeparatingAxis2D` `L466–L485`)** — tests all 4 edge-normal axes with conservative separation predicate `distance > (radiusA + radiusB) + SatSeparationEpsilon` (`1e-5 m`) against every active overlay within `[-0.001 m, +0.005 m]` of `tabletopTopY`, elevating `candidatePosition.y` to `0.7530 m` on any genuine positive intersection, exact touch, or sub-`0.01 mm` near-contact.
  5. **Exact Un-Inset Tabletop Containment (`L275–L294`, `ComputeExactWorldBaseCorners` `L533–L553`)** — verifies all 4 exact rotated corners inside `primaryTabletop.ContainsWorldPointXZ(corner, 0.001f)`.
  6. **Combined Downward Support Probes (`L299–L313`, `VerifyDownwardSupport` `L559–L657`)** — confirms unobstructed approved support below center + 4 corners and enforces the approved `5 mm` (`MaxSupportHeightDeltaMeters`) ceiling, candidate drop limit, and `maxHitY - minHitY <= 5 mm` spread across all 5 probes (using `SurfaceContactToleranceMeters = 0.002 m` strictly as flush vertical contact precision).
  7. **Full Unshrunk OBB Collision Check (`L320–L385`, `ComputeWorldBoxMinY` `L443–L455`, `TryOverlapBoxNonAllocComplete` `L742–L772`)** — tests every `LocalBoxColliderInfo` with `fullHalfExtents = boxInfo.Size * 0.5f`, rejects any non-support obstacle (furniture, walls, `Player`'s `CharacterController`), and permits approved `PlacementSurface` contact strictly when `boxWorldMinY >= surfaceTopY - 0.002f`.

#### C. `InteractableObject.cs` (`726` lines)
- **Precomputed Geometry (`LocalBoxColliderInfo` `L34–L51`, `CacheCollidersAndPlacementGeometry` `L431–L533`):** Transforms every enabled `BoxCollider` into root-local space (invariant to initial world position and yaw `0°`/`180°`, supporting tilted child OBBs), computes `localBottomY`, and unions the horizontal XZ footprint of bottom-band colliders (`<= localBottomY + 0.02 m`).
- **Collider-Free Ghost Preview (`CreatePlacementPreview` `L215–L292`, `ApplyPreviewMaterial` `L299–L324`):** Clones active `MeshFilter`/`MeshRenderer` visual hierarchy only (no colliders, Rigidbodies, or scripts; shadows/probes off; shared preview materials only). Returns `null` (and destroys the temporary root) if `initialPreviewMaterial == null` or zero enabled mesh renderers exist so no empty/invisible ghost can ever be created.
- **Preserved Stage B Precedence Logic (`ApplyHighlight` `L332–L389`, `ClearHighlight` `L395–L424`, `ResolveBaselineColor` `L622–L670`):** Untouched and verified intact.

#### D. `InteractionHUD.cs` (`180` lines) & `PlayerInteraction.cs` (`799` lines)
- **`InteractionHUD` (`L10–L29`, `L69–L73`, `L160–L178`):** Appends `ValidPlacement` (green) and `InvalidPlacement` (red) crosshair colors while leaving all Stage B serialized fields and the accepted `540 × 44` `PromptPanel` layout unchanged.
- **`PlayerInteraction` (`Update` `L250–L292`, `UpdateHoldingState` `L299–L336`, `TryBeginHolding` `L388–L454`, `UpdateHoldingHud` `L459–L478`, `CommitValidPlacement` `L486–L529`, `RunSameFrameSyncDiagnostic` `L536–L576`, `UpdatePreviewGhost` `L582–L615`, `CancelHolding` `L622–L634`, `HasUsablePreview` `L641–L657`, `DestroyPreviewGhost` `L662–L672`, `ClearHover` `L695–L703`):**
  - Tracks explicit `isHoldingObject` (`L99`) alongside `selectedObject` and `previewRoot`, checking `if (isHoldingObject || selectedObject != null || previewRoot != null)` (`L276`) and guarding `selectedObject == null || !selectedObject.isActiveAndEnabled || !HasUsablePreview()` (`L278`) before entering `UpdateHoldingState()`. This cleanly detects external destruction of `selectedObject` (despite Unity's overloaded `== null`), external disable, or external destruction of the preview ghost—preventing orphaned ghosts and invisible placements.
  - Builds and validates the preview ghost inside `TryBeginHolding()` (`L409–L423`) **before** mutating holding state so failed preview creation never leaves the interaction FSM in a broken state.
  - Enforces strict input precedence (`Q` cancel → `R` rotate → `E` confirm) and zero same-frame pickup+placement (`TryBeginHolding` initializes and positions ghost without confirming; `CommitValidPlacement` and `CancelHolding` call `EvaluateCenterScreenHover(allowPickupThisFrame: false)`). Note: because hover refreshes immediately after placement commit or `Q` cancellation, an object that remains under the center crosshair immediately transitions back to cyan `Hovering`, restoring its exact original un-tinted appearance once neither held nor hovered.
  - Calls `Physics.SyncTransforms()` **once** (`L514`) immediately after `SetPositionAndRotation(...)` (`L507–L509`).
  - Provides opt-in `logSameFrameSyncVerification` (`L78`, `L536–L576`) for deterministic `TC-5.6-07a` verification before `FixedUpdate` executes.

### 15.3. Stage C.1 Technical Review Findings & Corrections (Conditional PASS Resolution)

Following independent source-code review of Stage C.1 (**Conditional PASS**), three focused technical findings were resolved prior to student Unity setup:

1. **Finding 1 (P2 — Orphaned Preview & Invalid Holding Lifecycle):**
   - *Root Cause:* `PlayerInteraction.Update()` gated holding solely on `selectedObject != null`. Because destroyed `UnityEngine.Object` instances compare equal to `null`, externally destroying the held object bypassed `UpdateHoldingState()` and `CancelHolding()`, leaving `__PlacementPreview_*` orphaned in the scene; similarly, destroying the preview mid-hold allowed invisible placement on `E`, and an object with no active mesh visuals could enter a broken holding state.
   - *Resolution:* Added explicit `isHoldingObject` tracking (`PlayerInteraction.cs:99`), `HasUsablePreview()` (`L641–L657`), pre-entry holding lifecycle guard in `Update()` (`L276–L287`), atomic preview-first validation in `TryBeginHolding()` (`L388–L454`) + empty-preview rejection in `InteractableObject.CreatePlacementPreview()` (`L215–L292`), and unconditional clearing of `selectedObject`, `hoveredObject`, `previewRoot`, `isHoldingObject`, and `candidateYawDegrees` in `CancelHolding()` / `CommitValidPlacement()` / `DestroyPreviewGhost()` / `ClearHover()`.
2. **Finding 2 (P3 — 2D SAT Numerical Separation Tolerance):**
   - *Root Cause:* `PlacementValidator.IsSeparatingAxis2D()` previously tested `distance >= (radiusA + radiusB) - SatSeparationEpsilon` (`-1e-5 m`), which misclassified small genuine intersections (such as `Mug` at `(0.543695, 2.18)` overlapping `DeskMat` by `+5 µm`) as separated (`false`). *(Note: This was an analytical/mathematical boundary-policy finding verified deterministically; no runtime `DeskMat` penetration has been observed in Unity.)*
   - *Resolution:* Changed `IsSeparatingAxis2D()` (`PlacementValidator.cs:466–485`) to the conservative predicate `distance > (radiusA + radiusB) + SatSeparationEpsilon` (`+1e-5 m` = `0.01 mm`), preserving the 4-axis SAT architecture while ensuring all genuine positive intersections, exact edge/corner contacts, and sub-`0.01 mm` near-contacts conservatively trigger `DeskMat` elevation (`0.753 m`), whereas gaps strictly greater than `0.01 mm` cleanly classify as separated (`0.750 m`).
3. **Finding 3 (P3 — Support Height Tolerance Consistency):**
   - *Root Cause:* Stage C.1 initially introduced `MaxOverlayHeightDeltaMeters = 0.010f` (`10 mm`) plus a `+2 mm` downward-probe margin (`12 mm` band), diverging from the accepted Stage A Section 4.2 limit (`maxSupportHeightDelta = 0.005 m` = `5 mm`) and omitting probe-to-probe elevation spread validation (`maxHitY - minHitY <= 5 mm`).
   - *Resolution:* Replaced `MaxOverlayHeightDeltaMeters` with the approved `MaxSupportHeightDeltaMeters = 0.005f` (`PlacementValidator.cs:97`) across overlay SAT eligibility (`L238`), primary tabletop resolution (`L514`), and 5-point downward support validation (`VerifyDownwardSupport` `L618–L655`), documenting each tolerance's separate responsibility:
     - `MaxSupportHeightDeltaMeters = 0.005 m` (`5 mm`): Maximum overlay thickness above the primary tabletop (`DeskMat = 3 mm <= 5 mm`), maximum drop from `effectiveSupportY` to any downward probe, maximum probe elevation above `tabletopTopY`, and maximum probe-to-probe spread (`maxHitY - minHitY <= 5 mm`).
     - `SurfaceContactToleranceMeters = 0.002 m` (`2 mm`): Strictly vertical flush-contact precision distinguishing bottom-face support contact (`boxWorldMinY >= surfaceTopY - 2 mm`) from penetration (`3 mm` `DeskMat` clip rejected) and absorbing float32 raycast rounding on flush support probes.
     - `TabletopBoundaryToleranceMeters = 0.001 m` (`1 mm`): Strictly horizontal boundary precision for exact rotated 4-corner tabletop containment (and coplanar overlay floor).
     - `SatSeparationEpsilon = 1e-5 m` (`0.01 mm`): Conservative horizontal 2D SAT separation margin.

### 15.4. Actual Static & Deterministic Mathematical Verification Results (Agent-Executed)

Executed via Python static audit & exact IEEE 754 `float32` deterministic geometry regression suite on `2026-12-22` (against exact serialized `Module3Scene.unity` and prefab dimensions):

- **Static Syntax & Scope Audit (Passed — 5/5 Scripts):**
  - `PlacementSurface.cs` (`224` lines, `17/17` braces, `48/48` parens), `PlacementValidator.cs` (`774` lines, `64/64` braces, `141/141` parens), `InteractableObject.cs` (`726` lines, `71/71` braces, `164/164` parens), `InteractionHUD.cs` (`180` lines, `16/16` braces, `35/35` parens), `PlayerInteraction.cs` (`799` lines, `68/68` braces, `199/199` parens).
  - Zero legacy `UnityEngine.Input`, zero `Cursor.lockState`/`Cursor.visible` writes, zero `renderer.materials` cloning, zero `Shader.Find`, zero `<Keyboard>/escape`, zero obsolete `MaxOverlayHeightDeltaMeters`, zero obsolete global overlap shrink, zero `Rigidbody` usage, and **exactly 1** executable `Physics.SyncTransforms()` call (`PlayerInteraction.cs:514`).
- **Before vs. After 2D SAT Regression (`float32`, `DeskMat` center `(0, 2.18)`, half-extents `(0.5, 0.1852)`, yaw `0°`) — 8/8 Passed:**

| Case | Candidate Footprint (`Center`, `HalfExtents`, `Yaw`) | Projected Gap (m) | Before (`-1e-5`) | After (`+1e-5`) | Expected |
|---|---|---:|:---:|:---:|:---:|
| **1a. Clearly separated (+5 mm)** | `Mug (0.5487, 2.18)`, `(0.0437, 0.05815)`, `0°` | `+0.0050000` | `False` | **`False`** | `False` |
| **1b. Clearly separated (+0.02 mm > 1e-5)** | `Mug (0.54372, 2.18)`, `(0.0437, 0.05815)`, `0°` | `+0.0000200` | `False` | **`False`** | `False` |
| **2. Ordinary positive overlap (10 mm)** | `Mug (0.5337, 2.18)`, `(0.0437, 0.05815)`, `0°` | `-0.0100000` | `True` | **`True`** | `True` |
| **3a. Rotated `Keyboard` corner-poke (`0/5` pts in mat)** | `Keyboard (0.555, 2.420)`, `(0.200, 0.091)`, `45°` | `-0.0133597` | `True` | **`True`** | `True` |
| **3b. Rotated `Keyboard` shifted clear** | `Keyboard (0.600, 2.465)`, `(0.200, 0.091)`, `45°` | `+0.0502799` | `False` | **`False`** | `False` |
| **4. Review reproduction (+5 µm genuine overlap)** | `Mug (0.543695, 2.18)`, `(0.0437, 0.05815)`, `0°` | `-0.0000050` | `False` *(missed)* | **`True`** *(fixed)* | `True` |
| **5a. Exact edge touching (0.0 µm gap)** | `Mug (0.543700, 2.18)`, `(0.0437, 0.05815)`, `0°` | `+0.0000000` | `False` | **`True`** *(conservative)* | `True` |
| **5b. Near-touching (+5 µm gap ≤ 1e-5)** | `Mug (0.543705, 2.18)`, `(0.0437, 0.05815)`, `0°` | `+0.0000050` | `False` | **`True`** *(conservative)* | `True` |

- **Before vs. After Support Height Delta Regression (`float32`, `tabletopTopY = 0.750 m`, `DeskMat = 0.753 m`) — 9/9 Passed:**

| Scenario | Overlay / Probe Heights (m) | Before (`10 mm` + `2 mm`) | After (`5 mm` cap + spread) | Expected |
|---|---|:---:|:---:|:---:|
| `DeskBig` flat | `0.750`, probes `[0.750 × 5]` | `True` | **`True`** | `True` |
| `DeskMat` flat (`3 mm`) | `0.753`, probes `[0.753 × 5]` | `True` | **`True`** | `True` |
| Straddling `DeskMat` + `DeskBig` (`3 mm` step) | `0.753`, probes `[0.753, 0.753, 0.750 × 3]` | `True` | **`True`** | `True` |
| Corner-poke SAT (`eff = 0.753`, probes `0.750`) | `0.753`, probes `[0.750 × 5]` | `True` | **`True`** | `True` |
| Hypothetical `6 mm` overlay (`> 5 mm`) | `0.756`, probes `[0.756 × 5]` | `True` *(too loose)* | **`False`** *(fixed)* | `False` |
| Hypothetical `8 mm` overlay (`> 5 mm`) | `0.758`, probes `[0.758 × 5]` | `True` *(too loose)* | **`False`** *(fixed)* | `False` |
| Hypothetical `11 mm` probe spike (`0.761 m`) | `0.753`, probe hit `0.761` | `True` *(too loose)* | **`False`** *(fixed)* | `False` |
| Hypothetical `4 mm` unexpected bump on tabletop | `eff 0.750`, probe hit `0.754` | `True` *(too loose)* | **`False`** *(fixed)* | `False` |
| Hypothetical `6 mm` probe spread (`0.749–0.755`) | `0.755`, probes `[0.749, 0.755, 0.750 × 3]` | `True` *(too loose)* | **`False`** *(fixed)* | `False` |

- **Preserved Prior Deterministic Checks (Passed):** Exact tabletop containment (`±0.001 m` at `0°` & `45°`), tilted OBB `ComputeWorldBoxMinY` on `LampArchitect.Col_LowerArm` (`0.805153 m`, `0.00e+00 m` error), and `0.002 m` bottom support contact vs. `3 mm` `DeskMat` clip rejection.
- **Attribution Boundary:** The AI agent did **not** run Unity Editor. Unity `6000.6.3f1` compilation, manual material/prefab/Inspector setup, visual prompt-panel fit checks, and Play Mode tests remain **pending student execution**.

---

## 16. Stage C.1 Manual Unity Editor Setup Instructions (Mug Pilot)

> **Scope Gate:** Perform all material, prefab, and Inspector wiring in the Unity Editor. Do **not** add `InteractableObject` to `SpeakerDesktop.prefab` or `LampArchitect.prefab` during Stage C.1, and do **not** alter `Mug`, `Keyboard`, or `WirelessMouse`'s existing `InteractableObject` components or Stage B HUD layout.

### Step 1 — Verify Clean C# Compilation
1. Open `unity-projects/module3-game/` (`Assets/Scenes/Module3Scene.unity`) in **Unity Editor `6000.6.3f1`**.
2. Wait for automatic compilation to finish (Unity generates `PlacementSurface.cs.meta` and `PlacementValidator.cs.meta`).
3. Confirm **0 Errors** and **0 Warnings** in **Console**.

### Step 2 — Create the Two URP Transparent Preview Materials
1. In the **Project** window, navigate to `Assets/Materials/`. Right-click → **Create → Folder** → name it **`Interaction`** (`Assets/Materials/Interaction/`).
2. Inside `Assets/Materials/Interaction/`, right-click → **Create → Material** → name it **`M_Interaction_PreviewValid`**. Configure in **Inspector**:
   - **Shader:** `Universal Render Pipeline/Lit`
   - **Surface Options:**
     - `Surface Type`: **`Transparent`**
     - `Blending Mode`: **`Alpha`**
     - `Render Face`: **`Front`**
     - `Depth Write`: **`Auto`** (or `Force Disabled`)
     - `Cast Shadows`: **Unchecked (`false`)**
     - `Receive Shadows`: **Unchecked (`false`)**
   - **Surface Inputs:**
     - `Base Map` color: **`#33D973`** (`R = 51, G = 217, B = 115`, **`A = 115`** ≈ `0.45`)
     - `Metallic`: **`0`**, `Smoothness`: **`0.2`**
3. Duplicate `M_Interaction_PreviewValid` (`Ctrl+D`) → rename to **`M_Interaction_PreviewInvalid`**. Change ONLY:
   - `Base Map` color: **`#F24040`** (`R = 242, G = 64, B = 64`, **`A = 115`** ≈ `0.45`).

### Step 3 — Attach `PlacementSurface` to `DeskBig` and `DeskMat` in Prefab Mode
1. **Primary Tabletop (`DeskBig.prefab`):**
   - Double-click `Assets/Prefabs/Furniture/DeskBig.prefab` to enter **Prefab Mode**.
   - Expand `DeskBig → Colliders` and select **`Col_Tabletop`** (confirm its `BoxCollider` is `Center (0, 0.7233, 0)`, `Size (2.4761, 0.0534, 1.0518)` — do **not** attach `PlacementSurface` to `DeskBig` root or the 4 legs!).
   - Click **Add Component** → add **`PlacementSurface`**.
   - Set: `Surface Name` = **`Desk Tabletop`**, `Allow Placement` = **Checked (`true`)**, **`Is Overlay Surface` = Unchecked (`false`)**.
   - Save (`Ctrl+S`) and exit Prefab Mode (`<`).
2. **Thin Overlay Surface (`DeskMat.prefab`):**
   - Double-click `Assets/Prefabs/Furniture/DeskMat.prefab` to enter **Prefab Mode**.
   - Select root **`DeskMat`** (confirm its `BoxCollider` is `Center (0, 0.0015, 0)`, `Size (1, 0.003, 0.3704)`).
   - Click **Add Component** → add **`PlacementSurface`**.
   - Set: `Surface Name` = **`Desk Mat`**, `Allow Placement` = **Checked (`true`)**, **`Is Overlay Surface` = Checked (`true`)**.
   - Save (`Ctrl+S`) and exit Prefab Mode (`<`).
   - Verify in `Module3Scene` Hierarchy that `FurnitureRoot → DeskMat` retains its `M_Room_DeskMat` material override and inherited `PlacementSurface`.

### Step 4 — Wire New Fields on `Player → PlayerInteraction` & Inspect `InteractionHUD`
1. Select **`Player`** in `Module3Scene` Hierarchy → inspect **`PlayerInteraction`**:
   - Verify existing Stage B fields remain intact (`Player Camera = Main Camera`, `Interaction HUD = InteractionCanvas`, `Max Interaction Distance = 3`, `Raycast Layer Mask = Default/TransparentFX/Water`, hover/selected tints unchanged).
   - Under **Placement & Preview (Stage C)**:
     - Drag **`M_Interaction_PreviewValid`** → `Valid Preview Material`.
     - Drag **`M_Interaction_PreviewInvalid`** → `Invalid Preview Material`.
     - Confirm `Rotation Step Degrees` = **`45`**.
   - Under **Diagnostics (TC-5.6-07a)**:
     - Confirm `Log Same Frame Sync Verification` = **Unchecked (`false`)** for normal Play Mode testing (enable temporarily only when executing `TC-5.6-07a`).
2. Select **`InteractionCanvas`** → inspect **`InteractionHUD`**:
   - Confirm `Crosshair Image`, `Prompt Text`, `Prompt Container`, and all four Stage B colors are intact, and confirm the two new colors (`Valid Placement Crosshair Color` green, `Invalid Placement Crosshair Color` red) are present.
3. Save `Module3Scene.unity` (`Ctrl+S`), clear **Console**, and run the **Mug Pilot Acceptance Checklist** below.

---

## 17. Stage C.1 Post-Implementation Verification, Audit & Formal Acceptance (PASS)

### 17.1. Student-Confirmed Unity `6000.6.3f1` Setup & Runtime Verification Results

*(Reported directly by the student after completing manual Unity Editor `6000.6.3f1` setup and Play Mode execution. The AI agent did **not** independently execute Unity Editor or Play Mode; no individual unprovided measurements, screenshots, or extra runtime observations are invented below.)*

- **Manual Unity Editor Setup Completed:** Created `Assets/Materials/Interaction/M_Interaction_PreviewValid.mat` and `M_Interaction_PreviewInvalid.mat`, attached `PlacementSurface` to `DeskBig.prefab/Colliders/Col_Tabletop` and `DeskMat.prefab`, wired `PlayerInteraction` in `Module3Scene.unity`, verified clean compilation, and restored `logSameFrameSyncVerification = false` before saving.
- **Preliminary Smoke Test:** **8/8 PASS** *(student-confirmed)*.
- **Full Stage C.1 Acceptance Checklist:** **14/14 PASS** (`TC-5.6-C01`–`C12`, `TC-5.6-07a`, `TC-5.6-07b`) *(student-confirmed)*.
- **Technical Review Resolution Confirmed:** All three previously identified Stage C.1 review findings (P2 holding/preview lifecycle, P3 conservative 2D SAT tolerance, P3 `5 mm` support height delta consistency) resolved.
- **Verbatim Student-Supplied Console Evidence for `TC-5.6-07a` (Same-Frame `Physics.SyncTransforms()` Proof):**

```text
[Module 3 - TC-5.6-07a Same-Frame Sync] Frame=2462 | Object=Mug | OldPos=(-0.820, 0.750, 2.160) -> NewPos=(-1.117, 0.750, 2.226) | Separation=0.304m (MinDistinct=0.136m) | SameFrameHitNew=True | SameFrameHitOld=False | Result=PASS
```

- **Analytical Interpretation of `TC-5.6-07a` Evidence:**
  - `OldPos = (-0.820, 0.750, 2.160)` matches `Mug`'s authored resting position on `DeskBig`, and `NewPos = (-1.117, 0.750, 2.226)` lies cleanly on `DeskBig` (`Y = 0.750 m`).
  - The measured horizontal displacement of **`0.304 m`** ($\sqrt{(-1.117 - (-0.820))^2 + (2.226 - 2.160)^2} \approx 0.3042\text{ m}$) clearly exceeds the required non-overlapping threshold **`MinDistinct = 0.136 m`** ($\max(0.0874,\ 0.1163) + 0.02 = 0.1363\text{ m}$) by **`2.23×`**, confirming old and new footprints were completely disjoint.
  - Within the exact same `Update()` frame (`Frame=2462`, strictly before Unity's next `FixedUpdate` step), PhysX reported `SameFrameHitNew=True` and `SameFrameHitOld=False` (`Result=PASS`), directly proving that the single `Physics.SyncTransforms()` call in `PlayerInteraction.CommitValidPlacement()` synchronized the static `BoxCollider` immediately despite `m_AutoSyncTransforms = 0`.

### 17.2. Independent Agent Repository, Asset, Prefab & Scene Audit (`2026-12-22`)

*(Verified directly by the AI agent on disk via read-only file, YAML, `.meta`, and Git CLI inspection.)*

- **Git Scope & Baseline Preservation:**
  - Branch `feature/phase5-module3-webgame`, HEAD `f23b4e2` (`feat(module3): configure and verify BoxCollider boundaries`).
  - Only approved Task 5.6 files are modified/untracked: `TASKS.md` (line 68 remains `[/]`), `docs/research/module3/task5.6-raycast-object-interaction.md`, five runtime scripts + paired `.cs.meta` files, `Assets/Materials/Interaction/` (`M_Interaction_PreviewValid.mat`, `M_Interaction_PreviewInvalid.mat`, plus paired `.meta` files), `DeskBig.prefab`, `DeskMat.prefab`, `Mug.prefab`, `Keyboard.prefab`, `WirelessMouse.prefab`, and `Module3Scene.unity`.
  - **Zero edits** to `PlayerMovement.cs`, `MouseLook.cs`, `InputSystem_Actions.inputactions`, `ProjectSettings/*.asset`, `SpeakerDesktop.prefab`, `LampArchitect.prefab`, `Monitor.prefab`, `DesktopPC.prefab`, `OfficeChair.prefab`, Modules 1/2/4, Web Portal files, or CI workflows.
- **Metadata Integrity (`.meta` Pairing):**
  - **`86/86`** non-`.meta` items under `unity-projects/module3-game/Assets/` have paired `.meta` files (**`0` missing `.meta`**, **`0` orphan `.meta`**, **`0` nested `.git`**).
  - Verified GUIDs: `PlacementSurface.cs` (`8691135d53255f84eabdc107b0e83585`), `PlacementValidator.cs` (`98922489fad5d4b4dba6444861055203`), `M_Interaction_PreviewValid.mat` (`328e617273e7cc644a5f3989bd15bb9e`), `M_Interaction_PreviewInvalid.mat` (`5df1d1cd8a27b8d4e8bcbe5792d8c7cd`).
- **Preview Materials Audit (`Assets/Materials/Interaction/`):**
  - Both materials use `Universal Render Pipeline/Lit` (`guid: 933532a4fcc9baf4fa0491de14d08ed7`) with `_Surface: 1` (Transparent), `_Blend: 0` (Alpha), `_ZWrite: 0`, `_ReceiveShadows: 0`, `m_CustomRenderQueue: 3000`, `disabledShaderPasses: [MOTIONVECTORS, DepthOnly, SHADOWCASTER]`, `_Metallic: 0`, `_Smoothness: 0.2`.
  - `M_Interaction_PreviewValid.mat`: translucent green `_BaseColor: {r: 0.20, g: 0.851, b: 0.451, a: 0.451}`.
  - `M_Interaction_PreviewInvalid.mat`: translucent red `_BaseColor: {r: 0.949, g: 0.251, b: 0.251, a: 0.451}`.
- **Furniture Prefab Wiring Audit (`10/10` Prefabs):**
  - `DeskBig.prefab` (`+16/-0` lines vs. `f23b4e2`): exactly **1** enabled `PlacementSurface` attached specifically to child **`Col_Tabletop`** (`GameObject &972770295588539743`, `BoxCollider Center (0, 0.7233, 0)`, `Size (2.4761, 0.0534, 1.0518)`), with `allowPlacement: 1` and `isOverlaySurface: 0`. Zero `PlacementSurface` components on `DeskBig` root or its 4 legs.
  - `DeskMat.prefab` (`+18/-0` lines vs. `f23b4e2`): exactly **1** enabled `PlacementSurface` attached to root **`DeskMat`** (`GameObject &1909532447299821182`, `BoxCollider Center (0, 0.0015, 0)`, `Size (1, 0.003, 0.3704)`), with `allowPlacement: 1` and `isOverlaySurface: 1`.
  - `Mug.prefab`, `Keyboard.prefab`, and `WirelessMouse.prefab` (`+16/-0` lines each): preserved Stage B `InteractableObject` components intact (`Mug`, `Keyboard`, `Wireless Mouse`).
  - `SpeakerDesktop.prefab`, `LampArchitect.prefab`, `Monitor.prefab`, `DesktopPC.prefab`, `OfficeChair.prefab`: `0` `InteractableObject`s, `0` `PlacementSurface`s, `0` modifications.
  - Preserved `24` unique prefab `BoxCollider`s (`25` in scene) + `6` architectural `BoxCollider`s = **`31` total scene `BoxCollider`s**; `0` `Rigidbody`s.
- **Serialized `Module3Scene.unity` Audit (`+366/-0` lines vs. `f23b4e2`, zero baseline deletions):**
  - `PlayerInteraction` on `Player` (`&1898920104`): `m_Enabled: 1`, `playerCamera: {fileID: 961739752}` (`Main Camera`), `interactionHUD: {fileID: 1033478184}`, `maxInteractionDistance: 3`, `raycastLayerMask.m_Bits: 19`, `rotationStepDegrees: 45`, `validPreviewMaterial` (`guid: 328e617273e7cc644a5f3989bd15bb9e`), `invalidPreviewMaterial` (`guid: 5df1d1cd8a27b8d4e8bcbe5792d8c7cd`), **`logSameFrameSyncVerification: 0`** (disabled in saved scene).
  - `InteractionHUD`: all Stage B references (`crosshairImage`, `promptText`, `promptContainer`) and colors preserved, plus Stage C `validPlacementCrosshairColor` (green) and `invalidPlacementCrosshairColor` (red); `0` `GraphicRaycaster`, `0` `EventSystem`.
  - **Zero Persisted Play Mode Transform Mutations:** All **`11/11`** furniture `PrefabInstance` blocks in `Module3Scene.unity` are byte-identical to accepted Task 5.5 baseline `f23b4e2` (`changed: []`).
  - **Tasks 5.3–5.5 Regression Preservation:** `Main Camera` (`near: 0.05`, `far: 1000`, `FOV: 60`), `MouseLook` (`sensitivity: 0.12`, `minPitch: -80`, `maxPitch: 80`), `PlayerMovement` (`moveSpeed: 2`), and `CharacterController` (`1`) are completely unchanged.
- **Non-Blocking Minor Audit Observations (Zero Blocking Discrepancies):**
  1. `PlacementSurface.surfaceName` on both `DeskBig/Colliders/Col_Tabletop` and `DeskMat` kept the default string `"Desk Surface"` rather than `"Desk Tabletop"` / `"Desk Mat"`. **Non-blocking:** `SurfaceName` is purely descriptive Inspector metadata; `PlacementValidator` and `PlayerInteraction` rely solely on `AllowPlacement` and `IsOverlaySurface`.
  2. `Mug.prefab`, `Keyboard.prefab`, and `WirelessMouse.prefab` were last saved in Stage B before `canRotate` was added to `InteractableObject.cs`, so their YAML does not yet explicitly list `canRotate: 1`. **Non-blocking:** Unity initializes omitted fields from their C# initializer (`canRotate = true`), consistent with the student's confirmed `45°` rotation behavior.

### 17.3. Final Stage C.1 Acceptance Checklist (14/14 PASS)

| Test ID | Scenario | Verification Attribution | Status |
|---|---|---|---|
| **TC-5.6-C01** | Compilation & Ghost Purity (`__PlacementPreview_Mug`, original `Mug` stationary) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified scripts, `.meta` (`86/86`), materials & scene | **PASS** |
| **TC-5.6-C02** | Valid Tabletop Tracking & Green Feedback (`DeskBig`, WASD/MouseLook active) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `PlacementValidator.cs` & `InteractionHUD` | **PASS** |
| **TC-5.6-C03** | `45°` Yaw Rotation (`R`) & In-Place Rotation | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `rotationStepDegrees: 45` & `PlayerInteraction.cs` | **PASS** |
| **TC-5.6-C04** | Valid Placement Commit (`E`), Cyan Hover Refresh & No Same-Frame Re-Pickup | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `CommitValidPlacement()` & hover flow | **PASS** |
| **TC-5.6-C05** | Invalid Physical Surface (Red Ghost) & Empty Space (Hidden Ghost) Rejection | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `Evaluate()` & `UpdatePreviewGhost()` | **PASS** |
| **TC-5.6-C06** | Tabletop Edge & Corner Overhang Rejection (`±0.001 m` exact local containment) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `ContainsWorldPointXZ()` & deterministic math | **PASS** |
| **TC-5.6-C07** | `DeskMat` Transition & Partial-Footprint Conservative 2D SAT Elevation (`0.750` ↔ `0.753 m`) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `DeskMat.prefab` (`isOverlaySurface: 1`) & 8/8 float32 SAT tests | **PASS** |
| **TC-5.6-C08** | Full Unshrunk OBB Overlap Rejection (Furniture, Walls & `Player` `CharacterController`) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `PlacementValidator.cs` (`0 m` shrink) | **PASS** |
| **TC-5.6-C09** | `Q` Cancellation, `Escape` & Focus-Loss Cleanup (Cyan Hover vs. Original Restoration) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `CancelHolding()` & `ResetInteractionState()` | **PASS** |
| **TC-5.6-C10** | Tasks 5.3–5.5 Regression & Console Hygiene | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified unchanged baseline scripts, `31` `BoxCollider`s & `Near = 0.05` | **PASS** |
| **TC-5.6-C11** | `540 × 44` `PromptPanel` Visual Fit Check (Accepted Stage B HUD Preserved) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified untouched `InteractionCanvas` layout | **PASS** |
| **TC-5.6-C12** | Holding & Preview Lifecycle Edge Cases (Finding 1 Regression `a–d`) | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `isHoldingObject`, `HasUsablePreview()` & `TryBeginHolding()` | **PASS** |
| **TC-5.6-07a** | **Same-Frame `Physics.SyncTransforms()` Proof** (`Separation=0.304m > MinDistinct=0.136m`, `SameFrameHitNew=True`, `SameFrameHitOld=False`, `Frame=2462`) | Student-supplied Unity `6000.6.3f1` Console log; Agent-verified single `Physics.SyncTransforms()` (`L514`) & saved `logSameFrameSyncVerification: 0` | **PASS** |
| **TC-5.6-07b** | **Next-Frame Visual & Hover Observation** | Student-confirmed Unity `6000.6.3f1` Play Mode | **PASS** |

### 17.4. Stage C.1 Formal Acceptance Verdict & Stage C.2 Readiness Assessment

- **Stage C.1 Final Verdict:** **COMPLETED & ACCEPTED (PASS)** *(overall Task 5.6 remains **`[/]` IN PROGRESS** in `TASKS.md` while Stages C.2, C.3, and D remain pending).*
- **Stage C.2 Readiness Assessment (`Keyboard` & `WirelessMouse` Placement Verification): READY.**
  - Both `Keyboard.prefab` (`0.400 × 0.039 × 0.182 m`, resting on `DeskMat` at `Y = 0.753 m`, `Yaw = 180°`) and `WirelessMouse.prefab` (`0.0631 × 0.034 × 0.116 m`, resting on `DeskMat` at `Y = 0.753 m`, `Yaw = 0°`) already carry verified `InteractableObject` components from Stage B, and `DeskBig/Colliders/Col_Tabletop` + `DeskMat` already carry verified `PlacementSurface` components.
  - No additional Unity prefab wiring is required to begin Stage C.2 Play Mode verification—focusing on `Keyboard`'s wider rotated rectangular bounds, `45°` `DeskMat` corner-poke SAT transitions, `WirelessMouse`'s fine targeting and tight lateral clearance, and visual fit of `"Wireless Mouse"` invalid-reason prompts inside the `540 × 44` `PromptPanel`.

---

## 18. Stage C.1 Known Limitations, Trade-Offs & Knowledge Check

### 18.1. Known Limitations, Scope Assumptions & Documented Trade-Offs
1. **Unit-Scale Upright Furniture & Horizontal Surface Assumption:** The current placement pipeline (`InteractableObject`, `PlacementSurface`, and `PlacementValidator`) explicitly targets Module 3's established unit-scale (`1, 1, 1`), upright furniture transforms and horizontal placement surfaces (`DeskBig.Col_Tabletop` and `DeskMat`). It is intentionally **not** generalized to arbitrary non-uniformly scaled, tilted, or sheared parent-child transform hierarchies.
2. **Intentional `3 mm` Step & Conservative `0.01 mm` SAT Margin on `DeskMat`:** When an object's rotated base footprint intersects (or comes within `0.01 mm` of) `DeskMat` (`Y = 0.753 m`), elevating the object to `0.753 m` eliminates `3 mm` Z-fighting/penetration through `DeskMat` at the trade-off of a tiny `3 mm` gap beneath any overhanging portion over the bare `0.750 m` tabletop.
3. **Conservative Unshrunk OBB Side-by-Side Clearance:** Because non-support obstacle checks use full unshrunk (`0 m` shrink) `BoxCollider` extents, placing two objects strictly flush at `0.0 mm` gap can trigger floating-point boundary contact rejection; a realistic `~1–2 mm` clearance between neighboring desktop props is expected.
4. **Task 5.5 Primitive Box Approximation Envelope:** Overlap validation inherits Task 5.5's fitted `BoxCollider` envelopes around curved shapes (such as `Mug`'s circular cup + handle).
5. **Accepted `540 × 44` Prompt Panel Layout Across All Six Approved Objects:** Stages C.1 (`TC-5.6-C11`, `"Mug"`), C.2 (`C2-09`, `"Wireless Mouse"`), and C.3 (`C3-12`, `"SpeakerLeft"`, `"SpeakerRight"`, `"LampArchitect"`) confirmed readable visual fit inside the preserved Stage B `540 × 44` `PromptPanel` without requiring HUD redesign.
6. **Remaining Task 5.6 Verification Scope:** Formal acceptance now covers **Stages A, B, C.1 (`Mug`), C.2 (`Keyboard` & `WirelessMouse`), and C.3 (`SpeakerLeft`, `SpeakerRight` & `LampArchitect`)**—completing all 6 approved interactive objects. Final comprehensive Task 5.6 verification, full Tasks 5.3–5.5 regression, and formal Task 5.6 closure (**Stage D**) remain pending. WebGL build export and browser/iframe compatibility verification remain reserved for **Tasks 5.7–5.9**.

### 18.2. Stage C.1 Knowledge Check

#### Conceptual Questions
1. Why does `PlacementValidator` use **exact 2D SAT** against `DeskMat` instead of relying only on the 5 downward raycast points (center + 4 corners)?
2. Why does `PlacementValidator` transform the 4 exact un-inset rotated base corners into `DeskBig.Col_Tabletop`'s **local space** via `InverseTransformPoint` instead of checking world-space `X` and `Z` constants?
3. Why does `TryFindNearestNonSelfHit` / `TryOverlapBoxNonAllocComplete` expand the buffer and **fail closed** when `count == buffer.Length`?
4. Why is `SurfaceContactToleranceMeters` (`0.002 m`) applied **only** vertically to approved `PlacementSurface` colliders instead of shrinking `OverlapBoxNonAlloc` half-extents globally?
5. Why does ordinary next-frame hovering (`TC-5.6-07b`) **not** prove that `Physics.SyncTransforms()` ran properly, whereas `TC-5.6-07a` does?

#### Separate Answer Key
1. A long rotated rectangle (such as `Keyboard` at `45°`) can cross a corner or edge of `DeskMat` so that **0 of the 5 discrete points** land inside the mat, causing a `3 mm` clip. Testing all 4 edge-normal axes via 2D SAT mathematically detects 100% of partial edge/corner intersections with zero heap allocation.
2. Transforming into the `BoxCollider`'s local space automatically handles the tabletop's world position, yaw rotation, and local `BoxCollider.center` offset—producing exact containment (`|x_local| <= size.x / 2 + 0.001 m`) without hardcoding scene coordinates.
3. Unity's `*NonAlloc` physics queries write results in undefined order and silently truncate once the buffer fills; assuming the nearest hit or every overlapping obstacle fit into a saturated buffer could miss an occluding wall or blocking object. Expanding up to `SafeBufferCap` (`128`) and failing closed guarantees unsafe placements are never falsely approved.
4. Globally shrinking OBB half-extents by `2 mm` permits up to `4 mm` of combined horizontal penetration between adjacent furniture or walls. Keeping full unshrunk extents for non-support obstacles prevents interpenetration while allowing valid flush bottom contact on `DeskBig`/`DeskMat` (`boxWorldMinY >= surfaceTopY - 0.002 m`) and still rejecting `3 mm` penetration into `DeskMat`.
5. Even with `m_AutoSyncTransforms = 0`, Unity automatically syncs transforms at the next `FixedUpdate` step—so hovering on a later frame succeeds even if `Physics.SyncTransforms()` were omitted. `TC-5.6-07a` executes probes synchronously inside the **exact same `Update()` frame** immediately after `Physics.SyncTransforms()` (before `FixedUpdate` can tick) over distinct non-overlapping old/new poses, proving immediate PhysX synchronization.

---

## 19. Stage C.2 Verification, Technical Findings & Formal Acceptance (PASS)

Stage C.2 validates the unmodified Stage C.1 manipulation and placement-validation pipeline on **`Keyboard`** (`40.0 × 18.2 × 3.9 cm`, resting on `DeskMat` at `Y = 0.753 m`, `Yaw = 180°`) and **`WirelessMouse`** (`6.3 × 11.6 × 3.4 cm`, resting on `DeskMat` at `Y = 0.753 m`, `Yaw = 0°`), confirming multi-object generalization without introducing object-specific scripts or scene changes.

### 19.1. Student-Confirmed Unity `6000.6.3f1` Acceptance Results (`10/10 PASS`)

*(Reported directly by the student after executing manual Play Mode verification in Unity Editor `6000.6.3f1`. The AI agent did **not** independently run Unity Editor Play Mode and invents no additional per-test measurements, screenshots, or runtime observations beyond the student's confirmation.)*

| ID | Acceptance Criterion | Verification Attribution | Result |
|---|---|---|---|
| **C2-01** | `Keyboard` pickup, rotation, and placement | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `Keyboard.prefab` & Stage C.1 scripts | **PASS** |
| **C2-02** | `Keyboard` rotated tabletop boundary | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `ContainsWorldPointXZ()` (`±0.001 m`) | **PASS** |
| **C2-03** | `Keyboard` `DeskMat` SAT corner-poke | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified conservative 2D SAT (`+1e-5 m`) & float32 math | **PASS** |
| **C2-04** | `Keyboard` obstacle overlap rejection | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified full unshrunk OBB overlap logic | **PASS** |
| **C2-05** | `Keyboard` cancellation and cleanup | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `CancelHolding()` & lifecycle guards | **PASS** |
| **C2-06** | `WirelessMouse` targeting and placement | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `WirelessMouse.prefab` & raycast setup | **PASS** |
| **C2-07** | `WirelessMouse` tight lateral clearance | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified unshrunk (`0 m` shrink) OBB validation | **PASS** |
| **C2-08** | `WirelessMouse` surface transition and cancellation | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `DeskMat`/`DeskBig` transition & `CancelHolding()` | **PASS** |
| **C2-09** | `WirelessMouse` HUD visual fit | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified preserved `540 × 44` `PromptPanel` | **PASS** |
| **C2-10** | Regression testing and Console hygiene | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified Tasks 5.3–5.5 baseline integrity | **PASS** |

- **Overall Student-Confirmed Result:** **`10/10 PASS`**.
- **Same-Frame Sync Diagnostic Note:** Additional optional `Keyboard` and `WirelessMouse` same-frame `Physics.SyncTransforms()` console logs were **not** supplied and are not fabricated; the previously recorded verbatim `Mug` `TC-5.6-07a` console proof (`Frame=2462`, `Separation=0.304m > MinDistinct=0.136m`, `SameFrameHitNew=True`, `SameFrameHitOld=False`, `Result=PASS`) remains preserved in Section 17.1 and exercises the identical shared `PlayerInteraction.CommitValidPlacement()` code path.

### 19.2. Independent Agent Repository Audit (`2026-12-22`)

*(Verified directly by the AI agent via read-only file, YAML, `.meta`, and Git inspection.)*

- **Accepted Stage C.1 Scripts Unchanged:** [InteractableObject.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractableObject.cs) (`726` lines), [InteractionHUD.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractionHUD.cs) (`180` lines), [PlayerInteraction.cs](../../../unity-projects/module3-game/Assets/Scripts/PlayerInteraction.cs) (`799` lines), [PlacementSurface.cs](../../../unity-projects/module3-game/Assets/Scripts/PlacementSurface.cs) (`224` lines), and [PlacementValidator.cs](../../../unity-projects/module3-game/Assets/Scripts/PlacementValidator.cs) (`774` lines) remain completely unmodified from accepted Stage C.1.
- **Interactive & Support Prefabs Verified:** `Mug.prefab`, `Keyboard.prefab`, and `WirelessMouse.prefab` each retain `1` enabled `InteractableObject`; `DeskBig.prefab` (`Col_Tabletop`, `isOverlaySurface: 0`) and `DeskMat.prefab` (root, `isOverlaySurface: 1`) retain both approved `PlacementSurface` components; `SpeakerDesktop.prefab` (`0` `InteractableObject`s, `diff = 0`) and `LampArchitect.prefab` (`0` `InteractableObject`s, `diff = 0`) remain untouched for Stage C.3.
- **Scene, Materials & HUD Integrity (`Module3Scene.unity`, `+366/-0` vs. `f23b4e2`):**
  - Both preview materials (`M_Interaction_PreviewValid.mat` `guid: 328e617273e7cc644a5f3989bd15bb9e` and `M_Interaction_PreviewInvalid.mat` `guid: 5df1d1cd8a27b8d4e8bcbe5792d8c7cd`) remain assigned on `PlayerInteraction`.
  - `maxInteractionDistance: 3`, `rotationStepDegrees: 45`, `logSameFrameSyncVerification: 0` (disabled in saved scene).
  - Accepted Stage B HUD layout preserved (`PromptPanel` `m_SizeDelta: {x: 540, y: 44}`, `0` `GraphicRaycaster`, `0` `EventSystem`).
  - **Zero Persisted Play Mode Transform Mutations:** All `11/11` `PrefabInstance` blocks match Task 5.5 baseline `f23b4e2` identically (`changed: []`).
- **Tasks 5.3–5.5, Metadata & Scope Isolation:** `PlayerMovement.cs` (`diff = 0`, `moveSpeed: 2`), `MouseLook.cs` (`diff = 0`, `mouseSensitivity: 0.12`), `Main Camera` (`near: 0.05`), `31` scene `BoxCollider`s (`25` furniture + `6` architectural), `1` `CharacterController`, `0` `Rigidbody`s; **`86/86`** Assets items paired with `.meta` files (`0` missing, `0` orphan, `0` nested `.git`); zero edits to `ProjectSettings/`, other modules, or Web Portal; `TASKS.md` line 68 remains `[/]`.
- **Non-Blocking Observations:** Only the two minor non-blocking items already documented in Section 17.2 (`surfaceName: "Desk Surface"` cosmetic default on `DeskBig`/`DeskMat`; `canRotate` defaulting to `true` from C# on Stage B-saved prefabs). **Zero blocking discrepancies.**

### 19.3. Stage C.2 Technical Findings & Research Significance

1. **Zero Object-Specific Code Needed Across Contrasting Prop Geometries:** Passing Stage C.2 with **zero edits** to the five C# scripts proves that precomputing root-relative `LocalBoxColliderInfo[]` and bottom base-support extents (`LocalBottomY`, `LocalSupportCenterXZ`, `LocalSupportHalfExtentsXZ`) in `InteractableObject.Awake()` generalizes cleanly across very different desktop shapes—from compact `Mug` (`8.7 × 11.6 cm`, resting on `DeskBig`) to wide `Keyboard` (`40.0 × 18.2 cm`, `Yaw = 180°` on `DeskMat`) and low-profile `WirelessMouse` (`6.3 × 11.6 × 3.4 cm` on `DeskMat`).
2. **Rotated Rectangular Tabletop Containment (`C2-02`):** Because `Keyboard`'s rotated diagonal spans $\sqrt{0.400^2 + 0.182^2} \approx 0.439\text{ m}$ (`~5.02×` `Mug`'s `0.0874 m` width), verifying `C2-02` in Play Mode confirms that exact un-inset 4-corner local-space containment (`ContainsWorldPointXZ` with `±0.001 m`) accurately blocks diagonal overhangs along all four desk edges.
3. **Partial `DeskMat` Intersection Under Conservative 2D SAT (`C2-03`):** `Keyboard`'s `40 cm` length exercises the critical geometric corner-poke regime where discrete 5-point downward rays can miss `DeskMat` (`100 × 37.04 cm`) completely. Confirming `C2-03` PASS in Play Mode validates that the conservative 4-axis 2D SAT (`distance > (radiusA + radiusB) + 1e-5f`) elevates the candidate to `Y = 0.753 m` cleanly without `3 mm` `DeskMat` clipping.
4. **Small-Object Targeting & Unshrunk Lateral Clearance (`C2-06`, `C2-07`, `C2-08`):** `WirelessMouse` (`3.4 cm` tall, `6.3 cm` wide) confirms that center-screen `Camera.ViewportPointToRay(0.5, 0.5, 0)` targeting remains precise on small props and that full unshrunk (`0 m` shrink) OBB overlap validation blocks lateral interpenetration while still permitting practical close placement alongside `Keyboard` across both `DeskMat` and `DeskBig`.
5. **Preserved `540 × 44` HUD Accommodation for Longer Prompts (`C2-09`):** Passing `C2-09` confirms the accepted Stage B `540 × 44` `PromptPanel` accommodates longer `"Wireless Mouse"` contextual prompts cleanly without requiring UI redesign.

### 19.4. Stage C.2 Formal Acceptance Verdict & Stage C.3 Readiness Assessment

- **Stage C.2 Final Verdict:** **COMPLETED & ACCEPTED (`PASS`)** *(overall Task 5.6 remains **`[/]` IN PROGRESS** in `TASKS.md` while Stages C.3 and D remain pending).*
- **Stage C.3 Readiness Assessment (`SpeakerLeft`, `SpeakerRight` & `LampArchitect` Expansion): READY.**
  - **Special Technical Considerations for `SpeakerLeft` & `SpeakerRight` (`SpeakerDesktop.prefab`):**
    1. *Shared Prefab Propagation & Instance Naming:* Attaching `InteractableObject` once in Prefab Mode to `SpeakerDesktop.prefab` with a **blank `displayName`** propagates automatically to both `SpeakerLeft` (`(-0.45, 0.75, 2.67)`, `Yaw 180°`) and `SpeakerRight` (`(+0.45, 0.75, 2.67)`, `Yaw 180°`), allowing `InteractableObject.DisplayName` to fall back to `gameObject.name` (`"SpeakerLeft"` / `"SpeakerRight"`) without scene-level overrides.
    2. *Instance State Isolation & Tight `Monitor` Clearance:* Runtime verification must confirm independent highlight, preview, rotation (`45°` inward toe-in), and Transform commit per instance, plus unshrunk OBB rejection against the fixed `Monitor` (`6.77 cm` initial lateral gap).
  - **Special Technical Considerations for `LampArchitect` (`LampArchitect.prefab`):**
    1. *Multi-Collider Child Resolution (`Pattern B`, `4` Colliders):* Aiming at any child collider (`Col_Base`, `+50°`-tilted `Col_LowerArm`, `-33°`-tilted `Col_UpperArm`, or overhanging `Col_Head`) must resolve uniformly to the `LampArchitect` root via `GetComponentInParent<InteractableObject>()`.
    2. *Non-Central Base Pivot & Elevated Overhang Separation:* `Col_Base` is offset `+0.0111 m` in local `+X` while the upper arms and head overhang asymmetrically (`0.490 × 0.550 × 0.222 m` overall envelope). `InteractableObject.CacheCollidersAndPlacementGeometry()` isolates `Col_Base` via `BaseSupportVerticalBandMeters = 0.02 m` so tabletop containment checks the resting base while all **4** rotated OBBs (`ComputeWorldBoxMinY` + unshrunk `OverlapBoxNonAlloc`) validate upper-arm and shade clearance against `NorthWall` (`4.4 cm` behind `DeskBig`) and `SpeakerLeft`.
    3. *Multi-Mesh Visual Ghost Alignment:* Confirm `CreatePlacementPreview()` accurately reconstructs all child mesh transforms of `LampArchitect` relative to its root with zero colliders or shadow casting, and confirm `"LampArchitect"` / `"SpeakerRight"` contextual prompts fit cleanly inside the `540 × 44` `PromptPanel`.

---

## 20. Stage C.3 Verification, Technical Findings & Formal Acceptance (PASS)

Stage C.3 completes the approved six-object interactive set by attaching `InteractableObject` in Prefab Mode to **`SpeakerDesktop.prefab`** (propagating automatically to **`SpeakerLeft`** and **`SpeakerRight`**) and **`LampArchitect.prefab`** (Pattern B multi-collider prefab with `+50°`/`-33°` rotated child OBBs and a non-central base pivot), using the unmodified Stage C.1 runtime scripts.

### 20.1. Student-Confirmed Unity `6000.6.3f1` Setup & Acceptance Results (`12/12 PASS`)

*(Reported directly by the student after completing manual Prefab Mode wiring and full Play Mode execution in Unity Editor `6000.6.3f1`. The AI agent did **not** independently execute Unity Editor Play Mode and invents no extra screenshots, measurements, or runtime observations beyond the student's confirmation.)*

- **Manual Unity Editor Wiring Completed:** Attached root `InteractableObject` to `SpeakerDesktop.prefab` (blank `displayName`, `canRotate = true`) and `LampArchitect.prefab` (`displayName = "LampArchitect"`, `canRotate = true`), verified clean prefab propagation to `SpeakerLeft`, `SpeakerRight`, and `LampArchitect` in `Module3Scene.unity`, and ensured `Log Same Frame Sync Verification` remained disabled in the saved scene.

| ID | Acceptance Criterion | Verification Attribution | Result |
|---|---|---|---|
| **C3-01** | Speaker prefab propagation and instance identity | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `SpeakerDesktop.prefab` & `Module3Scene.unity` | **PASS** |
| **C3-02** | Independent speaker highlight and preview | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified per-instance `InteractableObject` & `MaterialPropertyBlock` | **PASS** |
| **C3-03** | Speaker rotation and placement | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `canRotate: 1` & `rotationStepDegrees: 45` | **PASS** |
| **C3-04** | Speaker obstacle overlap rejection | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified unshrunk OBB overlap logic | **PASS** |
| **C3-05** | Lamp child collider root resolution | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified root-only `InteractableObject` & `GetComponentInParent` | **PASS** |
| **C3-06** | Multi-part lamp ghost alignment | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `CreatePlacementPreview()` relative transforms | **PASS** |
| **C3-07** | Non-central base pivot alignment | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `Col_Base` `+0.0111 m` local X offset | **PASS** |
| **C3-08** | Base containment and elevated overhang | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `BaseSupportVerticalBandMeters = 0.02 m` | **PASS** |
| **C3-09** | Multi-collider obstacle validation | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified 4 child OBBs (`+50°`/`-33°`) & `OverlapBoxNonAlloc` | **PASS** |
| **C3-10** | `DeskMat` surface transition | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified conservative 2D SAT (`+1e-5 m`) & `5 mm` height limit | **PASS** |
| **C3-11** | Cancellation and preview cleanup | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified `CancelHolding()` & `DestroyPreviewGhost()` | **PASS** |
| **C3-12** | HUD visual fit, regression testing, and Console hygiene | Student-confirmed Unity `6000.6.3f1` Play Mode; Agent-verified preserved `540 × 44` HUD & Tasks 5.3–5.5 baseline | **PASS** |

- **Overall Student-Confirmed Stage C.3 Result:** **`12/12 PASS`**.

### 20.2. Student-Supplied Supplementary Physics Sync Diagnostic Evidence (`TC-5.6-07a`)

#### A. `SpeakerLeft` — `PASS` *(Verbatim Student-Supplied Console Log)*

```text
[Module 3 - TC-5.6-07a Same-Frame Sync] Frame=8274 | Object=SpeakerLeft | OldPos=(-0.628, 0.750, 2.355) -> NewPos=(-0.554, 0.750, 2.667) | Separation=0.320m (MinDistinct=0.165m) | SameFrameHitNew=True | SameFrameHitOld=False | Result=PASS
```

- **Interpretation:** The measured horizontal separation of **`0.320 m`** ($\sqrt{(-0.554 - (-0.628))^2 + (2.667 - 2.355)^2} \approx 0.3207\text{ m}$) exceeds the diagnostic threshold **`MinDistinct = 0.165 m`** ($\max(0.1446,\ 0.121) + 0.02 = 0.1646\text{ m}$) by **`1.95×`**, confirming `SameFrameHitNew=True` and `SameFrameHitOld=False` on `Frame=8274` (before `FixedUpdate`). This provides additional same-frame `Physics.SyncTransforms()` proof for an instance inheriting from the shared `SpeakerDesktop.prefab`.

#### B. `LampArchitect` — `INCONCLUSIVE` *(Verbatim Student-Supplied Console Log)*

```text
[Module 3 - TC-5.6-07a Same-Frame Sync] Frame=30159 | Object=LampArchitect | OldPos=(-0.772, 0.750, 2.814) -> NewPos=(-0.742, 0.750, 2.823) | Separation=0.053m (MinDistinct=0.242m) | SameFrameHitNew=True | SameFrameHitOld=True | Result=INCONCLUSIVE (move object farther so old and new footprints do not overlap)
```

- **Interpretation (Accurately Recorded as `INCONCLUSIVE` — Neither `PASS` nor `FAIL`):**
  - The measured probe-center separation of **`0.053 m`** is well below the required diagnostic threshold **`MinDistinct = 0.242 m`** ($\max(0.222,\ 0.222) + 0.02 = 0.2420\text{ m}$ for `Col_Base`).
  - Because old and new footprints still overlapped substantially, the old probe location remained legitimately covered by the moved `LampArchitect`'s collider geometry (`SameFrameHitOld=True`), so this run cannot distinguish stale PhysX state from valid geometric overlap.
  - This `INCONCLUSIVE` outcome **does not establish a runtime defect**; the diagnostic is supplementary evidence outside the 12 mandatory Stage C.3 acceptance criteria, and the previously verified `Mug` (Section 17.1) and `SpeakerLeft` (above) logs already prove same-frame synchronization on the shared `PlayerInteraction.CommitValidPlacement()` path.
  - Any optional future diagnostic retry on `LampArchitect` (e.g., during Stage D) should place the lamp at clearly separated, non-overlapping poses accounting for its complete 4-collider overhanging envelope and unobstructed downward probe paths. No retry result is fabricated here, and no runtime diagnostic code was modified.

### 20.3. Independent Agent Repository Audit (`2026-12-22`)

*(Verified directly by the AI agent via read-only file, YAML, quaternion, `.meta`, and Git inspection.)*

- **`SpeakerDesktop.prefab` (`+17/-0` lines vs. `f23b4e2`):**
  - Contains exactly **1** enabled `InteractableObject` (`&8629902860463951866`) attached to the prefab root (`&6672619468124777`), with **`displayName:` blank** (falling back cleanly to scene instance names `"SpeakerLeft"` and `"SpeakerRight"`) and **`canRotate: 1`**.
  - Existing root `BoxCollider` (`Size (0.1446, 0.2208, 0.121)`, `Center (0, 0.1104, 0)`), FBX link (`guid: 62f900fe648c1cc40ac25051b6cf8eb8`), materials, and prefab identity remain intact.
  - In `Module3Scene.unity`, both `SpeakerLeft` and `SpeakerRight` retain `m_AddedComponents: []` with **0** redundant scene-level `InteractableObject` components or unnecessary name overrides.
- **`LampArchitect.prefab` (`+23/-1` lines vs. `f23b4e2`):**
  - Contains exactly **1** enabled `InteractableObject` (`&1588699358659522666`) attached to the prefab root (`&4708256603162628154`), with **`displayName: LampArchitect`** and **`canRotate: 1`**.
  - **0** `InteractableObject` components attached to child collider GameObjects.
  - All **4** accepted child `BoxCollider`s remain completely intact at unit scale `(1, 1, 1)`:
    - `Col_Base`: `Center (0.0111, 0.0468, 0)`, `Size (0.222, 0.0936, 0.222)`, local Z = `0.00°` (exact **`+0.0111 m` local X non-central base offset** preserved).
    - `Col_LowerArm`: `Pos (0.1234, 0.2042, 0)`, `Center (0, 0, 0)`, `Size (0.3528, 0.0433, 0.0279)`, quaternion `(0, 0, 0.422618, 0.906308)` = **`+50.00°` local Z**.
    - `Col_UpperArm`: `Pos (0.0848, 0.4001, 0)`, `Center (0, 0, 0)`, `Size (0.3303, 0.0409, 0.0279)`, quaternion `(0, 0, -0.284015, 0.958820)` = **`-33.00°` local Z**.
    - `Col_Head`: `Center (-0.1354, 0.4693, 0)`, `Size (0.2021, 0.1614, 0.1826)`, local Z = `0.00°`.
  - Existing FBX link (`guid: d8336fbd4d684a84e834a5e3c9bbfc82`), material overrides, and unit-scale transforms remain intact.
- **Complete Scene, Scripts, Metadata & Scope Isolation:**
  - Exactly **6** interactive object instances across 5 interactive prefabs: `Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, and `LampArchitect`; fixed furniture (`DeskBig`, `DeskMat`, `Monitor`, `DesktopPC`, `OfficeChair`, and room slabs) remain non-interactable (`0` `InteractableObject`s).
  - Both `PlacementSurface` components (`DeskBig/Colliders/Col_Tabletop` `isOverlaySurface: 0`; `DeskMat` `isOverlaySurface: 1`) and both preview materials (`M_Interaction_PreviewValid`, `M_Interaction_PreviewInvalid`) remain intact and wired in `Module3Scene.unity`.
  - `maxInteractionDistance: 3`, `rotationStepDegrees: 45`, **`logSameFrameSyncVerification: 0`** (disabled in saved scene), `0` scene-level `InteractableObject`s, `0` persisted `__PlacementPreview_*` objects, and **0 persisted Play Mode Transform changes** (`11/11` `PrefabInstance`s identical to baseline `f23b4e2`; `Module3Scene.unity` `+366/-0`).
  - Stage B HUD layout preserved (`540 × 44` `PromptPanel`, `0` `GraphicRaycaster`, `0` `EventSystem`).
  - All 5 Stage C.1 scripts remain completely unchanged; **0** object-specific manipulation scripts added (`PlayerMovement.cs` and `MouseLook.cs` `diff = 0`).
  - Tasks 5.3–5.5 intact: **`31` scene `BoxCollider`s** (`25` furniture + `6` architectural), `1` `CharacterController`, `0` `Rigidbody`s, `Main Camera Near = 0.05 m`, `MouseLook 0.12`, `PlayerMovement 2`.
  - Metadata pairing: **`86/86`** Assets items paired with `.meta` files (`0` missing, `0` orphan, `0` nested `.git`).
  - Other modules, `ProjectSettings/`, and Web Portal untouched; `TASKS.md` line 68 remains `[/]`.
  - **Zero blocking discrepancies.** *(The two previously documented non-blocking Stage C.1 cosmetic/serialization notes remain unchanged.)*

### 20.4. Stage C.3 Technical Findings & Research Significance

1. **Shared Prefab Propagation & Independent Runtime State (`C3-01`–`C3-04`):** Attaching `InteractableObject` once to `SpeakerDesktop.prefab` with a blank `displayName` automatically enables both `SpeakerLeft` and `SpeakerRight` while preserving distinct per-instance display labels (`gameObject.name` fallback), isolated `MaterialPropertyBlock` highlight snapshots, independent ghost previews, and independent `Transform` commits.
2. **Unified Multi-Collider Root Resolution (`C3-05`):** Aiming at any of `LampArchitect`'s four child colliders (`Col_Base`, `Col_LowerArm`, `Col_UpperArm`, `Col_Head`) resolves cleanly to the single root `InteractableObject` via `hit.collider.GetComponentInParent<InteractableObject>()`, validating identical Pattern A and Pattern B handling with zero child marker scripts.
3. **Non-Central Base Pivot Compensation & Elevated Overhang Separation (`C3-07`, `C3-08`):** `InteractableObject.CacheCollidersAndPlacementGeometry()` isolates `Col_Base` via `BaseSupportVerticalBandMeters = 0.02 m`, centering tabletop containment and `DeskMat` 2D SAT strictly on the physical resting base (`+0.0111 m` local X offset) rather than the overall asymmetric bounding envelope—allowing the upper arm/head to overhang naturally inside open air while still blocking desk-edge base overhang.
4. **Full Multi-Collider Rotated OBB Validation (`C3-09`, `C3-10`):** `PlacementValidator` evaluates **all four** `LocalBoxColliderInfo` entries (including `+50°` and `-33°` rotated OBBs) with full unshrunk half-extents and `ComputeWorldBoxMinY()`, rejecting lateral/rear intersections of `LampArchitect`'s shade and arms against `NorthWall` and `SpeakerLeft` without needing object-specific collision code.
5. **Complete Generic Pipeline Validation Across All 6 Approved Objects:** All six interactive objects—spanning single-collider, shared-prefab, elongated, miniature, and multi-collider rotated OBB hierarchies—now run on the exact same five Stage C.1 runtime scripts without a single object-specific script.

### 20.5. Stage C.3 Formal Acceptance Verdict & Stage D Readiness Assessment

- **Stage C.3 Final Verdict:** **COMPLETED & ACCEPTED (`PASS`)** *(overall Task 5.6 remains **`[/]` IN PROGRESS** in `TASKS.md` while Stage D remains pending).*
- **Stage D Readiness Assessment (Final Comprehensive Verification & Task 5.6 Closure): READY.**
  - All 6 approved interactive objects (`Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight`, `LampArchitect`) and both approved `PlacementSurface`s (`DeskBig/Colliders/Col_Tabletop`, `DeskMat`) are wired, runtime-verified across Stages B, C.1, C.2, and C.3, and repository-audited with zero blocking discrepancies.
  - Stage D can proceed upon explicit student authorization to run the final end-to-end multi-object acceptance matrix (`TC-5.6-01`–`TC-5.6-12`), full Tasks 5.3–5.5 regression check, optional clean non-overlapping `LampArchitect` same-frame sync diagnostic retry if desired, and final Task 5.6 `[x]` closure.

---

## 21. Stage D — Final Comprehensive Verification & Formal Task 5.6 Acceptance

Stage D consolidates all student-confirmed end-to-end Play Mode verification in Unity Editor `6000.6.3f1`, previously accepted stage records (Stages A, B, C.1, C.2, and C.3), verbatim `TC-5.6-07a` Console diagnostic logs, and the final independent repository audit to formally close **Phase 5 – Task 5.6**.

### 21.1. Final Consolidated Acceptance Matrix (`13/13 PASS`)

*(Attribution Policy: Runtime Play Mode behaviors and Console diagnostics below were executed and confirmed by the student in Unity Editor `6000.6.3f1`. The AI agent did **not** independently execute Unity Editor Play Mode; agent verification covers static source-code analysis, deterministic `float32` geometry tests, serialized scene/prefab/material YAML inspection, `.meta` pairing, and Git diff auditing.)*

| Test ID | Verification Criterion | Evidence & Attribution | Result |
|---|---|---|---|
| **TC-5.6-01** | Compilation, `.meta` integrity, and Inspector wiring | Student-confirmed Unity `6000.6.3f1` clean compilation (`0` errors/warnings); Agent-verified `86/86` paired `.meta` files, 5 scripts, 2 preview materials, 5 interactive prefabs, 2 `PlacementSurface`s, and `Module3Scene.unity` wiring | **PASS** |
| **TC-5.6-02** | Center-screen hover, crosshair feedback, and `3 m` reach limit | Student-confirmed Stage B + Stage D Play Mode across all 6 objects; Agent-verified `ViewportPointToRay(0.5, 0.5, 0)` & `maxInteractionDistance: 3` | **PASS** |
| **TC-5.6-03** | Occlusion prevention | Student-confirmed Stage B + Stage D Play Mode; Agent-verified solid-layer `raycastLayerMask.m_Bits: 19` & nearest-hit occlusion ordering | **PASS** |
| **TC-5.6-04** | `LampArchitect` child collider root resolution | Student-confirmed Stage C.3 (`C3-05`) + Stage D Play Mode; Agent-verified root-only `InteractableObject` on `LampArchitect.prefab` & `GetComponentInParent<InteractableObject>()` | **PASS** |
| **TC-5.6-05** | `SpeakerLeft` and `SpeakerRight` instance independence | Student-confirmed Stage C.3 (`C3-01`–`C3-04`) + Stage D Play Mode; Agent-verified shared `SpeakerDesktop.prefab` (`displayName` blank, `0` scene overrides) | **PASS** |
| **TC-5.6-06** | Translation, `45°` rotation, and in-place rotation | Student-confirmed Stages C.1–C.3 + Stage D Play Mode; Agent-verified `rotationStepDegrees: 45` & `Quaternion.Euler(0, yaw, 0)` | **PASS** |
| **TC-5.6-07a** | Same-frame `Physics.SyncTransforms()` verification | Student-supplied verbatim Unity Console logs for `Mug` (`Frame=2462`, `0.304m > 0.136m`, `PASS`) and `SpeakerLeft` (`Frame=8274`, `0.320m > 0.165m`, `PASS`) on the shared commit path (`LampArchitect` supplementary run recorded accurately as `INCONCLUSIVE`); Agent-verified single `Physics.SyncTransforms()` (`PlayerInteraction.cs:514`) & saved `logSameFrameSyncVerification: 0` | **PASS** |
| **TC-5.6-07b** | Next-frame placement and hover behavior | Student-confirmed Stages C.1–C.3 + Stage D Play Mode | **PASS** |
| **TC-5.6-08** | Invalid surface and tabletop boundary rejection | Student-confirmed Stages C.1–C.3 + Stage D Play Mode; Agent-verified `MinSurfaceNormalDot = 0.95f` & exact local 4-corner containment (`±0.001 m`) | **PASS** |
| **TC-5.6-09** | Furniture, wall, and `Player` overlap rejection | Student-confirmed Stages C.1–C.3 + Stage D Play Mode; Agent-verified full unshrunk (`0 m` shrink) OBB `OverlapBoxNonAlloc` across all child colliders | **PASS** |
| **TC-5.6-10** | `DeskMat` transition and support contact validation | Student-confirmed Stages C.1–C.3 + Stage D Play Mode; Agent-verified conservative 2D SAT (`+1e-5 m`), `MaxSupportHeightDeltaMeters = 0.005f` (`5 mm`), & `SurfaceContactToleranceMeters = 0.002f` (`2 mm`) | **PASS** |
| **TC-5.6-11** | Cancellation, focus loss, and rapid input handling | Student-confirmed Stages C.1–C.3 + Stage D Play Mode (`TC-5.6-C09`, `TC-5.6-C12`); Agent-verified `isHoldingObject`, `HasUsablePreview()`, `TryBeginHolding()`, & `CancelHolding()` | **PASS** |
| **TC-5.6-12** | Full Tasks 5.3–5.5 regression suite | Student-confirmed Stage D Play Mode regression (`0` failures); Agent-verified untouched `PlayerMovement.cs` (`2 m/s`), `MouseLook.cs` (`0.12`, `±80°`), `Main Camera` (`Near = 0.05 m`), `31` `BoxCollider`s, `1` `CharacterController`, `0` `Rigidbody`s | **PASS** |

- **Overall Final Acceptance Result:** **`13/13 PASS`**.

### 21.2. Preserved Experimental Physics Sync Evidence (`TC-5.6-07a`)

All three previously recorded student-supplied Unity `6000.6.3f1` Console runs are preserved verbatim without alteration, fabrication, or retroactive modification:

| Object | Frame | Separation | `MinDistinct` | `SameFrameHitNew` | `SameFrameHitOld` | Result | Role |
|---|---:|---:|---:|:---:|:---:|:---:|---|
| **`Mug`** | `2462` | `0.304 m` | `0.136 m` | `True` | `False` | **`PASS`** | Primary same-frame sync proof |
| **`SpeakerLeft`** | `8274` | `0.320 m` | `0.165 m` | `True` | `False` | **`PASS`** | Shared-prefab same-frame sync proof |
| **`LampArchitect`** | `30159` | `0.053 m` | `0.242 m` | `True` | `True` | **`INCONCLUSIVE`** | Supplementary run (below minimum separation) |

- **Verbatim Preserved Console Logs:**
  - `Mug`: `[Module 3 - TC-5.6-07a Same-Frame Sync] Frame=2462 | Object=Mug | OldPos=(-0.820, 0.750, 2.160) -> NewPos=(-1.117, 0.750, 2.226) | Separation=0.304m (MinDistinct=0.136m) | SameFrameHitNew=True | SameFrameHitOld=False | Result=PASS`
  - `SpeakerLeft`: `[Module 3 - TC-5.6-07a Same-Frame Sync] Frame=8274 | Object=SpeakerLeft | OldPos=(-0.628, 0.750, 2.355) -> NewPos=(-0.554, 0.750, 2.667) | Separation=0.320m (MinDistinct=0.165m) | SameFrameHitNew=True | SameFrameHitOld=False | Result=PASS`
  - `LampArchitect`: `[Module 3 - TC-5.6-07a Same-Frame Sync] Frame=30159 | Object=LampArchitect | OldPos=(-0.772, 0.750, 2.814) -> NewPos=(-0.742, 0.750, 2.823) | Separation=0.053m (MinDistinct=0.242m) | SameFrameHitNew=True | SameFrameHitOld=True | Result=INCONCLUSIVE (move object farther so old and new footprints do not overlap)`
- **Exact Methodological Interpretation of `LampArchitect` (`INCONCLUSIVE`):** Because `Separation = 0.053 m` did not satisfy the minimum probe-separation requirement (`MinDistinct = 0.242 m`), the moved object's collider geometry may legitimately cover the old probe point; consequently, this run cannot distinguish stale PhysX state from valid geometric overlap (and that specific overlap cause is not claimed as independently proven). As supplementary evidence, it does not invalidate the successful `Mug` and `SpeakerLeft` verifications of the single shared `PlayerInteraction.CommitValidPlacement()` path. No `LampArchitect` retry or additional `Keyboard`/`WirelessMouse` diagnostic logs were fabricated.

### 21.3. Final Independent Repository, Architecture & Metadata Audit (`2026-12-22`)

*(Verified directly on disk via read-only Python & Git CLI audit against accepted Task 5.5 baseline `f23b4e2`.)*

- **Runtime Architecture (5 Scripts — Zero Object-Specific Manipulation Scripts):**
  - [InteractableObject.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractableObject.cs) (`726` lines), [InteractionHUD.cs](../../../unity-projects/module3-game/Assets/Scripts/InteractionHUD.cs) (`180` lines), [PlayerInteraction.cs](../../../unity-projects/module3-game/Assets/Scripts/PlayerInteraction.cs) (`799` lines), [PlacementSurface.cs](../../../unity-projects/module3-game/Assets/Scripts/PlacementSurface.cs) (`224` lines), and [PlacementValidator.cs](../../../unity-projects/module3-game/Assets/Scripts/PlacementValidator.cs) (`774` lines) — balanced syntax, zero legacy `UnityEngine.Input`, zero `Cursor.lockState`/`Cursor.visible` writes, zero `.materials` cloning, zero `Shader.Find`, zero `<Keyboard>/escape`, exact `MaxSupportHeightDeltaMeters = 0.005f`, conservative 2D SAT (`distance > (radiusA + radiusB) + SatSeparationEpsilon`), full unshrunk OBBs (`fullHalfExtents = boxInfo.Size * 0.5f`), explicit lifecycle guards (`isHoldingObject`, `HasUsablePreview()`, `TryBeginHolding()`), and **exactly 1** executable `Physics.SyncTransforms()` call (`PlayerInteraction.cs:514`).
- **Prefab & Scene Configuration:**
  - **5** interactive prefabs propagating cleanly to **6** approved scene instances: `Mug`, `Keyboard`, `WirelessMouse`, `SpeakerLeft`, `SpeakerRight` (shared `SpeakerDesktop.prefab`, blank `displayName`, `0` scene-level `InteractableObject`s), and `LampArchitect` (`4` preserved child `BoxCollider`s: `Col_Base` `+0.0111 m` local X, `Col_LowerArm` `+50.00°` Z, `Col_UpperArm` `-33.00°` Z, `Col_Head`).
  - **2** approved `PlacementSurface` components (`DeskBig/Colliders/Col_Tabletop` `isOverlaySurface: 0`, `DeskMat` `isOverlaySurface: 1`) and **2** URP Transparent preview materials (`M_Interaction_PreviewValid`, `M_Interaction_PreviewInvalid`) wired by exact GUID in `Module3Scene.unity`.
  - `PlayerInteraction`: `maxInteractionDistance: 3`, `rotationStepDegrees: 45`, `logSameFrameSyncVerification: 0`, `raycastLayerMask.m_Bits: 19`; `InteractionCanvas` preserved (`540 × 44` `PromptPanel`, `0` `GraphicRaycaster`, `0` `EventSystem`); `0` persisted `__PlacementPreview_*` objects; `0` persisted Play Mode Transform mutations (`11/11` `PrefabInstance`s identical to `f23b4e2`).
- **Tasks 5.3–5.5 Regression Integrity:** `PlayerMovement.cs` (`diff = 0`, `moveSpeed: 2`), `MouseLook.cs` (`diff = 0`, `mouseSensitivity: 0.12`, `minPitch: -80`, `maxPitch: 80`), `Main Camera` (`near: 0.05`, `far: 1000`, `FOV: 60`), **`31` scene `BoxCollider`s** (`25` furniture + `6` architectural), `1` `CharacterController`, `0` `Rigidbody`s.
- **Repository, Metadata & Scope Hygiene:** **`86/86`** Unity `Assets/` items have valid paired `.meta` files (`0` missing, `0` orphan, `0` nested `.git`); `0` edits to `ProjectSettings/`, `Packages/`, Modules 1/2/4, Web Portal, or CI; `0` Unity cache or IDE artifacts in working tree; branch `feature/phase5-module3-webgame`, HEAD `f23b4e2`.

### 21.4. Final Implementation Architecture & Research Synthesis

Task 5.6 demonstrates a cohesive, lightweight, entirely client-side 3D spatial interaction pipeline in Unity `6000.6` built from nine core computer-graphics and physics principles:
1. **Camera Raycasting:** Resolution-independent `Camera.ViewportPointToRay(0.5, 0.5, 0)` cast at `[DefaultExecutionOrder(10)]` (after `MouseLook [-10]` and `PlayerMovement [0]`) so every ray originates from the exact final same-frame camera near plane (`0.05 m`) with `3.0 m` reach and solid-occluder nearest-hit ordering.
2. **Collider-Based Object Targeting:** Unified `hit.collider.GetComponentInParent<InteractableObject>()` resolves both single-collider root prefabs (Pattern A) and multi-collider child hierarchies (`LampArchitect`, Pattern B) to the furniture root without custom tags or physics layers.
3. **Root-Relative Coordinate Transformations:** Precomputing `LocalBoxColliderInfo` (`RelativeCenter`, `RelativeRotation`, `Size`) and bottom-band support geometry (`LocalBottomY`, `LocalSupportCenterXZ`, `LocalSupportHalfExtentsXZ`) once in `Awake()` makes validation invariant to initial world position and yaw (`0°`/`180°`) and handles non-central base pivots (`LampArchitect.Col_Base` `+0.0111 m`).
4. **Translation & Rotation:** Aim-driven horizontal translation paired with clean scalar-angle `Quaternion.Euler(0f, candidateYawDegrees, 0f)` (`45°` per `R` press) preserves zero pitch/roll across arbitrarily many rotations while keeping the real object stationary behind a collider-free translucent ghost preview until valid confirmation.
5. **Exact Rotated Rectangular Footprint Containment:** Transforming all 4 exact, un-inset rotated base corners into `DeskBig.Col_Tabletop`'s local `BoxCollider` space (`±0.001 m` tolerance) prevents diagonal overhang across elongated and rotated shapes (`Keyboard` `~0.439 m` diagonal) without hardcoding world bounds.
6. **Conservative 2D Separating Axis Theorem (SAT):** Four-axis 2D SAT on horizontal XZ with a conservative `+1e-5 m` (`0.01 mm`) separation margin detects 100% of partial `DeskMat` edge/corner intersections—even when 0/5 discrete downward rays land on the mat—and elevates cleanly to `Y = 0.753 m` within the preserved `5 mm` `MaxSupportHeightDeltaMeters` limit.
7. **Full Unshrunk OBB Collision Validation:** Every child `BoxCollider` is tested with unshrunk half-extents via `Physics.OverlapBoxNonAlloc` (with explicit buffer-saturation growth up to `128` and fail-closed safety), restricting the `2 mm` vertical contact tolerance exclusively to bottom-face flush contact on approved `PlacementSurface`s (`ComputeWorldBoxMinY()`).
8. **Explicit Physics Transform Synchronization:** Because `DynamicsManager.asset` disables `Auto Sync Transforms` (`m_AutoSyncTransforms = 0`), calling `Physics.SyncTransforms()` **once** right after atomic `SetPositionAndRotation()` guarantees immediate same-frame PhysX broadphase consistency without per-frame broadphase churn or `Rigidbody` overhead.
9. **Generic Prefab-Based Component Reuse:** All six interactive objects—spanning compact, wide, miniature, shared-prefab, and multi-collider tilted-OBB assets—operate cleanly through the exact same five runtime scripts with zero object-specific interaction code.

### 21.5. Consolidated Known Limitations & Design Trade-Offs

1. **Unit-Scale Upright & Horizontal Scope Assumption:** Targets Module 3's unit-scale (`1, 1, 1`), upright furniture transforms and horizontal placement surfaces (`DeskBig.Col_Tabletop`, `DeskMat`); not generalized to arbitrarily scaled, tilted, or sheared hierarchies.
2. **Primitive `BoxCollider` Approximation Envelopes:** Collision boundaries inherit Task 5.5's fitted cuboid approximations around curved geometries (`Mug`, `LampArchitect`).
3. **Conservative Lateral Collision Contact Behavior:** Full unshrunk (`0 m` shrink) OBB checks reject strictly zero-gap face-to-face placement, expecting `~1–2 mm` practical clearance between neighboring desktop props.
4. **Intentional `3 mm` Elevation Step on Partial `DeskMat` Overlap:** Elevating any footprint intersecting `DeskMat` (`Y = 0.753 m`) prevents `3 mm` mat clipping at the trade-off of a `3 mm` vertical gap beneath portions overhanging the bare `0.750 m` tabletop.
5. **No Persistent Furniture-Layout Save/Load System:** Rearranged object transforms persist only within the active runtime session (consistent with the client-side PoC scope).
6. **Supplementary `LampArchitect` `TC-5.6-07a` `INCONCLUSIVE` Run:** Documented transparently in Section 21.2; does not invalidate shared commit-path sync verification proven by `Mug` and `SpeakerLeft`.
7. **Desktop Unity Editor Verification Only:** WebGL build export, build size/compression/decompression fallback, browser compatibility, keyboard focus capture, and iframe Pointer Lock behavior remain unverified until **Tasks 5.7–5.9**.

### 21.6. Formal Task 5.6 Acceptance Verdict & Readiness Assessment for Task 5.7

- **Stage D Final Verdict:** **COMPLETED & ACCEPTED (`PASS`)**
- **Overall Phase 5 – Task 5.6 Final Verdict:** **COMPLETED & ACCEPTED (`[x]` in `TASKS.md`)** — `13/13` acceptance criteria verified with zero blocking repository discrepancies.
- **Readiness Assessment for Task 5.7 (Export Unity Web Build into `modules/module3-webgame/`): READY.**
  - All desktop gameplay, collision, interaction, and HUD features are complete, regression-verified, and clean of Console errors/warnings, with zero runtime `Shader.Find()` calls (both preview materials are serialized asset references so URP shader variants remain preserved in builds) and `WebGLInput.stickyCursorLock` already prepared in `MouseLook.cs`.
  - Task 5.7 should verify Web Build Support availability in Unity `6000.6.3f1`, export a self-contained Web build into `modules/module3-webgame/` with relative paths, and explicitly audit build size, compression/decompression fallback settings, and static hosting compatibility for GitHub Pages (with portal `#/module3` integration and cross-browser/iframe Pointer Lock testing following in Tasks 5.8–5.9).
