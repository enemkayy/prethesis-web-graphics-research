# Phase 5 – Task 5.3: WASD Character Movement (Stages A, B & C)

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.3 (Stage A: Player & Camera Rig Verification — Completed; Stage B: `PlayerMovement.cs` Implementation — Completed; Stage C: Unity Editor Compilation, Attachment & Play Mode Runtime Verification — Completed)
- **Development Branch:** `feature/phase5-module3-webgame`
- **Target Scene:** `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity`
- **Primary Script:** `unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs`
- **Engine Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, Universal Render Pipeline (URP `17.6.0`), Input System (`1.20.0`, New Input System only), C#
- **Last Updated:** 2026-12-21
- **Status:** **Task 5.3 COMPLETED (`[x]` in `TASKS.md`)** — Stage A serialized rig verification, Stage B `PlayerMovement.cs` implementation, and Stage C student-observed Play Mode runtime testing plus independent agent repository verification are all completed and accepted; ready to proceed to **Task 5.4 (Mouse-Look Camera Controls)**.

---

## 1. Research Objectives and Scope

### 1.1. Research Objectives

Task 5.3 transitions `Module3Scene.unity` from the static furnished study/workspace room completed in Task 5.2 into a navigable first-person interactive space. Specifically, Task 5.3 aims to:

1. **Verify the First-Person Player Rig (Stage A):** Confirm that the student-created `Player` hierarchy, `CharacterController` capsule geometry, and child `Main Camera` eye-height transform match the planned metric specification without disturbing the Task 5.2 room architecture, lighting, materials, or furniture layout.
2. **Implement Collision-Aware WASD Locomotion (Stage B):** Author a minimal, well-commented C# `MonoBehaviour` (`PlayerMovement.cs`) using Unity's `CharacterController`, `CharacterController.Move()`, `Time.deltaTime`, and a dedicated runtime-created New Input System `InputAction`.
3. **Establish Yaw-Relative Movement Mathematics:** Express planar WASD movement in terms of the `Player` GameObject's local basis vectors (`transform.right` and `transform.forward`) so that Task 5.4 mouse-look yaw rotation will integrate directly without rewriting locomotion.
4. **Implement Explicit Gravity and Floor Grounding:** Demonstrate why `CharacterController.Move()` requires manual vertical velocity integration using `Physics.gravity.y` and a small downward grounding velocity to remain stably seated on the room floor.
5. **Prepare Reproducible Runtime Verification (Stage C):** Define clear manual Editor attachment instructions and objective Play Mode acceptance tests while strictly distinguishing verified static evidence from pending runtime observations.

### 1.2. Scope Boundaries

- **In Scope (Task 5.3):**
  - Independent serialized YAML verification of `Player`, `CharacterController`, and child `Main Camera` in `Module3Scene.unity`.
  - `unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs` for keyboard-only WASD planar movement and vertical gravity/grounding.
  - Research notes and Stage C runtime testing checklist.
- **Out of Scope / Deferred to Later Tasks:**
  - First-person mouse-look camera rotation and browser Pointer Lock / cursor management (**Task 5.4**).
  - Furniture collider setup, physics layer configuration, and full collision-boundary acceptance testing (**Task 5.5**).
  - `Physics.Raycast()` object selection, movement, rotation, and placement (**Task 5.6**).
  - Unity Web build export, compression verification, Web Portal `#/module3` integration, and cross-browser testing (**Tasks 5.7–5.9**).
  - Extra gameplay mechanics (jumping, crouching, sprinting, flying, head-bobbing, or `Rigidbody`-based physics).

---

## 2. First-Person Player Architecture

In a first-person 3D application, locomotion and camera viewing are decoupled through a simple two-node parent-child hierarchy:

```text
Player (Root GameObject)
│  Transform: Position (0, 0.02, -1.5), Rotation (0, 0, 0), Scale (1, 1, 1)
│  Components: CharacterController, PlayerMovement (attached in Stage C)
│
└── Main Camera (Child GameObject)
       Transform (Local): Position (0, 1.6, 0), Rotation (0, 0, 0), Scale (1, 1, 1)
       Components: Camera (Perspective, FOV 60°), AudioListener, UniversalAdditionalCameraData
```

### Architectural Rationale

1. **Single Spatial Anchor (`Player`):** The parent `Player` GameObject represents the user's physical body in the room. Its origin (`local Y = 0`) sits at the base of the `CharacterController` inner capsule (`Center = (0, 0.9, 0)`, `Height = 1.8 m`), so `Player.position.y` corresponds directly to floor-level feet elevation.
2. **Automatic Camera Follow via Transform Inheritance:** Parenting `Main Camera` under `Player` at local offset `(0, 1.6, 0)` places the virtual eye at realistic human standing eye height (`~1.6 m` above the feet). Whenever `CharacterController.Move()` translates `Player`, Unity automatically updates `Main Camera`'s world position with zero additional camera-follow script code.
3. **Clean Axis Separation for Future Mouse-Look (Task 5.4):**
   - Horizontal **yaw** (turning left/right around the vertical `Y` axis) will rotate the parent **`Player`** GameObject, which simultaneously rotates `transform.forward`, `transform.right`, and the child `Main Camera`.
   - Vertical **pitch** (looking up/down around the local `X` axis) will tilt only the child **`Main Camera`**, preventing the capsule collider from tilting into the floor or walls and keeping `PlayerMovement` strictly horizontal.
4. **Spawn Clearance Inside `Module3Scene`:** Placing `Player` at `(0, 0.02, -1.5)` facing `+Z` positions the user in the open southern floor area (`4.035 m` clear depth south of `OfficeChair`), looking directly toward the workstation (`OfficeChair` at `Z = 1.40 m`, `DeskBig` at `Z = 2.43 m`), `1.50 m` clear of `SouthWall` (`Z = -3.00 m`) and `3.00 m` clear of both `WestWall` and `EastWall`.

