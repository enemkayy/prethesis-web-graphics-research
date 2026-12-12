# Module 2 Research Notes — Task 4.3: Orbit Camera Controller

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Phase & Task:** Phase 4 – Task 4.3 (`FR-M2-02`)
- **Technologies:** Unity 6.6 (`6000.6.3f1`), URP `17.6.0`, Input System Package (`1.20.0`, `activeInputHandler: 1`), C# (`MonoBehaviour`)
- **Primary Script:** [OrbitCameraController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Camera/OrbitCameraController.cs)
- **Target Scene:** [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity)
- **Date Verified:** 2026-12-13
- **Status:** Completed (`[x]`) — `OrbitCameraController` implemented, manually attached to `Main Camera` with `Target = CameraTarget` in `Module2Scene.unity`, verified via repository/scene diff inspection and student-confirmed Unity Editor compilation and Play Mode acceptance testing (`7/7` basic functionality + `10/10` technical checks passed, zero Console errors or warnings).

---

## 1. Research Objectives

The objective of **Task 4.3** is to implement **FR-M2-02 (Orbit Camera Control)** in Unity and C# while explicitly demonstrating the underlying 3D computer graphics mathematics and Unity runtime architecture:

1. Orbit `Main Camera` around the fixed world-space pivot `CameraTarget` using left-mouse-button dragging without modifying `ProductRoot` or the imported PC case hierarchy.
2. Support continuous 360-degree horizontal rotation (**yaw**) with smooth angle wrapping and bounded vertical rotation (**pitch**) with both pole protection and a mathematically derived floor-clearance constraint.
3. Preserve the accepted Task 4.2 initial camera framing on Play Mode entry by deriving initial spherical coordinates from the existing scene offset rather than hardcoding a replacement camera pose.
4. Keep the orbit radius strictly constant throughout Task 4.3 while keeping the controller clean and ready to extend with bounded mouse-wheel zoom in Task 4.4.
5. Contrast engine-managed camera control in Unity (`Transform`, `Quaternion.LookRotation`, `InputSystem`, `Update`/`LateUpdate`) with the manual View Matrix construction studied in Module 1 (WebGL 2.0).

---

## 2. Relevant Computer Graphics Theory

### 2.1. Orbiting the Camera vs. Rotating the Model
In a 3D product viewer, two approaches can create the visual appearance of turning an object:

- **Object Rotation:** Rotating `ProductRoot` while keeping `Main Camera` and `StudioLighting` fixed changes the relationship between the object's world-space surface normals and the fixed world-space lighting environment (for example, directional light directions and environment reflections shift across the object's faces as it spins).
- **Camera Orbit (Selected for Module 2):** Keeping `ProductRoot` and `StudioLighting` stationary in world space while moving `Main Camera` along a sphere centered on `CameraTarget` preserves the object's world-space orientation relative to the lighting environment, while changing the viewpoint and view-dependent shading or specular reflections—matching the physical intuition of walking around a stationary PC case in a studio.

### 2.2. Coordinate Convention (Unity Left-Handed Y-Up)
Unity's world space is **left-handed Y-up** (`+X` right, `+Y` up, `+Z` forward). Distances in `Module2Scene` are expressed in **Unity world units** (nominal meters under the project's Task 4.2 normalization convention, where the PC case height is scaled to `0.48` world units; the imported Sketchfab mesh has not been verified against manufacturer-provided physical dimensions).

The controller adopts the following spherical-coordinate convention relative to `CameraTarget`:

- **Radius ($r$):** Euclidean distance in Unity world units between `Main Camera` and `CameraTarget`.
- **Yaw ($\theta$):** Azimuth angle in the horizontal XZ plane, with $\theta = 0^\circ$ along world $+Z$. Increasing $\theta$ rotates from $+Z$ toward $+X$.
- **Pitch ($\phi$):** Elevation angle measured from the horizontal plane passing through `CameraTarget`. Positive $\phi$ places the camera above `CameraTarget`; negative $\phi$ places it below `CameraTarget`.

---

## 3. Spherical-Coordinate Mathematics

### 3.1. Initial Pose Conversion (Cartesian to Spherical)
To avoid any jump or reframing when entering Play Mode, `InitializeFromCurrentPose()` computes the initial spherical parameters directly from the scene's existing `Main Camera` and `CameraTarget` world positions:

