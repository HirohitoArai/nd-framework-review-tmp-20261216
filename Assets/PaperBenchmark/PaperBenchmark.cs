// PaperBenchmark.cs
// One-button re-measurement for the paper tables (3D + 4D boolean operations).
//
// How to run (Unity Editor):
//   Tools > Paper Benchmark > Run Full Bench (All Combinations)
// Results are written to <project root>/paper_benchmark_results.csv
// (one row is flushed to the file as soon as a pair finishes, so a partial
//  log remains even if a later pair throws or the run is cancelled).
// "Run Quick Bench (Cube-Cube only, for debugging)" runs a single pair.
//
// Timing scope: ONLY BooleanManager{3D,4D}.CutMeshes() is timed with
// Stopwatch. Scene/object setup, facet selection for Union/Intersection/
// Difference, accuracy aggregation and file output are outside the timer.
// Each pair gets WarmupTrials untimed runs first (JIT warmup), then Trials
// timed runs; GC.Collect() is called before each timed run (outside the
// timer). The log contains median / mean / min / max and every trial.
//
// Conditions (same as the paper tables):
//   ObjB shifted +0.5 on every axis, CELLSIZE = 0.1, difference = B - A.
//   4D accuracy: volume vs reference, |S|, unmatched ridges, TJ,
//   3000-point inside/outside parity (points: uniform in [-2.6,2.6]^4,
//   System.Random seed 0, same points for all 30 operations).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using FacetData3D = Geometry3D.FacetData3D;
using FacetData4D = Geometry4D.FacetData4D;

public static class PaperBenchmark
{
    // ---- knobs (edit here when debugging) ----
    public const int WarmupTrials = 1;   // untimed CutMeshes() runs per pair
    public const int Trials = 5;         // timed CutMeshes() runs per pair
    public const float CellSize = 0.1f;  // CELLSIZE for both 3D and 4D
    public const string LogFileName = "paper_benchmark_results.csv";

    public static string LogPath =>
        Path.Combine(Directory.GetCurrentDirectory(), LogFileName);

    // Optional progress callback (set by the Editor menu entry).
    // Return false to cancel; the partial log is kept.
    public static Func<string, float, bool> Progress;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static string F(double x, string fmt = "F6") => x.ToString(fmt, Inv);

    // Reference volumes (4D), order: pairs
    // (0,0)(0,1)(0,2)(0,3)(1,1)(1,2)(1,3)(2,2)(2,3)(3,3),
    // ops Union, Intersection, Difference(B-A). From reference30.csv.
    static readonly double[] Ref = {
        26.9375,5.0625,10.9375, 16.432,0.432,0.432, 26.987185045746838,5.846977887033449,10.987185045746841,
        24.0415,2.4705,8.0415, 1.7245,0.0035,0.8605, 17.38436259085859,0.3138003419217032,16.52036259085859,
        11.194,0.182,10.33, 27.054113094932937,6.6142127706276534,10.219950162152639,
        24.47684324382867,2.8693196889516277,7.64268031104837, 20.052,0.972,9.54 };

