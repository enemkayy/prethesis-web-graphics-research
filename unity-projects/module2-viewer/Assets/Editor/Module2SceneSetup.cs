using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Prethesis.Module2.Editor
{
    /// <summary>
    /// Editor-only diagnostic and scene-setup utility for Module 2 (Graphical Applications).
    ///
    /// Placed inside <c>Assets/Editor/</c> so Unity compiles it strictly into
    /// <c>Assembly-CSharp-Editor</c> and excludes it from WebGL runtime builds.
    /// Provides:
    /// 1. <c>Prethesis/Module 2/Inspect Imported Model</c> — read-only inspection in an isolated Preview Scene,
    ///    reporting hierarchy, product bounds, geometry complexity, UV status (missing vs. collapsed vs. ranged),
    ///    inverse-transpose shading normals, negative-scale handedness, triangle winding, and separated active vs.
    ///    unused/external texture accounting.
    /// 2. <c>Prethesis/Module 2/Create Inspection Scene</c> — validates assets and bounds before touching the
    ///    active scene, then creates <c>Module2Scene.unity</c> non-destructively with:
    ///    - Platform exclusion (<c>Cube</c>).
    ///    - Clear tempered glass (<c>M_TemperedGlass</c> on <c>Cube.154</c> and <c>Cube.004</c>).
    ///    - Selective double-sided URP Lit with VFACE normal flipping (<c>Prethesis/URP Lit Double Sided</c>) on
    ///      verified chassis shell walls (<c>M_ChassisShell</c>), rear PCIe bracket (<c>M_RearPcieBracket</c> on
    ///      <c>Cube.063</c>), rear motherboard I/O panel (<c>M_RearIOPanel</c> on <c>Cube.046</c>), motherboard
    ///      VRM shroud (<c>M_MotherboardVrmShroud</c> on <c>Cube.042</c>), and GPU PCB planes
    ///      (<c>M_GpuBackplate</c>/<c>M_GpuFrontPcb</c> on <c>Cube.101</c> slots 8 and 24).
    ///    - Restoration of all 9 previously unlinked textures (10 FBX-verified material mappings) caused by
    ///      <c>.jpg</c>-in-FBX vs. <c>.jpeg</c>-on-disk filename mismatch.
    ///    - Neutral studio reflections (<c>M_NeutralStudioSkybox</c>) and balanced neutral lighting while keeping
    ///      <c>#1E293B</c> dark slate camera background and preserving existing material GUIDs across regenerations.
    /// 3. <c>Prethesis/Module 2/Select/...</c> — lightweight Scene View selection helpers.
    /// </summary>
    public static class Module2SceneSetup
    {
        private const string FbxAssetPath = "Assets/Models/PCCase/source/CUSTOM GAMING PC.fbx";
        private const string ExtractedMaterialsFolder = "Assets/Models/PCCase/Materials";
        private const string ExtractedTexturesFolder = "Assets/Models/PCCase/textures";

        private const string SceneOutputPath = "Assets/Scenes/Module2Scene.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string VolumeProfilePath = "Assets/Settings/Module2VolumeProfile.asset";
        private const string Module2MaterialsFolder = "Assets/Materials/Module2";

        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
        private const string DoubleSidedLitShaderName = "Prethesis/URP Lit Double Sided";

        private const string TemperedGlassMaterialPath = "Assets/Materials/Module2/M_TemperedGlass.mat";
        private const string ChassisShellMaterialPath = "Assets/Materials/Module2/M_ChassisShell.mat";
        private const string RogLogoMaterialPath = "Assets/Materials/Module2/M_ROGLogo.mat";
        private const string RearPcieBracketMaterialPath = "Assets/Materials/Module2/M_RearPcieBracket.mat";
        private const string NeutralSkyboxMaterialPath = "Assets/Materials/Module2/M_NeutralStudioSkybox.mat";

        private const string SourceChassisMaterialPath = "Assets/Models/PCCase/Materials/Material.006.mat";
        private const string SourceRogLogoMaterialPath = "Assets/Models/PCCase/Materials/ROGTRANSPARENT.mat";
        private const string SourceRearPcieMaterialPath = "Assets/Models/PCCase/Materials/Material.038.mat";

        private const string SideGlassRendererPath = "Cube.154";
        private const string FrontGlassRendererPath = "Cube.004";
        private const string RogLogoRendererPath = "ROGTRANSPARENT";
        private const string RearPcieBracketRendererPath = "Cube.063";

        // Convention height in Unity units (meters) used to normalize an uncalibrated FBX
        // to a standard desktop PC tower scale (~0.45-0.50 units tall) without claiming
        // verified real-world manufacturer dimensions.
        private const float TargetNormalizedHeightUnits = 0.48f;
        private const float DefaultDesktopAspectRatio = 16f / 9f;
        private const float CameraVerticalFovDegrees = 45f;
        private const float CameraFramingMargin = 1.25f;
        private const int ConsoleChunkCharLimit = 7000;

        // Verified non-product renderer hierarchy path:
        // 'Cube' (Size ~10.20 x 0.20 x 9.31, Material) is the original white Sketchfab display platform.
        private static readonly HashSet<string> VerifiedExcludedRendererPaths = new HashSet<string>(StringComparer.Ordinal)
        {
            "Cube"
        };

        // Verified single-slot enclosure/chassis shell renderers sharing Material.006
        // (Cube.007 outer shell, Cube.002 PSU shroud, Plane.002 rear plate, Cube.056-060 PCIe slot covers).
        // Double-sided rendering with VFACE normal flipping prevents interior see-through walls AND
        // fixes inverted outer top-frame normals on Cube.007 (Poly[539]/Poly[567] at Y = 2.040).
        private static readonly HashSet<string> VerifiedChassisShellPaths = new HashSet<string>(StringComparer.Ordinal)
        {
            "Cube.007",
            "Cube.002",
            "Plane.002",
            "Cube.056",
            "Cube.057",
            "Cube.058",
            "Cube.059",
            "Cube.060"
        };

        // Meshes flagged in Editor.log with self-intersecting polygon import warnings.
        private static readonly HashSet<string> WarningFlaggedMeshes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Plane.004",
            "Plane.003",
            "Cube.009",
            "Plane"
        };

        /// <summary>
        /// Declarative specification for a verified non-destructive texture/material restoration.
        /// Every entry is grounded in direct binary FBX <c>Connections</c> (Texture -> Material -> Model)
        /// plus UV, spatial, and face-orientation verification.
        /// </summary>
        private readonly struct RestoredTextureMaterialSpec
        {
            public readonly string AssetPath;
            public readonly string MaterialName;
            public readonly string SourceMaterialName;
            public readonly string TextureAssetPath;
            public readonly bool UseDoubleSidedLit;
            public readonly float Metallic;
            public readonly float Smoothness;
            public readonly (string rendererPath, int slotIndex)[] Targets;

            public RestoredTextureMaterialSpec(
                string assetPath,
                string materialName,
                string sourceMaterialName,
                string textureAssetPath,
                bool useDoubleSidedLit,
                float metallic,
                float smoothness,
                params (string rendererPath, int slotIndex)[] targets)
            {
                AssetPath = assetPath;
                MaterialName = materialName;
                SourceMaterialName = sourceMaterialName;
                TextureAssetPath = textureAssetPath;
                UseDoubleSidedLit = useDoubleSidedLit;
                Metallic = metallic;
                Smoothness = smoothness;
                Targets = targets;
            }
        }

        // Complete table of all 10 FBX-verified material mappings restoring all 9 previously unlinked
        // textures (unlinked during Unity FBX import because FBX stores ".jpg" while disk files are ".jpeg").
        private static readonly RestoredTextureMaterialSpec[] VerifiedTextureRestorations =
        {
            // 1. Rear Motherboard I/O Panel: Cube.046 (det < 0, single-sided polygon facing +Z inward).
            //    Double-sided VFACE normal flip makes the I/O ports visible and properly lit from the rear (-Z).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_RearIOPanel.mat",
                materialName: "M_RearIOPanel",
                sourceMaterialName: "Material.032",
                textureAssetPath: "Assets/Models/PCCase/textures/mobo_pcb.jpeg",
                useDoubleSidedLit: true,
                metallic: 0.08f,
                smoothness: 0.35f,
                targets: new[] { ("Cube.046", 0) }),

            // 2. Corsair CX750 PSU Side Label: Cube.040 (quad facing +X through the side glass window).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_PsuSideLabel.mat",
                materialName: "M_PsuSideLabel",
                sourceMaterialName: "Material.028",
                textureAssetPath: "Assets/Models/PCCase/textures/corsairpsuside.jpeg",
                useDoubleSidedLit: false,
                metallic: 0.05f,
                smoothness: 0.35f,
                targets: new[] { ("Cube.040", 0) }),

            // 3. Corsair CX750M PSU Rear Panel: Cube.041 (rear face pointing -Z with cropped [0.23..0.76] V range).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_PsuRearPanel.mat",
                materialName: "M_PsuRearPanel",
                sourceMaterialName: "Material.029",
                textureAssetPath: "Assets/Models/PCCase/textures/corsair-cx750m-back.jpeg",
                useDoubleSidedLit: false,
                metallic: 0.12f,
                smoothness: 0.38f,
                targets: new[] { ("Cube.041", 0) }),

            // 4. Motherboard Main PCB & DIMM Slot Backing: Cube.009 + Cube.025/027/029/031 (Material.001).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_MotherboardMain.mat",
                materialName: "M_MotherboardMain",
                sourceMaterialName: "Material.001",
                textureAssetPath: "Assets/Models/PCCase/textures/ROG_maximus_xiii.jpeg",
                useDoubleSidedLit: false,
                metallic: 0.10f,
                smoothness: 0.42f,
                targets: new[]
                {
                    ("Cube.009", 0),
                    ("Cube.025", 0),
                    ("Cube.027", 0),
                    ("Cube.029", 0),
                    ("Cube.031", 0)
                }),

            // 5. Motherboard VRM / I/O Shroud Heatsink: Cube.042 (Material.027, det < 0 with minor flipped faces).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_MotherboardVrmShroud.mat",
                materialName: "M_MotherboardVrmShroud",
                sourceMaterialName: "Material.027",
                textureAssetPath: "Assets/Models/PCCase/textures/ROG_maximus_xiii.jpeg",
                useDoubleSidedLit: true,
                metallic: 0.20f,
                smoothness: 0.65f,
                targets: new[] { ("Cube.042", 0) }),

            // 6. RTX 2060 GPU Top Backplate: Cube.101 Submesh[08] (Material.071).
            //    Sub[08] sits at the GPU top plane (Y = -0.3499) with inverted -Y normals; VFACE double-sided
            //    rendering makes the backplate visible from above and lit properly instead of exposing Sub[24].
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_GpuBackplate.mat",
                materialName: "M_GpuBackplate",
                sourceMaterialName: "Material.071",
                textureAssetPath: "Assets/Models/PCCase/textures/Backsidertx2060.jpeg",
                useDoubleSidedLit: true,
                metallic: 0.12f,
                smoothness: 0.42f,
                targets: new[] { ("Cube.101", 8) }),

            // 7. RTX 2060 GPU Front/Underside PCB (TU106 die): Cube.101 Submesh[24] (Material.067).
            //    Sub[24] sits below Sub[08] (Y = -0.3659..-0.4458) with inverted +Y normals; VFACE double-sided
            //    rendering keeps it visible when inspecting from underneath without Z-fighting Sub[08].
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_GpuFrontPcb.mat",
                materialName: "M_GpuFrontPcb",
                sourceMaterialName: "Material.067",
                textureAssetPath: "Assets/Models/PCCase/textures/PCB-Front.jpeg",
                useDoubleSidedLit: true,
                metallic: 0.12f,
                smoothness: 0.45f,
                targets: new[] { ("Cube.101", 24) }),

            // 8. G.Skill Trident Z RGB RAM Side Heatspreaders: 8 side plates across 4 DIMMs (Material.046).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_RamHeatspreader.mat",
                materialName: "M_RamHeatspreader",
                sourceMaterialName: "Material.046",
                textureAssetPath: "Assets/Models/PCCase/textures/gskill tridentz rgb.jpeg",
                useDoubleSidedLit: false,
                metallic: 0.15f,
                smoothness: 0.45f,
                targets: new[]
                {
                    ("Cube.065", 0), ("Cube.067", 0),
                    ("Cube.072", 0), ("Cube.074", 0),
                    ("Cube.079", 0), ("Cube.081", 0),
                    ("Cube.086", 0), ("Cube.088", 0)
                }),

            // 9. DeepCool CF120 Plus Case Fan Center Hub Stickers: 6 fans (Material.043, UVs [0.42..0.59, 0.36..0.64]).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_FanHubSticker.mat",
                materialName: "M_FanHubSticker",
                sourceMaterialName: "Material.043",
                textureAssetPath: "Assets/Models/PCCase/textures/casefanrear.jpeg",
                useDoubleSidedLit: false,
                metallic: 0.05f,
                smoothness: 0.40f,
                targets: new[]
                {
                    ("Cylinder.049", 0), ("Cylinder.059", 0),
                    ("Cylinder.069", 0), ("Cylinder.079", 0),
                    ("Cylinder.089", 0), ("Cylinder.099", 0)
                }),

            // 10. WD Blue 1TB 3.5" Hard Drives: 2 stacked drive bays (Material.007).
            new RestoredTextureMaterialSpec(
                assetPath: "Assets/Materials/Module2/M_HddLabel.mat",
                materialName: "M_HddLabel",
                sourceMaterialName: "Material.007",
                textureAssetPath: "Assets/Models/PCCase/textures/hdd.jpeg",
                useDoubleSidedLit: false,
                metallic: 0.18f,
                smoothness: 0.48f,
                targets: new[] { ("Cube.001", 0), ("Cube.008", 0) })
        };

        // ---------------------------------------------------------------------
        // Menu Item 1: Read-Only Model & Material Diagnostics (Preview Scene)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Runs read-only diagnostics on the imported FBX inside an isolated Preview Scene,
        /// guaranteeing cleanup via <c>try/finally</c> so the currently open scene is untouched.
        /// </summary>
        [MenuItem("Prethesis/Module 2/Inspect Imported Model", priority = 10)]
        public static void InspectImportedModel()
        {
            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxAssetPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Module2SceneSetup] Could not find FBX asset at '{FbxAssetPath}'.");
                return;
            }

            Scene previewScene = default;
            GameObject tempInstance = null;

            try
            {
                previewScene = EditorSceneManager.NewPreviewScene();
                tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, previewScene);
                tempInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                tempInstance.transform.localScale = Vector3.one;

                LogHierarchyAndBoundsReport(fbxPrefab, tempInstance);
                LogLargestAndExteriorRenderersReport(tempInstance);
                LogGeometryAndWarningMeshReport(tempInstance);
                LogUvNormalsAndInteriorDiagnostics(tempInstance);
                LogMaterialAndTextureReport(tempInstance);
            }
            finally
            {
                if (tempInstance != null)
                {
                    UnityEngine.Object.DestroyImmediate(tempInstance);
                }

                if (previewScene.IsValid())
                {
                    EditorSceneManager.ClosePreviewScene(previewScene);
                }
            }
        }

        // ---------------------------------------------------------------------
        // Menu Item 2: Safe Inspection Scene Generation
        // ---------------------------------------------------------------------

        /// <summary>
        /// Validates shaders (including actual compiler error diagnostics via <c>ShaderUtil</c>),
        /// textures, product bounds, and target renderer/material slots in a read-only Preview Scene
        /// before touching persistent assets or the open scene, then builds <c>Module2Scene.unity</c>
        /// non-destructively while preserving <c>SampleScene.unity</c>, source FBX/textures, and
        /// existing Module 2 material GUIDs.
        /// </summary>
        [MenuItem("Prethesis/Module 2/Create Inspection Scene", priority = 20)]
        public static void CreateInspectionScene()
        {
            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxAssetPath);
            if (fbxPrefab == null)
            {
                EditorUtility.DisplayDialog(
                    "Missing Imported Model",
                    $"Cannot create Module2Scene because the FBX asset was not found at:\n{FbxAssetPath}",
                    "OK");
                return;
            }

            // Pre-flight validation inside an isolated Preview Scene BEFORE modifying the open scene
            // or writing any persistent material/VolumeProfile assets.
            if (!ValidatePrerequisitesBeforeRegeneration(fbxPrefab, out string validationError))
            {
                Debug.LogError($"[Module2SceneSetup] Pre-flight validation failed. Existing scene and persistent assets were preserved untouched.\n{validationError}");
                EditorUtility.DisplayDialog(
                    "Scene Generation Pre-Flight Failed",
                    $"Existing scene and persistent assets were NOT modified.\n\nReason:\n{validationError}",
                    "OK");
                return;
            }

            if (File.Exists(SceneOutputPath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Overwrite Module2Scene?",
                    $"'{SceneOutputPath}' already exists.\n\n" +
                    "Proceeding will regenerate Module2Scene.unity while preserving existing Module2 material GUIDs, " +
                    "restored texture mappings, SampleScene.unity, and original FBX/texture files.\n\n" +
                    "Do you want to overwrite Module2Scene.unity?",
                    "Overwrite",
                    "Cancel");

                if (!overwrite)
                {
                    Debug.Log("[Module2SceneSetup] Scene creation cancelled by user.");
                    return;
                }
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[Module2SceneSetup] Cancelled while saving current scene changes.");
                return;
            }

            string previousScenePath = SceneManager.GetActiveScene().path;

            EnsureDirectoryExists("Assets/Scenes");
            EnsureDirectoryExists("Assets/Settings");
            EnsureDirectoryExists(Module2MaterialsFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            try
            {
                // 1. Create ProductRoot as the normalization parent Transform and instantiate the FBX
                //    without unpacking, preserving prefab and .meta GUID links.
                GameObject productRoot = new GameObject("ProductRoot");
                productRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                productRoot.transform.localScale = Vector3.one;

                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, scene);
                modelInstance.name = "PCCase_Imported";
                modelInstance.transform.SetParent(productRoot.transform, worldPositionStays: false);
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;

                int disabledEmbeddedComponents = DisableEmbeddedCamerasAndLights(modelInstance);
                int excludedPlatformRenderers = DisableVerifiedExcludedRenderers(modelInstance);

                // 2. Apply verified non-destructive material & texture restorations (each checks exact
                //    renderer path, exact material slot index, and expected source material name).
                int glassConfiguredCount = ConfigureVerifiedGlassPanels(modelInstance);
                int doubleSidedChassisCount = ConfigureVerifiedChassisShell(modelInstance);
                bool rearPcieBracketConfigured = ConfigureVerifiedRearPcieBracket(modelInstance);
                bool rogLogoConfigured = ConfigureVerifiedRogLogo(modelInstance);

                int expectedTextureAssets = VerifiedTextureRestorations.Length;
                int expectedTextureSlots = VerifiedTextureRestorations.Sum(spec => spec.Targets.Length);
                int assignedTextureSlots = ConfigureVerifiedRestoredTextures(
                    modelInstance,
                    out int configuredTextureAssets,
                    out int failedTextureSlots);

                bool textureRestorationComplete =
                    configuredTextureAssets == expectedTextureAssets &&
                    assignedTextureSlots == expectedTextureSlots &&
                    failedTextureSlots == 0;
                string textureRestorationStatus = textureRestorationComplete ? "COMPLETE" : "INCOMPLETE";

                if (!textureRestorationComplete)
                {
                    Debug.LogWarning(
                        $"[Module2SceneSetup] Texture restoration is {textureRestorationStatus}: " +
                        $"Material Assets={configuredTextureAssets}/{expectedTextureAssets}, " +
                        $"ExpectedSlots={expectedTextureSlots}, AssignedSlots={assignedTextureSlots}, FailedSlots={failedTextureSlots}.");
                }

                // 3. Measure product-only world bounds (excluding 'Cube').
                if (!TryCalculateProductBounds(modelInstance, out Bounds rawProductBounds, out int activeProductRenderers) ||
                    rawProductBounds.size.y <= 0.0001f ||
                    rawProductBounds.size.sqrMagnitude <= 0.000001f)
                {
                    throw new InvalidOperationException("Failed to compute valid product-only bounds from active renderers.");
                }

                // 4. Normalize uniform scale on ProductRoot (preserving aspect ratio) and align bottom at Y = 0.
                float uniformScale = TargetNormalizedHeightUnits / rawProductBounds.size.y;
                productRoot.transform.localScale = Vector3.one * uniformScale;

                if (!TryCalculateProductBounds(modelInstance, out Bounds scaledBounds, out _))
                {
                    throw new InvalidOperationException("Failed to recalculate scaled product bounds.");
                }

                Vector3 alignmentShift = new Vector3(
                    -scaledBounds.center.x,
                    -scaledBounds.min.y,
                    -scaledBounds.center.z);
                productRoot.transform.position += alignmentShift;

                TryCalculateProductBounds(modelInstance, out Bounds normalizedProductBounds, out _);

                // 5. Place CameraTarget at the center of normalized product-only bounds and determine
                //    the front-and-glass-side horizontal viewing direction.
                Vector2 viewHorizontalDir = DetermineFrontAndGlassDirections(modelInstance, normalizedProductBounds);
                GameObject cameraTarget = new GameObject("CameraTarget");
                cameraTarget.transform.position = normalizedProductBounds.center;

                // 6. Configure perspective Main Camera, neutral studio lighting, neutral reflection skybox,
                //    and URP post-processing Volume.
                GameObject mainCameraObj = CreateAndFrameMainCamera(
                    cameraTarget.transform.position,
                    normalizedProductBounds,
                    viewHorizontalDir);

                CreateStudioLighting(cameraTarget.transform.position, viewHorizontalDir);
                ConfigureAmbientSkyboxAndVolume();

                // 7. Save Module2Scene.unity and register as primary enabled build scene.
                bool saved = EditorSceneManager.SaveScene(scene, SceneOutputPath);
                if (!saved)
                {
                    throw new IOException($"Unity could not save scene to '{SceneOutputPath}'.");
                }

                RegisterBuildScenes();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Selection.activeGameObject = cameraTarget;

                Debug.Log(
                    $"[Module2SceneSetup] Created '{SceneOutputPath}' successfully.\n" +
                    $"- Active Product Renderers: {activeProductRenderers} | Disabled Platform Renderers ('Cube'): {excludedPlatformRenderers}\n" +
                    $"- Tempered Glass Panels: {glassConfiguredCount}/2 | Double-Sided Chassis Renderers (VFACE): {doubleSidedChassisCount}/{VerifiedChassisShellPaths.Count} | Rear PCIe Bracket ('Cube.063'): {rearPcieBracketConfigured} | ROG Logo Cutout: {rogLogoConfigured}\n" +
                    $"- Texture Restoration ({textureRestorationStatus}): Material Assets={configuredTextureAssets}/{expectedTextureAssets} | Slots Expected={expectedTextureSlots}, Assigned={assignedTextureSlots}, Failed={failedTextureSlots}\n" +
                    $"- Raw Product-Only Size: {rawProductBounds.size:F4} | Uniform Scale: {uniformScale:F4}\n" +
                    $"- Normalized Product Bounds Center: {normalizedProductBounds.center:F4}, Size: {normalizedProductBounds.size:F4}\n" +
                    $"- CameraTarget: {cameraTarget.transform.position:F4} | Main Camera: {mainCameraObj.transform.position:F4} (FOV {CameraVerticalFovDegrees} deg)\n" +
                    $"- Disabled Embedded Cameras/Lights: {disabledEmbeddedComponents} | SampleScene.unity and original FBX/textures preserved untouched.");
            }
            catch (Exception ex)
            {
                Debug.LogError(
                    $"[Module2SceneSetup] Scene regeneration failed: {ex.Message}\n" +
                    "Note: Reopening the previous scene does not automatically roll back persistent material or VolumeProfile assets modified before the failure.\n" +
                    $"{ex.StackTrace}");
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
                EditorUtility.DisplayDialog(
                    "Scene Generation Failed",
                    $"An error occurred while building Module2Scene:\n{ex.Message}\n\n" +
                    "The previous saved scene has been reopened, but any persistent material or VolumeProfile assets already updated are not automatically rolled back.",
                    "OK");
            }
        }

        // ---------------------------------------------------------------------
        // Menu Item 3+: Practical Scene View Visual Selection Helpers
        // ---------------------------------------------------------------------

        [MenuItem("Prethesis/Module 2/Select/Glass Panels (Cube.154 Side, Cube.004 Front)", priority = 40)]
        public static void SelectGlassPanels()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => string.Equals(r.gameObject.name, SideGlassRendererPath, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(r.gameObject.name, FrontGlassRendererPath, StringComparison.OrdinalIgnoreCase))
                .ToList();

            SelectAndFrameRenderers("Tempered Glass Panels (Cube.154 & Cube.004)", modelRoot.transform, matches);
        }

        [MenuItem("Prethesis/Module 2/Select/Exterior Chassis Shell (M_ChassisShell)", priority = 41)]
        public static void SelectExteriorChassisCandidates()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => VerifiedChassisShellPaths.Contains(r.gameObject.name) ||
                            string.Equals(r.gameObject.name, "Cube.003", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(r.gameObject.name, "Cube.063", StringComparison.OrdinalIgnoreCase))
                .ToList();

            SelectAndFrameRenderers("Exterior Chassis & Rear PCIe Enclosure Components", modelRoot.transform, matches);
        }

        [MenuItem("Prethesis/Module 2/Select/Cube.101 (34-Submesh Interior Assembly)", priority = 42)]
        public static void SelectCube101InteriorAssembly()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => string.Equals(r.gameObject.name, "Cube.101", StringComparison.OrdinalIgnoreCase))
                .ToList();

            SelectAndFrameRenderers("Cube.101 (34-Submesh GPU Assembly)", modelRoot.transform, matches);
        }

        [MenuItem("Prethesis/Module 2/Select/Restored Rear I/O, PSU & PCIe Targets", priority = 43)]
        public static void SelectRestoredRearAndPsuTargets()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            var targetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Cube.046", "Cube.040", "Cube.041", "Cube.063"
            };
            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => targetNames.Contains(r.gameObject.name))
                .ToList();

            SelectAndFrameRenderers("Rear I/O (Cube.046), PSU (Cube.040/041) & PCIe Bracket (Cube.063)", modelRoot.transform, matches);
        }

        [MenuItem("Prethesis/Module 2/Select/Warning Meshes (Plane.003, Plane.004, Cube.009, Plane)", priority = 44)]
        public static void SelectWarningMeshes()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r =>
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    string meshName = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : string.Empty;
                    return WarningFlaggedMeshes.Contains(r.gameObject.name) || WarningFlaggedMeshes.Contains(meshName);
                })
                .ToList();

            SelectAndFrameRenderers("Warning-Flagged Meshes", modelRoot.transform, matches);
        }

        [MenuItem("Prethesis/Module 2/Select/Textured & Logo Renderers", priority = 45)]
        public static void SelectTexturedAndLogoRenderers()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.sharedMaterials.Any(m => m != null && GetAssignedTextureProperties(m).Count > 0))
                .ToList();

            SelectAndFrameRenderers("Textured & Logo Renderers", modelRoot.transform, matches);
        }

        [MenuItem("Prethesis/Module 2/Select/Cube.091 (Default Lit Material)", priority = 46)]
        public static void SelectCube091()
        {
            if (!TryFindModelRootInActiveScene(out GameObject modelRoot)) return;

            List<Renderer> matches = modelRoot.GetComponentsInChildren<Renderer>(true)
                .Where(r => string.Equals(r.gameObject.name, "Cube.091", StringComparison.OrdinalIgnoreCase))
                .ToList();

            SelectAndFrameRenderers("Cube.091 (Default Lit Material)", modelRoot.transform, matches);
        }

        // ---------------------------------------------------------------------
        // Diagnostic Helpers (Read-Only)
        // ---------------------------------------------------------------------

        private static void LogHierarchyAndBoundsReport(GameObject prefabAsset, GameObject instance)
        {
            Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
            MeshFilter[] meshFilters = instance.GetComponentsInChildren<MeshFilter>(true);
            MeshRenderer[] meshRenderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            SkinnedMeshRenderer[] skinnedRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Camera[] cameras = instance.GetComponentsInChildren<Camera>(true);
            Light[] lights = instance.GetComponentsInChildren<Light>(true);

            int maxDepth = 0;
            foreach (Transform t in transforms)
            {
                maxDepth = Mathf.Max(maxDepth, GetRelativeDepth(t, instance.transform));
            }

            TryCalculateRendererBounds(instance, null, out Bounds allBounds);
            TryCalculateProductBounds(instance, out Bounds productBounds, out int productCount);

            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 2 Model Inspection 1/6] Hierarchy, Cameras/Lights & Product Bounds ===");
            sb.AppendLine($"Asset Path: {FbxAssetPath}");
            sb.AppendLine($"Root Name: {prefabAsset.name} | Prefab Local Scale: {prefabAsset.transform.localScale}");
            sb.AppendLine($"Total Transform Nodes: {transforms.Length} | Max Hierarchy Depth: {maxDepth}");
            sb.AppendLine($"MeshFilters: {meshFilters.Length} | MeshRenderers: {meshRenderers.Length} | SkinnedMeshRenderers: {skinnedRenderers.Length}");
            sb.AppendLine($"Embedded Cameras: {cameras.Length} | Embedded Lights: {lights.Length}");
            sb.AppendLine($"Combined Bounds (All): Center={allBounds.center:F4}, Size={allBounds.size:F4}");
            sb.AppendLine($"Product-Only Bounds (Excl. [{string.Join(", ", VerifiedExcludedRendererPaths)}], {productCount} renderers): Center={productBounds.center:F4}, Size={productBounds.size:F4}, Min={productBounds.min:F4}, Max={productBounds.max:F4}");
            Debug.Log(sb.ToString());
        }

        private static void LogLargestAndExteriorRenderersReport(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            var ordered = renderers
                .Select(r => new
                {
                    Path = GetHierarchyPath(r.transform, instance.transform),
                    Bounds = r.bounds,
                    Footprint = r.bounds.size.x * r.bounds.size.z,
                    Materials = string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "<null>"))
                })
                .OrderByDescending(x => x.Footprint)
                .Take(15)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 2 Model Inspection 2/6] Top 15 Renderers by Horizontal XZ Footprint ===");
            foreach (var item in ordered)
            {
                sb.AppendLine(
                    $"  - Path='{item.Path}' | XZArea={item.Footprint:F3} | Size={item.Bounds.size:F3} | " +
                    $"Center={item.Bounds.center:F3} | Materials=[{item.Materials}]");
            }
            Debug.Log(sb.ToString());
        }

        private static void LogGeometryAndWarningMeshReport(GameObject instance)
        {
            MeshFilter[] meshFilters = instance.GetComponentsInChildren<MeshFilter>(true);
            SkinnedMeshRenderer[] skinnedRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            var uniqueMeshes = new HashSet<Mesh>();
            long totalVertices = 0;
            long totalTriangles = 0;
            int totalSubMeshes = 0;

            var warningMeshDetails = new List<string>();
            var heavyMeshes = new List<(string path, int verts, int tris, int subMeshes, Bounds bounds, string materials)>();

            foreach (MeshFilter mf in meshFilters)
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null) continue;

                uniqueMeshes.Add(mesh);
                int verts = mesh.vertexCount;
                int tris = CountMeshTriangles(mesh);
                int subs = mesh.subMeshCount;
                totalVertices += verts;
                totalTriangles += tris;
                totalSubMeshes += subs;

                Renderer r = mf.GetComponent<Renderer>();
                Bounds b = r != null ? r.bounds : mesh.bounds;
                string relPath = GetHierarchyPath(mf.transform, instance.transform);
                string matNames = r != null
                    ? string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "<null>"))
                    : "<no renderer>";

                heavyMeshes.Add((relPath, verts, tris, subs, b, matNames));

                if (WarningFlaggedMeshes.Contains(mesh.name) || WarningFlaggedMeshes.Contains(mf.gameObject.name))
                {
                    warningMeshDetails.Add(
                        $"  - Path='{relPath}', Mesh='{mesh.name}': verts={verts:N0}, tris={tris:N0}, subMeshes={subs}, " +
                        $"WorldSize={b.size:F4}, WorldCenter={b.center:F4}, Materials=[{matNames}]");
                }
            }

            foreach (SkinnedMeshRenderer smr in skinnedRenderers)
            {
                Mesh mesh = smr.sharedMesh;
                if (mesh == null) continue;
                uniqueMeshes.Add(mesh);
                totalVertices += mesh.vertexCount;
                totalTriangles += CountMeshTriangles(mesh);
                totalSubMeshes += mesh.subMeshCount;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 2 Model Inspection 3/6] Geometry Complexity & Warning Meshes ===");
            sb.AppendLine($"Unique Meshes: {uniqueMeshes.Count} | Vertices: {totalVertices:N0} | Triangles: {totalTriangles:N0} | SubMeshes: {totalSubMeshes}");
            foreach (string line in warningMeshDetails) sb.AppendLine(line);
            sb.AppendLine("Top 10 Heaviest Meshes:");
            foreach (var item in heavyMeshes.OrderByDescending(x => x.tris).Take(10))
            {
                sb.AppendLine($"  - Path='{item.path}': tris={item.tris:N0}, subMeshes={item.subMeshes}, Size={item.bounds.size:F3}, Materials=[{item.materials}]");
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Audits UV channel status (missing vs. collapsed vs. spanned), negative-scale handedness,
        /// geometric triangle-winding front normals, and inverse-transpose shading normals on key
        /// structural/untextured renderers and all 34 submeshes of <c>Cube.101</c>.
        /// </summary>
        private static void LogUvNormalsAndInteriorDiagnostics(GameObject instance)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 2 Model Inspection 4/6] UV, Handedness, Winding & Inverse-Transpose Normal Audit ===");
            sb.AppendLine("Candidate Untextured / Structural Renderers (excl. Cube, Cylinder*, Text*, Bezier*):");

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true).OrderBy(x => x.gameObject.name))
            {
                string path = GetHierarchyPath(r.transform, instance.transform);
                if (path == "Cube" ||
                    path.StartsWith("Text", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("Bezier", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("Cylinder", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;

                Vector3 size = r.bounds.size;
                bool isThin = Mathf.Min(size.x, Mathf.Min(size.y, size.z)) < 0.03f;
                bool hasWhiteMat = r.sharedMaterials.Any(IsWhiteUntexturedCandidate);
                bool isKeyStructural = path == "Cube.007" || path == "Cube.002" || path == "Cube.003" ||
                                       path == "Cube.005" || path == "Cube.050" || path == "Cube.063" ||
                                       path == "Cube.095" || path == "Plane" || path == "Plane.002" ||
                                       path == "Cube.009" || path == "Cube.154" || path == "Cube.004";

                if (!isThin && !hasWhiteMat && !isKeyStructural) continue;

                AnalyzeMeshUvWindingAndNormals(
                    mesh,
                    r.transform,
                    submeshIndex: -1,
                    out string uvSummary,
                    out bool hasNegativeScale,
                    out Vector3 geomFrontNormal,
                    out Vector3 shadingNormal);

                string mats = string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "<null>"));
                sb.AppendLine(
                    $"  - '{path}': Size={size:F3}, Center={r.bounds.center:F3}, UV={uvSummary}, " +
                    $"NegScale={hasNegativeScale}, GeomFront={geomFrontNormal:F2}, ShadingN_InvT={shadingNormal:F2}, Mats=[{mats}]");
            }

            Renderer cube101 = FindRendererByPath(instance, "Cube.101");
            if (cube101 != null)
            {
                MeshFilter mf101 = cube101.GetComponent<MeshFilter>();
                Mesh mesh101 = mf101 != null ? mf101.sharedMesh : null;
                if (mesh101 != null)
                {
                    Vector3[] verts = mesh101.vertices;
                    Material[] mats = cube101.sharedMaterials;
                    sb.AppendLine($"Cube.101 Submesh UV, Winding & Normal Audit ({mesh101.subMeshCount} submeshes):");

                    for (int sub = 0; sub < mesh101.subMeshCount; sub++)
                    {
                        int[] indices = mesh101.GetTriangles(sub);
                        Bounds b = new Bounds();
                        bool init = false;
                        for (int i = 0; i < indices.Length; i++)
                        {
                            Vector3 wp = cube101.transform.TransformPoint(verts[indices[i]]);
                            if (!init) { b = new Bounds(wp, Vector3.zero); init = true; }
                            else { b.Encapsulate(wp); }
                        }

                        AnalyzeMeshUvWindingAndNormals(
                            mesh101,
                            cube101.transform,
                            submeshIndex: sub,
                            out string uvSummary,
                            out bool hasNegativeScale,
                            out Vector3 geomFrontNormal,
                            out Vector3 shadingNormal);

                        string matName = sub < mats.Length && mats[sub] != null ? mats[sub].name : "<null>";
                        sb.AppendLine(
                            $"  - Sub[{sub:D2}] Mat='{matName}' tris={indices.Length / 3}: Size={b.size:F3}, Center={b.center:F3}, " +
                            $"UV={uvSummary}, NegScale={hasNegativeScale}, GeomFront={geomFrontNormal:F2}, ShadingN_InvT={shadingNormal:F2}");
                    }
                }
            }

            LogTextInChunks(sb.ToString(), "Module 2 Model Inspection 4/6");
        }

        /// <summary>
        /// Audits extracted vs. referenced materials and counts texture references separately for:
        /// (1) active product renderers, (2) excluded non-product renderers (e.g., 'Cube'), and
        /// (3) unreferenced extracted or external project materials.
        /// </summary>
        private static void LogMaterialAndTextureReport(GameObject instance)
        {
            string[] materialGuids = AssetDatabase.FindAssets("t:Material", new[] { ExtractedMaterialsFolder });
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture", new[] { ExtractedTexturesFolder });

            var extractedMaterials = new HashSet<Material>();
            foreach (string guid in materialGuids)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat != null) extractedMaterials.Add(mat);
            }

            var allTexturesInFolder = new Dictionary<Texture, string>();
            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Texture tex = AssetDatabase.LoadAssetAtPath<Texture>(path);
                if (tex != null) allTexturesInFolder[tex] = path;
            }

            var materialToNodes = new Dictionary<Material, List<string>>();
            var activeProductMaterials = new HashSet<Material>();
            var excludedOnlyMaterials = new HashSet<Material>();

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                string nodePath = GetHierarchyPath(r.transform, instance.transform);
                bool isExcluded = VerifiedExcludedRendererPaths.Contains(nodePath) || !r.enabled;

                foreach (Material mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    if (!materialToNodes.TryGetValue(mat, out List<string> nodes))
                    {
                        nodes = new List<string>();
                        materialToNodes[mat] = nodes;
                    }
                    nodes.Add(nodePath);

                    if (isExcluded) excludedOnlyMaterials.Add(mat);
                    else activeProductMaterials.Add(mat);
                }
            }
            excludedOnlyMaterials.ExceptWith(activeProductMaterials);

            var activeProductTextures = new HashSet<Texture>();
            var unusedOrExternalTextures = new HashSet<Texture>();

            // Collect textures referenced by active product renderers first.
            var activeTexturedMaterialLines = new List<string>();
            foreach (Material mat in activeProductMaterials.OrderBy(m => m.name))
            {
                List<(string propName, Texture tex)> texProps = GetAssignedTextureProperties(mat);
                if (texProps.Count == 0) continue;

                foreach (var pair in texProps) activeProductTextures.Add(pair.tex);
                string propSummary = string.Join(", ", texProps.Select(p => $"{p.propName}={p.tex.name}"));
                activeTexturedMaterialLines.Add($"  - {mat.name}: [{propSummary}], ActiveRefs={CountNodes(materialToNodes, mat)}");
            }

            // Separately inspect unreferenced extracted materials or external Module2 materials.
            var otherMaterials = new HashSet<Material>(extractedMaterials);
            otherMaterials.UnionWith(excludedOnlyMaterials);
            otherMaterials.ExceptWith(activeProductMaterials);

            var externalOnlyTexturedLines = new List<string>();
            foreach (Material mat in otherMaterials.OrderBy(m => m.name))
            {
                List<(string propName, Texture tex)> texProps = GetAssignedTextureProperties(mat);
                if (texProps.Count == 0) continue;

                foreach (var pair in texProps)
                {
                    if (!activeProductTextures.Contains(pair.tex))
                    {
                        unusedOrExternalTextures.Add(pair.tex);
                    }
                }
                string propSummary = string.Join(", ", texProps.Select(p => $"{p.propName}={p.tex.name}"));
                externalOnlyTexturedLines.Add($"  - {mat.name} (unused/excluded): [{propSummary}]");
            }

            var unassignedOnActiveProduct = allTexturesInFolder.Keys
                .Where(t => !activeProductTextures.Contains(t))
                .Select(t => $"  - {t.name} ({t.width}x{t.height})")
                .OrderBy(s => s)
                .ToList();

            var sb5 = new StringBuilder();
            sb5.AppendLine("=== [Module 2 Model Inspection 5/6] Materials & Separated Texture Reference Audit ===");
            sb5.AppendLine(
                $"Extracted Materials: {extractedMaterials.Count} | Active Product Materials: {activeProductMaterials.Count} | " +
                $"Excluded-Only Materials: {excludedOnlyMaterials.Count}");
            sb5.AppendLine(
                $"Textures in Folder: {allTexturesInFolder.Count} | Referenced on Active Product: {activeProductTextures.Count} | " +
                $"Referenced Only on Unused/Excluded Materials: {unusedOrExternalTextures.Count} | Unassigned on Active Product: {unassignedOnActiveProduct.Count}");
            sb5.AppendLine("Textured Active Product Materials:");
            foreach (string line in activeTexturedMaterialLines) sb5.AppendLine(line);
            if (externalOnlyTexturedLines.Count > 0)
            {
                sb5.AppendLine("Textured Unused/Excluded Materials:");
                foreach (string line in externalOnlyTexturedLines) sb5.AppendLine(line);
            }
            sb5.AppendLine("Textures Unassigned on Active Product Renderers:");
            foreach (string line in unassignedOnActiveProduct) sb5.AppendLine(line);
            Debug.Log(sb5.ToString());

            var sb6 = new StringBuilder();
            sb6.AppendLine("=== [Module 2 Model Inspection 6/6] Complete Material-to-Renderer Mapping ===");
            foreach (var kvp in materialToNodes.OrderByDescending(k => k.Value.Count).ThenBy(k => k.Key.name))
            {
                Material mat = kvp.Key;
                string origin = ClassifyMaterialOrigin(mat, extractedMaterials);
                Color col = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                sb6.AppendLine($"  - {mat.name} [{origin}, color=({col.r:F2},{col.g:F2},{col.b:F2},{col.a:F2}), refs={kvp.Value.Count}]: {string.Join(", ", kvp.Value)}");
            }
            LogTextInChunks(sb6.ToString(), "Module 2 Model Inspection 6/6");
        }

        // ---------------------------------------------------------------------
        // Pre-Flight Validation & Verified Material / Texture Restoration Helpers
        // ---------------------------------------------------------------------

        /// <summary>
        /// Validates shaders (including actual compiler errors via <c>ShaderUtil</c>), textures,
        /// product-only bounds, and all required target renderer/material slots inside a temporary
        /// read-only Preview Scene before modifying persistent assets or closing the active scene.
        /// </summary>
        private static bool ValidatePrerequisitesBeforeRegeneration(GameObject fbxPrefab, out string errorMessage)
        {
            var issues = new List<string>();

            ValidateShaderCompilation(UrpLitShaderName, issues);
            ValidateShaderCompilation(DoubleSidedLitShaderName, issues);

            foreach (RestoredTextureMaterialSpec spec in VerifiedTextureRestorations)
            {
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(spec.TextureAssetPath) == null)
                {
                    issues.Add($"Missing required texture '{spec.TextureAssetPath}' for '{spec.MaterialName}'.");
                }
            }

            Scene previewScene = default;
            GameObject tempInstance = null;
            try
            {
                previewScene = EditorSceneManager.NewPreviewScene();
                tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, previewScene);
                tempInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                tempInstance.transform.localScale = Vector3.one;

                if (!TryCalculateProductBounds(tempInstance, out Bounds bounds, out int activeCount) ||
                    activeCount == 0 ||
                    bounds.size.y <= 0.0001f ||
                    bounds.size.sqrMagnitude <= 0.000001f)
                {
                    issues.Add("Could not compute valid non-zero product-only bounds from the imported FBX.");
                }

                // Pre-validate every required target renderer, slot index, and material identity
                // BEFORE any persistent material asset under Assets/Materials/Module2/ is created/edited.
                ValidateTargetSlot(tempInstance, SideGlassRendererPath, 0, "Material.003", "M_TemperedGlass", issues);
                ValidateTargetSlot(tempInstance, FrontGlassRendererPath, 0, "Material.003", "M_TemperedGlass", issues);
                foreach (string chassisPath in VerifiedChassisShellPaths)
                {
                    ValidateTargetSlot(tempInstance, chassisPath, 0, "Material.006", "M_ChassisShell", issues);
                }
                ValidateTargetSlot(tempInstance, RearPcieBracketRendererPath, 0, "Material.038", "M_RearPcieBracket", issues);
                ValidateTargetSlot(tempInstance, RogLogoRendererPath, 0, "ROGTRANSPARENT", "M_ROGLogo", issues);

                foreach (RestoredTextureMaterialSpec spec in VerifiedTextureRestorations)
                {
                    foreach (var (rendererPath, slotIndex) in spec.Targets)
                    {
                        ValidateTargetSlot(tempInstance, rendererPath, slotIndex, spec.SourceMaterialName, spec.MaterialName, issues);
                    }
                }
            }
            finally
            {
                if (tempInstance != null) UnityEngine.Object.DestroyImmediate(tempInstance);
                if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
            }

            errorMessage = string.Join("\n", issues);
            return issues.Count == 0;
        }

        private static void ValidateShaderCompilation(string shaderName, List<string> issues)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                issues.Add($"Required shader '{shaderName}' was not found.");
                return;
            }

            if (!shader.isSupported)
            {
                issues.Add($"Required shader '{shaderName}' is not supported on the active graphics API.");
            }

            bool hasCompilerError = ShaderUtil.ShaderHasError(shader);
            ShaderMessage[] messages = ShaderUtil.GetShaderMessages(shader);
            var errorMessages = messages != null
                ? messages.Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToList()
                : new List<ShaderMessage>();

            if (hasCompilerError || errorMessages.Count > 0)
            {
                if (errorMessages.Count > 0)
                {
                    foreach (ShaderMessage msg in errorMessages.Take(3))
                    {
                        issues.Add($"Shader '{shaderName}' compile error (line {msg.line}): {msg.message}");
                    }
                }
                else
                {
                    issues.Add($"Shader '{shaderName}' reported compilation errors via ShaderUtil.ShaderHasError.");
                }
            }
        }

        private static void ValidateTargetSlot(
            GameObject modelRoot,
            string rendererPath,
            int slotIndex,
            string expectedSourceMaterialName,
            string replacementMaterialName,
            List<string> issues)
        {
            Renderer r = FindRendererByPath(modelRoot, rendererPath);
            if (r == null)
            {
                issues.Add($"Required renderer '{rendererPath}' was not found for '{replacementMaterialName}'.");
                return;
            }

            Material[] mats = r.sharedMaterials;
            if (slotIndex < 0 || slotIndex >= mats.Length)
            {
                issues.Add($"Slot [{slotIndex}] is out of range for '{rendererPath}' (length {mats.Length}, target '{replacementMaterialName}').");
                return;
            }

            string currentName = mats[slotIndex] != null ? mats[slotIndex].name : "<null>";
            bool matches =
                string.Equals(currentName, expectedSourceMaterialName, StringComparison.Ordinal) ||
                string.Equals(currentName, replacementMaterialName, StringComparison.Ordinal);

            if (!matches)
            {
                issues.Add(
                    $"Target mismatch on '{rendererPath}' slot [{slotIndex}]: " +
                    $"expected '{expectedSourceMaterialName}' or '{replacementMaterialName}', found '{currentName}'.");
            }
        }

        private static int ConfigureVerifiedGlassPanels(GameObject modelRoot)
        {
            Material glassMaterial = GetOrCreateTemperedGlassMaterial();
            if (glassMaterial == null) return 0;

            int appliedCount = 0;
            foreach (string glassPath in new[] { SideGlassRendererPath, FrontGlassRendererPath })
            {
                if (!TryAssignMaterialToVerifiedSlot(
                        modelRoot,
                        glassPath,
                        slotIndex: 0,
                        expectedSourceMaterialName: "Material.003",
                        replacementMaterial: glassMaterial,
                        out Renderer glassRenderer))
                {
                    continue;
                }

                // Disable shadow casting on transparent glass so interior/front RGB fans remain well-lit.
                glassRenderer.shadowCastingMode = ShadowCastingMode.Off;
                appliedCount++;
            }

            return appliedCount;
        }

        private static Material GetOrCreateTemperedGlassMaterial()
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
            {
                Debug.LogWarning($"[Module2SceneSetup] Could not find '{UrpLitShaderName}' shader.");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TemperedGlassMaterialPath);
            if (mat == null)
            {
                mat = new Material(urpLit) { name = "M_TemperedGlass" };
                AssetDatabase.CreateAsset(mat, TemperedGlassMaterialPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            // Standard Alpha blending (NOT premultiplied specular washout) keeps tempered glass crisp:
            // - _BlendModePreserveSpecular = 0 disables _ALPHAPREMULTIPLY_ON in URP Lit
            // - Dark cool tint at low alpha (0.06) avoids white fogging over dark interiors
            // - CullMode.Off ensures zero-thickness Cube.004 and Cube.154 remain visible from all angles.
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_BlendModePreserveSpecular", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
            mat.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);

            mat.SetColor("_BaseColor", new Color(0.10f, 0.14f, 0.20f, 0.06f));
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.78f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetShaderPassEnabled("ShadowCaster", false);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static int ConfigureVerifiedChassisShell(GameObject modelRoot)
        {
            Material chassisMat = GetOrCreateChassisShellMaterial();
            if (chassisMat == null) return 0;

            int updated = 0;
            foreach (string path in VerifiedChassisShellPaths)
            {
                if (TryAssignMaterialToVerifiedSlot(
                        modelRoot,
                        path,
                        slotIndex: 0,
                        expectedSourceMaterialName: "Material.006",
                        replacementMaterial: chassisMat,
                        out _))
                {
                    updated++;
                }
            }
            return updated;
        }

        private static Material GetOrCreateChassisShellMaterial()
        {
            Shader doubleSidedShader = Shader.Find(DoubleSidedLitShaderName);
            if (doubleSidedShader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ChassisShellMaterialPath);
            if (mat == null)
            {
                Material sourceMat = AssetDatabase.LoadAssetAtPath<Material>(SourceChassisMaterialPath);
                mat = sourceMat != null
                    ? new Material(sourceMat) { name = "M_ChassisShell" }
                    : new Material(doubleSidedShader) { name = "M_ChassisShell" };
                AssetDatabase.CreateAsset(mat, ChassisShellMaterialPath);
            }

            // Upgrade to Prethesis/URP Lit Double Sided (preserving existing .mat GUID):
            // 1. Flips normalWS on back-facing fragments (IS_FRONT_VFACE) so Cube.007's inverted outer top
            //    frame (Poly[539]/Poly[567], normal -Y) receives direct overhead light instead of turning dark.
            // 2. ShadowCaster uses Cull Back so those inverted outer top faces never self-shadow themselves.
            // 3. Neutral silver-gray base color (0.84, 0.84, 0.85) eliminates the previous cool blue tint
            //    while keeping the metallic top frame visually distinct from dark ventilation meshes.
            mat.shader = doubleSidedShader;
            ConfigureOpaquePbrMaterialProperties(
                mat,
                texture: null,
                baseColor: new Color(0.84f, 0.84f, 0.85f, 1.0f),
                metallic: 0.12f,
                smoothness: 0.52f,
                cullMode: CullMode.Off);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Fixes the remaining interior see-through opening near the rear PCIe expansion slots
        /// (below and beside the GPU). Binary FBX inspection confirmed <c>Cube.063</c> (<c>Material.038</c>,
        /// X=[-8.11..-7.60], Y=[-1.58..-0.24], Z=[-1.64..-1.49]) has 19 outward <c>-Z</c> faces and 0 inward
        /// <c>+Z</c> faces, causing it to disappear via back-face culling when viewed through the side glass.
        /// </summary>
        private static bool ConfigureVerifiedRearPcieBracket(GameObject modelRoot)
        {
            Shader doubleSidedShader = Shader.Find(DoubleSidedLitShaderName);
            if (doubleSidedShader == null) return false;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RearPcieBracketMaterialPath);
            if (mat == null)
            {
                Material sourceMat = AssetDatabase.LoadAssetAtPath<Material>(SourceRearPcieMaterialPath);
                mat = sourceMat != null
                    ? new Material(sourceMat) { name = "M_RearPcieBracket" }
                    : new Material(doubleSidedShader) { name = "M_RearPcieBracket" };
                AssetDatabase.CreateAsset(mat, RearPcieBracketMaterialPath);
            }

            mat.shader = doubleSidedShader;
            ConfigureOpaquePbrMaterialProperties(
                mat,
                texture: null,
                baseColor: new Color(0.15f, 0.15f, 0.15f, 1.0f),
                metallic: 0.10f,
                smoothness: 0.42f,
                cullMode: CullMode.Off);
            EditorUtility.SetDirty(mat);

            return TryAssignMaterialToVerifiedSlot(
                modelRoot,
                RearPcieBracketRendererPath,
                slotIndex: 0,
                expectedSourceMaterialName: "Material.038",
                replacementMaterial: mat,
                out _);
        }

        private static bool ConfigureVerifiedRogLogo(GameObject modelRoot)
        {
            Material logoMat = GetOrCreateRogLogoMaterial();
            if (logoMat == null) return false;

            return TryAssignMaterialToVerifiedSlot(
                modelRoot,
                RogLogoRendererPath,
                slotIndex: 0,
                expectedSourceMaterialName: "ROGTRANSPARENT",
                replacementMaterial: logoMat,
                out _);
        }

        private static Material GetOrCreateRogLogoMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RogLogoMaterialPath);
            if (mat == null)
            {
                Material sourceMat = AssetDatabase.LoadAssetAtPath<Material>(SourceRogLogoMaterialPath);
                if (sourceMat == null) return null;
                mat = new Material(sourceMat) { name = "M_ROGLogo" };
                AssetDatabase.CreateAsset(mat, RogLogoMaterialPath);
            }

            // Enable Alpha Clipping and Render Face = Both on ROGTRANSPARENT.png so the transparent
            // PNG cutout renders crisply without a solid white quad or transparency sorting overlap.
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.45f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Restores all FBX-verified material mappings (reconnecting all 9 previously unlinked
        /// <c>.jpeg</c> textures) onto dedicated scene materials under <c>Assets/Materials/Module2/</c>.
        /// Existing material assets are updated in-place to preserve GUIDs across repeated regenerations,
        /// and every assignment verifies exact renderer path, material slot index, and original material name.
        /// Reports assigned vs. failed slot counts separately rather than hardcoding expected totals.
        /// </summary>
        private static int ConfigureVerifiedRestoredTextures(
            GameObject modelRoot,
            out int configuredMaterialAssets,
            out int failedSlots)
        {
            configuredMaterialAssets = 0;
            int assignedSlots = 0;
            failedSlots = 0;

            Shader urpLit = Shader.Find(UrpLitShaderName);
            Shader doubleSidedLit = Shader.Find(DoubleSidedLitShaderName);
            if (urpLit == null || doubleSidedLit == null)
            {
                failedSlots = VerifiedTextureRestorations.Sum(spec => spec.Targets.Length);
                return 0;
            }

            foreach (RestoredTextureMaterialSpec spec in VerifiedTextureRestorations)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.TextureAssetPath);
                if (texture == null)
                {
                    Debug.LogWarning($"[Module2SceneSetup] Texture '{spec.TextureAssetPath}' not found for '{spec.MaterialName}'.");
                    failedSlots += spec.Targets.Length;
                    continue;
                }

                Shader targetShader = spec.UseDoubleSidedLit ? doubleSidedLit : urpLit;
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(spec.AssetPath);
                if (mat == null)
                {
                    mat = new Material(targetShader) { name = spec.MaterialName };
                    AssetDatabase.CreateAsset(mat, spec.AssetPath);
                }
                else
                {
                    mat.shader = targetShader;
                }

                // Pure white _BaseColor (1,1,1,1) prevents multiplying/darkening restored albedo textures
                // by Blender's untextured default gray (0.91, 0.91, 0.91).
                ConfigureOpaquePbrMaterialProperties(
                    mat,
                    texture: texture,
                    baseColor: Color.white,
                    metallic: spec.Metallic,
                    smoothness: spec.Smoothness,
                    cullMode: spec.UseDoubleSidedLit ? CullMode.Off : CullMode.Back);

                EditorUtility.SetDirty(mat);
                configuredMaterialAssets++;

                foreach (var (rendererPath, slotIndex) in spec.Targets)
                {
                    if (TryAssignMaterialToVerifiedSlot(
                            modelRoot,
                            rendererPath,
                            slotIndex,
                            spec.SourceMaterialName,
                            mat,
                            out _))
                    {
                        assignedSlots++;
                    }
                    else
                    {
                        failedSlots++;
                    }
                }
            }

            return assignedSlots;
        }

        private static void ConfigureOpaquePbrMaterialProperties(
            Material mat,
            Texture2D texture,
            Color baseColor,
            float metallic,
            float smoothness,
            CullMode cullMode)
        {
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_Cull", (float)cullMode);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.Zero);

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.DisableKeyword("_RECEIVE_SHADOWS_OFF");
            mat.SetShaderPassEnabled("ShadowCaster", true);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)RenderQueue.Geometry;
        }

        /// <summary>
        /// Safely replaces a single verified material slot on a renderer only when the renderer exists,
        /// the slot index is valid, and the current material matches either the expected original FBX
        /// material name or the replacement material itself (ensuring idempotent regeneration).
        /// </summary>
        private static bool TryAssignMaterialToVerifiedSlot(
            GameObject modelRoot,
            string rendererPath,
            int slotIndex,
            string expectedSourceMaterialName,
            Material replacementMaterial,
            out Renderer matchedRenderer)
        {
            matchedRenderer = FindRendererByPath(modelRoot, rendererPath);
            if (matchedRenderer == null)
            {
                Debug.LogWarning($"[Module2SceneSetup] Expected renderer '{rendererPath}' was not found; skipped '{replacementMaterial.name}'.");
                return false;
            }

            Material[] mats = matchedRenderer.sharedMaterials;
            if (slotIndex < 0 || slotIndex >= mats.Length)
            {
                Debug.LogWarning(
                    $"[Module2SceneSetup] Slot {slotIndex} is out of range for '{rendererPath}' (length {mats.Length}); skipped '{replacementMaterial.name}'.");
                return false;
            }

            string currentName = mats[slotIndex] != null ? mats[slotIndex].name : "<null>";
            bool matchesExpected =
                string.Equals(currentName, expectedSourceMaterialName, StringComparison.Ordinal) ||
                string.Equals(currentName, replacementMaterial.name, StringComparison.Ordinal);

            if (!matchesExpected)
            {
                Debug.LogWarning(
                    $"[Module2SceneSetup] Refused to overwrite '{rendererPath}' slot[{slotIndex}]: " +
                    $"expected '{expectedSourceMaterialName}' but found '{currentName}'.");
                return false;
            }

            mats[slotIndex] = replacementMaterial;
            matchedRenderer.sharedMaterials = mats;
            return true;
        }

        private static Vector2 DetermineFrontAndGlassDirections(GameObject modelRoot, Bounds productBounds)
        {
            float glassXSign = 1f;
            Renderer sideGlass = FindRendererByPath(modelRoot, SideGlassRendererPath);
            if (sideGlass != null)
            {
                float dx = sideGlass.bounds.center.x - productBounds.center.x;
                if (Mathf.Abs(dx) > 0.001f) glassXSign = Mathf.Sign(dx);
            }

            float frontZSign = 1f;
            Renderer frontGlass = FindRendererByPath(modelRoot, FrontGlassRendererPath);
            if (frontGlass != null)
            {
                float dz = frontGlass.bounds.center.z - productBounds.center.z;
                if (Mathf.Abs(dz) > 0.001f) frontZSign = Mathf.Sign(dz);
            }

            return new Vector2(glassXSign * 0.78f, frontZSign * 0.85f).normalized;
        }

        private static int DisableEmbeddedCamerasAndLights(GameObject root)
        {
            int count = 0;
            foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
            {
                if (cam.enabled) { cam.enabled = false; count++; }
            }
            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
            {
                if (listener.enabled) { listener.enabled = false; count++; }
            }
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                if (light.enabled) { light.enabled = false; count++; }
            }
            return count;
        }

        private static int DisableVerifiedExcludedRenderers(GameObject modelRoot)
        {
            if (VerifiedExcludedRendererPaths.Count == 0) return 0;

            int disabledCount = 0;
            foreach (Renderer r in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                string relPath = GetHierarchyPath(r.transform, modelRoot.transform);
                if (VerifiedExcludedRendererPaths.Contains(relPath))
                {
                    r.enabled = false;
                    disabledCount++;
                    Debug.Log($"[Module2SceneSetup] Disabled verified non-product renderer: '{relPath}'.");
                }
            }
            return disabledCount;
        }

        private static GameObject CreateAndFrameMainCamera(
            Vector3 targetCenter,
            Bounds productBounds,
            Vector2 viewHorizontalDir)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = CameraVerticalFovDegrees;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(30, 41, 59, 255); // #1E293B dark slate studio backdrop (revisit in Task 4.7 for portal consistency)

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;

            float boundingRadius = Mathf.Max(0.05f, productBounds.extents.magnitude);
            float halfFovV = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float halfFovH = Mathf.Atan(Mathf.Tan(halfFovV) * DefaultDesktopAspectRatio);
            float limitingHalfFov = Mathf.Min(halfFovV, halfFovH);
            float distance = (boundingRadius / Mathf.Sin(limitingHalfFov)) * CameraFramingMargin;

            cam.nearClipPlane = Mathf.Clamp(distance * 0.015f, 0.01f, 0.05f);
            cam.farClipPlane = Mathf.Max(50f, distance * 25f);

            Vector3 viewDirection = new Vector3(viewHorizontalDir.x, 0.30f, viewHorizontalDir.y).normalized;
            camObj.transform.position = targetCenter + viewDirection * distance;
            camObj.transform.LookAt(targetCenter, Vector3.up);

            return camObj;
        }

        private static void CreateStudioLighting(Vector3 targetCenter, Vector2 viewHorizontalDir)
        {
            GameObject lightingRoot = new GameObject("StudioLighting");

            // Balanced three-point studio lighting with neutral light chromaticity so metallic
            // silver-gray chassis panels, top frame, rear I/O, and PSU textures render without
            // artificial blue color cast while maintaining clear shadow contrast and crisp RGB accents.
            Vector3 keyFromDir = new Vector3(viewHorizontalDir.x, 0.62f, viewHorizontalDir.y).normalized;
            Vector3 fillFromDir = new Vector3(-viewHorizontalDir.x, 0.35f, viewHorizontalDir.y * 0.45f).normalized;
            Vector3 rimFromDir = new Vector3(-viewHorizontalDir.x * 0.65f, 0.52f, -viewHorizontalDir.y).normalized;

            CreateDirectionalLight(
                parent: lightingRoot.transform,
                name: "KeyLight",
                shineFromDirection: keyFromDir,
                color: new Color(1.0f, 0.99f, 0.97f),
                intensity: 0.95f,
                shadows: LightShadows.Soft,
                targetCenter: targetCenter);

            CreateDirectionalLight(
                parent: lightingRoot.transform,
                name: "FillLight",
                shineFromDirection: fillFromDir,
                color: new Color(0.95f, 0.96f, 0.99f),
                intensity: 0.38f,
                shadows: LightShadows.None,
                targetCenter: targetCenter);

            CreateDirectionalLight(
                parent: lightingRoot.transform,
                name: "RimLight",
                shineFromDirection: rimFromDir,
                color: new Color(0.96f, 0.97f, 1.0f),
                intensity: 0.52f,
                shadows: LightShadows.None,
                targetCenter: targetCenter);
        }

        private static void CreateDirectionalLight(
            Transform parent,
            string name,
            Vector3 shineFromDirection,
            Color color,
            float intensity,
            LightShadows shadows,
            Vector3 targetCenter)
        {
            GameObject lightObj = new GameObject(name);
            lightObj.transform.SetParent(parent, worldPositionStays: false);
            lightObj.transform.position = targetCenter;
            lightObj.transform.rotation = Quaternion.LookRotation(-shineFromDirection.normalized, Vector3.up);

            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.shadowStrength = 0.55f;

            lightObj.AddComponent<UniversalAdditionalLightData>();
        }

        private static void ConfigureAmbientSkyboxAndVolume()
        {
            // Neutral flat dark ambient + neutral procedural studio skybox for specular reflections:
            // Even when Main Camera clears to #1E293B SolidColor, Unity's default Skybox/Procedural
            // injects bright outdoor blue sky reflections onto upward-facing (+Y) metallic surfaces.
            // Replacing RenderSettings.skybox with a zero-atmosphere neutral gray studio skybox
            // removes the blue cast on the top panel while preserving crisp metallic reflections.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.115f, 0.125f, 1.0f);

            Material neutralSkybox = GetOrCreateNeutralStudioSkyboxMaterial();
            if (neutralSkybox != null)
            {
                RenderSettings.skybox = neutralSkybox;
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                RenderSettings.reflectionIntensity = 0.55f;
                DynamicGI.UpdateEnvironment();
            }

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.Has<Tonemapping>())
            {
                Tonemapping tonemapping = profile.Add<Tonemapping>(true);
                tonemapping.mode.Override(TonemappingMode.Neutral);
                if (!AssetDatabase.Contains(tonemapping)) AssetDatabase.AddObjectToAsset(tonemapping, profile);
                EditorUtility.SetDirty(tonemapping);
            }

            if (!profile.Has<Bloom>())
            {
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.05f);
                bloom.intensity.Override(0.18f);
                bloom.scatter.Override(0.50f);
                if (!AssetDatabase.Contains(bloom)) AssetDatabase.AddObjectToAsset(bloom, profile);
                EditorUtility.SetDirty(bloom);
            }

            EditorUtility.SetDirty(profile);

            GameObject volumeObj = new GameObject("Global Volume");
            Volume volume = volumeObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
        }

        private static Material GetOrCreateNeutralStudioSkyboxMaterial()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(NeutralSkyboxMaterialPath);
            if (mat == null)
            {
                mat = new Material(skyShader) { name = "M_NeutralStudioSkybox" };
                AssetDatabase.CreateAsset(mat, NeutralSkyboxMaterialPath);
            }
            else if (mat.shader != skyShader)
            {
                mat.shader = skyShader;
            }

            // Disable sun disk and Rayleigh atmosphere tint so the reflection environment acts
            // as a neutral silver-gray studio dome above and dark neutral studio floor below.
            if (mat.HasProperty("_SunDisk")) mat.SetFloat("_SunDisk", 0f);
            if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 0.0f);
            if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", new Color(0.58f, 0.59f, 0.61f, 1.0f));
            if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", new Color(0.16f, 0.17f, 0.18f, 1.0f));
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 0.90f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void RegisterBuildScenes()
        {
            var updatedScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(SceneOutputPath, true)
            };

            if (File.Exists(SampleScenePath))
            {
                updatedScenes.Add(new EditorBuildSettingsScene(SampleScenePath, false));
            }

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (!string.Equals(existing.path, SceneOutputPath, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(existing.path, SampleScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    updatedScenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = updatedScenes.ToArray();
        }

        // ---------------------------------------------------------------------
        // Mathematical & Utility Helpers
        // ---------------------------------------------------------------------

        /// <summary>
        /// Analyzes UV channel integrity (missing vs. collapsed vs. ranged), transform handedness
        /// (<c>det(M_3x3) &lt; 0</c>), effective geometric front-face normal (derived from triangle
        /// winding and Unity's negative-scale cull flip), and world-space vertex shading normal
        /// transformed with the proper inverse-transpose matrix <c>(M^-1)^T</c>.
        /// </summary>
        private static void AnalyzeMeshUvWindingAndNormals(
            Mesh mesh,
            Transform transform,
            int submeshIndex,
            out string uvSummary,
            out bool hasNegativeScale,
            out Vector3 avgGeomFrontNormal,
            out Vector3 avgShadingNormal)
        {
            avgGeomFrontNormal = Vector3.zero;
            avgShadingNormal = Vector3.zero;

            Matrix4x4 localToWorld = transform.localToWorldMatrix;
            float det = ComputeDeterminant3x3(localToWorld);
            hasNegativeScale = det < 0f;

            // Normals are covectors perpendicular to tangent planes; under non-uniform or negative
            // scaling, transforming normals with M distorts them, so the inverse-transpose (M^-1)^T
            // is mathematically required to preserve orthogonality.
            Matrix4x4 normalMatrix = Mathf.Abs(det) > 1e-8f
                ? localToWorld.inverse.transpose
                : Matrix4x4.Rotate(transform.rotation);

            Vector3[] verts = mesh.vertices;
            Vector3[] norms = mesh.normals;
            bool hasUv0Channel = mesh.HasVertexAttribute(VertexAttribute.TexCoord0);
            Vector2[] uvs = hasUv0Channel ? mesh.uv : null;

            int[] indices = submeshIndex >= 0
                ? mesh.GetTriangles(submeshIndex)
                : mesh.triangles;

            if (!hasUv0Channel || uvs == null || uvs.Length == 0)
            {
                uvSummary = "missing";
            }
            else
            {
                Vector2 uvMin = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 uvMax = new Vector2(float.MinValue, float.MinValue);
                bool anyUv = false;

                if (submeshIndex >= 0)
                {
                    for (int i = 0; i < indices.Length; i++)
                    {
                        int vi = indices[i];
                        if (vi >= 0 && vi < uvs.Length)
                        {
                            uvMin = Vector2.Min(uvMin, uvs[vi]);
                            uvMax = Vector2.Max(uvMax, uvs[vi]);
                            anyUv = true;
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < uvs.Length; i++)
                    {
                        uvMin = Vector2.Min(uvMin, uvs[i]);
                        uvMax = Vector2.Max(uvMax, uvs[i]);
                        anyUv = true;
                    }
                }

                if (!anyUv)
                {
                    uvSummary = "missing";
                }
                else if ((uvMax - uvMin).sqrMagnitude < 1e-6f)
                {
                    uvSummary = $"collapsed@({uvMin.x:F2},{uvMin.y:F2})";
                }
                else
                {
                    uvSummary = $"[{uvMin.x:F2}..{uvMax.x:F2},{uvMin.y:F2}..{uvMax.y:F2}]";
                }
            }

            // Compute area-weighted geometric front-face normal from triangle winding separately
            // from shading normals. In Unity's left-handed coordinate system, front faces wind
            // clockwise from the viewer's perspective so Vector3.Cross(p1 - p0, p2 - p0) points
            // outward; when det < 0, Unity automatically reverses GPU cull winding, flipping the
            // effective front-facing side back to -Cross(p1 - p0, p2 - p0).
            if (verts != null && indices != null && indices.Length >= 3)
            {
                Vector3 geomSum = Vector3.zero;
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    Vector3 p0 = localToWorld.MultiplyPoint3x4(verts[indices[i]]);
                    Vector3 p1 = localToWorld.MultiplyPoint3x4(verts[indices[i + 1]]);
                    Vector3 p2 = localToWorld.MultiplyPoint3x4(verts[indices[i + 2]]);
                    Vector3 triCross = Vector3.Cross(p1 - p0, p2 - p0);
                    geomSum += hasNegativeScale ? -triCross : triCross;
                }
                if (geomSum.sqrMagnitude > 1e-8f) avgGeomFrontNormal = geomSum.normalized;
            }

            // Compute average world-space shading normal using the inverse-transpose normal matrix.
            if (norms != null && norms.Length > 0)
            {
                Vector3 normSum = Vector3.zero;
                if (submeshIndex >= 0 && indices != null)
                {
                    for (int i = 0; i < indices.Length; i++)
                    {
                        int vi = indices[i];
                        if (vi >= 0 && vi < norms.Length)
                        {
                            Vector3 wn = normalMatrix.MultiplyVector(norms[vi]);
                            if (wn.sqrMagnitude > 1e-8f) normSum += wn.normalized;
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < norms.Length; i++)
                    {
                        Vector3 wn = normalMatrix.MultiplyVector(norms[i]);
                        if (wn.sqrMagnitude > 1e-8f) normSum += wn.normalized;
                    }
                }
                if (normSum.sqrMagnitude > 1e-6f) avgShadingNormal = normSum.normalized;
            }
        }

        private static float ComputeDeterminant3x3(Matrix4x4 m)
        {
            return
                m.m00 * (m.m11 * m.m22 - m.m12 * m.m21) -
                m.m01 * (m.m10 * m.m22 - m.m12 * m.m20) +
                m.m02 * (m.m10 * m.m21 - m.m11 * m.m20);
        }

        private static bool TryCalculateProductBounds(GameObject modelRoot, out Bounds bounds, out int includedCount)
        {
            includedCount = 0;
            bounds = new Bounds();
            bool initialized = false;

            foreach (Renderer r in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;

                string relPath = GetHierarchyPath(r.transform, modelRoot.transform);
                if (VerifiedExcludedRendererPaths.Contains(relPath)) continue;

                if (!initialized) { bounds = r.bounds; initialized = true; }
                else { bounds.Encapsulate(r.bounds); }
                includedCount++;
            }

            return initialized;
        }

        private static bool TryCalculateRendererBounds(GameObject root, HashSet<string> excludedPaths, out Bounds combined)
        {
            combined = new Bounds();
            bool initialized = false;

            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (excludedPaths != null && excludedPaths.Contains(GetHierarchyPath(r.transform, root.transform))) continue;

                if (!initialized) { combined = r.bounds; initialized = true; }
                else { combined.Encapsulate(r.bounds); }
            }

            return initialized;
        }

        private static Renderer FindRendererByPath(GameObject root, string targetPath)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (string.Equals(GetHierarchyPath(r.transform, root.transform), targetPath, StringComparison.OrdinalIgnoreCase))
                {
                    return r;
                }
            }
            return null;
        }

        private static bool IsWhiteUntexturedCandidate(Material mat)
        {
            if (mat == null) return false;
            if (GetAssignedTextureProperties(mat).Count > 0) return false;
            if (!mat.HasProperty("_BaseColor")) return false;
            Color c = mat.GetColor("_BaseColor");
            return c.r >= 0.85f && c.g >= 0.85f && c.b >= 0.85f;
        }

        private static List<(string propName, Texture tex)> GetAssignedTextureProperties(Material mat)
        {
            var results = new List<(string, Texture)>();
            if (mat == null || mat.shader == null) return results;

            foreach (string propName in mat.GetTexturePropertyNames())
            {
                Texture tex = mat.GetTexture(propName);
                if (tex != null) results.Add((propName, tex));
            }
            return results;
        }

        private static string ClassifyMaterialOrigin(Material mat, HashSet<Material> extractedMaterials)
        {
            if (extractedMaterials.Contains(mat)) return "Extracted";
            string assetPath = AssetDatabase.GetAssetPath(mat);
            if (string.IsNullOrEmpty(assetPath)) return "Runtime/Unknown";
            if (string.Equals(assetPath, FbxAssetPath, StringComparison.OrdinalIgnoreCase)) return "EmbeddedInFBX";
            if (assetPath.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase)) return "Package/Default";
            return "ExternalProjectAsset";
        }

        private static bool TryFindModelRootInActiveScene(out GameObject modelRoot)
        {
            modelRoot = GameObject.Find("PCCase_Imported");
            if (modelRoot != null) return true;

            modelRoot = GameObject.Find("CUSTOM GAMING PC");
            if (modelRoot != null) return true;

            if (Selection.activeGameObject != null && Selection.activeGameObject.GetComponentsInChildren<Renderer>(true).Length > 0)
            {
                modelRoot = Selection.activeGameObject;
                return true;
            }

            Debug.LogWarning(
                "[Module2SceneSetup] Could not find 'PCCase_Imported' or 'CUSTOM GAMING PC' in the active scene. " +
                "Run 'Create Inspection Scene' first or select the model root in Hierarchy.");
            return false;
        }

        private static void SelectAndFrameRenderers(string label, Transform root, List<Renderer> renderers)
        {
            if (renderers.Count == 0)
            {
                Debug.LogWarning($"[Module2SceneSetup] No matching renderers found for '{label}'.");
                return;
            }

            Selection.objects = renderers.Select(r => (UnityEngine.Object)r.gameObject).ToArray();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

            var sb = new StringBuilder();
            sb.AppendLine($"[Module2SceneSetup] Selected {renderers.Count} renderer(s) for '{label}':");
            foreach (Renderer r in renderers)
            {
                string relPath = GetHierarchyPath(r.transform, root);
                string mats = string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "<null>"));
                sb.AppendLine($"  - Path='{relPath}' | Enabled={r.enabled} | Size={r.bounds.size:F4} | Center={r.bounds.center:F4} | Materials=[{mats}]");
            }
            Debug.Log(sb.ToString());
        }

        private static void LogTextInChunks(string fullText, string titlePrefix)
        {
            if (fullText.Length <= ConsoleChunkCharLimit)
            {
                Debug.Log(fullText);
                return;
            }

            string[] lines = fullText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            var chunk = new StringBuilder();
            int part = 1;

            foreach (string line in lines)
            {
                if (chunk.Length + line.Length + 2 > ConsoleChunkCharLimit && chunk.Length > 0)
                {
                    Debug.Log(chunk.ToString());
                    chunk.Clear();
                    part++;
                    chunk.AppendLine($"=== [{titlePrefix} - Part {part}] (cont.) ===");
                }
                chunk.AppendLine(line);
            }

            if (chunk.Length > 0) Debug.Log(chunk.ToString());
        }

        private static int CountMeshTriangles(Mesh mesh)
        {
            int count = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                if (mesh.GetTopology(i) == MeshTopology.Triangles) count += (int)(mesh.GetIndexCount(i) / 3);
            }
            return count;
        }

        private static int CountNodes(Dictionary<Material, List<string>> map, Material mat)
        {
            return map.TryGetValue(mat, out List<string> nodes) ? nodes.Count : 0;
        }

        private static int GetRelativeDepth(Transform target, Transform root)
        {
            int depth = 0;
            Transform current = target;
            while (current != null && current != root) { depth++; current = current.parent; }
            return depth;
        }

        private static string GetHierarchyPath(Transform target, Transform root)
        {
            var parts = new Stack<string>();
            Transform current = target;
            while (current != null && current != root) { parts.Push(current.name); current = current.parent; }
            return parts.Count > 0 ? string.Join("/", parts) : root.name;
        }

        private static void EnsureDirectoryExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string[] segments = assetFolderPath.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = $"{current}/{segments[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, segments[i]);
                current = next;
            }
        }
    }
}
