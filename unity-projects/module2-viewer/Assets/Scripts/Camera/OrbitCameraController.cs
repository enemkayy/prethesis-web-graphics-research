using UnityEngine;
using UnityEngine.InputSystem;

namespace Prethesis.Module2.CameraControls
{
    /// <summary>
    /// Orbits a perspective Camera around a fixed world-space target Transform using
    /// spherical coordinates (radius, yaw, pitch) driven by left-mouse-button drag input.
    ///
    /// Scope (Phase 4 - Task 4.3 / FR-M2-02):
    /// - Continuous 360-degree horizontal orbit (yaw).
    /// - Bounded vertical orbit (pitch) with pole protection and floor-plane clearance.
    /// - Fixed orbit radius derived from the initial scene pose (zoom is deferred to Task 4.4).
    /// - Frame-rate-aware exponential smoothing on spherical angles.
    /// - Uses Unity's New Input System (<see cref="Mouse.current"/>); does not lock the cursor.
    /// </summary>
    [DisallowMultipleComponent]
    public class OrbitCameraController : MonoBehaviour
    {
        // Hard safety limit strictly below 90 degrees so the camera look direction never
        // becomes collinear with world up (Vector3.up), which would make Quaternion.LookRotation
        // degenerate (gimbal / pole flip singularity).
        private const float AbsoluteMaxPitchLimitDegrees = 85f;

        // Minimum allowed initial camera-to-target distance to avoid division by zero
        // during Cartesian-to-spherical conversion and zero-length LookRotation vectors.
        private const float MinValidRadius = 0.001f;

        [Header("Target")]
        [Tooltip("World-space pivot Transform that the camera orbits around (assign CameraTarget).")]
        [SerializeField] private Transform target;

        [Header("Orbit Input")]
        [Tooltip("Horizontal and vertical rotation speed in degrees per pixel of mouse drag.")]
        [SerializeField, Min(0.01f)] private float orbitSensitivity = 0.2f;

        [Header("Vertical Pitch Limits")]
        [Tooltip("Configured lower pitch limit in degrees (negative = below target horizon).")]
        [SerializeField, Range(-85f, 0f)] private float minPitchDegrees = -80f;

        [Tooltip("Configured upper pitch limit in degrees (positive = above target horizon).")]
        [SerializeField, Range(0f, 85f)] private float maxPitchDegrees = 80f;

        [Header("Floor Constraint")]
        [Tooltip("Derive a dynamic lower pitch bound so the camera stays above floorY + cameraFloorClearance.")]
        [SerializeField] private bool enforceFloorConstraint = true;

        [Tooltip("World-space Y height of the virtual floor plane (ProductRoot bottom rests at Y = 0).")]
        [SerializeField] private float floorY = 0f;

        [Tooltip("Minimum vertical clearance (meters) kept between the camera position and floorY.")]
        [SerializeField, Min(0f)] private float cameraFloorClearance = 0.05f;

        [Header("Smoothing")]
        [Tooltip("Enable frame-rate-aware exponential damping on yaw and pitch angles.")]
        [SerializeField] private bool enableSmoothing = true;

        [Tooltip("Exponential smoothing responsiveness in inverse seconds (higher = snappier).")]
        [SerializeField, Min(0.01f)] private float smoothingSpeed = 12f;

        // Fixed orbit distance (meters) captured once from the initial scene camera pose.
        // Kept as a dedicated field so Task 4.4 (bounded mouse-wheel zoom) can modulate it
        // cleanly without duplicating any spherical-coordinate orbit math.
        private float orbitRadius;

        // Desired (input-driven) and applied (smoothed) spherical angles in degrees.
        // Convention:
        // - yaw = 0 deg lies along world +Z; positive yaw rotates from +Z toward +X (right-hand around +Y in Unity's left-handed world).
        // - pitch = 0 deg lies on the horizontal plane through target.position; positive pitch moves the camera above the target.
        private float targetYawDegrees;
        private float currentYawDegrees;
        private float targetPitchDegrees;
        private float currentPitchDegrees;

