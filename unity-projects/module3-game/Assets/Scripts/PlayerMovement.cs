using UnityEngine;
using UnityEngine.InputSystem;

namespace Prethesis.Module3
{
    /// <summary>
    /// Handles first-person horizontal WASD character locomotion and explicit vertical gravity/grounding
    /// for Module 3 (Web Games) using Unity's <see cref="CharacterController"/> and New Input System.
    ///
    /// Architectural Scope (Phase 5 - Task 5.3):
    /// - Translates the Player GameObject horizontally relative to its current yaw orientation
    ///   (<see cref="Transform.forward"/> and <see cref="Transform.right"/>) so that future
    ///   mouse-look yaw rotation (Task 5.4) works without modifying this movement controller.
    /// - Integrates vertical gravitational acceleration using <see cref="Physics.gravity"/> and
    ///   maintains stable floor grounding through a single <see cref="CharacterController.Move"/>
    ///   call per frame.
    /// - Intentionally excludes mouse-look rotation, pointer lock, jumping, crouching, sprinting,
    ///   and Rigidbody physics.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        // Small constant downward velocity (in meters per second) applied while the controller is
        // grounded. Setting verticalVelocity to 0 while standing on the floor can cause
        // CharacterController.isGrounded to flicker between true and false on subsequent frames,
        // because CharacterController only refreshes its ground contact state during Move().
        // Holding a small negative value (-2 m/s) keeps the capsule firmly seated on the Floor
        // collider without accumulating an arbitrarily large downward velocity over time.
        private const float GroundedVerticalVelocity = -2f;

        [Header("Movement Settings")]
        [Tooltip("Horizontal walking speed in meters per second.")]
        [SerializeField, Min(0f)] private float moveSpeed = 2.0f;

        // Cached CharacterController reference populated once in Awake() to avoid repeated
        // GetComponent<CharacterController>() lookups every frame during Update().
        private CharacterController characterController;

        // Dedicated, component-owned InputAction created at runtime for keyboard-only WASD input.
        // Using a self-contained InputAction preserves the project's InputSystem_Actions.inputactions
        // asset untouched while keeping Task 5.3 minimal and independent of the legacy Input Manager.
        private InputAction moveAction;

        // Current vertical velocity component along world Y in meters per second.
        // Negative values move the Player downward under gravity.
        private float verticalVelocity;

