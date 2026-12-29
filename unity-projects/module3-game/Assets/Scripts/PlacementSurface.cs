using System.Collections.Generic;
using UnityEngine;

namespace Prethesis.Module3
{
    /// <summary>
    /// Marks a horizontal <see cref="BoxCollider"/> surface as an approved support region for
    /// raycast-based object placement in Module 3 (Web Games).
    ///
    /// Architectural Scope (Phase 5 - Task 5.6 - Stage C.1):
    /// - Attached directly to approved support colliders:
    ///   - <c>DeskBig.prefab/Colliders/Col_Tabletop</c> (<see cref="isOverlaySurface"/> = <c>false</c>, primary tabletop).
    ///   - <c>DeskMat.prefab</c> root (<see cref="isOverlaySurface"/> = <c>true</c>, thin overlay atop the tabletop).
    /// - Avoids introducing custom Unity physics layers or editing <c>TagManager.asset</c>: placement
    ///   surfaces are identified through strong component typing rather than fragile layer indices or string tags.
    /// - Exposes exact local-space tabletop containment checks and world-space 2D oriented rectangle
    ///   geometry so <see cref="PlacementValidator"/> can perform exact boundary validation and
    ///   2D Separating Axis Theorem (SAT) intersection tests without hardcoding scene coordinates.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class PlacementSurface : MonoBehaviour
    {
        // Active runtime registry of enabled PlacementSurface components.
        // Keeping a lightweight static list avoids per-frame FindObjectsByType() scene scans
        // when resolving primary tabletops or testing overlay intersections (such as DeskMat).
        private static readonly List<PlacementSurface> ActiveSurfaceRegistry = new List<PlacementSurface>(4);

        [Header("Surface Identity")]
        [Tooltip("Human-readable label describing this support surface (e.g., 'Desk Tabletop' or 'Desk Mat').")]
        [SerializeField] private string surfaceName = "Desk Surface";

        [Tooltip("When true, objects may be placed onto this surface if geometric and overlap checks pass.")]
        [SerializeField] private bool allowPlacement = true;

        [Tooltip("Mark true for thin secondary overlays resting atop a primary tabletop (such as DeskMat). " +
                 "Objects intersecting an overlay elevate onto its top face while still validating containment against the primary tabletop.")]
        [SerializeField] private bool isOverlaySurface;

        // Cached BoxCollider on this GameObject (guaranteed by [RequireComponent(typeof(BoxCollider))]).
        private BoxCollider surfaceBoxCollider;

        /// <summary>
        /// Gets all currently enabled <see cref="PlacementSurface"/> instances in the loaded scene.
        /// </summary>
        public static IReadOnlyList<PlacementSurface> ActiveSurfaces => ActiveSurfaceRegistry;

        /// <summary>
        /// Gets the descriptive name of this placement surface.
        /// </summary>
        public string SurfaceName => string.IsNullOrWhiteSpace(surfaceName) ? gameObject.name : surfaceName.Trim();

        /// <summary>
        /// Gets whether this surface currently accepts object placement.
        /// </summary>
        public bool AllowPlacement => allowPlacement && isActiveAndEnabled && surfaceBoxCollider != null && surfaceBoxCollider.enabled;

        /// <summary>
        /// Gets whether this surface is a thin overlay (such as <c>DeskMat</c>) sitting atop a primary tabletop.
        /// </summary>
        public bool IsOverlaySurface => isOverlaySurface;

        /// <summary>
        /// Gets the cached <see cref="BoxCollider"/> defining this surface's exact physical volume.
        /// </summary>
        public BoxCollider SurfaceBoxCollider => surfaceBoxCollider;

        /// <summary>
        /// Unity lifecycle callback invoked once when the component is loaded.
        /// Caches the required <see cref="BoxCollider"/> component.
        /// </summary>
        private void Awake()
        {
            surfaceBoxCollider = GetComponent<BoxCollider>();
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component becomes active and enabled.
        /// Registers this surface in <see cref="ActiveSurfaceRegistry"/>.
        /// </summary>
        private void OnEnable()
        {
            if (surfaceBoxCollider == null)
            {
                surfaceBoxCollider = GetComponent<BoxCollider>();
            }

            if (!ActiveSurfaceRegistry.Contains(this))
            {
                ActiveSurfaceRegistry.Add(this);
            }
        }

        /// <summary>
        /// Unity lifecycle callback invoked when the component is disabled or destroyed.
        /// Unregisters this surface from <see cref="ActiveSurfaceRegistry"/>.
        /// </summary>
        private void OnDisable()
        {
            ActiveSurfaceRegistry.Remove(this);
        }

        /// <summary>
        /// Computes the exact world-space Y coordinate of this <see cref="BoxCollider"/>'s top horizontal face.
        ///
        /// Why compute from TransformPoint rather than Collider.bounds.max.y:
        /// Transforming the BoxCollider's local top-center point directly through
        /// <see cref="Transform.TransformPoint(Vector3)"/> evaluates exact geometric height cleanly
        /// from the collider's serialized <c>center</c> and <c>size</c>, even if physics transforms
        /// have not yet stepped on the initial frame.
        ///
        /// For Module 3:
        /// - <c>DeskBig/Colliders/Col_Tabletop</c> returns <c>0.7500 m</c>.
        /// - <c>DeskMat</c> returns <c>0.7530 m</c>.
        /// </summary>
        /// <returns>World-space Y elevation of the top surface in meters.</returns>
        public float GetTopSurfaceY()
        {
            if (surfaceBoxCollider == null)
            {
                return transform.position.y;
            }

            Vector3 localTopCenter = surfaceBoxCollider.center + new Vector3(0f, surfaceBoxCollider.size.y * 0.5f, 0f);
            return transform.TransformPoint(localTopCenter).y;
        }

        /// <summary>
        /// Tests whether a world-space point lies horizontally inside this surface's <see cref="BoxCollider"/>
        /// boundaries by transforming the point into the collider's exact local coordinate space.
        ///
        /// Why test in BoxCollider local space:
        /// Converting a world corner with <see cref="Transform.InverseTransformPoint(Vector3)"/>
        /// automatically accounts for the surface's world position, yaw rotation, and local
        /// <see cref="BoxCollider.center"/> offset, reducing containment to two exact scalar comparisons:
        ///     |x_local - center.x| &lt;= (size.x / 2) + toleranceLocalX
        ///     |z_local - center.z| &lt;= (size.z / 2) + toleranceLocalZ
        ///
        /// Inputs:
        /// - <paramref name="worldPoint"/>: World-space corner or point to test (Y is ignored).
        /// - <paramref name="worldBoundaryToleranceMeters"/>: Numerical boundary tolerance in world meters (e.g., 0.001 m).
        /// Outputs: <c>true</c> if the point lies inside the horizontal bounds within tolerance; otherwise <c>false</c>.
        /// </summary>
        public bool ContainsWorldPointXZ(Vector3 worldPoint, float worldBoundaryToleranceMeters)
        {
            if (surfaceBoxCollider == null)
            {
                return false;
            }

            Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
            Vector3 localOffset = localPoint - surfaceBoxCollider.center;

            float halfSizeX = surfaceBoxCollider.size.x * 0.5f;
            float halfSizeZ = surfaceBoxCollider.size.z * 0.5f;

            // Convert world-meter tolerance into local collider units so non-unit scales remain accurate.
            Vector3 lossy = transform.lossyScale;
            float scaleX = Mathf.Max(Mathf.Abs(lossy.x), 1e-5f);
            float scaleZ = Mathf.Max(Mathf.Abs(lossy.z), 1e-5f);
            float tolLocalX = Mathf.Max(0f, worldBoundaryToleranceMeters) / scaleX;
            float tolLocalZ = Mathf.Max(0f, worldBoundaryToleranceMeters) / scaleZ;

            return Mathf.Abs(localOffset.x) <= halfSizeX + tolLocalX &&
                   Mathf.Abs(localOffset.z) <= halfSizeZ + tolLocalZ;
        }

        /// <summary>
        /// Extracts this surface's exact horizontal 2D oriented rectangle (OBB on the XZ plane)
        /// for exact 2D Separating Axis Theorem (SAT) intersection tests against candidate object footprints.
        ///
        /// Outputs:
        /// - <paramref name="centerXZ"/>: World XZ center of the surface's BoxCollider.
        /// - <paramref name="axisX"/>: Normalized 2D local +X axis projected onto XZ.
        /// - <paramref name="axisZ"/>: Normalized 2D local +Z axis projected onto XZ.
        /// - <paramref name="halfExtentsXZ"/>: World-space horizontal half-width and half-depth in meters.
        /// </summary>
        public void GetWorldHorizontalRect(
            out Vector2 centerXZ,
            out Vector2 axisX,
            out Vector2 axisZ,
            out Vector2 halfExtentsXZ)
        {
            if (surfaceBoxCollider == null)
            {
                centerXZ = new Vector2(transform.position.x, transform.position.z);
                axisX = Vector2.right;
                axisZ = Vector2.up;
                halfExtentsXZ = Vector2.zero;
                return;
            }

            Vector3 worldCenter = transform.TransformPoint(surfaceBoxCollider.center);
            centerXZ = new Vector2(worldCenter.x, worldCenter.z);

            Vector3 right3 = transform.right;
            axisX = new Vector2(right3.x, right3.z);
            if (axisX.sqrMagnitude > 1e-8f)
            {
                axisX.Normalize();
            }
            else
            {
                axisX = Vector2.right;
            }

            Vector3 forward3 = transform.forward;
            axisZ = new Vector2(forward3.x, forward3.z);
            if (axisZ.sqrMagnitude > 1e-8f)
            {
                axisZ.Normalize();
            }
            else
            {
                axisZ = Vector2.up;
            }

            Vector3 lossy = transform.lossyScale;
            halfExtentsXZ = new Vector2(
                surfaceBoxCollider.size.x * 0.5f * Mathf.Abs(lossy.x),
                surfaceBoxCollider.size.z * 0.5f * Mathf.Abs(lossy.z));
        }
    }
}