        // Input and lifecycle state flags.
        private bool isInitialized;
        private bool isDragging;
        private bool ignoreNextDragDelta;

        // Guard flags so configuration errors are logged once instead of spamming every frame.
        private bool hasLoggedMissingTargetError;
        private bool hasLoggedInvalidRadiusError;

        /// <summary>
        /// Validates Inspector values whenever they are edited in the Unity Editor so
        /// pitch bounds stay strictly away from the ±90-degree poles and remain ordered.
        /// </summary>
        private void OnValidate()
        {
            orbitSensitivity = Mathf.Max(0.01f, orbitSensitivity);
            smoothingSpeed = Mathf.Max(0.01f, smoothingSpeed);
            cameraFloorClearance = Mathf.Max(0f, cameraFloorClearance);

            minPitchDegrees = Mathf.Clamp(minPitchDegrees, -AbsoluteMaxPitchLimitDegrees, AbsoluteMaxPitchLimitDegrees);
            maxPitchDegrees = Mathf.Clamp(maxPitchDegrees, -AbsoluteMaxPitchLimitDegrees, AbsoluteMaxPitchLimitDegrees);

            if (minPitchDegrees > maxPitchDegrees)
            {
                minPitchDegrees = maxPitchDegrees;
            }
        }

        /// <summary>
        /// Unity lifecycle entry point called once before the first Update frame.
        /// Derives initial spherical coordinates from the existing Main Camera and CameraTarget
        /// placement so entering Play Mode preserves the accepted Task 4.2 framing without jumping.
        /// </summary>
        private void Start()
        {
            InitializeFromCurrentPose();
        }

        /// <summary>
        /// Unity per-frame input stage.
        /// Reads left-mouse-button drag deltas from the New Input System and updates
        /// desired spherical angles (targetYawDegrees, targetPitchDegrees).
        /// Camera transform updates are deferred to LateUpdate so target motion (if any)
        /// finishes first.
        /// </summary>
        private void Update()
        {
            if (!isInitialized || target == null)
            {
                return;
            }

            // Do not read pointer input while the Unity window/tab does not have OS focus.
            if (!Application.isFocused)
            {
                CancelActiveDrag(snapTargetsToCurrent: false);
                return;
            }

            // Mouse.current can be null on touch-only devices or before a pointer device is registered.
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                CancelActiveDrag(snapTargetsToCurrent: false);
                return;
            }

            // Begin a fresh drag only on an explicit left-button press inside the focused viewport.
            // Ignore the delta on the press frame itself so cursor motion immediately preceding
            // the click cannot cause an unexpected initial jump.
            if (mouse.leftButton.wasPressedThisFrame)
            {
                isDragging = true;
                ignoreNextDragDelta = true;
                return;
            }

            // End dragging immediately when the button is released or no longer held.
            // Existing smoothing (if enabled) will still settle toward the last requested angle
            // in LateUpdate, while no further input is accumulated.
            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
            {
                isDragging = false;
                ignoreNextDragDelta = false;
                return;
            }

            if (!isDragging)
            {
                return;
            }

            // Skip one frame after button-down if any stale transition delta was queued.
            if (ignoreNextDragDelta)
            {
                ignoreNextDragDelta = false;
                return;
            }

            // Mouse.current.delta is already a per-frame pixel displacement (not a per-second velocity).
            // Multiplying displacement by Time.deltaTime would make rotation speed depend on frame rate;
            // instead, we scale directly by degrees-per-pixel sensitivity.
            Vector2 mouseDelta = mouse.delta.ReadValue();
            if (mouseDelta.sqrMagnitude <= 0f)
            {
                return;
            }

            // Horizontal drag right (+delta.x) increases yaw, orbiting the camera counter-clockwise
            // around +Y so the inspected PC case appears to turn smoothly with the cursor.
            targetYawDegrees = WrapAngleDegrees(targetYawDegrees + mouseDelta.x * orbitSensitivity);

