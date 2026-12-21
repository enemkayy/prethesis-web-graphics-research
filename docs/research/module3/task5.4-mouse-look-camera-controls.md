# Phase 5 – Task 5.4: Mouse-Look Camera Controls (Stages A, B & C)

- **Module:** Module 03 – Web Games (`unity-projects/module3-game/` -> `modules/module3-webgame/`)
- **Official Portal Route:** `#/module3`
- **Phase & Task:** Phase 5 – Task 5.4 (Stage A: Research & Baseline Verification — Completed; Stage B: `MouseLook.cs` Implementation — Completed; Stage C: Manual Unity Attachment, Play Mode Testing, Sensitivity Calibration `0.15 -> 0.12` & Final Post-Edit Smoke Test — Completed)
- **Development Branch:** `feature/phase5-module3-webgame`
- **Baseline Commit:** `25af21e` (`feat(module3): implement and verify WASD character movement`)
- **Target Scene:** `unity-projects/module3-game/Assets/Scenes/Module3Scene.unity`
- **Primary Script:** `unity-projects/module3-game/Assets/Scripts/MouseLook.cs`
- **Engine Stack:** Unity `6000.6.3f1 (45d8eee7de74)`, Universal Render Pipeline (URP `17.6.0`), Input System (`1.20.0`, New Input System only), C#
- **Last Updated:** 2026-12-21
- **Status:** **Task 5.4 COMPLETED (`[x]` in `TASKS.md`)** — Stage A baseline verification, Stage B `MouseLook.cs` implementation, Stage C student-observed Play Mode testing with calibrated sensitivity `0.12`, independent agent repository verification, and the final post-edit compilation & Play Mode smoke test are all completed and accepted; ready to proceed to **Task 5.5 (Configure `BoxCollider` Boundaries)**. *(WebGL browser/iframe Pointer Lock verification remains deferred to Tasks 5.7–5.9.)*

---

## 1. Research Objectives and Scope Boundaries

### 1.1. Research Objectives

Task 5.4 adds responsive first-person camera orientation and Web-compatible cursor capture to the navigable `Player` rig verified in Task 5.3. Specifically, Task 5.4 aims to:

1. **Verify the Accepted Task 5.3 Baseline (Stage A):** Confirm that the Git state, Unity Editor/Input System versions, `Module3Scene.unity` hierarchy, and `PlayerMovement.cs` remain intact before introducing rotational controls.
2. **Design Decoupled First-Person Yaw/Pitch Rotation (Stage B):** Implement `MouseLook.cs` on the `Player` root so horizontal yaw rotates `Player` around world Y while clamped vertical pitch rotates only the child `Main Camera` around local X—preserving zero roll, an upright `CharacterController`, and unmodified WASD steering.
3. **Establish Deterministic Frame Ordering:** Guarantee that camera yaw updates before `PlayerMovement` computes horizontal velocity on the same frame via `[DefaultExecutionOrder(-10)]`, without editing `PlayerMovement.cs` or global `ProjectSettings`.
4. **Implement Safe Cursor Lock & Focus Lifecycle:** Require an explicit user left-click to lock the cursor, give `Escape` unlock precedence, discard stale lock-transition deltas, release safely on focus loss/disable/destroy, and prevent unintended auto-relocking.
5. **Prepare for WebGL Browser Pointer Lock:** Verify `WebGLInput.stickyCursorLock` in Unity `6000.6.3f1`, configure non-sticky cursor locking under `#if UNITY_WEBGL && !UNITY_EDITOR`, distinguish lock requests from observed locked state, and document browser/iframe Pointer Lock constraints ahead of Tasks 5.7–5.9.

### 1.2. Scope Boundaries

- **In Scope (Task 5.4):**
  - Baseline verification of commit `25af21e` and installed Unity `6000.6.3f1` / Input System `1.20.0` APIs.
  - `unity-projects/module3-game/Assets/Scripts/MouseLook.cs` (namespace `Prethesis.Module3`).
  - Research documentation and pending Stage C Play Mode acceptance plan.
- **Out of Scope / Deferred:**
  - Modifying `PlayerMovement.cs`, `Module3Scene.unity`, `InputSystem_Actions.inputactions`, furniture prefabs, materials, lighting, URP Pipeline Assets, or other modules.
  - Gating WASD movement when the cursor is unlocked (preserves accepted Task 5.3 behavior).
  - Furniture `BoxCollider` boundaries (**Task 5.5**).
  - `Physics.Raycast()` object interaction and crosshair/UI prompts (**Task 5.6**).
  - Extra mechanics (jumping, crouching, sprinting, head bobbing, camera smoothing, top-down camera mode).
  - WebGL build export, portal iframe `sandbox`/Pointer Lock integration, and browser verification (**Tasks 5.7–5.9**).

---

## 2. First-Person Camera Architecture

Task 5.3 established a two-level `Player` hierarchy specifically designed to separate body locomotion/yaw from eye-level pitch:

```text
Player (Root GameObject)
│  World Transform: Pos (0, 0.02, -1.5), Rot = Quaternion.Euler(0, yaw, 0), Scale (1, 1, 1)
│  Components: CharacterController, PlayerMovement (order 0), MouseLook (order -10, Stage C)
│
└── Main Camera (Direct Child GameObject)
       Local Transform: Pos (0, 1.6, 0), LocalRot = Quaternion.Euler(pitch, 0, 0), Scale (1, 1, 1)
       Components: Camera (Perspective, FOV 60°), AudioListener, UniversalAdditionalCameraData
```

### Why Separate Yaw and Pitch Across Parent and Child?

1. **Upright Physics Capsule:** `CharacterController` assumes a vertical capsule aligned with world `+Y`. Rotating `Player` only around `Y` keeps the capsule strictly upright so floor contact, wall sliding, and `PlayerMovement`'s `transform.forward`/`transform.right` vectors stay horizontal on the XZ plane.
2. **Automatic Locomotion Alignment:** Because `PlayerMovement.ComputeHorizontalVelocity()` projects WASD onto `transform.right` and `transform.forward`, rotating `Player` around `Y` immediately steers WASD in the direction the user faces—while looking up or down tilts only `Main Camera` and has **zero** effect on walking speed or vertical movement.
3. **Transform Inheritance Preserves Eye Offset:** Rotating `Player` around `Y` leaves `Main Camera`'s local offset `(0, 1.6, 0)` directly above `Player`'s center axis, so turning the head never swings the camera in an arc or changes eye height.