---

## 3. `CharacterController` vs. `Rigidbody`

Unity provides two primary mechanisms for moving a 3D player avatar with collision detection: a kinematic **`CharacterController`** or a dynamic **`Rigidbody`** paired with a `CapsuleCollider`.

| Dimension | `CharacterController` (Selected for Module 3) | Dynamic `Rigidbody` + `CapsuleCollider` |
|---|---|---|
| **Physics Simulation Model** | Kinematic capsule moved explicitly via `Move()` / `SimpleMove()`; unaffected by external forces, impulses, or torque. | Full PhysX rigid-body dynamics (mass, force integration, linear/angular velocity, restitution, friction). |
| **Start / Stop Responsiveness** | Immediate, crisp start and stop with zero inertia drift—ideal for precise indoor inspection and object placement. | Exhibits momentum and friction slide unless heavily damped or velocity-overridden in `FixedUpdate()`. |
| **Collision & Wall Sliding** | Sweeps the capsule along the requested displacement and projects blocked motion smoothly along wall planes without snagging or tipping. | Requires freezing X/Z rotation (`FreezeRotation`), adding a zero-friction `PhysicsMaterial` to prevent wall sticking, and careful continuous collision detection to avoid tunneling. |
| **Gravity Handling** | **Not automatic** with `Move()`; script explicitly integrates `Physics.gravity.y` and grounding velocity. | Handled automatically by PhysX when `useGravity = true`. |
| **Update Loop Timing** | Driven directly in `Update()` with `Time.deltaTime` for responsive per-frame visual motion. | Forces and velocity should be updated in `FixedUpdate()` (`0.02 s` fixed physics timestep) with interpolation enabled for smooth visuals. |
| **Fit for Module 3 Scope** | Best fit: predictable indoor navigation, simple architecture, minimal tuning, clean compatibility with `BoxCollider` room boundaries and Task 5.6 raycast interaction. | Better suited for physics-heavy games (knockback, ragdolls, vehicles, pushing heavy dynamic crates). |

Because `CharacterController` includes its own built-in capsule shape (`Radius = 0.3 m`, `Height = 1.8 m`), attaching a separate `CapsuleCollider` or `Rigidbody` to `Player` would create redundant or conflicting physics representations and is deliberately avoided.

---

## 4. Unity Coordinate Systems and Local-to-World Movement

Unity uses a **left-handed, Y-up** 3D coordinate system (`1 world unit = 1 meter`):

- **`+X`:** Right
- **`+Y`:** Up
- **`+Z`:** Forward

### World Axes vs. Local Basis Vectors

A common beginner mistake is mapping WASD directly to fixed world axes (`Vector3.right` and `Vector3.forward`):

```csharp
// Problematic world-axis approach (ignores where the Player is facing):
Vector3 direction = new Vector3(input.x, 0f, input.y);
```

If `Player` rotates `90°` clockwise around the Y axis (facing `+X`, toward `EastWall`), pressing `W` under fixed world axes would still slide the player toward `+Z` (`NorthWall`)—sideways relative to the camera view.

Instead, `PlayerMovement.cs` constructs the horizontal movement vector as a linear combination of the `Player` `Transform`'s **local basis vectors expressed in world space**:

$$\vec{d}_{\text{world}} = \hat{r}_{\text{player}} \cdot u_x + \hat{f}_{\text{player}} \cdot u_y$$

