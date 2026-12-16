#if UNITY_EDITOR
using Geometry3D;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class EdgeSet3DGizmoRenderer : MonoBehaviour
{
    [Header("Source")]
    public EdgeSet3D EdgeSet;

    [Header("Visibility")]
    public bool DrawEdges = true;
    public bool DrawEndPoints = true;
    public bool DrawLabels = false;
    public bool DrawAlwaysOnTop = true;

    [Header("Appearance")]
    public Color EdgeColor = new Color(1f, 0.05f, 0f, 1f);
    public Color EndPointColor = Color.yellow;
    public float EdgeWidthPx = 6.0f;
    public float PointRadius = 0.035f;

    [Header("Transform")]
    public bool UseTransform = false;

    private void OnDrawGizmos()
    {
        if (!DrawEdges)
            return;

        if (EdgeSet == null || EdgeSet.Edges == null)
            return;

        CompareFunction oldZTest = Handles.zTest;

        Handles.zTest = DrawAlwaysOnTop
            ? CompareFunction.Always
            : CompareFunction.LessEqual;

        for (int i = 0; i < EdgeSet.Edges.Length; i++)
        {
            EdgeRecord3D edge = EdgeSet.Edges[i];

            Vector3 a = edge.A;
            Vector3 b = edge.B;

            if (UseTransform)
            {
                a = transform.TransformPoint(a);
                b = transform.TransformPoint(b);
            }

            DrawThickEdge(a, b);

            if (DrawEndPoints)
            {
                DrawSphereHandle(a, EndPointColor, PointRadius);
                DrawSphereHandle(b, EndPointColor, PointRadius);
            }

            if (DrawLabels)
            {
                Vector3 center = (a + b) * 0.5f;
                Handles.color = Color.white;
                Handles.Label(center, string.IsNullOrEmpty(edge.Label) ? $"Edge {i}" : edge.Label);
            }
        }

        Handles.zTest = oldZTest;
    }

    private void DrawThickEdge(Vector3 a, Vector3 b)
    {
        Handles.color = EdgeColor;

        // Main anti-aliased thick line
        Handles.DrawAAPolyLine(EdgeWidthPx, a, b);

        // Optional glow-like overlay
        Color glowColor = EdgeColor;
        glowColor.a = 0.25f;
        Handles.color = glowColor;
        Handles.DrawAAPolyLine(EdgeWidthPx * 2.2f, a, b);
    }

    private static void DrawSphereHandle(Vector3 position, Color color, float radius)
    {
        Handles.color = color;

        float size = HandleUtility.GetHandleSize(position) * radius;

        Handles.SphereHandleCap(
            controlID: 0,
            position: position,
            rotation: Quaternion.identity,
            size: size,
            eventType: EventType.Repaint
        );
    }
}
#endif