            // Vertical drag down (-delta.y) increases pitch (moving the camera higher to inspect
            // the top panel); dragging up (+delta.y) lowers the camera toward the floor bound.
            float effectiveMinPitch = GetEffectiveMinPitchDegrees(orbitRadius);
            float effectiveMaxPitch = GetEffectiveMaxPitchDegrees(effectiveMinPitch);
            targetPitchDegrees = Mathf.Clamp(
                targetPitchDegrees - mouseDelta.y * orbitSensitivity,
                effectiveMinPitch,
                effectiveMaxPitch);
        }

        /// <summary>
        /// Unity per-frame post-Update stage.
        /// Smoothly interpolates spherical angles (yaw/pitch) and reconstructs the camera's
        /// world-space position and target-facing rotation from the fixed orbitRadius.
        /// Interpolating angles rather than Cartesian positions guarantees constant orbit radius.
        /// </summary>
        private void LateUpdate()
        {
            if (!isInitialized || target == null)
            {
                return;
            }

            float effectiveMinPitch = GetEffectiveMinPitchDegrees(orbitRadius);
            float effectiveMaxPitch = GetEffectiveMaxPitchDegrees(effectiveMinPitch);

            // Re-clamp targetPitchDegrees each frame so runtime Inspector tweaks take effect safely.
            targetPitchDegrees = Mathf.Clamp(targetPitchDegrees, effectiveMinPitch, effectiveMaxPitch);

            if (enableSmoothing)
            {
                // Frame-rate-independent exponential damping factor:
                // alpha = 1 - exp(-k * dt) approaches 0 as dt -> 0 and 1 as dt -> infinity,
                // giving consistent convergence speed across 30, 60, and 144 Hz displays.
                float alpha = 1f - Mathf.Exp(-smoothingSpeed * Time.deltaTime);

                // Mathf.LerpAngle takes the shortest path across the -180 / +180 degree wrap seam.
                currentYawDegrees = WrapAngleDegrees(Mathf.LerpAngle(currentYawDegrees, targetYawDegrees, alpha));
                currentPitchDegrees = Mathf.Clamp(
                    Mathf.Lerp(currentPitchDegrees, targetPitchDegrees, alpha),
                    effectiveMinPitch,
                    effectiveMaxPitch);
            }
            else
            {
                currentYawDegrees = WrapAngleDegrees(targetYawDegrees);
                currentPitchDegrees = targetPitchDegrees;
            }

            ApplyCameraTransform(currentYawDegrees, currentPitchDegrees, orbitRadius);
        }

