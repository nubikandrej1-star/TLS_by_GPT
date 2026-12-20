using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace TLS.Graphics.Lighting;

/// <summary>
/// A simple polygon that blocks light. Vertices may be clockwise or counter-clockwise.
/// The polygon is implicitly closed; the first vertex must not be repeated at the end.
/// </summary>
public sealed class PolygonBlocker
{
    private const float PolygonEpsilon = 1e-5f;
    private readonly Vector2[] _vertices;

    public IReadOnlyList<Vector2> Vertices => _vertices;

    public PolygonBlocker(IEnumerable<Vector2> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        _vertices = vertices.ToArray();

        if (_vertices.Length < 3)
            throw new ArgumentException("A blocker must contain at least three vertices.", nameof(vertices));

        if (_vertices.Any(v => !float.IsFinite(v.X) || !float.IsFinite(v.Y)))
            throw new ArgumentException("Blocker vertices must be finite.", nameof(vertices));

        ValidatePolygon(_vertices, nameof(vertices));
    }

    private static void ValidatePolygon(IReadOnlyList<Vector2> vertices, string parameterName)
    {
        // Reject zero-length edges and repeated consecutive vertices before running
        // intersection checks. The closing edge is included.
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector2 current = vertices[i];
            Vector2 next = vertices[(i + 1) % vertices.Count];
            if (Vector2.DistanceSquared(current, next) <= PolygonEpsilon * PolygonEpsilon)
                throw new ArgumentException("Blocker polygon cannot contain repeated adjacent vertices or zero-length edges.", parameterName);
        }

        // A non-zero signed area is required. Accumulate in double precision to
        // reduce cancellation for large world coordinates.
        double twiceArea = 0d;
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector2 a = vertices[i];
            Vector2 b = vertices[(i + 1) % vertices.Count];
            twiceArea += (double)a.X * b.Y - (double)b.X * a.Y;
        }

        if (Math.Abs(twiceArea) <= PolygonEpsilon)
            throw new ArgumentException("Blocker polygon must enclose a non-zero area.", parameterName);

        // Non-adjacent edges may neither cross nor touch. Adjacent edges are
        // expected to meet at their shared endpoint and are therefore skipped.
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector2 a = vertices[i];
            Vector2 b = vertices[(i + 1) % vertices.Count];

            for (int j = i + 1; j < vertices.Count; j++)
            {
                if (j == i || j == (i + 1) % vertices.Count || (j + 1) % vertices.Count == i)
                    continue;

                Vector2 c = vertices[j];
                Vector2 d = vertices[(j + 1) % vertices.Count];
                if (SegmentsIntersectOrTouch(a, b, c, d))
                    throw new ArgumentException("Blocker polygon must be simple and cannot contain self-intersections or non-adjacent touching edges.", parameterName);
            }
        }
    }

    private static bool SegmentsIntersectOrTouch(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        double abC = Orientation(a, b, c);
        double abD = Orientation(a, b, d);
        double cdA = Orientation(c, d, a);
        double cdB = Orientation(c, d, b);

        if (((abC > PolygonEpsilon && abD < -PolygonEpsilon) || (abC < -PolygonEpsilon && abD > PolygonEpsilon)) &&
            ((cdA > PolygonEpsilon && cdB < -PolygonEpsilon) || (cdA < -PolygonEpsilon && cdB > PolygonEpsilon)))
            return true;

        return Math.Abs(abC) <= PolygonEpsilon && IsPointOnSegment(c, a, b) ||
               Math.Abs(abD) <= PolygonEpsilon && IsPointOnSegment(d, a, b) ||
               Math.Abs(cdA) <= PolygonEpsilon && IsPointOnSegment(a, c, d) ||
               Math.Abs(cdB) <= PolygonEpsilon && IsPointOnSegment(b, c, d);
    }

    private static double Orientation(Vector2 a, Vector2 b, Vector2 c) =>
        ((double)b.X - a.X) * ((double)c.Y - a.Y) -
        ((double)b.Y - a.Y) * ((double)c.X - a.X);

    private static bool IsPointOnSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        if (Math.Abs(Orientation(start, end, point)) > PolygonEpsilon)
            return false;

        return point.X >= Math.Min(start.X, end.X) - PolygonEpsilon &&
               point.X <= Math.Max(start.X, end.X) + PolygonEpsilon &&
               point.Y >= Math.Min(start.Y, end.Y) - PolygonEpsilon &&
               point.Y <= Math.Max(start.Y, end.Y) + PolygonEpsilon;
    }
}

