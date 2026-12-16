using Core;
using UnityEditor;
using UnityEngine;

public class MeshGenerator
{
    //Enter the vertex coordinates here
    private static MeshData3D Generate3DMeshData(Vector3[] sourceVertices)
    {
        if (sourceVertices == null || sourceVertices.Length == 0) return null;

        Debug.Log("Generating 3D Convex Hull from hardcoded vertices...");

        BuildConvexMesh3D convexDefine4D = new BuildConvexMesh3D();
        FacetInfo3D[] faces = convexDefine4D.GenerateConvex(sourceVertices);
        
        MeshData3D data = ScriptableObject.CreateInstance<MeshData3D>();
        
        data.Vertices = sourceVertices;
        data.SurfaceFaces = faces;

        return data;
    }
    private static MeshData4D Generate4DMeshData(Vector4[] sourceVertices)
    {

        if (sourceVertices == null || sourceVertices.Length == 0) return null;

        Debug.Log("Generating 4D Convex Hull from hardcoded vertices...");

        BuildConvexMesh4D convexDefine4D = new BuildConvexMesh4D();
        FacetInfo4D[] faces = convexDefine4D.GenerateConvex(sourceVertices);
        
        MeshData4D data = ScriptableObject.CreateInstance<MeshData4D>();
        
        data.Vertices = sourceVertices;
        data.SurfaceFaces = faces;

        return data;
    }




    [MenuItem("Tools/Generate 3D Convex Mesh/Cube")]
    private static void Generate3DCube()
    {
        Vector3[] sourceVertices = new Vector3[]{
            new Vector3(+1, +1, +1),
            new Vector3(+1, +1, -1),
            new Vector3(+1, -1, +1),
            new Vector3(+1, -1, -1),
            new Vector3(-1, +1, +1),
            new Vector3(-1, +1, -1),
            new Vector3(-1, -1, +1),
            new Vector3(-1, -1, -1)
        };

        MeshData3D data = Generate3DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 3D Convex Mesh Data as Asset", 
            "Cube3D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject3D(data, path);
    }

    [MenuItem("Tools/Generate 3D Convex Mesh/Tetra")]
    private static void Generate3DTetra()
    {
        Vector3[] sourceVertices = new Vector3[]{
            new Vector3(+1, +1, +1),
            new Vector3(+1, -1, -1),
            new Vector3(-1, +1, -1),
            new Vector3(-1, -1, +1),
        };

        MeshData3D data = Generate3DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 3D Convex Mesh Data as Asset", 
            "Tetra3D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject3D(data, path);
    }

    [MenuItem("Tools/Generate 3D Convex Mesh/Pole")]
    private static void Generate3DPole()
    {
        Vector3[] sourceVertices = new Vector3[]{
            new Vector3( 0.3f,  0.3f,  2f),
            new Vector3( 0.3f,  0.3f, -2f),
            new Vector3( 0.3f, -0.3f,  2f),
            new Vector3( 0.3f, -0.3f, -2f),
            new Vector3(-0.3f,  0.3f,  2f),
            new Vector3(-0.3f,  0.3f, -2f),
            new Vector3(-0.3f, -0.3f,  2f),
            new Vector3(-0.3f, -0.3f, -2f)
        };

        MeshData3D data = Generate3DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 3D Convex Mesh Data as Asset", 
            "Pole3D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject3D(data, path);
    }

