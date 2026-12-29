using System.Collections.Generic;
using UnityEngine;

namespace Prethesis.Module3
{
    /// <summary>
    /// Immutable evaluation result returned by <see cref="PlacementValidator"/> for a single
    /// frame's placement query.
    /// </summary>
    public readonly struct PlacementEvaluation
    {
        /// <summary>True only when every placement constraint (surface, boundary, support, and OBB overlap) passed.</summary>
        public readonly bool IsValid;

        /// <summary>True when the aim ray hit a physical surface within range and a preview pose can be displayed.</summary>
        public readonly bool HasPreviewPose;

        /// <summary>Computed candidate world position for the InteractableObject root.</summary>
        public readonly Vector3 CandidatePosition;

        /// <summary>Computed candidate world yaw rotation for the InteractableObject root.</summary>
        public readonly Quaternion CandidateRotation;

        /// <summary>Short user-facing reason explaining why placement is invalid (empty when valid).</summary>
        public readonly string StatusReason;

        public PlacementEvaluation(
            bool isValid,
            bool hasPreviewPose,
            Vector3 candidatePosition,
            Quaternion candidateRotation,
            string statusReason)
        {
            IsValid = isValid;
            HasPreviewPose = hasPreviewPose;
            CandidatePosition = candidatePosition;
            CandidateRotation = candidateRotation;
            StatusReason = statusReason ?? string.Empty;
        }
    }

    /// <summary>
    /// Focused geometric and PhysX placement-validation engine for Module 3 (Web Games).
    /// Owned directly by <see cref="PlayerInteraction"/> as a plain C# helper (requiring zero extra
    /// MonoBehaviour Inspector wiring) while cleanly separating spatial math from input/state logic.
    ///
    /// Implements all five approved Stage C placement refinements documented in
    /// <c>docs/research/module3/task5.6-raycast-object-interaction.md</c> (Section 5.3):
    /// 1. Exact rotated base-footprint containment against the primary tabletop's local BoxCollider bounds
    ///    using a 0.001 m numerical tolerance, combined with downward support verification.
    /// 2. Exact 2D Separating Axis Theorem (SAT) intersection between the candidate base rectangle and
    ///    thin horizontal overlays (such as <c>DeskMat</c>), elevating intersecting candidates cleanly to
    ///    the mat's top surface (0.753 m) even when discrete corner/center probes miss the mat.
    /// 3. Explicit <see cref="Physics.RaycastNonAlloc"/> and <see cref="Physics.OverlapBoxNonAlloc"/>
    ///    buffer-saturation handling: expands reusable buffers up to a safe cap and fails closed if
    ///    results remain potentially truncated.
    /// 4. Conservative full, unshrunk OBB overlap testing for all non-support obstacles (other furniture,
    ///    walls, and the Player's <see cref="CharacterController"/>), reserving the 0.002 m vertical
    ///    contact tolerance exclusively for approved support-surface bottom contact.
    /// 5. Occlusion-safe nearest-hit raycasting ignoring only the held object's own colliders and the
    ///    player's own collider—never skipping walls or occluding furniture.
    ///
    /// Scope Assumption:
    /// Targets Module 3's established unit-scale (<c>1, 1, 1</c>), upright furniture transforms and
    /// horizontal placement surfaces (<c>DeskBig.Col_Tabletop</c> and <c>DeskMat</c>), not arbitrary
    /// non-uniformly scaled or sheared hierarchies.
    /// </summary>
    public sealed class PlacementValidator
    {
        // Reusable non-allocating query buffers.
        // Module3Scene currently has 32 total colliders (31 BoxColliders + 1 CharacterController),
        // so initial sizes avoid per-frame heap allocations during normal execution, while dynamic
        // growth up to SafeBufferCap guarantees completeness even in denser scenes.
        private const int InitialRaycastBufferSize = 16;
        private const int InitialOverlapBufferSize = 32;
        private const int SafeBufferCap = 128;

