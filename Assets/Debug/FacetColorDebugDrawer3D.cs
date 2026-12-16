using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Core;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class FacetColorDebugDrawer3D : MonoBehaviour
{
    private enum FaceRenderMode
    {
        PerFacetColor,
        SingleMaterial
    }

    [Header("Source")]
    [SerializeField] private MeshData3D meshData;

    [Header("Visibility")]
    [SerializeField] private bool showColoredFaces = true;
    [SerializeField] private bool showFacetEdges = true;

    [Header("Face Render Mode")]
    [SerializeField] private FaceRenderMode faceRenderMode = FaceRenderMode.PerFacetColor;

    [Header("Single Material Mode")]
    [SerializeField] private Material normalMaterial;
    [SerializeField] private Color fallbackNormalColor = new Color(0.75f, 0.75f, 0.75f, 1f);

    [Header("Per Facet Visibility")]
    [SerializeField] private bool autoSyncFacetVisibility = true;
    [SerializeField] private List<bool> facetVisible = new();

    [Header("Face Appearance")]
    [SerializeField] private bool useDeterministicRandomColors = true;

    [Header("Edge Appearance")]
    [SerializeField] private float edgeWidthPx = 6.0f;
    [SerializeField] private bool drawEdgesAlwaysOnTop = true;
    [SerializeField] private bool usePaleFacetEdgeColor = true;
    [Range(0f, 1f)]
    [SerializeField] private float edgePaleAmount = 0.55f;
    [Range(0f, 1f)]
    [SerializeField] private float edgeAlpha = 1.0f;
    [SerializeField] private bool drawEdgeGlow = true;
    [SerializeField] private float edgeGlowWidthMultiplier = 2.2f;
    [Range(0f, 1f)]
    [SerializeField] private float edgeGlowAlpha = 0.22f;
    [SerializeField] private Color overrideEdgeColor = Color.white;
    [SerializeField] private bool useOverrideEdgeColor = false;

    [Header("Debug Object")]
    [SerializeField] private string childObjectName = "_FacetColorDebugMesh";

    private GameObject debugObject;
    private MeshFilter debugMeshFilter;
    private MeshRenderer debugMeshRenderer;
    private Mesh debugMesh;

    private readonly List<Material> generatedMaterials = new();

    private void OnEnable()
    {
        SyncFacetVisibilityList();
        RebuildDebugMesh();
    }

    private void OnDisable()
    {
        ClearDebugObject();
    }

    private void OnDestroy()
    {
        ClearDebugObject();
    }

    private void OnValidate()
    {
        if (autoSyncFacetVisibility)
        {
            SyncFacetVisibilityList();
        }

        RebuildDebugMesh();
    }

    [ContextMenu("Rebuild Debug Mesh")]
    private void RebuildDebugMesh()
    {
        if (!showColoredFaces)
        {
            ClearDebugObject();
            return;
        }

        if (meshData == null || meshData.Vertices == null || meshData.SurfaceFaces == null)
        {
            ClearDebugObject();
            return;
        }

        EnsureDebugObject();
        ClearGeneratedMaterials();

        Vector3[] sourceVertices = meshData.Vertices;
        FacetInfo3D[] sourceFaces = meshData.SurfaceFaces;

        List<Vector3> vertices = new();

        if (debugMesh != null)
        {
            if (Application.isPlaying)
                Destroy(debugMesh);
            else
                DestroyImmediate(debugMesh);

            debugMesh = null;
        }

        debugMesh = new Mesh
        {
            name = "Facet Debug Mesh"
        };

        if (faceRenderMode == FaceRenderMode.SingleMaterial)
        {
            BuildSingleMaterialMesh(sourceVertices, sourceFaces, vertices);
        }
        else
        {
            BuildPerFacetColorMesh(sourceVertices, sourceFaces, vertices);
        }

        debugMesh.RecalculateBounds();
        debugMesh.RecalculateNormals();

        debugMeshFilter.sharedMesh = debugMesh;
        debugObject.SetActive(showColoredFaces);
    }

    private void BuildSingleMaterialMesh(
        Vector3[] sourceVertices,
        FacetInfo3D[] sourceFaces,
        List<Vector3> vertices)
    {
        List<int> triangles = new();

        for (int i = 0; i < sourceFaces.Length; i++)
        {
            if (!IsFacetVisible(i))
                continue;

            FacetInfo3D face = sourceFaces[i];

            if (!IsValidIndex(face.V0, sourceVertices.Length) ||
                !IsValidIndex(face.V1, sourceVertices.Length) ||
                !IsValidIndex(face.V2, sourceVertices.Length))
            {
                continue;
            }

            Vector3 p0 = sourceVertices[face.V0];
            Vector3 p1 = sourceVertices[face.V1];
            Vector3 p2 = sourceVertices[face.V2];

            GetCorrectWinding(
                p0,
                p1,
                p2,
                face.Normal,
                out Vector3 w0,
                out Vector3 w1,
                out Vector3 w2
            );

            int baseIndex = vertices.Count;

            vertices.Add(w0);
            vertices.Add(w1);
            vertices.Add(w2);

            triangles.Add(baseIndex);
            triangles.Add(baseIndex + 1);
            triangles.Add(baseIndex + 2);
        }

        debugMesh.SetVertices(vertices);
        debugMesh.subMeshCount = 1;
        debugMesh.SetTriangles(triangles, 0);

        Material mat = normalMaterial != null
            ? normalMaterial
            : CreateNormalFallbackMaterial();

        debugMeshRenderer.sharedMaterials = new[] { mat };
    }

    private void BuildPerFacetColorMesh(
        Vector3[] sourceVertices,
        FacetInfo3D[] sourceFaces,
        List<Vector3> vertices)
    {
        List<int[]> submeshTriangles = new();
        List<Material> materials = new();

        for (int i = 0; i < sourceFaces.Length; i++)
        {
            if (!IsFacetVisible(i))
                continue;

            FacetInfo3D face = sourceFaces[i];

            if (!IsValidIndex(face.V0, sourceVertices.Length) ||
                !IsValidIndex(face.V1, sourceVertices.Length) ||
                !IsValidIndex(face.V2, sourceVertices.Length))
            {
                continue;
            }

            Vector3 p0 = sourceVertices[face.V0];
            Vector3 p1 = sourceVertices[face.V1];
            Vector3 p2 = sourceVertices[face.V2];

            GetCorrectWinding(
                p0,
                p1,
                p2,
                face.Normal,
                out Vector3 w0,
                out Vector3 w1,
                out Vector3 w2
            );

            int baseIndex = vertices.Count;

            vertices.Add(w0);
            vertices.Add(w1);
            vertices.Add(w2);

            submeshTriangles.Add(new[]
            {
                baseIndex,
                baseIndex + 1,
                baseIndex + 2
            });

            Material mat = CreateFacetMaterial(GetFacetColor(i));
            materials.Add(mat);
            generatedMaterials.Add(mat);
        }

        debugMesh.SetVertices(vertices);
        debugMesh.subMeshCount = submeshTriangles.Count;

        for (int i = 0; i < submeshTriangles.Count; i++)
        {
            debugMesh.SetTriangles(submeshTriangles[i], i);
        }

        debugMeshRenderer.sharedMaterials = materials.ToArray();
    }

    private static void GetCorrectWinding(
        Vector3 p0,
        Vector3 p1,
        Vector3 p2,
        Vector3 facetNormal,
        out Vector3 w0,
        out Vector3 w1,
        out Vector3 w2)
    {
        Vector3 tempNormal = Vector3.Cross(p0 - p1, p0 - p2);

        if (Vector3.Dot(tempNormal, facetNormal) > 0f)
        {
            w0 = p0;
            w1 = p1;
            w2 = p2;
        }
        else
        {
            w0 = p0;
            w1 = p2;
            w2 = p1;
        }
    }

    [ContextMenu("Sync Facet Visibility List")]
    private void SyncFacetVisibilityList()
    {
        int count = GetFacetCount();

        while (facetVisible.Count < count)
        {
            facetVisible.Add(true);
        }

        while (facetVisible.Count > count)
        {
            facetVisible.RemoveAt(facetVisible.Count - 1);
        }
    }

    [ContextMenu("Show All Facets")]
    private void ShowAllFacets()
    {
        SyncFacetVisibilityList();

        for (int i = 0; i < facetVisible.Count; i++)
        {
            facetVisible[i] = true;
        }

        RebuildDebugMesh();
    }

    [ContextMenu("Hide All Facets")]
    private void HideAllFacets()
    {
        SyncFacetVisibilityList();

        for (int i = 0; i < facetVisible.Count; i++)
        {
            facetVisible[i] = false;
        }

        RebuildDebugMesh();
    }

    [ContextMenu("Invert Facet Visibility")]
    private void InvertFacetVisibility()
    {
        SyncFacetVisibilityList();

        for (int i = 0; i < facetVisible.Count; i++)
        {
            facetVisible[i] = !facetVisible[i];
        }

        RebuildDebugMesh();
    }

    private void EnsureDebugObject()
    {
        if (debugObject != null)
            return;

        Transform existing = transform.Find(childObjectName);

        if (existing != null)
        {
            debugObject = existing.gameObject;
        }
        else
        {
            debugObject = new GameObject(childObjectName);
            debugObject.transform.SetParent(transform, false);
            debugObject.transform.localPosition = Vector3.zero;
            debugObject.transform.localRotation = Quaternion.identity;
            debugObject.transform.localScale = Vector3.one;
        }

        debugMeshFilter = debugObject.GetComponent<MeshFilter>();
        if (debugMeshFilter == null)
            debugMeshFilter = debugObject.AddComponent<MeshFilter>();

        debugMeshRenderer = debugObject.GetComponent<MeshRenderer>();
        if (debugMeshRenderer == null)
            debugMeshRenderer = debugObject.AddComponent<MeshRenderer>();

        debugMeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        debugMeshRenderer.receiveShadows = false;
    }

    private void ClearDebugObject()
    {
        ClearGeneratedMaterials();

        if (debugMesh != null)
        {
            if (Application.isPlaying)
                Destroy(debugMesh);
            else
                DestroyImmediate(debugMesh);

            debugMesh = null;
        }

        if (debugObject != null)
        {
            if (Application.isPlaying)
                Destroy(debugObject);
            else
                DestroyImmediate(debugObject);

            debugObject = null;
            debugMeshFilter = null;
            debugMeshRenderer = null;
        }
    }

    private void ClearGeneratedMaterials()
    {
        for (int i = 0; i < generatedMaterials.Count; i++)
        {
            if (generatedMaterials[i] == null)
                continue;

            if (Application.isPlaying)
                Destroy(generatedMaterials[i]);
            else
                DestroyImmediate(generatedMaterials[i]);
        }

        generatedMaterials.Clear();
    }

    private Material CreateFacetMaterial(Color color)
    {
        Shader shader = Shader.Find("Unlit/Color");

        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader)
        {
            color = color,
            name = "FacetDebugMat"
        };

        mat.renderQueue = -1;

        return mat;
    }

    private Material CreateNormalFallbackMaterial()
    {
        Shader shader = Shader.Find("Unlit/Color");

        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader)
        {
            color = fallbackNormalColor,
            name = "FacetNormalFallbackMat"
        };

        generatedMaterials.Add(mat);
        return mat;
    }

    private int GetFacetCount()
    {
        if (meshData == null || meshData.SurfaceFaces == null)
            return 0;

        return meshData.SurfaceFaces.Length;
    }

    private bool IsFacetVisible(int index)
    {
        if (index < 0)
            return false;

        if (index >= facetVisible.Count)
            return true;

        return facetVisible[index];
    }

    private static bool IsValidIndex(int index, int length)
    {
        return index >= 0 && index < length;
    }

    private Color GetFacetColor(int index)
    {
        if (!useDeterministicRandomColors)
            return GetPaletteColor(index);

        int hash = index;
        hash = (hash ^ 61) ^ (hash >> 16);
        hash += hash << 3;
        hash ^= hash >> 4;
        hash *= 0x27d4eb2d;
        hash ^= hash >> 15;

        float h = Mathf.Abs(hash % 1000) / 1000f;
        float s = 0.75f;
        float v = 1.00f;

        return Color.HSVToRGB(h, s, v);
    }

    private Color GetEdgeColor(int facetIndex)
    {
        Color baseColor;

        if (useOverrideEdgeColor)
        {
            baseColor = overrideEdgeColor;
        }
        else if (faceRenderMode == FaceRenderMode.PerFacetColor)
        {
            baseColor = GetFacetColor(facetIndex);
        }
        else
        {
            baseColor = normalMaterial != null
                ? normalMaterial.color
                : fallbackNormalColor;
        }

        if (usePaleFacetEdgeColor)
        {
            baseColor = Color.Lerp(baseColor, Color.white, edgePaleAmount);
        }

        baseColor.a = edgeAlpha;
        return baseColor;
    }

    private static Color GetPaletteColor(int index)
    {
        Color[] palette =
        {
            new Color(0.00f, 1.00f, 0.00f),
            new Color(1.00f, 0.55f, 0.00f),
            new Color(0.00f, 0.75f, 1.00f),
            new Color(1.00f, 0.00f, 1.00f),
            new Color(1.00f, 1.00f, 0.00f),
            new Color(0.55f, 1.00f, 0.55f),
            new Color(1.00f, 0.30f, 0.30f),
            new Color(0.65f, 0.45f, 1.00f),
            new Color(0.35f, 1.00f, 0.85f),
            new Color(1.00f, 0.85f, 0.35f),
            new Color(0.90f, 0.45f, 0.95f),
            new Color(0.45f, 0.95f, 0.45f),
        };

        return palette[index % palette.Length];
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!showFacetEdges)
            return;

        if (meshData == null || meshData.Vertices == null || meshData.SurfaceFaces == null)
            return;

        if (autoSyncFacetVisibility && facetVisible.Count != meshData.SurfaceFaces.Length)
        {
            SyncFacetVisibilityList();
        }

        CompareFunction oldZTest = Handles.zTest;

        Handles.zTest = drawEdgesAlwaysOnTop
            ? CompareFunction.Always
            : CompareFunction.LessEqual;

        Vector3[] vertices = meshData.Vertices;
        FacetInfo3D[] faces = meshData.SurfaceFaces;

        for (int i = 0; i < faces.Length; i++)
        {
            if (!IsFacetVisible(i))
                continue;

            FacetInfo3D face = faces[i];

            if (!IsValidIndex(face.V0, vertices.Length) ||
                !IsValidIndex(face.V1, vertices.Length) ||
                !IsValidIndex(face.V2, vertices.Length))
            {
                continue;
            }

            Vector3 p0 = vertices[face.V0];
            Vector3 p1 = vertices[face.V1];
            Vector3 p2 = vertices[face.V2];

            GetCorrectWinding(
                p0,
                p1,
                p2,
                face.Normal,
                out Vector3 w0,
                out Vector3 w1,
                out Vector3 w2
            );

            w0 = transform.TransformPoint(w0);
            w1 = transform.TransformPoint(w1);
            w2 = transform.TransformPoint(w2);

            Color edgeColor = GetEdgeColor(i);

            if (drawEdgeGlow)
            {
                Color glowColor = edgeColor;
                glowColor.a = edgeGlowAlpha;

                Handles.color = glowColor;
                Handles.DrawAAPolyLine(edgeWidthPx * edgeGlowWidthMultiplier, w0, w1);
                Handles.DrawAAPolyLine(edgeWidthPx * edgeGlowWidthMultiplier, w1, w2);
                Handles.DrawAAPolyLine(edgeWidthPx * edgeGlowWidthMultiplier, w2, w0);
            }

            Handles.color = edgeColor;
            Handles.DrawAAPolyLine(edgeWidthPx, w0, w1);
            Handles.DrawAAPolyLine(edgeWidthPx, w1, w2);
            Handles.DrawAAPolyLine(edgeWidthPx, w2, w0);
        }

        Handles.zTest = oldZTest;
    }
#endif
}