/// <summary>
/// Geometry helpers used by the 2D lighting system. Boundary points are considered
/// blocked. A segment that only touches a corner from the outside remains visible.
/// </summary>
public static class LightingGeometry
{
    private const float Epsilon = 1e-5f;

    public static bool IsPointBlocked(Vector2 point, PolygonBlocker blocker)
    {
        ArgumentNullException.ThrowIfNull(blocker);
        return LocatePoint(point, blocker) != PointLocation.Outside;
    }

    public static bool IsOccluded(
        Vector2 lightPosition,
        Vector2 targetPosition,
        IReadOnlyList<PolygonBlocker> blockers)
    {
        ArgumentNullException.ThrowIfNull(blockers);

        if (!IsFinite(lightPosition) || !IsFinite(targetPosition))
            throw new ArgumentException("Light and target positions must be finite.");

        foreach (PolygonBlocker blocker in blockers)
        {
            ArgumentNullException.ThrowIfNull(blocker);

            // A light or target inside/on a blocker cannot see through that blocker.
            if (IsPointBlocked(lightPosition, blocker) || IsPointBlocked(targetPosition, blocker))
                return true;

            if (SegmentCrossesPolygonInterior(lightPosition, targetPosition, blocker))
                return true;
        }

        return false;
    }

    internal static PointLocation LocatePoint(Vector2 point, PolygonBlocker polygon)
    {
        bool inside = false;
        IReadOnlyList<Vector2> vertices = polygon.Vertices;

        for (int i = 0, j = vertices.Count - 1; i < vertices.Count; j = i++)
        {
            Vector2 a = vertices[j];
            Vector2 b = vertices[i];

            if (IsPointOnSegment(point, a, b))
                return PointLocation.Boundary;

            bool straddles = (a.Y > point.Y) != (b.Y > point.Y);
            if (straddles)
            {
                float crossingX = a.X + (point.Y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                if (crossingX > point.X)
                    inside = !inside;
            }
        }

        return inside ? PointLocation.Inside : PointLocation.Outside;
    }

    private static bool SegmentCrossesPolygonInterior(Vector2 start, Vector2 end, PolygonBlocker polygon)
    {
        Vector2 direction = end - start;
        float lengthSquared = direction.LengthSquared();
        if (lengthSquared <= Epsilon * Epsilon)
            return false;

        var parameters = new List<float> { 0f, 1f };
        IReadOnlyList<Vector2> vertices = polygon.Vertices;

        for (int i = 0; i < vertices.Count; i++)
        {
            Vector2 a = vertices[i];
            Vector2 edge = vertices[(i + 1) % vertices.Count] - a;
            Vector2 offset = a - start;
            float denominator = Cross(direction, edge);

            if (MathF.Abs(denominator) > Epsilon)
            {
                float t = Cross(offset, edge) / denominator;
                float u = Cross(offset, direction) / denominator;
                if (t >= -Epsilon && t <= 1f + Epsilon && u >= -Epsilon && u <= 1f + Epsilon)
                    parameters.Add(Math.Clamp(t, 0f, 1f));
            }
            else if (MathF.Abs(Cross(offset, direction)) <= Epsilon)
            {
                // Collinear overlap (including a ray parallel to and travelling along an edge).
                parameters.Add(Math.Clamp(Vector2.Dot(a - start, direction) / lengthSquared, 0f, 1f));
                Vector2 b = vertices[(i + 1) % vertices.Count];
                parameters.Add(Math.Clamp(Vector2.Dot(b - start, direction) / lengthSquared, 0f, 1f));
            }
        }

        parameters.Sort();
        for (int i = 0; i < parameters.Count - 1; i++)
        {
            float left = parameters[i];
            float right = parameters[i + 1];
            if (right - left <= Epsilon)
                continue;

            Vector2 midpoint = start + direction * ((left + right) * 0.5f);
            if (LocatePoint(midpoint, polygon) != PointLocation.Outside)
                return true;
        }

        return false;
    }

    internal static bool TryGetNearestRayIntersection(
        Vector2 origin,
        Vector2 direction,
        float maxDistance,
        PolygonBlocker blocker,
        out float distance)
    {
        distance = maxDistance;
        bool found = false;
        IReadOnlyList<Vector2> vertices = blocker.Vertices;
        Vector2 ray = Vector2.Normalize(direction) * maxDistance;

        for (int i = 0; i < vertices.Count; i++)
        {
            Vector2 a = vertices[i];
            Vector2 edge = vertices[(i + 1) % vertices.Count] - a;
            float denominator = Cross(ray, edge);
            Vector2 offset = a - origin;
            if (MathF.Abs(denominator) <= Epsilon)
            {
                // A collinear ray overlaps the edge. The nearest endpoint is the first
                // boundary contact; ignoring this case would let light leak along walls.
                if (MathF.Abs(Cross(offset, ray)) <= Epsilon)
                {
                    Vector2 unitDirection = ray / maxDistance;
                    Vector2 b = vertices[(i + 1) % vertices.Count];
                    float distanceA = Vector2.Dot(a - origin, unitDirection);
                    float distanceB = Vector2.Dot(b - origin, unitDirection);
                    float firstDistance = MathF.Min(distanceA, distanceB);
                    float lastDistance = MathF.Max(distanceA, distanceB);

                    if (lastDistance >= 0f && firstDistance <= maxDistance)
                    {
                        float hitDistance = MathF.Max(0f, firstDistance);
                        if (hitDistance < distance)
                        {
                            distance = hitDistance;
                            found = true;
                        }
                    }
                }

                continue;
            }

            float t = Cross(offset, edge) / denominator;
            float u = Cross(offset, ray) / denominator;

            if (t >= 0f && t <= 1f && u >= -Epsilon && u <= 1f + Epsilon)
            {
                float hitDistance = t * maxDistance;
                if (hitDistance < distance)
                {
                    distance = hitDistance;
                    found = true;
                }
            }
        }

        return found;
    }

    internal static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static bool IsPointOnSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 edge = b - a;
        float lengthSquared = edge.LengthSquared();
        if (lengthSquared <= Epsilon * Epsilon)
            return Vector2.DistanceSquared(point, a) <= Epsilon * Epsilon;

        float t = Math.Clamp(Vector2.Dot(point - a, edge) / lengthSquared, 0f, 1f);
        Vector2 closest = a + edge * t;
        return Vector2.DistanceSquared(point, closest) <= Epsilon * Epsilon;
    }

