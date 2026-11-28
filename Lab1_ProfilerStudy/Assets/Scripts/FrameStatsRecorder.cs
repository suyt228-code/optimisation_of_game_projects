using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;

/// <summary>
/// Collects frame statistics for the "asteroid field" scene: frame time, script/physics time (profiler markers),
/// GC allocations, draw calls, batches. Writes a per-frame CSV and a summary file, then quits Play Mode.
/// </summary>
public class FrameStatsRecorder : MonoBehaviour
{
    public string variant = "naive";
    public string resultsFolder = "Results";
    public int warmup = 120;
    public int frames = 400;

    static readonly string[] Markers = { "BehaviourUpdate", "FixedUpdate.PhysicsFixedUpdate", "GC.Collect", "Instantiate", "Destroy" };

    IEnumerator Start()
    {
        Directory.CreateDirectory(resultsFolder);
        // no Game view in batch mode: render the camera into an offscreen target so render counters are real
        if (Application.isBatchMode && Camera.main != null) Camera.main.targetTexture = new RenderTexture(480, 270, 24);
#if UNITY_EDITOR
        Profiler.logFile = Path.Combine(resultsFolder, variant + "_capture.raw");
        Profiler.enableBinaryLog = true;
        Profiler.enabled = true;
#endif
        var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        var dc = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        var sp = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        var markerRecs = new List<(string, ProfilerRecorder)>();
        var handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);
        foreach (var h in handles)
        {
            var d = ProfilerRecorderHandle.GetDescription(h);
            if (System.Array.IndexOf(Markers, d.Name) >= 0 && !markerRecs.Exists(m => m.Item1 == d.Name))
            {
                var r = new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default); r.Start(); markerRecs.Add((d.Name, r));
            }
        }

        for (int i = 0; i < warmup; i++) yield return null;
        int gcCountStart = System.GC.CollectionCount(0);
        var csv = new StringBuilder("frame,frame_ms,gc_bytes,draw_calls,setpass");
        foreach (var m in markerRecs) csv.Append("," + m.Item1);
        csv.AppendLine();
        var times = new List<double>(); long gcTotal = 0, dcSum = 0, spSum = 0;
        var markerSum = new double[markerRecs.Count];
        for (int i = 0; i < frames; i++)
        {
            yield return null;
            double ms = Time.unscaledDeltaTime * 1000.0; times.Add(ms);
            gcTotal += gc.LastValue; dcSum += dc.LastValue; spSum += sp.LastValue;
            csv.Append(i).Append(',').Append(ms.ToString("F3", CultureInfo.InvariantCulture)).Append(',').Append(gc.LastValue)
               .Append(',').Append(dc.LastValue).Append(',').Append(sp.LastValue);
            for (int m = 0; m < markerRecs.Count; m++)
            {
                double v = markerRecs[m].Item2.LastValue / 1e6; markerSum[m] += v;
                csv.Append(',').Append(v.ToString("F3", CultureInfo.InvariantCulture));
            }
            csv.AppendLine();
        }
        File.WriteAllText(Path.Combine(resultsFolder, variant + "_frames.csv"), csv.ToString());
        var sorted = new List<double>(times); sorted.Sort();
        double avg = 0; foreach (var t in times) avg += t; avg /= times.Count;
        var sum = new StringBuilder();
        void Put(string k, double v) => sum.AppendLine(k + "=" + v.ToString("F3", CultureInfo.InvariantCulture));
        Put("avg_frame_ms", avg); Put("fps", 1000 / avg);
        Put("median_frame_ms", sorted[sorted.Count / 2]); Put("p99_frame_ms", sorted[(int)(sorted.Count * 0.99)]);
        Put("max_frame_ms", sorted[sorted.Count - 1]);
        Put("gc_kb_per_frame", gcTotal / (double)frames / 1024.0);
        Put("gc_collections", System.GC.CollectionCount(0) - gcCountStart);
        Put("draw_calls", dcSum / (double)frames); Put("setpass", spSum / (double)frames);
        for (int m = 0; m < markerRecs.Count; m++) Put("ms_" + markerRecs[m].Item1, markerSum[m] / frames);
        Put("mono_used_mb", Profiler.GetMonoUsedSizeLong() / 1048576.0);
        File.WriteAllText(Path.Combine(resultsFolder, variant + "_summary.txt"), sum.ToString());
        Debug.Log("STATS DONE " + variant + "\n" + sum);
#if UNITY_EDITOR
        Profiler.enabled = false;
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }
}
