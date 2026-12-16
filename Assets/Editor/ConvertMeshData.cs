#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Core;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

public static class MeshDataConverter
{
    private const string MenuRoot = "Assets/Mesh Data/";
    private const string AssetToJsonMenu =MenuRoot + "ScriptableObject to JSON";
    private const string JsonToAssetMenu = MenuRoot + "JSON to ScriptableObject";
    private const string AssetToPlexMenu =MenuRoot + "ScriptableObject to Plex";
    private const string PlexToAssetMenu =MenuRoot + "Plex to ScriptableObject";
    private const string JsonToPlexMenu =MenuRoot + "JSON to Plex";
    private const string PlexToJsonMenu =MenuRoot + "Plex to JSON";

    // =====================================================================
    // ScriptableObject -> JSON
    // =====================================================================

    [MenuItem(AssetToJsonMenu, false, 10)]
    private static void ConvertAssetToJson()
    {
        try
        {
            UnityEngine.Object selectedObject =
                Selection.activeObject;

            PlexData plexData =
                MeshDataPlexConverter.FromAsset(
                    selectedObject
                );

            string json =
                PlexJsonConverter.ToJson(plexData);

            string sourcePath =
                AssetDatabase.GetAssetPath(selectedObject);

            string outputPath =
                EditorUtility.SaveFilePanel(
                    "Save mesh JSON",
                    GetDirectory(sourcePath),
                    selectedObject.name + ".json",
                    "json"
                );

            if (string.IsNullOrEmpty(outputPath))
            {
                return;
            }

            File.WriteAllText(
                outputPath,
                json,
                new UTF8Encoding(false)
            );

            RefreshIfInsideAssets(outputPath);

            Debug.Log(
                $"<color=green>Converted ScriptableObject " +
                $"to JSON:</color>\n{outputPath}"
            );
        }
        catch (Exception exception)
        {
            ShowError(
                "ScriptableObject to JSON",
                exception
            );
        }
    }

    [MenuItem(AssetToJsonMenu, true)]
    private static bool ValidateConvertAssetToJson()
    {
        return IsMeshDataAsset(
            Selection.activeObject
        );
    }

    // =====================================================================
    // JSON -> ScriptableObject
    // =====================================================================

