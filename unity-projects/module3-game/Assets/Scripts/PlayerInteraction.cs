using UnityEngine;
using UnityEngine.InputSystem;

namespace Prethesis.Module3
{
    /// <summary>
    /// Handles first-person center-screen raycasting, hover highlighting, object pickup (<c>E</c>),
    /// collider-free ghost preview manipulation, Y-axis yaw rotation (<c>R</c>), validated placement
    /// confirmation (<c>E</c> + single <see cref="Physics.SyncTransforms"/>), and safe cancellation
    /// (<c>Q</c>, cursor unlock, focus loss, disable, or destroy) for Module 3 (Web Games).
    ///
    /// Architectural Scope (Phase 5 - Task 5.6 - Stage C.1):
    /// - Attached to the root <c>Player</c> GameObject alongside <see cref="CharacterController"/>,
    ///   <see cref="MouseLook"/> (<c>-10</c>), and <see cref="PlayerMovement"/> (<c>0</c>).
    /// - Preserves all accepted Stage B serialized fields, execution order (<c>+10</c>), occlusion-safe
    ///   <see cref="Camera.ViewportPointToRay(Vector3)"/> targeting, and read-only observation of
    ///   <see cref="MouseLook"/>'s cursor lock and Escape ownership.
    /// - Keeps the real furniture object's Transform, colliders, materials, and visible resting position
    ///   completely untouched until a valid <c>E</c> placement is confirmed.
    /// - Delegates spatial placement math (exact tabletop containment, 2D SAT DeskMat intersection,
    ///   unshrunk OBB obstacle overlap, and NonAlloc buffer-saturation handling) to
    ///   <see cref="PlacementValidator"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    public class PlayerInteraction : MonoBehaviour
    {
        // Viewport coordinate representing the exact center of the camera frustum (crosshair center).
        private static readonly Vector3 ViewportCenter = new Vector3(0.5f, 0.5f, 0f);

        private const float MinInteractionDistanceMeters = 0.5f;
        private const float MinRotationStepDegrees = 5.0f;
        private const float MaxRotationStepDegrees = 90.0f;

        // Default solid raycast mask: includes all layers EXCEPT built-in Layer 2 (Ignore Raycast)
        // and Layer 5 (UI), ensuring walls and furniture act as solid occluders.
        private const int DefaultSolidRaycastMask = ~((1 << 2) | (1 << 5));

        [Header("References")]
        [Tooltip("Child Main Camera used to cast center-screen rays through Viewport (0.5, 0.5).")]
        [SerializeField] private Camera playerCamera;

        [Tooltip("Display-only InteractionHUD controlling the center crosshair and contextual prompt.")]
        [SerializeField] private InteractionHUD interactionHUD;

        [Header("Raycast Settings")]
        [Tooltip("Maximum raycast reach in meters, measured from the ray origin on the camera's near clipping plane.")]
        [SerializeField, Min(MinInteractionDistanceMeters)] private float maxInteractionDistance = 3.0f;

        [Tooltip("Solid physics layers checked by interaction and placement queries. Must include occluding architecture and furniture.")]
        [SerializeField] private LayerMask raycastLayerMask = DefaultSolidRaycastMask;

        [Header("Highlight Feedback")]
        [Tooltip("Tint color blended onto an InteractableObject's _BaseColor while hovered.")]
        [SerializeField] private Color hoverTintColor = new Color(0.30f, 0.82f, 1.0f, 1.0f);

        [Tooltip("Blend strength [0..1] applied during hover highlight.")]
        [SerializeField, Range(0f, 1f)] private float hoverTintStrength = 0.35f;

        [Tooltip("Tint color blended onto the stationary original InteractableObject while holding its placement preview.")]
        [SerializeField] private Color selectedTintColor = new Color(1.0f, 0.80f, 0.25f, 1.0f);

        [Tooltip("Blend strength [0..1] applied to the stationary original object while holding.")]
        [SerializeField, Range(0f, 1f)] private float selectedTintStrength = 0.45f;

        [Header("Placement & Preview (Stage C)")]
        [Tooltip("Shared URP transparent green preview material displayed when the candidate placement is valid.")]
        [SerializeField] private Material validPreviewMaterial;

        [Tooltip("Shared URP transparent red preview material displayed when the candidate placement is invalid.")]
        [SerializeField] private Material invalidPreviewMaterial;

        [Tooltip("Discrete yaw rotation step in degrees applied around world +Y on each R press.")]
        [SerializeField, Range(MinRotationStepDegrees, MaxRotationStepDegrees)] private float rotationStepDegrees = 45.0f;

        [Header("Diagnostics (TC-5.6-07a)")]
        [Tooltip("Opt-in diagnostic for TC-5.6-07a: immediately after committing a valid placement and calling Physics.SyncTransforms(), runs a same-frame probe (before FixedUpdate) and logs whether PhysX sees the new pose and vacated the old pose. Keep false during normal play.")]
        [SerializeField] private bool logSameFrameSyncVerification;

        // Component-owned runtime InputActions (preserves InputSystem_Actions.inputactions untouched).
        private InputAction selectAction;
        private InputAction rotateAction;
        private InputAction cancelAction;

        // Cached Player collider (CharacterController inherits from Collider) for placement ray exclusion.
        // Note: Player's CharacterController is STILL tested during OBB obstacle overlap validation so
        // objects cannot be placed intersecting the player's body.
        private Collider playerCollider;

        // Focused geometric & PhysX placement validator (reuses pre-allocated NonAlloc buffers).
        private PlacementValidator placementValidator;

        // Explicit interaction state references.
        // isHoldingObject is tracked explicitly alongside selectedObject because destroyed
        // UnityEngine.Object references compare equal to null; tracking this flag guarantees
        // Update() detects external destruction of selectedObject and cleans up previewRoot.
        private InteractableObject hoveredObject;
        private InteractableObject selectedObject;
        private bool isHoldingObject;
        private float candidateYawDegrees;

        // Active collider-free visual preview ghost state (destroyed cleanly on commit, cancel, or disable).
        private GameObject previewRoot;
        private MeshRenderer[] previewRenderers;
        private bool previewUsingValidMaterial;

        private bool isConfigurationValid;

        /// <summary>
        /// Gets the currently held <see cref="InteractableObject"/>, or <c>null</c> when not holding an object.
        /// </summary>
        public InteractableObject SelectedObject => selectedObject;

        /// <summary>
        /// Gets the currently hovered <see cref="InteractableObject"/>, or <c>null</c> when none is targeted.
        /// </summary>
        public InteractableObject HoveredObject => hoveredObject;

        /// <summary>
        /// Gets whether the player is currently holding an active object with a usable placement preview.
        /// </summary>
        public bool IsHoldingObject => isHoldingObject && selectedObject != null && HasUsablePreview();

        /// <summary>
        /// Unity lifecycle callback invoked once when the component is loaded (before Start).
        /// Sanitizes settings, validates required references, caches the Player's
        /// <see cref="CharacterController"/> collider, creates <see cref="PlacementValidator"/>,
        /// and constructs owned runtime <see cref="InputAction"/> instances (<c>E</c>, <c>R</c>, <c>Q</c>).
        /// </summary>
        private void Awake()
        {
            SanitizeSettings();
            isConfigurationValid = ValidateReferences();
            if (!isConfigurationValid)
            {
                return;
            }

            playerCollider = GetComponent<Collider>();
            placementValidator = new PlacementValidator();
            InitializeInputActions();
        }

        /// <summary>
        /// Unity lifecycle callback invoked once before the first Update frame.
        /// Synchronizes the HUD to the initial unlocked state.
        /// </summary>
        private void Start()
        {
            if (!isConfigurationValid)
            {
                return;
            }

            UpdateHud(InteractionVisualState.Unlocked, "Click to lock cursor");
        }

        /// <summary>
        /// Unity lifecycle callback invoked whenever the component becomes active and enabled.
        /// Enables owned keyboard InputActions only when configuration is valid.
        /// </summary>
        private void OnEnable()
        {
            if (!isConfigurationValid)
            {
                return;
            }

            selectAction?.Enable();
            rotateAction?.Enable();
            cancelAction?.Enable();
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component is disabled or before destruction.
        /// Disables owned InputActions, safely cancels active holding (destroying any preview ghost),
        /// and clears highlights without modifying <see cref="Cursor.lockState"/>.
        /// </summary>
        private void OnDisable()
        {
            selectAction?.Disable();
            rotateAction?.Disable();
            cancelAction?.Disable();

            ResetInteractionState("Click to lock cursor");
        }

        /// <summary>
        /// Unity lifecycle callback invoked once when the component or GameObject is destroyed
        /// (including when exiting Play Mode). Destroys any active preview ghost, restores highlights,
        /// and disposes all owned runtime <see cref="InputAction"/> instances cleanly.
        /// </summary>
        private void OnDestroy()
        {
            CancelHolding();
            ClearHover();

            selectAction?.Dispose();
            rotateAction?.Dispose();
            cancelAction?.Dispose();

            selectAction = null;
            rotateAction = null;
            cancelAction = null;
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the application window, Editor Game View, or
        /// browser tab gains or loses focus.
        /// Immediately cancels active holding and clears highlights on focus loss so no preview
        /// ghost or highlight lingers while the user is outside the game view.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetInteractionState("Click to lock cursor");
            }
        }

        /// <summary>
        /// Editor-only callback invoked when serialized Inspector values are modified.
        /// Keeps reach, rotation step, and tint strengths within safe numeric bounds.
        /// </summary>
        private void OnValidate()
        {
            SanitizeSettings();
        }

        /// <summary>
        /// Unity per-frame lifecycle callback executed once per rendered frame (after
        /// <see cref="MouseLook"/> [<c>-10</c>] and <see cref="PlayerMovement"/> [<c>0</c>] via
        /// execution order <c>+10</c>).
        ///
        /// Deterministic Input Precedence &amp; State Machine:
        /// 1. Unlocked / Unfocused: immediately cancel holding, destroy ghost, clear hover, show unlocked prompt.
        /// 2. Holding (<see cref="selectedObject"/> != null):
        ///    - Priority 1: <c>Q</c> cancels holding cleanly (leaving original Transform untouched) and
        ///      refreshes hover without permitting same-frame pickup.
        ///    - Priority 2: <c>R</c> increments <see cref="candidateYawDegrees"/> by <c>rotationStepDegrees</c>
        ///      around world +Y before evaluating placement on the same frame.
        ///    - Evaluate candidate placement via <see cref="PlacementValidator"/> and update the ghost preview
        ///      (hidden in empty space, green when valid, red when invalid on a physical surface).
        ///    - Priority 3: <c>E</c> commits the placement atomically ONLY when <c>eval.IsValid</c>, calls
        ///      <see cref="Physics.SyncTransforms"/> once, cleans up the ghost, and exits without same-frame pickup.
        /// 3. Idle / Hovering (<see cref="selectedObject"/> == null):
        ///    - Cast center-screen ray against all solid layers; pick up on <c>E</c> (unless <c>Q</c> was also pressed),
        ///      immediately positioning the preview ghost while preventing same-frame confirmation.
        /// </summary>
        private void Update()
        {
            if (!isConfigurationValid || selectAction == null || rotateAction == null || cancelAction == null)
            {
                return;
            }

            // Read-only observation of MouseLook's cursor lock and window focus state.
            // PlayerInteraction never writes Cursor.lockState or reads Escape directly.
            bool isCursorLockedAndFocused =
                Application.isFocused && Cursor.lockState == CursorLockMode.Locked;

            if (!isCursorLockedAndFocused)
            {
                ResetInteractionState("Click to lock cursor");
                return;
            }

            // Read all edge-triggered inputs once per frame so holding a key never rapid-toggles state.
            bool cancelPressed = cancelAction.WasPressedThisFrame();
            bool rotatePressed = rotateAction.WasPressedThisFrame();
            bool interactPressed = selectAction.WasPressedThisFrame();

            // Guard against orphaned holding state: if selectedObject was externally destroyed
            // (so Unity's overloaded != null returns false), disabled, or if previewRoot was
            // externally destroyed, clean up immediately before returning to normal hover behavior.
            if (isHoldingObject || selectedObject != null || previewRoot != null)
            {
                if (selectedObject == null || !selectedObject.isActiveAndEnabled || !HasUsablePreview())
                {
                    CancelHolding();
                    EvaluateCenterScreenHover(allowPickupThisFrame: false);
                    return;
                }

                UpdateHoldingState(cancelPressed, rotatePressed, interactPressed);
                return;
            }

            // In Idle or Hovering state, cast the center-screen ray and allow E pickup
            // (cancellation Q takes precedence if both E and Q occur in the same frame).
            EvaluateCenterScreenHover(allowPickupThisFrame: interactPressed && !cancelPressed);
        }

        /// <summary>
        /// Executes the per-frame Holding state: cancellation precedence, Y-axis rotation,
        /// placement validation, ghost preview update, HUD update, and validated placement commit.
        /// Assumes <see cref="selectedObject"/> is active and <see cref="HasUsablePreview"/> is true.
        /// </summary>
        private void UpdateHoldingState(bool cancelPressed, bool rotatePressed, bool interactPressed)
        {
            // Priority 1: Q cancels manipulation without modifying the original object's Transform.
            if (cancelPressed)
            {
                CancelHolding();
                EvaluateCenterScreenHover(allowPickupThisFrame: false);
                return;
            }

            // Priority 2: R rotates the placement candidate cleanly around world +Y.
            if (rotatePressed && selectedObject.CanRotate)
            {
                candidateYawDegrees = Mathf.Repeat(candidateYawDegrees + rotationStepDegrees, 360f);
            }

            Ray centerRay = playerCamera.ViewportPointToRay(ViewportCenter);
            PlacementEvaluation eval = placementValidator.Evaluate(
                centerRay,
                selectedObject,
                candidateYawDegrees,
                maxInteractionDistance,
                raycastLayerMask,
                playerCollider);

            UpdatePreviewGhost(eval);

            // Priority 3: E commits placement ONLY when all validation constraints pass.
            if (interactPressed && eval.IsValid)
            {
                CommitValidPlacement(eval);
                // Refresh hover cleanly without allowing immediate same-frame re-pickup.
                EvaluateCenterScreenHover(allowPickupThisFrame: false);
                return;
            }

            UpdateHoldingHud(eval);
        }

        /// <summary>
        /// Casts a center-screen physics ray from <see cref="playerCamera"/> against all solid layers,
        /// updates hover highlighting on the closest unobstructed <see cref="InteractableObject"/>,
        /// and begins Holding manipulation if <paramref name="allowPickupThisFrame"/> is true.
        /// </summary>
        private void EvaluateCenterScreenHover(bool allowPickupThisFrame)
        {
            Ray centerRay = playerCamera.ViewportPointToRay(ViewportCenter);

            bool hasHit = Physics.Raycast(
                centerRay,
                out RaycastHit hit,
                maxInteractionDistance,
                raycastLayerMask,
                QueryTriggerInteraction.Ignore);

            InteractableObject target = null;
            if (hasHit && hit.collider != null)
            {
                InteractableObject candidate = hit.collider.GetComponentInParent<InteractableObject>();
                if (candidate != null && candidate.isActiveAndEnabled)
                {
                    target = candidate;
                }
            }

            if (target == null)
            {
                ClearHover();
                UpdateHud(InteractionVisualState.Idle, string.Empty);
                return;
            }

            if (allowPickupThisFrame && TryBeginHolding(target, centerRay))
            {
                return;
            }

            SetHoveredObject(target);
            UpdateHud(InteractionVisualState.Hovering, $"[E] Pick up {hoveredObject.DisplayName}");
        }

        /// <summary>
        /// Attempts to enter the Holding state for <paramref name="target"/>: constructs and validates
        /// the collider-free visual ghost preview before mutating holding state, preserves the original
        /// object visibly and stationary at its resting Transform, applies selected highlight tint,
        /// and immediately evaluates its initial pose without allowing placement confirmation on the
        /// pickup frame.
        /// </summary>
        /// <returns><c>true</c> if manipulation started with a usable preview; otherwise <c>false</c>.</returns>
        private bool TryBeginHolding(InteractableObject target, Ray currentAimRay)
        {
            if (target == null || !target.isActiveAndEnabled)
            {
                return false;
            }

            if (validPreviewMaterial == null || invalidPreviewMaterial == null)
            {
                Debug.LogError(
                    "[Module 3 - PlayerInteraction] Assign both 'Valid Preview Material' " +
                    "(M_Interaction_PreviewValid) and 'Invalid Preview Material' " +
                    "(M_Interaction_PreviewInvalid) in the Inspector before picking up objects.",
                    this);
                return false;
            }

            // Create and verify the collider-free preview BEFORE committing to Holding state so a
            // failed or empty preview creation never leaves PlayerInteraction in a broken state.
            DestroyPreviewGhost();
            GameObject createdPreview = target.CreatePlacementPreview(validPreviewMaterial, out MeshRenderer[] createdRenderers);
            if (createdPreview == null || createdRenderers == null || createdRenderers.Length == 0)
            {
                if (createdPreview != null)
                {
                    Destroy(createdPreview);
                }

                Debug.LogWarning(
                    $"[Module 3 - PlayerInteraction] Failed to create a usable placement preview for '{target.DisplayName}'. " +
                    "Verify that the object has at least one active MeshFilter and enabled MeshRenderer.",
                    this);
                return false;
            }

            if (hoveredObject != null && hoveredObject != target)
            {
                hoveredObject.ClearHighlight();
            }

            hoveredObject = null;
            selectedObject = target;
            isHoldingObject = true;
            previewRoot = createdPreview;
            previewRenderers = createdRenderers;
            previewUsingValidMaterial = true;

            selectedObject.ApplyHighlight(selectedTintColor, selectedTintStrength);

            // Start candidate yaw from the object's current authored world yaw so picking up does
            // not abruptly snap its orientation.
            candidateYawDegrees = Mathf.Repeat(selectedObject.transform.eulerAngles.y, 360f);

            // Immediately evaluate on the pickup frame so the ghost appears at the aimed pose
            // rather than flashing at the old pose for one frame—while strictly NOT confirming E.
            PlacementEvaluation initialEval = placementValidator.Evaluate(
                currentAimRay,
                selectedObject,
                candidateYawDegrees,
                maxInteractionDistance,
                raycastLayerMask,
                playerCollider);

            UpdatePreviewGhost(initialEval);
            UpdateHoldingHud(initialEval);
            return true;
        }

        /// <summary>
        /// Pushes the active Holding prompt and valid/invalid crosshair state to <see cref="interactionHUD"/>.
        /// </summary>
        private void UpdateHoldingHud(PlacementEvaluation eval)
        {
            if (eval.IsValid)
            {
                string rotateHint = selectedObject.CanRotate ? "  [R] Rotate" : string.Empty;
                UpdateHud(
                    InteractionVisualState.ValidPlacement,
                    $"{selectedObject.DisplayName}  |  [E] Place{rotateHint}  [Q] Cancel");
            }
            else
            {
                string reasonSuffix = string.IsNullOrEmpty(eval.StatusReason)
                    ? string.Empty
                    : $" ({eval.StatusReason})";
                string rotateHint = selectedObject.CanRotate ? "  [R] Rotate" : string.Empty;
                UpdateHud(
                    InteractionVisualState.InvalidPlacement,
                    $"{selectedObject.DisplayName}{reasonSuffix}  | {rotateHint}  [Q] Cancel".Replace("  |   ", "  |  "));
            }
        }

        /// <summary>
        /// Commits a validated placement atomically to <see cref="selectedObject"/>, calls
        /// <see cref="Physics.SyncTransforms"/> once (required because <c>m_AutoSyncTransforms = 0</c>),
        /// optionally runs the controlled <c>TC-5.6-07a</c> same-frame synchronization probe, and
        /// cleans up the preview ghost and highlight state.
        /// </summary>
        private void CommitValidPlacement(PlacementEvaluation evaluation)
        {
            InteractableObject placedObject = selectedObject;
            Vector3 oldPosition = placedObject.transform.position;
            Quaternion oldRotation = placedObject.transform.rotation;

            // Capture probe centers prior to moving if TC-5.6-07a diagnostic is enabled.
            bool runDiagnostic = logSameFrameSyncVerification && placedObject.LocalBoxColliders.Count > 0;
            Vector3 oldProbeCenter = Vector3.zero;
            Vector3 newProbeCenter = Vector3.zero;
            float minNonOverlapDistance = 0f;

            if (runDiagnostic)
            {
                InteractableObject.LocalBoxColliderInfo primaryBox = placedObject.LocalBoxColliders[0];
                oldProbeCenter = oldPosition + (oldRotation * primaryBox.RelativeCenter);
                newProbeCenter = evaluation.CandidatePosition + (evaluation.CandidateRotation * primaryBox.RelativeCenter);
                minNonOverlapDistance = Mathf.Max(primaryBox.Size.x, primaryBox.Size.z) + 0.02f;
            }

            // 1. Atomic Transform update (only place in Stage C.1 where a furniture Transform changes).
            placedObject.transform.SetPositionAndRotation(
                evaluation.CandidatePosition,
                evaluation.CandidateRotation);

            // 2. Explicit single Physics.SyncTransforms() call because ProjectSettings/DynamicsManager
            //    disables Auto Sync Transforms (m_AutoSyncTransforms = 0). Without this call, PhysX
            //    would continue seeing the static BoxCollider at its old position until the next FixedUpdate.
            Physics.SyncTransforms();

            // 3. Optional controlled same-frame proof for TC-5.6-07a (executes in the exact same
            //    Update() call, strictly before Unity's next FixedUpdate physics step).
            if (runDiagnostic)
            {
                RunSameFrameSyncDiagnostic(placedObject, oldPosition, evaluation.CandidatePosition, oldProbeCenter, newProbeCenter, minNonOverlapDistance);
            }

            // 4. Clean up ghost and restore original material appearance cleanly.
            DestroyPreviewGhost();
            placedObject.ClearHighlight();
            selectedObject = null;
            isHoldingObject = false;
            candidateYawDegrees = 0f;
        }

        /// <summary>
        /// Controlled, opt-in diagnostic for <c>TC-5.6-07a</c> verifying synchronously within the
        /// same <c>Update()</c> frame (before <c>FixedUpdate</c>) that <see cref="Physics.SyncTransforms"/>
        /// updated PhysX's internal static broadphase to the new pose and vacated the old pose.
        /// </summary>
        private void RunSameFrameSyncDiagnostic(
            InteractableObject placedObject,
            Vector3 oldPosition,
            Vector3 newPosition,
            Vector3 oldProbeCenter,
            Vector3 newProbeCenter,
            float minNonOverlapDistance)
        {
            float horizontalSeparation = Vector2.Distance(
                new Vector2(oldProbeCenter.x, oldProbeCenter.z),
                new Vector2(newProbeCenter.x, newProbeCenter.z));
            bool posesAreDistinct = horizontalSeparation >= minNonOverlapDistance;

            // Cast short downward rays directly through the old and new collider centers in the same frame.
            const float probeAbove = 0.25f;
            const float probeLength = 0.35f;

            bool hitTargetAtNewPose = Physics.Raycast(
                new Ray(newProbeCenter + (Vector3.up * probeAbove), Vector3.down),
                out RaycastHit newHit,
                probeLength,
                raycastLayerMask,
                QueryTriggerInteraction.Ignore) && placedObject.OwnsCollider(newHit.collider);

            bool hitTargetAtOldPose = Physics.Raycast(
                new Ray(oldProbeCenter + (Vector3.up * probeAbove), Vector3.down),
                out RaycastHit oldHit,
                probeLength,
                raycastLayerMask,
                QueryTriggerInteraction.Ignore) && placedObject.OwnsCollider(oldHit.collider);

            string verdict = posesAreDistinct
                ? (hitTargetAtNewPose && !hitTargetAtOldPose ? "PASS" : "FAIL")
                : "INCONCLUSIVE (move object farther so old and new footprints do not overlap)";

            Debug.Log(
                $"[Module 3 - TC-5.6-07a Same-Frame Sync] Frame={Time.frameCount} | Object={placedObject.DisplayName} | " +
                $"OldPos={oldPosition:F3} -> NewPos={newPosition:F3} | Separation={horizontalSeparation:F3}m (MinDistinct={minNonOverlapDistance:F3}m) | " +
                $"SameFrameHitNew={hitTargetAtNewPose} | SameFrameHitOld={hitTargetAtOldPose} | Result={verdict}",
                this);
        }

        /// <summary>
        /// Synchronizes the collider-free visual preview ghost's visibility, pose, and valid/invalid
        /// shared preview material with <paramref name="evaluation"/>.
        /// </summary>
        private void UpdatePreviewGhost(PlacementEvaluation evaluation)
        {
            if (previewRoot == null)
            {
                return;
            }

            if (!evaluation.HasPreviewPose)
            {
                if (previewRoot.activeSelf)
                {
                    previewRoot.SetActive(false);
                }

                return;
            }

            if (!previewRoot.activeSelf)
            {
                previewRoot.SetActive(true);
            }

            previewRoot.transform.SetPositionAndRotation(
                evaluation.CandidatePosition,
                evaluation.CandidateRotation);

            if (evaluation.IsValid != previewUsingValidMaterial)
            {
                previewUsingValidMaterial = evaluation.IsValid;
                InteractableObject.ApplyPreviewMaterial(
                    previewRenderers,
                    previewUsingValidMaterial ? validPreviewMaterial : invalidPreviewMaterial);
            }
        }

        /// <summary>
        /// Cancels active manipulation cleanly: destroys the preview ghost, restores the original
        /// object's pre-highlight appearance (when still alive), and unconditionally clears all
        /// holding references without modifying the original Transform.
        /// </summary>
        private void CancelHolding()
        {
            DestroyPreviewGhost();

            if (selectedObject != null)
            {
                selectedObject.ClearHighlight();
            }

            selectedObject = null;
            isHoldingObject = false;
            candidateYawDegrees = 0f;
        }

        /// <summary>
        /// Returns <c>true</c> only when the preview root exists and at least one live preview
        /// <see cref="MeshRenderer"/> remains intact. Note that temporarily hiding the preview in
        /// empty air (<c>SetActive(false)</c>) keeps both references non-null and usable.
        /// </summary>
        private bool HasUsablePreview()
        {
            if (previewRoot == null || previewRenderers == null || previewRenderers.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < previewRenderers.Length; i++)
            {
                if (previewRenderers[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Destroys the temporary visual preview GameObject if one exists and clears all preview references.
        /// </summary>
        private void DestroyPreviewGhost()
        {
            if (previewRoot != null)
            {
                Destroy(previewRoot);
            }

            previewRoot = null;
            previewRenderers = null;
            previewUsingValidMaterial = false;
        }

        /// <summary>
        /// Transitions <see cref="hoveredObject"/> to <paramref name="target"/>, clearing the
        /// previous hovered object's highlight before applying the hover tint to the new target.
        /// </summary>
        private void SetHoveredObject(InteractableObject target)
        {
            if (hoveredObject == target)
            {
                return;
            }

            ClearHover();

            hoveredObject = target;
            hoveredObject.ApplyHighlight(hoverTintColor, hoverTintStrength);
        }

        /// <summary>
        /// Restores the hovered object's original appearance (when still alive) and unconditionally
        /// clears <see cref="hoveredObject"/>.
        /// </summary>
        private void ClearHover()
        {
            if (hoveredObject != null)
            {
                hoveredObject.ClearHighlight();
            }

            hoveredObject = null;
        }

        /// <summary>
        /// Safely cancels active holding, clears hover highlight, and sets the HUD to Unlocked.
        /// </summary>
        private void ResetInteractionState(string unlockedPrompt)
        {
            CancelHolding();
            ClearHover();
            UpdateHud(InteractionVisualState.Unlocked, unlockedPrompt);
        }

        /// <summary>
        /// Pushes visual state updates to <see cref="interactionHUD"/> if wired.
        /// </summary>
        private void UpdateHud(InteractionVisualState state, string promptMessage)
        {
            if (interactionHUD != null)
            {
                interactionHUD.UpdateDisplay(state, promptMessage);
            }
        }

        /// <summary>
        /// Constructs the component-owned keyboard <see cref="InputAction"/> instances:
        /// - Select / Confirm: <c>&lt;Keyboard&gt;/e</c> (Button)
        /// - Rotate: <c>&lt;Keyboard&gt;/r</c> (Button)
        /// - Cancel: <c>&lt;Keyboard&gt;/q</c> (Button)
        /// </summary>
        private void InitializeInputActions()
        {
            selectAction = new InputAction(
                name: "InteractSelectOrPlace",
                type: InputActionType.Button,
                binding: "<Keyboard>/e");

            rotateAction = new InputAction(
                name: "InteractRotate",
                type: InputActionType.Button,
                binding: "<Keyboard>/r");

            cancelAction = new InputAction(
                name: "InteractCancel",
                type: InputActionType.Button,
                binding: "<Keyboard>/q");
        }

        /// <summary>
        /// Clamps serialized Inspector settings into safe runtime ranges.
        /// </summary>
        private void SanitizeSettings()
        {
            if (maxInteractionDistance < MinInteractionDistanceMeters)
            {
                maxInteractionDistance = MinInteractionDistanceMeters;
            }

            rotationStepDegrees = Mathf.Clamp(rotationStepDegrees, MinRotationStepDegrees, MaxRotationStepDegrees);
            hoverTintStrength = Mathf.Clamp01(hoverTintStrength);
            selectedTintStrength = Mathf.Clamp01(selectedTintStrength);
        }

        /// <summary>
        /// Verifies required references once in <see cref="Awake"/>. Logs clear errors/warnings
        /// without throwing per-frame exceptions.
        /// </summary>
        private bool ValidateReferences()
        {
            if (playerCamera == null)
            {
                Debug.LogError(
                    "[Module 3 - PlayerInteraction] 'Player Camera' is not assigned on Player. " +
                    "Assign the child 'Main Camera' component in the Inspector to enable raycast interaction.",
                    this);
                return false;
            }

            if (interactionHUD == null)
            {
                Debug.LogWarning(
                    "[Module 3 - PlayerInteraction] 'Interaction HUD' is not assigned. " +
                    "Raycast interaction will still function, but crosshair/prompt feedback will not update.",
                    this);
            }

            if (validPreviewMaterial == null || invalidPreviewMaterial == null)
            {
                Debug.LogWarning(
                    "[Module 3 - PlayerInteraction] Assign both 'Valid Preview Material' and " +
                    "'Invalid Preview Material' in the Inspector to enable Stage C placement previews.",
                    this);
            }

            return true;
        }
    }
}
