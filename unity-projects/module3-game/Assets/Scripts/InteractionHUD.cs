using UnityEngine;
using UnityEngine.UI;

namespace Prethesis.Module3
{
    /// <summary>
    /// High-level visual states rendered by <see cref="InteractionHUD"/> across Stages B and C
    /// (hover feedback, selection, and validated placement preview states).
    /// </summary>
    public enum InteractionVisualState
    {
        /// <summary>Cursor is unlocked or application focus is lost; raycast interaction is inactive.</summary>
        Unlocked,

        /// <summary>Cursor is locked and focused, but no interactive object is currently targeted or held.</summary>
        Idle,

        /// <summary>Center-screen raycast is targeting an unobstructed <see cref="InteractableObject"/> within range.</summary>
        Hovering,

        /// <summary>An <see cref="InteractableObject"/> is selected without active placement manipulation.</summary>
        Selected,

        /// <summary>Holding an object with a valid placement candidate ready to confirm with E.</summary>
        ValidPlacement,

        /// <summary>Holding an object whose current aim target or candidate pose is invalid (blocked/unsupported).</summary>
        InvalidPlacement
    }

    /// <summary>
    /// Lightweight, display-only uGUI HUD controller for Module 3 (Web Games).
    /// Updates the center-screen crosshair tint and contextual text prompt pushed by
    /// <see cref="PlayerInteraction"/>.
    ///
    /// Architectural Scope (Phase 5 - Task 5.6 - Stages B &amp; C.1):
    /// - Preserves all accepted Stage B Inspector references and crosshair colors unchanged.
    /// - Extends crosshair color feedback with green (<see cref="InteractionVisualState.ValidPlacement"/>)
    ///   and red (<see cref="InteractionVisualState.InvalidPlacement"/>) placement states.
    /// - Strictly non-interactive (display-only): requires no <c>EventSystem</c>, no
    ///   <c>GraphicRaycaster</c>, and no clickable UI buttons.
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractionHUD : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Center-screen crosshair Image (uGUI).")]
        [SerializeField] private Image crosshairImage;

        [Tooltip("Contextual prompt Text (uGUI Legacy Text using built-in LegacyRuntime.ttf).")]
        [SerializeField] private Text promptText;

        [Tooltip("Optional parent container GameObject (such as a dark backing panel) hidden when prompt text is empty.")]
        [SerializeField] private GameObject promptContainer;

        [Header("Crosshair State Colors")]
        [Tooltip("Crosshair tint when cursor is unlocked or the window lacks focus.")]
        [SerializeField] private Color unlockedCrosshairColor = new Color(0.75f, 0.75f, 0.75f, 0.45f);

        [Tooltip("Default crosshair tint while cursor is locked and nothing interactive is targeted.")]
        [SerializeField] private Color idleCrosshairColor = new Color(1.0f, 1.0f, 1.0f, 0.85f);

        [Tooltip("Crosshair tint when aiming at an unobstructed InteractableObject within reach.")]
        [SerializeField] private Color hoverCrosshairColor = new Color(0.30f, 0.82f, 1.0f, 1.0f);

        [Tooltip("Crosshair tint while an InteractableObject is selected without active placement preview.")]
        [SerializeField] private Color selectedCrosshairColor = new Color(1.0f, 0.80f, 0.25f, 1.0f);

        [Tooltip("Crosshair tint while holding an object at a valid candidate placement pose.")]
        [SerializeField] private Color validPlacementCrosshairColor = new Color(0.20f, 0.85f, 0.45f, 1.0f);

        [Tooltip("Crosshair tint while holding an object over an invalid or unsupported placement target.")]
        [SerializeField] private Color invalidPlacementCrosshairColor = new Color(0.95f, 0.25f, 0.25f, 1.0f);

        // Cached last applied UI values so UpdateDisplay() avoids dirtying uGUI Canvas meshes
        // every frame when neither the visual state nor prompt string changed.
        private bool hasInitializedDisplay;
        private InteractionVisualState lastState;
        private string lastPromptMessage = string.Empty;

        /// <summary>
        /// Unity lifecycle callback invoked once when the component is loaded.
        /// Validates assigned uGUI references and ensures display-only graphics never intercept
        /// pointer raycasts.
        /// </summary>
        private void Awake()
        {
            if (crosshairImage == null)
            {
                Debug.LogWarning(
                    "[Module 3 - InteractionHUD] 'Crosshair Image' is not assigned. " +
                    "Crosshair feedback will be skipped until assigned in the Inspector.",
                    this);
            }
            else
            {
                crosshairImage.raycastTarget = false;
            }

            if (promptText == null)
            {
                Debug.LogWarning(
                    "[Module 3 - InteractionHUD] 'Prompt Text' is not assigned. " +
                    "Contextual interaction prompts will be skipped until assigned in the Inspector.",
                    this);
            }
            else
            {
                promptText.raycastTarget = false;
            }

            // Initialize cleanly to the Unlocked state until PlayerInteraction pushes its first update.
            UpdateDisplay(InteractionVisualState.Unlocked, string.Empty);
        }

        /// <summary>
        /// Updates the crosshair color and contextual prompt message for the current interaction state.
        /// </summary>
        public void UpdateDisplay(InteractionVisualState state, string promptMessage)
        {
            string normalizedMessage = promptMessage ?? string.Empty;

            if (hasInitializedDisplay &&
                state == lastState &&
                string.Equals(normalizedMessage, lastPromptMessage, System.StringComparison.Ordinal))
            {
                return;
            }

            hasInitializedDisplay = true;
            lastState = state;
            lastPromptMessage = normalizedMessage;

            if (crosshairImage != null)
            {
                crosshairImage.color = ResolveCrosshairColor(state);
            }

            bool hasMessage = normalizedMessage.Length > 0;

            if (promptText != null)
            {
                promptText.text = normalizedMessage;

                if (promptContainer == null)
                {
                    promptText.gameObject.SetActive(hasMessage);
                }
            }

            if (promptContainer != null)
            {
                promptContainer.SetActive(hasMessage);
            }
        }

        /// <summary>
        /// Maps an <see cref="InteractionVisualState"/> to its configured Inspector crosshair color.
        /// </summary>
        private Color ResolveCrosshairColor(InteractionVisualState state)
        {
            switch (state)
            {
                case InteractionVisualState.Hovering:
                    return hoverCrosshairColor;
                case InteractionVisualState.Selected:
                    return selectedCrosshairColor;
                case InteractionVisualState.ValidPlacement:
                    return validPlacementCrosshairColor;
                case InteractionVisualState.InvalidPlacement:
                    return invalidPlacementCrosshairColor;
                case InteractionVisualState.Idle:
                    return idleCrosshairColor;
                case InteractionVisualState.Unlocked:
                default:
                    return unlockedCrosshairColor;
            }
        }
    }
}