    [MenuItem(JsonToAssetMenu, false, 11)]
    private static void ConvertJsonToAsset()
    {
        ScriptableObject newAsset = null;

        try
        {
            string inputPath =
                GetSelectedPath(".json");

            string json =
                File.ReadAllText(inputPath);

            PlexData plexData =
                PlexJsonConverter.FromJson(json);

            newAsset =
                MeshDataPlexConverter.ToAsset(
                    plexData
                );

            string fileName =
                Path.GetFileNameWithoutExtension(
                    inputPath
                ) + ".asset";

            string assetPath =
                EditorUtility.SaveFilePanelInProject(
                    "Save mesh asset",
                    fileName,
                    "asset",
                    "Select where to save the mesh asset.",
                    GetUnityAssetDirectory(inputPath)
                );

            if (string.IsNullOrEmpty(assetPath))
            {
                UnityEngine.Object.DestroyImmediate(
                    newAsset
                );

                return;
            }

            assetPath =
                AssetDatabase.GenerateUniqueAssetPath(
                    assetPath
                );

            AssetDatabase.CreateAsset(
                newAsset,
                assetPath
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = newAsset;
            EditorGUIUtility.PingObject(newAsset);

            Debug.Log(
                $"<color=green>Converted JSON to " +
                $"{plexData.Dimension}D ScriptableObject:" +
                $"</color>\n{assetPath}",
                newAsset
            );
        }
        catch (Exception exception)
        {
            if (newAsset != null &&
                !AssetDatabase.Contains(newAsset))
            {
                UnityEngine.Object.DestroyImmediate(
                    newAsset
                );
            }

            ShowError(
                "JSON to ScriptableObject",
                exception
            );
        }
    }

    [MenuItem(JsonToAssetMenu, true)]
    private static bool ValidateConvertJsonToAsset()
    {
        return IsSelectedPlexJson();
    }

    // =====================================================================
    // ScriptableObject -> Plex
    // =====================================================================

    [MenuItem(AssetToPlexMenu, false, 12)]
    private static void ConvertAssetToPlex()
    {
        try
        {
            UnityEngine.Object selectedObject =
                Selection.activeObject;

            PlexData plexData =
                MeshDataPlexConverter.FromAsset(
                    selectedObject
                );

            string sourcePath =
                AssetDatabase.GetAssetPath(
                    selectedObject
                );

            string outputPath =
                EditorUtility.SaveFilePanel(
                    "Save Plex file",
                    GetDirectory(sourcePath),
                    selectedObject.name + ".plex",
                    "plex"
                );

            if (string.IsNullOrEmpty(outputPath))
            {
                return;
            }

            WritePlexSafely(
                outputPath,
                plexData
            );

            RefreshIfInsideAssets(outputPath);

            Debug.Log(
                $"<color=green>Converted ScriptableObject " +
                $"to Plex:</color>\n{outputPath}"
            );
        }
        catch (Exception exception)
        {
            ShowError(
                "ScriptableObject to Plex",
                exception
            );
        }
    }

    [MenuItem(AssetToPlexMenu, true)]
    private static bool ValidateConvertAssetToPlex()
    {
        return IsMeshDataAsset(
            Selection.activeObject
        );
    }

    // =====================================================================
    // Plex -> ScriptableObject
    // =====================================================================

    [MenuItem(PlexToAssetMenu, false, 13)]
    private static void ConvertPlexToAsset()
    {
        ScriptableObject newAsset = null;

        try
        {
            string inputPath =
                GetSelectedPath(".plex");

            PlexData plexData =
                PlexParser.Read(inputPath);

            if (plexData == null)
            {
                throw new InvalidDataException(
                    "PlexParser returned null."
                );
            }

            newAsset =
                MeshDataPlexConverter.ToAsset(
                    plexData
                );

            string fileName =
                Path.GetFileNameWithoutExtension(
                    inputPath
                ) + ".asset";

            string assetPath =
                EditorUtility.SaveFilePanelInProject(
                    "Save mesh asset",
                    fileName,
                    "asset",
                    "Select where to save the mesh asset.",
                    GetUnityAssetDirectory(inputPath)
                );

            if (string.IsNullOrEmpty(assetPath))
            {
                UnityEngine.Object.DestroyImmediate(
                    newAsset
                );

                return;
            }

            assetPath =
                AssetDatabase.GenerateUniqueAssetPath(
                    assetPath
                );

            AssetDatabase.CreateAsset(
                newAsset,
                assetPath
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = newAsset;
            EditorGUIUtility.PingObject(newAsset);

            Debug.Log(
                $"<color=green>Converted Plex to " +
                $"{plexData.Dimension}D ScriptableObject:" +
                $"</color>\n{assetPath}",
                newAsset
            );
        }
        catch (Exception exception)
        {
            if (newAsset != null &&
                !AssetDatabase.Contains(newAsset))
            {
                UnityEngine.Object.DestroyImmediate(
                    newAsset
                );
            }

            ShowError(
                "Plex to ScriptableObject",
                exception
            );
        }
    }

    [MenuItem(PlexToAssetMenu, true)]
    private static bool ValidateConvertPlexToAsset()
    {
        return HasSelectedExtension(".plex");
    }

    // =====================================================================
    // JSON -> Plex
    // =====================================================================

    [MenuItem(JsonToPlexMenu, false, 14)]
    private static void ConvertJsonToPlex()
    {
        try
        {
            string inputPath =
                GetSelectedPath(".json");

            string json =
                File.ReadAllText(inputPath);

            PlexData plexData =
                PlexJsonConverter.FromJson(json);

            string outputPath =
                EditorUtility.SaveFilePanel(
                    "Save Plex file",
                    GetDirectory(inputPath),
                    Path.GetFileNameWithoutExtension(
                        inputPath
                    ) + ".plex",
                    "plex"
                );

            if (string.IsNullOrEmpty(outputPath))
            {
                return;
            }

            WritePlexSafely(
                outputPath,
                plexData
            );

            RefreshIfInsideAssets(outputPath);

            Debug.Log(
                $"<color=green>Converted JSON to " +
                $"{plexData.Dimension}D Plex:</color>\n" +
                outputPath
            );
        }
        catch (Exception exception)
        {
            ShowError(
                "JSON to Plex",
                exception
            );
        }
    }

    [MenuItem(JsonToPlexMenu, true)]
    private static bool ValidateConvertJsonToPlex()
    {
        return IsSelectedPlexJson();
    }

    // =====================================================================
    // Plex -> JSON
    // =====================================================================

    [MenuItem(PlexToJsonMenu, false, 15)]
    private static void ConvertPlexToJson()
    {
        try
        {
            string inputPath =
                GetSelectedPath(".plex");

            PlexData plexData =
                PlexParser.Read(inputPath);

            if (plexData == null)
            {
                throw new InvalidDataException(
                    "PlexParser returned null."
                );
            }

            string json =
                PlexJsonConverter.ToJson(plexData);

            string outputPath =
                EditorUtility.SaveFilePanel(
                    "Save mesh JSON",
                    GetDirectory(inputPath),
                    Path.GetFileNameWithoutExtension(
                        inputPath
                    ) + ".json",
                    "json"
                );

            if (string.IsNullOrEmpty(outputPath))
            {
                return;
            }

            File.WriteAllText(
                outputPath,
                json,
                new UTF8Encoding(false)
            );

            RefreshIfInsideAssets(outputPath);

            Debug.Log(
                $"<color=green>Converted Plex to " +
                $"{plexData.Dimension}D JSON:</color>\n" +
                outputPath
            );
        }
        catch (Exception exception)
        {
            ShowError(
                "Plex to JSON",
                exception
            );
        }
    }

    [MenuItem(PlexToJsonMenu, true)]
    private static bool ValidateConvertPlexToJson()
    {
        return HasSelectedExtension(".plex");
    }

    // =====================================================================
    // Menu utilities
    // =====================================================================

    private static bool IsMeshDataAsset(
        UnityEngine.Object selectedObject
    )
    {
        return
            selectedObject is MeshData3D ||
            selectedObject is MeshData4D;
    }

    private static bool IsSelectedPlexJson()
    {
        if (!HasSelectedExtension(".json"))
        {
            return false;
        }

        try
        {
            string path =
                GetSelectedPath(".json");

            string json =
                File.ReadAllText(path);

            return PlexJsonConverter.IsPlexJson(
                json
            );
        }
        catch
        {
            return false;
        }
    }

    private static bool HasSelectedExtension(
        string extension
    )
    {
        UnityEngine.Object selectedObject =
            Selection.activeObject;

        if (selectedObject == null)
        {
            return false;
        }

        string path =
            AssetDatabase.GetAssetPath(
                selectedObject
            );

        return
            !string.IsNullOrEmpty(path) &&
            string.Equals(
                Path.GetExtension(path),
                extension,
                StringComparison.OrdinalIgnoreCase
            );
    }

    private static string GetSelectedPath(
        string requiredExtension
    )
    {
        UnityEngine.Object selectedObject =
            Selection.activeObject;

        if (selectedObject == null)
        {
            throw new InvalidOperationException(
                "No file is selected."
            );
        }

        string assetPath =
            AssetDatabase.GetAssetPath(
                selectedObject
            );

        if (string.IsNullOrEmpty(assetPath))
        {
            throw new InvalidOperationException(
                "Could not get the selected file path."
            );
        }

        if (!string.Equals(
                Path.GetExtension(assetPath),
                requiredExtension,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Selected file is not a " +
                $"{requiredExtension} file."
            );
        }

        return Path.GetFullPath(assetPath);
    }

    private static string GetDirectory(
        string path
    )
    {
        string absolutePath =
            Path.GetFullPath(path);

        string directory =
            Path.GetDirectoryName(absolutePath);

        return string.IsNullOrEmpty(directory)
            ? Application.dataPath
            : directory;
    }

    private static string GetUnityAssetDirectory(
        string inputPath
    )
    {
        string assetsPath =
            NormalizePath(Application.dataPath);

        string inputDirectory =
            NormalizePath(
                Path.GetDirectoryName(
                    Path.GetFullPath(inputPath)
                )
            );

        if (!inputDirectory.StartsWith(
                assetsPath,
                StringComparison.OrdinalIgnoreCase))
        {
            return "Assets";
        }

        string relativePath =
            inputDirectory
                .Substring(assetsPath.Length)
                .TrimStart('/');

        return string.IsNullOrEmpty(relativePath)
            ? "Assets"
            : "Assets/" + relativePath;
    }

    private static void RefreshIfInsideAssets(
        string path
    )
    {
        string assetsPath =
            NormalizePath(Application.dataPath);

        string targetPath =
            NormalizePath(path);

        if (targetPath == assetsPath ||
            targetPath.StartsWith(
                assetsPath + "/",
                StringComparison.OrdinalIgnoreCase))
        {
            AssetDatabase.Refresh();
        }
    }

    private static string NormalizePath(
        string path
    )
    {
        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        return Path.GetFullPath(path)
            .Replace('\\', '/')
            .TrimEnd('/');
    }

    private static void WritePlexSafely(
        string outputPath,
        PlexData plexData
    )
    {
        PlexDataValidator.Validate(plexData);

        string temporaryPath =
            outputPath + ".tmp";

        try
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            PlexParser.Write(
                temporaryPath,
                plexData
            );

            FileInfo temporaryFile =
                new FileInfo(temporaryPath);

            if (!temporaryFile.Exists ||
                temporaryFile.Length == 0)
            {
                throw new IOException(
                    "PlexParser created an empty file."
                );
            }

            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            File.Move(
                temporaryPath,
                outputPath
            );
        }
        catch
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }

    private static void ShowError(
        string operationName,
        Exception exception
    )
    {
        Debug.LogError(
            $"{operationName} failed:\n" +
            $"{exception.Message}\n" +
            exception.StackTrace
        );

        EditorUtility.DisplayDialog(
            operationName + " Error",
            exception.Message,
            "OK"
        );
    }
}

// ============================================================================
// MeshData ScriptableObject <-> PlexData
// ============================================================================

public static class MeshDataPlexConverter
{
    public static PlexData FromAsset(
        UnityEngine.Object source
    )
    {
        MeshData3D mesh3D =
            source as MeshData3D;

        if (mesh3D != null)
        {
            return FromMeshData3D(mesh3D);
        }

        MeshData4D mesh4D =
            source as MeshData4D;

        if (mesh4D != null)
        {
            return FromMeshData4D(mesh4D);
        }

        throw new InvalidDataException(
            "The selected asset is not " +
            "MeshData3D or MeshData4D."
        );
    }

