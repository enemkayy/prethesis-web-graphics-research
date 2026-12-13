using System;
using System.Collections.Generic;
using Prethesis.Module2.CameraControls;
using Prethesis.Module2.Materials;
using Prethesis.Module2.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Prethesis.Module2.Editor
{
    /// <summary>
    /// Additive, deterministic, Undo-aware Unity Editor setup helper for Task 4.5 (FR-M2-04).
    ///
    /// Unlike Module2SceneSetup.cs (which regenerates Module2Scene.unity from scratch), this tool
    /// ONLY adds the material customization manager, uGUI panel, and compatible EventSystem to the
    /// already-accepted Module2Scene while preserving ProductRoot, Main Camera, OrbitCameraController,
    /// lighting, materials, textures, and shaders completely untouched.
    /// </summary>
    public static class Module2CustomizationSetup
    {
        private const string ExpectedScenePath = "Assets/Scenes/Module2Scene.unity";
        private const string ChassisMaterialPath = "Assets/Materials/Module2/M_ChassisShell.mat";
        private const int ExpectedChassisSlotCount = 8;
        private const int ExpectedPresetCount = 5;

        private const string ManagerObjectName = "MaterialCustomizationManager";
        private const string CanvasObjectName = "CustomizationCanvas";
        private const string PanelObjectName = "CustomizationPanel";
        private const string EventSystemObjectName = "EventSystem";

        // Refined center-left panel layout constants (1920x1080 reference resolution)
        // Vertical budget: 36 (padding) + 30 (title) + 22 (status) + 200 (5*40 buttons) + 24 (hint) + 56 (7*8 gaps) = 368 <= 380.
        // Horizontal button budget (inner width 320 - 36 = 284): 24 (padding) + 24 (swatch) + 164 (label) + 48 (badge) + 20 (2*10 gaps) = 280 <= 284.
        private static readonly Vector2 PanelAnchorCenterLeft = new Vector2(0f, 0.5f);
        private static readonly Vector2 PanelAnchoredPosition = new Vector2(32f, 0f);
        private static readonly Vector2 PanelSize = new Vector2(320f, 380f);
        private const int PanelPadding = 18;
        private const float PanelVerticalSpacing = 8f;

        private const float TitleHeight = 30f;
        private const int TitleFontSize = 22;
        private const float ActiveStatusHeight = 22f;
        private const int ActiveStatusFontSize = 14;
        private const float PresetButtonHeight = 40f;
        private const int ButtonHorizontalPadding = 12;
        private const int ButtonVerticalPadding = 8;
        private const float ButtonHorizontalSpacing = 10f;
        private static readonly Vector2 SwatchSize = new Vector2(24f, 24f);
        private static readonly Vector2 PresetLabelSize = new Vector2(164f, 24f);
        private const int PresetLabelFontSize = 16;
        private static readonly Vector2 SelectedBadgeSize = new Vector2(48f, 22f);
        private const int SelectedBadgeFontSize = 12;
        private const float HintHeight = 24f;
        private const int HintFontSize = 13;

        // DESIGN.md visual system colors
        private static readonly Color PanelBackgroundColor = new Color32(0x11, 0x1C, 0x30, 0xF2); // #111C30
        private static readonly Color PanelBorderColor = new Color32(0x26, 0x38, 0x56, 0xFF);     // #263856
        private static readonly Color ButtonSurfaceColor = new Color32(0x15, 0x23, 0x3B, 0xFF);   // #15233B
        private static readonly Color PrimaryTextColor = new Color32(0xE6, 0xED, 0xF7, 0xFF);     // #E6EDF7
        private static readonly Color SecondaryTextColor = new Color32(0xA9, 0xB6, 0xCB, 0xFF);   // #A9B6CB
        private static readonly Color SelectedAccentColor = new Color32(0x38, 0xC6, 0xD9, 0xFF);  // #38C6D9

        [MenuItem("Prethesis/Module 2/Setup Material Customization", priority = 50)]
        public static void SetupMaterialCustomization()
        {
            // 1. Preflight checks before creating or modifying any scene object.
            if (!RunPreflightValidation(
                    out Scene activeScene,
                    out Transform productRoot,
                    out Material chassisMaterial,
                    out Font uiFont,
                    out EventSystem reusableEventSystem,
                    out string preflightStatusMessage,
                    out bool alreadyComplete))
            {
                if (alreadyComplete)
                {
                    Debug.Log($"[Module2CustomizationSetup] {preflightStatusMessage}");
                    EditorUtility.DisplayDialog(
                        "Material Customization Already Configured",
                        preflightStatusMessage,
                        "OK");
                }
                else
                {
                    Debug.LogError($"[Module2CustomizationSetup] Setup aborted (no scene changes made):\n{preflightStatusMessage}");
                    EditorUtility.DisplayDialog(
                        "Material Customization Setup Blocked",
                        $"No scene objects were created or modified.\n\nReason:\n{preflightStatusMessage}",
                        "OK");
                }

                return;
            }

            // 2. Group all additive scene edits into a single Undo operation.
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Module 2 Material Customization");
            int undoGroup = Undo.GetCurrentGroup();

            var createdRootObjects = new List<GameObject>();

            try
            {
                // 2a. Create MaterialCustomizationManager and wire ProductRoot + M_ChassisShell.
                // Track each root immediately upon instantiation so exception rollback covers
                // partially constructed hierarchies, and call Undo.RegisterCreatedObjectUndo
                // AFTER building each root's children/components/serialized fields so Unity's
                // Undo/Redo system snapshots the complete hierarchy and serialized references.
                GameObject managerObj = new GameObject(ManagerObjectName);
                createdRootObjects.Add(managerObj);

                MaterialCustomizationController controller = managerObj.AddComponent<MaterialCustomizationController>();
                ConfigureCustomizationController(controller, productRoot, chassisMaterial);
                Undo.RegisterCreatedObjectUndo(managerObj, "Create MaterialCustomizationManager");

                // 2b. Create Screen Space - Overlay Canvas + compact bottom-left CustomizationPanel.
                GameObject canvasObj = new GameObject(CanvasObjectName);
                createdRootObjects.Add(canvasObj);
                BuildCustomizationCanvas(canvasObj, controller, uiFont);
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create CustomizationCanvas");

                // 2c. Reuse existing compatible EventSystem or create one with InputSystemUIInputModule.
                bool createdEventSystem = false;
                if (reusableEventSystem == null)
                {
                    GameObject eventSystemObj = new GameObject(EventSystemObjectName);
                    createdRootObjects.Add(eventSystemObj);
                    BuildCompatibleEventSystem(eventSystemObj);
                    Undo.RegisterCreatedObjectUndo(eventSystemObj, "Create EventSystem");
                    createdEventSystem = true;
                }

                Undo.CollapseUndoOperations(undoGroup);
                EditorSceneManager.MarkSceneDirty(activeScene);
                Selection.activeGameObject = managerObj;

                string summary =
                    "Material Customization setup completed cleanly (additive, Undo-aware).\n\n" +
                    $"- Created: {ManagerObjectName}, {CanvasObjectName} ({PanelObjectName} + 5 preset buttons)" +
                    (createdEventSystem ? $", {EventSystemObjectName} (InputSystemUIInputModule)" : " (reused existing compatible EventSystem)") + ".\n" +
                    $"- Bound Target Materials[0] = {chassisMaterial.name} ({ExpectedChassisSlotCount} verified chassis slots).\n" +
                    "- Preserved ProductRoot, CameraTarget, Main Camera, OrbitCameraController, materials, and lighting.\n\n" +
                    "Inspect the Hierarchy and Game View, then press Ctrl+S to save Module2Scene.unity.";

                Debug.Log($"[Module2CustomizationSetup] {summary}");
                EditorUtility.DisplayDialog("Material Customization Setup Complete", summary, "OK");
            }
            catch (Exception ex)
            {
                // Best-effort rollback of all tracked root objects (including any partially constructed
                // hierarchy created before the exception was thrown).
                for (int i = createdRootObjects.Count - 1; i >= 0; i--)
                {
                    if (createdRootObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdRootObjects[i]);
                    }
                }

                Debug.LogError($"[Module2CustomizationSetup] Setup failed and newly created objects were rolled back:\n{ex}");
                EditorUtility.DisplayDialog(
                    "Material Customization Setup Failed",
                    $"An unexpected error occurred and newly created objects were removed.\n\n{ex.Message}",
                    "OK");
            }
        }

        /// <summary>
        /// Validates Editor mode, active scene, required Task 4.2–4.4 objects and references,
        /// approved chassis material and slot count, UI font availability, and duplicate/conflict state.
        /// </summary>
        private static bool RunPreflightValidation(
            out Scene activeScene,
            out Transform productRoot,
            out Material chassisMaterial,
            out Font uiFont,
            out EventSystem reusableEventSystem,
            out string statusMessage,
            out bool alreadyComplete)
        {
            activeScene = SceneManager.GetActiveScene();
            productRoot = null;
            chassisMaterial = null;
            uiFont = null;
            reusableEventSystem = null;
            alreadyComplete = false;

            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                statusMessage = "Exit Play Mode before running Setup Material Customization.";
                return false;
            }

            if (!activeScene.IsValid() || !string.Equals(activeScene.path, ExpectedScenePath, StringComparison.Ordinal))
            {
                statusMessage =
                    $"Active scene must be '{ExpectedScenePath}' (currently '{(activeScene.IsValid() ? activeScene.path : "none")}'). " +
                    "Open Module2Scene.unity first.";
                return false;
            }

            // Verify existing accepted Task 4.2–4.4 scene objects and OrbitCameraController references.
            GameObject productRootObj = FindRootObjectInScene(activeScene, "ProductRoot");
            GameObject cameraTargetObj = FindRootObjectInScene(activeScene, "CameraTarget");
            GameObject mainCameraObj = FindRootObjectInScene(activeScene, "Main Camera");

            if (productRootObj == null || cameraTargetObj == null || mainCameraObj == null)
            {
                statusMessage =
                    "Required scene objects are missing. Expected root objects: ProductRoot, CameraTarget, and Main Camera.";
                return false;
            }

            productRoot = productRootObj.transform;

            OrbitCameraController orbitController = mainCameraObj.GetComponent<OrbitCameraController>();
            if (orbitController == null)
            {
                statusMessage = "Main Camera is missing OrbitCameraController. Verify Task 4.3/4.4 setup first.";
                return false;
            }

            SerializedObject orbitSo = new SerializedObject(orbitController);
            SerializedProperty orbitTargetProp = orbitSo.FindProperty("target");
            SerializedProperty orbitProductRootProp = orbitSo.FindProperty("productRoot");
            if (orbitTargetProp == null || orbitTargetProp.objectReferenceValue != cameraTargetObj.transform ||
                orbitProductRootProp == null || orbitProductRootProp.objectReferenceValue != productRoot)
            {
                statusMessage =
                    "OrbitCameraController on Main Camera does not have expected Target (CameraTarget) and Product Root (ProductRoot) references.";
                return false;
            }

            // Verify M_ChassisShell.mat asset, _BaseColor property, and the 8 expected active slots.
            chassisMaterial = AssetDatabase.LoadAssetAtPath<Material>(ChassisMaterialPath);
            if (chassisMaterial == null)
            {
                statusMessage = $"Approved chassis material not found at '{ChassisMaterialPath}'.";
                return false;
            }

            if (!chassisMaterial.HasProperty("_BaseColor"))
            {
                statusMessage = $"Material '{chassisMaterial.name}' does not expose '_BaseColor'.";
                return false;
            }

            int matchedSlots = CountActiveMaterialSlots(productRoot, chassisMaterial);
            if (matchedSlots != ExpectedChassisSlotCount)
            {
                statusMessage =
                    $"Expected {ExpectedChassisSlotCount} active enabled renderer slots referencing '{chassisMaterial.name}' under ProductRoot, " +
                    $"but found {matchedSlots}. Verify Module2Scene material assignments before running setup.";
                return false;
            }

            // Verify built-in legacy UI font can be loaded (project does not include TMP Essential Resources).
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null)
            {
                statusMessage = "Could not load built-in UI font 'LegacyRuntime.ttf'.";
                return false;
            }

            // Check existing customization objects and EventSystems to prevent duplicates or silent overwrites.
            MaterialCustomizationController[] existingControllers =
                UnityEngine.Object.FindObjectsByType<MaterialCustomizationController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            MaterialCustomizationUI[] existingUis =
                UnityEngine.Object.FindObjectsByType<MaterialCustomizationUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EventSystem[] existingEventSystems =
                UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GameObject existingCanvasObj = FindRootObjectInScene(activeScene, CanvasObjectName);

            if (existingEventSystems.Length > 1)
            {
                statusMessage =
                    $"Found {existingEventSystems.Length} EventSystem objects in the scene. Resolve duplicate EventSystems manually first.";
                return false;
            }

            if (existingEventSystems.Length == 1)
            {
                EventSystem es = existingEventSystems[0];
                InputSystemUIInputModule uiModule = es.GetComponent<InputSystemUIInputModule>();
                if (!es.gameObject.activeInHierarchy || !es.enabled || uiModule == null || !uiModule.enabled)
                {
                    statusMessage =
                        $"Existing EventSystem '{es.name}' is inactive/disabled or missing an enabled InputSystemUIInputModule. " +
                        "Fix or remove the existing EventSystem manually; this helper will not modify it.";
                    return false;
                }

                if (uiModule.actionsAsset == null || uiModule.point == null || uiModule.leftClick == null)
                {
                    statusMessage =
                        $"Existing EventSystem '{es.name}' has an InputSystemUIInputModule without usable UI input actions. " +
                        "Assign default UI actions on InputSystemUIInputModule manually or remove the incomplete EventSystem.";
                    return false;
                }

                reusableEventSystem = es;
            }

            bool hasAnyCustomizationObject =
                existingControllers.Length > 0 || existingUis.Length > 0 || existingCanvasObj != null;

            if (hasAnyCustomizationObject)
            {
                if (existingControllers.Length == 1 &&
                    existingUis.Length == 1 &&
                    reusableEventSystem != null &&
                    IsExistingSetupComplete(existingControllers[0], existingUis[0], productRoot, chassisMaterial))
                {
                    alreadyComplete = true;
                    statusMessage =
                        "A complete, valid Material Customization setup already exists in Module2Scene " +
                        "(MaterialCustomizationController, MaterialCustomizationUI with 5 preset bindings, and compatible EventSystem). " +
                        "No additional setup is required.";
                    return false;
                }

                statusMessage =
                    "An incomplete or conflicting Material Customization setup already exists in Module2Scene " +
                    $"(Controllers: {existingControllers.Length}, UIs: {existingUis.Length}, '{CanvasObjectName}': {(existingCanvasObj != null ? "present" : "absent")}). " +
                    "Remove or fix the partial setup manually; this helper will not overwrite existing objects.";
                return false;
            }

            statusMessage = "Preflight passed.";
            return true;
        }

        private static bool IsExistingSetupComplete(
            MaterialCustomizationController controller,
            MaterialCustomizationUI ui,
            Transform expectedProductRoot,
            Material expectedMaterial)
        {
            if (controller == null || ui == null ||
                !controller.gameObject.activeInHierarchy || !controller.enabled ||
                !ui.gameObject.activeInHierarchy || !ui.enabled)
            {
                return false;
            }

            SerializedObject ctrlSo = new SerializedObject(controller);
            SerializedProperty prodProp = ctrlSo.FindProperty("productRoot");
            SerializedProperty matsProp = ctrlSo.FindProperty("targetMaterials");
            if (prodProp == null || prodProp.objectReferenceValue != expectedProductRoot ||
                matsProp == null || matsProp.arraySize != 1 ||
                matsProp.GetArrayElementAtIndex(0).objectReferenceValue != expectedMaterial)
            {
                return false;
            }

            SerializedObject uiSo = new SerializedObject(ui);
            SerializedProperty uiCtrlProp = uiSo.FindProperty("customizationController");
            SerializedProperty labelProp = uiSo.FindProperty("selectedPresetLabel");
            SerializedProperty buttonsProp = uiSo.FindProperty("presetButtons");
            if (uiCtrlProp == null || uiCtrlProp.objectReferenceValue != controller ||
                labelProp == null || labelProp.objectReferenceValue == null ||
                buttonsProp == null || buttonsProp.arraySize != ExpectedPresetCount)
            {
                return false;
            }

            var seenIndices = new HashSet<int>();
            var seenButtons = new HashSet<UnityEngine.Object>();

            for (int i = 0; i < ExpectedPresetCount; i++)
            {
                SerializedProperty elem = buttonsProp.GetArrayElementAtIndex(i);
                int presetIndex = elem.FindPropertyRelative("PresetIndex").intValue;
                UnityEngine.Object btnRef = elem.FindPropertyRelative("Button").objectReferenceValue;
                if (btnRef == null || presetIndex < 0 || presetIndex >= ExpectedPresetCount)
                {
                    return false;
                }

                if (!seenIndices.Add(presetIndex) || !seenButtons.Add(btnRef))
                {
                    return false;
                }
            }

            return seenIndices.Count == ExpectedPresetCount && seenButtons.Count == ExpectedPresetCount;
        }

        private static void ConfigureCustomizationController(
            MaterialCustomizationController controller,
            Transform productRoot,
            Material chassisMaterial)
        {
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("productRoot").objectReferenceValue = productRoot;

            SerializedProperty targetMaterialsProp = so.FindProperty("targetMaterials");
            targetMaterialsProp.arraySize = 1;
            targetMaterialsProp.GetArrayElementAtIndex(0).objectReferenceValue = chassisMaterial;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildCustomizationCanvas(
            GameObject canvasObj,
            MaterialCustomizationController controller,
            Font uiFont)
        {
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Compact center-left panel (320 x 380 reference pixels, 32px left margin).
            // Vertical budget: 36 (padding) + 30 (title) + 22 (status) + 200 (5 * 40 buttons) + 24 (hint) + 56 (7 * 8 gaps) = 368 <= 380.
            GameObject panelObj = new GameObject(PanelObjectName);
            panelObj.transform.SetParent(canvasObj.transform, worldPositionStays: false);

            RectTransform panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = PanelAnchorCenterLeft;
            panelRect.anchorMax = PanelAnchorCenterLeft;
            panelRect.pivot = PanelAnchorCenterLeft;
            panelRect.anchoredPosition = PanelAnchoredPosition;
            panelRect.sizeDelta = PanelSize;

            // Panel background keeps raycastTarget = true so empty spaces between buttons still block camera drag/zoom.
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = PanelBackgroundColor;
            panelImage.raycastTarget = true;

            Outline panelOutline = panelObj.AddComponent<Outline>();
            panelOutline.effectColor = PanelBorderColor;
            panelOutline.effectDistance = new Vector2(1f, -1f);

            VerticalLayoutGroup panelLayout = panelObj.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(PanelPadding, PanelPadding, PanelPadding, PanelPadding);
            panelLayout.spacing = PanelVerticalSpacing;
            panelLayout.childAlignment = TextAnchor.UpperLeft;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = false;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Title text (decorative, raycastTarget = false).
            CreateTextElement(
                panelObj.transform,
                "TitleText",
                "Chassis Color",
                uiFont,
                fontSize: TitleFontSize,
                FontStyle.Bold,
                PrimaryTextColor,
                TextAnchor.MiddleLeft,
                height: TitleHeight);

            // Active selection status readout (non-color accessibility cue, raycastTarget = false).
            Text activePresetText = CreateTextElement(
                panelObj.transform,
                "ActivePresetText",
                "Active: Original White",
                uiFont,
                fontSize: ActiveStatusFontSize,
                FontStyle.Normal,
                SelectedAccentColor,
                TextAnchor.MiddleLeft,
                height: ActiveStatusHeight);

            // Five preset buttons wired via MaterialCustomizationUI (no persistent OnClick listeners).
            var buttonBindings = new List<ColorPresetButtonBinding>(ExpectedPresetCount);
            for (int i = 0; i < ExpectedPresetCount; i++)
            {
                controller.TryGetPreset(i, out ChassisColorPreset preset);
                ColorPresetButtonBinding binding = CreatePresetButton(panelObj.transform, i, preset, uiFont);
                buttonBindings.Add(binding);
            }

            // Interaction hint text (uses SecondaryTextColor for improved readability, raycastTarget = false).
            CreateTextElement(
                panelObj.transform,
                "HintText",
                "Left Drag: Orbit  |  Scroll: Zoom",
                uiFont,
                fontSize: HintFontSize,
                FontStyle.Normal,
                SecondaryTextColor,
                TextAnchor.MiddleLeft,
                height: HintHeight);

            // Attach and wire MaterialCustomizationUI using SerializedObject.
            MaterialCustomizationUI uiComponent = panelObj.AddComponent<MaterialCustomizationUI>();
            SerializedObject uiSo = new SerializedObject(uiComponent);
            uiSo.FindProperty("customizationController").objectReferenceValue = controller;
            uiSo.FindProperty("selectedPresetLabel").objectReferenceValue = activePresetText;

            SerializedProperty bindingsProp = uiSo.FindProperty("presetButtons");
            bindingsProp.arraySize = buttonBindings.Count;
            for (int i = 0; i < buttonBindings.Count; i++)
            {
                SerializedProperty elem = bindingsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("PresetIndex").intValue = buttonBindings[i].PresetIndex;
                elem.FindPropertyRelative("Button").objectReferenceValue = buttonBindings[i].Button;
                elem.FindPropertyRelative("SwatchImage").objectReferenceValue = buttonBindings[i].SwatchImage;
                elem.FindPropertyRelative("SelectionOutline").objectReferenceValue = buttonBindings[i].SelectionOutline;
                elem.FindPropertyRelative("LabelText").objectReferenceValue = buttonBindings[i].LabelText;
                elem.FindPropertyRelative("SelectedBadge").objectReferenceValue = buttonBindings[i].SelectedBadge;
            }

            uiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ColorPresetButtonBinding CreatePresetButton(
            Transform parent,
            int presetIndex,
            ChassisColorPreset preset,
            Font uiFont)
        {
            GameObject btnObj = new GameObject($"PresetButton_{presetIndex}");
            btnObj.transform.SetParent(parent, worldPositionStays: false);

            RectTransform btnRect = btnObj.AddComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(0f, PresetButtonHeight);

            Image btnImage = btnObj.AddComponent<Image>();
            btnImage.color = ButtonSurfaceColor;
            btnImage.raycastTarget = true;

            Outline btnOutline = btnObj.AddComponent<Outline>();
            btnOutline.effectColor = presetIndex == 0 ? SelectedAccentColor : PanelBorderColor;
            btnOutline.effectDistance = presetIndex == 0 ? new Vector2(2f, -2f) : new Vector2(1f, -1f);

            Button button = btnObj.AddComponent<Button>();
            button.targetGraphic = btnImage;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.16f, 1f);
            colors.pressedColor = new Color(0.85f, 0.88f, 0.92f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.58f, 0.64f, 0.7f);
            button.colors = colors;

            HorizontalLayoutGroup rowLayout = btnObj.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(
                ButtonHorizontalPadding,
                ButtonHorizontalPadding,
                ButtonVerticalPadding,
                ButtonVerticalPadding);
            rowLayout.spacing = ButtonHorizontalSpacing;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            // Color swatch preview square (decorative, raycastTarget = false).
            GameObject swatchObj = new GameObject("Swatch");
            swatchObj.transform.SetParent(btnObj.transform, worldPositionStays: false);
            RectTransform swatchRect = swatchObj.AddComponent<RectTransform>();
            swatchRect.sizeDelta = SwatchSize;
            Image swatchImage = swatchObj.AddComponent<Image>();
            swatchImage.color = new Color(preset.SwatchColor.r, preset.SwatchColor.g, preset.SwatchColor.b, 1f);
            swatchImage.raycastTarget = false;

            Outline swatchBorder = swatchObj.AddComponent<Outline>();
            swatchBorder.effectColor = new Color32(0x34, 0x49, 0x6B, 0xFF);
            swatchBorder.effectDistance = new Vector2(1f, -1f);

            // Preset name label (decorative, raycastTarget = false).
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(btnObj.transform, worldPositionStays: false);
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.sizeDelta = PresetLabelSize;
            Text labelText = labelObj.AddComponent<Text>();
            labelText.font = uiFont;
            labelText.text = string.IsNullOrEmpty(preset.DisplayName) ? $"Preset {presetIndex}" : preset.DisplayName;
            labelText.fontSize = PresetLabelFontSize;
            labelText.fontStyle = presetIndex == 0 ? FontStyle.Bold : FontStyle.Normal;
            labelText.color = presetIndex == 0 ? PrimaryTextColor : SecondaryTextColor;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelText.verticalOverflow = VerticalWrapMode.Overflow;
            labelText.raycastTarget = false;

            // Non-color active badge shown only on the currently selected button.
            GameObject badgeObj = new GameObject("SelectedBadge");
            badgeObj.transform.SetParent(btnObj.transform, worldPositionStays: false);
            RectTransform badgeRect = badgeObj.AddComponent<RectTransform>();
            badgeRect.sizeDelta = SelectedBadgeSize;
            Text badgeText = badgeObj.AddComponent<Text>();
            badgeText.font = uiFont;
            badgeText.text = "Active";
            badgeText.fontSize = SelectedBadgeFontSize;
            badgeText.fontStyle = FontStyle.Bold;
            badgeText.color = SelectedAccentColor;
            badgeText.alignment = TextAnchor.MiddleRight;
            badgeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            badgeText.verticalOverflow = VerticalWrapMode.Overflow;
            badgeText.raycastTarget = false;
            badgeObj.SetActive(presetIndex == 0);

            return new ColorPresetButtonBinding
            {
                PresetIndex = presetIndex,
                Button = button,
                SwatchImage = swatchImage,
                SelectionOutline = btnOutline,
                LabelText = labelText,
                SelectedBadge = badgeObj
            };
        }

        private static Text CreateTextElement(
            Transform parent,
            string objectName,
            string content,
            Font uiFont,
            int fontSize,
            FontStyle fontStyle,
            Color color,
            TextAnchor alignment,
            float height)
        {
            GameObject textObj = new GameObject(objectName);
            textObj.transform.SetParent(parent, worldPositionStays: false);

            RectTransform rect = textObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, height);

            Text text = textObj.AddComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            return text;
        }

        private static void BuildCompatibleEventSystem(GameObject eventSystemObj)
        {
            eventSystemObj.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = eventSystemObj.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        [MenuItem("Prethesis/Module 2/Apply Customization Layout Refinement", priority = 51)]
        public static void ApplyCustomizationLayoutRefinement()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Layout Refinement Blocked",
                    "Exit Play Mode before running Apply Customization Layout Refinement.",
                    "OK");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !string.Equals(activeScene.path, ExpectedScenePath, StringComparison.Ordinal))
            {
                EditorUtility.DisplayDialog(
                    "Layout Refinement Blocked",
                    $"Active scene must be '{ExpectedScenePath}'. Open Module2Scene.unity first.",
                    "OK");
                return;
            }

            MaterialCustomizationUI[] uis =
                UnityEngine.Object.FindObjectsByType<MaterialCustomizationUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (uis.Length != 1)
            {
                Debug.LogError(
                    $"[Module2CustomizationSetup] Expected exactly 1 MaterialCustomizationUI in Module2Scene, found {uis.Length}. No changes made.");
                EditorUtility.DisplayDialog(
                    "Layout Refinement Blocked",
                    $"Expected exactly 1 MaterialCustomizationUI in Module2Scene (found {uis.Length}). No changes were made.",
                    "OK");
                return;
            }

            MaterialCustomizationUI ui = uis[0];
            Transform panelTransform = ui.transform;
            RectTransform panelRect = panelTransform.GetComponent<RectTransform>();
            Image panelImage = panelTransform.GetComponent<Image>();
            VerticalLayoutGroup panelLayout = panelTransform.GetComponent<VerticalLayoutGroup>();

            Transform titleTf = panelTransform.Find("TitleText");
            Transform statusTf = panelTransform.Find("ActivePresetText");
            Transform hintTf = panelTransform.Find("HintText");
            Text titleText = titleTf != null ? titleTf.GetComponent<Text>() : null;
            Text statusText = statusTf != null ? statusTf.GetComponent<Text>() : null;
            Text hintText = hintTf != null ? hintTf.GetComponent<Text>() : null;

            if (panelRect == null || panelImage == null || panelLayout == null ||
                titleText == null || statusText == null || hintText == null)
            {
                Debug.LogError(
                    "[Module2CustomizationSetup] Existing CustomizationPanel is missing required layout/text components " +
                    "(RectTransform, Image, VerticalLayoutGroup, TitleText, ActivePresetText, HintText). No changes made.");
                EditorUtility.DisplayDialog(
                    "Layout Refinement Blocked",
                    "Existing CustomizationPanel is missing required layout or text components. No changes were made.",
                    "OK");
                return;
            }

            // Validate all 5 serialized preset button bindings before modifying anything.
            SerializedObject uiSo = new SerializedObject(ui);
            SerializedProperty buttonsProp = uiSo.FindProperty("presetButtons");
            if (buttonsProp == null || buttonsProp.arraySize != ExpectedPresetCount)
            {
                Debug.LogError(
                    "[Module2CustomizationSetup] Expected 5 serialized presetButtons on MaterialCustomizationUI. No changes made.");
                EditorUtility.DisplayDialog(
                    "Layout Refinement Blocked",
                    "MaterialCustomizationUI does not have 5 preset button bindings. No changes were made.",
                    "OK");
                return;
            }

            var buttonTargets = new List<(RectTransform btnRect, HorizontalLayoutGroup rowLayout, RectTransform swatchRect, Image swatchImg, RectTransform labelRect, Text labelText, RectTransform badgeRect, Text badgeText)>(ExpectedPresetCount);
            var seenButtons = new HashSet<UnityEngine.Object>();

            for (int i = 0; i < ExpectedPresetCount; i++)
            {
                SerializedProperty elem = buttonsProp.GetArrayElementAtIndex(i);
                Button btn = elem.FindPropertyRelative("Button").objectReferenceValue as Button;
                Image swatchImg = elem.FindPropertyRelative("SwatchImage").objectReferenceValue as Image;
                Text labelText = elem.FindPropertyRelative("LabelText").objectReferenceValue as Text;
                GameObject badgeObj = elem.FindPropertyRelative("SelectedBadge").objectReferenceValue as GameObject;

                if (btn == null || !seenButtons.Add(btn) || swatchImg == null || labelText == null || badgeObj == null)
                {
                    Debug.LogError(
                        $"[Module2CustomizationSetup] PresetButtons[{i}] has missing or duplicate references. No changes made.");
                    EditorUtility.DisplayDialog(
                        "Layout Refinement Blocked",
                        $"PresetButtons[{i}] has missing or duplicate references. No changes were made.",
                        "OK");
                    return;
                }

                RectTransform btnRect = btn.GetComponent<RectTransform>();
                HorizontalLayoutGroup rowLayout = btn.GetComponent<HorizontalLayoutGroup>();
                RectTransform swatchRect = swatchImg.GetComponent<RectTransform>();
                RectTransform labelRect = labelText.GetComponent<RectTransform>();
                RectTransform badgeRect = badgeObj.GetComponent<RectTransform>();
                Text badgeText = badgeObj.GetComponent<Text>();

                if (btnRect == null || rowLayout == null || swatchRect == null ||
                    labelRect == null || badgeRect == null || badgeText == null)
                {
                    Debug.LogError(
                        $"[Module2CustomizationSetup] PresetButtons[{i}] is missing required RectTransform/Layout/Text components. No changes made.");
                    EditorUtility.DisplayDialog(
                        "Layout Refinement Blocked",
                        $"PresetButtons[{i}] is missing required layout components. No changes were made.",
                        "OK");
                    return;
                }

                buttonTargets.Add((btnRect, rowLayout, swatchRect, swatchImg, labelRect, labelText, badgeRect, badgeText));
            }

            // Group all in-place layout updates into a single Undo/Redo operation.
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply Module 2 Customization Layout Refinement");
            int undoGroup = Undo.GetCurrentGroup();

            bool anyChanged = false;

            // 1. Update panel RectTransform (center-left, 320 x 380, left margin 32) and VerticalLayoutGroup.
            if (panelRect.anchorMin != PanelAnchorCenterLeft ||
                panelRect.anchorMax != PanelAnchorCenterLeft ||
                panelRect.pivot != PanelAnchorCenterLeft ||
                panelRect.anchoredPosition != PanelAnchoredPosition ||
                panelRect.sizeDelta != PanelSize)
            {
                Undo.RecordObject(panelRect, "Refine CustomizationPanel RectTransform");
                panelRect.anchorMin = PanelAnchorCenterLeft;
                panelRect.anchorMax = PanelAnchorCenterLeft;
                panelRect.pivot = PanelAnchorCenterLeft;
                panelRect.anchoredPosition = PanelAnchoredPosition;
                panelRect.sizeDelta = PanelSize;
                EditorUtility.SetDirty(panelRect);
                anyChanged = true;
            }

            if (!panelImage.raycastTarget)
            {
                Undo.RecordObject(panelImage, "Ensure Panel RaycastTarget");
                panelImage.raycastTarget = true;
                EditorUtility.SetDirty(panelImage);
                anyChanged = true;
            }

            if (panelLayout.padding.left != PanelPadding ||
                panelLayout.padding.right != PanelPadding ||
                panelLayout.padding.top != PanelPadding ||
                panelLayout.padding.bottom != PanelPadding ||
                !Mathf.Approximately(panelLayout.spacing, PanelVerticalSpacing))
            {
                Undo.RecordObject(panelLayout, "Refine CustomizationPanel LayoutGroup");
                panelLayout.padding = new RectOffset(PanelPadding, PanelPadding, PanelPadding, PanelPadding);
                panelLayout.spacing = PanelVerticalSpacing;
                EditorUtility.SetDirty(panelLayout);
                anyChanged = true;
            }

            // 2. Update TitleText, ActivePresetText, and HintText dimensions & typography.
            anyChanged |= RefineTextElement(titleText, TitleHeight, TitleFontSize, PrimaryTextColor);
            anyChanged |= RefineTextElement(statusText, ActiveStatusHeight, ActiveStatusFontSize, SelectedAccentColor);
            anyChanged |= RefineTextElement(hintText, HintHeight, HintFontSize, SecondaryTextColor);

            // 3. Update all 5 preset buttons, swatches, labels, and Active badges in place.
            for (int i = 0; i < buttonTargets.Count; i++)
            {
                var t = buttonTargets[i];

                if (!Mathf.Approximately(t.btnRect.sizeDelta.y, PresetButtonHeight))
                {
                    Undo.RecordObject(t.btnRect, "Refine PresetButton Height");
                    t.btnRect.sizeDelta = new Vector2(t.btnRect.sizeDelta.x, PresetButtonHeight);
                    EditorUtility.SetDirty(t.btnRect);
                    anyChanged = true;
                }

                if (t.rowLayout.padding.left != ButtonHorizontalPadding ||
                    t.rowLayout.padding.right != ButtonHorizontalPadding ||
                    t.rowLayout.padding.top != ButtonVerticalPadding ||
                    t.rowLayout.padding.bottom != ButtonVerticalPadding ||
                    !Mathf.Approximately(t.rowLayout.spacing, ButtonHorizontalSpacing))
                {
                    Undo.RecordObject(t.rowLayout, "Refine PresetButton LayoutGroup");
                    t.rowLayout.padding = new RectOffset(
                        ButtonHorizontalPadding,
                        ButtonHorizontalPadding,
                        ButtonVerticalPadding,
                        ButtonVerticalPadding);
                    t.rowLayout.spacing = ButtonHorizontalSpacing;
                    EditorUtility.SetDirty(t.rowLayout);
                    anyChanged = true;
                }

                if (t.swatchRect.sizeDelta != SwatchSize)
                {
                    Undo.RecordObject(t.swatchRect, "Refine Swatch Size");
                    t.swatchRect.sizeDelta = SwatchSize;
                    EditorUtility.SetDirty(t.swatchRect);
                    anyChanged = true;
                }

                if (t.swatchImg.raycastTarget)
                {
                    Undo.RecordObject(t.swatchImg, "Disable Swatch RaycastTarget");
                    t.swatchImg.raycastTarget = false;
                    EditorUtility.SetDirty(t.swatchImg);
                    anyChanged = true;
                }

                if (t.labelRect.sizeDelta != PresetLabelSize)
                {
                    Undo.RecordObject(t.labelRect, "Refine Preset Label Size");
                    t.labelRect.sizeDelta = PresetLabelSize;
                    EditorUtility.SetDirty(t.labelRect);
                    anyChanged = true;
                }

                if (t.labelText.fontSize != PresetLabelFontSize ||
                    t.labelText.horizontalOverflow != HorizontalWrapMode.Overflow ||
                    t.labelText.verticalOverflow != VerticalWrapMode.Overflow ||
                    t.labelText.raycastTarget)
                {
                    Undo.RecordObject(t.labelText, "Refine Preset Label Typography");
                    t.labelText.fontSize = PresetLabelFontSize;
                    t.labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    t.labelText.verticalOverflow = VerticalWrapMode.Overflow;
                    t.labelText.raycastTarget = false;
                    EditorUtility.SetDirty(t.labelText);
                    anyChanged = true;
                }

                if (t.badgeRect.sizeDelta != SelectedBadgeSize)
                {
                    Undo.RecordObject(t.badgeRect, "Refine SelectedBadge Size");
                    t.badgeRect.sizeDelta = SelectedBadgeSize;
                    EditorUtility.SetDirty(t.badgeRect);
                    anyChanged = true;
                }

                if (t.badgeText.fontSize != SelectedBadgeFontSize ||
                    t.badgeText.horizontalOverflow != HorizontalWrapMode.Overflow ||
                    t.badgeText.verticalOverflow != VerticalWrapMode.Overflow ||
                    t.badgeText.raycastTarget)
                {
                    Undo.RecordObject(t.badgeText, "Refine SelectedBadge Typography");
                    t.badgeText.fontSize = SelectedBadgeFontSize;
                    t.badgeText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    t.badgeText.verticalOverflow = VerticalWrapMode.Overflow;
                    t.badgeText.raycastTarget = false;
                    EditorUtility.SetDirty(t.badgeText);
                    anyChanged = true;
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);

            if (!anyChanged)
            {
                Debug.Log("[Module2CustomizationSetup] CustomizationPanel layout already matches the refined configuration. No changes needed.");
                EditorUtility.DisplayDialog(
                    "Layout Already Refined",
                    "CustomizationPanel already matches the refined center-left layout and typography. No changes were needed.",
                    "OK");
                return;
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            Selection.activeGameObject = panelTransform.gameObject;

            string msg =
                "CustomizationPanel layout refinement applied in place (Undo-aware).\n\n" +
                "- Moved panel to center-left (Anchor/Pivot (0, 0.5), Pos (32, 0), Size 320 x 380).\n" +
                "- Updated typography (Title 22, Status 14, Labels 16, Badge 12, Hint 13) and 40px buttons with 24x24 swatches.\n" +
                "- Preserved all GameObject identities, Button bindings, MaterialCustomizationManager, ProductRoot, and Main Camera.\n\n" +
                "Inspect Game View across target resolutions, then press Ctrl+S to save Module2Scene.unity.";

            Debug.Log($"[Module2CustomizationSetup] {msg}");
            EditorUtility.DisplayDialog("Customization Layout Refinement Complete", msg, "OK");
        }

        private static bool RefineTextElement(Text textComponent, float targetHeight, int targetFontSize, Color targetColor)
        {
            bool changed = false;
            RectTransform rect = textComponent.GetComponent<RectTransform>();
            if (rect != null && !Mathf.Approximately(rect.sizeDelta.y, targetHeight))
            {
                Undo.RecordObject(rect, $"Refine {textComponent.name} Height");
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, targetHeight);
                EditorUtility.SetDirty(rect);
                changed = true;
            }

            if (textComponent.fontSize != targetFontSize ||
                textComponent.color != targetColor ||
                textComponent.horizontalOverflow != HorizontalWrapMode.Overflow ||
                textComponent.verticalOverflow != VerticalWrapMode.Overflow ||
                textComponent.raycastTarget)
            {
                Undo.RecordObject(textComponent, $"Refine {textComponent.name} Typography");
                textComponent.fontSize = targetFontSize;
                textComponent.color = targetColor;
                textComponent.horizontalOverflow = HorizontalWrapMode.Overflow;
                textComponent.verticalOverflow = VerticalWrapMode.Overflow;
                textComponent.raycastTarget = false;
                EditorUtility.SetDirty(textComponent);
                changed = true;
            }

            return changed;
        }

        private static GameObject FindRootObjectInScene(Scene scene, string exactName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (string.Equals(roots[i].name, exactName, StringComparison.Ordinal))
                {
                    return roots[i];
                }
            }

            return null;
        }

        private static int CountActiveMaterialSlots(Transform productRoot, Material approvedMaterial)
        {
            int count = 0;
            Renderer[] renderers = productRoot.GetComponentsInChildren<Renderer>(includeInactive: false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                if (mats == null)
                {
                    continue;
                }

                for (int slot = 0; slot < mats.Length; slot++)
                {
                    if (mats[slot] == approvedMaterial)
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
