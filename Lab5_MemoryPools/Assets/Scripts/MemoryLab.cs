using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

/// <summary>
/// Memory experiments: 1) three ways to spawn projectiles (Instantiate/Destroy, UnityEngine.Pool.ObjectPool, shrinking pool);
/// 2) leak analysis over 12 level visits (naive vs fixed) with Memory Profiler snapshots;
/// 3) chunk streaming with an LRU memory budget; 4) texture/audio compression settings.
/// </summary>
public class MemoryLab : MonoBehaviour
{
    public string outDir;
    readonly StringBuilder summary = new StringBuilder("experiment,variant,metric,value\n");
    static string F(double v) => v.ToString("F3", CultureInfo.InvariantCulture);
    void Put(string e, string v, string m, double x) => summary.AppendLine($"{e},{v},{m},{F(x)}");
    static double MB(long b) => b / 1048576.0;

    IEnumerator Start()
    {
        Directory.CreateDirectory(outDir);
        var prefab = Resources.Load<Projectile>("Projectile");
        for (int i = 0; i < 20; i++) yield return null;

        // ================= 1. projectile spawning =================
        var timeline = new StringBuilder("variant,frame,logic_ms,gc_bytes,pooled_objects,mono_mb\n");
        using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
        {
            string[] names = { "Instantiate_Destroy", "UnityEngine.Pool.ObjectPool", "ShrinkingPool" };
            for (int mode = 0; mode < 3; mode++)
            {
                System.GC.Collect(); yield return null;
                var unityPool = new UnityEngine.Pool.ObjectPool<Projectile>(() => Instantiate(prefab), p => p.gameObject.SetActive(true),
                    p => p.gameObject.SetActive(false), p => Destroy(p.gameObject), false, 128, 5000);
                var shrinking = new ShrinkingPool<Projectile>(prefab, 128, 128, 60);   // trim objects idle for 60 frames
                var live = new List<Projectile>(); double sum = 0, max = 0; long gsum = 0; int frames = 450, colls = System.GC.CollectionCount(0);
                int nextTrim = 0;
                for (int f = 0; f < frames; f++)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    int burst = (f >= 50 && f < 110) ? 150 : 10;           // one big burst, then a quiet phase
                    for (int k = 0; k < burst; k++)
                    {
                        Projectile p = mode == 0 ? Instantiate(prefab) : mode == 1 ? unityPool.Get() : shrinking.Get();
                        p.transform.position = Random.insideUnitSphere * 5f; p.velocity = Random.onUnitSphere * 10f; p.lifeLeft = 0.5f;
                        live.Add(p);
                    }
                    for (int i = live.Count - 1; i >= 0; i--)
                    {
                        var p = live[i]; p.lifeLeft -= 1f / 60f; p.transform.position += p.velocity * (1f / 60f);
                        if (p.lifeLeft <= 0) { if (mode == 0) Destroy(p.gameObject); else if (mode == 1) unityPool.Release(p); else shrinking.Release(p); live[i] = live[live.Count - 1]; live.RemoveAt(live.Count - 1); }
                    }
                    if (mode == 2 && f >= nextTrim) { nextTrim = f + 30; shrinking.Trim(); }
                    sw.Stop();
                    yield return null;
                    double ms = sw.Elapsed.TotalMilliseconds; sum += ms; if (ms > max) max = ms; gsum += gc.LastValue;
                    int pooled = mode == 1 ? unityPool.CountInactive : mode == 2 ? shrinking.FreeCount : 0;
                    timeline.AppendLine($"{names[mode]},{f},{F(ms)},{gc.LastValue},{pooled},{F(MB(Profiler.GetMonoUsedSizeLong()))}");
                }
                Put("spawning", names[mode], "avg_logic_ms", sum / frames); Put("spawning", names[mode], "max_logic_ms", max);
                Put("spawning", names[mode], "gc_kb_per_frame", gsum / 1024.0 / frames); Put("spawning", names[mode], "gc_collections", System.GC.CollectionCount(0) - colls);
                Put("spawning", names[mode], "idle_objects_at_end", mode == 1 ? unityPool.CountInactive : mode == 2 ? shrinking.FreeCount : 0);
                if (mode == 2) Put("spawning", names[mode], "objects_trimmed", shrinking.Destroyed);
                foreach (var p in live) Destroy(p.gameObject);
                unityPool.Clear();
                yield return null; yield return null;
            }
        }
        File.WriteAllText(Path.Combine(outDir, "spawning_timeline.csv"), timeline.ToString());