$$\vec{o} = \vec{p}_{\text{camera}} - \vec{p}_{\text{target}}$$

$$r = \|\vec{o}\| = \sqrt{o_x^2 + o_y^2 + o_z^2}$$

$$\theta = \operatorname{atan2}(o_x, o_z), \qquad \phi = \arcsin\!\left(\operatorname{clamp}\!\left(\frac{o_y}{r}, -1, 1\right)\right)$$

Clamping $o_y / r$ to $[-1, 1]$ prevents floating-point rounding errors (e.g., `1.0000001`) from making `Mathf.Asin` return `NaN`. Both angles are converted from radians to degrees (`Mathf.Rad2Deg`), and $\theta$ is wrapped into $[-180^\circ, 180^\circ)$.

#### Verified Live Scene Values (`Module2Scene.unity`)
Direct inspection of [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity) confirms:

| Scene Property | Observed Value in `Module2Scene.unity` |
|---|---|
| `CameraTarget` world position | `(0.0, 0.24, 0.0000000149)` world units |
| `Main Camera` world position | `(0.7293179, 0.5636058, 0.7947696)` world units |
| `Main Camera` rotation (Quaternion) | `(-0.05267913, 0.92200077, -0.13532098, -0.35892588)` |
| `Main Camera` projection / FOV / near clip | Perspective, `45°` vertical FOV, `near = 0.016892716`, `far = 50` world units |
| Derived initial offset $\vec{o}$ | `(0.7293179, 0.3236058, 0.7947696)` world units |
| Derived initial radius $r$ | **`1.1261812` world units** (nominal meters) |
| Derived initial yaw $\theta_0$ | **`+42.5410°`** |
| Derived initial pitch $\phi_0$ | **`+16.6992°`** |
| Existing forward vs. `LookRotation(target - camera, up)` | **`0.000000°` difference**, roll (`right.y`) = `6.81e-09` |

Because the existing `Main Camera` orientation already points directly at `CameraTarget` with negligible roll, and $+16.6992^\circ$ lies well inside the effective geometric pitch bounds (`[-9.71°, +80.00°]`), there is **no pose conflict** when entering Play Mode.

### 3.2. Position Reconstruction (Spherical to Cartesian)
Each frame in `ApplyCameraTransform()`, the controller converts $(\theta, \phi, r)$ back to a world-space offset (converting degrees to radians via `Mathf.Deg2Rad`):

$$x = r \cos(\phi) \sin(\theta)$$
$$y = r \sin(\phi)$$
$$z = r \cos(\phi) \cos(\theta)$$

$$\vec{p}_{\text{camera}} = \vec{p}_{\text{target}} + (x, y, z)$$

Because $\vec{p}_{\text{camera}}$ is always reconstructed from the fixed scalar `orbitRadius` and interpolated angles, the camera moves strictly on the surface of the sphere of radius $r$—unlike naive Cartesian `Vector3.Lerp`, which cuts chords through the sphere and causes radius drift.

### 3.3. Configured Pitch Limits vs. Effective Geometric Pitch Limits
The controller distinguishes between two layers of vertical pitch bounds in `GetEffectiveMinPitchDegrees(float radius)` and `GetEffectiveMaxPitchDegrees(float effectiveMinPitch)`:

1. **Configured Angular Pitch Limits (`minPitchDegrees = -80°`, `maxPitchDegrees = +80°`, hard-capped at `±85°`):**
   If $\phi = \pm 90^\circ$, the camera sits directly above or below `CameraTarget`, making `lookDirection` parallel to `Vector3.up`. `Quaternion.LookRotation(lookDirection, Vector3.up)` loses a unique right vector at the poles, causing abrupt 180-degree flipping or undefined roll.