    // Batchmode entry: Unity -batchmode -executeMethod PaperBenchmark.RunBatch
    // or add "-paperbench" to the player/editor command line.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        foreach (var a in Environment.GetCommandLineArgs())
            if (a == "-paperbench" || a == "-fullbench") { Run(); Application.Quit(); return; }
    }

    public static void RunBatch() { Run(); }

    // Runs the benchmark and returns the log file path.
    // quick=true measures only Cube-Cube (4D and 3D), for debugging.
    public static string Run(bool quick = false)
    {
        string path = LogPath;
        using (var w = new StreamWriter(path, false))
        {
            void Line(string s) { w.WriteLine(s); w.Flush(); }

            Line("# PaperBenchmark " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv));
            Line("# unity," + Application.unityVersion);
            Line("# platform," + Application.platform);
            Line("# mode," + (quick ? "quick(Cube-Cube only)" : "full(all combinations)"));
            Line("# timing_scope,CutMeshes() only (setup/selection/accuracy/file output excluded)");
            Line("# warmup_trials," + WarmupTrials);
            Line("# trials," + Trials + " (GC.Collect before each timed trial, outside the timer)");
            Line("# cellsize," + F(CellSize, "F2"));
            Line("# shift,ObjB +0.5 on every axis");
            Line("# difference,B-A");
            try
            {
                Run4D(Line, quick);
                Run3D(Line, quick);
                Line("# done");
            }
            catch (OperationCanceledException)
            {
                Line("# cancelled (partial results above)");
                UnityEngine.Debug.LogWarning("[PaperBenchmark] cancelled; partial log: " + path);
            }
            catch (Exception e)
            {
                Line("# FAILED: " + e);
                UnityEngine.Debug.LogError(e);
                throw;
            }
        }
        UnityEngine.Debug.Log("[PaperBenchmark] wrote " + path);
        return path;
    }

    static void ReportProgress(string label, float fraction)
    {
        UnityEngine.Debug.Log("[PaperBenchmark] " + label);
        if (Progress != null && !Progress(label, fraction))
            throw new OperationCanceledException();
    }

    // Warmup + timed trials of one CutMeshes() call. Returns trial times (ms).
    static double[] TimeCut(Action cut)
    {
        for (int i = 0; i < WarmupTrials; i++) cut();
        var times = new double[Trials];
        for (int i = 0; i < Trials; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            var sw = Stopwatch.StartNew();
            cut();
            sw.Stop();
            times[i] = sw.Elapsed.TotalMilliseconds;
        }
        return times;
    }

    static (double median, double mean, double min, double max) Stats(double[] times)
    {
        var sorted = (double[])times.Clone();
        Array.Sort(sorted);
        double sum = 0;
        foreach (var t in times) sum += t;
        double median = sorted.Length % 2 == 1
            ? sorted[sorted.Length / 2]
            : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2.0;
        return (median, sum / times.Length, sorted[0], sorted[sorted.Length - 1]);
    }

    static string TrialList(double[] times)
    {
        var parts = new string[times.Length];
        for (int i = 0; i < times.Length; i++) parts[i] = F(times[i], "F2");
        return string.Join(";", parts);
    }

    static void DestroyObjects(List<GameObject> objects)
    {
        foreach (var go in objects)
        {
            if (go == null) continue;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }
        objects.Clear();
    }

    static GameObject NewHidden(string name, List<GameObject> objects)
    {
        var go = new GameObject(name);
        go.hideFlags = HideFlags.HideAndDontSave;
        objects.Add(go);
        return go;
    }

    // ---------------- 4D ----------------
    static void Run4D(Action<string> line, bool quick)
    {
        var objects = new[] { PaperObjects4D.Cube(), PaperObjects4D.Pole(), PaperObjects4D.Random(), PaperObjects4D.HollowCube() };
        var names = new[] { "Cube", "Pole", "Random", "Hollow Cube" };
        var shift = new Vector4(0.5f, 0.5f, 0.5f, 0.5f);
        var pairs = new List<(int, int)>();
        for (int i = 0; i < 4; i++) for (int j = i; j < 4; j++) pairs.Add((i, j));
        if (quick) pairs = new List<(int, int)> { (0, 0) };

        line("# section,boolean4d");
        line("a,b,op,facets,time_ms_median,time_ms_mean,time_ms_min,time_ms_max,time_ms_trials,volume,ref,diff,gapS,unmatched,tj,mismatch3000");
        var pts = SamplePoints();
        int seq = 0;
        for (int pi = 0; pi < pairs.Count; pi++)
        {
            var (ia, ib) = pairs[pi];
            ReportProgress($"4D {names[ia]}-{names[ib]} ({pi + 1}/{pairs.Count})",
                           0.9f * pi / pairs.Count);
            var created = new List<GameObject>();
            try
            {
                var mgrGo = NewHidden("PaperBenchmark4D", created);
                var mgr = mgrGo.AddComponent<BooleanManager4D>();
                mgr.CELLSIZE = CellSize;
                mgr.MesheA = MakeRender4D(objects[ia], Vector4.zero, created);
                mgr.MesheB = MakeRender4D(objects[ib], shift, created);
                foreach (var go in created) go.SetActive(false);

                var cut = (Action)Delegate.CreateDelegate(typeof(Action), mgr,
                    typeof(BooleanManager4D).GetMethod("CutMeshes",
                        BindingFlags.NonPublic | BindingFlags.Instance));
                double[] times = TimeCut(cut);
                var st = Stats(times);

                // Facet selection (outside the timer), same as
                // UnionBoolean / IntersectionBoolean / DifferenceBoolean.
                const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
                var t = typeof(BooleanManager4D);
                var ainB = (HashSet<FacetData4D>)t.GetField("_AinB", BF).GetValue(mgr);
                var aoutB = (HashSet<FacetData4D>)t.GetField("_AoutB", BF).GetValue(mgr);
                var binA = (HashSet<FacetData4D>)t.GetField("_BinA", BF).GetValue(mgr);
                var boutA = (HashSet<FacetData4D>)t.GetField("_BoutA", BF).GetValue(mgr);
                var union = new List<FacetData4D>(); union.AddRange(aoutB); union.AddRange(boutA);
                var inter = new List<FacetData4D>(); inter.AddRange(ainB); inter.AddRange(binA);
                var diff = new List<FacetData4D>();
                foreach (var f in ainB) diff.Add(new FacetData4D(f.FacetVert, -f.FacetNormal));
                diff.AddRange(boutA);

                var lists = new[] { union, inter, diff };
                var ops = new[] { "Union", "Intersection", "Difference" };
                bool[] inA = Inside(pts, Build4D(objects[ia], Vector4.zero));
                bool[] inB = Inside(pts, Build4D(objects[ib], shift));
                for (int k = 0; k < 3; k++)
                {
                    var acc = Accuracy(lists[k]);
                    bool[] got = Inside(pts, lists[k].ToArray());
                    int mismatch = 0;
                    for (int i = 0; i < pts.Length; i++)
                    {
                        bool exp = k == 0 ? (inA[i] || inB[i]) : k == 1 ? (inA[i] && inB[i]) : (inB[i] && !inA[i]);
                        if (exp != got[i]) mismatch++;
                    }
                    int refIndex = quick ? k : seq;
                    line(string.Join(",", names[ia], names[ib], ops[k], lists[k].Count,
                        F(st.median, "F2"), F(st.mean, "F2"), F(st.min, "F2"), F(st.max, "F2"),
                        TrialList(times),
                        F(acc.Vol, "F9"), F(Ref[refIndex], "F9"), F(acc.Vol - Ref[refIndex], "G6"),
                        F(acc.Gap, "G6"), acc.Unmatched, acc.Tj, mismatch));
                    UnityEngine.Debug.Log($"[PaperBenchmark] 4D {names[ia]}-{names[ib]} {ops[k]} facets={lists[k].Count} median_ms={F(st.median, "F1")} diff={F(acc.Vol - Ref[refIndex], "G4")} unmatched={acc.Unmatched} tj={acc.Tj} mismatch={mismatch}");
                    seq++;
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                line($"# 4D {names[ia]}-{names[ib]} FAILED: {e.Message}");
                UnityEngine.Debug.LogError(e);
                seq += 3;
            }
            finally { DestroyObjects(created); }
        }
    }

    static RenderMesh4D MakeRender4D(PaperObjects4D.ObjectData obj, Vector4 shift, List<GameObject> created)
    {
        var go = NewHidden("PaperBenchmarkMesh4D", created);
        go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>();
        var tr4 = go.AddComponent<Transform4D>();
        var rm = go.AddComponent<RenderMesh4D>();
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(RenderMesh4D).GetField("_objectTransform", BF).SetValue(rm, tr4);
        typeof(RenderMesh4D).GetField("_characterTransform", BF).SetValue(rm, tr4);
        var data = ScriptableObject.CreateInstance<MeshData4D>();
        data.hideFlags = HideFlags.HideAndDontSave;
        var verts = new Vector4[obj.VertexCount];
        for (int i = 0; i < obj.VertexCount; i++)
            verts[i] = new Vector4(obj.Vertices[i * 4], obj.Vertices[i * 4 + 1],
                                   obj.Vertices[i * 4 + 2], obj.Vertices[i * 4 + 3]) + shift;
        data.Vertices = verts;
        var faces = new Core.FacetInfo4D[obj.FacetCount];
        for (int i = 0; i < obj.FacetCount; i++)
        {
            // Set fields directly: the Core.FacetInfo4D constructor sorts the
            // indices, which would change the facet vertex order of the data.
            var fi = new Core.FacetInfo4D();
            fi.V0 = obj.FacetIndices[i * 4];
            fi.V1 = obj.FacetIndices[i * 4 + 1];
            fi.V2 = obj.FacetIndices[i * 4 + 2];
            fi.V3 = obj.FacetIndices[i * 4 + 3];
            fi.Normal = new Vector4(obj.FacetNormals[i * 4], obj.FacetNormals[i * 4 + 1],
                                    obj.FacetNormals[i * 4 + 2], obj.FacetNormals[i * 4 + 3]);
            faces[i] = fi;
        }
        data.SurfaceFaces = faces;
        typeof(RenderMesh4D).GetField("_meshData", BF).SetValue(rm, data);
        typeof(RenderMesh4D).GetMethod("InitializeData", BF).Invoke(rm, null);
        return rm;
    }

    static FacetData4D[] Build4D(PaperObjects4D.ObjectData obj, Vector4 shift){
        var r=new FacetData4D[obj.FacetCount];
        for(int i=0;i<obj.FacetCount;i++){
            Vector4 V(int vi){int b=vi*4; return new Vector4(obj.Vertices[b],obj.Vertices[b+1],obj.Vertices[b+2],obj.Vertices[b+3])+shift;}
            int fb=i*4;
            var verts=new[]{V(obj.FacetIndices[fb]),V(obj.FacetIndices[fb+1]),V(obj.FacetIndices[fb+2]),V(obj.FacetIndices[fb+3])};
            var n=new Vector4(obj.FacetNormals[fb],obj.FacetNormals[fb+1],obj.FacetNormals[fb+2],obj.FacetNormals[fb+3]);
            r[i]=new FacetData4D(verts,n);
        }
        return r;
    }
    struct Acc{public double Vol,Gap;public int Unmatched,Tj;}
    static Acc Accuracy(List<FacetData4D> facets)
    {
        double vol=0; double[] S=new double[4];
        var index=new Dictionary<string,int>(); var verts=new List<Vector4>(); var quads=new List<int[]>();
        foreach(var f in facets){
            var pts=f.FacetVert;
            double[,] e=new double[3,4];
            for(int j=0;j<3;j++){e[j,0]=pts[j+1].x-pts[0].x;e[j,1]=pts[j+1].y-pts[0].y;e[j,2]=pts[j+1].z-pts[0].z;e[j,3]=pts[j+1].w-pts[0].w;}
            double[,] g=new double[3,3];
            for(int r=0;r<3;r++)for(int c=0;c<3;c++){double s=0;for(int i=0;i<4;i++)s+=e[r,i]*e[c,i];g[r,c]=s;}
            double det=g[0,0]*(g[1,1]*g[2,2]-g[1,2]*g[2,1])-g[0,1]*(g[1,0]*g[2,2]-g[1,2]*g[2,0])+g[0,2]*(g[1,0]*g[2,1]-g[1,1]*g[2,0]);
            double area=Math.Sqrt(Math.Max(det,0))/6.0;
            vol+=area*(pts[0].x*f.FacetNormal.x+pts[0].y*f.FacetNormal.y+pts[0].z*f.FacetNormal.z+pts[0].w*f.FacetNormal.w)/4.0;
            S[0]+=area*f.FacetNormal.x;S[1]+=area*f.FacetNormal.y;S[2]+=area*f.FacetNormal.z;S[3]+=area*f.FacetNormal.w;
            var quad=new int[4];
            for(int i=0;i<4;i++){
                string key=Math.Round(pts[i].x*10000)+","+Math.Round(pts[i].y*10000)+","+Math.Round(pts[i].z*10000)+","+Math.Round(pts[i].w*10000);
                if(!index.TryGetValue(key,out int idx)){idx=verts.Count;index[key]=idx;verts.Add(pts[i]);}
                quad[i]=idx;
            }
            quads.Add(quad);
        }
        var ridgeCount=new Dictionary<string,int>(); var ridgeVerts=new Dictionary<string,int[]>();
        foreach(var q in quads)for(int omit=0;omit<4;omit++){
            var r=new List<int>(); for(int i=0;i<4;i++)if(i!=omit)r.Add(q[i]); r.Sort();
            string key=r[0]+","+r[1]+","+r[2];
            ridgeCount[key]=ridgeCount.TryGetValue(key,out int c)?c+1:1;
            if(!ridgeVerts.ContainsKey(key))ridgeVerts[key]=r.ToArray();
        }
        int unmatched=0,tj=0;
        foreach(var kv in ridgeCount){
            if(kv.Value!=1)continue; unmatched++;
            var r=ridgeVerts[kv.Key]; var A=verts[r[0]];var B=verts[r[1]];var C=verts[r[2]];
            double[] e1={B.x-A.x,B.y-A.y,B.z-A.z,B.w-A.w}, e2={C.x-A.x,C.y-A.y,C.z-A.z,C.w-A.w};
            double d00=Dot(e1,e1),d01=Dot(e1,e2),d11=Dot(e2,e2),den=d00*d11-d01*d01;
            if(Math.Abs(den)<1e-12)continue;
            float[] mn={Math.Min(A.x,Math.Min(B.x,C.x))-1e-3f,Math.Min(A.y,Math.Min(B.y,C.y))-1e-3f,Math.Min(A.z,Math.Min(B.z,C.z))-1e-3f,Math.Min(A.w,Math.Min(B.w,C.w))-1e-3f};
            float[] mx={Math.Max(A.x,Math.Max(B.x,C.x))+1e-3f,Math.Max(A.y,Math.Max(B.y,C.y))+1e-3f,Math.Max(A.z,Math.Max(B.z,C.z))+1e-3f,Math.Max(A.w,Math.Max(B.w,C.w))+1e-3f};
            for(int vi=0;vi<verts.Count;vi++){
                if(vi==r[0]||vi==r[1]||vi==r[2])continue;
                var p=verts[vi];
                if(p.x<mn[0]||p.x>mx[0]||p.y<mn[1]||p.y>mx[1]||p.z<mn[2]||p.z>mx[2]||p.w<mn[3]||p.w>mx[3])continue;
                double[] ev={p.x-A.x,p.y-A.y,p.z-A.z,p.w-A.w};
                double d20=Dot(ev,e1),d21=Dot(ev,e2);
                double v=(d11*d20-d01*d21)/den, w=(d00*d21-d01*d20)/den, u=1-v-w;
                if(Math.Min(u,Math.Min(v,w))<=1e-5||Math.Max(u,Math.Max(v,w))>=1-1e-5)continue;
                double dsq=0; double[] av={A.x,A.y,A.z,A.w}, pv={p.x,p.y,p.z,p.w};
                for(int i=0;i<4;i++){double cl=av[i]+v*e1[i]+w*e2[i]; dsq+=(pv[i]-cl)*(pv[i]-cl);}
                if(dsq<=1e-10)tj++;
            }
        }
        return new Acc{Vol=vol,Gap=Math.Sqrt(S[0]*S[0]+S[1]*S[1]+S[2]*S[2]+S[3]*S[3]),Unmatched=unmatched,Tj=tj};
    }
    static double Dot(double[] a,double[] b){double s=0;for(int i=0;i<4;i++)s+=a[i]*b[i];return s;}

    static Vector4[] SamplePoints(){
        var rng=new System.Random(0); var pts=new Vector4[3000];
        for(int i=0;i<3000;i++)pts[i]=new Vector4(
            (float)(-2.6+5.2*rng.NextDouble()),(float)(-2.6+5.2*rng.NextDouble()),
            (float)(-2.6+5.2*rng.NextDouble()),(float)(-2.6+5.2*rng.NextDouble()));
        return pts;
    }

    // Ray parity along fixed direction, same form as previous Python check.
    static bool[] Inside(Vector4[] pts, FacetData4D[] facets)
    {
        double[] D={1.0,0.317,0.731,0.193};
        double dn=Math.Sqrt(D[0]*D[0]+D[1]*D[1]+D[2]*D[2]+D[3]*D[3]);
        for(int i=0;i<4;i++)D[i]/=dn;
        var result=new bool[pts.Length];
        // Precompute facet edge matrices and inverses (columns e1,e2,e3,-D)
        int nf=facets.Length;
        var inv=new double[nf][,]; var ok=new bool[nf]; var f0=new double[nf][];
        for(int fi=0;fi<nf;fi++){
            var f=facets[fi];
            double[,] m=new double[4,4];
            double[][] cols={
                new double[]{f.FacetVert[1].x-f.FacetVert[0].x,f.FacetVert[1].y-f.FacetVert[0].y,f.FacetVert[1].z-f.FacetVert[0].z,f.FacetVert[1].w-f.FacetVert[0].w},
                new double[]{f.FacetVert[2].x-f.FacetVert[0].x,f.FacetVert[2].y-f.FacetVert[0].y,f.FacetVert[2].z-f.FacetVert[0].z,f.FacetVert[2].w-f.FacetVert[0].w},
                new double[]{f.FacetVert[3].x-f.FacetVert[0].x,f.FacetVert[3].y-f.FacetVert[0].y,f.FacetVert[3].z-f.FacetVert[0].z,f.FacetVert[3].w-f.FacetVert[0].w},
                new double[]{-D[0],-D[1],-D[2],-D[3]}};
            for(int c=0;c<4;c++)for(int r=0;r<4;r++)m[r,c]=cols[c][r];
            f0[fi]=new double[]{f.FacetVert[0].x,f.FacetVert[0].y,f.FacetVert[0].z,f.FacetVert[0].w};
            inv[fi]=Invert(m,out ok[fi]);
        }
        for(int pi=0;pi<pts.Length;pi++){
            int cnt=0; double[] p={pts[pi].x,pts[pi].y,pts[pi].z,pts[pi].w};
            for(int fi=0;fi<nf;fi++){
                if(!ok[fi])continue;
                double[] rhs=new double[4]; for(int i=0;i<4;i++)rhs[i]=p[i]-f0[fi][i];
                double[] sol=new double[4];
                for(int r=0;r<4;r++){double s=0;for(int c=0;c<4;c++)s+=inv[fi][r,c]*rhs[c];sol[r]=s;}
                double a=sol[0],b=sol[1],c2=sol[2],t=sol[3];
                if(t>1e-7&&a>=-1e-9&&b>=-1e-9&&c2>=-1e-9&&a+b+c2<=1+1e-9)cnt++;
            }
            result[pi]=(cnt%2==1);
        }
        return result;
    }

    static double[,] Invert(double[,] m,out bool ok){
        int n=4; double[,] a=new double[n,2*n];
        for(int r=0;r<n;r++){for(int c=0;c<n;c++)a[r,c]=m[r,c];a[r,n+r]=1;}
        ok=true;
        for(int c=0;c<n;c++){
            int piv=c; double best=Math.Abs(a[c,c]);
            for(int r=c+1;r<n;r++)if(Math.Abs(a[r,c])>best){best=Math.Abs(a[r,c]);piv=r;}
            if(best<1e-12){ok=false;return new double[n,n];}
            if(piv!=c)for(int k=0;k<2*n;k++){double tmp=a[c,k];a[c,k]=a[piv,k];a[piv,k]=tmp;}
            double d=a[c,c]; for(int k=0;k<2*n;k++)a[c,k]/=d;
            for(int r=0;r<n;r++){if(r==c)continue;double f=a[r,c];for(int k=0;k<2*n;k++)a[r,k]-=f*a[c,k];}
        }
        var inv=new double[n,n];
        for(int r=0;r<n;r++)for(int c=0;c<n;c++)inv[r,c]=a[r,n+c];
        return inv;
    }


    // ---------------- 3D ----------------
    static void Run3D(Action<string> line, bool quick)
    {
        var objects = new[] { PaperObjects3D.Cube(), PaperObjects3D.Pole(), PaperObjects3D.Random(), PaperObjects3D.Hollow() };
        var names = new[] { "Cube", "Pole", "Random", "Hollow Cube" };
        var shift = new Vector3(0.5f, 0.5f, 0.5f);
        var pairs = new List<(int, int)>();
        for (int ia = 0; ia < 4; ia++) for (int ib = ia; ib < 4; ib++) pairs.Add((ia, ib));
        if (quick) pairs = new List<(int, int)> { (0, 0) };

        line("# section,boolean3d");
        line("a,b,op,facets,time_ms_median,time_ms_mean,time_ms_min,time_ms_max,time_ms_trials");
        for (int pi = 0; pi < pairs.Count; pi++)
        {
            var (ia, ib) = pairs[pi];
            ReportProgress($"3D {names[ia]}-{names[ib]} ({pi + 1}/{pairs.Count})",
                           0.9f + 0.1f * pi / pairs.Count);
            var created = new List<GameObject>();
            try
            {
                var mgrGo = NewHidden("PaperBenchmark3D", created);
                var mgr = mgrGo.AddComponent<BooleanManager3D>();
                mgr.CELLSIZE = CellSize;
                mgr.MesheA = MakeRender3D(objects[ia], Vector3.zero, created);
                mgr.MesheB = MakeRender3D(objects[ib], shift, created);
                foreach (var go in created) go.SetActive(false);

                var cut = (Action)Delegate.CreateDelegate(typeof(Action), mgr,
                    typeof(BooleanManager3D).GetMethod("CutMeshes",
                        BindingFlags.NonPublic | BindingFlags.Instance));
                double[] times = TimeCut(cut);
                var st = Stats(times);

                const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
                var t = typeof(BooleanManager3D);
                var ainB = (HashSet<FacetData3D>)t.GetField("_AinB", BF).GetValue(mgr);
                var aoutB = (HashSet<FacetData3D>)t.GetField("_AoutB", BF).GetValue(mgr);
                var binA = (HashSet<FacetData3D>)t.GetField("_BinA", BF).GetValue(mgr);
                var boutA = (HashSet<FacetData3D>)t.GetField("_BoutA", BF).GetValue(mgr);
                var counts = new[]
                {
                    aoutB.Count + boutA.Count,   // Union
                    ainB.Count + binA.Count,     // Intersection
                    boutA.Count + ainB.Count,    // Difference (B - A)
                };
                var ops = new[] { "Union", "Intersection", "Difference" };
                for (int k = 0; k < 3; k++)
                {
                    line(string.Join(",", names[ia], names[ib], ops[k], counts[k],
                        F(st.median, "F2"), F(st.mean, "F2"), F(st.min, "F2"), F(st.max, "F2"),
                        TrialList(times)));
                    UnityEngine.Debug.Log($"[PaperBenchmark] 3D {names[ia]}-{names[ib]} {ops[k]} facets={counts[k]} median_ms={F(st.median, "F2")}");
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                line($"# 3D {names[ia]}-{names[ib]} FAILED: {e.Message}");
                UnityEngine.Debug.LogError(e);
            }
            finally { DestroyObjects(created); }
        }
    }

    static RenderMesh3D MakeRender3D(PaperObjects3D.ObjectData obj, Vector3 shift, List<GameObject> created)
    {
        var go = NewHidden("PaperBenchmarkMesh3D", created);
        go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>();
        var tr = go.AddComponent<Transform3D>();
        var rm = go.AddComponent<RenderMesh3D>();
        var data = ScriptableObject.CreateInstance<MeshData3D>();
        data.hideFlags = HideFlags.HideAndDontSave;
        var verts = new Vector3[obj.VertexCount];
        for (int i = 0; i < obj.VertexCount; i++)
            verts[i] = new Vector3(obj.Vertices[i * 3], obj.Vertices[i * 3 + 1],
                                   obj.Vertices[i * 3 + 2]) + shift;
        data.Vertices = verts;
        var faces = new Core.FacetInfo3D[obj.FacetCount];
        for (int i = 0; i < obj.FacetCount; i++)
        {
            // Set fields directly: the Core.FacetInfo3D constructor sorts the
            // indices, which would change the facet vertex order of the data.
            var fi = new Core.FacetInfo3D();
            fi.V0 = obj.FacetIndices[i * 3];
            fi.V1 = obj.FacetIndices[i * 3 + 1];
            fi.V2 = obj.FacetIndices[i * 3 + 2];
            fi.Normal = new Vector3(obj.FacetNormals[i * 3], obj.FacetNormals[i * 3 + 1],
                                    obj.FacetNormals[i * 3 + 2]);
            faces[i] = fi;
        }
        data.SurfaceFaces = faces;
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(RenderMesh3D).GetField("_meshData", BF).SetValue(rm, data);
        typeof(RenderMesh3D).GetField("_objectTransform", BF).SetValue(rm, tr);
        typeof(RenderMesh3D).GetField("_characterTransform", BF).SetValue(rm, tr);
        typeof(RenderMesh3D).GetMethod("InitializeData", BF).Invoke(rm, null);
        return rm;
    }
}