        /// <summary>
        /// Resets active drag state whenever the application loses or regains OS/browser focus.
        /// Snapping desired angles to current angles on focus loss prevents residual smoothing
        /// or stale pointer deltas from moving the camera unexpectedly when the user returns.
        /// </summary>
        /// <param name="hasFocus">True when the application regains focus; false when focus is lost.</param>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                CancelActiveDrag(snapTargetsToCurrent: true);
            }
            else
            {
                // Require a fresh left-button press after focus is regained.
                CancelActiveDrag(snapTargetsToCurrent: false);
            }
        }

        /// <summary>
        /// Clears drag state if the component is disabled at runtime.
        /// </summary>
        private void OnDisable()
        {
            CancelActiveDrag(snapTargetsToCurrent: true);
        }

        /// <summary>
        /// Converts the camera's initial world-space offset from <see cref="target"/> into
        /// spherical coordinates (orbitRadius, yaw, pitch) and synchronizes runtime state.
        /// Side effects: sets isInitialized, orbitRadius, yaw/pitch angles, and updates Transform.
        /// </summary>
        private void InitializeFromCurrentPose()
        {
            if (target == null)
            {
                if (!hasLoggedMissingTargetError)
                {
                    Debug.LogError(
                        "[OrbitCameraController] Missing 'Target' reference on Main Camera. " +
                        "Assign CameraTarget in the Inspector to enable orbit controls.",
                        this);
                    hasLoggedMissingTargetError = true;
                }

                isInitialized = false;
                return;
            }

            // World-space vector pointing from CameraTarget to Main Camera.
            Vector3 initialOffset = transform.position - target.position;
            float initialRadius = initialOffset.magnitude;

            if (initialRadius < MinValidRadius)
            {
                if (!hasLoggedInvalidRadiusError)
                {
                    Debug.LogError(
                        $"[OrbitCameraController] Initial camera-to-target distance ({initialRadius:F6}m) " +
                        $"is smaller than the safe minimum ({MinValidRadius:F3}m). Move Main Camera away from CameraTarget.",
                        this);
                    hasLoggedInvalidRadiusError = true;
                }

                isInitialized = false;
                return;
            }

            orbitRadius = initialRadius;

            // Inverse spherical-coordinate conversion:
            //   yaw   = atan2(offset.x, offset.z)          (0 deg along +Z, radians -> degrees)
            //   pitch = asin(clamp(offset.y / r, -1, 1))   (0 deg on horizontal plane, radians -> degrees)
            // Clamping offset.y / r to [-1, 1] guards against floating-point rounding producing NaN.
            float yawRadians = Mathf.Atan2(initialOffset.x, initialOffset.z);
            float normalizedHeight = Mathf.Clamp(initialOffset.y / orbitRadius, -1f, 1f);
            float pitchRadians = Mathf.Asin(normalizedHeight);

            float initialYawDegrees = WrapAngleDegrees(yawRadians * Mathf.Rad2Deg);
            float initialPitchDegrees = pitchRadians * Mathf.Rad2Deg;

            float effectiveMinPitch = GetEffectiveMinPitchDegrees(orbitRadius);
            float effectiveMaxPitch = GetEffectiveMaxPitchDegrees(effectiveMinPitch);
            float clampedPitchDegrees = Mathf.Clamp(initialPitchDegrees, effectiveMinPitch, effectiveMaxPitch);

            if (!Mathf.Approximately(clampedPitchDegrees, initialPitchDegrees))
            {
                Debug.LogWarning(
                    $"[OrbitCameraController] Initial pitch ({initialPitchDegrees:F2} deg) was outside " +
                    $"effective bounds [{effectiveMinPitch:F2}, {effectiveMaxPitch:F2}] deg and was clamped.",
                    this);
            }

            currentYawDegrees = initialYawDegrees;
            targetYawDegrees = initialYawDegrees;
            currentPitchDegrees = clampedPitchDegrees;
            targetPitchDegrees = clampedPitchDegrees;

            isInitialized = true;
            ApplyCameraTransform(currentYawDegrees, currentPitchDegrees, orbitRadius);
        }

        /// <summary>
        /// Converts spherical coordinates (yaw, pitch, radius) back into a world-space camera
        /// position and orients the camera toward <see cref="target"/> with zero roll.
        ///
        /// Spherical-to-Cartesian equations (Unity left-handed Y-up world space):
        ///   x = radius * cos(pitch) * sin(yaw)
        ///   y = radius * sin(pitch)
        ///   z = radius * cos(pitch) * cos(yaw)
        /// </summary>
        /// <param name="yawDegrees">Horizontal orbit angle in degrees (0 along +Z).</param>
        /// <param name="pitchDegrees">Vertical elevation angle in degrees (clamped away from ±90).</param>
        /// <param name="radius">Constant distance from target.position in world units (meters).</param>
        private void ApplyCameraTransform(float yawDegrees, float pitchDegrees, float radius)
        {
            float yawRadians = yawDegrees * Mathf.Deg2Rad;
            float pitchRadians = pitchDegrees * Mathf.Deg2Rad;

            float cosPitch = Mathf.Cos(pitchRadians);
            Vector3 offset = new Vector3(
                radius * cosPitch * Mathf.Sin(yawRadians),
                radius * Mathf.Sin(pitchRadians),
                radius * cosPitch * Mathf.Cos(yawRadians));

            Vector3 targetPosition = target.position;
            Vector3 cameraPosition = targetPosition + offset;

            // Orient the camera's local +Z forward axis toward CameraTarget using world +Y as up.
            // Because pitch is bounded strictly inside [-85, +85] degrees, lookDirection is never
            // parallel to Vector3.up, preventing pole flipping and unintended roll.
            Vector3 lookDirection = targetPosition - cameraPosition;
            Quaternion cameraRotation = Quaternion.LookRotation(lookDirection, Vector3.up);

            transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        }

        /// <summary>
        /// Computes the effective lower pitch limit in degrees by combining the Inspector-configured
        /// <see cref="minPitchDegrees"/> with the geometric floor-clearance constraint:
        ///   camera.y = target.y + radius * sin(pitch) >= floorY + cameraFloorClearance
        ///   => sin(pitch) >= (floorY + cameraFloorClearance - target.y) / radius
        /// </summary>
        /// <param name="radius">Current orbit radius in world units (meters).</param>
        /// <returns>Effective minimum pitch angle in degrees.</returns>
        private float GetEffectiveMinPitchDegrees(float radius)
        {
            float configuredMin = Mathf.Clamp(minPitchDegrees, -AbsoluteMaxPitchLimitDegrees, AbsoluteMaxPitchLimitDegrees);

            if (!enforceFloorConstraint || target == null || radius < MinValidRadius)
            {
                return configuredMin;
            }

            float minCameraY = floorY + cameraFloorClearance;
            float requiredSinPitch = Mathf.Clamp((minCameraY - target.position.y) / radius, -1f, 1f);
            float floorMinPitchDegrees = Mathf.Asin(requiredSinPitch) * Mathf.Rad2Deg;

            // Choose the stricter (higher) of the angular limit and the floor-clearance limit,
            // while keeping the result inside the pole-safe range.
            return Mathf.Clamp(
                Mathf.Max(configuredMin, floorMinPitchDegrees),
                -AbsoluteMaxPitchLimitDegrees,
                AbsoluteMaxPitchLimitDegrees);
        }

        /// <summary>
        /// Computes the effective upper pitch limit in degrees, guaranteeing it is never
        /// smaller than <paramref name="effectiveMinPitch"/>.
        /// </summary>
        /// <param name="effectiveMinPitch">Effective minimum pitch angle in degrees.</param>
        /// <returns>Effective maximum pitch angle in degrees.</returns>
        private float GetEffectiveMaxPitchDegrees(float effectiveMinPitch)
        {
            float configuredMax = Mathf.Clamp(maxPitchDegrees, -AbsoluteMaxPitchLimitDegrees, AbsoluteMaxPitchLimitDegrees);
            return Mathf.Max(effectiveMinPitch, configuredMax);
        }

        /// <summary>
        /// Wraps an angle in degrees into the canonical range [-180, 180) so continuous
        /// 360-degree orbiting never accumulates large floating-point angles.
        /// </summary>
        /// <param name="angleDegrees">Unwrapped angle in degrees.</param>
        /// <returns>Equivalent angle in [-180, 180) degrees.</returns>
        private static float WrapAngleDegrees(float angleDegrees)
        {
            return Mathf.Repeat(angleDegrees + 180f, 360f) - 180f;
        }

        /// <summary>
        /// Stops any in-progress mouse drag and optionally snaps target angles to current angles
        /// so smoothing does not continue after focus loss or component disable.
        /// </summary>
        /// <param name="snapTargetsToCurrent">When true, halts pending smoothing immediately.</param>
        private void CancelActiveDrag(bool snapTargetsToCurrent)
        {
            isDragging = false;
            ignoreNextDragDelta = false;

            if (snapTargetsToCurrent && isInitialized)
            {
                targetYawDegrees = currentYawDegrees;
                targetPitchDegrees = currentPitchDegrees;
            }
        }
    }
}
