using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prethesis.Module3.Editor
{
    /// <summary>
    /// Editor-only utility for Phase 5 – Task 5.2 (Stage B2.2).
    /// Audits the 10 imported OfficePack FBX models, conservatively creates missing native
    /// URP/Lit materials under Assets/Materials/OfficePack/, and generates reusable furniture
    /// prefabs under Assets/Prefabs/Furniture/ using an isolated PreviewScene so Module3Scene.unity
    /// and its dirty state are never touched.
    ///
    /// Placed under Assets/Editor/ so Unity automatically excludes this script from
    /// runtime player builds (including the Task 5.7 WebGL export).
    /// </summary>
    public static class Module3FurnitureAssetSetup
    {
        private const string ModelsFolder = "Assets/Models/OfficePack";
        private const string MaterialsFolder = "Assets/Materials/OfficePack";
        private const string PrefabsFolder = "Assets/Prefabs/Furniture";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        /// <summary>
        /// Numerical tolerance (5 mm) applied when comparing Unity's effective model bounds
        /// against the 3-decimal rounded Stage B2.1 normalization table and bottom-centered pivot.
        /// </summary>
        private const float DimensionToleranceMeters = 0.005f;
        private const float PivotToleranceMeters = 0.005f;
        private const float ScaleTolerance = 0.001f;
        private const float RotationToleranceDegrees = 0.1f;
        private const float ColorFloatTolerance = 0.005f;

        /// <summary>
        /// Expected Stage B2.1 normalized Unity dimensions (Width X, Height Y, Depth Z in meters).
        /// </summary>
        private static readonly (string Name, Vector3 ExpectedSize)[] ExpectedAssets =
        {
            ("DeskBig",        new Vector3(2.476f, 0.750f, 1.052f)),
            ("DeskMat",        new Vector3(1.000f, 0.003f, 0.370f)),
            ("DesktopPC",      new Vector3(0.248f, 0.481f, 0.463f)),
            ("Keyboard",       new Vector3(0.400f, 0.039f, 0.182f)),
            ("LampArchitect",  new Vector3(0.473f, 0.550f, 0.222f)),
            ("Monitor",        new Vector3(0.620f, 0.463f, 0.157f)),
            ("Mug",            new Vector3(0.087f, 0.085f, 0.116f)),
            ("OfficeChair",    new Vector3(0.663f, 1.126f, 0.730f)),
            ("SpeakerDesktop", new Vector3(0.145f, 0.221f, 0.121f)),
            ("WirelessMouse",  new Vector3(0.063f, 0.034f, 0.116f)),
        };

        /// <summary>
        /// Immutable specification for a native URP/Lit material asset.
        /// Keeps material authoring declarative, texture-free, and reproducible.
        /// </summary>
        private readonly struct MaterialSpec
        {
            public readonly string AssetName;
            public readonly Color BaseColor;
            public readonly float Metallic;
            public readonly float Smoothness;
            public readonly bool Emissive;
            public readonly Color EmissionColor;

            public MaterialSpec(
                string assetName,
                string hexColor,
                float metallic,
                float smoothness,
                bool emissive = false,
                Color? emissionColor = null)
            {
                AssetName = assetName;
                BaseColor = ColorUtility.TryParseHtmlString(hexColor, out Color parsed) ? parsed : Color.magenta;
                Metallic = metallic;
                Smoothness = smoothness;
                Emissive = emissive;
                EmissionColor = emissionColor ?? Color.black;
            }
        }

        /// <summary>
        /// Structured result of auditing a single model or prefab hierarchy.
        /// </summary>
        private struct ModelMetrics
        {
            public int MeshFilterCount;
            public int ValidMeshCount;
            public int RendererCount;
            public int SubMeshCount;
            public int VertexCount;
            public int TriangleCount;
            public bool HasBounds;
            public Bounds EffectiveBounds;
            public bool NonTriangleTopologyDetected;
        }

        // Accepted 14-material URP/Lit palette tuned for Linear color space without external textures.
        // Avoids pure (0,0,0) black so dark furniture retains readable shading and form in the room.
        private static readonly MaterialSpec[] MaterialSpecs =
        {
            new MaterialSpec("M_Office_BlackMatte",      "#1E2024", 0.00f, 0.25f),
            new MaterialSpec("M_Office_BlackGlossy",     "#14161A", 0.05f, 0.72f),
            new MaterialSpec("M_Office_Rubber",          "#1A1C1E", 0.00f, 0.15f),
            new MaterialSpec("M_Office_WhiteMatte",      "#D8DCE2", 0.00f, 0.28f),
            new MaterialSpec("M_Office_GreyFrame",       "#32363D", 0.20f, 0.28f),
            new MaterialSpec("M_Office_GreyLight",       "#585E68", 0.15f, 0.30f),
            new MaterialSpec("M_Office_GreyMetal",       "#686E78", 0.72f, 0.50f),
            // Separate dark values distinguish Keyboard keycaps from the lighter GreyFrame chassis.
            new MaterialSpec("M_Office_KeyboardKeycaps", "#181A1E", 0.00f, 0.32f),
            // Preserves Monitor's single-slot mesh limitation without altering geometry.
            new MaterialSpec("M_Office_MonitorBody",     "#1C1F24", 0.05f, 0.35f),
            // DesktopPC's Glass slot is a single 2-triangle quad over an empty low-poly shell;
            // an opaque dark reflective finish avoids exposing culled interior backfaces.
            new MaterialSpec("M_Office_PCGlass",         "#161D26", 0.15f, 0.90f),
            // Emissive warm bulb for LampArchitect (no Unity Light component added until Stage C).
            new MaterialSpec("M_Office_LampBulbEmissive","#FFF3B0", 0.00f, 0.40f, true, new Color(1.0f, 0.92f, 0.62f) * 1.8f),
            // Restores warm wood appearance lost when Blender procedural wood did not export to glTF.
            new MaterialSpec("M_Office_SpeakerWood",     "#8B5E3C", 0.00f, 0.22f),
            new MaterialSpec("M_Office_SpeakerGold",     "#C48A2C", 0.75f, 0.55f),
            new MaterialSpec("M_Office_SpeakerRed",      "#B82924", 0.05f, 0.35f),
        };

        /// <summary>
        /// Explicit per-asset, per-slot mapping from imported FBX material slot names to
        /// curated URP/Lit material assets. Prevents unintended sharing across unrelated models.
        /// </summary>
        private static readonly Dictionary<string, Dictionary<string, string>> AssetMaterialMap =
            new Dictionary<string, Dictionary<string, string>>
            {
                ["DeskBig"] = new Dictionary<string, string>
                {
                    ["Black"]  = "M_Office_BlackMatte",
                    ["White"]  = "M_Office_WhiteMatte",
                    ["Rubber"] = "M_Office_Rubber",
                },
                ["DeskMat"] = new Dictionary<string, string>
                {
                    ["Black"] = "M_Office_Rubber",
                },
                ["DesktopPC"] = new Dictionary<string, string>
                {
                    ["Black"] = "M_Office_BlackMatte",
                    ["Glass"] = "M_Office_PCGlass",
                    ["White"] = "M_Office_WhiteMatte",
                },
                ["Keyboard"] = new Dictionary<string, string>
                {
                    ["Grey"]  = "M_Office_GreyFrame",
                    ["Black"] = "M_Office_KeyboardKeycaps",
                },
                ["LampArchitect"] = new Dictionary<string, string>
                {
                    ["Grey"]       = "M_Office_GreyFrame",
                    ["YellowBulb"] = "M_Office_LampBulbEmissive",
                    ["White"]      = "M_Office_WhiteMatte",
                },
                ["Monitor"] = new Dictionary<string, string>
                {
                    ["Black"] = "M_Office_MonitorBody",
                },
                ["Mug"] = new Dictionary<string, string>
                {
                    ["White"] = "M_Office_WhiteMatte",
                },
                ["OfficeChair"] = new Dictionary<string, string>
                {
                    ["Black"]     = "M_Office_BlackMatte",
                    ["GreyMetal"] = "M_Office_GreyMetal",
                    ["Rubber"]    = "M_Office_Rubber",
                },
                ["SpeakerDesktop"] = new Dictionary<string, string>
                {
                    ["Wood"]         = "M_Office_SpeakerWood",
                    ["Black"]        = "M_Office_BlackMatte",
                    ["Black_glossy"] = "M_Office_BlackGlossy",
                    ["Gold"]         = "M_Office_SpeakerGold",
                    ["Red"]          = "M_Office_SpeakerRed",
                },
                ["WirelessMouse"] = new Dictionary<string, string>
                {
                    ["GreyLight"] = "M_Office_GreyLight",
                    ["Black"]     = "M_Office_BlackMatte",
                },
            };

        /// <summary>
        /// Step 1: Read-only audit of all 10 imported FBX models under Assets/Models/OfficePack/.
        /// Computes transform-aware effective bounds in root-local space, verifies triangle topology,
        /// checks root transform, pivot alignment, dimensions within tolerance, and material slots.
        /// Reports found, validated, and failed models separately without modifying any assets.
        /// </summary>
        [MenuItem("Tools/Module 3/Stage B2.2/1. Audit Imported OfficePack Assets", false, 10)]
        public static void AuditImportedAssets()
        {
            RunImportedAssetsAudit(out int foundCount, out int validatedCount, out int failedCount, out string report);

            if (failedCount > 0)
            {
                Debug.LogError(report);
            }
            else
            {
                Debug.Log(report);
            }
        }

        /// <summary>
        /// Step 2: Runs the imported FBX validation gate first; if any source FBX fails validation,
        /// aborts without creating partial assets. Otherwise conservatively creates missing curated
        /// URP/Lit materials and reusable prefabs inside an isolated PreviewScene, reusing valid
        /// existing assets and requesting explicit student approval before overwriting modified ones.
        /// </summary>
        [MenuItem("Tools/Module 3/Stage B2.2/2. Create URP Materials & Furniture Prefabs", false, 20)]
        public static void CreateMaterialsAndPrefabs()
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
            {
                Debug.LogError($"[Module 3] Could not find shader '{UrpLitShaderName}'. Ensure URP is active.");
                return;
            }

            // Gate: validate all 10 source FBX models before generating any materials or prefabs.
            RunImportedAssetsAudit(out int foundCount, out int validatedCount, out int failedCount, out string auditReport);
            if (failedCount > 0 || validatedCount != ExpectedAssets.Length)
            {
                Debug.LogError(
                    $"[Module 3 – Stage B2.2] Aborted material/prefab creation: source FBX audit reported " +
                    $"{failedCount} failure(s) ({validatedCount}/{ExpectedAssets.Length} validated, {foundCount} found).\n" +
                    auditReport);
                return;
            }

            EnsureFolderPath(MaterialsFolder);
            EnsureFolderPath(PrefabsFolder);

            // Detect any existing materials that differ from the curated specification.
            var modifiedMaterials = new List<string>();
            foreach (MaterialSpec spec in MaterialSpecs)
            {
                string matPath = $"{MaterialsFolder}/{spec.AssetName}.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (existing != null && !IsMaterialMatchingSpec(existing, spec, urpLit))
                {
                    modifiedMaterials.Add(spec.AssetName);
                }
            }

            bool overwriteModifiedMaterials = false;
            if (modifiedMaterials.Count > 0)
            {
                overwriteModifiedMaterials = EditorUtility.DisplayDialog(
                    "Module 3 — Existing Modified Materials Detected",
                    $"The following existing material(s) differ from the Stage B2.2 specification:\n- {string.Join("\n- ", modifiedMaterials)}\n\n" +
                    "Overwrite these modified materials (preserving GUIDs), or Keep Existing to preserve manual edits?",
                    "Overwrite Modified Materials",
                    "Keep Existing");
            }

            // 1. Create missing materials, reuse matching ones untouched, and protect modified ones.
            var curatedMaterials = new Dictionary<string, Material>();
            int matsCreated = 0;
            int matsReused = 0;
            int matsOverwritten = 0;
            int matsKeptModified = 0;

            foreach (MaterialSpec spec in MaterialSpecs)
            {
                string matPath = $"{MaterialsFolder}/{spec.AssetName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                if (mat == null)
                {
                    mat = new Material(urpLit) { name = spec.AssetName };
                    ApplyMaterialSpec(mat, spec, urpLit);
                    AssetDatabase.CreateAsset(mat, matPath);
                    matsCreated++;
                }
                else if (IsMaterialMatchingSpec(mat, spec, urpLit))
                {
                    matsReused++;
                }
                else if (overwriteModifiedMaterials)
                {
                    ApplyMaterialSpec(mat, spec, urpLit);
                    EditorUtility.SetDirty(mat);
                    matsOverwritten++;
                }
                else
                {
                    matsKeptModified++;
                }

                curatedMaterials[spec.AssetName] = mat;
            }

            AssetDatabase.SaveAssets();

            // Detect any existing prefabs that fail validation or differ from expected state.
            var modifiedPrefabs = new List<string>();
            foreach (var (assetName, expectedSize) in ExpectedAssets)
            {
                string prefabPath = $"{PrefabsFolder}/{assetName}.prefab";
                GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (existingPrefab != null &&
                    !ValidateSinglePrefab(assetName, expectedSize, existingPrefab, curatedMaterials, out _, out _))
                {
                    modifiedPrefabs.Add(assetName);
                }
            }

            bool overwriteModifiedPrefabs = false;
            if (modifiedPrefabs.Count > 0)
            {
                overwriteModifiedPrefabs = EditorUtility.DisplayDialog(
                    "Module 3 — Existing Modified Prefabs Detected",
                    $"The following existing prefab(s) differ from the expected Stage B2.2 configuration:\n- {string.Join("\n- ", modifiedPrefabs)}\n\n" +
                    "Rebuild these modified prefabs (preserving GUIDs), or Keep Existing to preserve manual overrides?",
                    "Rebuild Modified Prefabs",
                    "Keep Existing");
            }

            // 2. Create missing/approved prefabs inside an isolated PreviewScene so Module3Scene stays untouched.
            int prefabsCreated = 0;
            int prefabsReused = 0;
            int prefabsRebuilt = 0;
            int prefabsKeptModified = 0;
            int prefabsFailed = 0;

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var (assetName, expectedSize) in ExpectedAssets)
                {
                    string prefabPath = $"{PrefabsFolder}/{assetName}.prefab";
                    GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

                    if (existingPrefab != null)
                    {
                        bool alreadyValid = ValidateSinglePrefab(assetName, expectedSize, existingPrefab, curatedMaterials, out _, out _);
                        if (alreadyValid)
                        {
                            prefabsReused++;
                            continue;
                        }
                        if (!overwriteModifiedPrefabs)
                        {
                            prefabsKeptModified++;
                            continue;
                        }
                    }

                    string fbxPath = $"{ModelsFolder}/{assetName}.fbx";
                    GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                    Dictionary<string, string> slotMap = AssetMaterialMap[assetName];

                    // Instantiate explicitly into the isolated PreviewScene, preserving FBX source link.
                    GameObject tempInstance = PrefabUtility.InstantiatePrefab(fbxAsset, previewScene) as GameObject;
                    if (tempInstance == null)
                    {
                        Debug.LogError($"[Module 3] Failed to instantiate FBX prefab for {assetName} in PreviewScene.");
                        prefabsFailed++;
                        continue;
                    }

                    try
                    {
                        tempInstance.name = assetName;
                        tempInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        tempInstance.transform.localScale = Vector3.one;

                        bool mappingOk = true;
                        MeshRenderer[] renderers = tempInstance.GetComponentsInChildren<MeshRenderer>(true);
                        foreach (MeshRenderer mr in renderers)
                        {
                            Material[] currentMats = mr.sharedMaterials;
                            Material[] assignedMats = new Material[currentMats.Length];

                            for (int i = 0; i < currentMats.Length; i++)
                            {
                                string slotName = currentMats[i] != null ? currentMats[i].name : string.Empty;
                                if (slotMap.TryGetValue(slotName, out string targetMatName) &&
                                    curatedMaterials.TryGetValue(targetMatName, out Material targetMat) &&
                                    targetMat != null)
                                {
                                    assignedMats[i] = targetMat;
                                }
                                else
                                {
                                    Debug.LogError(
                                        $"[Module 3] Unmapped or missing material slot '{slotName}' on {assetName} (index {i}). Prefab aborted.");
                                    mappingOk = false;
                                }
                            }

                            if (mappingOk)
                            {
                                mr.sharedMaterials = assignedMats;
                            }
                        }

                        if (!mappingOk)
                        {
                            prefabsFailed++;
                            continue;
                        }

                        PrefabUtility.SaveAsPrefabAsset(tempInstance, prefabPath, out bool success);
                        if (success)
                        {
                            if (existingPrefab == null) prefabsCreated++;
                            else prefabsRebuilt++;
                        }
                        else
                        {
                            Debug.LogError($"[Module 3] Failed to save prefab at {prefabPath}.");
                            prefabsFailed++;
                        }
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(tempInstance);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary =
                $"[Module 3 – Stage B2.2] Materials (created={matsCreated}, reused={matsReused}, overwritten={matsOverwritten}, keptModified={matsKeptModified}) | " +
                $"Prefabs (created={prefabsCreated}, reused={prefabsReused}, rebuilt={prefabsRebuilt}, keptModified={prefabsKeptModified}, failed={prefabsFailed}). " +
                "Active scene was not modified. Run '3. Verify Furniture Prefabs' next.";

            if (prefabsFailed > 0 || matsKeptModified > 0 || prefabsKeptModified > 0)
            {
                Debug.LogWarning(summary);
            }
            else
            {
                Debug.Log(summary);
            }
        }

        /// <summary>
        /// Step 3: Read-only structural and numerical verification of all 10 prefabs under
        /// Assets/Prefabs/Furniture/. Validates all MeshFilters and MeshRenderers, exact curated
        /// material asset references per slot, connected FBX source relationship, effective
        /// transform-aware dimensions and pivot alignment, and absence of premature physics/scripts.
        /// Visual orientation and shading remain separate checks requiring student inspection.
        /// </summary>
        [MenuItem("Tools/Module 3/Stage B2.2/3. Verify Furniture Prefabs", false, 30)]
        public static void VerifyFurniturePrefabs()
        {
            var curatedMaterials = LoadCuratedMaterials();
            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 3 – Stage B2.2] Furniture Prefab Structural & Numerical Verification ===");
            sb.AppendLine($"Tolerances: Dimensions <= {DimensionToleranceMeters:F3} m | Pivot <= {PivotToleranceMeters:F3} m");

            int found = 0;
            int passed = 0;
            int failed = 0;

            foreach (var (assetName, expectedSize) in ExpectedAssets)
            {
                string prefabPath = $"{PrefabsFolder}/{assetName}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    failed++;
                    sb.AppendLine($"- [FAIL] {assetName}.prefab | Missing prefab at {prefabPath}");
                    continue;
                }

                found++;
                bool ok = ValidateSinglePrefab(assetName, expectedSize, prefab, curatedMaterials, out ModelMetrics metrics, out List<string> issues);
                if (ok)
                {
                    passed++;
                    Vector3 sz = metrics.EffectiveBounds.size;
                    sb.AppendLine(
                        $"- [PASS] {assetName}.prefab | Renderers={metrics.RendererCount}, Meshes={metrics.ValidMeshCount}, " +
                        $"Verts={metrics.VertexCount}, Tris={metrics.TriangleCount} | " +
                        $"Size=({sz.x:F3}, {sz.y:F3}, {sz.z:F3}) m, MinY={metrics.EffectiveBounds.min.y:F4} m | " +
                        "Connected FBX & curated URP/Lit slot references verified.");
                }
                else
                {
                    failed++;
                    sb.AppendLine($"- [FAIL] {assetName}.prefab | Issues: {string.Join("; ", issues)}");
                }
            }

            sb.AppendLine(
                $"=== Prefab Verification Summary: Found={found}/{ExpectedAssets.Length} | " +
                $"Passed={passed}/{ExpectedAssets.Length} | Failed={failed} ===");
            sb.AppendLine("Note: Visual orientation, lighting response, and shading quality require manual student inspection in Prefab Mode.");

            if (failed > 0)
            {
                Debug.LogError(sb.ToString());
            }
            else
            {
                Debug.Log(sb.ToString());
            }
        }

        /// <summary>
        /// Core read-only audit shared by menu item 1 and the validation gate in menu item 2.
        /// </summary>
        private static void RunImportedAssetsAudit(
            out int foundCount,
            out int validatedCount,
            out int failedCount,
            out string report)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 3 – Stage B2.2] Imported FBX Structural & Numerical Audit ===");
            sb.AppendLine($"Tolerances: Dimensions <= {DimensionToleranceMeters:F3} m | Pivot <= {PivotToleranceMeters:F3} m");

            foundCount = 0;
            validatedCount = 0;
            failedCount = 0;
            int totalVerts = 0;
            int totalTris = 0;

            foreach (var (assetName, expectedSize) in ExpectedAssets)
            {
                string fbxPath = $"{ModelsFolder}/{assetName}.fbx";
                GameObject modelRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;

                if (modelRoot == null || importer == null)
                {
                    failedCount++;
                    sb.AppendLine($"- [FAIL] {assetName}.fbx | Missing FBX asset or ModelImporter at {fbxPath}");
                    continue;
                }

                foundCount++;
                var issues = new List<string>();
                ModelMetrics metrics = ComputeEffectiveModelMetrics(modelRoot, issues);

                ValidateRootTransform(modelRoot.transform, issues);
                ValidateDimensionsAndPivot(metrics, expectedSize, issues);

                // Validate all material slots on every renderer are non-null and mapped in AssetMaterialMap.
                var slotSummary = new List<string>();
                if (!AssetMaterialMap.TryGetValue(assetName, out Dictionary<string, string> slotMap))
                {
                    issues.Add("no AssetMaterialMap entry defined");
                }
                else
                {
                    MeshRenderer[] renderers = modelRoot.GetComponentsInChildren<MeshRenderer>(true);
                    if (renderers.Length == 0)
                    {
                        issues.Add("no MeshRenderer found");
                    }
                    foreach (MeshRenderer mr in renderers)
                    {
                        if (mr.sharedMaterials == null || mr.sharedMaterials.Length == 0)
                        {
                            issues.Add($"renderer '{mr.name}' has 0 material slots");
                            continue;
                        }
                        for (int i = 0; i < mr.sharedMaterials.Length; i++)
                        {
                            Material mat = mr.sharedMaterials[i];
                            if (mat == null)
                            {
                                issues.Add($"renderer '{mr.name}' slot[{i}] is null");
                                slotSummary.Add("NULL");
                            }
                            else
                            {
                                string shaderName = mat.shader != null ? mat.shader.name : "NULL";
                                slotSummary.Add($"{mat.name} ({shaderName})");
                                if (!slotMap.ContainsKey(mat.name))
                                {
                                    issues.Add($"unmapped FBX material slot '{mat.name}' on '{mr.name}'");
                                }
                            }
                        }
                    }
                }

                totalVerts += metrics.VertexCount;
                totalTris += metrics.TriangleCount;

                Vector3 actualSize = metrics.EffectiveBounds.size;
                Vector3 delta = actualSize - expectedSize;
                float maxErr = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y), Mathf.Abs(delta.z));

                if (issues.Count == 0)
                {
                    validatedCount++;
                    sb.AppendLine(
                        $"- [PASS] {assetName}.fbx | Meshes={metrics.ValidMeshCount}/{metrics.MeshFilterCount}, " +
                        $"Renderers={metrics.RendererCount}, SubMeshes={metrics.SubMeshCount}, " +
                        $"UnityVerts={metrics.VertexCount}, UnityTris={metrics.TriangleCount} | " +
                        $"EffectiveSize=({actualSize.x:F3}, {actualSize.y:F3}, {actualSize.z:F3}) m (maxDelta={maxErr:F4} m), " +
                        $"MinY={metrics.EffectiveBounds.min.y:F4} m, CenterXZ=({metrics.EffectiveBounds.center.x:F4}, {metrics.EffectiveBounds.center.z:F4}) m");
                }
                else
                {
                    failedCount++;
                    sb.AppendLine($"- [FAIL] {assetName}.fbx | Issues: {string.Join("; ", issues)}");
                }

                sb.AppendLine(
                    $"    Importer: Scale={importer.globalScale}, UseUnits={importer.useFileUnits}, " +
                    $"BakeAxis={importer.bakeAxisConversion}, Comp={importer.meshCompression}, " +
                    $"RW={importer.isReadable}, GenColliders={importer.addCollider}, AnimType={importer.animationType}");
                sb.AppendLine($"    Slots: [{string.Join(", ", slotSummary)}]");
            }

            sb.AppendLine(
                $"=== Audit Summary: Found={foundCount}/{ExpectedAssets.Length} | " +
                $"Validated={validatedCount}/{ExpectedAssets.Length} | Failed={failedCount} | " +
                $"Sum UnityVerts={totalVerts}, Sum UnityTris={totalTris} (unique assets) ===");
            sb.AppendLine("Note: Structural/numerical audit only; visual orientation and shading require inspection in Unity Editor.");
            report = sb.ToString();
        }

        /// <summary>
        /// Computes transform-aware effective bounds in root-local space across all child MeshFilters,
        /// without requiring Mesh Read/Write (isReadable = false remains safe). Also verifies that
        /// every submesh uses MeshTopology.Triangles before dividing index counts by 3.
        /// </summary>
        private static ModelMetrics ComputeEffectiveModelMetrics(GameObject root, List<string> issues)
        {
            var metrics = new ModelMetrics();
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);

            metrics.MeshFilterCount = filters.Length;
            metrics.RendererCount = renderers.Length;

            if (filters.Length == 0)
            {
                issues.Add("no MeshFilter found");
                return metrics;
            }
            if (renderers.Length == 0)
            {
                issues.Add("no MeshRenderer found");
            }

            Matrix4x4 rootWorldToLocal = root.transform.worldToLocalMatrix;

            foreach (MeshFilter mf in filters)
            {
                if (mf.sharedMesh == null)
                {
                    issues.Add($"MeshFilter on '{mf.name}' has null sharedMesh");
                    continue;
                }

                Mesh mesh = mf.sharedMesh;
                metrics.ValidMeshCount++;
                metrics.SubMeshCount += mesh.subMeshCount;
                metrics.VertexCount += mesh.vertexCount;

                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    MeshTopology topo = mesh.GetTopology(s);
                    if (topo != MeshTopology.Triangles)
                    {
                        metrics.NonTriangleTopologyDetected = true;
                        issues.Add($"mesh '{mesh.name}' submesh[{s}] has non-triangle topology ({topo})");
                    }
                    else
                    {
                        metrics.TriangleCount += (int)(mesh.GetIndexCount(s) / 3);
                    }
                }

                // Transform all 8 local AABB corners into root-local space to account for hierarchy transforms.
                Matrix4x4 meshToRoot = rootWorldToLocal * mf.transform.localToWorldMatrix;
                Bounds lb = mesh.bounds;
                Vector3 mn = lb.min;
                Vector3 mx = lb.max;

                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    Vector3 corner = new Vector3(
                        ix == 0 ? mn.x : mx.x,
                        iy == 0 ? mn.y : mx.y,
                        iz == 0 ? mn.z : mx.z);
                    Vector3 rootSpacePt = meshToRoot.MultiplyPoint3x4(corner);

                    if (!metrics.HasBounds)
                    {
                        metrics.EffectiveBounds = new Bounds(rootSpacePt, Vector3.zero);
                        metrics.HasBounds = true;
                    }
                    else
                    {
                        metrics.EffectiveBounds.Encapsulate(rootSpacePt);
                    }
                }
            }

            return metrics;
        }

        private static void ValidateRootTransform(Transform root, List<string> issues)
        {
            if (root.localPosition.sqrMagnitude > PivotToleranceMeters * PivotToleranceMeters)
            {
                issues.Add($"root localPosition={root.localPosition} (expected zero)");
            }
            if (Quaternion.Angle(root.localRotation, Quaternion.identity) > RotationToleranceDegrees)
            {
                issues.Add($"root localRotation={root.localEulerAngles} (expected zero)");
            }
            if (Vector3.Distance(root.localScale, Vector3.one) > ScaleTolerance)
            {
                issues.Add($"root localScale={root.localScale} (expected (1,1,1))");
            }
        }

        private static void ValidateDimensionsAndPivot(ModelMetrics metrics, Vector3 expectedSize, List<string> issues)
        {
            if (!metrics.HasBounds)
            {
                issues.Add("could not compute effective bounds");
                return;
            }

            Vector3 actualSize = metrics.EffectiveBounds.size;
            Vector3 delta = actualSize - expectedSize;
            if (Mathf.Abs(delta.x) > DimensionToleranceMeters ||
                Mathf.Abs(delta.y) > DimensionToleranceMeters ||
                Mathf.Abs(delta.z) > DimensionToleranceMeters)
            {
                issues.Add(
                    $"effective size ({actualSize.x:F3}, {actualSize.y:F3}, {actualSize.z:F3}) differs from " +
                    $"expected ({expectedSize.x:F3}, {expectedSize.y:F3}, {expectedSize.z:F3}) beyond {DimensionToleranceMeters:F3} m");
            }

            if (Mathf.Abs(metrics.EffectiveBounds.min.y) > PivotToleranceMeters)
            {
                issues.Add($"bottom pivot minY={metrics.EffectiveBounds.min.y:F4} m (expected ~0)");
            }
            if (Mathf.Abs(metrics.EffectiveBounds.center.x) > PivotToleranceMeters ||
                Mathf.Abs(metrics.EffectiveBounds.center.z) > PivotToleranceMeters)
            {
                issues.Add(
                    $"horizontal pivot centerXZ=({metrics.EffectiveBounds.center.x:F4}, {metrics.EffectiveBounds.center.z:F4}) m (expected ~0,0)");
            }
        }

        /// <summary>
        /// Validates one generated prefab against the source FBX, curated URP/Lit materials,
        /// effective dimensions/pivot, and Stage B2.2 component restrictions.
        /// </summary>
        private static bool ValidateSinglePrefab(
            string assetName,
            Vector3 expectedSize,
            GameObject prefab,
            Dictionary<string, Material> curatedMaterials,
            out ModelMetrics metrics,
            out List<string> issues)
        {
            issues = new List<string>();
            metrics = ComputeEffectiveModelMetrics(prefab, issues);

            if (prefab.name != assetName)
            {
                issues.Add($"rootName='{prefab.name}' (expected '{assetName}')");
            }

            ValidateRootTransform(prefab.transform, issues);
            ValidateDimensionsAndPivot(metrics, expectedSize, issues);

            // Verify connected FBX source relationship (Prefab Variant referencing the original FBX).
            string fbxPath = $"{ModelsFolder}/{assetName}.fbx";
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                issues.Add($"source FBX missing at {fbxPath}");
            }
            else
            {
                GameObject sourceObj = PrefabUtility.GetCorrespondingObjectFromSource(prefab);
                if (sourceObj != fbxAsset)
                {
                    issues.Add("prefab is not connected to its expected FBX source asset");
                }
            }

            // Verify no premature physics or gameplay components exist.
            if (prefab.GetComponentInChildren<Rigidbody>(true) != null)
            {
                issues.Add("unexpected Rigidbody component");
            }
            if (prefab.GetComponentInChildren<Collider>(true) != null)
            {
                issues.Add("unexpected Collider component");
            }
            if (prefab.GetComponentsInChildren<MonoBehaviour>(true).Length > 0)
            {
                issues.Add("unexpected MonoBehaviour script component");
            }

            // Verify every MeshRenderer's material slots against the FBX slot order and curated material assets.
            if (fbxAsset != null && AssetMaterialMap.TryGetValue(assetName, out Dictionary<string, string> slotMap))
            {
                MeshRenderer[] fbxRenderers = fbxAsset.GetComponentsInChildren<MeshRenderer>(true);
                MeshRenderer[] prefabRenderers = prefab.GetComponentsInChildren<MeshRenderer>(true);

                if (fbxRenderers.Length != prefabRenderers.Length)
                {
                    issues.Add($"renderer count mismatch (prefab={prefabRenderers.Length}, fbx={fbxRenderers.Length})");
                }
                else
                {
                    for (int r = 0; r < prefabRenderers.Length; r++)
                    {
                        Material[] fbxMats = fbxRenderers[r].sharedMaterials;
                        Material[] prefabMats = prefabRenderers[r].sharedMaterials;

                        if (prefabMats.Length != fbxMats.Length)
                        {
                            issues.Add($"renderer[{r}] material count mismatch ({prefabMats.Length} vs {fbxMats.Length})");
                            continue;
                        }

                        for (int s = 0; s < fbxMats.Length; s++)
                        {
                            string sourceSlotName = fbxMats[s] != null ? fbxMats[s].name : string.Empty;
                            Material actualMat = prefabMats[s];

                            if (actualMat == null)
                            {
                                issues.Add($"renderer[{r}] slot[{s}] ('{sourceSlotName}') is null");
                                continue;
                            }

                            if (!slotMap.TryGetValue(sourceSlotName, out string expectedMatName))
                            {
                                issues.Add($"renderer[{r}] slot[{s}] ('{sourceSlotName}') is unmapped");
                                continue;
                            }

                            if (!curatedMaterials.TryGetValue(expectedMatName, out Material expectedMat) || expectedMat == null)
                            {
                                issues.Add($"curated material '{expectedMatName}' missing in {MaterialsFolder}");
                                continue;
                            }

                            if (actualMat != expectedMat)
                            {
                                issues.Add(
                                    $"renderer[{r}] slot[{s}] ('{sourceSlotName}') uses '{actualMat.name}' instead of '{expectedMat.name}'");
                            }
                            else if (actualMat.shader == null || actualMat.shader.name != UrpLitShaderName)
                            {
                                issues.Add($"material '{actualMat.name}' does not use '{UrpLitShaderName}'");
                            }
                        }
                    }
                }
            }

            return issues.Count == 0;
        }

        private static Dictionary<string, Material> LoadCuratedMaterials()
        {
            var dict = new Dictionary<string, Material>();
            foreach (MaterialSpec spec in MaterialSpecs)
            {
                string matPath = $"{MaterialsFolder}/{spec.AssetName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null)
                {
                    dict[spec.AssetName] = mat;
                }
            }
            return dict;
        }

        private static void ApplyMaterialSpec(Material mat, MaterialSpec spec, Shader urpLit)
        {
            if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetFloat("_Surface", 0f);      // 0 = Opaque
            mat.SetFloat("_WorkflowMode", 1f); // 1 = Metallic workflow
            mat.SetFloat("_Cull", 2f);         // 2 = Backface culling (Render Face: Front)
            mat.SetColor("_BaseColor", spec.BaseColor);
            mat.SetFloat("_Metallic", spec.Metallic);
            mat.SetFloat("_Smoothness", spec.Smoothness);

            if (spec.Emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", spec.EmissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
        }

        private static bool IsMaterialMatchingSpec(Material mat, MaterialSpec spec, Shader urpLit)
        {
            if (mat == null || mat.shader != urpLit) return false;
            if (Mathf.Abs(mat.GetFloat("_Surface") - 0f) > ColorFloatTolerance) return false;
            if (Mathf.Abs(mat.GetFloat("_Metallic") - spec.Metallic) > ColorFloatTolerance) return false;
            if (Mathf.Abs(mat.GetFloat("_Smoothness") - spec.Smoothness) > ColorFloatTolerance) return false;
            if (!ColorsApproximatelyEqual(mat.GetColor("_BaseColor"), spec.BaseColor)) return false;

            bool hasEmission = mat.IsKeywordEnabled("_EMISSION");
            if (hasEmission != spec.Emissive) return false;
            if (spec.Emissive && !ColorsApproximatelyEqual(mat.GetColor("_EmissionColor"), spec.EmissionColor)) return false;

            return true;
        }

        private static bool ColorsApproximatelyEqual(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) <= ColorFloatTolerance &&
                   Mathf.Abs(a.g - b.g) <= ColorFloatTolerance &&
                   Mathf.Abs(a.b - b.b) <= ColorFloatTolerance &&
                   Mathf.Abs(a.a - b.a) <= ColorFloatTolerance;
        }

        /// <summary>
        /// Creates nested folders inside Assets/ using AssetDatabase.CreateFolder so Unity
        /// generates proper paired .meta files for every directory level.
        /// </summary>
        private static void EnsureFolderPath(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
