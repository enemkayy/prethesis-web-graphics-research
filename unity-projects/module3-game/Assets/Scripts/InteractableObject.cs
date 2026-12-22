using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Prethesis.Module3
{
    /// <summary>
    /// Marks a furniture GameObject root as interactive for Module 3 (Web Games) raycast targeting,
    /// manages non-destructive visual highlight feedback via <see cref="MaterialPropertyBlock"/>,
    /// precomputes local collider and base-support geometry, and constructs collider-free visual
    /// placement preview ghosts.
    ///
    /// Architectural Scope (Phase 5 - Task 5.6 - Stages B &amp; C.1):
    /// - Attached to the root GameObject of an interactive furniture prefab variant (for example,
    ///   <c>Mug.prefab</c>, <c>Keyboard.prefab</c>, <c>WirelessMouse.prefab</c>) so both
    ///   single-collider prefabs (BoxCollider on root) and multi-collider prefabs
    ///   (<c>Colliders/Col_*</c> children, including rotated OBB children) resolve cleanly via
    ///   <see cref="Component.GetComponentInParent{T}()"/>.
    /// - Preserves Stage B's exact <see cref="MaterialPropertyBlock"/> per-material precedence rule
    ///   and lossless restoration without mutating shared <see cref="Material"/> assets or cloning
    ///   runtime materials.
    /// - Precomputes relative <see cref="BoxCollider"/> poses and the bottom base-support footprint
    ///   once in <see cref="Awake"/> (accounting for non-central pivots and rotated child colliders).
    /// - Builds temporary, collider-free visual preview GameObjects using shared preview materials.
    /// - Scope Assumption: Targets Module 3's established unit-scale (<c>1, 1, 1</c>), upright
    ///   furniture transforms resting on horizontal placement surfaces (not arbitrary non-uniformly
    ///   scaled or sheared hierarchies).
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractableObject : MonoBehaviour
    {
        /// <summary>
        /// Precomputed local pose and dimensions of a <see cref="BoxCollider"/> relative to the
        /// <see cref="InteractableObject"/> root <see cref="Transform"/>.
        /// Supports both root-attached colliders and nested/rotated child OBB colliders.
        /// </summary>
        public readonly struct LocalBoxColliderInfo
        {
            /// <summary>Center of the BoxCollider in the InteractableObject root's local space.</summary>
            public readonly Vector3 RelativeCenter;

            /// <summary>Rotation of the BoxCollider relative to the InteractableObject root.</summary>
            public readonly Quaternion RelativeRotation;

            /// <summary>Full world-scale dimensions (width, height, depth) of the BoxCollider in meters.</summary>
            public readonly Vector3 Size;

            public LocalBoxColliderInfo(Vector3 relativeCenter, Quaternion relativeRotation, Vector3 size)
            {
                RelativeCenter = relativeCenter;
                RelativeRotation = relativeRotation;
                Size = size;
            }
        }

        // URP Lit materials store albedo/base tint in "_BaseColor" (verified in Assets/Materials/OfficePack/).
        // Most OfficePack materials do not enable the "_EMISSION" shader keyword, so modifying
        // "_EmissionColor" would have no visible effect. "_Color" is retained only as a fallback
        // for shaders that expose the legacy color property name.
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorPropertyId = Shader.PropertyToID("_Color");

        // Any BoxCollider whose lowest local Y lies within 2 cm of the object's overall lowest Y
        // contributes to its base-support footprint (e.g., Col_Base on LampArchitect or Col_StandBase
        // on Monitor, excluding overhanging upper arms or display panels).
        private const float BaseSupportVerticalBandMeters = 0.02f;

        [Header("Identity")]
        [Tooltip("Human-readable name shown in the interaction HUD. Falls back to the GameObject name when blank.")]
        [SerializeField] private string displayName = string.Empty;

        [Header("Manipulation Settings")]
        [Tooltip("When true, pressing R rotates the placement candidate around the vertical Y axis.")]
        [SerializeField] private bool canRotate = true;

        // Cached active colliders under this interactive root (supports both root and child collider layouts).
        private Collider[] cachedColliders = System.Array.Empty<Collider>();

        // Precomputed BoxCollider poses relative to this root for exact rotated OBB validation.
        private LocalBoxColliderInfo[] localBoxColliders = System.Array.Empty<LocalBoxColliderInfo>();

        // Precomputed bottom-support footprint in root-local coordinates (accounts for non-central pivots).
        private float localBottomY;
        private Vector2 localSupportCenterXZ;
        private Vector2 localSupportHalfExtentsXZ;

        // Cached renderer metadata and pre-highlight MaterialPropertyBlock snapshots for lossless restoration.
        private RendererHighlightEntry[] rendererEntries = System.Array.Empty<RendererHighlightEntry>();

        // Tracks whether this object currently has an active highlight override applied.
        // Keeping this flag allows switching directly between Hover and Selected tints using the
        // original baseline colors without overwriting the saved pre-highlight property blocks.
        private bool isHighlighted;

        /// <summary>
        /// Gets the user-facing name displayed in the interaction prompt.
        /// Returns <see cref="displayName"/> when configured; otherwise falls back to
        /// <see cref="Object.name"/> so duplicated prefab instances (such as SpeakerLeft and
        /// SpeakerRight) remain individually identifiable without extra configuration.
        /// </summary>
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName.Trim();

        /// <summary>
        /// Gets whether this object supports Y-axis rotation (<c>R</c>) during placement manipulation.
        /// </summary>
        public bool CanRotate => canRotate;

        /// <summary>
        /// Gets the number of active <see cref="Collider"/> components cached under this furniture root.
        /// </summary>
        public int ColliderCount => cachedColliders.Length;

        /// <summary>
        /// Gets a read-only view of the cached <see cref="Collider"/> components belonging to this object.
        /// </summary>
        public IReadOnlyList<Collider> Colliders => cachedColliders;

        /// <summary>
        /// Gets the precomputed root-relative <see cref="BoxCollider"/> poses used for OBB overlap validation.
        /// </summary>
        public IReadOnlyList<LocalBoxColliderInfo> LocalBoxColliders => localBoxColliders;

        /// <summary>
        /// Gets the lowest local Y coordinate (in meters) across this object's representative colliders.
        /// Equals <c>0.0 m</c> for bottom-pivoted OfficePack prefabs and still handles non-zero bottom pivots.
        /// </summary>
        public float LocalBottomY => localBottomY;

        /// <summary>
        /// Gets the horizontal XZ midpoint of this object's bottom-contacting support collider(s)
        /// in root-local space (accounts for non-central bases such as <c>LampArchitect.Col_Base</c>).
        /// </summary>
        public Vector2 LocalSupportCenterXZ => localSupportCenterXZ;

        /// <summary>
        /// Gets the exact (un-inset) horizontal half-width and half-depth (in meters) of this
        /// object's bottom-contacting support footprint in root-local space.
        /// </summary>
        public Vector2 LocalSupportHalfExtentsXZ => localSupportHalfExtentsXZ;

        /// <summary>
        /// Unity lifecycle callback invoked once when the component is loaded (before Start).
        /// Caches all active colliders, precomputes local OBB and base-support geometry, and caches
        /// renderers once so runtime raycasting, highlighting, and placement validation avoid repeated
        /// hierarchy scans.
        /// </summary>
        private void Awake()
        {
            CacheCollidersAndPlacementGeometry();
            CacheRenderers();
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component or GameObject is disabled.
        /// Restores original renderer property blocks immediately so disabled objects never retain
        /// stale highlight tinting.
        /// </summary>
        private void OnDisable()
        {
            ClearHighlight();
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component or GameObject is destroyed
        /// (including when exiting Play Mode). Ensures all temporary property block overrides
        /// are cleared cleanly.
        /// </summary>
        private void OnDestroy()
        {
            ClearHighlight();
        }

        /// <summary>
        /// Checks whether <paramref name="candidate"/> is one of the cached colliders owned by this
        /// interactive furniture root.
        /// </summary>
        public bool OwnsCollider(Collider candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            for (int i = 0; i < cachedColliders.Length; i++)
            {
                if (cachedColliders[i] == candidate)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Builds a standalone, collider-free visual preview ("ghost") GameObject matching this
        /// object's active mesh geometry and local sub-mesh transforms.
        ///
        /// Safety Guarantees:
        /// - Contains ONLY <see cref="MeshFilter"/> (referencing existing <c>sharedMesh</c>) and
        ///   <see cref="MeshRenderer"/> (referencing the provided shared preview <see cref="Material"/>).
        /// - Contains ZERO <see cref="Collider"/>, ZERO <see cref="Rigidbody"/>, ZERO
        ///   <see cref="InteractableObject"/>, and ZERO gameplay/input scripts.
        /// - Disables shadow casting and shadow receiving so the translucent ghost does not alter
        ///   room lighting.
        /// - Never mutates original furniture materials or allocates runtime material instances.
        /// </summary>
        /// <param name="initialPreviewMaterial">Shared URP transparent preview material assigned to every slot.</param>
        /// <param name="previewRenderers">Output array of created preview <see cref="MeshRenderer"/> components.</param>
        /// <returns>
        /// The created root preview GameObject (caller owns destroying it on confirm/cancel), or
        /// <c>null</c> if <paramref name="initialPreviewMaterial"/> is null or no active, enabled
        /// mesh visuals exist to build a usable preview.
        /// </returns>
        public GameObject CreatePlacementPreview(Material initialPreviewMaterial, out MeshRenderer[] previewRenderers)
        {
            if (initialPreviewMaterial == null)
            {
                previewRenderers = System.Array.Empty<MeshRenderer>();
                return null;
            }

            GameObject previewRoot = new GameObject($"__PlacementPreview_{gameObject.name}");
            previewRoot.transform.SetPositionAndRotation(transform.position, transform.rotation);
            previewRoot.transform.localScale = Vector3.one;

            MeshFilter[] sourceFilters = GetComponentsInChildren<MeshFilter>(includeInactive: false);
            List<MeshRenderer> createdRenderers = new List<MeshRenderer>(sourceFilters.Length);

            Matrix4x4 rootWorldToLocal = transform.worldToLocalMatrix;
            Quaternion inverseRootRotation = Quaternion.Inverse(transform.rotation);

            for (int i = 0; i < sourceFilters.Length; i++)
            {
                MeshFilter sourceFilter = sourceFilters[i];
                if (sourceFilter == null || sourceFilter.sharedMesh == null)
                {
                    continue;
                }

                MeshRenderer sourceRenderer = sourceFilter.GetComponent<MeshRenderer>();
                if (sourceRenderer == null || !sourceRenderer.enabled)
                {
                    continue;
                }

                Material[] sourceMaterials = sourceRenderer.sharedMaterials;
                int slotCount = sourceMaterials != null && sourceMaterials.Length > 0 ? sourceMaterials.Length : 1;

                GameObject visualChild = new GameObject(sourceFilter.gameObject.name + "_GhostVisual");
                visualChild.transform.SetParent(previewRoot.transform, worldPositionStays: false);

                // Compute child visual transform strictly relative to this InteractableObject root
                // so nested mesh hierarchies align accurately on the preview root.
                Vector3 relativePosition = rootWorldToLocal.MultiplyPoint3x4(sourceFilter.transform.position);
                Quaternion relativeRotation = inverseRootRotation * sourceFilter.transform.rotation;
                Vector3 worldScale = sourceFilter.transform.lossyScale;

                visualChild.transform.localPosition = relativePosition;
                visualChild.transform.localRotation = relativeRotation;
                visualChild.transform.localScale = worldScale;

                MeshFilter ghostFilter = visualChild.AddComponent<MeshFilter>();
                ghostFilter.sharedMesh = sourceFilter.sharedMesh;

                MeshRenderer ghostRenderer = visualChild.AddComponent<MeshRenderer>();
                ghostRenderer.shadowCastingMode = ShadowCastingMode.Off;
                ghostRenderer.receiveShadows = false;
                ghostRenderer.lightProbeUsage = LightProbeUsage.Off;
                ghostRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

                Material[] previewSlots = new Material[slotCount];
                for (int s = 0; s < slotCount; s++)
                {
                    previewSlots[s] = initialPreviewMaterial;
                }

                ghostRenderer.sharedMaterials = previewSlots;
                createdRenderers.Add(ghostRenderer);
            }

            // Never return an empty/invisible preview root with zero renderers.
            if (createdRenderers.Count == 0)
            {
                Destroy(previewRoot);
                previewRenderers = System.Array.Empty<MeshRenderer>();
                return null;
            }

            previewRenderers = createdRenderers.ToArray();
            return previewRoot;
        }

        /// <summary>
        /// Updates every material slot across <paramref name="previewRenderers"/> to reference
        /// <paramref name="previewMaterial"/> via <see cref="Renderer.sharedMaterials"/> without
        /// instantiating runtime material copies.
        /// </summary>
        public static void ApplyPreviewMaterial(MeshRenderer[] previewRenderers, Material previewMaterial)
        {
            if (previewRenderers == null || previewMaterial == null)
            {
                return;
            }

            for (int i = 0; i < previewRenderers.Length; i++)
            {
                MeshRenderer ghostRenderer = previewRenderers[i];
                if (ghostRenderer == null)
                {
                    continue;
                }

                Material[] slots = ghostRenderer.sharedMaterials;
                int slotCount = slots != null && slots.Length > 0 ? slots.Length : 1;
                Material[] updatedSlots = new Material[slotCount];
                for (int s = 0; s < slotCount; s++)
                {
                    updatedSlots[s] = previewMaterial;
                }

                ghostRenderer.sharedMaterials = updatedSlots;
            }
        }

        /// <summary>
        /// Applies a non-destructive color tint highlight across every material slot of every cached
        /// renderer using <see cref="MaterialPropertyBlock"/>.
        /// Preserves pre-existing per-renderer and per-material overrides according to Unity 6000.6
        /// <see cref="Renderer.SetPropertyBlock(MaterialPropertyBlock, int)"/> precedence.
        /// </summary>
        public void ApplyHighlight(Color tintColor, float tintStrength)
        {
            if (rendererEntries.Length == 0)
            {
                return;
            }

            float clampedStrength = Mathf.Clamp01(tintStrength);

            // Snapshot pre-existing property blocks only when entering a highlighted state from
            // the unhighlighted state. Switching Hover -> Selected reuses the saved original baseline
            // colors without compounding tint drift.
            if (!isHighlighted)
            {
                CapturePreHighlightState();
                isHighlighted = true;
            }

            for (int r = 0; r < rendererEntries.Length; r++)
            {
                RendererHighlightEntry entry = rendererEntries[r];
                if (entry.Renderer == null)
                {
                    continue;
                }

                int slotCount = entry.SlotCount;
                for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
                {
                    int colorPropId = entry.ColorPropertyIds[slotIndex];
                    if (colorPropId == 0)
                    {
                        continue;
                    }

                    MaterialPropertyBlock workingBlock = entry.WorkingBlock;
                    if (entry.HadSavedSlotBlock[slotIndex])
                    {
                        CopyPropertyBlock(entry.Renderer, workingBlock, slotIndex, useSlotBlock: true);
                    }
                    else if (entry.HadSavedRendererBlock)
                    {
                        CopyPropertyBlock(entry.Renderer, workingBlock, slotIndex: -1, useSlotBlock: false);
                    }
                    else
                    {
                        workingBlock.Clear();
                    }

                    Color baseline = entry.BaselineColors[slotIndex];
                    Color blended = Color.Lerp(baseline, tintColor, clampedStrength);
                    blended.a = baseline.a;

                    workingBlock.SetColor(colorPropId, blended);
                    entry.Renderer.SetPropertyBlock(workingBlock, slotIndex);
                }
            }
        }

        /// <summary>
        /// Clears any highlight override applied by this component and restores every material slot
        /// to its exact pre-highlight <see cref="MaterialPropertyBlock"/> state.
        /// </summary>
        public void ClearHighlight()
        {
            if (!isHighlighted)
            {
                return;
            }

            for (int r = 0; r < rendererEntries.Length; r++)
            {
                RendererHighlightEntry entry = rendererEntries[r];
                if (entry.Renderer == null)
                {
                    continue;
                }

                for (int slotIndex = 0; slotIndex < entry.SlotCount; slotIndex++)
                {
                    if (entry.HadSavedSlotBlock[slotIndex])
                    {
                        entry.Renderer.SetPropertyBlock(entry.SavedSlotBlocks[slotIndex], slotIndex);
                    }
                    else
                    {
                        entry.Renderer.SetPropertyBlock(null, slotIndex);
                    }
                }
            }

            isHighlighted = false;
        }

        /// <summary>
        /// Collects all active colliders, precomputes root-relative <see cref="BoxCollider"/> poses
        /// (supporting nested and rotated OBB children), and derives the exact bottom-support
        /// footprint (bottom Y, local XZ center, and un-inset local XZ half-extents).
        /// </summary>
        private void CacheCollidersAndPlacementGeometry()
        {
            cachedColliders = GetComponentsInChildren<Collider>(includeInactive: false);

            BoxCollider[] boxColliders = GetComponentsInChildren<BoxCollider>(includeInactive: false);
            if (boxColliders.Length == 0)
            {
                localBoxColliders = System.Array.Empty<LocalBoxColliderInfo>();
                localBottomY = 0f;
                localSupportCenterXZ = Vector2.zero;
                localSupportHalfExtentsXZ = Vector2.zero;
                return;
            }

            Matrix4x4 rootWorldToLocal = transform.worldToLocalMatrix;
            Quaternion inverseRootRotation = Quaternion.Inverse(transform.rotation);

            List<LocalBoxColliderInfo> boxInfos = new List<LocalBoxColliderInfo>(boxColliders.Length);
            float overallMinY = float.PositiveInfinity;

            for (int i = 0; i < boxColliders.Length; i++)
            {
                BoxCollider box = boxColliders[i];
                if (box == null || !box.enabled)
                {
                    continue;
                }

                // Transform BoxCollider center from its own local space -> world -> root local space.
                Vector3 worldCenter = box.transform.TransformPoint(box.center);
                Vector3 relativeCenter = rootWorldToLocal.MultiplyPoint3x4(worldCenter);
                Quaternion relativeRotation = inverseRootRotation * box.transform.rotation;

                Vector3 lossy = box.transform.lossyScale;
                Vector3 scaledSize = new Vector3(
                    box.size.x * Mathf.Abs(lossy.x),
                    box.size.y * Mathf.Abs(lossy.y),
                    box.size.z * Mathf.Abs(lossy.z));

                LocalBoxColliderInfo info = new LocalBoxColliderInfo(relativeCenter, relativeRotation, scaledSize);
                boxInfos.Add(info);

                float boxMinY = PlacementValidator.ComputeWorldBoxMinY(
                    relativeCenter,
                    relativeRotation,
                    scaledSize * 0.5f);

                if (boxMinY < overallMinY)
                {
                    overallMinY = boxMinY;
                }
            }

            localBoxColliders = boxInfos.ToArray();
            if (localBoxColliders.Length == 0)
            {
                localBottomY = 0f;
                localSupportCenterXZ = Vector2.zero;
                localSupportHalfExtentsXZ = Vector2.zero;
                return;
            }

            localBottomY = overallMinY;

            // Union the exact horizontal XZ extents of all BoxColliders resting within 2 cm of
            // localBottomY (for example, Col_Base on LampArchitect or the root BoxCollider on Mug).
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minZ = float.PositiveInfinity;
            float maxZ = float.NegativeInfinity;

            for (int i = 0; i < localBoxColliders.Length; i++)
            {
                LocalBoxColliderInfo info = localBoxColliders[i];
                Vector3 half = info.Size * 0.5f;
                float boxMinY = PlacementValidator.ComputeWorldBoxMinY(
                    info.RelativeCenter,
                    info.RelativeRotation,
                    half);

                if (boxMinY > overallMinY + BaseSupportVerticalBandMeters)
                {
                    continue;
                }

                // Project this collider's 3 local axes onto root local X and Z to get exact extents
                // even if a bottom collider itself carries local rotation.
                Vector3 ax = info.RelativeRotation * Vector3.right;
                Vector3 ay = info.RelativeRotation * Vector3.up;
                Vector3 az = info.RelativeRotation * Vector3.forward;

                float halfSpanX = (Mathf.Abs(ax.x) * half.x) + (Mathf.Abs(ay.x) * half.y) + (Mathf.Abs(az.x) * half.z);
                float halfSpanZ = (Mathf.Abs(ax.z) * half.x) + (Mathf.Abs(ay.z) * half.y) + (Mathf.Abs(az.z) * half.z);

                minX = Mathf.Min(minX, info.RelativeCenter.x - halfSpanX);
                maxX = Mathf.Max(maxX, info.RelativeCenter.x + halfSpanX);
                minZ = Mathf.Min(minZ, info.RelativeCenter.z - halfSpanZ);
                maxZ = Mathf.Max(maxZ, info.RelativeCenter.z + halfSpanZ);
            }

            localSupportCenterXZ = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
            localSupportHalfExtentsXZ = new Vector2((maxX - minX) * 0.5f, (maxZ - minZ) * 0.5f);
        }

        /// <summary>
        /// Collects all active <see cref="Renderer"/> components under this root and allocates
        /// reusable <see cref="MaterialPropertyBlock"/> storage once per material slot.
        /// Uses <see cref="Renderer.sharedMaterials"/> exclusively to avoid instantiating duplicate materials.
        /// </summary>
        private void CacheRenderers()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(includeInactive: false);
            if (renderers.Length == 0)
            {
                rendererEntries = System.Array.Empty<RendererHighlightEntry>();
                return;
            }

            List<RendererHighlightEntry> validEntries = new List<RendererHighlightEntry>(renderers.Length);

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer currentRenderer = renderers[i];
                if (currentRenderer == null)
                {
                    continue;
                }

                Material[] sharedMats = currentRenderer.sharedMaterials;
                if (sharedMats == null || sharedMats.Length == 0)
                {
                    continue;
                }

                validEntries.Add(new RendererHighlightEntry(currentRenderer, sharedMats));
            }

            rendererEntries = validEntries.ToArray();
        }

        /// <summary>
        /// Captures the pre-highlight per-renderer block, per-material blocks, and effective
        /// baseline color for every material slot across all cached renderers.
        /// </summary>
        private void CapturePreHighlightState()
        {
            for (int r = 0; r < rendererEntries.Length; r++)
            {
                RendererHighlightEntry entry = rendererEntries[r];
                if (entry.Renderer == null)
                {
                    continue;
                }

                entry.Renderer.GetPropertyBlock(entry.SavedRendererBlock);
                entry.HadSavedRendererBlock = !entry.SavedRendererBlock.isEmpty;

                Material[] sharedMats = entry.Renderer.sharedMaterials;
                int slotCount = Mathf.Min(entry.SlotCount, sharedMats.Length);

                for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
                {
                    MaterialPropertyBlock slotBlock = entry.SavedSlotBlocks[slotIndex];
                    entry.Renderer.GetPropertyBlock(slotBlock, slotIndex);
                    bool hasSlotBlock = !slotBlock.isEmpty;
                    entry.HadSavedSlotBlock[slotIndex] = hasSlotBlock;

                    Material sharedMat = sharedMats[slotIndex];
                    ResolveBaselineColor(
                        sharedMat,
                        slotBlock,
                        hasSlotBlock,
                        entry.SavedRendererBlock,
                        entry.HadSavedRendererBlock,
                        out int colorPropId,
                        out Color baselineColor);

                    entry.ColorPropertyIds[slotIndex] = colorPropId;
                    entry.BaselineColors[slotIndex] = baselineColor;
                }
            }
        }

        /// <summary>
        /// Resolves which shader color property (<c>_BaseColor</c> for URP Lit or <c>_Color</c> fallback)
        /// and baseline color currently govern a material slot, respecting Unity's exact
        /// <see cref="Renderer.SetPropertyBlock(MaterialPropertyBlock, int)"/> precedence rule:
        /// when a per-material block exists on a slot, any per-renderer block is ignored completely,
        /// so a missing color property falls back directly to the shared material asset rather than
        /// reading the per-renderer block.
        /// </summary>
        private static void ResolveBaselineColor(
            Material sharedMaterial,
            MaterialPropertyBlock slotBlock,
            bool hasSlotBlock,
            MaterialPropertyBlock rendererBlock,
            bool hasRendererBlock,
            out int colorPropertyId,
            out Color baselineColor)
        {
            colorPropertyId = 0;
            baselineColor = Color.white;

            if (sharedMaterial == null)
            {
                return;
            }

            if (sharedMaterial.HasProperty(BaseColorPropertyId))
            {
                colorPropertyId = BaseColorPropertyId;
            }
            else if (sharedMaterial.HasProperty(LegacyColorPropertyId))
            {
                colorPropertyId = LegacyColorPropertyId;
            }
            else
            {
                return;
            }

            if (hasSlotBlock)
            {
                // Per Unity's per-material property-block precedence rule, when a per-material
                // block exists on this slot, Unity ignores the per-renderer block completely.
                // If the slot block does not specify the color property, fall back directly to
                // the shared material's color instead of reading rendererBlock.
                baselineColor = slotBlock.HasColor(colorPropertyId)
                    ? slotBlock.GetColor(colorPropertyId)
                    : sharedMaterial.GetColor(colorPropertyId);
            }
            else if (hasRendererBlock && rendererBlock.HasColor(colorPropertyId))
            {
                baselineColor = rendererBlock.GetColor(colorPropertyId);
            }
            else
            {
                baselineColor = sharedMaterial.GetColor(colorPropertyId);
            }
        }

        /// <summary>
        /// Reads the renderer's current per-material or per-renderer block into <paramref name="destination"/>
        /// without affecting saved snapshots.
        /// </summary>
        private static void CopyPropertyBlock(
            Renderer renderer,
            MaterialPropertyBlock destination,
            int slotIndex,
            bool useSlotBlock)
        {
            if (useSlotBlock)
            {
                renderer.GetPropertyBlock(destination, slotIndex);
            }
            else
            {
                renderer.GetPropertyBlock(destination);
            }
        }

        /// <summary>
        /// Internal per-renderer cache storing reusable <see cref="MaterialPropertyBlock"/> instances
        /// and pre-highlight snapshots for every sub-material slot.
        /// </summary>
        private sealed class RendererHighlightEntry
        {
            public readonly Renderer Renderer;
            public readonly int SlotCount;
            public readonly MaterialPropertyBlock SavedRendererBlock;
            public bool HadSavedRendererBlock;
            public readonly MaterialPropertyBlock[] SavedSlotBlocks;
            public readonly bool[] HadSavedSlotBlock;
            public readonly int[] ColorPropertyIds;
            public readonly Color[] BaselineColors;
            public readonly MaterialPropertyBlock WorkingBlock;

            public RendererHighlightEntry(Renderer renderer, Material[] sharedMaterials)
            {
                Renderer = renderer;
                SlotCount = sharedMaterials.Length;
                SavedRendererBlock = new MaterialPropertyBlock();
                SavedSlotBlocks = new MaterialPropertyBlock[SlotCount];
                HadSavedSlotBlock = new bool[SlotCount];
                ColorPropertyIds = new int[SlotCount];
                BaselineColors = new Color[SlotCount];
                WorkingBlock = new MaterialPropertyBlock();

                for (int i = 0; i < SlotCount; i++)
                {
                    SavedSlotBlocks[i] = new MaterialPropertyBlock();
                }
            }
        }
    }
}