        // Approved Stage C geometric tolerances (Sections 4.2 & 5.3):
        // - MinSurfaceNormalDot (0.95 -> ~18.2 deg): accepts flat tabletops (dot = 1.0) and rejects
        //   vertical desk edges, legs, walls (dot = 0.0), and tabletop underside (dot = -1.0).
        // - TabletopBoundaryToleranceMeters (0.001 m = 1 mm): horizontal precision tolerance for exact
        //   un-inset rotated 4-corner containment in the primary tabletop's local BoxCollider space.
        // - MaxSupportHeightDeltaMeters (0.005 m = 5 mm): preserved from the accepted Stage A design.
        //   Governs both (a) maximum overlay thickness above the primary tabletop (DeskMat = 3 mm <= 5 mm,
        //   while rejecting taller surfaces such as Monitor StandBase = 24.8 mm) and (b) maximum allowed
        //   elevation spread across downward support probes (maxHitY - minHitY <= 5 mm and drop from
        //   effectiveSupportY <= 5 mm).
        // - SurfaceContactToleranceMeters (0.002 m = 2 mm): vertical-only contact/precision tolerance
        //   distinguishing flush bottom contact on an approved PlacementSurface (boxWorldMinY >= topY - 2 mm)
        //   from deeper penetration (rejecting a 3 mm DeskMat clip) and absorbing float32 raycast rounding
        //   on flush downward support probes.
        // - DownwardProbeEdgeEpsilonMeters (0.001 m = 1 mm): tiny inward bias used ONLY on secondary
        //   downward ray probes (after exact un-inset corner containment has already passed) to prevent
        //   exact floating-point grazing misses on the tabletop edge plane.
        private const float MinSurfaceNormalDot = 0.95f;
        private const float TabletopBoundaryToleranceMeters = 0.001f;
        private const float MaxSupportHeightDeltaMeters = 0.005f;
        private const float SurfaceContactToleranceMeters = 0.002f;
        private const float DownwardProbeStartOffsetMeters = 0.05f;
        private const float DownwardProbeLengthMeters = 0.10f;
        private const float DownwardProbeEdgeEpsilonMeters = 0.001f;

        // Conservative 2D SAT separation epsilon (0.01 mm): an axis classifies two rectangles as
        // separated ONLY when the projected gap strictly exceeds +SatSeparationEpsilon. Small genuine
        // intersections, exact touching, and sub-0.01 mm near-contact are conservatively treated as
        // intersecting so floating-point precision never silently ignores a real DeskMat overlap.
        private const float SatSeparationEpsilon = 1e-5f;

        private RaycastHit[] raycastBuffer = new RaycastHit[InitialRaycastBufferSize];
        private Collider[] overlapBuffer = new Collider[InitialOverlapBufferSize];

        // Reusable 4-corner scratch array to keep per-frame heap allocations at zero.
        private readonly Vector3[] worldBaseCorners = new Vector3[4];