---

## 3. Yaw, Pitch, and Roll Theory

In 3D rigid-body orientation, the three Tait–Bryan (Euler) rotational degrees of freedom for a camera are:

| Degree of Freedom | Axis in Unity (Left-Handed Y-Up) | Physical Meaning | Role in Module 3 |
|---|---|---|---|
| **Yaw** ($\psi$) | World **`+Y`** (vertical up) | Turning head left/right around the vertical axis | Applied to **`Player` root** (unbounded 360° horizontal turning, wrapped to $[-180°, +180°]$) |
| **Pitch** ($\theta$) | Camera local **`+X`** (right) | Tilting gaze up/down around the ear-to-ear axis | Applied to **`Main Camera` child**, clamped strictly inside $[-80°, +80°]$ |
| **Roll** ($\phi$) | Camera local **`+Z`** (forward) | Tilting head sideways toward left/right shoulder | Explicitly **locked to `0°`** on both `Player` and `Main Camera` |

### Why Roll Must Remain Zero

If incremental rotations are applied via `transform.Rotate(...)` around mixed local/world axes without reconstructing clean yaw and pitch each frame, small floating-point residuals accumulate into unintended **roll** ($\phi \neq 0$), tilting the room horizon diagonally. Constructing `Quaternion.Euler(0f, yawDegrees, 0f)` and `Quaternion.Euler(pitchDegrees, 0f, 0f)` directly from two scalar angles guarantees mathematically **zero roll** across arbitrarily long sessions.

---

## 4. Local and World Coordinate Systems

Unity uses a **left-handed, Y-up** coordinate system (`+X` right, `+Y` up, `+Z` forward). Using the **left-hand thumb rule** (point left thumb along the positive rotation axis; fingers curl in the positive rotation direction):

- **Around `+Y` (Yaw):** Thumb points up (`+Y`); fingers curl from `+Z` (forward) toward **`+X` (right)** (clockwise viewed from above).
  - Increasing `yawDegrees` (`+`) turns the player **right**.
  - Decreasing `yawDegrees` (`-`) turns the player **left**.
- **Around local `+X` (Pitch):** Thumb points right (`+X`); fingers curl from `+Y` (up) toward `+Z` (forward) and **downward** toward `-Y`.
  - **Negative** local X rotation (`-80°`) tilts the camera **upward** toward the ceiling.
  - **Positive** local X rotation (`+80°`) tilts the camera **downward** toward the floor.

### World Space vs. Local Space Assignment

- **`Player` uses world rotation (`transform.rotation`):** `Player` is a scene root (`m_Father = 0`), so `transform.rotation` aligns its yaw cleanly with world `+Y`.
- **`Main Camera` uses local rotation (`cameraTransform.localRotation`):** Because `Main Camera` is a child of `Player`, `localRotation` rotates around the `Player`'s *already yawed* local X axis (`transform.right`), rather than the fixed world X axis. Assigning world rotation directly to `Main Camera` would ignore `Player`'s yaw or cause pitch to twist into roll whenever the player is not facing `+Z`.

---

## 5. Rotation Equations and Quaternion Representation

### 5.1. Quaternion Composition via Parent-Child Inheritance

Internally, Unity stores every `Transform` orientation as a unit **Quaternion** $q = (x, y, z, w)$ with $\|q\| = 1$. In `MouseLook.ApplyLookRotation()`:

$$q_{\text{player}} = \text{Quaternion.Euler}(0,\ \psi,\ 0)$$
$$q_{\text{camera, local}} = \text{Quaternion.Euler}(\theta,\ 0,\ 0)$$

Through Unity's parent-child transform hierarchy, `Main Camera`'s resulting world orientation is the exact Quaternion product:

$$q_{\text{camera, world}} = q_{\text{player}} \cdot q_{\text{camera, local}}$$

This order applies local pitch $\theta$ around the yawed right axis first in local coordinates (equivalently, pitch in local space followed by yaw in world space), producing a clean, roll-free camera basis.

### 5.2. Why Explicit Scalar Angles + Quaternion Assignment?

Reading back `transform.eulerAngles` every frame and adding mouse deltas directly is fragile because Unity converts Quaternions to `[0, 360)` Euler angles using multiple equivalent representations (e.g., `350°` instead of `-10°`, or sudden `180°` flips near `±90°`). Maintaining dedicated scalar state (`yawDegrees` and `pitchDegrees`) initialized once via `NormalizeSignedAngle(...)` in `Awake()` and writing fresh Quaternions in `ApplyLookRotation()` completely avoids Euler wrap-around bugs and floating-point drift.

---

## 6. Mouse Delta and Sensitivity Mathematics

### 6.1. Non-Inverted Update Equations

On each locked, focused frame where `mouseDelta = (dx, dy)` is non-zero:

$$\psi_{t} = \text{NormalizeSignedAngle}\!\left(\psi_{t-1} + dx \cdot s\right)$$
$$\theta_{t} = \text{Clamp}\!\left(\theta_{t-1} - dy \cdot s,\ \theta_{\min},\ \theta_{\max}\right)$$

