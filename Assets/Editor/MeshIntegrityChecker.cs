#if UNITY_EDITOR
using GeometricAlgebra4D;
using Core;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class MeshIntegrityChecker
{
    private const float DEGENERATE_SQR_EPS = 1e-8f;
    private const float CENTER_EPS = 1e-4f;
    private const float TJUNCTION_DIST_EPS = 1e-5f;
    private const float TJUNCTION_DIST_SQR_EPS = TJUNCTION_DIST_EPS * TJUNCTION_DIST_EPS;
    private const float BARY_EPS = 1e-5f;

    // ============================================================
    // Key structs
    // ============================================================

    private struct EdgeKey3D : System.IEquatable<EdgeKey3D>
    {
        public int A;
        public int B;

        public EdgeKey3D(int a, int b)
        {
            if (a < b)
            {
                A = a;
                B = b;
            }
            else
            {
                A = b;
                B = a;
            }
        }

        public bool Equals(EdgeKey3D other)
        {
            return A == other.A && B == other.B;
        }

        public override bool Equals(object obj)
        {
            return obj is EdgeKey3D other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (A * 397) ^ B;
            }
        }
    }

    private struct RidgeKey4D : System.IEquatable<RidgeKey4D>
    {
        public int A;
        public int B;
        public int C;

        public RidgeKey4D(int a, int b, int c)
        {
            if (a > b) Swap(ref a, ref b);
            if (b > c) Swap(ref b, ref c);
            if (a > b) Swap(ref a, ref b);

            A = a;
            B = b;
            C = c;
        }

        private static void Swap(ref int x, ref int y)
        {
            int t = x;
            x = y;
            y = t;
        }

        public bool Equals(RidgeKey4D other)
        {
            return A == other.A && B == other.B && C == other.C;
        }

        public override bool Equals(object obj)
        {
            return obj is RidgeKey4D other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = A;
                hash = (hash * 397) ^ B;
                hash = (hash * 397) ^ C;
                return hash;
            }
        }
    }

    // ============================================================
    // Menu
    // ============================================================

    [MenuItem("Assets/Check Mesh Integrity", false, 30)]
    private static void CheckSelectedMesh()
    {
        Object selected = Selection.activeObject;

        if (selected is MeshData3D mesh3D)
        {
            CheckMesh3D(mesh3D);
            return;
        }

        if (selected is MeshData4D mesh4D)
        {
            CheckMesh4D(mesh4D);
            return;
        }

        Debug.LogWarning("Selected asset is not MeshData3D or MeshData4D.");
    }

    [MenuItem("Assets/Check Mesh Integrity", true)]
    private static bool ValidateCheckSelectedMesh()
    {
        Object selected = Selection.activeObject;
        return selected is MeshData3D || selected is MeshData4D;
    }

    // ============================================================
    // 3D
    // ============================================================

    private static void CheckMesh3D(MeshData3D mesh)
    {
        if (mesh == null)
        {
            Debug.LogError("MeshData3D is null.");
            return;
        }

        Vector3[] vertices = mesh.Vertices;
        FacetInfo3D[] faces = mesh.SurfaceFaces;

        if (vertices == null || vertices.Length == 0)
        {
            LogFatal("3D", mesh.name, "Vertices are null or empty.");
            return;
        }

        if (faces == null || faces.Length == 0)
        {
            LogFatal("3D", mesh.name, "SurfaceFaces are null or empty.");
            return;
        }

        int nanVertexCount = 0;
        int nanNormalCount = 0;
        int invalidIndexFacetCount = 0;
        int duplicateIndexFacetCount = 0;
        int degenerateFacetCount = 0;

        Vector3 aabbMin = Vector3.zero;
        Vector3 aabbMax = Vector3.zero;
        bool hasValidVertex = false;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 v = vertices[i];

            if (!IsFinite(v))
            {
                nanVertexCount++;
                continue;
            }

            if (!hasValidVertex)
            {
                aabbMin = v;
                aabbMax = v;
                hasValidVertex = true;
            }
            else
            {
                aabbMin = Vector3.Min(aabbMin, v);
                aabbMax = Vector3.Max(aabbMax, v);
            }
        }

        for (int i = 0; i < faces.Length; i++)
        {
            FacetInfo3D face = faces[i];

            int i0 = face.V0;
            int i1 = face.V1;
            int i2 = face.V2;

            if (!IsValidIndex(i0, vertices.Length) ||
                !IsValidIndex(i1, vertices.Length) ||
                !IsValidIndex(i2, vertices.Length))
            {
                invalidIndexFacetCount++;
                continue;
            }

            if (i0 == i1 || i0 == i2 || i1 == i2)
            {
                duplicateIndexFacetCount++;
                continue;
            }

            Vector3 p0 = vertices[i0];
            Vector3 p1 = vertices[i1];
            Vector3 p2 = vertices[i2];

            if (!IsFinite(p0) || !IsFinite(p1) || !IsFinite(p2))
            {
                nanVertexCount++;
                continue;
            }

            Vector3 computedNormal = Vector3.Cross(p1 - p0, p2 - p0);

            if (computedNormal.sqrMagnitude < DEGENERATE_SQR_EPS)
            {
                degenerateFacetCount++;
            }

            if (!IsFinite(face.Normal))
            {
                nanNormalCount++;
            }
        }
        
        CheckEdgeIncidence3D(
            vertices,
            faces,
            out int uniqueEdgeCount,
            out int strictBoundaryEdgeCount,
            out int nonManifoldEdgeCount,
            out int tJunctionEdgeCandidateCount,
            out int tJunctionVertexHitCount,
            out int coveredBoundaryEdgeCount,
            out int uncoveredBoundaryEdgeCount

        );

        LogResult(
            dimension: "3D",
            meshName: mesh.name,
            vertexCount: vertices.Length,
            facetCount: faces.Length,
            aabbMin: aabbMin.ToString("F5"),
            aabbMax: aabbMax.ToString("F5"),
            nanVertexCount: nanVertexCount,
            nanNormalCount: nanNormalCount,
            invalidIndexFacetCount: invalidIndexFacetCount,
            duplicateIndexFacetCount: duplicateIndexFacetCount,
            degenerateFacetCount: degenerateFacetCount,
            incidenceName: "Edges",
            uniqueIncidenceElementCount: uniqueEdgeCount,
            strictBoundaryIncidenceElementCount: strictBoundaryEdgeCount,
            nonManifoldIncidenceElementCount: nonManifoldEdgeCount,
            tJunctionCandidateCount: tJunctionEdgeCandidateCount,
            tJunctionHitCount: tJunctionVertexHitCount,
            coveredBoundaryIncidenceElementCount: coveredBoundaryEdgeCount,
            uncoveredBoundaryIncidenceElementCount: uncoveredBoundaryEdgeCount
        );
    }
    
    // ============================================================
    // 4D
    // ============================================================

    private static void CheckMesh4D(MeshData4D mesh)
    {
        if (mesh == null)
        {
            Debug.LogError("MeshData4D is null.");
            return;
        }

        Vector4[] vertices = mesh.Vertices;
        FacetInfo4D[] faces = mesh.SurfaceFaces;

        if (vertices == null || vertices.Length == 0)
        {
            LogFatal("4D", mesh.name, "Vertices are null or empty.");
            return;
        }

        if (faces == null || faces.Length == 0)
        {
            LogFatal("4D", mesh.name, "SurfaceFaces are null or empty.");
            return;
        }

        int nanVertexCount = 0;
        int nanNormalCount = 0;
        int invalidIndexFacetCount = 0;
        int duplicateIndexFacetCount = 0;
        int degenerateFacetCount = 0;

        Vector4 aabbMin = Vector4.zero;
        Vector4 aabbMax = Vector4.zero;
        bool hasValidVertex = false;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector4 v = vertices[i];

            if (!IsFinite(v))
            {
                nanVertexCount++;
                continue;
            }

            if (!hasValidVertex)
            {
                aabbMin = v;
                aabbMax = v;
                hasValidVertex = true;
            }
            else
            {
                aabbMin = Vector4.Min(aabbMin, v);
                aabbMax = Vector4.Max(aabbMax, v);
            }
        }

        for (int i = 0; i < faces.Length; i++)
        {
            FacetInfo4D face = faces[i];

            int i0 = face.V0;
            int i1 = face.V1;
            int i2 = face.V2;
            int i3 = face.V3;

            if (!IsValidIndex(i0, vertices.Length) ||
                !IsValidIndex(i1, vertices.Length) ||
                !IsValidIndex(i2, vertices.Length) ||
                !IsValidIndex(i3, vertices.Length))
            {
                invalidIndexFacetCount++;
                continue;
            }

            if (i0 == i1 || i0 == i2 || i0 == i3 ||
                i1 == i2 || i1 == i3 ||
                i2 == i3)
            {
                duplicateIndexFacetCount++;
                continue;
            }

            Vector4 p0 = vertices[i0];
            Vector4 p1 = vertices[i1];
            Vector4 p2 = vertices[i2];
            Vector4 p3 = vertices[i3];

            if (!IsFinite(p0) || !IsFinite(p1) || !IsFinite(p2) || !IsFinite(p3))
            {
                nanVertexCount++;
                continue;
            }

            Vector4 computedNormal = GA4D.Cross4D(p1 - p0, p2 - p0, p3 - p0);

            if (computedNormal.sqrMagnitude < DEGENERATE_SQR_EPS)
            {
                degenerateFacetCount++;
            }

            if (!IsFinite(face.Normal))
            {
                nanNormalCount++;
            }

            Vector4 expectedCenter = (p0 + p1 + p2 + p3) * 0.25f;
        }

        CheckRidgeIncidence4D(
            vertices,
            faces,
            out int uniqueRidgeCount,
            out int strictBoundaryRidgeCount,
            out int nonManifoldRidgeCount,
            out int tJunctionRidgeCandidateCount,
            out int tJunctionVertexHitCount
        );

        /*
        LogResult(
            dimension: "4D",
            meshName: mesh.name,
            vertexCount: vertices.Length,
            facetCount: faces.Length,
            aabbMin: aabbMin.ToString("F5"),
            aabbMax: aabbMax.ToString("F5"),
            nanVertexCount: nanVertexCount,
            nanNormalCount: nanNormalCount,
            invalidIndexFacetCount: invalidIndexFacetCount,
            duplicateIndexFacetCount: duplicateIndexFacetCount,
            degenerateFacetCount: degenerateFacetCount,
            incidenceName: "Ridges",
            uniqueIncidenceElementCount: uniqueRidgeCount,
            strictBoundaryIncidenceElementCount: strictBoundaryRidgeCount,
            nonManifoldIncidenceElementCount: nonManifoldRidgeCount,
            tJunctionCandidateCount: tJunctionRidgeCandidateCount,
            tJunctionHitCount: tJunctionVertexHitCount

        );
        */
    }

    // ============================================================
    // 3D incidence + T-junction candidate
    // ============================================================