    public static ScriptableObject ToAsset(
        PlexData data
    )
    {
        PlexDataValidator.Validate(data);

        switch (data.Dimension)
        {
            case 3:
                return ToMeshData3D(data);

            case 4:
                return ToMeshData4D(data);

            default:
                throw new InvalidDataException(
                    $"Unsupported dimension: " +
                    data.Dimension
                );
        }
    }

    // =====================================================================
    // MeshData3D -> PlexData
    // =====================================================================

    private static PlexData FromMeshData3D(
        MeshData3D source
    )
    {
        Vector3[] sourceVertices =
            source.Vertices ?? new Vector3[0];

        FacetInfo3D[] sourceFaces =
            source.SurfaceFaces ?? new FacetInfo3D[0];

        PlexData data =
            CreatePlexData(3);

        foreach (Vector3 sourceVertex in sourceVertices)
        {
            PlexVector vertex =
                new PlexVector(3);

            vertex.Coordinates[0] =
                sourceVertex.x;

            vertex.Coordinates[1] =
                sourceVertex.y;

            vertex.Coordinates[2] =
                sourceVertex.z;

            data.Vertices.Add(vertex);
        }

        foreach (FacetInfo3D sourceFace in sourceFaces)
        {
            ValidateIndex(
                sourceFace.V0,
                sourceVertices.Length
            );

            ValidateIndex(
                sourceFace.V1,
                sourceVertices.Length
            );

            ValidateIndex(
                sourceFace.V2,
                sourceVertices.Length
            );

            PlexFacet facet =
                new PlexFacet(3);

            facet.Indices[0] =
                (uint)sourceFace.V0;

            facet.Indices[1] =
                (uint)sourceFace.V1;

            facet.Indices[2] =
                (uint)sourceFace.V2;

            facet.Normal =
                new PlexVector(3);

            facet.Normal.Coordinates[0] =
                sourceFace.Normal.x;

            facet.Normal.Coordinates[1] =
                sourceFace.Normal.y;

            facet.Normal.Coordinates[2] =
                sourceFace.Normal.z;

            Vector3 center =
                (
                    sourceVertices[sourceFace.V0] +
                    sourceVertices[sourceFace.V1] +
                    sourceVertices[sourceFace.V2]
                ) / 3f;

            facet.Center =
                new PlexVector(3);

            facet.Center.Coordinates[0] =
                center.x;

            facet.Center.Coordinates[1] =
                center.y;

            facet.Center.Coordinates[2] =
                center.z;

            data.Facets.Add(facet);
        }

        data.VertexCount =
            (ulong)data.Vertices.Count;

        return data;
    }

