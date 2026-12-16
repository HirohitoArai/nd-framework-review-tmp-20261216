// PaperBenchmarkEntry.cs
// Editor menu entry for PaperBenchmark. One click runs the whole
// measurement and writes paper_benchmark_results.csv to the project root.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PaperBenchmarkEntry
{
    [MenuItem("Tools/Paper Benchmark/Run Full Bench (All Combinations)")]
    public static void RunFull()
    {
        Run(quick: false);
    }

    [MenuItem("Tools/Paper Benchmark/Run Quick Bench (Cube-Cube only, for debugging)")]
    public static void RunQuick()
    {
        Run(quick: true);
    }

    [MenuItem("Tools/Paper Benchmark/Open Results Log")]
    public static void OpenLog()
    {
        string path = PaperBenchmark.LogPath;
        if (File.Exists(path))
            EditorUtility.OpenWithDefaultApp(path);
        else
            EditorUtility.DisplayDialog("Paper Benchmark",
                "No log file yet:\n" + path, "OK");
    }

    static void Run(bool quick)
    {
        PaperBenchmark.Progress = (label, fraction) =>
            !EditorUtility.DisplayCancelableProgressBar(
                "Paper Benchmark", label, Mathf.Clamp01(fraction));
        try
        {
            string path = PaperBenchmark.Run(quick);
            EditorUtility.ClearProgressBar();
            bool open = EditorUtility.DisplayDialog("Paper Benchmark",
                "Done. Results log:\n" + path, "Open log", "Close");
            if (open) EditorUtility.OpenWithDefaultApp(path);
        }
        catch (Exception e)
        {
            EditorUtility.ClearProgressBar();
            Debug.LogException(e);
            EditorUtility.DisplayDialog("Paper Benchmark",
                "Failed (see Console). Partial log:\n" + PaperBenchmark.LogPath +
                "\n\n" + e.Message, "OK");
        }
        finally
        {
            PaperBenchmark.Progress = null;
            EditorUtility.ClearProgressBar();
        }
    }
}