private static void CheckEdgeIncidence3D(
    Vector3[] vertices,
    FacetInfo3D[] faces,
    out int uniqueEdgeCount,
    out int strictBoundaryEdgeCount,
    out int nonManifoldEdgeCount,
    out int tJunctionEdgeCandidateCount,
    out int tJunctionVertexHitCount,
    out int coveredBoundaryEdgeCount,
    out int uncoveredBoundaryEdgeCount)
{
    var edgeCounts = new Dictionary<EdgeKey3D, int>();

    for (int i = 0; i < faces.Length; i++)
    {
        FacetInfo3D face = faces[i];

        int i0 = face.V0;
        int i1 = face.V1;
        int i2 = face.V2;

        if (!IsValidIndex(i0, vertices.Length) ||
            !IsValidIndex(i1, vertices.Length) ||
            !IsValidIndex(i2, vertices.Length))
            continue;

        if (i0 == i1 || i0 == i2 || i1 == i2)
            continue;

        Vector3 p0 = vertices[i0];
        Vector3 p1 = vertices[i1];
        Vector3 p2 = vertices[i2];

        if (!IsFinite(p0) || !IsFinite(p1) || !IsFinite(p2))
            continue;

        Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);

        if (n.sqrMagnitude < DEGENERATE_SQR_EPS)
            continue;

        AddEdge(edgeCounts, new EdgeKey3D(i0, i1));
        AddEdge(edgeCounts, new EdgeKey3D(i0, i2));
        AddEdge(edgeCounts, new EdgeKey3D(i1, i2));
    }

    uniqueEdgeCount = edgeCounts.Count;
    strictBoundaryEdgeCount = 0;
    nonManifoldEdgeCount = 0;
    tJunctionEdgeCandidateCount = 0;
    tJunctionVertexHitCount = 0;
    coveredBoundaryEdgeCount = 0;
    uncoveredBoundaryEdgeCount = 0;

    var uncoveredEdges = new List<EdgeDebugInfo3D>();

    foreach (var pair in edgeCounts)
    {
        EdgeKey3D edge = pair.Key;
        int count = pair.Value;

        Vector3 edgeA = vertices[edge.A];
        Vector3 edgeB = vertices[edge.B];

        if (count == 1)
        {
            strictBoundaryEdgeCount++;

            int hits = CountVerticesOnEdgeInterior3D(vertices, edge);

            bool covered =
                IsBoundaryEdgeCoveredBySubEdges3D(vertices, edge, edgeCounts) ||
                IsBoundaryEdgeContainedInAnotherEdge3D(vertices, edge, edgeCounts);

            if (covered)
            {
                coveredBoundaryEdgeCount++;
            }
            else
            {
                uncoveredBoundaryEdgeCount++;

                if (uncoveredEdges.Count < MAX_UNCOVERED_EDGE_LOG)
                {
                    uncoveredEdges.Add(
                        new EdgeDebugInfo3D(
                            edge.A,
                            edge.B,
                            edgeA,
                            edgeB
                        )
                    );
                }
            }
        }
    }

    if (uncoveredEdges.Count > 0)
    {
        string msg =
            "<color=#FFAA00><b>\n" +
            "========== UNCOVERED BOUNDARY EDGES SAMPLE ==========\n";

        for (int i = 0; i < uncoveredEdges.Count; i++)
        {
            var e = uncoveredEdges[i];

            msg +=
                $"#{i}: ({e.A}, {e.B})\n" +
                $"    A: {e.PA.ToString("F5")}\n" +
                $"    B: {e.PB.ToString("F5")}\n";
        }

        msg +=
            "=====================================================\n" +
            "</b></color>";

        Debug.LogWarning(msg);
    }
}
    private static bool IsBoundaryEdgeCoveredBySubEdges3D(
        Vector3[] vertices,
        EdgeKey3D boundaryEdge,
        Dictionary<EdgeKey3D, int> edgeCounts)
    {
        Vector3 a = vertices[boundaryEdge.A];
        Vector3 b = vertices[boundaryEdge.B];
        Vector3 ab = b - a;

        float ab2 = Vector3.Dot(ab, ab);
        if (ab2 < TJUNCTION_DIST_SQR_EPS)
            return false;

        var pointsOnSegment = new List<(int index, float t)>();

        pointsOnSegment.Add((boundaryEdge.A, 0f));
        pointsOnSegment.Add((boundaryEdge.B, 1f));

        for (int i = 0; i < vertices.Length; i++)
        {
            if (i == boundaryEdge.A || i == boundaryEdge.B)
                continue;

            Vector3 p = vertices[i];

            if (!IsFinite(p))
                continue;

            float t = Vector3.Dot(p - a, ab) / ab2;

            if (t <= BARY_EPS || t >= 1f - BARY_EPS)
                continue;

            Vector3 closest = a + t * ab;
            float distSqr = (p - closest).sqrMagnitude;

            if (distSqr <= TJUNCTION_DIST_SQR_EPS)
            {
                pointsOnSegment.Add((i, t));
            }
        }

        if (pointsOnSegment.Count <= 2)
            return false;

        pointsOnSegment.Sort((p, q) => p.t.CompareTo(q.t));

        for (int i = 0; i < pointsOnSegment.Count - 1; i++)
        {
            int aIdx = pointsOnSegment[i].index;
            int bIdx = pointsOnSegment[i + 1].index;

            if (aIdx == bIdx)
                return false;

            var subEdge = new EdgeKey3D(aIdx, bIdx);

            if (!edgeCounts.ContainsKey(subEdge))
            {
                return false;
            }
        }

        return true;
    }
    private static bool IsBoundaryEdgeContainedInAnotherEdge3D(
        Vector3[] vertices,
        EdgeKey3D boundaryEdge,
        Dictionary<EdgeKey3D, int> edgeCounts)
    {
        Vector3 a = vertices[boundaryEdge.A];
        Vector3 b = vertices[boundaryEdge.B];

        foreach (var pair in edgeCounts)
        {
            EdgeKey3D other = pair.Key;

            if (other.A == boundaryEdge.A && other.B == boundaryEdge.B)
                continue;

            Vector3 c = vertices[other.A];
            Vector3 d = vertices[other.B];

            if (IsPointOnSegment3D(a, c, d) &&
                IsPointOnSegment3D(b, c, d))
            {
                return true;
            }
        }

        return false;
    }