    // =====================================================================
    // MeshData4D -> PlexData
    // =====================================================================

    private static PlexData FromMeshData4D(
        MeshData4D source
    )
    {
        Vector4[] sourceVertices =
            source.Vertices ?? new Vector4[0];

        FacetInfo4D[] sourceFaces =
            source.SurfaceFaces ?? new FacetInfo4D[0];

        PlexData data =
            CreatePlexData(4);

        foreach (Vector4 sourceVertex in sourceVertices)
        {
            PlexVector vertex =
                new PlexVector(4);

            vertex.Coordinates[0] =
                sourceVertex.x;

            vertex.Coordinates[1] =
                sourceVertex.y;

            vertex.Coordinates[2] =
                sourceVertex.z;

            vertex.Coordinates[3] =
                sourceVertex.w;

            data.Vertices.Add(vertex);
        }

        foreach (FacetInfo4D sourceFace in sourceFaces)
        {
            ValidateIndex(
                sourceFace.V0,
                sourceVertices.Length
            );

            ValidateIndex(
                sourceFace.V1,
                sourceVertices.Length
            );

            ValidateIndex(
                sourceFace.V2,
                sourceVertices.Length
            );

            ValidateIndex(
                sourceFace.V3,
                sourceVertices.Length
            );

            PlexFacet facet =
                new PlexFacet(4);

            facet.Indices[0] =
                (uint)sourceFace.V0;

            facet.Indices[1] =
                (uint)sourceFace.V1;

            facet.Indices[2] =
                (uint)sourceFace.V2;

            facet.Indices[3] =
                (uint)sourceFace.V3;

            facet.Normal =
                new PlexVector(4);

            facet.Normal.Coordinates[0] =
                sourceFace.Normal.x;

            facet.Normal.Coordinates[1] =
                sourceFace.Normal.y;

            facet.Normal.Coordinates[2] =
                sourceFace.Normal.z;

            facet.Normal.Coordinates[3] =
                sourceFace.Normal.w;

            Vector4 center =
                (
                    sourceVertices[sourceFace.V0] +
                    sourceVertices[sourceFace.V1] +
                    sourceVertices[sourceFace.V2] +
                    sourceVertices[sourceFace.V3]
                ) / 4f;

            facet.Center =
                new PlexVector(4);

            facet.Center.Coordinates[0] =
                center.x;

            facet.Center.Coordinates[1] =
                center.y;

            facet.Center.Coordinates[2] =
                center.z;

            facet.Center.Coordinates[3] =
                center.w;

            data.Facets.Add(facet);
        }

        data.VertexCount =
            (ulong)data.Vertices.Count;

        return data;
    }