2. **Effective Geometric Lower Pitch Limit (`floorY = 0.0`, `cameraFloorClearance = 0.05` world units):**
   In `Module2Scene`, `ProductRoot` is normalized so the PC case rests on the virtual floor plane $Y = 0$. Requiring the camera eye position to satisfy $y_{\text{camera}} \ge y_{\text{floor}} + c_{\text{clearance}}$ yields:

   $$y_{\text{target}} + r \sin(\phi) \ge y_{\text{floor}} + c_{\text{clearance}}$$
   $$\phi_{\text{floorMin}} = \arcsin\!\left(\operatorname{clamp}\!\left(\frac{y_{\text{floor}} + c_{\text{clearance}} - y_{\text{target}}}{r}, -1, 1\right)\right)$$

   $$\phi_{\text{effectiveMin}} = \max(\phi_{\text{minConfig}}, \phi_{\text{floorMin}})$$

   With the live scene values ($y_{\text{target}} = 0.24$, $r = 1.1262$, $y_{\text{floor}} = 0$, $c_{\text{clearance}} = 0.05$ world units):
   - Configured lower pitch limit: **`-80.00°`**.
   - Floor-derived geometric lower pitch limit: $\phi_{\text{floorMin}} = \arcsin((0.05 - 0.24) / 1.1262) \approx \mathbf{-9.71^\circ}$.
   - Effective lower pitch limit: $\max(-80^\circ, -9.71^\circ) = \mathbf{-9.71^\circ}$.
   - **Camera-Position Constraint vs. Near-Plane Clipping:** Keeping the camera origin at $Y \ge 0$ alone does not prevent the frustum's **near clipping rectangle** from intersecting a floor plane. For the current `Main Camera` configuration (`near = 0.01689` world units, vertical `FOV = 45°`) and an assumed `16:9` aspect ratio, the near-plane half-height is `0.00700` world units and the distance from the camera eye to a near-plane corner is `0.02211` world units. Under this specific camera configuration and assumed aspect ratio, `cameraFloorClearance = 0.05` world units keeps both the camera eye and its near-plane corners above $Y = 0$ (worst-case corner $Y \ge 0.0279$ world units). This is a configuration-specific geometric margin rather than a universal clipping guarantee for arbitrary FOVs, near-clip distances, or extreme ultra-wide aspect ratios.

---

## 4. Camera Orientation and View Matrix Relationships

In **Module 1 (WebGL 2.0)**, we built the **View Matrix** ($V$) manually in JavaScript (`lookAt(eye, target, up)`) by computing an orthonormal basis ($\vec{f}, \vec{r}, \vec{u}$) and packing its inverse rotation and negated eye translation into a $4 \times 4$ matrix uploaded to the vertex shader.

In **Module 2 (Unity)**, `OrbitCameraController` updates `Main Camera`'s world-space `Transform` using:

```csharp
Vector3 lookDirection = targetPosition - cameraPosition;
Quaternion cameraRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
transform.SetPositionAndRotation(cameraPosition, cameraRotation);
```

- `Quaternion.LookRotation(lookDirection, Vector3.up)` builds an orthonormal camera basis where local $+Z$ points along `lookDirection`, local $+X$ (right) is perpendicular to `Vector3.up` and `lookDirection`, and local $+Y$ stays aligned with the vertical plane—eliminating unintended camera **roll**.
- Internally, Unity's `Camera` component derives the **View Matrix** (`Camera.worldToCameraMatrix`) each frame by inverting the camera's world transform matrix and negating the $Z$ axis to match OpenGL/URP's right-handed view-space convention (`-Z` forward), then multiplies it with the Perspective Projection Matrix (`45°` FOV) before passing view-projection uniforms to URP shaders.

---

## 5. Unity Input System and Lifecycle Concepts

### 5.1. New Input System (`UnityEngine.InputSystem`)
As established in Task 4.1 (`ProjectSettings/ProjectSettings.asset`, `activeInputHandler: 1`), only the **New Input System (`1.20.0`)** is active; legacy `UnityEngine.Input` calls throw `InvalidOperationException`. `OrbitCameraController` queries `Mouse.current` directly:

- `mouse.leftButton.wasPressedThisFrame` — Starts an intentional drag and sets `ignoreNextDragDelta = true`, returning immediately so any pointer motion prior to clicking cannot cause an initial jump.
- `mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed` — Ends dragging immediately so no new angular input is accumulated after release.
- `mouse.delta.ReadValue()` — Returns the **per-frame pixel displacement** of the mouse cursor.

### 5.2. Displacement-Based Input vs. Time-Based Damping
`Mouse.current.delta` measures **how many pixels the pointer moved since the last frame** ($\Delta x, \Delta y$), not a velocity in pixels per second. Therefore:

- **Do NOT multiply `mouseDelta` by `Time.deltaTime`:** Doing so would shrink rotation at higher frame rates for the same physical mouse drag distance. Multiplying `mouseDelta * orbitSensitivity` (`0.2 deg/px`) maps a given pixel displacement directly to an angular increment.
- By contrast, **exponential smoothing** (`alpha = 1 - exp(-smoothingSpeed * Time.deltaTime)`) is **time-based damping for a fixed target angle**: given a stationary `targetYawDegrees` / `targetPitchDegrees`, the remaining angular error decays as $e^{-k t}$ with rate constant $k = 12\text{ s}^{-1}$. Note that while this analytical damping formula is frame-rate aware for a fixed target angle, complete interactive drag-and-settle feel across different refresh rates (e.g., 30 Hz vs. 144 Hz) has not been experimentally benchmarked in Task 4.3.

### 5.3. Lifecycle Split (`OnValidate`, `Start`, `Update`, `LateUpdate`, `OnApplicationFocus`)
- **`OnValidate()`:** Clamps Inspector fields safely in Edit Mode (`minPitchDegrees`, `maxPitchDegrees` within `±85°`, non-negative clearances, positive sensitivity/smoothing).
- **`Start()`:** Runs once before the first `Update()` to capture the scene's initial pose after all `Awake()` calls complete.
- **`Update()`:** Polls mouse state and updates desired angles (`targetYawDegrees`, `targetPitchDegrees`).
- **`LateUpdate()`:** Runs after all `Update()` calls finish, interpolates `currentYawDegrees` / `currentPitchDegrees`, and writes `transform.SetPositionAndRotation(...)`. Placing camera transform updates in `LateUpdate()` ensures camera placement reflects the target's final position for the frame.
- **`OnApplicationFocus(bool hasFocus)` & `OnDisable()`:** Cancels active dragging on focus loss and snaps desired angles to current angles (`snapTargetsToCurrent: true`) so smoothing halts cleanly and regaining focus requires a fresh left-button drag.

---

## 6. Implementation Architecture and Runtime Execution Flow

```text
[Scene Load / Play Mode Start]
  └─ Start() -> InitializeFromCurrentPose()
       ├─ Validate target != null & initialRadius >= 0.001 (log once on error)
       ├─ Compute orbitRadius, initialYawDegrees, initialPitchDegrees from (cam - target)
       ├─ Clamp initialPitchDegrees against [effectiveMinPitch, effectiveMaxPitch]
       └─ ApplyCameraTransform(currentYaw, currentPitch, orbitRadius)

[Every Frame]
  ├─ Update()
  │    ├─ Guard: isInitialized, target != null, Application.isFocused, Mouse.current != null
  │    ├─ leftButton.wasPressedThisFrame -> isDragging = true, ignoreNextDragDelta = true
  │    ├─ leftButton.wasReleasedThisFrame || !isPressed -> isDragging = false
  │    └─ If dragging & !ignoreNextDragDelta -> accumulate mouseDelta * orbitSensitivity
  │         ├─ WrapAngleDegrees(targetYawDegrees) into [-180, 180)
  │         └─ Clamp targetPitchDegrees to [effectiveMinPitch, effectiveMaxPitch]
  │
  └─ LateUpdate()
       ├─ Recompute [effectiveMinPitch, effectiveMaxPitch] for orbitRadius
       ├─ If enableSmoothing:
       │    ├─ alpha = 1 - exp(-smoothingSpeed * Time.deltaTime)
       │    ├─ currentYaw = WrapAngleDegrees(Mathf.LerpAngle(currentYaw, targetYaw, alpha))
       │    └─ currentPitch = Clamp(Mathf.Lerp(currentPitch, targetPitch, alpha), min, max)
       ├─ Else: current = target
       └─ ApplyCameraTransform(currentYaw, currentPitch, orbitRadius)
            ├─ Spherical -> Cartesian offset (fixed orbitRadius)
            └─ transform.SetPositionAndRotation(target.position + offset, LookRotation(-offset, up))
```

---

## 7. Important Technical Decisions and Trade-Offs