where:
- $\hat{r}_{\text{player}} = \text{transform.right}$ (the Player's local $+X$ unit vector in world space),
- $\hat{f}_{\text{player}} = \text{transform.forward}$ (the Player's local $+Z$ unit vector in world space),
- $u_x \in [-1, +1]$ is the lateral strafe input (`A = -1`, `D = +1`),
- $u_y \in [-1, +1]$ is the longitudinal forward/backward input (`S = -1`, `W = +1`).

When `Player` has rotation `(0, 0, 0)` in Task 5.3, $\hat{r}_{\text{player}} = (1, 0, 0)$ and $\hat{f}_{\text{player}} = (0, 0, 1)$, so `W` moves toward `+Z` (the workstation), `S` toward `-Z`, `D` toward `+X`, and `A` toward `-X`. When Task 5.4 later rotates `Player` by yaw angle $\theta$ around the Y axis, $\hat{r}_{\text{player}}$ and $\hat{f}_{\text{player}}$ rotate automatically with the player body, requiring zero changes to `PlayerMovement.cs`. Flattening `worldDirection.y = 0f` further guarantees purely planar horizontal translation.

---

## 5. New Input System and the Movement `InputAction`

Task 5.1 verified that `unity-projects/module3-game/ProjectSettings/ProjectSettings.asset` sets `activeInputHandler: 1` (**Input System Package (New) only**, `com.unity.inputsystem` `1.20.0`). Calling legacy `UnityEngine.Input.GetAxis()` would throw an `InvalidOperationException` at runtime.

### Why a Component-Owned Runtime `InputAction`?

For Task 5.3, `PlayerMovement` creates a dedicated, keyboard-only `InputAction` in code rather than modifying the template `Assets/InputSystem_Actions.inputactions` asset or introducing a `PlayerInput` wrapper:

- **Zero External Asset Side Effects:** Preserves `InputSystem_Actions.inputactions` and project-level input settings completely untouched.
- **Self-Contained & Transparent:** Students can read the exact bindings (`<Keyboard>/w`, `s`, `a`, `d`), composite type (`2DVector`), and lifecycle management in one short C# file.
- **Why `Vector2`?** Planar ground movement has two orthogonal degrees of freedom (left/right on `X`, backward/forward on `Y`). A `"2DVector"` composite (`Vector2Composite`) reads all four digital keys together, automatically cancels opposite pairs (`W + S -> y = 0`, `A + D -> x = 0`), and produces `(0, 0)` when all keys are released.

### Explicit Ownership & Lifecycle Management

Runtime-created `InputAction` instances allocate native Input System state and must follow Unity's `MonoBehaviour` lifecycle strictly:

1. **`Awake()`:** Construct the `InputAction` and add its `"2DVector"` composite binding **once**.
2. **`OnEnable()`:** Call `moveAction.Enable()` so the action subscribes to keyboard updates only while the component is active.
3. **`OnDisable()`:** Call `moveAction.Disable()` so disabled components stop polling input (and reset `verticalVelocity = 0f`).
4. **`OnDestroy()`:** Call `moveAction.Dispose()` and null the reference to release native resources cleanly when the object is destroyed or Play Mode ends.

---

## 6. Vector Normalization and Diagonal Speed

If two perpendicular digital keys are held simultaneously (e.g., `W` and `D`), an unnormalized 2D vector has components $(1, 1)$. Its Euclidean magnitude is:

$$\|(1, 1)\| = \sqrt{1^2 + 1^2} = \sqrt{2} \approx 1.4142$$

Multiplying an unnormalized diagonal vector directly by `moveSpeed = 2.0 m/s` would produce a diagonal speed of:

$$v_{\text{diag}} = 2.0 \times \sqrt{2} \approx 2.828\text{ m/s}$$

—moving **41.4% faster** diagonally than along cardinal directions (`W`, `A`, `S`, `D` alone).

### Defense-in-Depth Normalization in `PlayerMovement.cs`

Inspection of `com.unity.inputsystem@1.20.0`'s `Vector2Composite.cs` confirms that the `"2DVector"` composite defaults to `Mode.DigitalNormalized`, which already normalizes `(±1, ±1)` to `(±0.7071, ±0.7071)` (unit length `1.0`). Even so, `PlayerMovement.cs` explicitly enforces magnitude clamping in code:

```csharp
Vector2 clampedInput = Vector2.ClampMagnitude(rawInput, 1f);
```

and checks `if (worldDirection.sqrMagnitude > 1f) worldDirection.Normalize();` after projecting onto the XZ plane. Explicitly clamping via `Vector2.ClampMagnitude(rawInput, 1f)`:
- Guarantees $\|\vec{u}\| \le 1$ even if the composite mode were ever switched to `Digital` (unnormalized) or replaced by an analog stick in future work.
- Preserves zero input `(0, 0)` safely without division-by-zero risks.
- Keeps the mathematical invariant visible directly inside the movement code for educational clarity.

---

## 7. Frame-Rate-Independent Movement

`Update()` executes once per rendered frame, whose elapsed duration `Time.deltaTime` ($\Delta t$, in seconds) varies continuously with scene complexity, VSync, display refresh rate, and browser scheduling (e.g., `~0.0167 s` at 60 FPS, `~0.0333 s` at 30 FPS, `~0.0069 s` at 144 FPS).

### Velocity vs. Displacement

- **Velocity ($\vec{v}$)** is a rate of position change measured in **meters per second (`m/s`)**—for example, `moveSpeed = 2.0 m/s`.
- **Displacement ($\Delta \vec{p}$)** is the actual distance moved during a single frame, measured in **meters (`m`)**:

$$\Delta \vec{p} = \vec{v} \cdot \Delta t$$

If a script passed raw velocity `horizontalVelocity` directly to `CharacterController.Move()` without multiplying by `Time.deltaTime`, a user running at 120 FPS would move twice as fast as a user running at 60 FPS. Multiplying the combined velocity vector by `Time.deltaTime` ensures that holding `W` for `1.0` second covers a distance of approximately `2.0 m` regardless of frame rate:

- At 30 FPS ($\Delta t \approx 0.0333\text{ s}$): `30 frames × (2.0 m/s × 0.0333 s) ≈ 2.0 m` traveled over `1.0 s`.
- At 60 FPS ($\Delta t \approx 0.0167\text{ s}$): `60 frames × (2.0 m/s × 0.0167 s) ≈ 2.0 m` traveled over `1.0 s`.
- At 144 FPS ($\Delta t \approx 0.00694\text{ s}$): `144 frames × (2.0 m/s × 0.00694 s) ≈ 2.0 m` traveled over `1.0 s`.

*(Note: This is a theoretical kinematic calculation for constant frame intervals; Task 5.3 runtime verification performs qualitative manual checks in Unity Editor Play Mode rather than multi-FPS quantitative speed benchmarking.)*

Guarding `if (deltaTime <= 0f) return;` also protects against issuing zero-displacement `Move()` calls when `Time.timeScale == 0` (paused state), which could otherwise clear `characterController.isGrounded`.

---

## 8. Gravity, Vertical Velocity, and Grounding

Unlike `CharacterController.SimpleMove()` (which applies gravity implicitly but restricts vertical control), `CharacterController.Move()` moves strictly by the exact 3D displacement vector supplied to it and **does not apply gravity automatically**.

### Semi-Implicit Euler Gravity Integration

Verified in `unity-projects/module3-game/ProjectSettings/DynamicsManager.asset` (line 7), the project's vertical gravitational acceleration is `Physics.gravity.y = -9.81 m/s²`. While airborne (`!characterController.isGrounded`), vertical velocity is updated each frame via semi-implicit Euler integration:

$$v_y(t + \Delta t) = v_y(t) + g_y \cdot \Delta t$$
$$\Delta y = v_y(t + \Delta t) \cdot \Delta t$$

This update executes every `Update()` independently of WASD input, so gravity still brings the Player onto the floor and holds them grounded when standing still.

### Why a Small Negative Grounding Velocity (`-2 m/s`) Is Required

`CharacterController.isGrounded` is not computed passively; it reflects whether the **most recent `Move()` call** registered a downward collision (`CollisionFlags.Below`).

- **If `verticalVelocity` were set to `0 m/s` while grounded:** The next `Move()` call would have $\Delta y = 0$, failing to push the capsule against the `Floor` collider. Consequently, `isGrounded` can flicker `true -> false -> true` across alternating frames.
- **If `verticalVelocity` kept accumulating gravity while grounded:** After 10 seconds of standing still, $v_y$ would reach `-98.1 m/s`, causing an unnatural instantaneous plunge if the player ever stepped off a ledge.
- **Solution (`GroundedVerticalVelocity = -2f` m/s):** While `characterController.isGrounded` is `true`, `verticalVelocity` is held at a constant `-2.0 m/s` (never accumulating). Combined with the Stage A setting `Min Move Distance = 0`, even high-frame-rate tiny downward sweeps (`-2.0 × 0.002 = -0.004 m` at 500 FPS) are still evaluated by PhysX, keeping `isGrounded` continuously `true` with stable standing height.
- **Immediate Landing Reset:** Checking `(collisionFlags & CollisionFlags.Below) != 0` right after the single `characterController.Move()` call immediately clamps any larger residual falling speed back to `-2.0 m/s` on the exact frame of touchdown.
- **Skin Width Resting Height Note:** Because the `CharacterController` has `Center = (0, 0.9, 0)`, `Height = 1.8 m`, and `SkinWidth = 0.03 m`, the inner capsule bottom lies at `local Y = 0.0` while its outer PhysX contact skin extends `0.03 m` below (`local Y = -0.03 m`). Resting against `Floor` (`Y = 0.00 m`) therefore yields a slightly positive `Player.position.y` near `SkinWidth`, subject to PhysX solver tolerances and floating-point precision rather than a single universally guaranteed exact constant. In Stage C Unity Editor Play Mode testing on this scene, the observed grounded `Player` height settled at `Y = 0.02999987 m` (approximately `0.03 m`), matching expected PhysX `CharacterController` behavior.

---

## 9. Student-Created Player and Camera Configuration (Stage A Verification)

To maintain strict research attribution (`AGENTS.md` §4.4 and §6.5), student-reported configuration is documented separately from independent agent-verified YAML inspection.

### 9.1. Student-Reported Setup (Observed in Unity Editor)

- The student manually created the `Player` root GameObject in `Assets/Scenes/Module3Scene.unity`, added a `CharacterController` component, configured its Transform and capsule properties, and reparented the existing `Main Camera` as a child of `Player` at eye-height offset `(0, 1.6, 0)`.
- Student-provided Inspector screenshots confirmed the intended values for `Player`, `CharacterController`, and `Main Camera`.

### 9.2. Agent-Verified Serialized Scene Audit (`Module3Scene.unity`)

Independently inspected directly from `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity` (commit `2394c30`, `1,952` lines):

#### Root Hierarchy (`SceneRoots`, lines 1946–1952)
Exactly four root GameObjects in order:
1. `RoomRoot` (`Transform &2086490595`, lines 1817–1850) — identity transform `(0, 0, 0)` / `(0, 0, 0)` / `(1, 1, 1)`.
2. `Lighting` (`Transform &2108393264`, lines 1851–1882) — identity transform, child `RoomLight`.
3. `FurnitureRoot` (`Transform &1639736275`, lines 1369–1410) — identity transform, 11 connected `PrefabInstance` children.
4. `Player` (`Transform &1898920105`, GameObject `&1898920104`, lines 1585–1642) — child `Main Camera` (`Transform &961739753`).

#### `Player` Transform & `CharacterController` (Lines 1585–1642)

| Property | Expected Value | Serialized YAML Value (`Module3Scene.unity`) | Line(s) | Status |
|---|---|---|---|---|
| `GameObject.m_Name` | `Player` | `Player` (`m_IsActive: 1`) | 1596, 1601 | Exact Match |
| `m_Father` | Scene Root (`0`) | `{fileID: 0}` | 1616 | Exact Match |
| `m_Children` | `[Main Camera]` | `[{fileID: 961739753}]` | 1614–1615 | Exact Match |
| `m_LocalPosition` | `(0, 0.02, -1.5)` | `{x: 0, y: 0.02, z: -1.5}` | 1611 | Exact Match |
| `m_LocalRotation` | `(0, 0, 0)` | `{x: 0, y: 0, z: 0, w: 1}` (Euler `(0, 0, 0)`) | 1610, 1617 | Exact Match |
| `m_LocalScale` | `(1, 1, 1)` | `{x: 1, y: 1, z: 1}` | 1612 | Exact Match |
| `CharacterController.m_Enabled` | `1` (Enabled) | `1` | 1634 | Exact Match |
| `m_SlopeLimit` | `45` | `45` | 1638 | Exact Match |
| `m_StepOffset` | `0.2` | `0.2` | 1639 | Exact Match |
| `m_SkinWidth` | `0.03` | `0.03` | 1640 | Exact Match |
| `m_MinMoveDistance` | `0` | `0` | 1641 | Exact Match |
| `m_Center` | `(0, 0.9, 0)` | `{x: 0, y: 0.9, z: 0}` | 1642 | Exact Match |
| `m_Radius` | `0.3` | `0.3` | 1637 | Exact Match |
| `m_Height` | `1.8` | `1.8` | 1636 | Exact Match |

#### `Main Camera` Local Transform & Components (Lines 722–858)

| Property | Expected Value | Serialized YAML Value (`Module3Scene.unity`) | Line(s) | Status |
|---|---|---|---|---|
| `m_Name` / `m_TagString` | `Main Camera` / `MainCamera` | `Main Camera` / `MainCamera` | 735–736 | Exact Match |
| `m_Father` | `Player` (`1898920105`) | `{fileID: 1898920105}` | 857 | Exact Match |
| `m_LocalPosition` | `(0, 1.6, 0)` | `{x: 0, y: 1.6, z: 0}` | 853 | Exact Match |
| `m_LocalRotation` | `(0, 0, 0)` | `{x: 0, y: 0, z: 0, w: 1}` (Euler `(0, 0, 0)`) | 852, 858 | Exact Match |
| `m_LocalScale` | `(1, 1, 1)` | `{x: 1, y: 1, z: 1}` | 854 | Exact Match |
| `Camera` projection & FOV | Perspective, `60°` | `orthographic: 0`, `field of view: 60`, `near: 0.3`, `far: 1000` | 824–827 | Exact Match |
| Retained Components | `Camera`, `AudioListener`, URP camera data | `&961739752`, `&961739751`, `&961739750` | 729–733 | Exact Match |

#### Whole-Scene Structural Integrity Audit
- **Component Class Counts:** `143:CharacterController = 1`, `20:Camera = 1`, `81:AudioListener = 1`, `108:Light = 1`, `65:BoxCollider = 6` (only the 6 architectural room slabs), `114:MonoBehaviour = 2` (`UniversalAdditionalCameraData` on `Main Camera` and `UniversalAdditionalLightData` on `RoomLight`), `54:Rigidbody = 0`, `136:CapsuleCollider = 0`.
- **Task 5.2 Preservation:** All 6 architectural cubes (`Floor`, `Ceiling`, `NorthWall`, `SouthWall`, `EastWall`, `WestWall`), their `BoxCollider`s and Stage C room material GUIDs (`M_Room_Floor`, `M_Room_Wall`, `M_Room_Ceiling`), `RenderSettings` (`m_AmbientMode: 3`, `#A6A09A`), `RoomLight` (Spot, `(0, 2.7, 0)`, Euler `(65, 0, 0)`, Intensity `6`, Range `8`, Inner `55°`, Outer `120°`, Soft Shadows), and all 11 `FurnitureRoot` prefab instances (including `DeskMat`'s `M_Room_DeskMat` override and zero added components) remain completely unchanged.
- **Discrepancies Found:** **None (`0`).**

---

## 10. Actual C# Implementation Walkthrough (`PlayerMovement.cs`)

**Source File:** `unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs` (`266` lines, namespace `Prethesis.Module3`).

### 10.1. Class Attributes, Constants, and State Fields (Lines 20–48)

- **Lines 20–22 (`[DisallowMultipleComponent]`, `[RequireComponent(typeof(CharacterController))]`):** Prevents accidentally attaching duplicate `PlayerMovement` scripts to `Player` and guarantees a `CharacterController` component is present.
- **Line 30 (`GroundedVerticalVelocity = -2f`):** Constant downward grounding velocity (`-2.0 m/s`) applied while standing on the floor.
- **Lines 32–34 (`moveSpeed = 2.0f`):** Inspector-exposed `[SerializeField, Min(0f)]` walking speed in meters per second.
- **Lines 38, 43, 47 (`characterController`, `moveAction`, `verticalVelocity`):** Cached component reference, component-owned `InputAction`, and per-frame vertical velocity scalar.

### 10.2. One-Time Initialization & Lifecycle Management (Lines 58–107, 181–193)

- **`Awake()` (Lines 58–62):** Runs once on load; caches `GetComponent<CharacterController>()` and invokes `InitializeMoveAction()`.
- **`InitializeMoveAction()` (Lines 181–193):** Creates `new InputAction(name: "Move", type: InputActionType.Value, expectedControlType: "Vector2")` and binds a `"2DVector"` composite mapping `Up -> <Keyboard>/w`, `Down -> <Keyboard>/s`, `Left -> <Keyboard>/a`, `Right -> <Keyboard>/d`.
- **`OnEnable()` (Lines 69–72):** Enables `moveAction` whenever the component becomes active.
- **`OnDisable()` (Lines 80–84):** Disables `moveAction` and resets `verticalVelocity = 0f` so inactive components do not poll input or retain stale falling speed.
- **`OnDestroy()` (Lines 91–95):** Calls `moveAction?.Dispose()` and clears the reference to release native Input System resources.
- **`OnValidate()` (Lines 101–107):** Editor-time safeguard clamping negative `moveSpeed` values to `0f`.

### 10.3. Per-Frame Execution Flow (`Update()`, Lines 122–169 & Helpers Lines 204–264)

```text
[One-Time Load] Awake() -> cache CharacterController -> InitializeMoveAction() (WASD 2DVector)
      |
[Component Active] OnEnable() -> moveAction.Enable()
      |
[Every Rendered Frame] Update():
      ├── Guard: characterController != null && moveAction != null && Time.deltaTime > 0
      ├── 1. ComputeHorizontalVelocity() [Lines 204-238]
      │       ├── rawInput = moveAction.ReadValue<Vector2>()
      │       ├── clampedInput = Vector2.ClampMagnitude(rawInput, 1f)
      │       ├── worldDirection = transform.right * clampedInput.x + transform.forward * clampedInput.y
      │       ├── worldDirection.y = 0f; if (sqrMagnitude > 1f) Normalize()
      │       └── return worldDirection * moveSpeed   // m/s
      ├── 2. UpdateVerticalVelocity(deltaTime) [Lines 248-264]
      │       ├── if (characterController.isGrounded) -> verticalVelocity = -2f
      │       └── else -> verticalVelocity += Physics.gravity.y * deltaTime
      ├── 3. totalVelocity = horizontalVelocity + Vector3.up * verticalVelocity
      │      frameDisplacement = totalVelocity * deltaTime   // meters
      ├── 4. collisionFlags = characterController.Move(frameDisplacement)   // single Move() call
      └── 5. Post-Move contact cleanup:
              ├── if (CollisionFlags.Below && verticalVelocity < -2f) -> verticalVelocity = -2f
              └── else if (CollisionFlags.Above && verticalVelocity > 0f) -> verticalVelocity = 0f
      |
[Component Disabled / Exit Play Mode] OnDisable() -> moveAction.Disable(), verticalVelocity = 0f
      |
[Destroyed] OnDestroy() -> moveAction.Dispose()
```

### 10.4. Agent-Executed Static Verification (Stage B Checkpoint)

- Verified `PlayerMovement.cs` syntactically by static inspection against `com.unity.inputsystem@1.20.0` (`InputAction`, `InputActionType.Value`, `AddCompositeBinding("2DVector")`, `.With(...)`, `Enable()`, `Disable()`, `Dispose()`, `ReadValue<Vector2>()`).
- Confirmed zero legacy `UnityEngine.Input` references, zero per-frame `Debug.Log` statements, zero cursor/pointer-lock or rotation mutations, and zero modifications to `Module3Scene.unity`, `InputSystem_Actions.inputactions`, furniture prefabs, materials, or unrelated modules during Stage B.
- *(Historical Checkpoint Note: At the end of Stage B, Unity compilation and Play Mode execution were pending Stage C; actual Stage C verification results are recorded in Section 11 below.)*

---

## 11. Stage C — Runtime Verification, Repository Audit & Final Acceptance (`2026-12-21`)

> **Verification Attribution Policy (`AGENTS.md` §4.4 & §6.5):** Student-observed Unity Editor Play Mode results are strictly separated from independent agent-verified repository and serialized YAML checks. Qualitative manual movement observations are **not** presented as precise quantitative speed or frame-rate benchmarks, and the agent did not independently execute Unity Editor.

### 11.1. Student-Observed Unity Editor & Play Mode Verification

*(Executed and observed manually by the student in Unity Editor `6000.6.3f1`; not independently executed by the AI agent.)*

- **C# Compilation & Attachment:**
  - `PlayerMovement.cs` compiled cleanly in Unity Editor `6000.6.3f1` with **0 errors** and **0 warnings**.
  - `PlayerMovement` was manually attached to the `Player` GameObject in `Module3Scene.unity` with `Move Speed = 2` (`2 m/s`), while all `CharacterController` settings remained unchanged.
- **Qualitative Play Mode Movement & Grounding Observations:**
  - Runtime `Player` Inspector Transform observed after moving in Play Mode: `Position = (-0.2345174, 0.02999987, 0.02408112)` m.
  - **Grounding Stability:** The `Player` remained stably grounded on `Floor` at `Y = 0.02999987 m` (approximately `0.03 m`, consistent with the `0.03 m` `SkinWidth` contact offset), with no observable vertical jitter and no falling through the floor.
  - **Cardinal & Diagonal WASD Controls:** All four WASD directions (`W`, `A`, `S`, `D`) responded as expected; diagonal combinations (`W+D`, `W+A`, `S+D`, `S+A`) showed no observable abnormal speed increase compared with cardinal movement.
  - **Cancellation & Stopping:** Opposing key combinations (`W+S`, `A+D`) canceled horizontal motion, and releasing movement keys stopped horizontal movement immediately without drift.
  - **Camera & Preliminary Architectural Collision:** `Main Camera` followed `Player` smoothly while maintaining its fixed orientation; preliminary collision testing against all four architectural room walls (`NorthWall`, `SouthWall`, `EastWall`, `WestWall`) blocked exit from the room as expected.
  - **Runtime Console:** **0 errors** and **0 warnings** during Play Mode testing.
- **Methodological Scope Note:** These observations establish qualitative functional correctness of WASD locomotion, diagonal normalization behavior, grounding, and preliminary architectural wall blocking in Unity Editor Play Mode. They do **not** constitute instrumented quantitative speed measurement (e.g., exact distance-over-time logging), multi-FPS frame-rate invariance benchmarking, or WebGL browser runtime testing.

### 11.2. Agent-Verified Post-Attachment Repository & Serialized Scene Audit

*(Verified directly by the AI agent against files on disk, `.meta` GUIDs, `Module3Scene.unity` YAML, and Git diff/status.)*

- **Script & Unity Metadata Integrity:**
  - Confirmed `unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs` (`266` lines) remains unchanged from Stage B (zero blocking defects found).
  - Confirmed Unity generated `unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs.meta` (`fileFormatVersion: 2`, `guid: d8fba4e118e418548bafd108f288a5a5`).
  - Confirmed full `Assets/` metadata pairing: **`76/76`** non-`.meta` items have paired `.meta` files (**`0` missing `.meta`**).
- **Serialized `Module3Scene.unity` Attachment Audit (`1,966` lines; exact diff of `+14` lines vs. commit `2394c30`):**
  - `Player` (`GameObject &1898920104`, lines `1585–1602`) lists exactly 3 components: `Transform` (`&1898920105`), `CharacterController` (`&1898920106`), and `PlayerMovement` (`&1898920107`, added at line `1595`).
  - `MonoBehaviour &1898920107` (lines `1644–1656`): `m_GameObject: {fileID: 1898920104}`, `m_Enabled: 1`, `m_Script: {fileID: 11500000, guid: d8fba4e118e418548bafd108f288a5a5, type: 3}` (exact match to `PlayerMovement.cs.meta`), `m_EditorClassIdentifier: Assembly-CSharp::Prethesis.Module3.PlayerMovement`, `moveSpeed: 2`.
  - Whole-scene class counts confirm exactly **1** `PlayerMovement` instance (`114:MonoBehaviour = 3` total: `UniversalAdditionalCameraData`, `UniversalAdditionalLightData`, and `PlayerMovement`), `143:CharacterController = 1`, `20:Camera = 1`, `81:AudioListener = 1`, `65:BoxCollider = 6`, `0` `Rigidbody`, and `0` `CapsuleCollider`.
- **Stage A & Task 5.2 Preservation:**
  - Saved `Player` spawn Transform (`&1898920105`, lines `1603–1618`) remains `Position = (0, 0.02, -1.5)`, `Rotation = (0, 0, 0)`, `Scale = (1, 1, 1)`.
  - `CharacterController` (`&1898920106`, lines `1619–1643`) and child `Main Camera` (`&961739749`–`&961739753`) retain 100% of their accepted Stage A properties.
  - All Task 5.2 room geometry, architectural `BoxCollider`s, Stage C room materials, lighting (`RoomLight` + Flat Ambient `#A6A09A`), and all 11 `FurnitureRoot` prefab instances are untouched (confirmed by minimal `+14`-line scene diff).
- **Repository Scope Isolation:**
  - Confirmed zero changes to Module 1, Module 2, Module 4, Web Portal files (`index.html`, `css/`, `js/`), `InputSystem_Actions.inputactions`, `SampleScene.unity`, `SetupVerificationLogger.cs`, URP Pipeline Assets, or `.github/workflows/deploy-pages.yml`.

### 11.3. Task 5.3 Final Acceptance Checklist

| ID | Acceptance Criterion | Result | Verification Attribution |
|---|---|---|---|
| **TC-5.3-01** | Clean C# compilation (`0` errors, `0` warnings) and Unity-generated `.meta` GUID | **PASS** | Student-observed Unity Console; Agent-verified `PlayerMovement.cs.meta` (`guid: d8fba4e118e418548bafd108f288a5a5`). |
| **TC-5.3-02** | Exactly one `PlayerMovement` attached to `Player` with `Move Speed = 2` and matching GUID | **PASS** | Student-observed Inspector; Agent-verified `Module3Scene.unity` lines `1595`, `1644–1656` (`114:MonoBehaviour = 3`). |
| **TC-5.3-03** | Saved `Player` spawn `(0, 0.02, -1.5)`, `CharacterController`, and child `Main Camera` preserved | **PASS** | Agent-verified directly via `git diff` and `Module3Scene.unity` YAML. |
| **TC-5.3-04** | Stable floor grounding and gravity at rest (no vertical jitter or floor fall-through) | **PASS** | Student-observed Play Mode (`Y = 0.02999987 m`, approximately `0.03 m`, stable). |
| **TC-5.3-05** | All four cardinal WASD directions move smoothly as expected | **PASS** | Student-observed qualitative Play Mode test (Inspector position moved to `(-0.2345174, 0.02999987, 0.02408112)`). |
| **TC-5.3-06** | Diagonal movement shows no observable abnormal speed increase | **PASS** | Student-observed qualitative Play Mode test; Agent-verified `Vector2.ClampMagnitude` + XZ normalization in code. |
| **TC-5.3-07** | Opposing keys (`W+S`, `A+D`) cancel motion and releasing keys stops movement immediately | **PASS** | Student-observed qualitative Play Mode test. |
| **TC-5.3-08** | `Main Camera` follows `Player` smoothly with fixed orientation | **PASS** | Student-observed Play Mode test; Agent-verified parent-child Transform and zero rotation code in `PlayerMovement.cs`. |
| **TC-5.3-09** | Preliminary collision blocking against all four architectural room walls | **PASS** | Student-observed Play Mode test against existing architectural `BoxCollider`s. |
| **TC-5.3-10** | Clean runtime Console (`0` errors, `0` warnings) and strict repository/module isolation | **PASS** | Student-observed Console; Agent-verified `git status --short` and `76/76` `.meta` pairing. |

**Final Task 5.3 Status:** **COMPLETED (10/10 criteria satisfied; marked `[x]` in `TASKS.md`).**

### 11.4. Optional Safe Hands-on Experiments (Student Exploration)

*(Perform temporarily in Play Mode without saving permanent scene edits.)*

1. **Airborne Gravity Verification:** While in Play Mode, temporarily raise `Player` `Position Y` to `1.0` and observe `Player` fall smoothly under `Physics.gravity.y = -9.81 m/s²` and settle cleanly near `Y ≈ 0.03 m` (matching the observed `0.02999987 m` grounded height on this scene) with zero bouncing or sinking.
2. **Yaw-Relative Steering Preview:** During Play Mode, temporarily change `Player` `Transform Rotation Y` from `0` to `90` in the Inspector, then focus Game View and press `W`. Observe that `W` now moves toward `+X` (`EastWall`) instead of `+Z` (`NorthWall`)—confirming `PlayerMovement` is already ready for Task 5.4 mouse-look yaw rotation.
3. **Inspector Speed Tuning:** During Play Mode, adjust `PlayerMovement → Move Speed` from `2` to `4` and `0.5` to verify live responsiveness without recompiling. (Play Mode edits automatically revert when exiting Play Mode.)

---

## 12. Known Limitations and Readiness Assessment for Task 5.4

### 12.1. Known Limitations

1. **Fixed Camera Orientation (Deferred to Task 5.4):** `Player` and `Main Camera` cannot yet rotate with mouse input; first-person mouse-look (Player yaw + clamped Camera pitch) and browser Pointer Lock / cursor management are intentionally deferred to **Task 5.4**.
2. **No Furniture Colliders Yet (Deferred to Task 5.5):** All 11 furniture instances under `FurnitureRoot` currently carry zero colliders by design. The `Player` collides with the six architectural room `BoxCollider`s (`Floor`, `Ceiling`, four walls) but can pass through furniture meshes until **Task 5.5 (Configure BoxCollider boundaries)** adds dedicated furniture colliders and performs full boundary acceptance testing.
3. **Qualitative Manual Testing Only:** Task 5.3 runtime verification reflects qualitative manual observation in Unity Editor Play Mode rather than instrumented quantitative velocity telemetry, automated multi-FPS invariance benchmarks, or GPU/CPU profiling.
4. **No Object Interaction Yet (Deferred to Task 5.6):** Crosshair targeting and `Physics.Raycast()` object selection, movement, rotation, and placement are not yet implemented.
5. **No Web Build / Browser Keyboard Focus Testing Yet (Deferred to Tasks 5.7–5.9):** WebGL export, iframe keyboard capture/focus, and cross-browser compatibility remain to be validated in Tasks 5.7–5.9.

### 12.2. Readiness Assessment for Task 5.4 (Mouse-Look Camera Controls)

**Assessment: READY.** Task 5.3 provides a clean, verified foundation for Task 5.4 without requiring refactoring of the locomotion script:

- **Yaw/Pitch Hierarchy Ready:** `Player` (root, carrying `CharacterController` and `PlayerMovement`) cleanly separates body yaw (`Y` axis) from child `Main Camera` (`localPosition = (0, 1.6, 0)`), which will receive clamped local pitch (`X` axis).
- **Yaw-Relative Locomotion Ready:** `PlayerMovement.ComputeHorizontalVelocity()` already projects WASD input onto `transform.right` and `transform.forward`, so rotating `Player`'s yaw in Task 5.4 will immediately steer WASD movement along the new facing direction.
- **Zero Rotation Conflicts:** `PlayerMovement.cs` never reads or mutates `transform.rotation` or `Main Camera`'s transform, preventing script contention with the upcoming mouse-look controller.
- **Clean Scene & Input Baseline:** `Module3Scene.unity` compiles and runs with `0` errors / `0` warnings, `InputSystem_Actions.inputactions` remains intact, and the New Input System (`1.20.0`) is verified active (`activeInputHandler: 1`).

---

## 13. Knowledge Check

### Conceptual Questions

1. Why does `PlayerMovement.cs` move the `Player` via `characterController.Move(frameDisplacement)` instead of directly updating `transform.position += frameDisplacement`?
2. Why does `ComputeHorizontalVelocity()` use `transform.right` and `transform.forward` instead of `Vector3.right` and `Vector3.forward`?
3. What happens if diagonal WASD input `(1, 1)` is not normalized or clamped to length `1`, and how much faster would the player move?
4. Why does `PlayerMovement.cs` hold `verticalVelocity = -2f` while `characterController.isGrounded` is `true`, rather than setting `verticalVelocity = 0f` or letting gravity accumulate continuously?
5. Why must a runtime-created `InputAction` be enabled in `OnEnable()`, disabled in `OnDisable()`, and disposed in `OnDestroy()`?

### Separate Answer Key

1. Assigning `transform.position` teleports the GameObject without consulting Unity's physics engine, causing the player to pass straight through wall and floor colliders. `CharacterController.Move()` sweeps the capsule volume through PhysX, blocks penetration against `BoxCollider`s, slides smoothly along surfaces, and returns `CollisionFlags` for grounding.
2. `transform.right` and `transform.forward` represent the `Player`'s local `+X` and `+Z` axes in world space. When Task 5.4 rotates `Player` around the Y axis (yaw), WASD movement automatically stays aligned with the direction the player is facing; fixed `Vector3.right`/`Vector3.forward` would ignore player rotation.
3. The vector `(1, 1)` has magnitude $\sqrt{1^2 + 1^2} = \sqrt{2} \approx 1.4142$, so multiplying by `moveSpeed` (`2.0 m/s`) would move the player diagonally at `~2.828 m/s` (**41.4% faster** than cardinal movement). Clamping/normalizing keeps speed uniform in all directions.
4. Setting `verticalVelocity = 0f` can cause `CharacterController.isGrounded` to flicker because `Move()` no longer pushes the capsule downward against the floor; letting gravity accumulate indefinitely builds up a huge downward speed while standing still. Holding a small constant `-2 m/s` maintains steady floor contact (especially with `Min Move Distance = 0`) without runaway downward velocity.
5. `OnEnable()`/`OnDisable()` tie input polling strictly to whether the component is active, preventing disabled players from consuming keyboard input. `OnDestroy()` calls `Dispose()` to free native Input System allocations cleanly when the object is destroyed or Play Mode ends.

### Concepts to Study Before Task 5.4 (Mouse-Look Camera Controls)

- Euler angles vs. Quaternions and why pitch must be clamped (e.g., `±80°`) to avoid flipping over the vertical pole.
- Separating **Player body yaw** (Y-axis rotation on `Player`) from **Camera pitch** (local X-axis rotation on `Main Camera`).
- Reading mouse delta (`<Mouse>/delta`) in the New Input System and managing `Cursor.lockState` / browser Pointer Lock inside an HTML `<iframe>`.

---

## 14. References

- **Unity `6000.6` Official Documentation:**
  - *`CharacterController` Component Manual:* https://docs.unity3d.com/6000.6/Documentation/Manual/class-CharacterController.html
  - *`CharacterController.Move` Scripting API:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/CharacterController.Move.html
  - *`Time.deltaTime` Scripting API:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Time-deltaTime.html
  - *`Physics.gravity` Scripting API:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics-gravity.html
  - *Input System Package (`1.20`) — `InputAction` & `2DVector` Composite:* https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Actions.html
- **Project Internal References:**
  - [docs/specs/module3-spec.md](../../specs/module3-spec.md)
  - [docs/research/module3/task5.1-unity-project-setup.md](./task5.1-unity-project-setup.md)
  - [docs/research/module3/task5.2-single-room-environment.md](./task5.2-single-room-environment.md)
  - [PlayerMovement.cs](../../../unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs)