    // =====================================================================
    // PlexData -> MeshData3D
    // =====================================================================

    private static MeshData3D ToMeshData3D(
        PlexData data
    )
    {
        MeshData3D asset =
            ScriptableObject.CreateInstance<MeshData3D>();

        asset.Vertices =
            new Vector3[data.Vertices.Count];

        for (int i = 0;
             i < data.Vertices.Count;
             i++)
        {
            double[] coordinates =
                data.Vertices[i].Coordinates;

            asset.Vertices[i] =
                new Vector3(
                    (float)coordinates[0],
                    (float)coordinates[1],
                    (float)coordinates[2]
                );
        }

        asset.SurfaceFaces =
            new FacetInfo3D[data.Facets.Count];

        for (int i = 0;
             i < data.Facets.Count;
             i++)
        {
            PlexFacet facet =
                data.Facets[i];

            Vector3 normal =
                new Vector3(
                    (float)facet.Normal.Coordinates[0],
                    (float)facet.Normal.Coordinates[1],
                    (float)facet.Normal.Coordinates[2]
                );

            asset.SurfaceFaces[i] =
                new FacetInfo3D(
                    (int)facet.Indices[0],
                    (int)facet.Indices[1],
                    (int)facet.Indices[2],
                    normal
                );
        }

        return asset;
    }

