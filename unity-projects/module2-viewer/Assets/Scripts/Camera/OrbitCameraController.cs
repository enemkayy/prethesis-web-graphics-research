using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Prethesis.Module2.CameraControls
{
    /// <summary>
    /// Orbits and zooms a perspective Camera around a fixed world-space target Transform using
    /// spherical coordinates (radius, yaw, pitch) driven by Unity's New Input System.
    ///
    /// Scope:
    /// - Task 4.3 (FR-M2-02): Continuous 360-degree horizontal orbit (yaw), bounded vertical
    ///   orbit (pitch) with pole protection and dynamic floor-plane clearance, and exponential smoothing.
    /// - Task 4.4 (FR-M2-03): Bounded camera-distance (dolly) zoom using mouse-wheel scroll input,
    ///   conservative product bounding-sphere minimum distance protection, multiplicative zoom scaling,
    ///   and smooth radius damping coupled with the dynamic floor constraint.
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

        // Typical Windows raw scroll delta per wheel notch when InputSettings.ScrollDeltaBehavior
        // is set to KeepPlatformSpecificInputRange instead of UniformAcrossAllPlatforms.
        private const float WindowsRawScrollDeltaPerNotch = 120f;

        // Per-frame safety clamp on normalized scroll notches to guard against OS/driver spikes.
        private const float MaxNormalizedScrollNotchesPerFrame = 5f;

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

        [Tooltip("Minimum vertical clearance (Unity world units) kept between the camera position and floorY.")]
        [SerializeField, Min(0f)] private float cameraFloorClearance = 0.05f;

        [Header("Smoothing")]
        [Tooltip("Enable time-based exponential damping on orbit angles and zoom distance.")]
        [SerializeField] private bool enableSmoothing = true;

        [Tooltip("Exponential smoothing responsiveness for orbit angles in inverse seconds.")]
        [SerializeField, Min(0.01f)] private float smoothingSpeed = 12f;

        [Header("Zoom (FR-M2-03)")]
        [Tooltip("Root Transform containing the active product renderers (assign ProductRoot) used to compute a conservative bounding sphere.")]
        [SerializeField] private Transform productRoot;

        [Tooltip("Enable bounded mouse-wheel camera-distance zoom.")]
        [SerializeField] private bool enableZoom = true;

        [Tooltip("Multiplicative zoom strength per normalized scroll notch (targetRadius *= exp(-scroll * zoomSensitivity)).")]
        [SerializeField, Min(0.01f)] private float zoomSensitivity = 0.12f;

        [Tooltip("Configured minimum camera-to-target distance in Unity world units.")]
        [SerializeField, Min(0.05f)] private float minRadius = 0.45f;

        [Tooltip("Configured maximum camera-to-target distance in Unity world units.")]
        [SerializeField, Min(0.1f)] private float maxRadius = 2.5f;

        [Tooltip("Extra clearance (Unity world units) added beyond product bounding sphere + nearClipPlane.")]
        [SerializeField, Min(0f)] private float zoomSafetyMargin = 0.08f;

        [Tooltip("Exponential smoothing responsiveness for zoom distance in inverse seconds.")]
        [SerializeField, Min(0.01f)] private float zoomSmoothingSpeed = 12f;

        // Cached Camera component on this GameObject (used to read nearClipPlane / farClipPlane without modifying FOV).
        private Camera cachedCamera;

        // Desired (input-driven) and applied (smoothed) camera-to-target distance in Unity world units.
        // Initialized once from the accepted scene pose so entering Play Mode never jumps.
        private float targetOrbitRadius;
        private float currentOrbitRadius;

        // Cached conservative bounding-sphere radius centered on target.position, computed once at Start().
        private float cachedProductBoundingRadius;
        private bool hasValidProductBounds;
        private bool isZoomConfigurationValid;

        // Desired (input-driven) and applied (smoothed) spherical angles in degrees.
        // Convention:
        // - yaw = 0 deg lies along world +Z; positive yaw rotates from +Z toward +X.
        // - pitch = 0 deg lies on the horizontal plane through target.position; positive pitch moves the camera above the target.
        private float targetYawDegrees;
        private float currentYawDegrees;
        private float targetPitchDegrees;
        private float currentPitchDegrees;

        // Input and lifecycle state flags.
        private bool isInitialized;
        private bool isDragging;
        private bool ignoreNextDragDelta;
        private bool isPointerPressedOnUI;

        // Reusable UI raycast buffers to reduce avoidable per-frame allocations during UI hit-testing.
        private PointerEventData uiPointerEventData;
        private EventSystem cachedEventSystem;
        private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(8);

        // Guard flags so configuration errors/warnings are logged once instead of spamming every frame.
        private bool hasLoggedMissingTargetError;
        private bool hasLoggedInvalidRadiusError;
        private bool hasLoggedMissingProductRootWarning;
        private bool hasLoggedInvalidZoomConfigWarning;

        /// <summary>
        /// Validates Inspector values whenever they are edited in the Unity Editor so
        /// pitch bounds stay strictly away from the ±90-degree poles and zoom parameters stay valid.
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

            zoomSensitivity = Mathf.Max(0.01f, zoomSensitivity);
            zoomSafetyMargin = Mathf.Max(0f, zoomSafetyMargin);
            zoomSmoothingSpeed = Mathf.Max(0.01f, zoomSmoothingSpeed);
            minRadius = Mathf.Max(0.05f, minRadius);
            maxRadius = Mathf.Max(minRadius, maxRadius);
        }

        /// <summary>
        /// Unity lifecycle entry point called once before the first Update frame.
        /// Captures the Camera reference, derives initial spherical coordinates from the existing
        /// Main Camera and CameraTarget placement, and caches the static product bounding sphere
        /// for safe minimum zoom enforcement.
        /// </summary>
        private void Start()
        {
            cachedCamera = GetComponent<Camera>();
            InitializeFromCurrentPose();
        }

        /// <summary>
        /// Unity per-frame input stage.
        /// Reads left-mouse-button orbit dragging and mouse-wheel scroll input independently
        /// from Unity's New Input System so users can zoom without dragging or orbit and zoom
        /// simultaneously. Transform updates are deferred to LateUpdate.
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

            // Perform a live current-pointer UI raycast instead of relying on IsPointerOverGameObject(),
            // which can lag by a frame depending on EventSystem / New Input System update ordering.
            bool pointerOverBlockingUI = IsPointerOverBlockingUI(mouse.position.ReadValue());

            // Process orbit dragging and scroll zooming independently so early returns in
            // drag-state handling never suppress mouse-wheel zoom outside the customization panel.
            ProcessOrbitDragInput(mouse, pointerOverBlockingUI);
            ProcessZoomScrollInput(mouse, pointerOverBlockingUI);
        }

        /// <summary>
        /// Unity per-frame post-Update stage.
        /// Updates zoom radius first, then recalculates effective vertical pitch bounds for the
        /// resulting radius, updates angular state, and reconstructs the camera's world-space
        /// position and target-facing rotation. This ordering ensures dynamic floor protection
        /// holds continuously throughout every zoom transition.
        /// </summary>
        private void LateUpdate()
        {
            if (!isInitialized || target == null)
            {
                return;
            }

            // 1. Validate and clamp target radius (only when zoom is enabled and configuration is valid).
            if (enableZoom && isZoomConfigurationValid)
            {
                if (TryGetValidatedZoomBounds(out float effectiveMinRadius, out float effectiveMaxRadius, out _))
                {
                    targetOrbitRadius = Mathf.Clamp(targetOrbitRadius, effectiveMinRadius, effectiveMaxRadius);

                    // 2. Smooth or directly apply current radius using time-based exponential damping.
                    if (enableSmoothing)
                    {
                        float zoomAlpha = 1f - Mathf.Exp(-zoomSmoothingSpeed * Time.deltaTime);
                        currentOrbitRadius = Mathf.Lerp(currentOrbitRadius, targetOrbitRadius, zoomAlpha);
                    }
                    else
                    {
                        currentOrbitRadius = targetOrbitRadius;
                    }

                    // 3. Clamp current radius strictly inside effective bounds.
                    currentOrbitRadius = Mathf.Clamp(currentOrbitRadius, effectiveMinRadius, effectiveMaxRadius);
                }
                else
                {
                    // Fail closed if a runtime Inspector edit makes zoom bounds invalid:
                    // freeze pending zoom smoothing at the current radius without moving the camera.
                    targetOrbitRadius = currentOrbitRadius;
                }
            }

            // 4. Recalculate effective vertical pitch limits using currentOrbitRadius.
            //    As the camera zooms outward, the floor-derived minimum pitch rises toward 0 deg,
            //    keeping camera.y >= floorY + cameraFloorClearance throughout the entire transition.
            float effectiveMinPitch = GetEffectiveMinPitchDegrees(currentOrbitRadius);
            float effectiveMaxPitch = GetEffectiveMaxPitchDegrees(effectiveMinPitch);

            // 5. Clamp targetPitchDegrees and update angular state safely.
            targetPitchDegrees = Mathf.Clamp(targetPitchDegrees, effectiveMinPitch, effectiveMaxPitch);

            if (enableSmoothing)
            {
                // Time-based exponential damping factor for a fixed target angle:
                // alpha = 1 - exp(-k * dt) approaches 0 as dt -> 0 and 1 as dt -> infinity.
                float orbitAlpha = 1f - Mathf.Exp(-smoothingSpeed * Time.deltaTime);

                // Mathf.LerpAngle takes the shortest path across the -180 / +180 degree wrap seam.
                currentYawDegrees = WrapAngleDegrees(Mathf.LerpAngle(currentYawDegrees, targetYawDegrees, orbitAlpha));
                currentPitchDegrees = Mathf.Clamp(
                    Mathf.Lerp(currentPitchDegrees, targetPitchDegrees, orbitAlpha),
                    effectiveMinPitch,
                    effectiveMaxPitch);
            }
            else
            {
                currentYawDegrees = WrapAngleDegrees(targetYawDegrees);
                currentPitchDegrees = targetPitchDegrees;
            }

            // 6 & 7. Reconstruct spherical position using currentOrbitRadius and orient toward CameraTarget.
            ApplyCameraTransform(currentYawDegrees, currentPitchDegrees, currentOrbitRadius);
        }

        /// <summary>
        /// Resets active drag and pending smoothing state whenever the application loses or regains
        /// OS/browser focus so neither orbit nor zoom can lurch unexpectedly when focus returns.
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
        /// Clears drag and pending smoothing targets if the component is disabled at runtime.
        /// </summary>
        private void OnDisable()
        {
            CancelActiveDrag(snapTargetsToCurrent: true);
        }

        /// <summary>
        /// Handles left-mouse-button drag input to update <see cref="targetYawDegrees"/>
        /// and <see cref="targetPitchDegrees"/>, isolating camera drags from blocking uGUI elements.
        /// </summary>
        /// <param name="mouse">Active New Input System mouse device.</param>
        /// <param name="pointerOverBlockingUI">True when the pointer is currently over a raycast-blocking UI element.</param>
        private void ProcessOrbitDragInput(Mouse mouse, bool pointerOverBlockingUI)
        {
            // Begin a fresh drag only on an explicit left-button press OUTSIDE blocking UI.
            // A press starting on UI marks isPointerPressedOnUI so dragging off the panel while
            // holding the button never turns into an orbit drag.
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (pointerOverBlockingUI)
                {
                    CancelActiveDrag(snapTargetsToCurrent: true);
                    isPointerPressedOnUI = true;
                    return;
                }

                isPointerPressedOnUI = false;
                isDragging = true;
                ignoreNextDragDelta = true;
                return;
            }

            // End dragging and clear UI-press latch immediately when the button is released.
            // If an active orbit drag finishes while over blocking UI, halt pending smoothing
            // so releasing over the panel does not leave unintended camera drift.
            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
            {
                if (isDragging && pointerOverBlockingUI)
                {
                    SnapSmoothingTargetsToCurrent();
                }

                isDragging = false;
                ignoreNextDragDelta = false;
                isPointerPressedOnUI = false;
                return;
            }

            // Do not start or continue orbiting if the current button hold began on UI.
            if (isPointerPressedOnUI)
            {
                return;
            }

            // If an active orbit drag enters the customization panel, cancel it and halt pending
            // smoothing immediately so a fresh valid left-button press outside UI is required.
            if (isDragging && pointerOverBlockingUI)
            {
                CancelActiveDrag(snapTargetsToCurrent: true);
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
            // Do not multiply by Time.deltaTime; scale directly by degrees-per-pixel sensitivity.
            Vector2 mouseDelta = mouse.delta.ReadValue();
            if (mouseDelta.sqrMagnitude <= 0f)
            {
                return;
            }

            targetYawDegrees = WrapAngleDegrees(targetYawDegrees + mouseDelta.x * orbitSensitivity);

            // Clamp against the pitch bounds for the active target radius (using currentOrbitRadius
            // when zoom is disabled/invalid) so simultaneous orbit and zoom stay predictable.
            float referenceRadius = (enableZoom && isZoomConfigurationValid) ? targetOrbitRadius : currentOrbitRadius;
            float effectiveMinPitch = GetEffectiveMinPitchDegrees(referenceRadius);
            float effectiveMaxPitch = GetEffectiveMaxPitchDegrees(effectiveMinPitch);

            targetPitchDegrees = Mathf.Clamp(
                targetPitchDegrees - mouseDelta.y * orbitSensitivity,
                effectiveMinPitch,
                effectiveMaxPitch);
        }

        /// <summary>
        /// Handles vertical mouse-wheel scroll input to update <see cref="targetOrbitRadius"/>
        /// using multiplicative (exponential) scaling, ignored whenever the pointer is over
        /// blocking UI or a UI click/hold is active.
        /// </summary>
        /// <param name="mouse">Active New Input System mouse device.</param>
        /// <param name="pointerOverBlockingUI">True when the pointer is currently over a raycast-blocking UI element.</param>
        private void ProcessZoomScrollInput(Mouse mouse, bool pointerOverBlockingUI)
        {
            if (!enableZoom || !isZoomConfigurationValid)
            {
                return;
            }

            // Mouse.current.scroll is a displacement-based input per frame, not a velocity.
            // Do not multiply by Time.deltaTime.
            float rawScrollY = mouse.scroll.ReadValue().y;
            float normalizedScroll = NormalizeScrollDelta(rawScrollY);
            if (Mathf.Approximately(normalizedScroll, 0f))
            {
                return;
            }

            // An actual scroll event over blocking UI (or while holding a UI click) suppresses
            // zoom and halts any pending orbit/zoom smoothing from prior viewport interaction.
            // Merely hovering over the panel without clicking or scrolling does not interrupt
            // normal camera settling.
            if (pointerOverBlockingUI || isPointerPressedOnUI)
            {
                SnapSmoothingTargetsToCurrent();
                return;
            }

            // Multiplicative zoom:
            //   scroll up   (normalizedScroll > 0) => exp(-pos) < 1 => radius shrinks (zoom in)
            //   scroll down (normalizedScroll < 0) => exp(+pos) > 1 => radius grows   (zoom out)
            // When clamping does not intervene (ignoring floating-point rounding and input filtering),
            // exp(-s * k) and exp(+s * k) are mathematical inverses.
            if (!TryGetValidatedZoomBounds(out float effectiveMinRadius, out float effectiveMaxRadius, out _))
            {
                return;
            }

            float zoomFactor = Mathf.Exp(-normalizedScroll * zoomSensitivity);
            targetOrbitRadius = Mathf.Clamp(
                targetOrbitRadius * zoomFactor,
                effectiveMinRadius,
                effectiveMaxRadius);
        }

        /// <summary>
        /// Converts raw Input System vertical scroll input into bounded notch units while
        /// preserving fractional scroll values (such as precision trackpads).
        ///
        /// Input System 1.20.0 defaults to <see cref="InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms"/>,
        /// which reports approximately [-1, 1] per notch. If a project overrides this to
        /// <see cref="InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange"/>, Windows
        /// reports +-120 per notch, which is scaled down by 120 here.
        /// </summary>
        /// <param name="rawScrollY">Raw vertical scroll value from <see cref="Mouse.scroll"/>.</param>
        /// <returns>Normalized, finite, per-frame clamped scroll delta in notch units.</returns>
        private static float NormalizeScrollDelta(float rawScrollY)
        {
            if (float.IsNaN(rawScrollY) || float.IsInfinity(rawScrollY) || Mathf.Abs(rawScrollY) <= 1e-5f)
            {
                return 0f;
            }

            float normalized = rawScrollY;

            // Respect the active InputSystem ScrollDeltaBehavior setting without hardcoding +-120.
            bool usesPlatformRange =
                InputSystem.settings != null &&
                InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange;

            if (usesPlatformRange && Mathf.Abs(rawScrollY) >= 12f)
            {
                normalized = rawScrollY / WindowsRawScrollDeltaPerNotch;
            }

            return Mathf.Clamp(
                normalized,
                -MaxNormalizedScrollNotchesPerFrame,
                MaxNormalizedScrollNotchesPerFrame);
        }

        /// <summary>
        /// Converts the camera's initial world-space offset from <see cref="target"/> into
        /// spherical coordinates (radius, yaw, pitch), caches conservative product bounds for
        /// zoom safety, and validates the effective zoom interval without moving the camera.
        /// </summary>
        private void InitializeFromCurrentPose()
        {
            if (target == null)
            {
                if (!hasLoggedMissingTargetError)
                {
                    Debug.LogError(
                        "[OrbitCameraController] Missing 'Target' reference on Main Camera. " +
                        "Assign CameraTarget in the Inspector to enable orbit and zoom controls.",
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
                        $"[OrbitCameraController] Initial camera-to-target distance ({initialRadius:F6}) " +
                        $"is smaller than the safe minimum ({MinValidRadius:F3}). Move Main Camera away from CameraTarget.",
                        this);
                    hasLoggedInvalidRadiusError = true;
                }

                isInitialized = false;
                return;
            }

            currentOrbitRadius = initialRadius;
            targetOrbitRadius = initialRadius;

            // Compute and cache the static product bounding sphere once at startup and verify
            // that the effective zoom interval is geometrically valid and contains initialRadius.
            InitializeZoomBounds(initialRadius);

            // Inverse spherical-coordinate conversion:
            //   yaw   = atan2(offset.x, offset.z)          (0 deg along +Z, radians -> degrees)
            //   pitch = asin(clamp(offset.y / r, -1, 1))   (0 deg on horizontal plane, radians -> degrees)
            float yawRadians = Mathf.Atan2(initialOffset.x, initialOffset.z);
            float normalizedHeight = Mathf.Clamp(initialOffset.y / currentOrbitRadius, -1f, 1f);
            float pitchRadians = Mathf.Asin(normalizedHeight);

            float initialYawDegrees = WrapAngleDegrees(yawRadians * Mathf.Rad2Deg);
            float initialPitchDegrees = pitchRadians * Mathf.Rad2Deg;

            float effectiveMinPitch = GetEffectiveMinPitchDegrees(currentOrbitRadius);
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
            ApplyCameraTransform(currentYawDegrees, currentPitchDegrees, currentOrbitRadius);
        }

        /// <summary>
        /// Computes and caches a conservative bounding sphere centered on <see cref="target"/>
        /// from all active, enabled renderers under <see cref="productRoot"/>, then validates
        /// that the resulting effective zoom interval is valid and contains <paramref name="initialRadius"/>.
        /// Invalid zoom configuration disables zoom safely without moving the camera or breaking orbit.
        /// </summary>
        /// <param name="initialRadius">Initial camera-to-target distance derived from the scene.</param>
        private void InitializeZoomBounds(float initialRadius)
        {
            hasValidProductBounds = TryComputeConservativeBoundingRadius(
                productRoot,
                target.position,
                out cachedProductBoundingRadius);

            // Fail closed: do not enable zoom without verified active product bounds.
            // Orbit controls remain active and the initial camera distance is preserved.
            if (!hasValidProductBounds)
            {
                isZoomConfigurationValid = false;
                if (!hasLoggedMissingProductRootWarning)
                {
                    Debug.LogWarning(
                        "[OrbitCameraController] Zoom disabled: 'Product Root' is not assigned or contains no valid " +
                        "active enabled renderers. Assign ProductRoot in the Inspector and restart Play Mode to " +
                        "initialize product bounding-sphere zoom clearance. Orbit controls remain active.",
                        this);
                    hasLoggedMissingProductRootWarning = true;
                }

                return;
            }

            if (!TryGetValidatedZoomBounds(out float effectiveMinRadius, out float effectiveMaxRadius, out string validationError))
            {
                isZoomConfigurationValid = false;
                if (!hasLoggedInvalidZoomConfigWarning)
                {
                    Debug.LogWarning(
                        $"[OrbitCameraController] Zoom disabled due to invalid bounds: {validationError} " +
                        "Orbit controls remain active and the initial camera distance is preserved.",
                        this);
                    hasLoggedInvalidZoomConfigWarning = true;
                }

                return;
            }

            if (initialRadius < effectiveMinRadius || initialRadius > effectiveMaxRadius)
            {
                isZoomConfigurationValid = false;
                if (!hasLoggedInvalidZoomConfigWarning)
                {
                    Debug.LogWarning(
                        $"[OrbitCameraController] Initial orbit radius ({initialRadius:F4}) lies outside " +
                        $"effective zoom bounds [{effectiveMinRadius:F4}, {effectiveMaxRadius:F4}]. " +
                        "Zoom is disabled to preserve the accepted initial framing; adjust Min/Max Radius in the Inspector and restart Play Mode.",
                        this);
                    hasLoggedInvalidZoomConfigWarning = true;
                }

                return;
            }

            isZoomConfigurationValid = true;
        }

        /// <summary>
        /// Computes a conservative bounding-sphere radius centered on <paramref name="pivotWorldPosition"/>
        /// from the combined world-space AABB of all active, enabled renderers under <paramref name="root"/>.
        ///
        /// By the triangle inequality, every vertex inside the aggregated AABB (center c, extents e)
        /// satisfies: distance(v, pivot) <= ||c - pivot|| + ||e||.
        /// Adding ||c - pivot|| guarantees the sphere still encloses the entire product even if
        /// CameraTarget is offset from the AABB center.
        /// </summary>
        /// <param name="root">ProductRoot Transform containing the model renderers.</param>
        /// <param name="pivotWorldPosition">World-space CameraTarget position.</param>
        /// <param name="boundingRadius">Conservative bounding-sphere radius in Unity world units.</param>
        /// <returns>True if at least one active, enabled renderer was found; otherwise false.</returns>
        private static bool TryComputeConservativeBoundingRadius(
            Transform root,
            Vector3 pivotWorldPosition,
            out float boundingRadius)
        {
            boundingRadius = 0f;
            if (root == null)
            {
                return false;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(includeInactive: false);
            Bounds combinedBounds = default;
            bool hasBounds = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    combinedBounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(r.bounds);
                }
            }

            if (!hasBounds)
            {
                return false;
            }

            float centerOffset = Vector3.Distance(combinedBounds.center, pivotWorldPosition);
            boundingRadius = centerOffset + combinedBounds.extents.magnitude;

            if (float.IsNaN(boundingRadius) || float.IsInfinity(boundingRadius) || boundingRadius <= MinValidRadius)
            {
                boundingRadius = 0f;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Computes and validates the effective minimum and maximum zoom radii, incorporating
        /// the cached product bounding sphere, camera near/far clipping planes, and safety margin.
        /// Fails closed if product bounds, Camera component, clipping planes, or resulting limits
        /// are missing, non-finite, or geometrically invalid.
        /// </summary>
        /// <param name="effectiveMinRadius">Safe minimum orbit radius in Unity world units.</param>
        /// <param name="effectiveMaxRadius">Validated maximum orbit radius in Unity world units.</param>
        /// <param name="errorMessage">Diagnostic description if the interval is invalid.</param>
        /// <returns>True if [effectiveMinRadius, effectiveMaxRadius] is geometrically valid.</returns>
        private bool TryGetValidatedZoomBounds(
            out float effectiveMinRadius,
            out float effectiveMaxRadius,
            out string errorMessage)
        {
            effectiveMinRadius = 0f;
            effectiveMaxRadius = 0f;

            if (!hasValidProductBounds ||
                float.IsNaN(cachedProductBoundingRadius) ||
                float.IsInfinity(cachedProductBoundingRadius) ||
                cachedProductBoundingRadius <= MinValidRadius)
            {
                errorMessage = "Cached product bounding radius is missing or invalid.";
                return false;
            }

            if (cachedCamera == null)
            {
                errorMessage = "Missing Camera component on this GameObject; cannot validate near/far clipping planes.";
                return false;
            }

            float nearClip = cachedCamera.nearClipPlane;
            float farClip = cachedCamera.farClipPlane;
            if (float.IsNaN(nearClip) || float.IsInfinity(nearClip) || nearClip <= 0f ||
                float.IsNaN(farClip) || float.IsInfinity(farClip) || farClip <= nearClip)
            {
                errorMessage = $"Camera clipping planes are invalid (near={nearClip:F4}, far={farClip:F4}).";
                return false;
            }

            float safeMinimumRadius = cachedProductBoundingRadius + nearClip + zoomSafetyMargin;
            effectiveMinRadius = Mathf.Max(minRadius, safeMinimumRadius);

            // Require a positive, finite far-safe maximum radius so the far-plane constraint is never skipped.
            float maxFarSafeRadius = farClip - cachedProductBoundingRadius - zoomSafetyMargin;
            if (float.IsNaN(maxFarSafeRadius) || float.IsInfinity(maxFarSafeRadius) || maxFarSafeRadius <= MinValidRadius)
            {
                errorMessage =
                    $"Far-plane safe maximum radius ({maxFarSafeRadius:F4}) is non-positive or invalid for farClipPlane={farClip:F4}.";
                return false;
            }

            effectiveMaxRadius = Mathf.Min(maxRadius, maxFarSafeRadius);

            if (float.IsNaN(effectiveMinRadius) || float.IsInfinity(effectiveMinRadius) ||
                float.IsNaN(effectiveMaxRadius) || float.IsInfinity(effectiveMaxRadius))
            {
                errorMessage = "Computed effective zoom limits are non-finite.";
                return false;
            }

            if (effectiveMinRadius < MinValidRadius)
            {
                errorMessage = $"effectiveMinRadius ({effectiveMinRadius:F4}) is too small.";
                return false;
            }

            if (effectiveMaxRadius < effectiveMinRadius)
            {
                errorMessage =
                    $"effectiveMaxRadius ({effectiveMaxRadius:F4}) is smaller than effectiveMinRadius ({effectiveMinRadius:F4}).";
                return false;
            }

            errorMessage = null;
            return true;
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
        /// <param name="radius">Camera-to-target distance in Unity world units.</param>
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
        /// <param name="radius">Orbit radius in Unity world units.</param>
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

            // Choose the stricter (higher) of the configured angular limit and the floor-clearance
            // limit, while keeping the result inside the pole-safe range.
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
        /// Performs a live UI raycast at <paramref name="screenPosition"/> via <see cref="EventSystem.RaycastAll"/>
        /// using pre-allocated buffers. Returns true only when a <see cref="GraphicRaycaster"/> hits a
        /// raycast-enabled UI element; returns false gracefully when no <see cref="EventSystem"/> exists.
        /// </summary>
        private bool IsPointerOverBlockingUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            if (uiPointerEventData == null || cachedEventSystem != eventSystem)
            {
                uiPointerEventData = new PointerEventData(eventSystem);
                cachedEventSystem = eventSystem;
            }

            uiPointerEventData.position = screenPosition;
            uiRaycastResults.Clear();
            eventSystem.RaycastAll(uiPointerEventData, uiRaycastResults);

            for (int i = 0; i < uiRaycastResults.Count; i++)
            {
                if (uiRaycastResults[i].module is GraphicRaycaster)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Stops any in-progress mouse drag and optionally snaps both orbit angle targets and
        /// the zoom radius target to their current applied values so pending smoothing halts
        /// cleanly on focus loss, UI interception, or component disable.
        /// </summary>
        /// <param name="snapTargetsToCurrent">When true, halts pending orbit and zoom smoothing immediately.</param>
        private void CancelActiveDrag(bool snapTargetsToCurrent)
        {
            isDragging = false;
            ignoreNextDragDelta = false;
            isPointerPressedOnUI = false;

            if (snapTargetsToCurrent)
            {
                SnapSmoothingTargetsToCurrent();
            }
        }

        /// <summary>
        /// Snaps desired orbit angles and zoom radius to their current applied values without
        /// altering <see cref="isPointerPressedOnUI"/>, halting pending smoothing immediately.
        /// </summary>
        private void SnapSmoothingTargetsToCurrent()
        {
            if (isInitialized)
            {
                targetYawDegrees = currentYawDegrees;
                targetPitchDegrees = currentPitchDegrees;
                targetOrbitRadius = currentOrbitRadius;
            }
        }
    }
}