        /// <summary>
        /// Evaluates a candidate placement pose for <paramref name="target"/> along <paramref name="aimRay"/>
        /// at yaw angle <paramref name="candidateYawDegrees"/>.
        ///
        /// Execution Pipeline:
        /// 1. Occlusion-safe nearest-hit raycast along <paramref name="aimRay"/> (ignoring only target &amp; player).
        /// 2. Compute rotation- and pivot-aware initial candidate pose from hit point &amp; local bottom extent.
        /// 3. Verify upward-facing approved <see cref="PlacementSurface"/> and resolve the primary tabletop.
        /// 4. Perform exact 2D SAT intersection against thin overlay surfaces (<c>DeskMat</c>) and elevate
        ///    candidate Y to the highest intersecting overlay surface to prevent mat penetration.
        /// 5. Validate exact un-inset containment of all 4 rotated base corners inside the primary tabletop.
        /// 6. Run downward support probes across center + 4 corners to verify unobstructed support below.
        /// 7. Test every <see cref="BoxCollider"/> owned by <paramref name="target"/> with full, unshrunk
        ///    OBB <see cref="Physics.OverlapBoxNonAlloc"/> queries, allowing only bottom-face flush contact
        ///    (within 2 mm) on approved support surfaces and rejecting all other obstacles.
        /// </summary>
        public PlacementEvaluation Evaluate(
            Ray aimRay,
            InteractableObject target,
            float candidateYawDegrees,
            float maxDistance,
            LayerMask solidLayerMask,
            Collider playerCollider)
        {
            if (target == null)
            {
                return new PlacementEvaluation(false, false, Vector3.zero, Quaternion.identity, "No object selected");
            }

            if (target.LocalBoxColliders.Count == 0)
            {
                return new PlacementEvaluation(false, false, target.transform.position, target.transform.rotation, "Missing object colliders");
            }

            int maskBits = solidLayerMask.value;

            // 1. Cast occlusion-safe nearest-hit ray from the camera near plane up to maxDistance.
            if (!TryFindNearestNonSelfHit(
                aimRay,
                maxDistance,
                maskBits,
                target,
                playerCollider,
                out bool hasHit,
                out RaycastHit primaryHit))
            {
                // Buffer saturated even at SafeBufferCap -> fail closed.
                return new PlacementEvaluation(false, false, Vector3.zero, Quaternion.identity, "Validation buffer saturated");
            }

            // Aiming into empty air or beyond 3.0 m reach -> hide preview and prevent confirmation.
            if (!hasHit)
            {
                return new PlacementEvaluation(false, false, Vector3.zero, Quaternion.identity, "Aim at desk surface");
            }

            // 2. Construct clean Y-axis yaw Quaternion (zero pitch/roll) and align the object's
            //    rotated base-support center XZ over primaryHit.point while resting its bottom on hit Y.
            Quaternion candidateRotation = Quaternion.Euler(0f, candidateYawDegrees, 0f);
            Vector2 baseCenterLocalXZ = target.LocalSupportCenterXZ;
            Vector3 rotatedBaseOffset = candidateRotation * new Vector3(baseCenterLocalXZ.x, 0f, baseCenterLocalXZ.y);

            Vector3 candidatePosition = new Vector3(
                primaryHit.point.x - rotatedBaseOffset.x,
                primaryHit.point.y - target.LocalBottomY,
                primaryHit.point.z - rotatedBaseOffset.z);

            // 3. Require an approved PlacementSurface with a sufficiently upward-facing surface normal.
            PlacementSurface hitSurface = primaryHit.collider.GetComponent<PlacementSurface>();
            if (hitSurface == null || !hitSurface.AllowPlacement)
            {
                return new PlacementEvaluation(
                    false,
                    true,
                    candidatePosition,
                    candidateRotation,
                    "Aim at desk surface");
            }

            if (Vector3.Dot(primaryHit.normal, Vector3.up) < MinSurfaceNormalDot)
            {
                return new PlacementEvaluation(
                    false,
                    true,
                    candidatePosition,
                    candidateRotation,
                    "Surface not horizontal");
            }

            // Resolve the primary tabletop surface (DeskBig.Col_Tabletop) even when aiming onto DeskMat.
            PlacementSurface primaryTabletop = ResolvePrimaryTabletop(hitSurface, primaryHit.point);
            if (primaryTabletop == null)
            {
                return new PlacementEvaluation(
                    false,
                    true,
                    candidatePosition,
                    candidateRotation,
                    "Unsupported surface");
            }

            // 4. Compute exact 2D horizontal oriented footprint of the candidate's base support
            //    and elevate candidate Y if ANY part of the base intersects an overlay surface (DeskMat).
            Vector2 candidateBaseCenterXZ = new Vector2(primaryHit.point.x, primaryHit.point.z);
            Vector3 candRight3 = candidateRotation * Vector3.right;
            Vector3 candForward3 = candidateRotation * Vector3.forward;
            Vector2 candAxisX = new Vector2(candRight3.x, candRight3.z).normalized;
            Vector2 candAxisZ = new Vector2(candForward3.x, candForward3.z).normalized;
            Vector2 baseHalfExtentsXZ = target.LocalSupportHalfExtentsXZ;

            float tabletopTopY = primaryTabletop.GetTopSurfaceY();
            float effectiveSupportY = tabletopTopY;

            IReadOnlyList<PlacementSurface> activeSurfaces = PlacementSurface.ActiveSurfaces;
            for (int i = 0; i < activeSurfaces.Count; i++)
            {
                PlacementSurface surface = activeSurfaces[i];
                if (surface == null || !surface.AllowPlacement || !surface.IsOverlaySurface)
                {
                    continue;
                }

                float overlayTopY = surface.GetTopSurfaceY();
                float overlayDelta = overlayTopY - tabletopTopY;
                if (overlayDelta < -TabletopBoundaryToleranceMeters || overlayDelta > MaxSupportHeightDeltaMeters)
                {
                    continue;
                }

                surface.GetWorldHorizontalRect(
                    out Vector2 overlayCenterXZ,
                    out Vector2 overlayAxisX,
                    out Vector2 overlayAxisZ,
                    out Vector2 overlayHalfExtentsXZ);

                // Exact 2D SAT intersection detects partial edge/corner crossings even when none
                // of the 5 discrete support rays lands inside DeskMat.
                // Trade-off: elevating to DeskMat's 0.753 m top prevents 3 mm mat penetration while
                // leaving an intentional 3 mm gap over the lower 0.750 m tabletop on overhanging portions.
                if (IntersectsOrientedRect2D(
                    candidateBaseCenterXZ,
                    candAxisX,
                    candAxisZ,
                    baseHalfExtentsXZ,
                    overlayCenterXZ,
                    overlayAxisX,
                    overlayAxisZ,
                    overlayHalfExtentsXZ))
                {
                    if (overlayTopY > effectiveSupportY)
                    {
                        effectiveSupportY = overlayTopY;
                    }
                }
            }

            candidatePosition.y = effectiveSupportY - target.LocalBottomY;

            // 5. Exact rotated base-footprint containment check against primary tabletop boundaries.
            //    Uses all four exact, UN-INSET rotated corners with the approved 0.001 m tolerance.
            ComputeExactWorldBaseCorners(
                candidateBaseCenterXZ,
                candAxisX,
                candAxisZ,
                baseHalfExtentsXZ,
                tabletopTopY,
                worldBaseCorners);

            for (int i = 0; i < 4; i++)
            {
                if (!primaryTabletop.ContainsWorldPointXZ(worldBaseCorners[i], TabletopBoundaryToleranceMeters))
                {
                    return new PlacementEvaluation(
                        false,
                        true,
                        candidatePosition,
                        candidateRotation,
                        "Extends beyond desk edge");
                }
            }

            // 6. Combined downward support verification at center + 4 corners.
            //    Catches cases where an intervening non-PlacementSurface obstacle sits directly
            //    underneath part of the candidate footprint on the tabletop.
            if (!VerifyDownwardSupport(
                candidateBaseCenterXZ,
                candAxisX,
                candAxisZ,
                baseHalfExtentsXZ,
                effectiveSupportY,
                tabletopTopY,
                maskBits,
                target,
                playerCollider,
                out bool supportSaturated))
            {
                string reason = supportSaturated ? "Validation buffer saturated" : "Blocked below base";
                return new PlacementEvaluation(false, true, candidatePosition, candidateRotation, reason);
            }

            // 7. Full, UNSHRUNK OBB collision check across every BoxCollider owned by target.
            //    - Rejects intersections with any other furniture, wall, or Player's CharacterController.
            //    - Excludes ONLY target's own colliders.
            //    - Applies the 0.002 m vertical tolerance EXCLUSIVELY to bottom-face flush contact on
            //      approved PlacementSurfaces (never shrinking horizontal extents against obstacles).
            IReadOnlyList<InteractableObject.LocalBoxColliderInfo> localBoxes = target.LocalBoxColliders;
            for (int i = 0; i < localBoxes.Count; i++)
            {
                InteractableObject.LocalBoxColliderInfo boxInfo = localBoxes[i];
                Vector3 worldCenter = candidatePosition + (candidateRotation * boxInfo.RelativeCenter);
                Quaternion worldOrientation = candidateRotation * boxInfo.RelativeRotation;
                Vector3 fullHalfExtents = boxInfo.Size * 0.5f;

                if (!TryOverlapBoxNonAllocComplete(
                    worldCenter,
                    fullHalfExtents,
                    worldOrientation,
                    maskBits,
                    out int overlapCount))
                {
                    // Buffer saturated even at SafeBufferCap -> fail closed.
                    return new PlacementEvaluation(
                        false,
                        true,
                        candidatePosition,
                        candidateRotation,
                        "Validation buffer saturated");
                }

                // Exact lowest world Y of this oriented box (supports both upright and tilted OBB children
                // such as LampArchitect's +50 deg / -33 deg arms):
                //     y_min = center.y - (|ux.y|*hx + |uy.y|*hy + |uz.y|*hz)
                float boxWorldMinY = ComputeWorldBoxMinY(worldCenter, worldOrientation, fullHalfExtents);

                for (int j = 0; j < overlapCount; j++)
                {
                    Collider other = overlapBuffer[j];
                    if (other == null || target.OwnsCollider(other))
                    {
                        continue;
                    }

                    PlacementSurface otherSurface = other.GetComponent<PlacementSurface>();
                    if (otherSurface != null && otherSurface.AllowPlacement)
                    {
                        // Valid bottom-face support contact if the box sits flush at or above
                        // the approved support surface within 2 mm; deeper overlap is penetration.
                        float surfaceTopY = otherSurface.GetTopSurfaceY();
                        if (boxWorldMinY >= surfaceTopY - SurfaceContactToleranceMeters)
                        {
                            continue;
                        }

                        return new PlacementEvaluation(
                            false,
                            true,
                            candidatePosition,
                            candidateRotation,
                            "Penetrating surface");
                    }

                    // Any non-support collider (other furniture, room walls, DeskBig legs, or
                    // Player's CharacterController) is a prohibited overlap.
                    return new PlacementEvaluation(
                        false,
                        true,
                        candidatePosition,
                        candidateRotation,
                        "Blocked by obstacle");
                }
            }

            return new PlacementEvaluation(
                true,
                true,
                candidatePosition,
                candidateRotation,
                string.Empty);
        }