    // =====================================================================
    // PlexData -> MeshData4D
    // =====================================================================

    private static MeshData4D ToMeshData4D(
        PlexData data
    )
    {
        MeshData4D asset =
            ScriptableObject.CreateInstance<MeshData4D>();

        asset.Vertices =
            new Vector4[data.Vertices.Count];

        for (int i = 0;
             i < data.Vertices.Count;
             i++)
        {
            double[] coordinates =
                data.Vertices[i].Coordinates;

            asset.Vertices[i] =
                new Vector4(
                    (float)coordinates[0],
                    (float)coordinates[1],
                    (float)coordinates[2],
                    (float)coordinates[3]
                );
        }

        asset.SurfaceFaces =
            new FacetInfo4D[data.Facets.Count];

        for (int i = 0;
             i < data.Facets.Count;
             i++)
        {
            PlexFacet facet =
                data.Facets[i];

            Vector4 normal =
                new Vector4(
                    (float)facet.Normal.Coordinates[0],
                    (float)facet.Normal.Coordinates[1],
                    (float)facet.Normal.Coordinates[2],
                    (float)facet.Normal.Coordinates[3]
                );

            asset.SurfaceFaces[i] =
                new FacetInfo4D(
                    (int)facet.Indices[0],
                    (int)facet.Indices[1],
                    (int)facet.Indices[2],
                    (int)facet.Indices[3],
                    normal
                );
        }

        return asset;
    }

    // =====================================================================
    // Utilities
    // =====================================================================

    private static PlexData CreatePlexData(
        int dimension
    )
    {
        return new PlexData
        {
            Dimension = dimension,
            Precision = PlexPrecision.Single,
            SoftwareName = "Unity MeshData Converter",
            Vertices = new List<PlexVector>(),
            Facets = new List<PlexFacet>()
        };
    }

    private static void ValidateIndex(
        int index,
        int vertexCount
    )
    {
        if (index < 0 ||
            index >= vertexCount)
        {
            throw new InvalidDataException(
                $"Vertex index {index} is outside " +
                $"the valid range 0 to {vertexCount - 1}."
            );
        }
    }
}

// ============================================================================
// PlexData <-> JSON
// ============================================================================

public static class PlexJsonConverter
{
    public static string ToJson(
        PlexData data
    )
    {
        PlexDataValidator.Validate(data);

        PlexJsonData jsonData =
            new PlexJsonData
            {
                Dimension = data.Dimension,
                Vertices =
                    new List<List<double>>(),
                Facets =
                    new List<PlexJsonFacet>()
            };

        foreach (PlexVector vertex in data.Vertices)
        {
            jsonData.Vertices.Add(
                ToList(
                    vertex,
                    data.Dimension
                )
            );
        }

        foreach (PlexFacet facet in data.Facets)
        {
            PlexJsonFacet jsonFacet =
                new PlexJsonFacet
                {
                    Indices =
                        new List<uint>(),
                    Normal =
                        ToList(
                            facet.Normal,
                            data.Dimension
                        ),
                    Center =
                        ToList(
                            facet.Center,
                            data.Dimension
                        )
                };

            for (int i = 0;
                 i < data.Dimension;
                 i++)
            {
                jsonFacet.Indices.Add(
                    facet.Indices[i]
                );
            }

            jsonData.Facets.Add(jsonFacet);
        }

        return JsonConvert.SerializeObject(
            jsonData,
            Formatting.Indented
        );
    }

    public static PlexData FromJson(
        string json
    )
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidDataException(
                "JSON is empty."
            );
        }

        PlexJsonData jsonData;