1. **Angle Interpolation vs. Position Interpolation:** Interpolating `currentYawDegrees` (via wrap-aware `Mathf.LerpAngle`) and `currentPitchDegrees` before reconstructing Cartesian position keeps `orbitRadius` constant without chordal radius drift.
2. **No Cursor Locking:** Because Module 2 is a 3D inspection viewer (and will host material customization UI controls in Task 4.5), `Cursor.lockState` is intentionally left unlocked.
3. **Focus Loss Policy:** On focus loss (`OnApplicationFocus(false)`), active drags are cancelled and `targetYawDegrees`/`targetPitchDegrees` are snapped to `currentYawDegrees`/`currentPitchDegrees`. Trade-off: any in-progress smoothing settle stops immediately when alt-tabbing away, in exchange for preventing surprise camera motion when returning to the window.
4. **Future Scene Regeneration Conflict (`Module2SceneSetup.cs`):**
   Inspecting [Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L399-L414) and `CreateAndFrameMainCamera()` ([Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L1544-L1576)) shows that running the Editor menu `Module 2 -> Create Inspection Scene` creates a brand-new empty scene and constructs a fresh `Main Camera` without attaching `OrbitCameraController` or assigning `CameraTarget`. Regenerating the scene without updating `Module2SceneSetup.cs` would overwrite the manually configured component and its serialized `target` reference.
5. **Preparedness for Task 4.4 (Zoom):** `orbitRadius` is isolated as a dedicated scalar passed into both `GetEffectiveMinPitchDegrees(orbitRadius)` and `ApplyCameraTransform(..., orbitRadius)`. Adding bounded mouse-wheel zoom in Task 4.4 will only require adding `targetOrbitRadius` smoothing and clamping—the floor constraint and spherical reconstruction will automatically adapt to the changing radius.

---

## 8. Code Walkthrough

Source file: [OrbitCameraController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Camera/OrbitCameraController.cs) (`445` lines, namespace `Prethesis.Module2.CameraControls`).

| Section / Method | Verified Line Range | Responsibility |
|---|---|---|
| Constants & Serialized Inspector Fields | `L20–L60` | Defines `AbsoluteMaxPitchLimitDegrees = 85f`, `MinValidRadius = 0.001f`, and serialized Inspector fields (`target`, `orbitSensitivity`, `minPitchDegrees`, `maxPitchDegrees`, `enforceFloorConstraint`, `floorY`, `cameraFloorClearance`, `enableSmoothing`, `smoothingSpeed`). |
| Runtime State & Error Guards | `L61–L82` | Stores fixed `orbitRadius`, desired/applied spherical angles, drag flags (`isDragging`, `ignoreNextDragDelta`), and one-shot error log guards (`hasLoggedMissingTargetError`, `hasLoggedInvalidRadiusError`). |
| `OnValidate()` | `L88–L101` | Keeps Inspector values valid and ordered in Edit Mode (`minPitchDegrees <= maxPitchDegrees`, within `±85°`). |
| `Start()` | `L108–L111` | Calls `InitializeFromCurrentPose()` once at Play Mode start. |
| `Update()` | `L120–L195` | Guards initialization/focus/mouse availability; handles `wasPressedThisFrame`, `wasReleasedThisFrame`, `ignoreNextDragDelta`, and updates `targetYawDegrees` (wrapped) and `targetPitchDegrees` (clamped). |
| `LateUpdate()` | `L203–L237` | Re-clamps pitch, computes time-based exponential damping (`1f - Mathf.Exp(-smoothingSpeed * Time.deltaTime)` + `Mathf.LerpAngle`), and calls `ApplyCameraTransform(...)`. |
| `OnApplicationFocus()` & `OnDisable()` | `L245–L264` | Calls `CancelActiveDrag(...)` so focus changes or disabling the script never leave stale drag state. |
| `InitializeFromCurrentPose()` | `L271–L339` | Validates `target` and `initialRadius`, converts `transform.position - target.position` to `(orbitRadius, yaw, pitch)` via `Atan2`/`Asin`, clamps pitch if needed, and synchronizes `Transform`. |
| `ApplyCameraTransform()` | `L353–L374` | Converts `(yawDegrees, pitchDegrees, radius)` to Cartesian offset, adds `target.position`, computes `Quaternion.LookRotation(targetPosition - cameraPosition, Vector3.up)`, and calls `transform.SetPositionAndRotation(...)`. |
| `GetEffectiveMinPitchDegrees()` & `GetEffectiveMaxPitchDegrees()` | `L384–L415` | Combines configured `minPitchDegrees` with floor-clearance angle `asin((floorY + clearance - target.y) / radius)` and guarantees a valid `[min, max]` interval. |
| `WrapAngleDegrees()` & `CancelActiveDrag()` | `L423–L443` | Wraps yaw into `[-180, 180)` using `Mathf.Repeat` and resets drag/target state cleanly. |