        // ================= 2. leak analysis: 12 visits to levels with 50 minimap panels each =================
        var leaks = new StringBuilder("variant,visit,render_textures,meshes,textures,static_callbacks,cached_portraits,gfx_mb,native_mb\n");
        var template = GameObject.CreatePrimitive(PrimitiveType.Sphere); template.SetActive(false);
        Snapshot("leaks_before");
        for (int fixedV = 0; fixedV < 2; fixedV++)
        {
            string variant = fixedV == 0 ? "naive" : "fixed";
            GameHub.OnSave.Clear(); GameHub.PortraitCache.Clear();
            yield return Resources.UnloadUnusedAssets(); System.GC.Collect();
            for (int visit = 0; visit <= 12; visit++)
            {
                if (visit > 0)
                {
                    var level = new GameObject("Level" + visit);
                    for (int i = 0; i < 50; i++)
                    {
                        var go = Instantiate(template, level.transform); go.SetActive(false);
                        var panel = go.AddComponent<MinimapPanel>(); panel.fixedVersion = fixedV == 1; panel.levelId = "L" + visit; go.SetActive(true);
                    }
                    yield return null;
                    foreach (var a in GameHub.OnSave) a();
                    Destroy(level); yield return null;
                    if (fixedV == 1) yield return Resources.UnloadUnusedAssets();
                    System.GC.Collect();
                }
                leaks.AppendLine(string.Join(",", variant, visit,
                    Resources.FindObjectsOfTypeAll<RenderTexture>().Length, Resources.FindObjectsOfTypeAll<Mesh>().Length,
                    Resources.FindObjectsOfTypeAll<Texture2D>().Length, GameHub.OnSave.Count, GameHub.PortraitCache.Count,
                    F(MB(Profiler.GetAllocatedMemoryForGraphicsDriver())), F(MB(Profiler.GetTotalAllocatedMemoryLong()))));
            }
            Snapshot("leaks_after_" + variant);
            yield return new WaitForSecondsRealtime(1f);
        }
        File.WriteAllText(Path.Combine(outDir, "leaks.csv"), leaks.ToString());

        // ================= 3. chunk streaming: everything resident vs LRU budget 120 MB =================
        yield return Resources.UnloadUnusedAssets();
        long all = 0; var resident = new List<Texture2D>();
        var sw2 = System.Diagnostics.Stopwatch.StartNew();
        for (int c = 0; c < 16; c++) { var t = Resources.Load<Texture2D>("Chunks/chunk" + c); resident.Add(t); all += Profiler.GetRuntimeMemorySizeLong(t); }
        sw2.Stop();
        Put("streaming", "all_16_chunks_resident", "memory_mb", MB(all)); Put("streaming", "all_16_chunks_resident", "load_ms", sw2.Elapsed.TotalMilliseconds);
        resident.Clear(); yield return Resources.UnloadUnusedAssets();
        var streamer = new BudgetStreamer(120f); long peak = 0;
        // the player walks a loop over the 4x4 chunk grid, needing the current chunk and its right/down neighbours
        int[] route = { 0, 1, 2, 3, 7, 11, 15, 14, 13, 12, 8, 4, 5, 6, 10, 9, 5, 1, 0 };
        foreach (int c in route)
        {
            streamer.Get("Chunks/chunk" + c);
            if (c % 4 < 3) streamer.Get("Chunks/chunk" + (c + 1));
            if (c < 12) streamer.Get("Chunks/chunk" + (c + 4));
            peak = System.Math.Max(peak, streamer.UsedBytes);
            yield return null;
        }
        Put("streaming", "LRU_budget_120MB", "peak_memory_mb", MB(peak));
        Put("streaming", "LRU_budget_120MB", "loads", streamer.Loads); Put("streaming", "LRU_budget_120MB", "evictions", streamer.Evictions);

        // ================= 4. compression settings =================
        foreach (var n in new[] { "tex_RGB24", "tex_DXT1", "tex_DXT1_crunched", "tex_BC7", "tex_DXT1_1024" })
        {
            var t = Resources.Load<Texture2D>("Formats/" + n);
            Put("texture_format", n + "_" + t.format, "memory_mb", MB(Profiler.GetRuntimeMemorySizeLong(t)));
        }
        foreach (var n in new[] { "sfx_PCM_44k_stereo", "sfx_PCM_22k_mono", "sfx_ADPCM_22k_mono", "sfx_Vorbis_q30", "sfx_Vorbis_q30_inmemory" })
        {
            var a = Resources.Load<AudioClip>("Formats/" + n); a.LoadAudioData(); yield return null;
            Put("audio_format", n, "memory_mb", MB(Profiler.GetRuntimeMemorySizeLong(a)));
        }

        File.WriteAllText(Path.Combine(outDir, "summary.csv"), summary.ToString());
        Debug.Log("LAB5 DONE\n" + summary);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    void Snapshot(string name)
    {
        try { Unity.Profiling.Memory.MemoryProfiler.TakeSnapshot(Path.Combine(outDir, name + ".snap"), (p, ok) => { }); }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }
    }
}
