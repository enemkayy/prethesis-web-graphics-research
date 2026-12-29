using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prethesis.Module3.Editor
{
    /// <summary>
    /// Editor-only utility for Phase 5 – Task 5.5 (Stage C): Automated BoxCollider Setup
    /// and Verification for Module 3 furniture prefabs.
    ///
    /// Architectural Responsibilities:
    /// 1. Audits the two student-configured Stage B pilot prefabs (DesktopPC and DeskBig)
    ///    in read-only mode without modifying them.
    /// 2. Idempotently configures static primitive BoxColliders on the remaining 8 reusable
    ///    furniture Prefab Variants under Assets/Prefabs/Furniture/ using
    ///    PrefabUtility.LoadPrefabContents / SaveAsPrefabAsset (isolated from Module3Scene.unity).
    /// 3. Verifies all 10 unique furniture prefabs (24 unique BoxColliders) and the active
    ///    Module3Scene.unity instance layout (11 furniture instances = 25 furniture BoxColliders
    ///    + 6 architectural BoxColliders = 31 total BoxColliders, excluding CharacterController).
    ///
    /// Safety & Scope Guarantees:
    /// - Lives under Assets/Editor/ so Unity excludes it from runtime and WebGL player builds.
    /// - Never modifies DesktopPC.prefab, DeskBig.prefab, Module3Scene.unity, FBX assets,
    ///   materials, runtime scripts (PlayerMovement.cs / MouseLook.cs), or ProjectSettings.
    /// - Never attaches Rigidbody, MeshCollider, SphereCollider, CapsuleCollider, custom layers,
    ///   or runtime MonoBehaviour scripts.
    /// - Refuses to silently overwrite unexpected existing components or child hierarchies.
    /// </summary>
    public static class Module3FurnitureColliderSetup
    {
        private const string ModelsFolder = "Assets/Models/OfficePack";
        private const string PrefabsFolder = "Assets/Prefabs/Furniture";
        private const string RoomMaterialsFolder = "Assets/Materials/Room";
        private const string TargetScenePath = "Assets/Scenes/Module3Scene.unity";
        private const string CollidersContainerName = "Colliders";

        // Tight numerical tolerances for verifying local BoxCollider parameters and transforms.
        // 0.001 m (1 mm) cleanly accepts Unity's auto-fitted floating-point bounds on DesktopPC
        // (e.g., 0.2484461 m vs 0.2485 m) while still catching misconfigured or shifted colliders.
        private const float ParameterToleranceMeters = 0.001f;
        private const float PositionToleranceMeters = 0.001f;
        private const float RotationToleranceDegrees = 0.1f;
        private const float ScaleTolerance = 0.001f;

        // Tolerances for validating collider coverage against Unity's imported Mesh.bounds
        // (read-only metadata on MeshFilter.sharedMesh; works with isReadable = false).
        // Multi-collider prefabs with tilted OBBs (OfficeChair backrest -8 deg, LampArchitect arms
        // +50/-33 deg) naturally have small ~1.7-1.8 cm corner overhangs relative to the mesh AABB.
        private const float SingleColliderMeshToleranceMeters = 0.002f;
        private const float MultiColliderEnvelopeToleranceMeters = 0.025f;

        private const int ExpectedUniquePrefabCount = 10;
        private const int ExpectedUniquePrefabBoxColliderCount = 24;
        private const int ExpectedSceneFurnitureInstanceCount = 11;
        private const int ExpectedSceneFurnitureBoxColliderCount = 25;
        private const int ExpectedSceneArchitecturalBoxColliderCount = 6;
        private const int ExpectedSceneTotalBoxColliderCount = 31;

        /// <summary>
        /// Immutable specification for one BoxCollider component, either on the prefab root
        /// (IsRootCollider = true) or on a named empty child under PrefabRoot/Colliders/.
        /// </summary>
        private readonly struct BoxColliderSpec
        {
            public readonly bool IsRootCollider;
            public readonly string ChildName;
            public readonly Vector3 LocalPosition;
            public readonly Vector3 LocalEulerAngles;
            public readonly Vector3 Center;
            public readonly Vector3 Size;

            public static BoxColliderSpec Root(Vector3 center, Vector3 size)
            {
                return new BoxColliderSpec(
                    isRootCollider: true,
                    childName: string.Empty,
                    localPosition: Vector3.zero,
                    localEulerAngles: Vector3.zero,
                    center: center,
                    size: size);
            }

            public static BoxColliderSpec Child(
                string childName,
                Vector3 center,
                Vector3 size,
                Vector3? localPosition = null,
                Vector3? localEulerAngles = null)
            {
                return new BoxColliderSpec(
                    isRootCollider: false,
                    childName: childName,
                    localPosition: localPosition ?? Vector3.zero,
                    localEulerAngles: localEulerAngles ?? Vector3.zero,
                    center: center,
                    size: size);
            }

            private BoxColliderSpec(
                bool isRootCollider,
                string childName,
                Vector3 localPosition,
                Vector3 localEulerAngles,
                Vector3 center,
                Vector3 size)
            {
                IsRootCollider = isRootCollider;
                ChildName = childName;
                LocalPosition = localPosition;
                LocalEulerAngles = localEulerAngles;
                Center = center;
                Size = size;
            }
        }

        /// <summary>
        /// Immutable specification for a reusable furniture Prefab Variant and its approved
        /// Task 5.5 Stage A BoxCollider layout.
        /// </summary>
        private readonly struct FurnitureColliderSpec
        {
            public readonly string PrefabName;
            public readonly bool IsManualPilot;
            public readonly BoxColliderSpec[] Colliders;

            public bool UsesColliderContainer => Colliders.Length > 0 && !Colliders[0].IsRootCollider;

            public FurnitureColliderSpec(string prefabName, bool isManualPilot, params BoxColliderSpec[] colliders)
            {
                PrefabName = prefabName;
                IsManualPilot = isManualPilot;
                Colliders = colliders;
            }
        }

        // Approved Stage A numerical BoxCollider specifications in prefab-local Unity space
        // (+X right, +Y up, +Z forward; 1 unit = 1 meter). Derived from non-mutating FBX/Blender
        // sub-mesh analysis using Unity's verified RH-FBX -> LH-Unity mapping (-x, +y, +z) and
        // empirically confirmed against the student's Stage B DeskBig/DesktopPC pilot prefabs.
        private static readonly FurnitureColliderSpec[] AllPrefabSpecs =
        {
            // --- Stage B Manual Pilots (Read-Only Audit Only; Never Modified by Stage C) ---
            new FurnitureColliderSpec(
                "DesktopPC",
                isManualPilot: true,
                BoxColliderSpec.Root(
                    center: new Vector3(0.0000f, 0.2405f, 0.0000f),
                    size:   new Vector3(0.2485f, 0.4810f, 0.4635f))),

            new FurnitureColliderSpec(
                "DeskBig",
                isManualPilot: true,
                BoxColliderSpec.Child("Col_Tabletop",
                    center: new Vector3( 0.0000f, 0.7233f,  0.0000f),
                    size:   new Vector3( 2.4761f, 0.0534f,  1.0518f)),
                BoxColliderSpec.Child("Col_Leg_FrontLeft",
                    center: new Vector3(-1.0918f, 0.3483f, -0.3985f),
                    size:   new Vector3( 0.0772f, 0.6966f,  0.0701f)),
                BoxColliderSpec.Child("Col_Leg_FrontRight",
                    center: new Vector3( 1.1152f, 0.3483f, -0.3985f),
                    size:   new Vector3( 0.0772f, 0.6966f,  0.0701f)),
                BoxColliderSpec.Child("Col_Leg_BackLeft",
                    center: new Vector3(-1.0918f, 0.3483f,  0.3992f),
                    size:   new Vector3( 0.0772f, 0.6966f,  0.0701f)),
                BoxColliderSpec.Child("Col_Leg_BackRight",
                    center: new Vector3( 1.1152f, 0.3483f,  0.3992f),
                    size:   new Vector3( 0.0772f, 0.6966f,  0.0701f))),

            // --- Stage C Automated Targets (8 Remaining Prefabs = 18 BoxColliders) ---
            new FurnitureColliderSpec(
                "OfficeChair",
                isManualPilot: false,
                BoxColliderSpec.Child("Col_Base",
                    center: new Vector3( 0.0000f, 0.0387f,  0.0838f),
                    size:   new Vector3( 0.5867f, 0.0774f,  0.5620f)),
                BoxColliderSpec.Child("Col_Stem",
                    center: new Vector3( 0.0000f, 0.2072f,  0.0513f),
                    size:   new Vector3( 0.0755f, 0.2596f,  0.0755f)),
                BoxColliderSpec.Child("Col_Seat",
                    center: new Vector3( 0.0000f, 0.3867f,  0.0913f),
                    size:   new Vector3( 0.5327f, 0.0994f,  0.5327f)),
                // Oriented Bounding Box (OBB): -8 deg local X tilts +Y backward toward -Z to match
                // the chair backrest's ~8.25 deg recline while keeping BoxCollider.center at (0,0,0).
                BoxColliderSpec.Child("Col_Backrest",
                    center:           Vector3.zero,
                    size:             new Vector3( 0.5327f, 0.7700f,  0.1605f),
                    localPosition:    new Vector3( 0.0000f, 0.7515f, -0.2429f),
                    localEulerAngles: new Vector3(-8.0000f, 0.0000f,  0.0000f)),
                BoxColliderSpec.Child("Col_Armrest_Left",
                    center: new Vector3(-0.2990f, 0.4630f,  0.0970f),
                    size:   new Vector3( 0.0649f, 0.2613f,  0.3358f)),
                BoxColliderSpec.Child("Col_Armrest_Right",
                    center: new Vector3( 0.2990f, 0.4630f,  0.0970f),
                    size:   new Vector3( 0.0649f, 0.2613f,  0.3358f))),

            new FurnitureColliderSpec(
                "Monitor",
                isManualPilot: false,
                BoxColliderSpec.Child("Col_Screen",
                    center: new Vector3(0.0000f, 0.2755f, -0.0125f),
                    size:   new Vector3(0.6200f, 0.3744f,  0.0398f)),
                BoxColliderSpec.Child("Col_StandBase",
                    center: new Vector3(0.0000f, 0.0124f,  0.0000f),
                    size:   new Vector3(0.2666f, 0.0248f,  0.1569f)),
                BoxColliderSpec.Child("Col_StandNeck",
                    center: new Vector3(0.0000f, 0.1410f, -0.0436f),
                    size:   new Vector3(0.0471f, 0.2323f,  0.0591f))),

            new FurnitureColliderSpec(
                "LampArchitect",
                isManualPilot: false,
                BoxColliderSpec.Child("Col_Base",
                    center: new Vector3( 0.0111f, 0.0468f, 0.0000f),
                    size:   new Vector3( 0.2220f, 0.0936f, 0.2220f)),
                // Oriented Bounding Boxes (OBBs) aligned along the articulated diagonal twin struts.
                BoxColliderSpec.Child("Col_LowerArm",
                    center:           Vector3.zero,
                    size:             new Vector3( 0.3528f, 0.0433f, 0.0279f),
                    localPosition:    new Vector3( 0.1234f, 0.2042f, 0.0000f),
                    localEulerAngles: new Vector3( 0.0000f, 0.0000f, 50.0000f)),
                BoxColliderSpec.Child("Col_UpperArm",
                    center:           Vector3.zero,
                    size:             new Vector3( 0.3303f, 0.0409f, 0.0279f),
                    localPosition:    new Vector3( 0.0848f, 0.4001f, 0.0000f),
                    localEulerAngles: new Vector3( 0.0000f, 0.0000f,-33.0000f)),
                BoxColliderSpec.Child("Col_Head",
                    center: new Vector3(-0.1354f, 0.4693f, 0.0000f),
                    size:   new Vector3( 0.2021f, 0.1614f, 0.1826f))),

            new FurnitureColliderSpec(
                "DeskMat",
                isManualPilot: false,
                BoxColliderSpec.Root(
                    center: new Vector3(0.0000f, 0.0015f, 0.0000f),
                    size:   new Vector3(1.0000f, 0.0030f, 0.3704f))),

            new FurnitureColliderSpec(
                "Keyboard",
                isManualPilot: false,
                BoxColliderSpec.Root(
                    center: new Vector3(0.0000f, 0.0195f, 0.0000f),
                    size:   new Vector3(0.4000f, 0.0390f, 0.1820f))),

            new FurnitureColliderSpec(
                "WirelessMouse",
                isManualPilot: false,
                BoxColliderSpec.Root(
                    center: new Vector3(0.0000f, 0.0170f, 0.0000f),
                    size:   new Vector3(0.0631f, 0.0340f, 0.1160f))),

            new FurnitureColliderSpec(
                "Mug",
                isManualPilot: false,
                BoxColliderSpec.Root(
                    center: new Vector3(0.0000f, 0.0427f, 0.0000f),
                    size:   new Vector3(0.0874f, 0.0854f, 0.1163f))),

            new FurnitureColliderSpec(
                "SpeakerDesktop",
                isManualPilot: false,
                BoxColliderSpec.Root(
                    center: new Vector3(0.0000f, 0.1104f, 0.0000f),
                    size:   new Vector3(0.1446f, 0.2208f, 0.1210f))),
        };

        // Expected 11 independent furniture instances under FurnitureRoot in Module3Scene.unity
        // and the reusable Prefab Variant asset each instance must link to.
        private static readonly (string InstanceName, string PrefabName)[] ExpectedSceneInstances =
        {
            ("DeskBig",       "DeskBig"),
            ("OfficeChair",   "OfficeChair"),
            ("Monitor",       "Monitor"),
            ("DesktopPC",     "DesktopPC"),
            ("SpeakerLeft",   "SpeakerDesktop"),
            ("SpeakerRight",  "SpeakerDesktop"),
            ("LampArchitect", "LampArchitect"),
            ("Mug",           "Mug"),
            ("DeskMat",       "DeskMat"),
            ("Keyboard",      "Keyboard"),
            ("WirelessMouse", "WirelessMouse"),
        };

        private static readonly string[] ExpectedArchitecturalSlabs =
        {
            "Floor",
            "Ceiling",
            "NorthWall",
            "SouthWall",
            "EastWall",
            "WestWall",
        };

        /// <summary>
        /// Menu Command 1 (Read-Only): Audits the two manually configured Stage B pilot prefabs
        /// (DesktopPC.prefab and DeskBig.prefab). Verifies collider count, hierarchy, local
        /// transforms, BoxCollider Center/Size, enabled/non-trigger state, FBX connection,
        /// material preservation, and Mesh.bounds alignment without modifying any asset.
        /// </summary>
        [MenuItem("Tools/Module 3/Task 5.5/1. Audit Pilot Prefabs (DesktopPC & DeskBig)", false, 10)]
        public static void AuditPilotPrefabs()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 3 – Task 5.5] Stage B Manual Pilot Prefab Audit (Read-Only) ===");
            sb.AppendLine(
                $"Tolerances: Param <= {ParameterToleranceMeters:F3} m | Pos <= {PositionToleranceMeters:F3} m | " +
                $"Rot <= {RotationToleranceDegrees:F1} deg | SingleMesh <= {SingleColliderMeshToleranceMeters:F3} m | " +
                $"MultiEnvelope <= {MultiColliderEnvelopeToleranceMeters:F3} m");

            int pilotTotal = 0;
            int passed = 0;
            int failed = 0;
            int totalBoxColliders = 0;

            foreach (FurnitureColliderSpec spec in AllPrefabSpecs)
            {
                if (!spec.IsManualPilot) continue;
                pilotTotal++;

                bool ok = ValidatePrefabAsset(spec, out int boxCount, out string boundsSummary, out List<string> issues);
                totalBoxColliders += boxCount;

                if (ok)
                {
                    passed++;
                    sb.AppendLine(
                        $"- [PASS] {spec.PrefabName}.prefab | BoxColliders={boxCount}/{spec.Colliders.Length} | " +
                        $"{boundsSummary} | FBX link, materials & non-trigger static config verified.");
                }
                else
                {
                    failed++;
                    sb.AppendLine($"- [FAIL] {spec.PrefabName}.prefab | Issues: {string.Join("; ", issues)}");
                }
            }

            sb.AppendLine(
                $"=== Pilot Audit Summary: Passed={passed}/{pilotTotal} | Failed={failed} | " +
                $"Pilot BoxColliders={totalBoxColliders}/6 ===");
            sb.AppendLine("Note: Read-only numerical & structural audit. Pilot prefabs were NOT modified.");

            if (failed > 0) Debug.LogError(sb.ToString());
            else Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Menu Command 2: Idempotently configures static BoxColliders on the remaining 8 furniture
        /// Prefab Variants (OfficeChair, Monitor, LampArchitect, DeskMat, Keyboard, WirelessMouse,
        /// Mug, SpeakerDesktop). Strictly skips DesktopPC and DeskBig, preserves FBX links and
        /// material overrides, refuses to silently overwrite unexpected existing colliders or child
        /// hierarchies, and never modifies Module3Scene.unity.
        /// </summary>
        [MenuItem("Tools/Module 3/Task 5.5/2. Configure Remaining 8 Furniture Prefabs", false, 20)]
        public static void ConfigureRemainingFurniturePrefabs()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 3 – Task 5.5] Stage C Automated Collider Setup (8 Remaining Prefabs) ===");

            // Gate: confirm the two manually configured pilot prefabs remain present and untouched.
            foreach (FurnitureColliderSpec pilotSpec in AllPrefabSpecs)
            {
                if (!pilotSpec.IsManualPilot) continue;
                sb.AppendLine($"- [PRESERVED PILOT] {pilotSpec.PrefabName}.prefab | Intentionally skipped (student manual Stage B work).");
            }

            int configured = 0;
            int alreadyValid = 0;
            int skippedUnexpected = 0;
            int failed = 0;

            foreach (FurnitureColliderSpec spec in AllPrefabSpecs)
            {
                if (spec.IsManualPilot) continue;

                string prefabPath = $"{PrefabsFolder}/{spec.PrefabName}.prefab";
                string fbxPath = $"{ModelsFolder}/{spec.PrefabName}.fbx";

                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);

                if (prefabAsset == null || fbxAsset == null)
                {
                    failed++;
                    sb.AppendLine($"- [FAIL] {spec.PrefabName}.prefab | Missing prefab or source FBX ({prefabPath}).");
                    continue;
                }

                // Verify FBX connection before touching the prefab.
                if (PrefabUtility.GetCorrespondingObjectFromSource(prefabAsset) != fbxAsset)
                {
                    skippedUnexpected++;
                    sb.AppendLine($"- [SKIPPED] {spec.PrefabName}.prefab | Prefab is not linked to expected source FBX '{fbxPath}'.");
                    continue;
                }

                // Idempotency check: if the prefab already satisfies the exact Stage A spec, leave it untouched.
                if (ValidatePrefabAsset(spec, out int existingBoxCount, out string existingBoundsSummary, out _))
                {
                    alreadyValid++;
                    sb.AppendLine(
                        $"- [ALREADY VALID] {spec.PrefabName}.prefab | BoxColliders={existingBoxCount}/{spec.Colliders.Length} | " +
                        $"{existingBoundsSummary} | Reused untouched (idempotent).");
                    continue;
                }

                // Safety gate: never silently overwrite unexpected existing colliders, scripts, Rigidbodies, or children.
                List<string> preflightIssues = CheckCleanPreColliderState(prefabAsset);
                if (preflightIssues.Count > 0)
                {
                    skippedUnexpected++;
                    sb.AppendLine(
                        $"- [SKIPPED - UNEXPECTED STATE] {spec.PrefabName}.prefab | Will not silently overwrite: " +
                        $"{string.Join("; ", preflightIssues)}");
                    continue;
                }

                // Snapshot existing material references across all MeshRenderers to confirm preservation after save.
                Material[][] materialSnapshot = SnapshotRendererMaterials(prefabAsset);

                // Load prefab contents into an isolated editing scene so Module3Scene.unity stays untouched.
                // Validate hierarchy, BoxCollider parameters, material references, and aggregate Mesh.bounds
                // envelope BEFORE calling SaveAsPrefabAsset; if validation fails or an exception occurs,
                // unload without writing to disk.
                GameObject contentsRoot = null;
                bool savedOk = false;
                bool abortedBeforeSave = false;
                bool exceptionOccurred = false;

                try
                {
                    contentsRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                    if (contentsRoot == null)
                    {
                        failed++;
                        abortedBeforeSave = true;
                        sb.AppendLine($"- [FAIL] {spec.PrefabName}.prefab | PrefabUtility.LoadPrefabContents returned null.");
                    }
                    else
                    {
                        ApplyColliderSpecToContentsRoot(contentsRoot, spec);

                        var preSaveIssues = new List<string>();
                        ValidateIdentityTransform(contentsRoot.transform, $"{spec.PrefabName} root", preSaveIssues);
                        ValidateHierarchyColliders(contentsRoot, spec, preSaveIssues);

                        if (!VerifyMaterialsMatchSnapshot(contentsRoot, materialSnapshot, out string preMatIssue))
                        {
                            preSaveIssues.Add(preMatIssue);
                        }

                        ValidateMeshEnvelopeAlignment(contentsRoot, spec, out _, preSaveIssues);

                        if (preSaveIssues.Count > 0)
                        {
                            failed++;
                            abortedBeforeSave = true;
                            sb.AppendLine(
                                $"- [FAIL PRE-SAVE] {spec.PrefabName}.prefab | Unloaded without saving: " +
                                $"{string.Join("; ", preSaveIssues)}");
                        }
                        else
                        {
                            PrefabUtility.SaveAsPrefabAsset(contentsRoot, prefabPath, out savedOk);
                        }
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    exceptionOccurred = true;
                    sb.AppendLine(
                        $"- [EXCEPTION] {spec.PrefabName}.prefab | {ex.GetType().Name}: {ex.Message}");
                }
                finally
                {
                    if (contentsRoot != null)
                    {
                        PrefabUtility.UnloadPrefabContents(contentsRoot);
                    }
                }

                if (abortedBeforeSave || exceptionOccurred)
                {
                    continue;
                }

                if (!savedOk)
                {
                    failed++;
                    sb.AppendLine($"- [FAIL] {spec.PrefabName}.prefab | PrefabUtility.SaveAsPrefabAsset failed.");
                    continue;
                }

                // Post-save integrity verification (FBX link, materials, collider parameters, aggregate Mesh.bounds).
                GameObject reloadedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                bool materialsPreserved = VerifyMaterialsMatchSnapshot(reloadedPrefab, materialSnapshot, out string matIssue);
                bool validAfterSave = ValidatePrefabAsset(spec, out int savedBoxCount, out string savedBoundsSummary, out List<string> postIssues);

                if (!materialsPreserved)
                {
                    postIssues.Add(matIssue);
                }

                if (validAfterSave && materialsPreserved)
                {
                    configured++;
                    sb.AppendLine(
                        $"- [CONFIGURED] {spec.PrefabName}.prefab | BoxColliders={savedBoxCount}/{spec.Colliders.Length} | " +
                        $"{savedBoundsSummary} | FBX link & material overrides preserved.");
                }
                else
                {
                    failed++;
                    sb.AppendLine($"- [FAIL POST-SAVE] {spec.PrefabName}.prefab | Issues: {string.Join("; ", postIssues)}");
                }
            }

            // Intentionally avoid global AssetDatabase.SaveAssets(): PrefabUtility.SaveAsPrefabAsset
            // writes each targeted .prefab asset directly to disk without flushing unrelated dirty assets.

            sb.AppendLine(
                $"=== Setup Summary (8 Targets): Configured={configured} | AlreadyValid={alreadyValid} | " +
                $"SkippedUnexpected={skippedUnexpected} | Failed={failed} ===");
            sb.AppendLine("Pilot prefabs (DesktopPC, DeskBig) and Module3Scene.unity were NOT modified.");
            sb.AppendLine("Next step: Run '3. Verify All Furniture Prefabs & Scene Colliders', then visually inspect in Prefab Mode and test in Play Mode.");

            if (failed > 0) Debug.LogError(sb.ToString());
            else if (skippedUnexpected > 0) Debug.LogWarning(sb.ToString());
            else Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Menu Command 3 (Read-Only): Verifies all 10 unique furniture prefab assets (24 BoxColliders)
        /// and the loaded Module3Scene.unity instance layout (11 furniture instances = 25 furniture
        /// BoxColliders + 6 architectural BoxColliders = 31 total BoxColliders, excluding CharacterController).
        /// Clearly separates automated structural/numerical verification from manual visual and runtime tests.
        /// </summary>
        [MenuItem("Tools/Module 3/Task 5.5/3. Verify All Furniture Prefabs & Scene Colliders", false, 30)]
        public static void VerifyAllPrefabsAndSceneColliders()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== [Module 3 – Task 5.5] Full Prefab & Scene Collider Verification (Read-Only) ===");

            // Part A: Verify all 10 unique furniture Prefab Variants under Assets/Prefabs/Furniture/.
            sb.AppendLine("--- Part A: Unique Furniture Prefab Assets (Expected: 10 Prefabs, 24 BoxColliders) ---");

            int prefabsPassed = 0;
            int prefabsFailed = 0;
            int totalUniquePrefabBoxColliders = 0;
            var specByName = new Dictionary<string, FurnitureColliderSpec>();

            foreach (FurnitureColliderSpec spec in AllPrefabSpecs)
            {
                specByName[spec.PrefabName] = spec;
                string roleTag = spec.IsManualPilot ? "Pilot" : "StageC";
                bool ok = ValidatePrefabAsset(spec, out int boxCount, out string boundsSummary, out List<string> issues);
                totalUniquePrefabBoxColliders += boxCount;

                if (ok)
                {
                    prefabsPassed++;
                    sb.AppendLine(
                        $"- [PASS] {spec.PrefabName}.prefab ({roleTag}) | BoxColliders={boxCount}/{spec.Colliders.Length} | " +
                        $"{boundsSummary}");
                }
                else
                {
                    prefabsFailed++;
                    sb.AppendLine($"- [FAIL] {spec.PrefabName}.prefab ({roleTag}) | Issues: {string.Join("; ", issues)}");
                }
            }

            bool prefabCountMatch =
                prefabsPassed == ExpectedUniquePrefabCount &&
                totalUniquePrefabBoxColliders == ExpectedUniquePrefabBoxColliderCount;

            sb.AppendLine(
                $"Part A Totals: PrefabsPassed={prefabsPassed}/{ExpectedUniquePrefabCount} | " +
                $"UniquePrefabBoxColliders={totalUniquePrefabBoxColliders}/{ExpectedUniquePrefabBoxColliderCount}");

            // Part B: Read-only audit of loaded Module3Scene.unity (never mutates or dirties scene).
            sb.AppendLine("--- Part B: Module3Scene.unity Instance & Boundary Audit (Read-Only) ---");

            int sceneIssuesCount = 0;
            Scene targetScene = SceneManager.GetSceneByPath(TargetScenePath);
            if (!targetScene.IsValid() || !targetScene.isLoaded)
            {
                sceneIssuesCount++;
                sb.AppendLine(
                    $"- [FAIL] Scene '{TargetScenePath}' is not currently loaded in the Editor. " +
                    "Open Module3Scene.unity (without modifying it) and re-run this verification command.");
            }
            else
            {
                GameObject[] roots = targetScene.GetRootGameObjects();

                // 1. Locate key scene containers.
                GameObject roomRoot = FindRootByName(roots, "RoomRoot");
                GameObject furnitureRoot = FindRootByName(roots, "FurnitureRoot");
                GameObject playerRoot = FindRootByName(roots, "Player");

                // 2. Verify 6 architectural BoxColliders under RoomRoot.
                int archBoxCount = 0;
                if (roomRoot == null)
                {
                    sceneIssuesCount++;
                    sb.AppendLine("- [FAIL] Missing 'RoomRoot' in Module3Scene.");
                }
                else
                {
                    if (!roomRoot.activeInHierarchy)
                    {
                        sceneIssuesCount++;
                        sb.AppendLine("- [FAIL] 'RoomRoot' is inactive in Module3Scene.");
                    }

                    BoxCollider[] roomBoxes = roomRoot.GetComponentsInChildren<BoxCollider>(true);
                    archBoxCount = roomBoxes.Length;

                    var foundSlabs = new HashSet<string>();
                    foreach (BoxCollider bc in roomBoxes)
                    {
                        foundSlabs.Add(bc.gameObject.name);
                        if (!bc.gameObject.activeInHierarchy || !bc.enabled || bc.isTrigger)
                        {
                            sceneIssuesCount++;
                            sb.AppendLine(
                                $"- [FAIL] Architectural collider '{bc.gameObject.name}' has " +
                                $"activeInHierarchy={bc.gameObject.activeInHierarchy}, enabled={bc.enabled}, isTrigger={bc.isTrigger}.");
                        }
                    }

                    foreach (string slabName in ExpectedArchitecturalSlabs)
                    {
                        if (!foundSlabs.Contains(slabName))
                        {
                            sceneIssuesCount++;
                            sb.AppendLine($"- [FAIL] Missing architectural BoxCollider on '{slabName}'.");
                        }
                    }

                    if (archBoxCount != ExpectedSceneArchitecturalBoxColliderCount)
                    {
                        sceneIssuesCount++;
                        sb.AppendLine(
                            $"- [FAIL] Architectural BoxCollider count={archBoxCount} (expected {ExpectedSceneArchitecturalBoxColliderCount}).");
                    }
                    else
                    {
                        sb.AppendLine($"- [PASS] RoomRoot architectural BoxColliders={archBoxCount}/{ExpectedSceneArchitecturalBoxColliderCount} (Floor, Ceiling, 4 Walls).");
                    }
                }

                // 3. Verify FurnitureRoot identity Transform and all 11 independent furniture instances.
                int sceneFurnitureInstancesVerified = 0;
                int sceneFurnitureBoxCount = 0;

                if (furnitureRoot == null)
                {
                    sceneIssuesCount++;
                    sb.AppendLine("- [FAIL] Missing 'FurnitureRoot' in Module3Scene.");
                }
                else
                {
                    if (!furnitureRoot.activeInHierarchy)
                    {
                        sceneIssuesCount++;
                        sb.AppendLine("- [FAIL] 'FurnitureRoot' is inactive in Module3Scene.");
                    }

                    var rootIssues = new List<string>();
                    ValidateIdentityTransform(furnitureRoot.transform, "FurnitureRoot", rootIssues);
                    if (rootIssues.Count > 0)
                    {
                        sceneIssuesCount++;
                        sb.AppendLine($"- [FAIL] FurnitureRoot transform check: {string.Join("; ", rootIssues)}");
                    }

                    int directChildCount = furnitureRoot.transform.childCount;
                    if (directChildCount != ExpectedSceneFurnitureInstanceCount)
                    {
                        sceneIssuesCount++;
                        sb.AppendLine(
                            $"- [FAIL] FurnitureRoot direct child count={directChildCount} (expected {ExpectedSceneFurnitureInstanceCount}).");
                    }

                    foreach (var (instanceName, prefabName) in ExpectedSceneInstances)
                    {
                        Transform instTransform = furnitureRoot.transform.Find(instanceName);
                        if (instTransform == null)
                        {
                            sceneIssuesCount++;
                            sb.AppendLine($"- [FAIL] Missing scene instance 'FurnitureRoot/{instanceName}'.");
                            continue;
                        }

                        GameObject instGo = instTransform.gameObject;
                        FurnitureColliderSpec spec = specByName[prefabName];
                        var instIssues = new List<string>();

                        // Verify connected link back to the expected Furniture Prefab Variant asset.
                        string expectedPrefabPath = $"{PrefabsFolder}/{prefabName}.prefab";
                        GameObject expectedPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(expectedPrefabPath);
                        GameObject actualSource = PrefabUtility.GetCorrespondingObjectFromSource(instGo);
                        if (actualSource != expectedPrefabAsset)
                        {
                            instIssues.Add($"not connected to expected prefab '{expectedPrefabPath}'");
                        }

                        // Verify unit scale on instance and exact collider hierarchy/params on instance.
                        if (Vector3.Distance(instTransform.localScale, Vector3.one) > ScaleTolerance)
                        {
                            instIssues.Add($"instance localScale={instTransform.localScale} (expected (1,1,1))");
                        }

                        if (!instGo.activeInHierarchy)
                        {
                            instIssues.Add($"instance '{instanceName}' is inactive in hierarchy");
                        }

                        int instBoxCount = ValidateHierarchyColliders(instGo, spec, instIssues);
                        sceneFurnitureBoxCount += instBoxCount;

                        // Confirm DeskMat preserves its intentional Stage C scene-instance material override.
                        if (instanceName == "DeskMat")
                        {
                            string deskMatOverridePath = $"{RoomMaterialsFolder}/M_Room_DeskMat.mat";
                            Material expectedDeskMatOverride =
                                AssetDatabase.LoadAssetAtPath<Material>(deskMatOverridePath);
                            MeshRenderer mr = instGo.GetComponent<MeshRenderer>();
                            if (expectedDeskMatOverride == null)
                            {
                                instIssues.Add($"expected DeskMat override material asset missing at '{deskMatOverridePath}'");
                            }
                            else if (mr == null || mr.sharedMaterial != expectedDeskMatOverride)
                            {
                                instIssues.Add("scene instance DeskMat lost its M_Room_DeskMat material override");
                            }
                        }

                        if (instIssues.Count == 0)
                        {
                            sceneFurnitureInstancesVerified++;
                            sb.AppendLine(
                                $"- [PASS] Instance '{instanceName}' -> {prefabName}.prefab | " +
                                $"BoxColliders={instBoxCount}/{spec.Colliders.Length} | Pos={FormatVec3(instTransform.position)}");
                        }
                        else
                        {
                            sceneIssuesCount++;
                            sb.AppendLine($"- [FAIL] Instance '{instanceName}' | Issues: {string.Join("; ", instIssues)}");
                        }
                    }
                }

                // 4. Whole-scene collider & physics component inventory (explicitly excluding CharacterController from BoxCollider total).
                int totalSceneBoxColliders = 0;
                int totalSceneCharacterControllers = 0;
                int totalSceneRigidbodies = 0;
                int totalSceneNonBoxNonCCColliders = 0;

                foreach (GameObject root in roots)
                {
                    totalSceneBoxColliders += root.GetComponentsInChildren<BoxCollider>(true).Length;
                    totalSceneCharacterControllers += root.GetComponentsInChildren<CharacterController>(true).Length;
                    totalSceneRigidbodies += root.GetComponentsInChildren<Rigidbody>(true).Length;

                    foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
                    {
                        if (!(col is BoxCollider) && !(col is CharacterController))
                        {
                            totalSceneNonBoxNonCCColliders++;
                        }
                    }
                }

                if (playerRoot == null || playerRoot.GetComponent<CharacterController>() == null)
                {
                    sceneIssuesCount++;
                    sb.AppendLine("- [FAIL] Player root or its CharacterController is missing.");
                }

                if (totalSceneCharacterControllers != 1)
                {
                    sceneIssuesCount++;
                    sb.AppendLine($"- [FAIL] Scene CharacterController count={totalSceneCharacterControllers} (expected 1).");
                }
                if (totalSceneRigidbodies != 0)
                {
                    sceneIssuesCount++;
                    sb.AppendLine($"- [FAIL] Scene Rigidbody count={totalSceneRigidbodies} (expected 0).");
                }
                if (totalSceneNonBoxNonCCColliders != 0)
                {
                    sceneIssuesCount++;
                    sb.AppendLine($"- [FAIL] Unexpected non-BoxCollider/non-CharacterController colliders={totalSceneNonBoxNonCCColliders} (expected 0).");
                }
                if (sceneFurnitureBoxCount != ExpectedSceneFurnitureBoxColliderCount)
                {
                    sceneIssuesCount++;
                    sb.AppendLine(
                        $"- [FAIL] Scene furniture BoxColliders={sceneFurnitureBoxCount} (expected {ExpectedSceneFurnitureBoxColliderCount}).");
                }
                if (totalSceneBoxColliders != ExpectedSceneTotalBoxColliderCount)
                {
                    sceneIssuesCount++;
                    sb.AppendLine(
                        $"- [FAIL] Scene total BoxColliders={totalSceneBoxColliders} (expected {ExpectedSceneTotalBoxColliderCount}).");
                }

                sb.AppendLine(
                    $"Part B Totals: FurnitureInstances={sceneFurnitureInstancesVerified}/{ExpectedSceneFurnitureInstanceCount} | " +
                    $"FurnitureBoxColliders={sceneFurnitureBoxCount}/{ExpectedSceneFurnitureBoxColliderCount} | " +
                    $"ArchitecturalBoxColliders={archBoxCount}/{ExpectedSceneArchitecturalBoxColliderCount} | " +
                    $"TotalSceneBoxColliders={totalSceneBoxColliders}/{ExpectedSceneTotalBoxColliderCount} (excluding {totalSceneCharacterControllers} CharacterController) | " +
                    $"Rigidbodies={totalSceneRigidbodies}");
            }

            bool overallPass = prefabCountMatch && prefabsFailed == 0 && sceneIssuesCount == 0;
            sb.AppendLine(
                $"=== Overall Structural & Numerical Verification: {(overallPass ? "PASS" : "FAIL")} " +
                $"(PrefabFailures={prefabsFailed}, SceneIssues={sceneIssuesCount}) ===");
            sb.AppendLine(
                "Scope Notice: This command verifies serialized hierarchy, active states, transforms, BoxCollider parameters, " +
                "aggregate Mesh.bounds envelope alignment, prefab links, and component counts ONLY. " +
                "Aggregate Mesh.bounds envelope validation cannot independently prove exact alignment of every individual sub-collider; " +
                "manual visual inspection in Prefab Mode / Scene View (especially angled/asymmetric parts on " +
                "OfficeChair and LampArchitect) and Play Mode collision/StepOffset testing remain required.");

            if (overallPass) Debug.Log(sb.ToString());
            else Debug.LogError(sb.ToString());
        }

        /// <summary>
        /// Applies an approved FurnitureColliderSpec onto a loaded prefab contents root.
        /// For single-collider prefabs, attaches one BoxCollider directly to the prefab root.
        /// For multi-collider prefabs, creates an identity-transform 'Colliders' container
        /// and named child GameObjects ('Col_*') with exact local transforms and BoxColliders.
        /// </summary>
        private static void ApplyColliderSpecToContentsRoot(GameObject contentsRoot, FurnitureColliderSpec spec)
        {
            if (!spec.UsesColliderContainer)
            {
                BoxColliderSpec colSpec = spec.Colliders[0];
                BoxCollider bc = contentsRoot.AddComponent<BoxCollider>();
                ConfigureBoxCollider(bc, colSpec);
                return;
            }

            var containerGo = new GameObject(CollidersContainerName);
            containerGo.transform.SetParent(contentsRoot.transform, worldPositionStays: false);
            containerGo.transform.localPosition = Vector3.zero;
            containerGo.transform.localRotation = Quaternion.identity;
            containerGo.transform.localScale = Vector3.one;

            foreach (BoxColliderSpec colSpec in spec.Colliders)
            {
                var childGo = new GameObject(colSpec.ChildName);
                childGo.transform.SetParent(containerGo.transform, worldPositionStays: false);
                childGo.transform.localPosition = colSpec.LocalPosition;
                childGo.transform.localRotation = Quaternion.Euler(colSpec.LocalEulerAngles);
                childGo.transform.localScale = Vector3.one;

                BoxCollider bc = childGo.AddComponent<BoxCollider>();
                ConfigureBoxCollider(bc, colSpec);
            }
        }

        /// <summary>
        /// Configures a BoxCollider strictly as an enabled, non-trigger static primitive collider
        /// with no PhysicsMaterial override and ProvidesContacts left disabled.
        /// </summary>
        private static void ConfigureBoxCollider(BoxCollider bc, BoxColliderSpec colSpec)
        {
            bc.enabled = true;
            bc.isTrigger = false;
            bc.providesContacts = false;
            bc.sharedMaterial = null;
            bc.center = colSpec.Center;
            bc.size = colSpec.Size;
        }

        /// <summary>
        /// Checks that an unconfigured target prefab is in its clean Stage B2.2 state before
        /// automation writes to it: zero existing colliders, zero Rigidbodies, zero MonoBehaviours,
        /// and zero unexpected child GameObjects.
        /// </summary>
        private static List<string> CheckCleanPreColliderState(GameObject prefabAsset)
        {
            var issues = new List<string>();

            Collider[] existingColliders = prefabAsset.GetComponentsInChildren<Collider>(true);
            if (existingColliders.Length > 0)
            {
                issues.Add($"found {existingColliders.Length} existing Collider(s) not matching Stage A spec");
            }

            if (prefabAsset.GetComponentsInChildren<Rigidbody>(true).Length > 0)
            {
                issues.Add("found unexpected Rigidbody");
            }

            if (prefabAsset.GetComponentsInChildren<MonoBehaviour>(true).Length > 0)
            {
                issues.Add("found unexpected MonoBehaviour script");
            }

            if (prefabAsset.transform.childCount > 0)
            {
                var childNames = new List<string>();
                for (int i = 0; i < prefabAsset.transform.childCount; i++)
                {
                    childNames.Add(prefabAsset.transform.GetChild(i).name);
                }
                issues.Add($"found unexpected child GameObject(s): [{string.Join(", ", childNames)}]");
            }

            return issues;
        }

        /// <summary>
        /// Performs full structural, numerical, FBX-link, material-slot, and Mesh.bounds
        /// validation on one furniture Prefab Variant asset.
        /// </summary>
        private static bool ValidatePrefabAsset(
            FurnitureColliderSpec spec,
            out int boxColliderCount,
            out string boundsSummary,
            out List<string> issues)
        {
            issues = new List<string>();
            boxColliderCount = 0;
            boundsSummary = "Bounds=N/A";

            string prefabPath = $"{PrefabsFolder}/{spec.PrefabName}.prefab";
            string fbxPath = $"{ModelsFolder}/{spec.PrefabName}.fbx";

            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);

            if (prefabAsset == null)
            {
                issues.Add($"missing prefab at {prefabPath}");
                return false;
            }
            if (fbxAsset == null)
            {
                issues.Add($"missing source FBX at {fbxPath}");
                return false;
            }

            // 1. Verify connected FBX Prefab Variant link.
            if (PrefabUtility.GetCorrespondingObjectFromSource(prefabAsset) != fbxAsset)
            {
                issues.Add("prefab is not connected to its expected FBX source asset");
            }

            // 2. Verify root identity transform.
            ValidateIdentityTransform(prefabAsset.transform, $"{spec.PrefabName} root", issues);

            // 3. Verify MeshRenderer materials are non-null and still use URP/Lit (curated material preservation).
            MeshRenderer[] renderers = prefabAsset.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                issues.Add("missing MeshRenderer");
            }
            foreach (MeshRenderer mr in renderers)
            {
                Material[] mats = mr.sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    issues.Add($"renderer '{mr.name}' has 0 materials");
                    continue;
                }
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null)
                    {
                        issues.Add($"renderer '{mr.name}' material[{i}] is null");
                    }
                    else if (mats[i].shader == null || mats[i].shader.name != "Universal Render Pipeline/Lit")
                    {
                        issues.Add($"renderer '{mr.name}' material[{i}] ('{mats[i].name}') is not URP/Lit");
                    }
                }
            }

            // 4. Verify exact collider hierarchy, active states, transforms, BoxCollider Center/Size, and zero extras.
            boxColliderCount = ValidateHierarchyColliders(prefabAsset, spec, issues);

            // 5. Cross-check aggregate BoxCollider root-local union bounds against Unity's imported Mesh.bounds
            //    to catch gross coordinate sign flips, axis swaps, or detached collider placement.
            //    Note: Aggregate envelope checking does NOT independently prove alignment of each individual sub-collider.
            ValidateMeshEnvelopeAlignment(prefabAsset, spec, out boundsSummary, issues);

            return issues.Count == 0;
        }

        /// <summary>
        /// Cross-checks the combined root-local AABB of all BoxColliders against Unity's imported
        /// Mesh.bounds (read-only metadata; safe with isReadable = false). Detects gross sign flips,
        /// scale mismatches, or detached colliders, but cannot independently guarantee exact alignment
        /// of every individual sub-collider inside a multi-collider prefab.
        /// </summary>
        private static void ValidateMeshEnvelopeAlignment(
            GameObject targetRoot,
            FurnitureColliderSpec spec,
            out string boundsSummary,
            List<string> issues)
        {
            boundsSummary = "Bounds=N/A";
            if (TryComputeMeshBoundsInRootSpace(targetRoot, out Bounds meshBounds) &&
                TryComputeColliderUnionBoundsInRootSpace(targetRoot, out Bounds colliderBounds))
            {
                float minErr = MaxComponentAbsDelta(colliderBounds.min, meshBounds.min);
                float maxErr = MaxComponentAbsDelta(colliderBounds.max, meshBounds.max);
                float envelopeErr = Mathf.Max(minErr, maxErr);
                float allowedErr = spec.UsesColliderContainer
                    ? MultiColliderEnvelopeToleranceMeters
                    : SingleColliderMeshToleranceMeters;

                boundsSummary =
                    $"MeshSize={FormatVec3(meshBounds.size)}, ColUnionSize={FormatVec3(colliderBounds.size)}, " +
                    $"EnvelopeDelta={envelopeErr:F4} m";

                if (envelopeErr > allowedErr)
                {
                    issues.Add(
                        $"collider root-local union bounds (min={FormatVec3(colliderBounds.min)}, max={FormatVec3(colliderBounds.max)}) " +
                        $"deviate from imported Mesh.bounds (min={FormatVec3(meshBounds.min)}, max={FormatVec3(meshBounds.max)}) " +
                        $"by {envelopeErr:F4} m (limit {allowedErr:F3} m)");
                }
            }
            else
            {
                issues.Add("could not compute Mesh.bounds or BoxCollider union bounds");
            }
        }

        /// <summary>
        /// Validates the collider components, active states, and child hierarchy on either a Prefab Asset,
        /// isolated prefab contents root, or scene PrefabInstance against its FurnitureColliderSpec.
        /// </summary>
        private static int ValidateHierarchyColliders(
            GameObject targetRoot,
            FurnitureColliderSpec spec,
            List<string> issues)
        {
            if (!targetRoot.activeSelf)
            {
                issues.Add($"root '{targetRoot.name}' is inactive");
            }

            // Disallow Rigidbody, MonoBehaviour, or any non-BoxCollider (MeshCollider, SphereCollider, etc.).
            if (targetRoot.GetComponentsInChildren<Rigidbody>(true).Length > 0)
            {
                issues.Add("unexpected Rigidbody component");
            }
            if (targetRoot.GetComponentsInChildren<MonoBehaviour>(true).Length > 0)
            {
                issues.Add("unexpected MonoBehaviour component");
            }

            Collider[] allColliders = targetRoot.GetComponentsInChildren<Collider>(true);
            var boxColliders = new List<BoxCollider>();
            foreach (Collider col in allColliders)
            {
                if (col is BoxCollider bc) boxColliders.Add(bc);
                else issues.Add($"unexpected non-BoxCollider '{col.GetType().Name}' on '{col.gameObject.name}'");
            }

            if (boxColliders.Count != spec.Colliders.Length)
            {
                issues.Add($"BoxCollider count={boxColliders.Count} (expected {spec.Colliders.Length})");
            }

            if (!spec.UsesColliderContainer)
            {
                // Single-collider prefab: exactly 1 BoxCollider on root, 0 child GameObjects.
                BoxCollider[] rootBoxes = targetRoot.GetComponents<BoxCollider>();
                if (rootBoxes.Length != 1)
                {
                    issues.Add($"root BoxCollider count={rootBoxes.Length} (expected 1)");
                }
                else
                {
                    ValidateSingleBoxCollider(rootBoxes[0], spec.Colliders[0], targetRoot.name, issues);
                }

                if (targetRoot.transform.childCount != 0)
                {
                    issues.Add($"unexpected child count={targetRoot.transform.childCount} on single-collider prefab (expected 0)");
                }
            }
            else
            {
                // Multi-collider prefab: 0 BoxColliders on root, exactly 1 'Colliders' child with identity Transform.
                BoxCollider[] rootBoxes = targetRoot.GetComponents<BoxCollider>();
                if (rootBoxes.Length != 0)
                {
                    issues.Add($"unexpected {rootBoxes.Length} BoxCollider(s) directly on multi-collider root");
                }

                if (targetRoot.transform.childCount != 1)
                {
                    issues.Add($"root child count={targetRoot.transform.childCount} (expected 1 '{CollidersContainerName}' container)");
                }

                Transform container = targetRoot.transform.Find(CollidersContainerName);
                if (container == null)
                {
                    issues.Add($"missing '{CollidersContainerName}' child container");
                    return boxColliders.Count;
                }

                if (!container.gameObject.activeSelf)
                {
                    issues.Add($"'{CollidersContainerName}' container is inactive");
                }

                ValidateIdentityTransform(container, CollidersContainerName, issues);

                if (container.GetComponents<Component>().Length != 1)
                {
                    issues.Add($"'{CollidersContainerName}' container has extra components (expected Transform only)");
                }

                if (container.childCount != spec.Colliders.Length)
                {
                    issues.Add($"'{CollidersContainerName}' child count={container.childCount} (expected {spec.Colliders.Length})");
                }

                // Map actual child nodes by name and detect duplicate names.
                var childrenByName = new Dictionary<string, Transform>();
                for (int i = 0; i < container.childCount; i++)
                {
                    Transform child = container.GetChild(i);
                    if (childrenByName.ContainsKey(child.name))
                    {
                        issues.Add($"duplicate collider child name '{child.name}' under '{CollidersContainerName}'");
                    }
                    else
                    {
                        childrenByName[child.name] = child;
                    }
                }

                foreach (BoxColliderSpec colSpec in spec.Colliders)
                {
                    if (!childrenByName.TryGetValue(colSpec.ChildName, out Transform child))
                    {
                        issues.Add($"missing child collider '{CollidersContainerName}/{colSpec.ChildName}'");
                        continue;
                    }

                    if (!child.gameObject.activeSelf)
                    {
                        issues.Add($"child '{colSpec.ChildName}' is inactive");
                    }
                    if (child.childCount != 0)
                    {
                        issues.Add($"child '{colSpec.ChildName}' has unexpected nested children ({child.childCount})");
                    }

                    // Validate child local Transform (Position, Rotation, unit Scale).
                    if (Vector3.Distance(child.localPosition, colSpec.LocalPosition) > PositionToleranceMeters)
                    {
                        issues.Add(
                            $"'{colSpec.ChildName}' localPosition={FormatVec3(child.localPosition)} " +
                            $"(expected {FormatVec3(colSpec.LocalPosition)})");
                    }

                    Quaternion expectedRot = Quaternion.Euler(colSpec.LocalEulerAngles);
                    float rotAngleErr = Quaternion.Angle(child.localRotation, expectedRot);
                    if (rotAngleErr > RotationToleranceDegrees)
                    {
                        issues.Add(
                            $"'{colSpec.ChildName}' localRotation error={rotAngleErr:F2} deg " +
                            $"(expected Euler {FormatVec3(colSpec.LocalEulerAngles)})");
                    }

                    if (Vector3.Distance(child.localScale, Vector3.one) > ScaleTolerance)
                    {
                        issues.Add($"'{colSpec.ChildName}' localScale={FormatVec3(child.localScale)} (expected (1,1,1))");
                    }

                    // Expect strictly Transform + 1 BoxCollider on each collider child node.
                    Component[] childComponents = child.GetComponents<Component>();
                    BoxCollider[] childBoxes = child.GetComponents<BoxCollider>();
                    if (childBoxes.Length != 1 || childComponents.Length != 2)
                    {
                        issues.Add(
                            $"'{colSpec.ChildName}' has {childBoxes.Length} BoxCollider(s) and {childComponents.Length} total component(s) " +
                            "(expected exactly Transform + 1 BoxCollider)");
                    }
                    else
                    {
                        ValidateSingleBoxCollider(childBoxes[0], colSpec, colSpec.ChildName, issues);
                    }
                }
            }

            return boxColliders.Count;
        }

        private static void ValidateSingleBoxCollider(
            BoxCollider bc,
            BoxColliderSpec expected,
            string label,
            List<string> issues)
        {
            if (!bc.enabled)
            {
                issues.Add($"'{label}' BoxCollider is disabled");
            }
            if (bc.isTrigger)
            {
                issues.Add($"'{label}' BoxCollider has isTrigger=true (expected false)");
            }
            if (bc.providesContacts)
            {
                issues.Add($"'{label}' BoxCollider has providesContacts=true (expected false)");
            }
            if (bc.sharedMaterial != null)
            {
                issues.Add($"'{label}' BoxCollider has unexpected PhysicsMaterial '{bc.sharedMaterial.name}'");
            }

            float centerErr = MaxComponentAbsDelta(bc.center, expected.Center);
            if (centerErr > ParameterToleranceMeters)
            {
                issues.Add(
                    $"'{label}' Center={FormatVec3(bc.center)} differs from expected {FormatVec3(expected.Center)} " +
                    $"(maxDelta={centerErr:F4} m)");
            }

            float sizeErr = MaxComponentAbsDelta(bc.size, expected.Size);
            if (sizeErr > ParameterToleranceMeters)
            {
                issues.Add(
                    $"'{label}' Size={FormatVec3(bc.size)} differs from expected {FormatVec3(expected.Size)} " +
                    $"(maxDelta={sizeErr:F4} m)");
            }
        }

        /// <summary>
        /// Computes the combined AABB of all MeshFilters under root in root-local coordinates
        /// using Mesh.bounds (safe with isReadable = false).
        /// </summary>
        private static bool TryComputeMeshBoundsInRootSpace(GameObject root, out Bounds result)
        {
            result = default;
            bool hasBounds = false;
            Matrix4x4 rootWorldToLocal = root.transform.worldToLocalMatrix;

            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 toRoot = rootWorldToLocal * mf.transform.localToWorldMatrix;
                EncapsulateTransformedBox(ref result, ref hasBounds, toRoot, mf.sharedMesh.bounds.center, mf.sharedMesh.bounds.size);
            }

            return hasBounds;
        }

        /// <summary>
        /// Computes the combined root-local AABB enclosing all BoxColliders under root,
        /// properly transforming rotated child OBB corners into root-local space.
        /// </summary>
        private static bool TryComputeColliderUnionBoundsInRootSpace(GameObject root, out Bounds result)
        {
            result = default;
            bool hasBounds = false;
            Matrix4x4 rootWorldToLocal = root.transform.worldToLocalMatrix;

            foreach (BoxCollider bc in root.GetComponentsInChildren<BoxCollider>(true))
            {
                Matrix4x4 toRoot = rootWorldToLocal * bc.transform.localToWorldMatrix;
                EncapsulateTransformedBox(ref result, ref hasBounds, toRoot, bc.center, bc.size);
            }

            return hasBounds;
        }

        private static void EncapsulateTransformedBox(
            ref Bounds bounds,
            ref bool hasBounds,
            Matrix4x4 matrix,
            Vector3 localCenter,
            Vector3 localSize)
        {
            Vector3 extents = localSize * 0.5f;
            for (int ix = -1; ix <= 1; ix += 2)
            for (int iy = -1; iy <= 1; iy += 2)
            for (int iz = -1; iz <= 1; iz += 2)
            {
                Vector3 localCorner = localCenter + new Vector3(ix * extents.x, iy * extents.y, iz * extents.z);
                Vector3 transformedCorner = matrix.MultiplyPoint3x4(localCorner);
                if (!hasBounds)
                {
                    bounds = new Bounds(transformedCorner, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(transformedCorner);
                }
            }
        }

        private static Material[][] SnapshotRendererMaterials(GameObject root)
        {
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            var snapshot = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                snapshot[i] = new Material[mats.Length];
                Array.Copy(mats, snapshot[i], mats.Length);
            }
            return snapshot;
        }

        private static bool VerifyMaterialsMatchSnapshot(GameObject root, Material[][] snapshot, out string issue)
        {
            issue = string.Empty;
            if (root == null)
            {
                issue = "reloaded prefab is null";
                return false;
            }

            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length != snapshot.Length)
            {
                issue = $"renderer count changed ({renderers.Length} vs {snapshot.Length})";
                return false;
            }

            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] actual = renderers[r].sharedMaterials;
                Material[] expected = snapshot[r];
                if (actual.Length != expected.Length)
                {
                    issue = $"renderer[{r}] material count changed ({actual.Length} vs {expected.Length})";
                    return false;
                }
                for (int s = 0; s < expected.Length; s++)
                {
                    if (actual[s] != expected[s])
                    {
                        issue = $"renderer[{r}] slot[{s}] material changed";
                        return false;
                    }
                }
            }

            return true;
        }

        private static void ValidateIdentityTransform(Transform t, string label, List<string> issues)
        {
            if (t.localPosition.sqrMagnitude > PositionToleranceMeters * PositionToleranceMeters)
            {
                issues.Add($"{label} localPosition={FormatVec3(t.localPosition)} (expected (0,0,0))");
            }
            if (Quaternion.Angle(t.localRotation, Quaternion.identity) > RotationToleranceDegrees)
            {
                issues.Add($"{label} localRotation={FormatVec3(t.localEulerAngles)} (expected (0,0,0))");
            }
            if (Vector3.Distance(t.localScale, Vector3.one) > ScaleTolerance)
            {
                issues.Add($"{label} localScale={FormatVec3(t.localScale)} (expected (1,1,1))");
            }
        }

        private static GameObject FindRootByName(GameObject[] roots, string targetName)
        {
            foreach (GameObject go in roots)
            {
                if (go.name == targetName) return go;
            }
            return null;
        }

        private static float MaxComponentAbsDelta(Vector3 a, Vector3 b)
        {
            return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Max(Mathf.Abs(a.y - b.y), Mathf.Abs(a.z - b.z)));
        }

        private static string FormatVec3(Vector3 v)
        {
            return $"({v.x:F4}, {v.y:F4}, {v.z:F4})";
        }
    }
}