---

## 9. Verified Inspector Configuration & Manual Setup Reference

In [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity), `OrbitCameraController` (`MonoBehaviour` `fileID: 1579409747`, script GUID `75d057322e23ac846991d6e5597d69a8`) is attached to `Main Camera` (`fileID: 1579409742`) with the following verified serialized configuration:

| Inspector Field | Serialized YAML Field | Verified Value |
|---|---|---|
| **Target** | `target` | `CameraTarget (Transform)` (`fileID: 1949636057`) |
| **Orbit Sensitivity** | `orbitSensitivity` | `0.2` |
| **Min Pitch Degrees** | `minPitchDegrees` | `-80` |
| **Max Pitch Degrees** | `maxPitchDegrees` | `80` |
| **Enforce Floor Constraint** | `enforceFloorConstraint` | Enabled (`1`) |
| **Floor Y** | `floorY` | `0` |
| **Camera Floor Clearance** | `cameraFloorClearance` | `0.05` |
| **Enable Smoothing** | `enableSmoothing` | Enabled (`1`) |
| **Smoothing Speed** | `smoothingSpeed` | `12` |

---

## 10. Verification Results (Agent Static Checks vs. Student Runtime Verification)

To maintain strict experimental honesty (`AGENTS.md` §4.4 and §6.5), static repository/scene inspections performed by the agent are recorded separately from runtime Unity Editor and Play Mode tests performed by the student.