    private static bool IsFinite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);

    internal enum PointLocation { Outside, Inside, Boundary }
}

/// <summary>
/// Builds a visibility polygon for a circular light profile. Rays are cast toward
/// uniformly spaced angles and just to either side of every blocker vertex.
/// </summary>
public static class LightProfileMaskBuilder
{
    private const float AngularEpsilon = 0.0001f;

    public static IReadOnlyList<Vector2> Build(
        Vector2 lightPosition,
        float radius,
        IReadOnlyList<PolygonBlocker> blockers,
        int baseRayCount = 64)
    {
        ArgumentNullException.ThrowIfNull(blockers);
        if (!float.IsFinite(lightPosition.X) || !float.IsFinite(lightPosition.Y))
            throw new ArgumentException("Light position must be finite.", nameof(lightPosition));
        if (!float.IsFinite(radius) || radius <= 0f)
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be finite and greater than zero.");
        if (baseRayCount < 3)
            throw new ArgumentOutOfRangeException(nameof(baseRayCount), "At least three base rays are required.");

        int vertexCount = ValidateAndCountVertices(blockers);
        foreach (PolygonBlocker blocker in blockers)
            if (LightingGeometry.IsPointBlocked(lightPosition, blocker))
                return Array.Empty<Vector2>();

        float[] angles = ArrayPool<float>.Shared.Rent(checked(baseRayCount + vertexCount * 2));
        try
        {
            int angleCount = 0;
            for (int i = 0; i < baseRayCount; i++)
                angles[angleCount++] = MathF.Tau * i / baseRayCount;

            foreach (PolygonBlocker blocker in blockers)
            foreach (Vector2 vertex in blocker.Vertices)
            {
                Vector2 offset = vertex - lightPosition;
                float distanceSquared = offset.LengthSquared();
                if (distanceSquared <= 1e-10f || distanceSquared > radius * radius)
                    continue;

                float angle = MathF.Atan2(offset.Y, offset.X);
                angles[angleCount++] = NormalizeAngle(angle - AngularEpsilon);
                angles[angleCount++] = NormalizeAngle(angle + AngularEpsilon);
            }

            angleCount = SortAndDeduplicate(angles, angleCount);
            var points = new List<Vector2>(angleCount);
            for (int i = 0; i < angleCount; i++)
            {
                Vector2 direction = new(MathF.Cos(angles[i]), MathF.Sin(angles[i]));
                float nearestDistance = radius;
                foreach (PolygonBlocker blocker in blockers)
                    if (LightingGeometry.TryGetNearestRayIntersection(
                        lightPosition, direction, radius, blocker, out float hitDistance))
                        nearestDistance = MathF.Min(nearestDistance, hitDistance);

                points.Add(lightPosition + direction * nearestDistance);
            }

            return points;
        }
        finally
        {
            ArrayPool<float>.Shared.Return(angles);
        }
    }