        /// <summary>
        /// Exact 2D Separating Axis Theorem (SAT) intersection test between two oriented rectangles
        /// in the horizontal XZ plane.
        ///
        /// Theory:
        /// Two convex rectangles in 2D are disjoint if and only if they separate along at least one
        /// of their four edge-normal axes (axisA0, axisA1, axisB0, axisB1). Testing all four axes
        /// detects 100% of edge crossings, corner pokes, and partial overlaps with zero heap allocation.
        /// </summary>
        public static bool IntersectsOrientedRect2D(
            Vector2 centerA,
            Vector2 axisA0,
            Vector2 axisA1,
            Vector2 halfExtentsA,
            Vector2 centerB,
            Vector2 axisB0,
            Vector2 axisB1,
            Vector2 halfExtentsB)
        {
            Vector2 delta = centerB - centerA;

            if (IsSeparatingAxis2D(delta, axisA0, axisA0, axisA1, halfExtentsA, axisB0, axisB1, halfExtentsB))
            {
                return false;
            }

            if (IsSeparatingAxis2D(delta, axisA1, axisA0, axisA1, halfExtentsA, axisB0, axisB1, halfExtentsB))
            {
                return false;
            }

            if (IsSeparatingAxis2D(delta, axisB0, axisA0, axisA1, halfExtentsA, axisB0, axisB1, halfExtentsB))
            {
                return false;
            }

            if (IsSeparatingAxis2D(delta, axisB1, axisA0, axisA1, halfExtentsA, axisB0, axisB1, halfExtentsB))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Computes the exact lowest world-space Y coordinate of an oriented 3D box using the
        /// projection of its three local basis vectors onto world <see cref="Vector3.up"/>.
        /// </summary>
        public static float ComputeWorldBoxMinY(Vector3 worldCenter, Quaternion worldOrientation, Vector3 halfExtents)
        {
            Vector3 axisX = worldOrientation * Vector3.right;
            Vector3 axisY = worldOrientation * Vector3.up;
            Vector3 axisZ = worldOrientation * Vector3.forward;

            float verticalHalfSpan =
                (Mathf.Abs(axisX.y) * halfExtents.x) +
                (Mathf.Abs(axisY.y) * halfExtents.y) +
                (Mathf.Abs(axisZ.y) * halfExtents.z);

            return worldCenter.y - verticalHalfSpan;
        }

        /// <summary>
        /// Projects both 2D rectangles onto unit axis <paramref name="testAxis"/> and returns <c>true</c>
        /// only when the projected intervals are separated by strictly more than <see cref="SatSeparationEpsilon"/>.
        ///
        /// Conservative numerical policy:
        /// Testing <c>distance &gt; (radiusA + radiusB) + SatSeparationEpsilon</c> ensures small positive
        /// intersections (even at micrometer scale), exact edge/corner contact, and near-contact within
        /// <c>0.01 mm</c> are never silently misclassified as separated.
        /// </summary>
        private static bool IsSeparatingAxis2D(
            Vector2 delta,
            Vector2 testAxis,
            Vector2 axisA0,
            Vector2 axisA1,
            Vector2 halfExtentsA,
            Vector2 axisB0,
            Vector2 axisB1,
            Vector2 halfExtentsB)
        {
            float distance = Mathf.Abs(Vector2.Dot(delta, testAxis));
            float radiusA =
                (halfExtentsA.x * Mathf.Abs(Vector2.Dot(axisA0, testAxis))) +
                (halfExtentsA.y * Mathf.Abs(Vector2.Dot(axisA1, testAxis)));
            float radiusB =
                (halfExtentsB.x * Mathf.Abs(Vector2.Dot(axisB0, testAxis))) +
                (halfExtentsB.y * Mathf.Abs(Vector2.Dot(axisB1, testAxis)));

            return distance > (radiusA + radiusB) + SatSeparationEpsilon;
        }

        /// <summary>
        /// Resolves the primary (non-overlay) tabletop surface beneath <paramref name="hitSurface"/>.
        /// If the ray hit <c>DeskBig/Colliders/Col_Tabletop</c>, returns it directly; if it hit
        /// <c>DeskMat</c> (an overlay), locates the supporting primary tabletop beneath <paramref name="hitPoint"/>.
        /// </summary>
        private static PlacementSurface ResolvePrimaryTabletop(PlacementSurface hitSurface, Vector3 hitPoint)
        {
            if (!hitSurface.IsOverlaySurface)
            {
                return hitSurface;
            }

            float overlayTopY = hitSurface.GetTopSurfaceY();
            PlacementSurface bestTabletop = null;
            float bestTopY = float.NegativeInfinity;

            IReadOnlyList<PlacementSurface> activeSurfaces = PlacementSurface.ActiveSurfaces;
            for (int i = 0; i < activeSurfaces.Count; i++)
            {
                PlacementSurface candidate = activeSurfaces[i];
                if (candidate == null || !candidate.AllowPlacement || candidate.IsOverlaySurface)
                {
                    continue;
                }

                float candidateTopY = candidate.GetTopSurfaceY();
                float heightGap = overlayTopY - candidateTopY;
                if (heightGap < -TabletopBoundaryToleranceMeters || heightGap > MaxSupportHeightDeltaMeters)
                {
                    continue;
                }

                if (candidate.ContainsWorldPointXZ(hitPoint, TabletopBoundaryToleranceMeters) && candidateTopY > bestTopY)
                {
                    bestTabletop = candidate;
                    bestTopY = candidateTopY;
                }
            }

            return bestTabletop;
        }

        /// <summary>
        /// Populates <paramref name="cornersOut"/> with the four exact (un-inset) world-space corners
        /// of the rotated base-support rectangle.
        /// </summary>
        private static void ComputeExactWorldBaseCorners(
            Vector2 centerXZ,
            Vector2 axisX,
            Vector2 axisZ,
            Vector2 halfExtentsXZ,
            float planeY,
            Vector3[] cornersOut)
        {
            Vector2 dx = axisX * halfExtentsXZ.x;
            Vector2 dz = axisZ * halfExtentsXZ.y;

            Vector2 c0 = centerXZ - dx - dz;
            Vector2 c1 = centerXZ + dx - dz;
            Vector2 c2 = centerXZ + dx + dz;
            Vector2 c3 = centerXZ - dx + dz;

            cornersOut[0] = new Vector3(c0.x, planeY, c0.y);
            cornersOut[1] = new Vector3(c1.x, planeY, c1.y);
            cornersOut[2] = new Vector3(c2.x, planeY, c2.y);
            cornersOut[3] = new Vector3(c3.x, planeY, c3.y);
        }

        /// <summary>
        /// Casts five short downward probes (center + 4 corners) from 5 cm above the candidate
        /// support plane to confirm unobstructed horizontal support beneath the footprint.
        /// </summary>
        private bool VerifyDownwardSupport(
            Vector2 centerXZ,
            Vector2 axisX,
            Vector2 axisZ,
            Vector2 halfExtentsXZ,
            float effectiveSupportY,
            float tabletopTopY,
            int maskBits,
            InteractableObject target,
            Collider playerCollider,
            out bool saturated)
        {
            saturated = false;
            float probeOriginY = effectiveSupportY + DownwardProbeStartOffsetMeters;

            // Slight 1 mm bias ONLY for the secondary downward raycast so a valid corner resting
            // within the exact 1 mm containment boundary does not suffer ray-plane grazing noise.
            float probeHalfX = Mathf.Max(0f, halfExtentsXZ.x - DownwardProbeEdgeEpsilonMeters);
            float probeHalfZ = Mathf.Max(0f, halfExtentsXZ.y - DownwardProbeEdgeEpsilonMeters);
            Vector2 dx = axisX * probeHalfX;
            Vector2 dz = axisZ * probeHalfZ;

            float minHitY = float.PositiveInfinity;
            float maxHitY = float.NegativeInfinity;

            for (int p = 0; p < 5; p++)
            {
                Vector2 sampleXZ;
                switch (p)
                {
                    case 0: sampleXZ = centerXZ; break;
                    case 1: sampleXZ = centerXZ - dx - dz; break;
                    case 2: sampleXZ = centerXZ + dx - dz; break;
                    case 3: sampleXZ = centerXZ + dx + dz; break;
                    default: sampleXZ = centerXZ - dx + dz; break;
                }

                Ray downRay = new Ray(new Vector3(sampleXZ.x, probeOriginY, sampleXZ.y), Vector3.down);
                if (!TryFindNearestNonSelfHit(
                    downRay,
                    DownwardProbeLengthMeters,
                    maskBits,
                    target,
                    playerCollider,
                    out bool hasHit,
                    out RaycastHit hit))
                {
                    saturated = true;
                    return false;
                }

                if (!hasHit || hit.collider == null)
                {
                    return false;
                }

                PlacementSurface surface = hit.collider.GetComponent<PlacementSurface>();
                if (surface == null || !surface.AllowPlacement)
                {
                    return false;
                }

                if (Vector3.Dot(hit.normal, Vector3.up) < MinSurfaceNormalDot)
                {
                    return false;
                }

                // Enforce the approved 5 mm support-height limit (MaxSupportHeightDeltaMeters):
                // - Reject any hit below the tabletop beyond vertical contact precision (2 mm).
                // - Reject any hit taller than 5 mm above the primary tabletop (DeskMat = 3 mm passes).
                // - Reject any hit protruding > 2 mm above effectiveSupportY (would clip candidate base).
                // - Reject any support drop > 5 mm beneath effectiveSupportY.
                if (hit.point.y < tabletopTopY - SurfaceContactToleranceMeters ||
                    hit.point.y > tabletopTopY + MaxSupportHeightDeltaMeters ||
                    hit.point.y > effectiveSupportY + SurfaceContactToleranceMeters ||
                    effectiveSupportY - hit.point.y > MaxSupportHeightDeltaMeters)
                {
                    return false;
                }

                if (hit.point.y < minHitY)
                {
                    minHitY = hit.point.y;
                }

                if (hit.point.y > maxHitY)
                {
                    maxHitY = hit.point.y;
                }
            }

            // Confirm total elevation spread across all 5 probes stays within the approved 5 mm limit.
            if (maxHitY - minHitY > MaxSupportHeightDeltaMeters)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Executes <see cref="Physics.RaycastNonAlloc"/> with explicit buffer-saturation handling
        /// and returns the nearest hit excluding ONLY <paramref name="target"/>'s own colliders and
        /// <paramref name="playerCollider"/>.
        ///
        /// Why saturation must be checked explicitly:
        /// Unity's <see cref="Physics.RaycastNonAlloc"/> returns hits in undefined order and truncates
        /// silently when the buffer fills (<c>hitCount == raycastBuffer.Length</c>). Assuming the
        /// nearest hit is inside a saturated buffer can skip an occluding wall or closer obstacle.
        /// This method doubles the reusable buffer up to <see cref="SafeBufferCap"/> and returns
        /// <c>false</c> (fail closed) if saturation persists at the cap.
        /// </summary>
        private bool TryFindNearestNonSelfHit(
            Ray ray,
            float maxDistance,
            int maskBits,
            InteractableObject target,
            Collider playerCollider,
            out bool hasHit,
            out RaycastHit nearestHit)
        {
            hasHit = false;
            nearestHit = default;

            int hitCount;
            while (true)
            {
                hitCount = Physics.RaycastNonAlloc(
                    ray,
                    raycastBuffer,
                    maxDistance,
                    maskBits,
                    QueryTriggerInteraction.Ignore);

                if (hitCount < raycastBuffer.Length)
                {
                    break;
                }

                if (raycastBuffer.Length >= SafeBufferCap)
                {
                    return false;
                }

                int nextSize = Mathf.Min(raycastBuffer.Length * 2, SafeBufferCap);
                raycastBuffer = new RaycastHit[nextSize];
            }

            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = raycastBuffer[i];
                if (candidate.collider == null)
                {
                    continue;
                }

                if (target.OwnsCollider(candidate.collider))
                {
                    continue;
                }

                if (playerCollider != null && candidate.collider == playerCollider)
                {
                    continue;
                }

                if (candidate.distance < nearestDistance)
                {
                    nearestDistance = candidate.distance;
                    nearestHit = candidate;
                    hasHit = true;
                }
            }

            return true;
        }

        /// <summary>
        /// Executes <see cref="Physics.OverlapBoxNonAlloc"/> with explicit buffer-saturation handling.
        /// Expands <see cref="overlapBuffer"/> up to <see cref="SafeBufferCap"/> if saturated and
        /// returns <c>false</c> (fail closed) if results remain potentially truncated.
        /// </summary>
        private bool TryOverlapBoxNonAllocComplete(
            Vector3 center,
            Vector3 halfExtents,
            Quaternion orientation,
            int maskBits,
            out int overlapCount)
        {
            while (true)
            {
                overlapCount = Physics.OverlapBoxNonAlloc(
                    center,
                    halfExtents,
                    overlapBuffer,
                    orientation,
                    maskBits,
                    QueryTriggerInteraction.Ignore);

                if (overlapCount < overlapBuffer.Length)
                {
                    return true;
                }

                if (overlapBuffer.Length >= SafeBufferCap)
                {
                    return false;
                }

                int nextSize = Mathf.Min(overlapBuffer.Length * 2, SafeBufferCap);
                overlapBuffer = new Collider[nextSize];
            }
        }
    }
}
