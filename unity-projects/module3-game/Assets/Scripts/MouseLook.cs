using UnityEngine;
using UnityEngine.InputSystem;

namespace Prethesis.Module3
{
    /// <summary>
    /// Handles first-person mouse-look camera orientation and Web-compatible cursor locking
    /// for Module 3 (Web Games) using Unity's New Input System and Quaternion rotation assignment.
    ///
    /// Architectural Scope (Phase 5 - Task 5.4):
    /// - Attached to the root Player GameObject alongside CharacterController and PlayerMovement.
    /// - Applies horizontal yaw (Y-axis rotation) to the Player root so the Player stays upright
    ///   and <see cref="PlayerMovement"/> steers WASD movement along the current facing direction.
    /// - Applies clamped vertical pitch (local X-axis rotation) exclusively to the child Main Camera,
    ///   preventing camera inversion, unwanted roll, and unintended camera translation.
    /// - Manages explicit click-to-lock, Escape-to-unlock, focus-loss release, and WebGL
    ///   non-sticky cursor lock preparation without modifying <see cref="PlayerMovement"/>.
    ///
    /// Execution Order:
    /// <see cref="DefaultExecutionOrderAttribute"/> (-10) ensures MouseLook.Update() updates
    /// the Player's yaw before PlayerMovement.Update() (default order 0) reads transform.forward
    /// and transform.right on the same frame, without modifying PlayerMovement.cs or global
    /// project execution settings.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public class MouseLook : MonoBehaviour
    {
        // Hard pitch ceiling strictly below 90 degrees so the camera's forward vector never
        // aligns with or flips past world up/down (avoiding upside-down inversion).
        private const float AbsolutePitchLimitDegrees = 89f;

        // Minimum positive sensitivity to keep mouse-look responsive and prevent accidental zeroing.
        private const float MinMouseSensitivity = 0.01f;

        [Header("References")]
        [Tooltip("Direct child Main Camera Transform that receives clamped local X-axis pitch rotation.")]
        [SerializeField] private Transform cameraTransform;

        [Header("Look Settings")]
        [Tooltip("Degrees of rotation applied per unit of mouse delta displacement (non-inverted).")]
        [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.12f;

        [Tooltip("Lower local X pitch bound in degrees (negative tilts camera upward in Unity's left-handed space).")]
        [SerializeField, Range(-89f, 0f)] private float minPitch = -80f;

        [Tooltip("Upper local X pitch bound in degrees (positive tilts camera downward in Unity's left-handed space).")]
        [SerializeField, Range(0f, 89f)] private float maxPitch = 80f;

        // Component-owned runtime InputActions (preserves InputSystem_Actions.inputactions untouched
        // and avoids any dependency on the legacy UnityEngine.Input API).
        private InputAction lookAction;
        private InputAction lockCursorAction;
        private InputAction unlockCursorAction;

        // Stable yaw (Player world Y degrees) and pitch (Main Camera local X degrees) state.
        // Storing angles explicitly avoids Euler extraction drift and guarantees zero roll.
        private float yawDegrees;
        private float pitchDegrees;

        // Validation and cursor-lock lifecycle flags.
        private bool isConfigurationValid;
        private bool wasCursorLocked;
        private bool ignoreNextLookDelta;

        /// <summary>
        /// Unity lifecycle callback invoked once when the component is loaded (before Start).
        /// Configures WebGL non-sticky cursor lock (in Web player builds), sanitizes settings,
        /// validates the serialized camera reference, synchronizes initial yaw/pitch from existing
        /// transforms without snapping, and creates the owned runtime InputActions once.
        ///
        /// Inputs: Reads serialized Inspector fields and initial Player / Main Camera rotations.
        /// Outputs: None.
        /// Side effects: Sets <see cref="isConfigurationValid"/>, initializes <see cref="yawDegrees"/>
        ///               and <see cref="pitchDegrees"/>, and allocates owned InputActions if valid.
        /// </summary>
        private void Awake()
        {
            ConfigureWebCursorLockPolicy();
            SanitizeSettings();

            isConfigurationValid = ValidateCameraReference();
            if (!isConfigurationValid)
            {
                return;
            }

            InitializeOrientationFromTransforms();
            InitializeInputActions();
        }

        /// <summary>
        /// Unity lifecycle callback invoked once before the first Update frame.
        /// Ensures Play Mode always starts with a visible, unlocked cursor so browser
        /// Pointer Lock is only ever requested after an explicit user click.
        /// </summary>
        private void Start()
        {
            ReleaseCursorLock();
        }

        /// <summary>
        /// Unity lifecycle callback invoked whenever the component becomes active and enabled.
        /// Enables owned InputActions only when configuration is valid.
        /// </summary>
        private void OnEnable()
        {
            if (!isConfigurationValid)
            {
                return;
            }

            lookAction?.Enable();
            lockCursorAction?.Enable();
            unlockCursorAction?.Enable();
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component is disabled or before destruction.
        /// Disables owned InputActions and releases cursor capture safely so the user is never
        /// trapped without a visible cursor.
        /// </summary>
        private void OnDisable()
        {
            lookAction?.Disable();
            lockCursorAction?.Disable();
            unlockCursorAction?.Disable();

            ReleaseCursorLock();
        }

        /// <summary>
        /// Unity lifecycle callback invoked once when the component or GameObject is destroyed
        /// (including when exiting Play Mode). Releases cursor capture and disposes all owned
        /// runtime InputActions to free native Input System resources cleanly.
        /// </summary>
        private void OnDestroy()
        {
            ReleaseCursorLock();

            lookAction?.Dispose();
            lockCursorAction?.Dispose();
            unlockCursorAction?.Dispose();

            lookAction = null;
            lockCursorAction = null;
            unlockCursorAction = null;
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the application window, Editor Game View,
        /// or browser tab gains or loses focus.
        /// Releases cursor capture safely upon losing focus and deliberately does NOT re-lock
        /// automatically when focus returns—requiring a fresh intentional user click instead.
        /// </summary>
        /// <param name="hasFocus">True when the application regains focus; false when focus is lost.</param>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseCursorLock();
            }
        }

        /// <summary>
        /// Editor-only callback invoked when serialized Inspector fields are edited.
        /// Keeps mouse sensitivity positive and pitch limits safely inside (-90, +90) degrees.
        /// </summary>
        private void OnValidate()
        {
            SanitizeSettings();
        }

        /// <summary>
        /// Unity per-frame lifecycle callback executed once per rendered frame (prior to
        /// <see cref="PlayerMovement"/> via <see cref="DefaultExecutionOrderAttribute"/>).
        /// Processes unlock/lock requests with unlock precedence, verifies the observed cursor
        /// lock state, discards stale transition deltas, and applies yaw/pitch rotations from
        /// the current frame's accumulated mouse displacement.
        /// </summary>
        private void Update()
        {
            if (!isConfigurationValid || lookAction == null || lockCursorAction == null || unlockCursorAction == null)
            {
                return;
            }

            // Read edge-triggered button actions once per frame.
            // WasPressedThisFrame() fires only on a new press, preventing a held mouse button
            // from continuously re-locking the cursor after Escape or focus loss.
            bool unlockPressed = unlockCursorAction.WasPressedThisFrame();
            bool lockPressed = lockCursorAction.WasPressedThisFrame();

            // Unlock always takes precedence over lock if both occur in the same frame.
            if (unlockPressed)
            {
                ReleaseCursorLock();
                return;
            }

            // Distinguish a cursor-lock request from the actually observed locked state.
            // In WebGL browsers, Pointer Lock requests are asynchronous and may be denied or
            // delayed; rotation must only occur while focused and observed as Locked.
            bool isCursorObservedLocked = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;

            if (!isCursorObservedLocked)
            {
                // If the OS, Editor, or browser exited Pointer Lock externally (e.g., via Escape
                // handled by the browser before Unity), synchronize local cursor visibility and flags.
                // Note: When a WebGL lock request is still pending (wasCursorLocked == false and
                // Cursor.visible == true), we intentionally avoid calling ReleaseCursorLock() so we
                // do not cancel an asynchronous browser Pointer Lock request before it completes.
                if (wasCursorLocked || !Cursor.visible)
                {
                    ReleaseCursorLock();
                }

                // Acquire cursor lock only after a fresh intentional left-click in the focused game.
                if (lockPressed && Application.isFocused)
                {
                    RequestCursorLock();
                }

                return;
            }

            // Discard stale mouse delta on the transition frame into the locked state so warping
            // or centering the cursor never produces a sudden camera jump. Hide the cursor explicitly
            // once the locked state is actually observed (so a denied browser request never leaves
            // the user with an invisible unlocked cursor).
            if (!wasCursorLocked || ignoreNextLookDelta)
            {
                wasCursorLocked = true;
                ignoreNextLookDelta = false;
                Cursor.visible = false;
                return;
            }

            // Read the frame's accumulated mouse displacement once per Update.
            // Unlike WASD movement velocity (meters/second), <Mouse>/delta is ALREADY an integrated
            // displacement over the elapsed frame (pointer counts/pixels moved since the last frame).
            // Multiplying mouse delta by Time.deltaTime would make look sensitivity frame-rate dependent
            // (slower at high FPS, faster at low FPS) and is therefore intentionally avoided.
            Vector2 mouseDelta = lookAction.ReadValue<Vector2>();
            if (mouseDelta.sqrMagnitude <= 0f)
            {
                return;
            }

            // Non-inverted first-person rotation in Unity's left-handed, Y-up coordinate system:
            // - Positive X delta (moving mouse right) increases yaw around +Y (turns clockwise / right).
            // - Positive Y delta (moving mouse up) decreases local X pitch (negative X tilts camera upward).
            yawDegrees = NormalizeSignedAngle(yawDegrees + (mouseDelta.x * mouseSensitivity));
            pitchDegrees -= mouseDelta.y * mouseSensitivity;

            // Clamp vertical pitch strictly within [minPitch, maxPitch] (default [-80, +80] deg)
            // to prevent flipping upside-down past the vertical poles (+/-90 deg).
            pitchDegrees = Mathf.Clamp(pitchDegrees, minPitch, maxPitch);

            ApplyLookRotation();
        }

        /// <summary>
        /// Configures WebGL player builds to use non-sticky cursor locking so that when a browser
        /// exits Pointer Lock (for example on Escape), Unity immediately reflects CursorLockMode.None
        /// instead of keeping Cursor.lockState stuck as Locked internally.
        /// Guarded by UNITY_WEBGL &amp;&amp; !UNITY_EDITOR because WebGLInput resides in
        /// UnityEngine.WebGLModule and is only compiled for Web player targets.
        /// </summary>
        private static void ConfigureWebCursorLockPolicy()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.stickyCursorLock = false;
#endif
        }

        /// <summary>
        /// Enforces safe numeric bounds on Inspector settings so sensitivity stays positive and
        /// pitch limits remain ordered strictly inside (-90, +90) degrees.
        /// </summary>
        private void SanitizeSettings()
        {
            if (mouseSensitivity < MinMouseSensitivity)
            {
                mouseSensitivity = MinMouseSensitivity;
            }

            minPitch = Mathf.Clamp(minPitch, -AbsolutePitchLimitDegrees, AbsolutePitchLimitDegrees);
            maxPitch = Mathf.Clamp(maxPitch, -AbsolutePitchLimitDegrees, AbsolutePitchLimitDegrees);

            if (minPitch > maxPitch)
            {
                minPitch = maxPitch;
            }
        }

        /// <summary>
        /// Verifies that <see cref="cameraTransform"/> is assigned, distinct from the Player root,
        /// and nested as a child of this Player Transform so parent-child yaw inheritance works.
        /// Logs a single clear error and returns false if invalid, preventing recurring exceptions
        /// or unsafe cursor capture.
        /// </summary>
        /// <returns>True when <see cref="cameraTransform"/> is valid for first-person pitch control.</returns>
        private bool ValidateCameraReference()
        {
            if (cameraTransform == null)
            {
                Debug.LogError(
                    "[Module 3 – MouseLook] 'Camera Transform' is not assigned on Player. " +
                    "Assign the child 'Main Camera' Transform in the Inspector to enable mouse-look.",
                    this);
                return false;
            }

            if (cameraTransform == transform)
            {
                Debug.LogError(
                    "[Module 3 – MouseLook] 'Camera Transform' cannot reference the Player root itself. " +
                    "Assign the child 'Main Camera' Transform instead.",
                    this);
                return false;
            }

            if (!cameraTransform.IsChildOf(transform))
            {
                Debug.LogError(
                    "[Module 3 – MouseLook] 'Camera Transform' must be a child of Player so horizontal yaw " +
                    "rotates both Player locomotion and Main Camera together.",
                    this);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Reads the initial yaw from the Player root and local pitch from the child Main Camera
        /// so entering Play Mode preserves the scene's authored orientation without sudden snapping.
        /// </summary>
        private void InitializeOrientationFromTransforms()
        {
            yawDegrees = NormalizeSignedAngle(transform.eulerAngles.y);
            pitchDegrees = Mathf.Clamp(
                NormalizeSignedAngle(cameraTransform.localEulerAngles.x),
                minPitch,
                maxPitch);

            ApplyLookRotation();
        }

        /// <summary>
        /// Constructs the three dedicated runtime <see cref="InputAction"/> instances:
        /// - Look: <c>&lt;Mouse&gt;/delta</c> (Value, Vector2)
        /// - LockCursor: <c>&lt;Mouse&gt;/leftButton</c> (Button)
        /// - UnlockCursor: <c>&lt;Keyboard&gt;/escape</c> (Button)
        /// </summary>
        private void InitializeInputActions()
        {
            lookAction = new InputAction(
                name: "Look",
                type: InputActionType.Value,
                binding: "<Mouse>/delta",
                expectedControlType: "Vector2");

            lockCursorAction = new InputAction(
                name: "LockCursor",
                type: InputActionType.Button,
                binding: "<Mouse>/leftButton");

            unlockCursorAction = new InputAction(
                name: "UnlockCursor",
                type: InputActionType.Button,
                binding: "<Keyboard>/escape");
        }

        /// <summary>
        /// Requests cursor lock after an explicit user click and arms <see cref="ignoreNextLookDelta"/>
        /// so any pointer jump caused by entering lock mode is ignored.
        /// Intentionally defers setting <see cref="wasCursorLocked"/> and hiding <see cref="Cursor.visible"/>
        /// until <see cref="Cursor.lockState"/> is actually observed as <see cref="CursorLockMode.Locked"/>,
        /// preventing a rejected asynchronous browser Pointer Lock request from leaving the cursor hidden.
        /// </summary>
        private void RequestCursorLock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            ignoreNextLookDelta = true;
        }

        /// <summary>
        /// Releases cursor capture, restores cursor visibility, and resets transition flags.
        /// Intentionally preserves <see cref="yawDegrees"/> and <see cref="pitchDegrees"/> so
        /// re-locking later resumes smoothly from the current camera direction.
        /// </summary>
        private void ReleaseCursorLock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            wasCursorLocked = false;
            ignoreNextLookDelta = false;
        }

        /// <summary>
        /// Applies the current yaw and pitch via explicit Quaternion assignments without touching
        /// Player position, camera localPosition, or scale:
        /// - Player root receives world Y-axis yaw only (upright body, zero X/Z tilt).
        /// - Child Main Camera receives local X-axis pitch only (zero local Y/Z tilt).
        /// </summary>
        private void ApplyLookRotation()
        {
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            cameraTransform.localRotation = Quaternion.Euler(pitchDegrees, 0f, 0f);
        }

        /// <summary>
        /// Normalizes a Unity Euler angle from [0, 360) into the signed [-180, +180] range
        /// (for example, 350 deg becomes -10 deg) for consistent signed pitch clamping.
        /// </summary>
        private static float NormalizeSignedAngle(float angleDegrees)
        {
            angleDegrees %= 360f;
            if (angleDegrees > 180f)
            {
                angleDegrees -= 360f;
            }
            else if (angleDegrees < -180f)
            {
                angleDegrees += 360f;
            }

            return angleDegrees;
        }
    }
}
