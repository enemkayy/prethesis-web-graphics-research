# Module 2 Research Notes — Task 4.4: Bounded Mouse-Wheel Zoom (`FR-M2-03`)

- **Module:** Module 02 – Graphical Applications (`unity-projects/module2-viewer/` -> `modules/module2-graphical-application/`)
- **Phase & Task:** Phase 4 – Task 4.4 (`FR-M2-03`)
- **Technologies:** Unity 6.6 (`6000.6.3f1`), URP `17.6.0`, Input System Package (`1.20.0`, `activeInputHandler: 1`, default `ScrollDeltaBehavior.UniformAcrossAllPlatforms`), C# (`MonoBehaviour`)
- **Primary Script:** [OrbitCameraController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Camera/OrbitCameraController.cs)
- **Target Scene:** [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity)
- **Date Verified:** 2026-12-13
- **Status:** Completed (`[x]`) — Bounded mouse-wheel zoom implemented in `OrbitCameraController.cs`, manually configured with `Product Root = ProductRoot` and final `Min Radius = 0.45` in `Module2Scene.unity`, synchronized in source code, verified via repository/scene diff inspection, and confirmed by the student across `23/23` manual Unity Editor and Play Mode checks (`17/17` original acceptance tests at `0.60` + `6/6` final UX fine-tuning regression tests at `0.45`, zero Console errors or warnings under normal configuration).

---

## 1. Research Objectives

The objective of **Task 4.4** is to implement **FR-M2-03 (Bounded Mouse-Wheel Zoom)** by extending the verified Task 4.3 `OrbitCameraController` while preserving all previously validated orbit behavior and scene framing:

1. Allow users to zoom closer (scroll up) and farther (scroll down) around `CameraTarget` without holding the left mouse button, and allow simultaneous orbiting and zooming.
2. Implement **camera-distance (dolly) zoom** by modulating the spherical orbit radius $r$ while keeping the perspective camera's vertical Field of View fixed at `45°` and leaving `ProductRoot` untouched.
3. Derive a conservative minimum safe zoom distance from the active product renderers' world-space bounding volume (`Renderer.bounds`), the camera's `nearClipPlane`, and an explicit safety margin so the camera cannot clip into the PC case.
4. Use multiplicative (exponential) scroll scaling and time-based exponential radius damping, coupled with dynamic recalculation of the floor-clearance pitch limit throughout every zoom transition.
5. Connect Unity's camera-distance zoom and clipping-plane math back to the View Matrix and Perspective Projection Matrix theory studied in Module 1 (WebGL 2.0).

---

## 2. Camera-Distance Zoom vs. FOV Zoom

Three mechanisms can enlarge or shrink a 3D object on screen, with very different visual and mathematical properties:

| Mechanism | What Changes | Visual Effect | Suitability for Product Inspection |
|---|---|---|---|
| **Camera-Distance (Dolly) Zoom** *(Selected)* | Orbit radius $r$ (camera world position) | Changes the viewpoint distance to the PC case, producing natural viewpoint-dependent perspective changes while preserving projection parameters (`45°` FOV). | **Preferred** for 3D product configurators and inspection viewers. |
| **FOV (Optical) Zoom** | `Camera.fieldOfView` (Projection Matrix) | At a fixed camera position, changes projection magnification and framing (crop/scale of the view frustum), without altering the underlying viewpoint-dependent perspective relationships (occlusion and relative depth ratios from that eye point remain fixed). | Less natural for walking-around product inspection; does not change viewpoint parallax. |
| **Object Scaling** | `ProductRoot.localScale` | Breaks world-space scale conventions, shadow bias tuning, and floor alignment (`Y = 0`). | Unsuitable; violates scene invariance. |

---

## 3. Perspective Projection and View Matrix Relationships

In **Module 1 (WebGL 2.0)**, every vertex is transformed by the clip-space pipeline:

$$\vec{p}_{\text{clip}} = P \cdot V \cdot M \cdot \vec{p}_{\text{local}}$$

- **Model Matrix ($M$):** Represents `ProductRoot` and the PC case hierarchy. In Task 4.4, $M$ remains completely static.
- **Projection Matrix ($P$):** Encodes the vertical Field of View (`45°`), viewport aspect ratio, `nearClipPlane` (`0.016892716` world units), and `farClipPlane` (`50` world units). Camera-distance zoom does not modify any projection parameters, so **$P$ remains unchanged by zoom itself**, provided the viewport aspect ratio and other camera projection settings remain constant.
- **View Matrix ($V$):** Encodes the inverse of `Main Camera`'s world-space `Transform`. Changing the spherical radius $r$ translates the camera along its view ray toward or away from `CameraTarget`, updating only $V$ (`Camera.worldToCameraMatrix`). As $r$ decreases, the camera-space depth $|z_{\text{view}}|$ of every PC case vertex decreases, so perspective division ($x_{\text{ndc}} = x_{\text{clip}} / w_{\text{clip}}$ where $w_{\text{clip}} = -z_{\text{view}}$) enlarges the projected image naturally.

---

## 4. Spherical Coordinates with Variable Radius

