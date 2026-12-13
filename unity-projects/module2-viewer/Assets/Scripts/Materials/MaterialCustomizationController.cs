using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prethesis.Module2.Materials
{
    /// <summary>
    /// Serializable color preset definition displayed in the Inspector and UI.
    /// </summary>
    [Serializable]
    public struct ChassisColorPreset
    {
        [Tooltip("Human-readable label shown on the UI button and active-selection readout.")]
        public string DisplayName;

        [Tooltip("When true, restores each approved material's cached original _BaseColor instead of applying SwatchColor.")]
        public bool RestoreOriginalColor;

        [Tooltip("sRGB Base Color applied to approved runtime material clones (and used as UI swatch preview).")]
        public Color SwatchColor;
    }

    /// <summary>
    /// Manages basic PBR Base Color customization (FR-M2-04) for approved chassis materials
    /// under <see cref="productRoot"/> using explicit, managed runtime material clones.
    ///
    /// Lifecycle and Safety Guarantees:
    /// - Inspects active, enabled renderers once during Start() via Renderer.sharedMaterials
    ///   (never implicitly cloning materials via Renderer.material).
    /// - Matches approved materials by exact asset reference rather than material name.
    /// - Validates all target materials and shader property support (_BaseColor) before
    ///   allocating any clones or modifying any renderer slots (all-or-nothing initialization).
    /// - Creates one runtime clone per distinct approved material via new Material(original),
    ///   preserving custom shaders (such as Prethesis/URP Lit Double Sided), Metallic, Smoothness,
    ///   Base Map, culling, render queue, and alpha channel.
    /// - Reuses runtime clones across color selections, restores original shared material
    ///   references, and destroys owned clones on OnDestroy().
    /// </summary>
    [DisallowMultipleComponent]
    public class MaterialCustomizationController : MonoBehaviour
    {
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");

        private sealed class ManagedMaterialEntry
        {
            public Material OriginalMaterial;
            public Material RuntimeClone;
            public Color OriginalBaseColor;
        }

        private readonly struct RendererSlotBinding
        {
            public readonly Renderer Renderer;
            public readonly int SlotIndex;
            public readonly ManagedMaterialEntry Entry;

            public RendererSlotBinding(Renderer renderer, int slotIndex, ManagedMaterialEntry entry)
            {
                Renderer = renderer;
                SlotIndex = slotIndex;
                Entry = entry;
            }
        }

        [Header("Product Target")]
        [Tooltip("Root Transform of the inspected PC case (assign ProductRoot).")]
        [SerializeField] private Transform productRoot;

        [Tooltip("Explicit list of approved original material assets to customize (assign M_ChassisShell).")]
        [SerializeField] private Material[] targetMaterials;

        [Header("Color Presets (FR-M2-04)")]
        [Tooltip("Selectable chassis color presets. Index 0 restores the exact original material color.")]
        [SerializeField] private ChassisColorPreset[] colorPresets =
        {
            new ChassisColorPreset
            {
                DisplayName = "Original White",
                RestoreOriginalColor = true,
                SwatchColor = new Color(0.84f, 0.84f, 0.85f, 1f)
            },
            new ChassisColorPreset
            {
                DisplayName = "Graphite Black",
                RestoreOriginalColor = false,
                SwatchColor = new Color32(0x30, 0x34, 0x3B, 0xFF) // #30343B
            },
            new ChassisColorPreset
            {
                DisplayName = "Titanium Gray",
                RestoreOriginalColor = false,
                SwatchColor = new Color32(0x7B, 0x87, 0x94, 0xFF) // #7B8794
            },
            new ChassisColorPreset
            {
                DisplayName = "Midnight Blue",
                RestoreOriginalColor = false,
                SwatchColor = new Color32(0x34, 0x5D, 0x8A, 0xFF) // #345D8A
            },
            new ChassisColorPreset
            {
                DisplayName = "Crimson Red",
                RestoreOriginalColor = false,
                SwatchColor = new Color32(0x8F, 0x34, 0x3F, 0xFF) // #8F343F
            }
        };

        private readonly List<ManagedMaterialEntry> managedEntries = new List<ManagedMaterialEntry>();
        private readonly List<RendererSlotBinding> slotBindings = new List<RendererSlotBinding>();

        private bool isInitialized;
        private int activePresetIndex = -1;
        private bool hasLoggedInitError;

        /// <summary>
        /// Invoked whenever the active chassis color preset changes. Passes the new preset index.
        /// </summary>
        public event Action<int> OnPresetChanged;

        /// <summary>
        /// Invoked whenever initialization finishes (success or failure) or cleanup runs,
        /// allowing UI controllers to update button interactability regardless of Start() order.
        /// </summary>
        public event Action<bool> OnInitializationStateChanged;

        /// <summary>True when initialization succeeded and runtime clones are active.</summary>
        public bool IsInitialized => isInitialized;

        /// <summary>Currently active preset index, or -1 if uninitialized.</summary>
        public int ActivePresetIndex => activePresetIndex;

        /// <summary>Number of configured color presets.</summary>
        public int PresetCount => colorPresets != null ? colorPresets.Length : 0;

        /// <summary>Number of verified renderer material slots bound to managed runtime clones.</summary>
        public int BoundSlotCount => slotBindings.Count;

        /// <summary>
        /// Retrieves a configured preset by index for UI initialization.
        /// </summary>
        public bool TryGetPreset(int index, out ChassisColorPreset preset)
        {
            if (colorPresets != null && index >= 0 && index < colorPresets.Length)
            {
                preset = colorPresets[index];
                return true;
            }

            preset = default;
            return false;
        }

        /// <summary>
        /// Unity lifecycle entry point. Validates configuration and initializes managed runtime
        /// material clones once before the first rendered frame, preserving the initial appearance.
        /// </summary>
        private void Start()
        {
            Initialize();
        }

        /// <summary>
        /// Unity lifecycle cleanup. Restores all original shared material references and destroys
        /// owned runtime material clones so no GPU/material memory leaks occur on scene unload.
        /// </summary>
        private void OnDestroy()
        {
            RestoreOriginalMaterialsAndCleanup();
        }

        /// <summary>
        /// Applies the color preset at <paramref name="presetIndex"/> to all managed runtime
        /// material clones without allocating new Material instances.
        /// </summary>
        /// <param name="presetIndex">Zero-based index into <see cref="colorPresets"/>.</param>
        public void ApplyPreset(int presetIndex)
        {
            if (!isInitialized)
            {
                return;
            }

            if (colorPresets == null || presetIndex < 0 || presetIndex >= colorPresets.Length)
            {
                Debug.LogWarning(
                    $"[MaterialCustomizationController] Preset index {presetIndex} is out of range.",
                    this);
                return;
            }

            ChassisColorPreset preset = colorPresets[presetIndex];

            for (int i = 0; i < managedEntries.Count; i++)
            {
                ManagedMaterialEntry entry = managedEntries[i];
                if (entry.RuntimeClone == null)
                {
                    continue;
                }

                // In Unity's Linear color space, Material.SetColor("_BaseColor", srgbColor) expects
                // an sRGB Color for non-HDR [MainColor] properties and automatically converts it
                // to linear space for the GPU constant buffer. Do NOT apply .linear manually,
                // which would double-darken the color.
                Color targetColor = preset.RestoreOriginalColor
                    ? entry.OriginalBaseColor
                    : new Color(
                        preset.SwatchColor.r,
                        preset.SwatchColor.g,
                        preset.SwatchColor.b,
                        entry.OriginalBaseColor.a);

                entry.RuntimeClone.SetColor(BaseColorPropertyId, targetColor);
            }

            activePresetIndex = presetIndex;
            OnPresetChanged?.Invoke(activePresetIndex);
        }

        /// <summary>
        /// Restores the original chassis colors by selecting the first preset marked
        /// <see cref="ChassisColorPreset.RestoreOriginalColor"/> (or directly restoring cached colors).
        /// </summary>
        public void RestoreOriginalColors()
        {
            if (!isInitialized)
            {
                return;
            }

            if (colorPresets != null)
            {
                for (int i = 0; i < colorPresets.Length; i++)
                {
                    if (colorPresets[i].RestoreOriginalColor)
                    {
                        ApplyPreset(i);
                        return;
                    }
                }
            }

            for (int i = 0; i < managedEntries.Count; i++)
            {
                ManagedMaterialEntry entry = managedEntries[i];
                if (entry.RuntimeClone != null)
                {
                    entry.RuntimeClone.SetColor(BaseColorPropertyId, entry.OriginalBaseColor);
                }
            }
        }

        /// <summary>
        /// Performs all-or-nothing validation of <see cref="productRoot"/>, <see cref="targetMaterials"/>,
        /// shader <c>_BaseColor</c> support, and matching active renderer slots before creating
        /// managed runtime clones and assigning them to approved slots.
        /// </summary>
        private void Initialize()
        {
            if (isInitialized)
            {
                return;
            }

            if (productRoot == null)
            {
                LogInitErrorOnce(
                    "[MaterialCustomizationController] Missing 'Product Root' reference. " +
                    "Assign ProductRoot in the Inspector to enable chassis color customization.");
                return;
            }

            if (targetMaterials == null || targetMaterials.Length == 0)
            {
                LogInitErrorOnce(
                    "[MaterialCustomizationController] 'Target Materials' list is empty. " +
                    "Assign at least one approved material asset (e.g., M_ChassisShell).");
                return;
            }

            if (colorPresets == null || colorPresets.Length == 0)
            {
                LogInitErrorOnce(
                    "[MaterialCustomizationController] 'Color Presets' list is empty. " +
                    "Configure at least one color preset in the Inspector.");
                return;
            }

            // Phase 1: Validate every distinct approved material before touching any renderer.
            var distinctApprovedMaterials = new List<Material>();
            for (int i = 0; i < targetMaterials.Length; i++)
            {
                Material mat = targetMaterials[i];
                if (mat == null)
                {
                    LogInitErrorOnce(
                        $"[MaterialCustomizationController] Target Materials element [{i}] is null. " +
                        "Fix the Inspector reference; no materials were modified.");
                    return;
                }

                if (!mat.HasProperty(BaseColorPropertyId))
                {
                    LogInitErrorOnce(
                        $"[MaterialCustomizationController] Approved material '{mat.name}' (shader '{mat.shader?.name}') " +
                        "does not expose the '_BaseColor' property. Initialization aborted without modifying the product.");
                    return;
                }

                if (!distinctApprovedMaterials.Contains(mat))
                {
                    distinctApprovedMaterials.Add(mat);
                }
            }

            // Phase 2: Scan active, enabled renderers under productRoot via sharedMaterials
            // and collect exact (Renderer, slotIndex, originalMaterial) matches by reference.
            Renderer[] renderers = productRoot.GetComponentsInChildren<Renderer>(includeInactive: false);
            var candidateMatches = new List<(Renderer renderer, int slotIndex, Material originalMaterial)>();
            var matchedDistinctMaterials = new HashSet<Material>();

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Material[] sharedMats = r.sharedMaterials;
                if (sharedMats == null || sharedMats.Length == 0)
                {
                    continue;
                }

                bool rendererMatched = false;
                for (int slot = 0; slot < sharedMats.Length; slot++)
                {
                    Material slotMat = sharedMats[slot];
                    if (slotMat != null && distinctApprovedMaterials.Contains(slotMat))
                    {
                        candidateMatches.Add((r, slot, slotMat));
                        matchedDistinctMaterials.Add(slotMat);
                        rendererMatched = true;
                    }
                }

                if (rendererMatched && r.HasPropertyBlock())
                {
                    Debug.LogWarning(
                        $"[MaterialCustomizationController] Renderer '{r.name}' has an existing MaterialPropertyBlock " +
                        "that could override '_BaseColor'. Existing property block was preserved untouched.",
                        r);
                }
            }

            if (candidateMatches.Count == 0)
            {
                LogInitErrorOnce(
                    "[MaterialCustomizationController] No active enabled renderer slots under ProductRoot " +
                    "matched the approved Target Materials by reference. No materials were modified.");
                return;
            }

            // Require EVERY distinct configured target material to have at least one matching
            // active renderer slot so partial or misconfigured material sets fail cleanly.
            if (matchedDistinctMaterials.Count < distinctApprovedMaterials.Count)
            {
                var unmatchedNames = new List<string>();
                for (int i = 0; i < distinctApprovedMaterials.Count; i++)
                {
                    Material expected = distinctApprovedMaterials[i];
                    if (!matchedDistinctMaterials.Contains(expected))
                    {
                        unmatchedNames.Add(expected.name);
                    }
                }

                LogInitErrorOnce(
                    "[MaterialCustomizationController] One or more configured Target Materials had no matching " +
                    $"active renderer slots under ProductRoot ({string.Join(", ", unmatchedNames)}). " +
                    "Initialization aborted without partial customization.");
                return;
            }

            // Phase 3: Create one managed runtime clone per matched distinct material via new Material(original).
            // This preserves the custom Prethesis/URP Lit Double Sided shader, Metallic, Smoothness,
            // culling, keywords, render queue, and alpha without modifying the persistent .mat asset.
            var materialToEntry = new Dictionary<Material, ManagedMaterialEntry>(matchedDistinctMaterials.Count);
            foreach (Material originalMat in matchedDistinctMaterials)
            {
                Material clone = new Material(originalMat)
                {
                    name = $"{originalMat.name} (Runtime Clone)"
                };

                var entry = new ManagedMaterialEntry
                {
                    OriginalMaterial = originalMat,
                    RuntimeClone = clone,
                    OriginalBaseColor = originalMat.GetColor(BaseColorPropertyId)
                };

                managedEntries.Add(entry);
                materialToEntry[originalMat] = entry;
            }

            // Phase 4: Assign runtime clones ONLY to approved slots, preserving all non-target slots.
            var rendererToUpdatedMaterials = new Dictionary<Renderer, Material[]>();
            for (int i = 0; i < candidateMatches.Count; i++)
            {
                var match = candidateMatches[i];
                ManagedMaterialEntry entry = materialToEntry[match.originalMaterial];

                if (!rendererToUpdatedMaterials.TryGetValue(match.renderer, out Material[] matsCopy))
                {
                    matsCopy = match.renderer.sharedMaterials;
                    rendererToUpdatedMaterials[match.renderer] = matsCopy;
                }

                matsCopy[match.slotIndex] = entry.RuntimeClone;
                slotBindings.Add(new RendererSlotBinding(match.renderer, match.slotIndex, entry));
            }

            foreach (KeyValuePair<Renderer, Material[]> kvp in rendererToUpdatedMaterials)
            {
                kvp.Key.sharedMaterials = kvp.Value;
            }

            isInitialized = true;

            // Synchronize activePresetIndex with the original-color preset (default index 0)
            // so initial appearance remains identical to the accepted Task 4.2 PC case.
            int initialPresetIndex = 0;
            for (int i = 0; i < colorPresets.Length; i++)
            {
                if (colorPresets[i].RestoreOriginalColor)
                {
                    initialPresetIndex = i;
                    break;
                }
            }

            activePresetIndex = initialPresetIndex;
            OnInitializationStateChanged?.Invoke(true);
            OnPresetChanged?.Invoke(activePresetIndex);
        }

        /// <summary>
        /// Restores original shared material assets on all bound renderer slots and destroys
        /// all owned runtime material clones cleanly.
        /// </summary>
        private void RestoreOriginalMaterialsAndCleanup()
        {
            if (slotBindings.Count > 0)
            {
                var rendererToRestoredMaterials = new Dictionary<Renderer, Material[]>();

                for (int i = 0; i < slotBindings.Count; i++)
                {
                    RendererSlotBinding binding = slotBindings[i];
                    if (binding.Renderer == null || binding.Entry == null || binding.Entry.OriginalMaterial == null)
                    {
                        continue;
                    }

                    if (!rendererToRestoredMaterials.TryGetValue(binding.Renderer, out Material[] matsCopy))
                    {
                        matsCopy = binding.Renderer.sharedMaterials;
                        rendererToRestoredMaterials[binding.Renderer] = matsCopy;
                    }

                    if (binding.SlotIndex >= 0 && binding.SlotIndex < matsCopy.Length)
                    {
                        matsCopy[binding.SlotIndex] = binding.Entry.OriginalMaterial;
                    }
                }

                foreach (KeyValuePair<Renderer, Material[]> kvp in rendererToRestoredMaterials)
                {
                    if (kvp.Key != null)
                    {
                        kvp.Key.sharedMaterials = kvp.Value;
                    }
                }

                slotBindings.Clear();
            }

            for (int i = 0; i < managedEntries.Count; i++)
            {
                Material clone = managedEntries[i].RuntimeClone;
                if (clone != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(clone);
                    }
                    else
                    {
                        DestroyImmediate(clone);
                    }
                }
            }

            managedEntries.Clear();
            isInitialized = false;
            activePresetIndex = -1;
            OnInitializationStateChanged?.Invoke(false);
        }

        private void LogInitErrorOnce(string message)
        {
            if (!hasLoggedInitError)
            {
                Debug.LogError(message, this);
                hasLoggedInitError = true;
            }

            OnInitializationStateChanged?.Invoke(false);
        }
    }
}