where:
- $dx = \text{mouseDelta.x}$ (`+` moving right, `-` moving left),
- $dy = \text{mouseDelta.y}$ (`+` moving up, `-` moving down),
- $s = \text{mouseSensitivity}$ (calibrated final setting: **`0.12`** degrees per unit of mouse delta; initial Stage B/C test baseline was `0.15`),
- $\theta_{\min} = -80°$ (upward pitch bound in Unity's left-handed local X convention),
- $\theta_{\max} = +80°$ (downward pitch bound).

Why subtract `dy * s` for pitch? Moving the mouse **up** yields positive `dy > 0`; subtracting it decreases local X rotation (more negative), tilting the camera **upward**—matching standard non-inverted first-person controls.

### 6.2. Why Mouse Delta Must NOT Be Multiplied by `Time.deltaTime`

A fundamental distinction in game input engineering separates **rates** from **displacements**:

| Quantity | Input Source | Physical Units | Needs `× Time.deltaTime`? |
|---|---|---|---|
| **WASD Locomotion (`PlayerMovement.cs`)** | Held digital keys (`Vector2` direction × `moveSpeed`) | Velocity ($\text{m/s}$) | **Yes** — converts velocity into frame displacement ($\Delta p = v \cdot \Delta t$) so speed is frame-rate independent. |
| **Mouse Look (`MouseLook.cs`)** | `<Mouse>/delta` (`Vector2`) | Accumulated displacement per frame ($\Delta x, \Delta y$ pointer counts/pixels since last frame) | **No** — the OS / Input System already integrated mouse movement over the elapsed frame duration. |

Suppose a user sweeps the mouse `200` pointer units horizontally in `0.5` seconds under the calibrated final sensitivity `s = 0.12`:
- At `60 FPS` (`30` frames), each frame delivers ~`6.67` units → sum of deltas = `200` → total yaw = `200 × 0.12 = 24°` *(historically `200 × 0.15 = 30°` under the initial Stage B setting)*.
- At `120 FPS` (`60` frames), each frame delivers ~`3.33` units → sum of deltas = `200` → total yaw = `200 × 0.12 = 24°` *(historically `30°` at `s = 0.15`)*.

*(Note: This illustrates the theoretical kinematic property of accumulated mouse delta; Task 5.4 performs qualitative manual Play Mode testing rather than instrumented multi-FPS quantitative sensitivity benchmarking.)*

If `mouseDelta` were erroneously multiplied by `Time.deltaTime` (`0.0167 s` at 60 FPS vs. `0.0083 s` at 120 FPS), the same physical hand movement would rotate **half as far** at 120 FPS as at 60 FPS—breaking frame-rate independence!

### 6.3. Sensitivity Calibration Mathematics (`0.15` → `0.12`)

During Stage C Play Mode testing inside the `6 × 6 × 3 m` room, the student found the initial `0.15` sensitivity slightly too fast for comfortable indoor inspection and manually validated `0.12` as the approved final value:

$$\text{Relative Reduction} = \frac{s_{\text{initial}} - s_{\text{final}}}{s_{\text{initial}}} = \frac{0.15 - 0.12}{0.15} = \frac{0.03}{0.15} = 0.20 = 20\%$$

Because angular displacement scales linearly with sensitivity ($\Delta\psi = dx \cdot s$), reducing $s$ by `20%` reduces angular rotation per unit mouse movement by `20%`. Equivalently, completing a full `360°` horizontal turn increases from $360 / 0.15 = 2400$ mouse-delta units to $360 / 0.12 = 3000$ units (`+25%` physical pointer travel), improving fine aiming control ahead of **Task 5.6 (`Physics.Raycast()` object interaction)** while keeping full room turns responsive.

---

## 7. Pitch Clamping

Clamping `pitchDegrees` inside `[-80°, +80°]` (and enforcing `AbsolutePitchLimitDegrees = 89°` in `SanitizeSettings()`) prevents two classic first-person camera failures:

1. **Camera Inversion (Over-the-Top Flip):** Without clamping, moving the mouse further upward pushes local X past `-90°` (e.g., `-110°`), flipping the camera upside down and inverting left/right yaw perception.
2. **Gimbal Singularity at `±90°`:** When pitch reaches exact `±90°`, the camera's local forward axis (`+Z`) becomes collinear with world up (`±Y`), collapsing horizontal look direction and destabilizing Euler-based orientation logic.

Staying strictly inside `[-80°, +80°]` gives a generous `160°` vertical field of inspection—sufficient to view both `Ceiling` (`Y = 3.0 m`) and `Floor` (`Y = 0.0 m`) comfortably inside the `6 × 6 × 3 m` room—with a `10°` safety margin away from the vertical poles.

---

## 8. New Input System and Action Lifecycle

Consistent with `PlayerMovement.cs` and `ProjectSettings.asset` (`activeInputHandler: 1`, `com.unity.inputsystem` `1.20.0`), `MouseLook.cs` owns three self-contained runtime `InputAction` instances without modifying `InputSystem_Actions.inputactions` or using legacy `UnityEngine.Input`:

| Action Field | `InputActionType` | Binding | Read API in `Update()` | Rationale |
|---|---|---|---|---|
| `lookAction` | `InputActionType.Value` (`expectedControlType: "Vector2"`) | `<Mouse>/delta` | `ReadValue<Vector2>()` (once per frame) | Reads the current frame's accumulated mouse displacement once, avoiding duplicate callback summation. |
| `lockCursorAction` | `InputActionType.Button` | `<Mouse>/leftButton` | `WasPressedThisFrame()` | Edge-triggered press detection prevents a held mouse button from re-locking after Escape or focus loss. |
| `unlockCursorAction` | `InputActionType.Button` | `<Keyboard>/escape` | `WasPressedThisFrame()` | Edge-triggered unlock request evaluated before lock requests (unlock precedence). |

### Lifecycle Ownership

1. **`Awake()`:** Validates `cameraTransform`, initializes `yawDegrees`/`pitchDegrees`, and creates all three `InputAction` instances **once**.
2. **`OnEnable()`:** Enables all three actions only if `isConfigurationValid == true`.
3. **`OnDisable()`:** Disables all three actions and calls `ReleaseCursorLock()`.
4. **`OnDestroy()`:** Calls `ReleaseCursorLock()`, calls `Dispose()` on all three actions, and clears references to `null` so native Input System memory is freed cleanly.

---

## 9. Cursor Locking and Focus Lifecycle

First-person mouse-look requires continuous relative mouse deltas even after the OS cursor would otherwise hit the edge of the screen. Unity's `Cursor.lockState = CursorLockMode.Locked` centers and captures the cursor, delivering unbounded relative `<Mouse>/delta` readings.

### State Machine Implemented in `MouseLook.cs`

```text
[Start Play Mode] ──> UNLOCKED & VISIBLE (CursorLockMode.None, Cursor.visible = true)
                            │
                            │  Fresh left-click (WasPressedThisFrame) while Application.isFocused
                            ▼
                     LOCK REQUESTED (Cursor.lockState = Locked, ignoreNextLookDelta = true)
                            │
                            │  Next frame where Application.isFocused && Cursor.lockState == Locked
                            ▼
                     LOCK TRANSITION FRAME (wasCursorLocked = true, ignoreNextLookDelta = false,
                            │               Cursor.visible = false; stale delta discarded)
                            ▼
                     ACTIVE MOUSE-LOOK (reads <Mouse>/delta once/frame -> yaw + clamped pitch)
                            │
                            │  ANY of:
                            │  • Escape pressed (unlock precedence over simultaneous click)
                            │  • External OS / Editor / Browser unlock detected
                            │  • OnApplicationFocus(false) (focus lost)
                            │  • OnDisable() / OnDestroy()
                            ▼
                     UNLOCKED & VISIBLE (orientation preserved; requires NEW click to re-lock)
```

### Key Safeguards

- **No Automatic Re-Locking:** Regaining focus (`OnApplicationFocus(true)`), releasing `Escape`, or holding down the left mouse button never re-locks the cursor.
- **No Stale Delta Spike:** Entering locked mode often generates a large synthetic pointer jump as the OS/Editor warps the cursor to the viewport center. Arming `ignoreNextLookDelta = true` and skipping the first observed locked frame eliminates sudden camera snaps.
- **No Unconditional Per-Frame Overwrite:** `Cursor.lockState` is only written on explicit lock requests or release transitions—never forced to `Locked` every frame—so intentional unlocking always works.
- **Orientation Continuity:** `ReleaseCursorLock()` does not reset `yawDegrees` or `pitchDegrees`, so clicking again resumes smoothly from the exact prior camera angle.

---

## 10. WebGL Pointer Lock Preparation and Limitations

### 10.1. Verified Unity `6000.6.3f1` WebGL API

Direct binary inspection of Unity `6000.6.3f1`'s installed WebGL managed assembly (`E:\Program Files\Unity Editors\6000.6.3f1\Editor\Data\PlaybackEngines\WebGLSupport\Variations\il2cpp\Managed\UnityEngine.WebGLModule.dll`) confirmed that `UnityEngine.WebGLInput.stickyCursorLock` (`get_stickyCursorLock` / `set_stickyCursorLock`) is present in `UnityEngine.WebGLModule.dll` and absent from desktop Editor `UnityEngine.CoreModule.dll`.

- **Default Behavior (`stickyCursorLock = true`):** When a browser exits Pointer Lock (typically on `Escape`), Unity's WebGL runtime keeps `Cursor.lockState` internally reported as `CursorLockMode.Locked` ("sticky"), causing a mismatch between Unity state and actual browser state.
- **Configured Behavior (`stickyCursorLock = false`):** Inside `ConfigureWebCursorLockPolicy()` guarded by `#if UNITY_WEBGL && !UNITY_EDITOR`, `MouseLook.cs` sets `WebGLInput.stickyCursorLock = false;` so that browser Pointer Lock exits immediately propagate to `Cursor.lockState == CursorLockMode.None`.

### 10.2. Request vs. Observed State & Browser Constraints

In desktop Unity Editor, `Cursor.lockState = CursorLockMode.Locked` takes effect synchronously. In web browsers (W3C Pointer Lock API), `Element.requestPointerLock()` has strict security and timing limitations:

1. **Transient User Activation Required:** Browsers only honor `requestPointerLock()` inside an explicit user gesture (such as a mouse click). Automatic locking at startup (`Start()`) or upon focus regain is rejected by browsers.
2. **Asynchronous Lock Grant / Possible Denial & Engine-State Caveat:** Pointer Lock may take one or more frames to become active or may be denied by user/browser policy. `MouseLook.cs` checks `isCursorObservedLocked = Application.isFocused && Cursor.lockState == CursorLockMode.Locked` before rotating, defers hiding `Cursor.visible` until `Locked` is observed, and avoids calling `ReleaseCursorLock()` while an async request is pending (`!wasCursorLocked && Cursor.visible`). **Important Caveat:** Unity-reported `Cursor.lockState == CursorLockMode.Locked` is an engine-side state report and is **not** independent proof that the browser has actually granted DOM Pointer Lock (`document.pointerLockElement === canvas`). Actual browser DOM Pointer Lock behavior must be empirically verified in Tasks 5.7–5.9.
3. **Browser-Owned `Escape` Exit:** Browsers reserve `Escape` to exit Pointer Lock for user safety and cannot be prevented from intercepting it. With `stickyCursorLock = false`, the next `Update()` observes `!isCursorObservedLocked` while `wasCursorLocked == true` and cleanly syncs `ReleaseCursorLock()`.
4. **Iframe Restrictions (Deferred to Tasks 5.7–5.9):** When Module 3 is later embedded inside the Web Portal's `<iframe>` (`#/module3`), Pointer Lock depends on iframe permissions: unsandboxed same-origin iframes generally allow Pointer Lock, whereas sandboxed iframes block it unless `allow-pointer-lock` is specified, and only one document/element may hold Pointer Lock at a time. Actual standalone WebGL and portal iframe Pointer Lock behavior will be verified empirically in **Tasks 5.7–5.9**.

---

## 11. Baseline Verification Results (Stage A — Agent-Verified)

Verified directly by the agent on disk and via Git CLI before authoring `MouseLook.cs`:

- **Git State:** Branch `feature/phase5-module3-webgame`, HEAD `25af21e` (`feat(module3): implement and verify WASD character movement`), clean working tree (`git status --short` empty prior to Task 5.4).
- **Engine & Packages:** `ProjectVersion.txt` = `6000.6.3f1 (45d8eee7de74)`; `manifest.json` = `com.unity.inputsystem` `1.20.0`, `com.unity.render-pipelines.universal` `17.6.0`; `ProjectSettings.asset:897` = `activeInputHandler: 1` (New Input System only).
- **Installed API Verification:**
  - `UnityEngine.CoreModule.dll`: `DefaultExecutionOrder = True`, `CursorLockMode = True`.
  - `UnityEngine.WebGLModule.dll` (`WebGLSupport/Variations/il2cpp/Managed`): `WebGLInput = True`, `stickyCursorLock` (`get_stickyCursorLock` / `set_stickyCursorLock`) = `True`.
  - `com.unity.inputsystem@7a4e1a2a8194` (`InputAction.cs`): confirmed `InputAction(name, type, binding, ...)`, `WasPressedThisFrame()`, `ReadValue<TValue>()`, `Dispose()`.
- **Serialized `Module3Scene.unity` Baseline:**
  - `Player` (`&1898920104` / `&1898920105`): root Pos `(0, 0.02, -1.5)`, Rot `(0, 0, 0)`, Scale `(1, 1, 1)`.
  - `143:CharacterController = 1` (`&1898920106`), `114:MonoBehaviour = 3` (including exactly 1 `PlayerMovement` `&1898920107` with `moveSpeed: 2` and GUID `d8fba4e118e418548bafd108f288a5a5`).
  - `Main Camera` (`&961739749` / `&961739753`): direct child of `Player`, local Pos `(0, 1.6, 0)`, local Rot `(0, 0, 0)`, Perspective FOV `60°`, `20:Camera = 1`.
  - `PlayerMovement.cs`: projects WASD onto `transform.right` and `transform.forward` (yaw-relative) with zero rotation mutations.

---

## 12. Actual `MouseLook.cs` Implementation Walkthrough (Stage B)

**Source File:** `unity-projects/module3-game/Assets/Scripts/MouseLook.cs` (`433` lines, namespace `Prethesis.Module3`).

### 12.1. Attributes, Settings, and State (Lines 25–65)
- **Lines 25–27:** `[DisallowMultipleComponent]` prevents duplicate attachment; `[DefaultExecutionOrder(-10)]` ensures `MouseLook.Update()` runs deterministically before `PlayerMovement.Update()` (order `0`) on every frame without editing `PlayerMovement.cs` or global execution settings.
- **Lines 31–48:** Hard pitch limit `AbsolutePitchLimitDegrees = 89f`, minimum sensitivity `0.01f`, serialized `cameraTransform`, and calibrated Inspector defaults `mouseSensitivity = 0.12f` *(updated from initial Stage B default `0.15f` following Stage C calibration)*, `minPitch = -80f`, `maxPitch = 80f`.
- **Lines 52–64:** Owned `lookAction`, `lockCursorAction`, `unlockCursorAction`; explicit scalar angles `yawDegrees`, `pitchDegrees`; lifecycle flags `isConfigurationValid`, `wasCursorLocked`, `ignoreNextLookDelta`.

### 12.2. Initialization, Validation & Lifecycle (Lines 77–172, 264–374)
- **`Awake()` (Lines 77–90):** Calls `ConfigureWebCursorLockPolicy()` (lines `270–275`), `SanitizeSettings()` (lines `281–295`), and `ValidateCameraReference()` (lines `304–334`, verifying non-null, not `transform` itself, and `IsChildOf(transform)`). If valid, runs `InitializeOrientationFromTransforms()` (lines `340–349`) and `InitializeInputActions()` (lines `357–374`).
- **`Start()` (Lines 97–100):** Calls `ReleaseCursorLock()` so Play Mode always begins unlocked and visible.
- **`OnEnable()` / `OnDisable()` / `OnDestroy()` (Lines 106–148):** Enable actions only when valid; disable/dispose actions and release cursor lock safely on disable or destroy.
- **`OnApplicationFocus(bool)` (Lines 157–163):** Releases cursor lock on focus loss (`!hasFocus`); never auto-relocks when focus returns.
- **`OnValidate()` (Lines 169–172):** Sanitizes sensitivity and ordered pitch limits in the Inspector.

### 12.3. Per-Frame Execution Flow (`Update()`, Lines 181–261 & Helpers Lines 383–431)
1. **Guard (Lines 183–186):** Exits cleanly with zero exceptions if `cameraTransform` was invalid or actions are uninitialized.
2. **Edge-Triggered Lock/Unlock Read (Lines 191–199):** Reads `unlockCursorAction.WasPressedThisFrame()` and `lockCursorAction.WasPressedThisFrame()`; gives `unlockPressed` strict precedence via immediate `ReleaseCursorLock(); return;`.
3. **Observed Lock State Check (Lines 204–225):** Computes `isCursorObservedLocked = Application.isFocused && Cursor.lockState == CursorLockMode.Locked`. If unlocked, syncs external unlocks (`if (wasCursorLocked || !Cursor.visible) ReleaseCursorLock()`) without cancelling pending WebGL requests, and calls `RequestCursorLock()` (lines `383–387`) only on a fresh focused left-click.
4. **Transition Delta Discard (Lines 231–237):** On the first observed locked frame (`!wasCursorLocked || ignoreNextLookDelta`), sets `wasCursorLocked = true`, `ignoreNextLookDelta = false`, `Cursor.visible = false`, and returns so transition spikes are ignored.
5. **Yaw/Pitch Update & Quaternion Assignment (Lines 244–260, 408–431):** Reads `<Mouse>/delta` once, exits early on zero delta (zero drift), updates `yawDegrees` (wrapped via `NormalizeSignedAngle`) and `pitchDegrees` (subtracted for non-inverted look and clamped to `[minPitch, maxPitch]`), and writes `transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f)` plus `cameraTransform.localRotation = Quaternion.Euler(pitchDegrees, 0f, 0f)`.

### 12.4. Agent-Executed Static Verification (Stage B Checkpoint & Sensitivity Calibration)
- Confirmed balanced syntax (`{`/`}` and `(`/`)`), zero legacy `UnityEngine.Input` usage, zero `Time.deltaTime` multiplication on mouse delta, zero `transform.position` or `cameraTransform.localPosition` writes, zero per-frame `Debug.Log` calls, and exact `#if UNITY_WEBGL && !UNITY_EDITOR` guard around `WebGLInput.stickyCursorLock = false;`.
- Following Stage C calibration, updated only line `42` (`mouseSensitivity = 0.12f`) without refactoring any accepted rotation, `InputAction`, cursor-lock, or focus-lifecycle logic.
- Confirmed zero modifications to `PlayerMovement.cs`, `InputSystem_Actions.inputactions`, furniture/room assets, other modules, Web Portal files, or deployment workflows.
- **Note:** The agent did not independently run Unity Editor; post-edit C# compilation and Play Mode smoke testing were confirmed by the student (Section 14.1), while actual WebGL browser/iframe Pointer Lock testing remains deferred to Tasks 5.7–5.9.

---

## 13. Manual Unity Editor Attachment Procedure (Completed in Stage C)

1. Return to **Unity Editor `6000.6.3f1`** with `unity-projects/module3-game` and `Assets/Scenes/Module3Scene.unity` open.
2. Wait for automatic C# compilation to finish (Unity generates `Assets/Scripts/MouseLook.cs.meta`).
3. Open **Console** (`Window → General → Console`) and verify **0 Errors** and **0 Warnings**.
4. In **Hierarchy**, select **`Player`** (the root object holding `CharacterController` and `PlayerMovement` — do **not** attach `MouseLook` to `Main Camera`).
5. In **Inspector**, click **Add Component**, search **`MouseLook`**, and add **`Mouse Look`**.
6. Drag **`Main Camera`** (child of `Player` in Hierarchy) into **`Mouse Look → References → Camera Transform`**.
7. Verify calibrated Inspector values on `Mouse Look`:
   - `Camera Transform`: `Main Camera (Transform)`
   - `Mouse Sensitivity`: `0.12` *(calibrated from initial Stage C test value `0.15`)*
   - `Min Pitch`: `-80`
   - `Max Pitch`: `80`
8. Save the scene (`Ctrl+S` / `File → Save`).
9. Clear **Console**, click **Play**, and execute the Stage C acceptance tests below.

---

## 14. Stage C — Runtime Verification, Calibration & Repository Audit (`2026-12-21`)

> **Verification Attribution Policy (`AGENTS.md` §4.4 & §6.5):** Student-observed Unity Editor Play Mode results are strictly separated from independent agent-verified repository and serialized YAML checks. Qualitative manual tests are **not** presented as instrumented quantitative speed, frame-rate invariance, or browser Pointer Lock measurements.

### 14.1. Student-Observed Unity Editor & Play Mode Results

*(Executed and observed manually by the student in Unity Editor `6000.6.3f1`; not independently executed by the AI agent.)*

- **Initial Attachment & Compilation (Baseline `0.15`):**
  - Attached `MouseLook.cs` to the `Player` root and assigned child `Main Camera` to `Camera Transform`.
  - Initial observed Inspector values: `Mouse Sensitivity = 0.15`, `Min Pitch = -80`, `Max Pitch = 80`, `Move Speed = 2`, `CharacterController` settings unchanged, Unity Console reported **0 errors** and **0 warnings**.
- **Observed Play Mode Inspector Snapshot:**
  - `Player` Position: `(1.397355, 0.02999987, 1.203565)` m.
  - `Player` Rotation: `(0, -47.1, 0)` deg (confirming yaw-only rotation on `Player` with `0°` X/Z tilt).
  - `Player` Scale: `(1, 1, 1)`.
  - Confirmed `CharacterController` configuration intact, exactly one visible `PlayerMovement` and one `MouseLook` component, and `Camera Transform` assigned to `Main Camera`.
- **Qualitative Manual Functional Verification Confirmed:**
  - Horizontal yaw and non-inverted vertical pitch worked as expected, with clean pitch clamping at both limits (`-80°` and `+80°`).
  - WASD locomotion followed the new facing yaw direction, while horizontal movement speed and ground height remained independent of camera pitch.
  - Explicit left-click locked the cursor; `Escape` unlocked the cursor and stopped rotation; clicking again resumed mouse-look while preserving existing orientation.
  - Focus loss and focus regain via `Alt+Tab` released capture safely without unintended automatic re-locking.
  - No observable stationary camera drift; Unity Console remained clean (`0` errors, `0` warnings).
- **Sensitivity Calibration (`0.15` → `0.12`):**
  - Student judged `0.15` slightly too fast for indoor room inspection, tested `0.12` (`-20%` reduction) manually in the Inspector, approved `0.12` as the final sensitivity, and saved `Module3Scene.unity`.
- **Final Post-Edit Compilation & Play Mode Smoke Test (`0.12f` Default Initializer):**
  - After updating `MouseLook.cs` line `42` to `mouseSensitivity = 0.12f`, the student confirmed clean recompilation in Unity Editor `6000.6.3f1` with **0 errors** and **0 warnings**.
  - Confirmed `Mouse Sensitivity` remained `0.12`, mouse-look operated properly, WASD movement followed the current facing direction, `Escape` unlocked the cursor and clicking again resumed mouse-look, and exiting Play Mode produced **0 errors** and **0 warnings**.

### 14.2. Agent-Verified Post-Attachment Repository & Serialized Scene Audit

*(Verified directly by the AI agent against files on disk, `.meta` GUIDs, `Module3Scene.unity` YAML, and Git diff/status.)*

- **Script & Unity Metadata Integrity:**
  - Confirmed `unity-projects/module3-game/Assets/Scripts/MouseLook.cs` exists and was updated only at line `42` (`mouseSensitivity = 0.12f`) with zero behavioral refactoring.
  - Confirmed Unity generated `unity-projects/module3-game/Assets/Scripts/MouseLook.cs.meta` (`fileFormatVersion: 2`, `guid: 387ecbbbc28eb8548bd234795d7daa17`).
  - Confirmed full `Assets/` metadata pairing: **`77/77`** non-`.meta` items paired (**`0` missing `.meta`**).
- **Serialized `Module3Scene.unity` Attachment Audit (`1,983` lines; exact diff of `+17` lines vs. commit `25af21e`):**
  - `Player` (`GameObject &1898920104`, lines `1585–1603`) lists exactly 4 components: `Transform` (`&1898920105`), `CharacterController` (`&1898920106`), `PlayerMovement` (`&1898920107`), and `MouseLook` (`&1898920108`, added at line `1596`).
  - `MonoBehaviour &1898920108` (lines `1658–1673`):
    - `m_GameObject: {fileID: 1898920104}` (`Player`)
    - `m_Enabled: 1`
    - `m_Script: {fileID: 11500000, guid: 387ecbbbc28eb8548bd234795d7daa17, type: 3}` (exact match to `MouseLook.cs.meta`)
    - `m_EditorClassIdentifier: Assembly-CSharp::Prethesis.Module3.MouseLook`
    - `cameraTransform: {fileID: 961739753}` (exact match to child `Main Camera` `Transform &961739753`)
    - `mouseSensitivity: 0.12`
    - `minPitch: -80`
    - `maxPitch: 80`
  - Whole-scene class counts confirm exactly **1** `MouseLook` (`114:MonoBehaviour = 4`: `UniversalAdditionalCameraData`, `UniversalAdditionalLightData`, `PlayerMovement`, `MouseLook`), `143:CharacterController = 1`, `20:Camera = 1`, `81:AudioListener = 1`, `65:BoxCollider = 6`, `0` `Rigidbody`, and `0` `CapsuleCollider`.
- **Preservation & Scope Isolation:**
  - Saved `Player` spawn Transform (`&1898920105`, lines `1604–1619`) remains `Position = (0, 0.02, -1.5)`, `Rotation = (0, 0, 0)`, `Scale = (1, 1, 1)`.
  - `Main Camera` (`&961739749`–`&961739753`), `CharacterController` (`&1898920106`), and `PlayerMovement` (`&1898920107`, `moveSpeed: 2`) retain 100% of their accepted configuration.
  - `PlayerMovement.cs` (`git diff` empty), Task 5.2 room geometry/lighting/materials/furniture, `InputSystem_Actions.inputactions`, other modules, Web Portal files, and `.github/workflows/deploy-pages.yml` remain completely unchanged.

### 14.3. Task 5.4 Final Acceptance Checklist

| ID | Acceptance Criterion | Status | Verification Attribution |
|---|---|---|---|
| **TC-5.4-01** | Clean initial C# compilation (`0` errors, `0` warnings) & `MouseLook.cs.meta` generated | **PASS** | Student-observed Unity Console; Agent-verified `MouseLook.cs.meta` (`guid: 387ecbbbc28eb8548bd234795d7daa17`). |
| **TC-5.4-02** | Exactly one `MouseLook` on `Player` root with matching GUID & child `Main Camera` reference | **PASS** | Student-observed Inspector; Agent-verified `Module3Scene.unity` lines `1596`, `1658–1673` (`cameraTransform: {fileID: 961739753}`). |
| **TC-5.4-03** | Final calibrated sensitivity `0.12` (`-20%` from `0.15`) and pitch limits `-80`/`80` saved in scene & script default | **PASS** | Student-approved calibration; Agent-verified `Module3Scene.unity` (`mouseSensitivity: 0.12`) & `MouseLook.cs` line `42` (`0.12f`). |
| **TC-5.4-04** | Cursor starts visible/unlocked; explicit left-click locks cursor cleanly | **PASS** | Student-observed qualitative Play Mode test. |
| **TC-5.4-05** | Horizontal yaw & non-inverted vertical pitch with clamping at both `-80°` and `+80°` | **PASS** | Student-observed qualitative Play Mode test & Inspector snapshot (`Player Rot = (0, -47.1, 0)`). |
| **TC-5.4-06** | Zero unwanted roll; `Main Camera` local Position `(0, 1.6, 0)` & `Player` spawn `(0, 0.02, -1.5)` preserved | **PASS** | Student-observed Play Mode; Agent-verified saved scene YAML & `Quaternion.Euler` assignments. |
| **TC-5.4-07** | WASD follows new Player yaw and remains independent of camera pitch | **PASS** | Student-observed qualitative Play Mode test (`Player Pos = (1.397355, 0.02999987, 1.203565)`). |
| **TC-5.4-08** | `Escape` unlocks cursor; re-click resumes preserving orientation; `Alt+Tab` releases without auto-relock | **PASS** | Student-observed qualitative Play Mode test. |
| **TC-5.4-09** | Zero observable stationary drift; clean Console (`0` errors, `0` warnings); strict repository isolation | **PASS** | Student-observed Console; Agent-verified `git status` & `77/77` `.meta` pairing. |
| **TC-5.4-10** | **Final Post-Edit Compilation & Smoke-Test Gate** (after changing `MouseLook.cs` default to `0.12f`) | **PASS** | Student-observed Unity Editor recompile & Play Mode smoke test (`0` errors/warnings, `0.12` sensitivity, look/WASD, lock/unlock, clean exit). |

**Final Task 5.4 Status:** **COMPLETED (10/10 criteria satisfied; marked `[x]` in `TASKS.md`).**

### 14.4. Optional Safe Hands-on Experiments (Student Exploration)

*(Perform temporarily in Play Mode without saving permanent scene edits.)*

1. **Sensitivity Feel Comparison:** In Play Mode, press `Escape`, adjust `MouseLook → Mouse Sensitivity` to `0.05` (slow precision) and `0.25` (fast turn), click Game View to re-lock, and compare rotation responsiveness against the calibrated `0.12` baseline.
2. **Invalid Camera Reference Guard Test:** Temporarily clear `Camera Transform` (None) on a non-saved test run and enter Play Mode to observe that `MouseLook` logs one clear error, refuses to capture the cursor, and produces zero recurring per-frame `NullReferenceException`s. Restore `Main Camera` immediately afterward.

---

## 15. Known Limitations and Readiness Assessment for Task 5.5

### 15.1. Known Limitations

1. **Pending WebGL Browser & Iframe Pointer Lock Verification (Tasks 5.7–5.9):** All Task 5.4 runtime verification was conducted in desktop Unity Editor Play Mode (`6000.6.3f1`). While `WebGLInput.stickyCursorLock = false` and asynchronous lock-state handling are implemented, actual browser DOM Pointer Lock (`document.pointerLockElement`), `Escape` timing, and Web Portal `<iframe>` behavior remain unverified until Tasks 5.7–5.9. Unity's `Cursor.lockState` alone is not independent proof of browser Pointer Lock grant.
2. **Qualitative Manual Verification Only:** Stage C testing confirms qualitative functional behavior in Unity Editor Play Mode; it does not include instrumented frame-rate invariance measurements, quantitative turn-angle telemetry, or cross-device mouse DPI / OS scaling calibration.
3. **WASD Remains Active While Cursor Is Unlocked:** By scope rule, `PlayerMovement.cs` was not modified in Task 5.4, so WASD continues to move the Player even while the cursor is unlocked.
4. **No Furniture Colliders or Raycast Interaction Yet:** Furniture `BoxCollider` boundaries belong to **Task 5.5**, and crosshair UI + `Physics.Raycast()` object selection/movement/rotation/placement belong to **Task 5.6**.

### 15.2. Readiness Assessment for Task 5.5 (Configure `BoxCollider` Boundaries)

**Assessment: READY.**
- Complete first-person navigation (WASD locomotion + calibrated `0.12` yaw/pitch mouse-look + click-to-lock / Escape-to-unlock) is verified and accepted in `Module3Scene.unity` with zero Console errors or warnings.
- `Player` has a verified `CharacterController` (`Radius = 0.3 m`, `Height = 1.8 m`, `Step Offset = 0.2 m`, `Skin Width = 0.03 m`) colliding cleanly against all six architectural room `BoxCollider`s.
- All 11 furniture instances under `FurnitureRoot` remain cleanly separated from room architecture with zero premature colliders, ready for deliberate `BoxCollider` proxy authoring and full movement-boundary acceptance testing in **Task 5.5**.

---

## 16. Knowledge Check

### Conceptual Questions

1. Why does `MouseLook.cs` rotate `Player` around world `Y` (yaw) and `Main Camera` around local `X` (pitch), instead of applying both yaw and pitch directly to `Main Camera`?
2. Why should `<Mouse>/delta` **not** be multiplied by `Time.deltaTime`, whereas WASD movement in `PlayerMovement.cs` **must** be multiplied by `Time.deltaTime`?
3. In Unity's left-handed Y-up coordinate system, why does moving the mouse **up** (`delta.y > 0`) **subtract** from `pitchDegrees` (`pitchDegrees -= mouseDelta.y * mouseSensitivity`) for non-inverted controls?
4. Why does `MouseLook.cs` use `[DefaultExecutionOrder(-10)]` instead of leaving execution order unspecified?
5. Why does `MouseLook.cs` set `WebGLInput.stickyCursorLock = false` inside `#if UNITY_WEBGL && !UNITY_EDITOR`, and why does it separate `RequestCursorLock()` from observing `Cursor.lockState == CursorLockMode.Locked`?

### Separate Answer Key

1. Rotating `Player` around `Y` keeps the `CharacterController` upright and rotates `Player.transform.forward`/`right` so `PlayerMovement` steers WASD in the direction the user faces. Tilting only `Main Camera` around local `X` keeps walking purely horizontal and prevents looking up/down from tilting the capsule or changing horizontal speed.
2. WASD movement defines a **velocity** (meters per second) that must be integrated over `Time.deltaTime` to compute per-frame displacement. `<Mouse>/delta` is **already an integrated per-frame displacement** reported by the OS/Input System; multiplying it by `Time.deltaTime` would make look sensitivity shrink at higher FPS and grow at lower FPS.
3. By the left-hand thumb rule around local `+X` (pointing right), positive X rotation pitches the camera nose **downward**, while negative X rotation pitches the camera nose **upward**. Subtracting positive `delta.y` produces a negative X angle so moving the mouse up looks upward.
4. `PlayerMovement` runs at default execution order `0`. Setting `[DefaultExecutionOrder(-10)]` on `MouseLook` guarantees `Player`'s yaw is updated before `PlayerMovement.Update()` reads `transform.forward`/`transform.right` on the same frame—eliminating 1-frame yaw lag without modifying `PlayerMovement.cs` or global project settings.
5. `WebGLInput` only exists in `UnityEngine.WebGLModule` (Web player builds), so the `#if` guard avoids desktop Editor compile errors; disabling sticky cursor lock ensures that when a browser exits Pointer Lock on `Escape`, Unity immediately reflects `CursorLockMode.None`. Separating lock requests from observed `Cursor.lockState == CursorLockMode.Locked` handles browsers' asynchronous Pointer Lock approval/rejection without rotating on ungranted requests or hiding the cursor if a request is denied.

### Concepts to Study Before Task 5.5 (Configure `BoxCollider` Boundaries)

- Difference between static visual meshes (`MeshRenderer`) and simplified physics collision proxies (`BoxCollider`) on furniture prefabs vs. scene instances.
- How `CharacterController` capsule radius (`0.3 m`) and `Step Offset` (`0.2 m`) interact with narrow corridors, desk overhangs, and chair bases.
- Unity Physics Layers and Layer Collision Matrix for separating architectural walls, movable furniture, and future raycast targets (Task 5.6).

---

## 17. Official References

- **Unity `6000.6` Official Documentation:**
  - *`Cursor.lockState` & `CursorLockMode`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Cursor-lockState.html
  - *`WebGLInput.stickyCursorLock`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/WebGLInput-stickyCursorLock.html
  - *`Quaternion.Euler`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Quaternion.Euler.html
  - *`DefaultExecutionOrderAttribute`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/DefaultExecutionOrder.html
  - *`MonoBehaviour.OnApplicationFocus`:* https://docs.unity3d.com/6000.6/Documentation/ScriptReference/MonoBehaviour.OnApplicationFocus.html
  - *Input System Package (`1.20`) — Mouse Support (`<Mouse>/delta`) & `InputAction`:* https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Mouse.html
- **Web Standards / Browser Documentation:**
  - *MDN Web Docs — Pointer Lock API (`Element.requestPointerLock`, `Escape`, iframe sandbox):* https://developer.mozilla.org/en-US/docs/Web/API/Pointer_Lock_API
  - *W3C Pointer Lock 2.0 Specification:* https://www.w3.org/TR/pointerlock-2/
- **Project Internal References:**
  - [docs/specs/module3-spec.md](../../specs/module3-spec.md)
  - [docs/research/module3/task5.3-wasd-character-movement.md](./task5.3-wasd-character-movement.md)
  - [MouseLook.cs](../../../unity-projects/module3-game/Assets/Scripts/MouseLook.cs)
  - [PlayerMovement.cs](../../../unity-projects/module3-game/Assets/Scripts/PlayerMovement.cs)