Extending Task 4.3's fixed-radius spherical parameterization to a variable radius $r \in [r_{\text{minEff}}, r_{\text{maxEff}}]$ requires no duplication of orbit geometry:

$$x = r \cos(\phi) \sin(\theta), \qquad y = r \sin(\phi), \qquad z = r \cos(\phi) \cos(\theta)$$

$$\vec{p}_{\text{camera}} = \vec{p}_{\text{target}} + (x, y, z)$$

- `currentOrbitRadius` and `targetOrbitRadius` are initialized once in `Start()` from `initialOffset.magnitude` (`1.1261812` world units in `Module2Scene.unity`), guaranteeing zero framing jump upon entering Play Mode.
- Because `ApplyCameraTransform(currentYawDegrees, currentPitchDegrees, currentOrbitRadius)` always reconstructs `(x, y, z)` from the scalar `currentOrbitRadius` and orientates via `Quaternion.LookRotation(targetPosition - cameraPosition, Vector3.up)`, orbiting and zooming compose cleanly without radius drift or roll.

---

## 5. AABB and Bounding Sphere Mathematics

### 5.1. Aggregating Product Renderers via `Renderer.bounds`
Following the product-bounds pattern in [Module2SceneSetup.cs](../../../unity-projects/module2-viewer/Assets/Editor/Module2SceneSetup.cs#L1891-L1910), `TryComputeConservativeBoundingRadius()` scans active, enabled `Renderer` components under `ProductRoot` once during `Start()` (using `GetComponentsInChildren<Renderer>(includeInactive: false)` and skipping disabled renderers such as the excluded `Cube` platform) and merges their world-space Axis-Aligned Bounding Boxes (`Bounds.Encapsulate(r.bounds)`).

### 5.2. Conservative Bounding Sphere Centered on `CameraTarget`
An aggregated world-space AABB has center $\vec{c}_{\text{AABB}}$ and half-extents $\vec{e}_{\text{AABB}} = \frac{1}{2}\vec{s}_{\text{AABB}}$. If `CameraTarget` ($\vec{p}_{\text{target}}$) is offset from $\vec{c}_{\text{AABB}}$, the maximum possible distance from $\vec{p}_{\text{target}}$ to any point $\vec{v}$ inside the AABB is bounded by the triangle inequality:

$$\|\vec{v} - \vec{p}_{\text{target}}\| \le \|\vec{v} - \vec{c}_{\text{AABB}}\| + \|\vec{c}_{\text{AABB}} - \vec{p}_{\text{target}}\| \le \|\vec{e}_{\text{AABB}}\| + \|\vec{c}_{\text{AABB}} - \vec{p}_{\text{target}}\|$$

Thus, the conservative bounding-sphere radius centered on `CameraTarget` is:

$$R_{\text{product}} = \|\vec{c}_{\text{AABB}} - \vec{p}_{\text{target}}\| + \|\vec{e}_{\text{AABB}}\|$$

#### Scene Geometry Analysis (`Module2Scene.unity` & Task 4.2 `Editor.log`)
- **Observed Repository / Task 4.2 `Editor.log` Values:**
  - Normalized product-only bounds (`376` active renderers): `Center = (0.0000, 0.2400, 0.0000)`, `Size = (0.2079, 0.4800, 0.4493)` Unity world units (nominal meters under the project's scale convention).
  - `CameraTarget` position in `Module2Scene.unity`: `(0.0, 0.24, 0.0000000149)` world units (`centerOffset ≈ 0`).
  - `Main Camera`: `nearClipPlane = 0.016892716`, `farClipPlane = 50`, `FOV = 45°`, initial `orbitRadius = 1.1261812` world units.
- **Derived Theoretical Bounding Sphere (To Be Confirmed at Unity Runtime):**
  - $\vec{e}_{\text{AABB}} = (0.10395, 0.24000, 0.22465)$
  - $R_{\text{product}} = \sqrt{0.10395^2 + 0.24^2 + 0.22465^2} \approx \mathbf{0.34478}$ world units.
- *Limitation:* Exact runtime `Renderer.bounds` values depend on Unity's live transform/mesh evaluation when `Module2Scene` enters Play Mode; `OrbitCameraController` computes and caches them dynamically in `Start()` rather than hardcoding `0.34478`.

---

## 6. Minimum Zoom Distance and Near-Plane Clipping

A fragment is clipped by the hardware frustum if its camera-space depth is closer than `camera.nearClipPlane`. To keep the camera outside the conservative product bounding sphere with additional margin for the near clip plane and visual breathing room:

$$r_{\text{safeMin}} = R_{\text{product}} + z_{\text{near}} + m_{\text{safety}}$$

$$r_{\text{effectiveMin}} = \max(r_{\text{minConfig}}, r_{\text{safeMin}})$$

With the theoretical scene values ($R_{\text{product}} \approx 0.34478$, $z_{\text{near}} = 0.016892716$, $m_{\text{safety}} = 0.08$ world units):

- **Estimated Safe Minimum Radius:** $r_{\text{safeMin}} \approx 0.34478 + 0.01689 + 0.08 = \mathbf{0.44167}$ world units *(theoretical estimate derived from rounded Task 4.2 bounds; actual runtime `Renderer.bounds` are computed dynamically in `Start()`)*.
- **Initial vs. Final Configured Minimum Radius (UX Design Decision):**
  - The original configured minimum radius of **`0.60`** world units was implemented and passed all `17/17` initial acceptance tests.
  - After visually inspecting the rendered PC case in Play Mode, the student reduced `Min Radius` from **`0.60`** to **`0.45`** world units (a **25%** reduction in minimum camera-to-target distance, providing approximately **`1.3333×`** relative projection magnification at the `CameraTarget` plane) to improve close-up inspection of internal components.
  - This adjustment is a **usability refinement**, not a bug fix: `CameraTarget`, `45°` vertical FOV, model scale, and the controller architecture remain unchanged, and automatic bounding-sphere protection (`max(minRadius, safeMinimumRadius)`) continues to override `minRadius` whenever the runtime-computed safe minimum exceeds `0.45`. Note that closer zoom improves detail legibility around the case center but does not guarantee that every individual internal component can be independently centered or inspected from every possible viewpoint.
- **Expected Effective Minimum Radius:** $r_{\text{effectiveMin}} = \max(0.45, 0.44167) = \mathbf{0.45}$ world units (subject to actual runtime `Renderer.bounds`).
- **Near-Plane Clipping vs. Viewport Cropping at `r = 0.45`:** At `FOV = 45°`, the visible frustum vertical height at the `CameraTarget` plane ($z = 0.45$) is $2 \cdot 0.45 \cdot \tan(22.5^\circ) \approx \mathbf{0.3728}$ world units (compared with `0.4971` world units at `r = 0.60`). Note that this plane-center calculation does **not** guarantee that the entire 3D PC case fits inside the viewport at every orbit angle (corners closer to the camera subtend larger angles and extend past the viewport edges). **Viewport cropping** during close-up detail inspection is expected and acceptable, whereas **near-plane clipping** (cutting open geometry in front of `nearClipPlane`) is prevented by keeping $r \ge R_{\text{product}} + z_{\text{near}} + m_{\text{safety}}$.
- **Maximum Radius & Far-Plane Check (`maxRadius = 2.50`):** `farClipPlane - R_product - m_safety ≈ 50 - 0.345 - 0.08 = 49.575` world units, so `maxRadius = 2.50` stays far inside the far clipping plane while allowing ~`2.2×` zoom-out relative to the initial `1.1262` framing.
- **Non-Collision Disclaimer:** This conservative bounding-sphere check prevents the camera from entering the static product's enclosing sphere under the current scene assumptions, but is **not** a general physics/raycast collision system for arbitrary concave or moving environments.

---

## 7. Linear vs. Multiplicative Zoom

- **Linear Zoom** ($r \leftarrow r - s \cdot \Delta_{\text{step}}$): Moving `0.15` world units per notch feels sluggish when far away (`r = 2.5`) and abruptly aggressive when close (`r = 0.6`).
- **Multiplicative (Exponential) Zoom** *(Implemented)*:

  $$r_{\text{target}} \leftarrow \operatorname{clamp}\!\left(r_{\text{target}} \cdot e^{-s_{\text{norm}} \cdot k_{\text{zoom}}},\; r_{\text{effectiveMin}},\; r_{\text{effectiveMax}}\right)$$

  - Scroll up ($s_{\text{norm}} > 0$) multiplies by $e^{-k} < 1$ (zooms in); scroll down ($s_{\text{norm}} < 0$) multiplies by $e^{+k} > 1$ (zooms out).
  - When clamping against `[effectiveMinRadius, effectiveMaxRadius]` does not intervene (and ignoring floating-point rounding and per-frame input filtering), zooming in $N$ notches and out $N$ notches are mathematical inverses ($e^{-Nk} \cdot e^{+Nk} = 1$).
  - With `zoomSensitivity = 0.12`: each standard normalized notch (`±1.0`) changes distance by `~11.3%` inward (`0.8869×`) or `~12.7%` outward (`1.1275×`). Theoretically (assuming exactly `1.0` normalized scroll unit per notch and no per-frame input filtering losses), reaching `minRadius = 0.45` from `1.1262` requires $\ln(1.1262 / 0.45) / 0.12 \approx \mathbf{7.64}$ normalized scroll units (**~8 whole wheel notches**), and reaching `maxRadius = 2.50` requires $\ln(2.50 / 1.1262) / 0.12 \approx \mathbf{6.65}$ normalized scroll units (**~7 whole wheel notches**).

---

## 8. Mouse Scroll Input and Normalization

Direct inspection of the installed package `com.unity.inputsystem` `1.20.0` (`InputSettings.cs`, lines `774–775`, `872–890`) confirms:

- Default `m_UpdateMode = UpdateMode.ProcessEventsInDynamicUpdate` (input is processed before `MonoBehaviour.Update()`).
- Default `m_ScrollDeltaBehavior = ScrollDeltaBehavior.UniformAcrossAllPlatforms` (no custom `.inputsettings` asset overrides this in `unity-projects/module2-viewer/`). Under `UniformAcrossAllPlatforms`, Unity normalizes scroll wheel deltas into approximately `[-1, 1]` per notch across platforms.
- **Normalization Strategy (`NormalizeScrollDelta()`):**
  1. Reject `NaN`, `Infinity`, and near-zero values (`<= 1e-5`).
  2. Query `InputSystem.settings.scrollDeltaBehavior` at runtime: under the project's verified `UniformAcrossAllPlatforms` setting, preserve the already-normalized value (retaining fractional precision-trackpad deltas without integer quantization). If a project switches to `KeepPlatformSpecificInputRange` and reports magnitudes `>= 12`, a **heuristic fallback** divides by `120f` (the typical Windows raw wheel delta per notch).
  3. Clamp to `[-5, +5]` notches per frame to guard against OS/driver spikes; note that this per-frame clamp may discard some legitimate high-magnitude accumulated scroll input during an unusually fast flick in a single frame.
  4. **Never multiply by `Time.deltaTime`:** like `Mouse.current.delta`, `Mouse.current.scroll` is a per-frame **displacement**, not a per-second velocity.

---

## 9. Exponential Radius Smoothing

Zoom distance transitions use the same time-based exponential damping form as Task 4.3 orbit angles:

$$\alpha_{\text{zoom}} = 1 - e^{-k_{\text{zoomSmooth}} \cdot \Delta t}$$

$$r_{\text{current}} \leftarrow \operatorname{Lerp}(r_{\text{current}}, r_{\text{target}}, \alpha_{\text{zoom}})$$

- Follows the existing `Enable Smoothing` toggle in the Inspector: when disabled, `currentOrbitRadius = targetOrbitRadius` immediately.
- On application focus loss (`OnApplicationFocus(false)`) or component disable (`OnDisable()`), `CancelActiveDrag(snapTargetsToCurrent: true)` snaps `targetOrbitRadius = currentOrbitRadius` alongside yaw/pitch so pending zoom smoothing never resumes unexpectedly upon returning to the window.

---

## 10. Dynamic Floor Constraint with Changing Radius

Because the floor-derived lower pitch limit depends inversely on the orbit radius:

$$\phi_{\text{floorMin}}(r) = \arcsin\!\left(\operatorname{clamp}\!\left(\frac{y_{\text{floor}} + c_{\text{clearance}} - y_{\text{target}}}{r}, -1, 1\right)\right)$$

changing $r$ dynamically shifts the allowed lowest viewing angle (for `target.y = 0.24`, `floorY = 0`, `clearance = 0.05` world units):

| Orbit Radius $r$ (world units) | Theoretical Floor-Derived Lower Pitch $\phi_{\text{floorMin}}(r)$ | Camera Height $y_{\text{camera}}$ at $\phi_{\text{floorMin}}$ |
|---|---|---|
| `0.4500` (Final Min Zoom) | **`-24.98°`** | `0.0500` |
| `0.6000` (Original Min Zoom) | **`-18.46°`** | `0.0500` |
| `0.8000` | **`-13.74°`** | `0.0500` |
| `1.1262` (Initial Pose) | **`-9.71°`** | `0.0500` |
| `1.8000` | **`-6.06°`** | `0.0500` |
| `2.5000` (Max Zoom) | **`-4.36°`** | `0.0500` |

**Critical Transition Coupling:** If the user orbits down to `-24.98°` at close range (`r = 0.45`, `y = 0.05`) and then zooms **out** toward `r = 2.50`, keeping pitch at `-24.98°` would push the camera far below the floor (`y = 0.24 + 2.5 * sin(-24.98°) ≈ -0.82`). Because `LateUpdate()` updates `currentOrbitRadius` **first** and recalculates `GetEffectiveMinPitchDegrees(currentOrbitRadius)` **before** clamping `targetPitchDegrees` and `currentPitchDegrees`, the camera smoothly glides along the `Y = 0.05` floor boundary from `-24.98°` up to `-4.36°` throughout the entire zoom-out transition.

---

## 11. Implementation Architecture and Execution Flow

```text
[Start()]
  ├─ cachedCamera = GetComponent<Camera>()
  └─ InitializeFromCurrentPose()
       ├─ Validate target != null & initialRadius >= 0.001
       ├─ currentOrbitRadius = targetOrbitRadius = initialRadius
       ├─ InitializeZoomBounds(initialRadius)
       │    ├─ TryComputeConservativeBoundingRadius(productRoot, target.position)
       │    ├─ TryGetValidatedZoomBounds() -> [effectiveMinRadius, effectiveMaxRadius]
       │    └─ Verify effectiveMin <= initialRadius <= effectiveMax (disable zoom safely if invalid)
       └─ Compute initial yaw/pitch and ApplyCameraTransform(...)

[Update()]
  ├─ Guard: isInitialized, target != null, Application.isFocused, Mouse.current != null
  ├─ ProcessOrbitDragInput(mouse)   -> updates targetYawDegrees, targetPitchDegrees (left-drag only)
  └─ ProcessZoomScrollInput(mouse)  -> reads mouse.scroll.y independently of left-button state
       ├─ NormalizeScrollDelta(rawScrollY)
       └─ targetOrbitRadius = Clamp(targetOrbitRadius * exp(-scroll * zoomSensitivity), min, max)

[LateUpdate() — Strict 7-Step Order]
  1. Validate and clamp targetOrbitRadius to [effectiveMinRadius, effectiveMaxRadius]
  2. Smooth currentOrbitRadius toward targetOrbitRadius (or assign directly if !enableSmoothing)
  3. Clamp currentOrbitRadius to [effectiveMinRadius, effectiveMaxRadius]
  4. Recalculate [effectiveMinPitch, effectiveMaxPitch] using currentOrbitRadius
  5. Clamp targetPitchDegrees, update currentYawDegrees & currentPitchDegrees safely
  6. Reconstruct spherical position using currentOrbitRadius
  7. Apply Quaternion.LookRotation(targetPosition - cameraPosition, Vector3.up)
```

---

## 12. Technical Decisions and Trade-Offs

1. **Single Unified Controller:** Extending `OrbitCameraController.cs` rather than creating a second script avoids conflicting `Transform` writes and script-execution-order bugs between orbit and zoom.
2. **Preserved Serialized Field Names:** All 9 Task 4.3 serialized fields retain their exact names so `Module2Scene.unity`'s existing `Main Camera` configuration loads seamlessly without losing values.
3. **Fail-Closed Invalid Configuration Handling:** Zoom requires verified product bounds, a valid `Camera` component with valid finite near/far clipping planes, a positive finite `maxFarSafeRadius`, and a valid `[effectiveMinRadius, effectiveMaxRadius]` interval containing `initialRadius`. If `productRoot` is missing, has no active enabled renderers, or any zoom bound is invalid/non-finite, `OrbitCameraController` **fails closed**: it sets `isZoomConfigurationValid = false`, logs a single clear warning, preserves the accepted initial camera distance, and keeps all Task 4.3 orbit controls active—never falling back to unverified `minRadius` alone or an assumed `nearClipPlane`. Similarly, if a runtime Inspector edit during Play Mode produces invalid bounds, `LateUpdate()` freezes `targetOrbitRadius = currentOrbitRadius` and `ProcessZoomScrollInput()` ignores scroll input so no further zoom movement occurs (note: freezing the radius halts zoom changes, but cannot guarantee that arbitrary externally modified clipping planes or scene geometry remain valid). Because product bounds and initial zoom validation run once in `Start()`, correcting `Product Root` or invalid bounds in the Inspector requires restarting Play Mode to re-initialize cached bounds.
4. **Static Bounds Caching:** Scanning `ProductRoot`'s 376 renderers once in `Start()` avoids per-frame `GetComponentsInChildren<Renderer>()` allocations, trading dynamic-geometry tracking (unnecessary for this static PC case) for zero per-frame GC overhead.

---

## 13. Code Walkthrough

Source file: [OrbitCameraController.cs](../../../unity-projects/module2-viewer/Assets/Scripts/Camera/OrbitCameraController.cs) (`825` lines, namespace `Prethesis.Module2.CameraControls`).

| Section / Method | Verified Line Range | Responsibility |
|---|---|---|
| Constants & Serialized Fields | `L23–L89` | Preserves all 9 Task 4.3 serialized fields and adds the `Zoom (FR-M2-03)` Inspector block (`productRoot`, `enableZoom`, `zoomSensitivity`, `minRadius`, `maxRadius`, `zoomSafetyMargin`, `zoomSmoothingSpeed`). |
| Runtime Zoom & Guard State | `L90–L121` | Stores `cachedCamera`, `targetOrbitRadius`, `currentOrbitRadius`, `cachedProductBoundingRadius`, `hasValidProductBounds`, `isZoomConfigurationValid`, and one-shot warning guard flags. |
| `OnValidate()` | `L127–L147` | Validates both orbit and zoom Inspector parameters (`minRadius >= 0.05`, `maxRadius >= minRadius`, positive sensitivity/smoothing). |
| `Start()` & `Update()` | `L154–L192` | Caches `Camera`, calls `InitializeFromCurrentPose()`, and dispatches `ProcessOrbitDragInput(mouse)` and `ProcessZoomScrollInput(mouse)` independently. |
| `LateUpdate()` | `L201–L266` | Executes the 7-step radius-first update order; fails closed (freezes `targetOrbitRadius = currentOrbitRadius`) if runtime Inspector edits make zoom bounds invalid. |
| `OnApplicationFocus()` & `OnDisable()` | `L274–L293` | Cancels active drags and snaps `targetYawDegrees`, `targetPitchDegrees`, and `targetOrbitRadius` to current values on focus loss/disable. |
| `ProcessOrbitDragInput()` | `L301–L353` | Preserves Task 4.3 drag handling and clamps target pitch against the active reference radius. |
| `ProcessZoomScrollInput()` & `NormalizeScrollDelta()` | `L361–L428` | Reads `mouse.scroll.ReadValue().y`, adapts to `InputSystem.settings.scrollDeltaBehavior` (with heuristic `120f` fallback), clamps spikes, validates zoom bounds before applying `exp(-scroll * zoomSensitivity)`, and clamps `targetOrbitRadius`. |
| `InitializeFromCurrentPose()` & `InitializeZoomBounds()` | `L435–L574` | Captures initial radius/yaw/pitch, computes cached product bounding sphere, fails closed if `productRoot` bounds are missing/invalid or `initialRadius` is outside effective bounds, and preserves framing. |
| `TryComputeConservativeBoundingRadius()` | `L588–L637` | Encapsulates active enabled `Renderer.bounds` under `productRoot`, adds `centerOffset + extents.magnitude`, and rejects non-finite or too-small radii. |
| `TryGetValidatedZoomBounds()` | `L649–L718` | Fails closed if product bounds, `Camera`, near/far clip planes, `maxFarSafeRadius`, or resulting effective limits are missing, non-finite, or geometrically invalid. |
| `ApplyCameraTransform()`, `GetEffectiveMinPitchDegrees()`, `WrapAngleDegrees()`, `CancelActiveDrag()` | `L731–L823` | Reconstructs spherical pose, computes dynamic floor pitch bound, wraps yaw into `[-180, 180)`, and resets drag + smoothing targets. |

---

## 14. Verified Final Inspector Configuration (`Module2Scene.unity`)

In [Module2Scene.unity](../../../unity-projects/module2-viewer/Assets/Scenes/Module2Scene.unity), `OrbitCameraController` (`MonoBehaviour` `fileID: 1579409747`, script GUID `75d057322e23ac846991d6e5597d69a8`) on `Main Camera` (`fileID: 1579409742`) has the following verified serialized configuration (matching the synchronized defaults in `OrbitCameraController.cs`):

| Inspector Field | Serialized YAML Field | Verified Final Value |
|---|---|---|
| **Target** | `target` | `CameraTarget (Transform)` (`fileID: 1949636057`) |
| **Product Root** | `productRoot` | `ProductRoot (Transform)` (`fileID: 209943462`) |
| **Orbit Sensitivity** | `orbitSensitivity` | `0.2` |
| **Min Pitch Degrees** | `minPitchDegrees` | `-80` |
| **Max Pitch Degrees** | `maxPitchDegrees` | `80` |
| **Enforce Floor Constraint** | `enforceFloorConstraint` | Enabled (`1`) |
| **Floor Y** | `floorY` | `0` |
| **Camera Floor Clearance** | `cameraFloorClearance` | `0.05` |
| **Enable Smoothing** | `enableSmoothing` | Enabled (`1`) |
| **Smoothing Speed** | `smoothingSpeed` | `12` |
| **Enable Zoom** | `enableZoom` | Enabled (`1`) |
| **Zoom Sensitivity** | `zoomSensitivity` | `0.12` |
| **Min Radius** | `minRadius` | `0.45` *(fine-tuned from initial `0.60`)* |
| **Max Radius** | `maxRadius` | `2.5` |
| **Zoom Safety Margin** | `zoomSafetyMargin` | `0.08` |
| **Zoom Smoothing Speed** | `zoomSmoothingSpeed` | `12` |
| **Camera FOV / Clipping Planes** | `Main Camera` (`Camera`) | `45°` vertical FOV, `near = 0.016892716`, `far = 50` (unchanged) |

---

## 15. Verification Results (Agent Static Checks vs. Student Runtime Observations)

To maintain strict experimental honesty (`AGENTS.md` §4.4 and §6.5), agent-performed static/repository checks and theoretical calculations are separated from manual Unity Editor and Play Mode observations confirmed by the student (`23/23` total checks passed across two stages).

### 15.1. Agent-Performed Static & Repository Checks (Verified)
- **Repository & Scene Diff Check:** Confirmed branch `feature/phase4-module2-viewer`, Task 4.3 committed (`97bf9c3`), and `Module2Scene.unity` diff contains only the `+7` lines adding `productRoot: {fileID: 209943462}` and the 6 zoom settings (`minRadius: 0.45`, `maxRadius: 2.5`, `enableZoom: 1`, `zoomSensitivity: 0.12`, `zoomSafetyMargin: 0.08`, `zoomSmoothingSpeed: 12`); `Target = CameraTarget` (`fileID: 1949636057`), script GUID (`75d057322e23ac846991d6e5597d69a8`), `.meta` files, Camera Transform/FOV/clipping planes, lighting, materials, textures, shaders, and `ProductRoot` Transform remain intact.
- **Input System Package Check:** Confirmed `com.unity.inputsystem` `1.20.0` default `ScrollDeltaBehavior.UniformAcrossAllPlatforms`.
- **Static Syntax & Whitespace Checks:** Balanced braces/parentheses/brackets verified in `OrbitCameraController.cs` (`825` lines); `git diff --check` verified with zero errors; zero absolute local URI links in documentation.

### 15.2. Stage 1 — Student-Confirmed Original Acceptance Testing (`17/17` Passed, Configured `Min Radius = 0.60`)

| # | Acceptance Criterion | Test Condition | Status |
|---|---|---|---|
| 1 | C# compilation & zero Console errors/warnings | Normal configuration (`Min Radius = 0.60`) | Passed (Student-confirmed) |
| 2 | Zoom in (scroll up) & zoom out (scroll down) | Play Mode mouse wheel | Passed (Student-confirmed) |
| 3 | Independent mouse-wheel zoom without holding left button | No mouse buttons pressed | Passed (Student-confirmed) |
| 4 | Original minimum & maximum radius enforcement (`0.60` / `2.50`) | Scroll to both limits | Passed (Student-confirmed) |
| 5 | Product penetration & near-plane clipping prevention | Orbit 360° at minimum zoom | Passed (Student-confirmed) |
| 6 | Zoom smoothing enabled vs. disabled | Toggle `Enable Smoothing` in Play Mode | Passed (Student-confirmed) |
| 7 | Simultaneous orbit and zoom | Left-drag while scrolling wheel | Passed (Student-confirmed) |
| 8 | Dynamic floor constraint during zoom transitions | Zoom out from lowest floor-clamped angle | Passed (Student-confirmed) |
| 9 | Constant Camera FOV (`45°`) | Inspector check during Play Mode | Passed (Student-confirmed) |
| 10 | Initial camera framing preserved | Play Mode entry check | Passed (Student-confirmed) |
| 11 | Focus loss & regain behavior | Alt-Tab mid-settle and return | Passed (Student-confirmed) |
| 12 | Task 4.3 orbit regression checks | 360° yaw, `+80°` pole safety, zero roll, no drag jump | Passed (Student-confirmed) |
| 13 | `ProductRoot` Transform & visual assets preserved | Glass, RGB, textures, lighting, `#1E293B` intact | Passed (Student-confirmed) |
| 14 | Saved scene persistence | Exit Play Mode & reopen `Module2Scene` | Passed (Student-confirmed) |
| 15 | **Invalid Config Test (Separate):** Missing `Product Root` reference | Temporarily unset `Product Root`: **1 intentional warning**, zoom disabled, orbit active, initial framing preserved | Passed (Student-confirmed) |
| 16 | **Recovery Test:** Restored `Product Root` reference | Reassign `ProductRoot`, save, restart Play Mode -> normal zoom resumes with zero warnings | Passed (Student-confirmed) |
| 17 | **Automatic Bounding-Sphere Protection:** Lower `Min Radius` to `0.1` | Temporarily set `Min Radius = 0.1` -> automatic safe minimum prevents clipping | Passed (Student-confirmed) |

> **Note on Test #15:** Test #15 intentionally triggered a single fail-closed Console warning to verify missing-reference safety and was executed separately from the normal zero-warning verification (#1 and #16).

### 15.3. Stage 2 — Student-Confirmed Final UX Fine-Tuning Regression Testing (`6/6` Passed, Final `Min Radius = 0.45`)

After manually changing `Min Radius` from `0.60` to `0.45` in Edit Mode and saving `Module2Scene.unity`, the student confirmed all 6 regression tests passed:

| # | Regression Criterion | Status |
|---|---|---|
| 1 | Minimum radius enforcement at `0.45`, subject to automatic bounding-sphere protection | Passed (Student-confirmed) |
| 2 | Acceptable close-up visual quality without product penetration or near-plane clipping | Passed (Student-confirmed) |
| 3 | Continuous 360-degree horizontal orbit at the new minimum zoom distance (`0.45`) | Passed (Student-confirmed) |
| 4 | Dynamic floor constraint during zoom-out from the lowest viewing angle | Passed (Student-confirmed) |
| 5 | Maximum radius remains `2.50` | Passed (Student-confirmed) |
| 6 | Zero new Console errors or warnings under normal configuration, and `Min Radius = 0.45` persists after exiting Play Mode | Passed (Student-confirmed) |

> **Scope of Runtime Evidence:** All `23/23` runtime results above are manual student observations in Unity Editor on Windows. Exact runtime bounding-sphere measurements, frame-rate benchmarks, automated test suites, and browser/WebGL runtime tests were not performed in Task 4.4.

---

## 16. Suggested Hands-on Experiments (Optional Student Exploration)

1. **Testing the Floor-Constraint Coupling During Zoom-Out:**
   - *Action:* In Play Mode, zoom in to minimum (`r ≈ 0.45`), orbit down to the floor limit (`Position.Y ≈ 0.05`, steeper theoretical pitch `~ -24.98°`), then scroll rapidly outward to `r ≈ 2.50` while watching `Main Camera → Transform → Position.Y` and `Rotation.X`.
   - *Expected Outcome:* `Position.Y` stays clamped at `~0.05` throughout the entire transition while the camera gently levels upward toward `~ -4.36°`.
2. **Testing Automatic Bounding-Sphere Protection:**
   - *Action:* In Play Mode, temporarily lower `Min Radius` from `0.45` to `0.1` and scroll all the way in.
   - *Expected Outcome:* The camera still stops around `r ≈ 0.4417` (`0.3448 + 0.0169 + 0.08`, subject to actual runtime `Renderer.bounds`) instead of `0.1`, preventing it from penetrating the PC case.
3. **Comparing Multiplicative Feel Near vs. Far:**
   - *Action:* Count wheel notches from initial pose (`1.1262`) to min (`0.45`) and from initial pose to max (`2.50`).
   - *Expected Outcome:* Theoretically around `8` whole notches inward (`~7.64` normalized scroll units) and `7` whole notches outward (`~6.65` normalized scroll units), assuming `1.0` normalized unit per notch and no input filtering losses.

---

## 17. Current Limitations and Deferred Work

- **Static Bounding Sphere Assumption & Restart Requirement:** Product bounds and zoom validation are cached once in `Start()`, assuming `ProductRoot` does not move, scale, or toggle renderers at runtime. Correcting a missing `Product Root` or invalid initial zoom configuration in the Inspector requires restarting Play Mode to re-initialize cached bounds.
- **Inherited Task 4.3 Limitations:** Extreme yaw input accumulation exceeding `180°` between `targetYawDegrees` and `currentYawDegrees` remains subject to `Mathf.LerpAngle` shortest-path selection; running `Module2SceneSetup.cs` (`Create Inspection Scene`) would overwrite the manually configured `OrbitCameraController` component and its `Target` / `Product Root` references in `Module2Scene.unity`.
- **Heuristic Scroll Fallback & Per-Frame Clamp:** The `120f` division under `KeepPlatformSpecificInputRange` is a heuristic fallback, and clamping normalized scroll deltas to `[-5, +5]` notches per frame may discard some legitimate high-magnitude accumulated scroll input during an unusually fast flick.
- **Runtime Freeze Limitation:** If invalid Inspector edits are made during Play Mode, freezing `targetOrbitRadius = currentOrbitRadius` stops further zoom movement, but cannot guarantee that arbitrary externally modified clipping planes or scene geometry remain valid.
- **No Pointer-Over-UI Guard Yet:** Deferred to **Task 4.5** when material customization UI controls are introduced (scrolling or clicking over UI panels will need `EventSystem.current.IsPointerOverGameObject()`).
- **WebGL Browser Wheel Normalization:** Different desktop browsers (Chrome, Firefox, Edge, Safari) and trackpads can emit varying WebGL wheel magnitudes; browser/iframe verification is deferred to **Tasks 4.6–4.8**.
- **Out-of-Scope Controls:** Touch pinch-to-zoom, camera panning, component selection, component-focused inspection, camera reset, exploded views, and FOV zoom remain outside Task 4.4.

---

## 18. Conceptual Knowledge Check & Separate Answer Key

### Questions
1. Why does Task 4.4 implement **camera-distance (dolly) zoom** instead of reducing `Camera.fieldOfView` (FOV zoom)?
2. Why does `TryComputeConservativeBoundingRadius()` add `Vector3.Distance(combinedBounds.center, pivotWorldPosition)` to `combinedBounds.extents.magnitude`?
3. Why does multiplicative zoom (`r *= exp(-scroll * zoomSensitivity)`) behave better than linear zoom (`r -= scroll * step`) across a wide range of distances?
4. In `LateUpdate()`, why must `currentOrbitRadius` be updated and clamped **before** `GetEffectiveMinPitchDegrees(currentOrbitRadius)` is called?
5. Why did we inspect `InputSettings.ScrollDeltaBehavior` in `com.unity.inputsystem` `1.20.0` instead of blindly dividing `mouse.scroll.ReadValue().y` by `120`?

### Separate Answer Key
1. Dolly zoom changes only the **View Matrix** (moving the camera closer/farther along its view ray, producing natural viewpoint-dependent perspective changes) while leaving the camera's projection parameters (`45°` FOV) untouched. By contrast, changing `Camera.fieldOfView` from a fixed eye position only changes projection magnification and framing without changing viewpoint parallax.
2. By the triangle inequality, if `CameraTarget` is offset from the AABB center, a corner of the AABB can be up to `||c - pivot|| + ||extents||` away from `CameraTarget`. Adding the center offset guarantees the sphere centered on `CameraTarget` still encloses the entire product.
3. Linear steps feel too slow when far away and too jumpy when close. Exponential scaling moves by a constant percentage per notch, and—when clamping does not intervene (ignoring floating-point rounding and input filtering)—zooming in $N$ notches followed by zooming out $N$ notches returns to the starting radius ($e^{-Nk} \cdot e^{+Nk} = 1$).
4. Because the floor-derived minimum pitch $\arcsin((y_{\text{floor}} + c - y_{\text{target}}) / r)$ rises toward `0°` as $r$ increases. Updating $r$ first guarantees that zooming out from a low angle re-clamps pitch immediately on every frame of the transition so the camera never dips below `Y = floorY + clearance`.
5. In Input System `1.20.0`, the default `ScrollDeltaBehavior` is `UniformAcrossAllPlatforms` (already returning `[-1, 1]` per notch). Blindly dividing by `120` would shrink zoom steps by `120×` and make the wheel feel completely broken.