        try
        {
            jsonData =
                JsonConvert.DeserializeObject<PlexJsonData>(
                    json
                );
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "Invalid Plex JSON: " +
                exception.Message,
                exception
            );
        }

        ValidateJsonData(jsonData);

        PlexData data =
            new PlexData
            {
                Dimension = jsonData.Dimension,
                Precision = PlexPrecision.Single,
                SoftwareName = "Unity JSON Converter",
                Vertices =
                    new List<PlexVector>(),
                Facets =
                    new List<PlexFacet>()
            };

        foreach (List<double> coordinates
                 in jsonData.Vertices)
        {
            data.Vertices.Add(
                ToPlexVector(
                    coordinates,
                    data.Dimension
                )
            );
        }

        for (int facetIndex = 0;
             facetIndex < jsonData.Facets.Count;
             facetIndex++)
        {
            PlexJsonFacet jsonFacet =
                jsonData.Facets[facetIndex];

            ValidateJsonFacet(
                jsonFacet,
                data.Dimension,
                data.Vertices.Count,
                facetIndex
            );

            PlexFacet facet =
                new PlexFacet(data.Dimension);

            for (int i = 0;
                 i < data.Dimension;
                 i++)
            {
                facet.Indices[i] =
                    jsonFacet.Indices[i];
            }

            facet.Normal =
                ToPlexVector(
                    jsonFacet.Normal,
                    data.Dimension
                );

            if (jsonFacet.Center != null &&
                jsonFacet.Center.Count ==
                data.Dimension)
            {
                facet.Center =
                    ToPlexVector(
                        jsonFacet.Center,
                        data.Dimension
                    );
            }
            else
            {
                facet.Center =
                    CalculateCenter(
                        data.Vertices,
                        jsonFacet.Indices,
                        data.Dimension
                    );
            }

            data.Facets.Add(facet);
        }

        data.VertexCount =
            (ulong)data.Vertices.Count;

        PlexDataValidator.Validate(data);

        return data;
    }

    public static bool IsPlexJson(
        string json
    )
    {
        try
        {
            PlexJsonData data =
                JsonConvert.DeserializeObject<PlexJsonData>(
                    json
                );

            return
                data != null &&
                (data.Dimension == 3 ||
                 data.Dimension == 4) &&
                data.Vertices != null &&
                data.Facets != null;
        }
        catch
        {
            return false;
        }
    }

    private static List<double> ToList(
        PlexVector vector,
        int dimension
    )
    {
        List<double> values =
            new List<double>(dimension);

        for (int i = 0; i < dimension; i++)
        {
            values.Add(
                vector.Coordinates[i]
            );
        }

        return values;
    }

    private static PlexVector ToPlexVector(
        List<double> values,
        int dimension
    )
    {
        if (values == null ||
            values.Count != dimension)
        {
            throw new InvalidDataException(
                $"Expected {dimension} coordinates."
            );
        }

        PlexVector vector =
            new PlexVector(dimension);

        for (int i = 0; i < dimension; i++)
        {
            vector.Coordinates[i] =
                values[i];
        }

        return vector;
    }

    private static PlexVector CalculateCenter(
        List<PlexVector> vertices,
        List<uint> indices,
        int dimension
    )
    {
        PlexVector center =
            new PlexVector(dimension);

        for (int i = 0; i < dimension; i++)
        {
            PlexVector vertex =
                vertices[(int)indices[i]];

            for (int axis = 0;
                 axis < dimension;
                 axis++)
            {
                center.Coordinates[axis] +=
                    vertex.Coordinates[axis];
            }
        }

        for (int axis = 0;
             axis < dimension;
             axis++)
        {
            center.Coordinates[axis] /=
                dimension;
        }

        return center;
    }

    private static void ValidateJsonData(
        PlexJsonData data
    )
    {
        if (data == null)
        {
            throw new InvalidDataException(
                "Could not deserialize JSON."
            );
        }

        if (data.Dimension != 3 &&
            data.Dimension != 4)
        {
            throw new InvalidDataException(
                $"Unsupported dimension: " +
                data.Dimension
            );
        }

        if (data.Vertices == null)
        {
            throw new InvalidDataException(
                "JSON does not contain vertices."
            );
        }

        if (data.Facets == null)
        {
            throw new InvalidDataException(
                "JSON does not contain facets."
            );
        }

        for (int i = 0;
             i < data.Vertices.Count;
             i++)
        {
            if (data.Vertices[i] == null ||
                data.Vertices[i].Count !=
                data.Dimension)
            {
                throw new InvalidDataException(
                    $"Vertex {i} must contain " +
                    $"{data.Dimension} coordinates."
                );
            }
        }
    }

    private static void ValidateJsonFacet(
        PlexJsonFacet facet,
        int dimension,
        int vertexCount,
        int facetIndex
    )
    {
        if (facet == null)
        {
            throw new InvalidDataException(
                $"Facet {facetIndex} is null."
            );
        }

        if (facet.Indices == null ||
            facet.Indices.Count != dimension)
        {
            throw new InvalidDataException(
                $"Facet {facetIndex} must contain " +
                $"{dimension} indices."
            );
        }

        if (facet.Normal == null ||
            facet.Normal.Count != dimension)
        {
            throw new InvalidDataException(
                $"Facet {facetIndex} must contain " +
                $"{dimension} normal coordinates."
            );
        }

        for (int i = 0; i < dimension; i++)
        {
            if (facet.Indices[i] >= vertexCount)
            {
                throw new InvalidDataException(
                    $"Facet {facetIndex} contains invalid " +
                    $"vertex index {facet.Indices[i]}."
                );
            }
        }
    }
}