    public static IReadOnlyList<Vector2> BuildCone(
        Vector2 lightPosition, float radius, IReadOnlyList<PolygonBlocker> blockers,
        float directionRadians, float halfAngleRadians, int baseRayCount = 64)
    {
        ArgumentNullException.ThrowIfNull(blockers);
        if (!float.IsFinite(lightPosition.X) || !float.IsFinite(lightPosition.Y))
            throw new ArgumentException("Light position must be finite.", nameof(lightPosition));
        if (!float.IsFinite(radius) || radius <= 0f)
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be finite and greater than zero.");
        if (!float.IsFinite(directionRadians))
            throw new ArgumentOutOfRangeException(nameof(directionRadians), nameof(directionRadians));
        if (!float.IsFinite(halfAngleRadians) || halfAngleRadians <= 0f || halfAngleRadians > MathF.PI)
            throw new ArgumentOutOfRangeException(nameof(halfAngleRadians), "Cone half-angle must be in (0, PI].");
        if (baseRayCount < 2)
            throw new ArgumentOutOfRangeException(nameof(baseRayCount), "At least two cone rays are required.");
        if (halfAngleRadians >= MathF.PI - AngularEpsilon)
            return Build(lightPosition, radius, blockers, Math.Max(3, baseRayCount));

        int vertexCount = ValidateAndCountVertices(blockers);
        foreach (PolygonBlocker blocker in blockers)
            if (LightingGeometry.IsPointBlocked(lightPosition, blocker))
                return Array.Empty<Vector2>();

        float[] offsets = ArrayPool<float>.Shared.Rent(checked(baseRayCount + 1 + vertexCount * 2));
        try
        {
            int offsetCount = 0;
            for (int i = 0; i <= baseRayCount; i++)
                offsets[offsetCount++] = -halfAngleRadians + 2f * halfAngleRadians * i / baseRayCount;

            foreach (PolygonBlocker blocker in blockers)
            foreach (Vector2 vertex in blocker.Vertices)
            {
                Vector2 offset = vertex - lightPosition;
                float distanceSquared = offset.LengthSquared();
                if (distanceSquared <= 1e-10f || distanceSquared > radius * radius)
                    continue;

                float relativeAngle = NormalizeSignedAngle(MathF.Atan2(offset.Y, offset.X) - directionRadians);
                if (relativeAngle < -halfAngleRadians || relativeAngle > halfAngleRadians)
                    continue;

                offsets[offsetCount++] = Math.Clamp(relativeAngle - AngularEpsilon, -halfAngleRadians, halfAngleRadians);
                offsets[offsetCount++] = Math.Clamp(relativeAngle + AngularEpsilon, -halfAngleRadians, halfAngleRadians);
            }

            offsetCount = SortAndDeduplicate(offsets, offsetCount);
            var points = new List<Vector2>(offsetCount);
            for (int i = 0; i < offsetCount; i++)
            {
                float angle = directionRadians + offsets[i];
                Vector2 rayDirection = new(MathF.Cos(angle), MathF.Sin(angle));
                float nearestDistance = radius;
                foreach (PolygonBlocker blocker in blockers)
                    if (LightingGeometry.TryGetNearestRayIntersection(
                        lightPosition, rayDirection, radius, blocker, out float hitDistance))
                        nearestDistance = MathF.Min(nearestDistance, hitDistance);

                points.Add(lightPosition + rayDirection * nearestDistance);
            }

            return points;
        }
        finally
        {
            ArrayPool<float>.Shared.Return(offsets);
        }
    }

    private static int ValidateAndCountVertices(IReadOnlyList<PolygonBlocker> blockers)
    {
        int count = 0;
        foreach (PolygonBlocker? blocker in blockers)
        {
            if (blocker is null)
                throw new ArgumentException("Blocker collection cannot contain null entries.", nameof(blockers));
            count = checked(count + blocker.Vertices.Count);
        }

        return count;
    }

    private static int SortAndDeduplicate(float[] values, int count)
    {
        Array.Sort(values, 0, count);
        if (count < 2)
            return count;

        int uniqueCount = 1;
        for (int i = 1; i < count; i++)
        {
            if (values[i] <= values[uniqueCount - 1])
                continue;
            values[uniqueCount++] = values[i];
        }

        return uniqueCount;
    }

    private static float NormalizeSignedAngle(float angle)
    {
        angle %= MathF.Tau;
        if (angle > MathF.PI) angle -= MathF.Tau;
        if (angle < -MathF.PI) angle += MathF.Tau;
        return angle;
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= MathF.Tau;
        return angle < 0f ? angle + MathF.Tau : angle;
    }
}