        /// <summary>
        /// Unity lifecycle callback invoked once when the component instance is loaded (before Start).
        /// Caches the required <see cref="CharacterController"/> component and constructs the owned
        /// keyboard WASD <see cref="InputAction"/> once for the lifetime of this component.
        ///
        /// Inputs: None.
        /// Outputs: None.
        /// Side effects: Populates <see cref="characterController"/> and allocates <see cref="moveAction"/>.
        /// </summary>
        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            InitializeMoveAction();
        }

        /// <summary>
        /// Unity lifecycle callback invoked whenever the component becomes active and enabled.
        /// Enables the owned <see cref="moveAction"/> so Unity's Input System begins polling
        /// WASD keyboard state for this component.
        /// </summary>
        private void OnEnable()
        {
            moveAction?.Enable();
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component is disabled or before destruction.
        /// Disables the owned <see cref="moveAction"/> so inactive players stop listening for input,
        /// and resets <see cref="verticalVelocity"/> so stale falling speed does not carry over if
        /// the component is later re-enabled.
        /// </summary>
        private void OnDisable()
        {
            moveAction?.Disable();
            verticalVelocity = 0f;
        }

        /// <summary>
        /// Unity lifecycle callback invoked once when the GameObject or component is destroyed
        /// (including when exiting Play Mode). Disposes the runtime-created <see cref="InputAction"/>
        /// to release native Input System resources cleanly.
        /// </summary>
        private void OnDestroy()
        {
            moveAction?.Dispose();
            moveAction = null;
        }

        /// <summary>
        /// Editor-only Unity callback invoked when serialized Inspector values are edited.
        /// Ensures <see cref="moveSpeed"/> cannot be set to a negative number via Inspector overrides.
        /// </summary>
        private void OnValidate()
        {
            if (moveSpeed < 0f)
            {
                moveSpeed = 0f;
            }
        }

        /// <summary>
        /// Unity per-frame lifecycle callback executed once per rendered frame.
        /// Reads WASD input, transforms it into a normalized world-space horizontal velocity,
        /// integrates vertical gravity and grounding, and executes a single collision-aware
        /// <see cref="CharacterController.Move"/> displacement scaled by <see cref="Time.deltaTime"/>.
        ///
        /// Why CharacterController.Move() instead of modifying transform.position directly:
        /// Directly assigning transform.position teleports the object without consulting Unity's
        /// physics engine, allowing the Player to walk straight through walls and floor colliders.
        /// CharacterController.Move() sweeps the Player's capsule volume through the physics world,
        /// resolving collisions smoothly along static BoxColliders (such as the room walls and floor)
        /// and reporting contact flags (such as CollisionFlags.Below for grounding).
        /// </summary>
        private void Update()
        {
            if (characterController == null || moveAction == null)
            {
                return;
            }

            // Time.deltaTime is the elapsed duration (in seconds) since the previous rendered frame.
            // Guarding against non-positive deltaTime (for example, when Time.timeScale == 0) avoids
            // issuing a zero-displacement Move() call that could clear CharacterController.isGrounded.
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            // 1. Compute horizontal velocity (meters/second) on the XZ ground plane from WASD input.
            Vector3 horizontalVelocity = ComputeHorizontalVelocity();

            // 2. Update vertical velocity (meters/second) from grounding state and Physics.gravity.y.
            // This runs unconditionally every frame so gravity works even when no movement keys are held.
            UpdateVerticalVelocity(deltaTime);

            // 3. Combine horizontal velocity and vertical velocity into one 3D velocity vector (m/s),
            // then multiply by deltaTime (s) to obtain frame displacement in meters:
            //     displacement (m) = velocity (m/s) * deltaTime (s)
            // Scaling by deltaTime makes movement speed frame-rate independent (e.g., 2.0 m/s at both
            // 30 FPS and 144 FPS).
            Vector3 totalVelocity = horizontalVelocity + (Vector3.up * verticalVelocity);
            Vector3 frameDisplacement = totalVelocity * deltaTime;

            // 4. Execute exactly one CharacterController.Move() call per Update() so horizontal
            // sliding and vertical grounding are resolved together in a single capsule sweep.
            CollisionFlags collisionFlags = characterController.Move(frameDisplacement);

            // 5. Immediately resolve post-Move vertical contacts:
            // - Upon landing (CollisionFlags.Below), clamp any accumulated falling speed back to the
            //   small grounding velocity so residual downward velocity does not linger after touchdown.
            // - Upon striking an overhead collider (CollisionFlags.Above), cancel any upward velocity.
            if ((collisionFlags & CollisionFlags.Below) != 0 && verticalVelocity < GroundedVerticalVelocity)
            {
                verticalVelocity = GroundedVerticalVelocity;
            }
            else if ((collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }
        }

        /// <summary>
        /// Creates the dedicated runtime <see cref="InputAction"/> with a keyboard-only
        /// <c>2DVector</c> composite binding mapping W/S to the Y axis and A/D to the X axis.
        ///
        /// Why movement input is represented as a <see cref="Vector2"/>:
        /// Planar locomotion has two independent orthogonal axes—lateral strafing (X: left/right)
        /// and longitudinal motion (Y: backward/forward). Representing both axes in one Vector2
        /// automatically cancels opposite key pairs (W+S -> Y = 0, A+D -> X = 0) and makes diagonal
        /// magnitude clamping straightforward.
        /// </summary>
        private void InitializeMoveAction()
        {
            moveAction = new InputAction(
                name: "Move",
                type: InputActionType.Value,
                expectedControlType: "Vector2");

            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
        }

        /// <summary>
        /// Reads the current WASD <see cref="Vector2"/> input, guarantees its magnitude does not
        /// exceed 1, projects it from Player local space into world space on the horizontal XZ plane,
        /// and scales it by <see cref="moveSpeed"/>.
        ///
        /// Inputs: Reads <see cref="moveAction"/>, <see cref="Transform.right"/>,
        ///         <see cref="Transform.forward"/>, and <see cref="moveSpeed"/>.
        /// Outputs: World-space horizontal velocity vector in meters per second (with Y = 0).
        /// </summary>
        private Vector3 ComputeHorizontalVelocity()
        {
            // Read local 2D movement input:
            //   x in [-1, +1] -> A (-1, left) to D (+1, right)
            //   y in [-1, +1] -> S (-1, backward) to W (+1, forward)
            Vector2 rawInput = moveAction.ReadValue<Vector2>();

            // Clamp input magnitude to at most 1.0 (diagonal normalization safeguard).
            // Without normalization, pressing W + D simultaneously produces (1, 1), whose Euclidean
            // length is sqrt(1^2 + 1^2) = sqrt(2) ~= 1.4142—moving 41.4% faster diagonally than
            // along cardinal directions. Although Unity's 2DVector composite defaults to
            // DigitalNormalized mode, clamping explicitly in code guarantees the speed bound
            // regardless of composite configuration and preserves zero input safely.
            Vector2 clampedInput = Vector2.ClampMagnitude(rawInput, 1f);

            // Convert local 2D input into a world-space direction using the Player's current yaw basis:
            // - transform.right   points along the Player's local +X axis in world space.
            // - transform.forward points along the Player's local +Z axis in world space.
            // Because this expression relies on the Player's local basis vectors rather than fixed
            // world axes (Vector3.right / Vector3.forward), rotating the Player around the Y axis
            // during Task 5.4 (mouse-look) will automatically steer WASD in the direction the Player faces.
            Vector3 worldDirection = (transform.right * clampedInput.x) + (transform.forward * clampedInput.y);

            // Flatten onto the horizontal XZ plane so horizontal locomotion never introduces
            // unintended vertical movement even if a future transform rotation had slight pitch/roll.
            worldDirection.y = 0f;

            if (worldDirection.sqrMagnitude > 1f)
            {
                worldDirection.Normalize();
            }

            // Convert unit/clamped direction into horizontal velocity (meters per second).
            return worldDirection * moveSpeed;
        }

        /// <summary>
        /// Updates <see cref="verticalVelocity"/> (meters per second) for the current frame.
        ///
        /// Inputs: <paramref name="deltaTime"/> — elapsed time since the previous frame in seconds.
        /// Outputs: None.
        /// Side effects: Updates <see cref="verticalVelocity"/> using <see cref="Physics.gravity"/>
        ///               when airborne or <see cref="GroundedVerticalVelocity"/> when grounded.
        /// </summary>
        private void UpdateVerticalVelocity(float deltaTime)
        {
            if (characterController.isGrounded)
            {
                // Maintain a small downward push while standing on the floor so ground contact
                // stays continuous across frames without letting verticalVelocity grow unbounded.
                verticalVelocity = GroundedVerticalVelocity;
            }
            else
            {
                // CharacterController.Move() does not apply gravity automatically.
                // Integrate downward gravitational acceleration using semi-implicit Euler integration:
                //     v_y(t + dt) = v_y(t) + g_y * dt
                // where Physics.gravity.y is the project's vertical gravity (-9.81 m/s^2 by default).
                verticalVelocity += Physics.gravity.y * deltaTime;
            }
        }
    }
}