    [MenuItem("Tools/Generate 3D Convex Mesh/Random")]
    private static void Generate3DRandom()
    {
        Vector3[] sourceVertices = new Vector3[]{
            new Vector3(1, -1, 1),
            new Vector3(-1, -1, 1),
            new Vector3(-1, -1, -1),
            new Vector3(1, -1, -1),
            new Vector3(1, 1, 1),
            new Vector3(-1, 1, 1),
            new Vector3(-1, 1, -1),
            new Vector3(1, 1, -1),
            new Vector3(1.2f, -0.8f, 0.5f),
            new Vector3(-0.8f, -1.2f, -0.5f),
            new Vector3(-1.5f, -0.5f, -1.2f),
            new Vector3(0.5f, -1.5f, 0.8f),
            new Vector3(0.8f, 1.5f, -1.0f),
            new Vector3(-1.2f, 0.5f, 1.5f),
            new Vector3(-0.5f, 1.2f, -1.5f),
            new Vector3(1.5f, 0.8f, 0.2f)
        };

        MeshData3D data = Generate3DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 3D Convex Mesh Data as Asset", 
            "Random3D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject3D(data, path);
    }


    
    [MenuItem("Tools/Generate 4D Convex Mesh/Cube")]
    private static void Generate4DCube()
    {
        Vector4[] sourceVertices = new Vector4[]{
            new Vector4( 1,  1,  1,  1),
            new Vector4( 1,  1,  1, -1),
            new Vector4( 1,  1, -1,  1),
            new Vector4( 1,  1, -1, -1),
            new Vector4( 1, -1,  1,  1),
            new Vector4( 1, -1,  1, -1),
            new Vector4( 1, -1, -1,  1),
            new Vector4( 1, -1, -1, -1),
            new Vector4(-1,  1,  1,  1),
            new Vector4(-1,  1,  1, -1),
            new Vector4(-1,  1, -1,  1),
            new Vector4(-1,  1, -1, -1),
            new Vector4(-1, -1,  1,  1),
            new Vector4(-1, -1,  1, -1),
            new Vector4(-1, -1, -1,  1),
            new Vector4(-1, -1, -1, -1)
        };
        MeshData4D data = Generate4DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 4D Convex Mesh Data as Asset", 
            "Cube4D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject4D(data, path);
    }
    [MenuItem("Tools/Generate 4D Convex Mesh/Pole")]
    private static void Generate4DPole()
    {
        Vector4[] sourceVertices = new Vector4[]{
            new Vector4( 0.3f,  0.3f,  2,  0.3f),
            new Vector4( 0.3f,  0.3f,  2, -0.3f),
            new Vector4( 0.3f,  0.3f, -2,  0.3f),
            new Vector4( 0.3f,  0.3f, -2, -0.3f),
            new Vector4( 0.3f, -0.3f,  2,  0.3f),
            new Vector4( 0.3f, -0.3f,  2, -0.3f),
            new Vector4( 0.3f, -0.3f, -2,  0.3f),
            new Vector4( 0.3f, -0.3f, -2, -0.3f),
            new Vector4(-0.3f,  0.3f,  2,  0.3f),
            new Vector4(-0.3f,  0.3f,  2, -0.3f),
            new Vector4(-0.3f,  0.3f, -2,  0.3f),
            new Vector4(-0.3f,  0.3f, -2, -0.3f),
            new Vector4(-0.3f, -0.3f,  2,  0.3f),
            new Vector4(-0.3f, -0.3f,  2, -0.3f),
            new Vector4(-0.3f, -0.3f, -2,  0.3f),
            new Vector4(-0.3f, -0.3f, -2, -0.3f)
        };
        MeshData4D data = Generate4DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 4D Convex Mesh Data as Asset", 
            "Pole4D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject4D(data, path);
    }

    [MenuItem("Tools/Generate 4D Convex Mesh/Random")]
    private static void Generate4DRandom()
    {
        Vector4[] sourceVertices = new Vector4[]{
            new Vector4(1, -1, 1, 1.5f),
            new Vector4(-1, -1, 1, 1.2f),
            new Vector4(-1, -1, -1, 0.8f),
            new Vector4(1, -1, -1, 0.5f),
            new Vector4(1, 1, 1, 0.2f),
            new Vector4(-1, 1, 1, -0.2f),
            new Vector4(-1, 1, -1, -0.5f),
            new Vector4(1, 1, -1, -0.8f),
            new Vector4(1.2f, -0.8f, 0.5f, -1.2f),
            new Vector4(-0.8f, -1.2f, -0.5f, -1.5f),
            new Vector4(-1.5f, -0.5f, -1.2f, 1.0f),
            new Vector4(0.5f, -1.5f, 0.8f, 0.0f),
            new Vector4(0.8f, 1.5f, -1.0f, -1.0f),
            new Vector4(-1.2f, 0.5f, 1.5f, 0.7f),
            new Vector4(-0.5f, 1.2f, -1.5f, -0.3f),
            new Vector4(1.5f, 0.8f, 0.2f, 1.3f)
        };
        MeshData4D data = Generate4DMeshData(sourceVertices);
        string path = EditorUtility.SaveFilePanelInProject(
            "Generate 4D Convex Mesh Data as Asset", 
            "Random4D", 
            "asset", 
            ""
        );

        SaveAsScriptableObject4D(data, path);
    }

    private static void SaveAsScriptableObject3D(MeshData3D data, string path)
    {
        if (data == null) return;

        if (!string.IsNullOrEmpty(path))
        {
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"3D Convex data generated to: {path}");
        }
        else
        {
            Object.DestroyImmediate(data);
        }
    }

    private static void SaveAsScriptableObject4D(MeshData4D data, string path)
    {
        if (data == null) return;

        if (!string.IsNullOrEmpty(path))
        {
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"4D Convex data generated to: {path}");
        }
        else
        {
            Object.DestroyImmediate(data);
        }
    }
}
