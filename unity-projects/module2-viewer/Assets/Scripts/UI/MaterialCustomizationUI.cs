using System;
using System.Collections.Generic;
using Prethesis.Module2.Materials;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Prethesis.Module2.UI
{
    /// <summary>
    /// Binds one uGUI preset button to a preset index on <see cref="MaterialCustomizationController"/>.
    /// </summary>
    [Serializable]
    public struct ColorPresetButtonBinding
    {
        [Tooltip("Zero-based preset index matching MaterialCustomizationController.colorPresets.")]
        public int PresetIndex;

        [Tooltip("Clickable uGUI Button representing this color preset.")]
        public Button Button;

        [Tooltip("Optional Image displaying the color swatch preview.")]
        public Image SwatchImage;

        [Tooltip("Optional Outline on the button used to highlight the selected preset.")]
        public Outline SelectionOutline;

        [Tooltip("Optional Text displaying the preset label.")]
        public Text LabelText;

        [Tooltip("Optional non-color text badge (e.g., 'Active' or '*') shown only when selected.")]
        public GameObject SelectedBadge;
    }

    /// <summary>
    /// Event-driven uGUI controller for the Module 2 chassis color customization panel (FR-M2-04).
    ///
    /// Design:
    /// - Connects uGUI Button.onClick events directly to MaterialCustomizationController.ApplyPreset().
    /// - Subscribes to MaterialCustomizationController.OnPresetChanged to update visual and
    ///   non-color selected-state indicators (accent border, label contrast, active text readout,
    ///   and optional badge).
    /// - Performs zero per-frame Update() work and cleans up runtime listeners in OnDisable().
    /// </summary>
    [DisallowMultipleComponent]
    public class MaterialCustomizationUI : MonoBehaviour
    {
        [Header("Controller Reference")]
        [Tooltip("Reference to the MaterialCustomizationController in Module2Scene.")]
        [SerializeField] private MaterialCustomizationController customizationController;

        [Header("Preset Buttons")]
        [Tooltip("Ordered bindings for the five chassis color preset buttons.")]
        [SerializeField] private ColorPresetButtonBinding[] presetButtons;

        [Header("Status Readout")]
        [Tooltip("Optional Text showing the currently selected preset name (accessible non-color feedback).")]
        [SerializeField] private Text selectedPresetLabel;

        [Header("Visual Feedback Palette (DESIGN.md)")]
        [SerializeField] private Color selectedAccentColor = new Color32(0x38, 0xC6, 0xD9, 0xFF);   // #38C6D9 Scan Cyan
        [SerializeField] private Color unselectedBorderColor = new Color32(0x26, 0x38, 0x56, 0xFF); // #263856 Border Default
        [SerializeField] private Color selectedTextColor = new Color32(0xE6, 0xED, 0xF7, 0xFF);     // #E6EDF7 Text Primary
        [SerializeField] private Color unselectedTextColor = new Color32(0xA9, 0xB6, 0xCB, 0xFF);   // #A9B6CB Text Secondary

        private readonly List<(Button button, UnityAction callback)> registeredListeners =
            new List<(Button button, UnityAction callback)>();

        private bool isBound;
        private bool hasLoggedMissingControllerError;
        private bool hasLoggedBindingDiagnostic;

        /// <summary>
        /// Subscribes UI button click handlers and controller state notifications.
        /// </summary>
        private void OnEnable()
        {
            BindListeners();
            InitializeButtonVisualsFromPresets();
            RefreshInteractabilityAndVisuals();
        }

        /// <summary>
        /// Refreshes initial UI state after Start(). Because Unity does not guarantee relative
        /// Start() order between unrelated MonoBehaviours, both Start() and OnInitializationStateChanged
        /// synchronize button interactability and selected visuals.
        /// </summary>
        private void Start()
        {
            InitializeButtonVisualsFromPresets();
            RefreshInteractabilityAndVisuals();
        }

        /// <summary>
        /// Unsubscribes all runtime listeners cleanly to avoid duplicate handlers or stale references.
        /// </summary>
        private void OnDisable()
        {
            UnbindListeners();
        }

        private void BindListeners()
        {
            if (isBound)
            {
                return;
            }

            if (customizationController == null)
            {
                DisableAllConfiguredButtons();

                if (!hasLoggedMissingControllerError)
                {
                    Debug.LogError(
                        "[MaterialCustomizationUI] Missing 'Customization Controller' reference. " +
                        "Assign MaterialCustomizationController in the Inspector.",
                        this);
                    hasLoggedMissingControllerError = true;
                }

                return;
            }

            customizationController.OnPresetChanged += HandlePresetChanged;
            customizationController.OnInitializationStateChanged += HandleInitializationStateChanged;

            if (presetButtons == null || presetButtons.Length == 0)
            {
                LogBindingDiagnosticOnce(
                    "[MaterialCustomizationUI] 'Preset Buttons' list is empty. Assign the preset button bindings in the Inspector.");
            }
            else
            {
                var seenPresetIndices = new HashSet<int>();
                var seenButtons = new HashSet<Button>();
                int presetCount = customizationController.PresetCount;

                for (int i = 0; i < presetButtons.Length; i++)
                {
                    ColorPresetButtonBinding binding = presetButtons[i];
                    if (binding.Button == null)
                    {
                        LogBindingDiagnosticOnce(
                            $"[MaterialCustomizationUI] PresetButtons[{i}] has a null Button reference.");
                        continue;
                    }

                    if (!seenButtons.Add(binding.Button))
                    {
                        LogBindingDiagnosticOnce(
                            $"[MaterialCustomizationUI] Duplicate Button reference '{binding.Button.name}' found in PresetButtons[{i}]. Duplicate binding ignored.");
                        continue;
                    }

                    if (binding.PresetIndex < 0 || binding.PresetIndex >= presetCount)
                    {
                        LogBindingDiagnosticOnce(
                            $"[MaterialCustomizationUI] PresetButtons[{i}] has out-of-range PresetIndex {binding.PresetIndex} (valid: 0..{presetCount - 1}).");
                        binding.Button.interactable = false;
                        continue;
                    }

                    if (!seenPresetIndices.Add(binding.PresetIndex))
                    {
                        LogBindingDiagnosticOnce(
                            $"[MaterialCustomizationUI] Duplicate PresetIndex {binding.PresetIndex} found in PresetButtons[{i}]. Duplicate binding ignored.");
                        binding.Button.interactable = false;
                        continue;
                    }

                    int capturedIndex = binding.PresetIndex;
                    UnityAction callback = () => OnPresetButtonClicked(capturedIndex);
                    binding.Button.onClick.AddListener(callback);
                    registeredListeners.Add((binding.Button, callback));
                }

                if (presetCount > 0 && seenPresetIndices.Count < presetCount)
                {
                    LogBindingDiagnosticOnce(
                        $"[MaterialCustomizationUI] Incomplete preset coverage: bound {seenPresetIndices.Count}/{presetCount} configured presets.");
                }
            }

            isBound = true;
        }

        private void UnbindListeners()
        {
            if (!isBound)
            {
                return;
            }

            if (customizationController != null)
            {
                customizationController.OnPresetChanged -= HandlePresetChanged;
                customizationController.OnInitializationStateChanged -= HandleInitializationStateChanged;
            }

            for (int i = 0; i < registeredListeners.Count; i++)
            {
                var entry = registeredListeners[i];
                if (entry.button != null)
                {
                    entry.button.onClick.RemoveListener(entry.callback);
                }
            }

            registeredListeners.Clear();
            isBound = false;
        }

        private void OnPresetButtonClicked(int presetIndex)
        {
            if (customizationController == null || !customizationController.IsInitialized)
            {
                return;
            }

            customizationController.ApplyPreset(presetIndex);
        }

        private void HandlePresetChanged(int activeIndex)
        {
            RefreshInteractabilityAndVisuals();
        }

        private void HandleInitializationStateChanged(bool isAvailable)
        {
            RefreshInteractabilityAndVisuals();
        }

        private void RefreshInteractabilityAndVisuals()
        {
            bool isAvailable = customizationController != null && customizationController.IsInitialized;

            if (!isAvailable)
            {
                DisableAllConfiguredButtons();
            }
            else
            {
                for (int i = 0; i < registeredListeners.Count; i++)
                {
                    Button btn = registeredListeners[i].button;
                    if (btn != null)
                    {
                        btn.interactable = true;
                    }
                }
            }

            int activeIndex = isAvailable ? customizationController.ActivePresetIndex : -1;
            RefreshSelectionVisuals(activeIndex, isAvailable);
        }

        private void DisableAllConfiguredButtons()
        {
            if (presetButtons == null)
            {
                return;
            }

            for (int i = 0; i < presetButtons.Length; i++)
            {
                if (presetButtons[i].Button != null)
                {
                    presetButtons[i].Button.interactable = false;
                }
            }
        }

        /// <summary>
        /// Populates button swatch colors and labels from the controller's configured presets
        /// so the Inspector presets remain the single source of truth.
        /// </summary>
        private void InitializeButtonVisualsFromPresets()
        {
            if (customizationController == null || presetButtons == null)
            {
                return;
            }

            for (int i = 0; i < presetButtons.Length; i++)
            {
                ColorPresetButtonBinding binding = presetButtons[i];
                if (!customizationController.TryGetPreset(binding.PresetIndex, out ChassisColorPreset preset))
                {
                    continue;
                }

                if (binding.SwatchImage != null)
                {
                    binding.SwatchImage.color = new Color(
                        preset.SwatchColor.r,
                        preset.SwatchColor.g,
                        preset.SwatchColor.b,
                        1f);
                }

                if (binding.LabelText != null)
                {
                    binding.LabelText.text = preset.DisplayName;
                }
            }
        }

        /// <summary>
        /// Updates visual (cyan outline, label contrast) and non-color (status text, optional badge)
        /// indicators to highlight <paramref name="activeIndex"/>.
        /// </summary>
        private void RefreshSelectionVisuals(int activeIndex, bool isAvailable)
        {
            if (presetButtons != null)
            {
                for (int i = 0; i < presetButtons.Length; i++)
                {
                    ColorPresetButtonBinding binding = presetButtons[i];
                    bool isSelected = isAvailable && binding.PresetIndex == activeIndex;

                    if (binding.SelectionOutline != null)
                    {
                        binding.SelectionOutline.effectColor = isSelected ? selectedAccentColor : unselectedBorderColor;
                        binding.SelectionOutline.effectDistance = isSelected ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
                    }

                    if (binding.LabelText != null)
                    {
                        binding.LabelText.color = isSelected ? selectedTextColor : unselectedTextColor;
                        binding.LabelText.fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal;
                    }

                    if (binding.SelectedBadge != null)
                    {
                        binding.SelectedBadge.SetActive(isSelected);
                    }
                }
            }

            if (selectedPresetLabel != null)
            {
                if (isAvailable &&
                    customizationController != null &&
                    customizationController.TryGetPreset(activeIndex, out ChassisColorPreset activePreset))
                {
                    selectedPresetLabel.text = $"Active: {activePreset.DisplayName}";
                }
                else
                {
                    selectedPresetLabel.text = "Active: Unavailable";
                }
            }
        }

        private void LogBindingDiagnosticOnce(string message)
        {
            if (!hasLoggedBindingDiagnostic)
            {
                Debug.LogWarning(message, this);
                hasLoggedBindingDiagnostic = true;
            }
        }
    }
}
