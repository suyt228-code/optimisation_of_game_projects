using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

/// <summary>Records per-frame statistics (frame time, GC alloc, draw calls) after a warm-up and writes CSV + summary.</summary>
public class BenchmarkRecorder : MonoBehaviour
{
    public string label = "bad";
    public string outputDir = "Results";
    public int warmupFrames = 60;
    public int measureFrames = 300;

    IEnumerator Start()
    {
        Directory.CreateDirectory(outputDir);
        // Headless editor has no Game view, so render the camera into an offscreen target to get real render statistics
        if (Application.isBatchMode && Camera.main != null) Camera.main.targetTexture = new RenderTexture(320, 180, 24);
#if UNITY_EDITOR
        Profiler.logFile = Path.Combine(outputDir, label + ".raw");
        Profiler.enableBinaryLog = true;
        Profiler.enabled = true;
#endif
        using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
        using (var dc = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
        using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
        using (var setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
        using (var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
        {
            for (int i = 0; i < warmupFrames; i++) yield return null;
            var sb = new StringBuilder("frame,ms,gc_bytes,draw_calls,batches,setpass,triangles\n");
            var ft = new List<float>();
            long gcTotal = 0; long dcMax = 0, batchMax = 0, spMax = 0, trisMax = 0;
            for (int i = 0; i < measureFrames; i++)
            {
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000f;
                ft.Add(ms);
                long g = gc.LastValue; gcTotal += g;
                dcMax = System.Math.Max(dcMax, dc.LastValue);
                batchMax = System.Math.Max(batchMax, batches.LastValue);
                spMax = System.Math.Max(spMax, setpass.LastValue);
                trisMax = System.Math.Max(trisMax, tris.LastValue);
                sb.AppendLine(string.Join(",", i, ms.ToString("F3", CultureInfo.InvariantCulture), g, dc.LastValue, batches.LastValue, setpass.LastValue, tris.LastValue));
            }
            File.WriteAllText(Path.Combine(outputDir, label + "_frames.csv"), sb.ToString());
            var sorted = new List<float>(ft); sorted.Sort();
            float avg = 0; foreach (var f in ft) avg += f; avg /= ft.Count;
            float p95 = sorted[(int)(sorted.Count * 0.95f)];
            string summary = string.Format(CultureInfo.InvariantCulture,
                "label={0}\navg_ms={1:F3}\navg_fps={2:F1}\np95_ms={3:F3}\nmax_ms={4:F3}\ngc_bytes_per_frame={5}\ndraw_calls={6}\nbatches={7}\nsetpass={8}\ntriangles={9}\ngc_collections_total={10}\ntotal_memory_mb={11:F1}\n",
                label, avg, 1000f / avg, p95, sorted[sorted.Count - 1], gcTotal / ft.Count, dcMax, batchMax, spMax, trisMax,
                System.GC.CollectionCount(0), Profiler.GetTotalAllocatedMemoryLong() / 1048576.0);
            File.WriteAllText(Path.Combine(outputDir, label + "_summary.txt"), summary);
            Debug.Log("BENCH DONE\n" + summary);
        }
#if UNITY_EDITOR
        Profiler.enabled = false;
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