// ============================================================================
// PlexData validation
// ============================================================================

internal static class PlexDataValidator
{
    public static void Validate(
        PlexData data
    )
    {
        if (data == null)
        {
            throw new InvalidDataException(
                "PlexData is null."
            );
        }

        if (data.Dimension != 3 &&
            data.Dimension != 4)
        {
            throw new InvalidDataException(
                $"Unsupported dimension: " +
                data.Dimension
            );
        }

        if (data.Vertices == null ||
            data.Facets == null)
        {
            throw new InvalidDataException(
                "Vertices or Facets is null."
            );
        }

        for (int i = 0;
             i < data.Vertices.Count;
             i++)
        {
            ValidateVector(
                data.Vertices[i],
                data.Dimension,
                $"Vertex {i}"
            );
        }

        for (int i = 0;
             i < data.Facets.Count;
             i++)
        {
            PlexFacet facet =
                data.Facets[i];

            if (facet == null)
            {
                throw new InvalidDataException(
                    $"Facet {i} is null."
                );
            }

            if (facet.Indices == null ||
                facet.Indices.Length <
                data.Dimension)
            {
                throw new InvalidDataException(
                    $"Facet {i} does not contain " +
                    $"enough indices."
                );
            }

            ValidateVector(
                facet.Normal,
                data.Dimension,
                $"Facet {i}.Normal"
            );

            ValidateVector(
                facet.Center,
                data.Dimension,
                $"Facet {i}.Center"
            );

            for (int j = 0;
                 j < data.Dimension;
                 j++)
            {
                if (facet.Indices[j] >=
                    data.Vertices.Count)
                {
                    throw new InvalidDataException(
                        $"Facet {i} contains invalid " +
                        $"vertex index {facet.Indices[j]}."
                    );
                }
            }
        }
    }

    private static void ValidateVector(
        PlexVector vector,
        int dimension,
        string name
    )
    {
        if (vector == null ||
            vector.Coordinates == null ||
            vector.Coordinates.Length < dimension)
        {
            throw new InvalidDataException(
                $"{name} must contain " +
                $"{dimension} coordinates."
            );
        }

        for (int i = 0; i < dimension; i++)
        {
            double value =
                vector.Coordinates[i];

            if (double.IsNaN(value) ||
                double.IsInfinity(value))
            {
                throw new InvalidDataException(
                    $"{name}[{i}] contains an " +
                    $"invalid value: {value}."
                );
            }
        }
    }
}

// ============================================================================
// JSON DTO
// ============================================================================

[Serializable]
internal sealed class PlexJsonData
{
    [JsonProperty("dimension")]
    public int Dimension { get; set; }

    [JsonProperty("vertices")]
    public List<List<double>> Vertices { get; set; }

    [JsonProperty("facets")]
    public List<PlexJsonFacet> Facets { get; set; }
}

[Serializable]
internal sealed class PlexJsonFacet
{
    [JsonProperty("indices")]
    public List<uint> Indices { get; set; }

    [JsonProperty("normal")]
    public List<double> Normal { get; set; }

    [JsonProperty("center")]
    public List<double> Center { get; set; }
}

#endif