private static bool IsPointOnSegment3D(Vector3 p, Vector3 a, Vector3 b)
{
    Vector3 ab = b - a;
    float ab2 = Vector3.Dot(ab, ab);

    if (ab2 < TJUNCTION_DIST_SQR_EPS)
        return false;

    float t = Vector3.Dot(p - a, ab) / ab2;

    if (t < -BARY_EPS || t > 1f + BARY_EPS)
        return false;

    Vector3 closest = a + t * ab;
    return (p - closest).sqrMagnitude <= TJUNCTION_DIST_SQR_EPS;
}
    private static void AddEdge(Dictionary<EdgeKey3D, int> dict, EdgeKey3D key)
    {
        if (dict.TryGetValue(key, out int count))
            dict[key] = count + 1;
        else
            dict.Add(key, 1);
    }

    private static int CountVerticesOnEdgeInterior3D(Vector3[] vertices, EdgeKey3D edge)
    {
        Vector3 a = vertices[edge.A];
        Vector3 b = vertices[edge.B];

        int count = 0;

        for (int i = 0; i < vertices.Length; i++)
        {
            if (i == edge.A || i == edge.B)
                continue;

            if (!IsFinite(vertices[i]))
                continue;

            if (IsPointOnSegmentInterior3D(vertices[i], a, b))
                count++;
        }

        return count;
    }

    private static bool IsPointOnSegmentInterior3D(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float ab2 = Vector3.Dot(ab, ab);

        if (ab2 < TJUNCTION_DIST_SQR_EPS)
            return false;

        float t = Vector3.Dot(p - a, ab) / ab2;

        if (t <= BARY_EPS || t >= 1f - BARY_EPS)
            return false;

        Vector3 closest = a + t * ab;
        return (p - closest).sqrMagnitude <= TJUNCTION_DIST_SQR_EPS;
    }

    // ============================================================
    // 4D incidence + T-junction candidate
    // ============================================================

    private static void CheckRidgeIncidence4D(
        Vector4[] vertices,
        FacetInfo4D[] faces,
        out int uniqueRidgeCount,
        out int strictBoundaryRidgeCount,
        out int nonManifoldRidgeCount,
        out int tJunctionRidgeCandidateCount,
        out int tJunctionVertexHitCount)
    {
        var ridgeCounts = new Dictionary<RidgeKey4D, int>();

        for (int i = 0; i < faces.Length; i++)
        {
            FacetInfo4D face = faces[i];

            int i0 = face.V0;
            int i1 = face.V1;
            int i2 = face.V2;
            int i3 = face.V3;

            if (!IsValidIndex(i0, vertices.Length) ||
                !IsValidIndex(i1, vertices.Length) ||
                !IsValidIndex(i2, vertices.Length) ||
                !IsValidIndex(i3, vertices.Length))
                continue;

            if (i0 == i1 || i0 == i2 || i0 == i3 ||
                i1 == i2 || i1 == i3 ||
                i2 == i3)
                continue;

            Vector4 p0 = vertices[i0];
            Vector4 p1 = vertices[i1];
            Vector4 p2 = vertices[i2];
            Vector4 p3 = vertices[i3];

            if (!IsFinite(p0) || !IsFinite(p1) || !IsFinite(p2) || !IsFinite(p3))
                continue;

            Vector4 n = GA4D.Cross4D(p1 - p0, p2 - p0, p3 - p0);
            if (n.sqrMagnitude < DEGENERATE_SQR_EPS)
                continue;

            AddRidge(ridgeCounts, new RidgeKey4D(i0, i1, i2));
            AddRidge(ridgeCounts, new RidgeKey4D(i0, i1, i3));
            AddRidge(ridgeCounts, new RidgeKey4D(i0, i2, i3));
            AddRidge(ridgeCounts, new RidgeKey4D(i1, i2, i3));
        }

        uniqueRidgeCount = ridgeCounts.Count;
        strictBoundaryRidgeCount = 0;
        nonManifoldRidgeCount = 0;
        tJunctionRidgeCandidateCount = 0;
        tJunctionVertexHitCount = 0;

        foreach (var pair in ridgeCounts)
        {
            RidgeKey4D ridge = pair.Key;
            int count = pair.Value;

            if (count == 1)
            {
                strictBoundaryRidgeCount++;

                int hits = CountVerticesOnTriangleInterior4D(vertices, ridge);
                if (hits > 0)
                {
                    tJunctionRidgeCandidateCount++;
                    tJunctionVertexHitCount += hits;
                }
            }
            else if (count > 2)
            {
                nonManifoldRidgeCount++;
            }
        }
    }

    private static void AddRidge(Dictionary<RidgeKey4D, int> dict, RidgeKey4D key)
    {
        if (dict.TryGetValue(key, out int count))
            dict[key] = count + 1;
        else
            dict.Add(key, 1);
    }

    private static int CountVerticesOnTriangleInterior4D(Vector4[] vertices, RidgeKey4D ridge)
    {
        Vector4 a = vertices[ridge.A];
        Vector4 b = vertices[ridge.B];
        Vector4 c = vertices[ridge.C];

        int count = 0;

        for (int i = 0; i < vertices.Length; i++)
        {
            if (i == ridge.A || i == ridge.B || i == ridge.C)
                continue;

            if (!IsFinite(vertices[i]))
                continue;

            if (IsPointInsideTriangle4D(vertices[i], a, b, c))
                count++;
        }

        return count;
    }

    private static bool IsPointInsideTriangle4D(Vector4 p, Vector4 a, Vector4 b, Vector4 c)
    {
        Vector4 v0 = b - a;
        Vector4 v1 = c - a;
        Vector4 v2 = p - a;

        float d00 = Vector4.Dot(v0, v0);
        float d01 = Vector4.Dot(v0, v1);
        float d11 = Vector4.Dot(v1, v1);
        float d20 = Vector4.Dot(v2, v0);
        float d21 = Vector4.Dot(v2, v1);

        float denom = d00 * d11 - d01 * d01;
        if (Mathf.Abs(denom) < TJUNCTION_DIST_SQR_EPS)
            return false;

        float invDenom = 1f / denom;
        float v = (d11 * d20 - d01 * d21) * invDenom;
        float w = (d00 * d21 - d01 * d20) * invDenom;
        float u = 1f - v - w;

        if (u <= BARY_EPS || v <= BARY_EPS || w <= BARY_EPS)
            return false;

        if (u >= 1f - BARY_EPS || v >= 1f - BARY_EPS || w >= 1f - BARY_EPS)
            return false;

        Vector4 closest = a + v * v0 + w * v1;
        float distSqr = (p - closest).sqrMagnitude;

        return distSqr <= TJUNCTION_DIST_SQR_EPS;
    }
    private const int MAX_UNCOVERED_EDGE_LOG = 20;

    private struct EdgeDebugInfo3D
    {
        public int A;
        public int B;
        public Vector3 PA;
        public Vector3 PB;

        public EdgeDebugInfo3D(int a, int b, Vector3 pa, Vector3 pb)
        {
            A = a;
            B = b;
            PA = pa;
            PB = pb;
        }
    }
    // ============================================================
    // Helpers
    // ============================================================

    private static bool IsValidIndex(int index, int vertexCount)
    {
        return index >= 0 && index < vertexCount;
    }

    private static bool IsFinite(Vector3 v)
    {
        return IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);
    }

    private static bool IsFinite(Vector4 v)
    {
        return IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z) && IsFinite(v.w);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static void LogFatal(string dimension, string meshName, string message)
    {
        Debug.LogError(
            $"<color=#FF4444><b>\n" +
            $"==================== MESH INTEGRITY CHECK ====================\n" +
            $"Status: FAIL\n" +
            $"Dimension: {dimension}\n" +
            $"Mesh: {meshName}\n" +
            $"Error: {message}\n" +
            $"==============================================================\n" +
            $"</b></color>"
        );
    }

    private static void LogResult(
        string dimension,
        string meshName,
        int vertexCount,
        int facetCount,
        string aabbMin,
        string aabbMax,
        int nanVertexCount,
        int nanNormalCount,
        int invalidIndexFacetCount,
        int duplicateIndexFacetCount,
        int degenerateFacetCount,
        string incidenceName,
        int uniqueIncidenceElementCount,
        int strictBoundaryIncidenceElementCount,
        int nonManifoldIncidenceElementCount,
        int tJunctionCandidateCount,
        int tJunctionHitCount,
        int coveredBoundaryIncidenceElementCount,
        int uncoveredBoundaryIncidenceElementCount)
    {
        int structuralErrorCount =
            nanVertexCount +
            nanNormalCount +
            invalidIndexFacetCount +
            duplicateIndexFacetCount +
            degenerateFacetCount;

        int topologyWarningCount =
            strictBoundaryIncidenceElementCount +
            nonManifoldIncidenceElementCount +
            tJunctionCandidateCount;

        string status =
            structuralErrorCount == 0 && topologyWarningCount == 0
                ? "PASS"
                : "WARNING";

        string color =
            structuralErrorCount == 0 && topologyWarningCount == 0
                ? "#00FF88"
                : "#FFAA00";

        Debug.LogWarning(
            $"<color={color}><b>\n" +
            $"==================== MESH INTEGRITY CHECK ====================\n" +
            $"Status: {status}\n" +
            $"Dimension: {dimension}\n" +
            $"Mesh: {meshName}\n" +
            $"--------------------------------------------------------------\n" +
            $"Vertex count:                  {vertexCount}\n" +
            $"Facet count:                   {facetCount}\n" +
            $"AABB min:                      {aabbMin}\n" +
            $"AABB max:                      {aabbMax}\n" +
            $"--------------------------------------------------------------\n" +
            $"NaN / Infinity vertices:       {nanVertexCount}\n" +
            $"NaN / Infinity normals:        {nanNormalCount}\n" +
            $"Invalid index facets:          {invalidIndexFacetCount}\n" +
            $"Duplicate-index facets:        {duplicateIndexFacetCount}\n" +
            $"Degenerate facets:             {degenerateFacetCount}\n" +
            $"--------------------------------------------------------------\n" +
            $"{incidenceName} total:                  {uniqueIncidenceElementCount}\n" +
            $"Strict Boundary {incidenceName}:        {strictBoundaryIncidenceElementCount}\n" +
            $"Covered Boundary {incidenceName}:       {coveredBoundaryIncidenceElementCount}\n" +
            $"Uncovered Boundary {incidenceName}:     {uncoveredBoundaryIncidenceElementCount}\n" +
            $"Non-manifold {incidenceName}:           {nonManifoldIncidenceElementCount}\n" +
            $"T-junction candidate {incidenceName}:   {tJunctionCandidateCount}\n"+
            $"==============================================================\n" +
            $"</b></color>"
        );
    }
}
#endif