### 10.1. Agent-Performed Static & Repository Checks (Verified)
- **Branch & Package Check:** Confirmed branch `feature/phase4-module2-viewer` and `com.unity.inputsystem: 1.20.0` in `Packages/manifest.json`.
- **Scene Geometry & Pose Math Check:** Verified `Module2Scene.unity` initial `Main Camera` / `CameraTarget` transforms (`radius = 1.1261812`, `yaw = +42.5410°`, `pitch = +16.6992°`, `0.000000°` forward-vector alignment error, `near = 0.016892716`).
- **Scene Attachment & `.meta` Integrity Check (`git diff` & `git status`):** Confirmed `Module2Scene.unity` diff contains only the `+22` lines adding `OrbitCameraController` (`guid: 75d057322e23ac846991d6e5597d69a8`) to `Main Camera` with `target: {fileID: 1949636057}` and all 9 Inspector values matching Section 9; verified Unity-generated `Assets/Scripts.meta`, `Assets/Scripts/Camera.meta`, and `Assets/Scripts/Camera/OrbitCameraController.cs.meta` exist; confirmed zero unintended edits to Task 4.2 assets, materials, textures, shaders, lighting, or project settings.
- **Static Syntax & Whitespace Checks:** Balanced braces/parentheses/brackets verified in `OrbitCameraController.cs`; `git diff --check -- TASKS.md` exited with `0` (note: Unity's YAML serializer emits a standard trailing space on empty `m_Name: ` in `Module2Scene.unity`, preserved untouched); zero absolute local URI links in documentation.

### 10.2. Student-Performed Unity Editor & Play Mode Verification (Confirmed 2026-12-13)
- **Compilation & Initial Console Check:** Unity compiled `OrbitCameraController.cs` with zero logs, warnings, and errors during configuration and Play Mode.

#### Basic Functionality Testing — `7/7` Passed
| # | Test Case | Status |
|---|---|---|
| 1 | Continuous 360-degree horizontal orbit in both directions | Passed (Student-confirmed) |
| 2 | Vertical orbit toward the upper pitch limit | Passed (Student-confirmed) |
| 3 | Vertical orbit toward the lower floor-constrained pitch limit | Passed (Student-confirmed) |
| 4 | Mouse release and smooth camera settling | Passed (Student-confirmed) |
| 5 | No camera rotation when moving the mouse without holding the left button | Passed (Student-confirmed) |
| 6 | Mouse-wheel scrolling does not change the camera distance | Passed (Student-confirmed) |
| 7 | No new Console errors or warnings during Play Mode | Passed (Student-confirmed) |

#### Technical Verification — `10/10` Passed
| # | Test Case | Status |
|---|---|---|
| 1 | Initial camera pose and framing are preserved upon entering Play Mode | Passed (Student-confirmed) |
| 2 | Fast horizontal dragging and angle wrapping behave correctly without unexpected reversal or jumping during tested interactions | Passed (Student-confirmed) |
| 3 | Pole protection prevents camera flipping and unintended roll | Passed (Student-confirmed) |
| 4 | Floor constraint prevents the camera from moving below the configured clearance | Passed (Student-confirmed) |
| 5 | Focus loss and regain do not cause unexpected camera movement | Passed (Student-confirmed) |
| 6 | Both enabled and disabled smoothing modes operate correctly | Passed (Student-confirmed) |
| 7 | Fixed orbit radius is maintained during camera rotation | Passed (Student-confirmed) |
| 8 | `ProductRoot` Transform remains unchanged | Passed (Student-confirmed) |
| 9 | Existing textures, materials, RGB lighting, tempered glass, studio lighting, and background appearance remain intact | Passed (Student-confirmed) |
| 10 | Scene persistence is confirmed after exiting Play Mode and reopening the scene | Passed (Student-confirmed) |

> **Scope of Runtime Evidence:** The checks above are manual student observations in the Unity Editor on Windows. Quantitative frame-rate benchmarks, automated unit/PlayMode tests, and browser/WebGL runtime tests were not performed in Task 4.3.

---

## 11. Suggested Hands-on Experiments (Optional Student Exploration)

> **Note:** These are optional educational experiments for Play Mode exploration (not reported as independently executed benchmarks).

1. **Smoothing On vs. Off:**
   - *Action:* In Play Mode, toggle **Enable Smoothing** off (`false`), drag quickly across the viewport, then re-enable it (`true`) and repeat.
   - *Expected Outcome:* With smoothing off, the camera stops on the exact frame mouse movement stops; with smoothing on, the camera briefly eases toward the last target angle after release without accumulating new input.
   - *Why:* `alpha = 1 - exp(-12 * dt)` acts as a first-order exponential damper on `currentYawDegrees` and `currentPitchDegrees`.
2. **Observing Configured vs. Effective Geometric Floor Limits:**
   - *Action:* In Play Mode, drag upward until vertical movement stops and inspect `Main Camera → Transform → Position.Y` (expected near `0.05` world units). Next, temporarily uncheck **Enforce Floor Constraint** and drag upward again.
   - *Expected Outcome:* Without the floor constraint, pitch can descend to the configured `-80°` limit (`Position.Y` drops below `0`), allowing a view from underneath the case; re-enabling the constraint clamps the camera back above `floorY + cameraFloorClearance`.
   - *Why:* `GetEffectiveMinPitchDegrees()` dynamically enforces `max(minPitchDegrees, asin((floorY + clearance - target.y) / radius))`.
3. **Verifying Constant Orbit Radius Across Angles:**
   - *Action:* Sample `Main Camera` `Transform → Position` at three distinct orbit angles and compute $\sqrt{x^2 + (y - 0.24)^2 + z^2}$.
   - *Expected Outcome:* All three distances match `1.1262` world units within single-precision floating-point tolerance.
   - *Why:* Spherical reconstruction multiplies unit direction components by the fixed scalar `orbitRadius`.

---

## 12. Known Limitations, Edge Cases, and Deferred Work

1. **Shortest-Path `Mathf.LerpAngle` Wrap Edge Case:** `Mathf.LerpAngle` always interpolates along the shortest angular path. If an extreme single-frame or multi-frame input accumulation ever created more than `180°` of angular separation between `targetYawDegrees` and `currentYawDegrees`, the shortest-path interpolation could reverse direction unexpectedly. This was not observed during the student's fast-drag tests, and no code change is needed for Task 4.3.
2. **Two-Frame Initial Drag Suppression:** To prevent initial pointer jumps, `Update()` ignores mouse delta on both the button-press frame (`wasPressedThisFrame`) and the immediately following frame (`ignoreNextDragDelta`). This intentionally trades a tiny amount of initial drag displacement for jump-free click transitions.
3. **Geometrically Infeasible Floor/Radius/Pitch Combinations:** The current floor constraint is valid for the accepted `Module2Scene` geometry (`target.y = 0.24`, `radius = 1.1262`, `floorY = 0`, `clearance = 0.05`). Extreme parameter combinations (such as `floorY + cameraFloorClearance - target.y >= radius` or `effectiveMinPitch > maxPitchDegrees`) will require additional consideration when extending the controller with zoom in Task 4.4.
4. **Scene Regeneration Overwrite Risk (`Module2SceneSetup.cs`):** The Editor scene-generation tool does not automatically attach `OrbitCameraController` or wire `CameraTarget`. Re-running `Module 2 -> Create Inspection Scene` would overwrite the manually configured component in `Module2Scene.unity`.
5. **Unverified Browser, Iframe, and WebGL Behavior:** Browser pointer-delta scaling, iframe focus handling, and Unity WebGL build compatibility remain unverified and are deferred to **Tasks 4.6–4.8**.
6. **Deferred Functionality Outside Task 4.3:** Bounded mouse-wheel zoom (Task 4.4), runtime PBR material customization and pointer-over-UI drag guards (Task 4.5), touch gestures, panning, and camera reset controls remain outside Task 4.3.

---

## 13. Conceptual Knowledge Check

1. Why does `OrbitCameraController` interpolate `currentYawDegrees` and `currentPitchDegrees` instead of calling `Vector3.Lerp(currentPosition, targetPosition, alpha)` directly on the camera's world position?
2. Why should `Mouse.current.delta` **not** be multiplied by `Time.deltaTime`, whereas time-based exponential damping **must** use `Time.deltaTime`?
3. What is the difference between the configured `minPitchDegrees = -80°` and the effective lower pitch limit (`~ -9.71°`) when `Enforce Floor Constraint` is enabled in `Module2Scene`?
4. Why does `OrbitCameraController` read mouse input in `Update()` and apply `transform.SetPositionAndRotation()` in `LateUpdate()`?
5. What happens at `pitch = ±90°` if we pass `Quaternion.LookRotation(lookDirection, Vector3.up)` without clamping pitch?

---

## 14. Separate Answer Key

1. Linearly interpolating two points on a sphere moves along a straight **chord** inside the sphere, shrinking the camera-to-target distance mid-motion (radius drift). Interpolating spherical angles and reconstructing Cartesian coordinates from `orbitRadius` keeps the camera strictly on the spherical shell.
2. `Mouse.current.delta` is already a frame-accumulated **pixel displacement** ($\Delta\text{px}$); multiplying by `Time.deltaTime` would scale drag sensitivity inversely with frame rate. Conversely, `smoothingSpeed` ($12\text{ s}^{-1}$) is a time-based decay rate for converging toward a fixed target angle, so multiplying by `Time.deltaTime` inside `1 - exp(-k * dt)` governs decay per elapsed second.
3. `minPitchDegrees = -80°` is the configured angular pole-safety limit, whereas `-9.71°` is the effective geometric lower limit derived from `asin((floorY + cameraFloorClearance - target.y) / radius)` so the camera stays at or above `Y = 0.05` world units. Taking `max(-80°, -9.71°)` enforces the stricter constraint.
4. `Update()` runs first to capture input and scene logic; `LateUpdate()` runs after all `Update()` methods complete, ensuring the camera computes its orbit position and `LookRotation` against the target's final up-to-date position for the current frame.
5. At `pitch = ±90°`, `lookDirection` is `(0, ±1, 0)`, which is collinear with `Vector3.up` `(0, 1, 0)`. Their cross product is zero, so `LookRotation` cannot construct a unique camera right axis, causing sudden 180-degree flipping or undefined roll.

---

## 15. Concepts to Understand Before Task 4.4 (Bounded Mouse-Wheel Zoom)

- Reading vertical scroll input via `Mouse.current.scroll.ReadValue().y` in Unity's New Input System (and normalizing platform/browser scroll magnitudes).
- Clamping `orbitRadius` between `[minRadius, maxRadius]` based on `ProductRoot`'s bounding sphere (`boundingRadius ≈ 0.35` world units) and `Main Camera`'s `nearClipPlane` (`0.0169` world units) so zooming in does not clip through the tempered glass panel.
- How changing `orbitRadius` dynamically shifts the floor-derived lower pitch limit `GetEffectiveMinPitchDegrees(orbitRadius)` (zooming closer allows steeper downward pitch before reaching `Y = 0.05`; zooming farther raises the floor-derived minimum pitch toward `0°`, and extreme distances must remain geometrically consistent with `[minPitch, maxPitch]`).
