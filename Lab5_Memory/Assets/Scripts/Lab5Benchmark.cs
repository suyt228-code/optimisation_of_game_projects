using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

public class Lab5Benchmark : MonoBehaviour
{
    public string outputDir;
    readonly StringBuilder summary = new StringBuilder("experiment,variant,metric,value\n");
    static string F(double d) => d.ToString("F3", CultureInfo.InvariantCulture);
    void Add(string e, string v, string m, double x) { summary.AppendLine($"{e},{v},{m},{F(x)}"); }
    static double MB(long b) => b / 1048576.0;
    void Save() { File.WriteAllText(Path.Combine(outputDir, "summary.csv"), summary.ToString()); }

    IEnumerator Start()
    {
        Directory.CreateDirectory(outputDir);
        var enemyPrefab = Resources.Load<Enemy>("Enemy");
        for (int i = 0; i < 30; i++) yield return null;

        // ================= 1. Object pooling vs Instantiate/Destroy under mass spawning =================
        var timeline = new StringBuilder("variant,frame,frame_ms,gc_alloc_kb,mono_used_mb,active\n");
        using (var gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
        {
            for (int mode = 0; mode < 2; mode++)
            {
                string variant = mode == 0 ? "instantiate_destroy" : "object_pool";
                System.GC.Collect(); yield return null;
                var pool = mode == 1 ? new ObjectPool<Enemy>(enemyPrefab, 200, growStep: 64) : null;
                var live = new List<Enemy>(4096);
                int gcBefore = System.GC.CollectionCount(0); long gcSum = 0; double sum = 0, max = 0; int N = 400;
                long monoPeak = 0;
                for (int f = 0; f < N; f++)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    int wave = (f % 100 < 20) ? 120 : 20;                    // periodic mass waves
                    for (int k = 0; k < wave; k++)
                    {
                        var e = mode == 0 ? Instantiate(enemyPrefab) : pool.Get();
                        e.transform.position = Random.insideUnitSphere * 30; e.life = Random.Range(0.3f, 1.2f); e.vel = Random.onUnitSphere;
                        live.Add(e);
                    }
                    for (int i = live.Count - 1; i >= 0; i--)
                    {
                        var e = live[i]; e.life -= 1f / 60f; e.transform.position += e.vel * 0.1f;
                        if (e.life <= 0) { if (mode == 0) Destroy(e.gameObject); else pool.Release(e); live[i] = live[live.Count - 1]; live.RemoveAt(live.Count - 1); }
                    }
                    sw.Stop();
                    yield return null;
                    double ms = sw.Elapsed.TotalMilliseconds; sum += ms; if (ms > max) max = ms;
                    long g = gcRec.LastValue; gcSum += g;
                    long mono = Profiler.GetMonoUsedSizeLong(); if (mono > monoPeak) monoPeak = mono;
                    timeline.AppendLine($"{variant},{f},{F(ms)},{F(g / 1024.0)},{F(MB(mono))},{live.Count}");
                }
                Add("pooling", variant, "avg_logic_ms", sum / N);
                Add("pooling", variant, "max_logic_ms", max);
                Add("pooling", variant, "gc_alloc_kb_per_frame", gcSum / (double)N / 1024.0);
                Add("pooling", variant, "gc_collections", System.GC.CollectionCount(0) - gcBefore);
                Add("pooling", variant, "mono_peak_mb", MB(monoPeak));
                Add("pooling", variant, "objects_instantiated", mode == 0 ? 0 : pool.Created);
                if (mode == 1) Add("pooling", variant, "pool_expansions", pool.Expansions);
                foreach (var e in live) if (mode == 0) Destroy(e.gameObject); else pool.Release(e);
                live.Clear();
                yield return null; yield return null;
            }
        }
        File.WriteAllText(Path.Combine(outputDir, "pool_timeline.csv"), timeline.ToString());
        Save();

        // ================= 2. Memory leak analysis: load/unload level cycles =================
        var leakCsv = new StringBuilder("variant,cycle,textures,materials,meshes,event_subscribers,mono_used_mb,native_alloc_mb,gfx_mb\n");
        var prim = GameObject.CreatePrimitive(PrimitiveType.Cube); prim.SetActive(false);
        TakeSnapshot("before_leak_test");
        for (int fixedV = 0; fixedV < 2; fixedV++)
        {
            string variant = fixedV == 0 ? "leaky" : "fixed";
            GameEvents.Reset(); LevelCache.LevelData.Clear();
            yield return Resources.UnloadUnusedAssets(); System.GC.Collect();
            for (int cycle = 0; cycle <= 10; cycle++)
            {
                if (cycle > 0)
                {
                    // load level: 100 objects with runtime-created assets
                    var level = new GameObject("Level");
                    for (int i = 0; i < 100; i++)
                    {
                        var o = Instantiate(prim, level.transform); o.SetActive(false);
                        var l = o.AddComponent<LeakyLevelObject>(); l.fixedVersion = fixedV == 1; o.SetActive(true);
                    }
                    for (int i = 0; i < 5; i++) { GameEvents.Tick(); yield return null; }
                    // unload level
                    Destroy(level); yield return null;
                    if (fixedV == 1) { yield return Resources.UnloadUnusedAssets(); System.GC.Collect(); }
                    else System.GC.Collect();
                }
                leakCsv.AppendLine(string.Join(",", variant, cycle,
                    Resources.FindObjectsOfTypeAll<Texture2D>().Length, Resources.FindObjectsOfTypeAll<Material>().Length,
                    Resources.FindObjectsOfTypeAll<Mesh>().Length, GameEvents.SubscriberCount,
                    F(MB(Profiler.GetMonoUsedSizeLong())), F(MB(Profiler.GetTotalAllocatedMemoryLong())), F(MB(Profiler.GetAllocatedMemoryForGraphicsDriver()))));
            }
            TakeSnapshot("after_" + variant);
            yield return new WaitForSecondsRealtime(1f);
        }
        File.WriteAllText(Path.Combine(outputDir, "leaks.csv"), leakCsv.ToString());

        // ================= 3. Asset loading: all-at-once vs streaming by zone =================
        int zones = 10;
        System.Func<long> texMem = () => { long s = 0; foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) if (t.name.StartsWith("zone")) s += Profiler.GetRuntimeMemorySizeLong(t); return s; };
        var loaded = new Dictionary<int, Texture2D>();
        yield return Resources.UnloadUnusedAssets();
        var swl = System.Diagnostics.Stopwatch.StartNew();
        for (int z = 0; z < zones; z++) loaded[z] = Resources.Load<Texture2D>("Zones/zone" + z);
        swl.Stop();
        Add("streaming", "load_all_zones", "texture_mem_mb", MB(texMem()));
        Add("streaming", "load_all_zones", "load_ms", swl.Elapsed.TotalMilliseconds);
        loaded.Clear(); yield return Resources.UnloadUnusedAssets();
        // player walks through zones 0..9, only current +-1 kept in memory, async loads
        long peak = 0; double maxFrame = 0;
        for (int cur = 0; cur < zones; cur++)
        {
            for (int z = cur - 1; z <= cur + 1; z++)
                if (z >= 0 && z < zones && !loaded.ContainsKey(z))
                {
                    var req = Resources.LoadAsync<Texture2D>("Zones/zone" + z);
                    while (!req.isDone) { yield return null; maxFrame = System.Math.Max(maxFrame, Time.unscaledDeltaTime * 1000); }
                    loaded[z] = (Texture2D)req.asset;
                }
            var far = new List<int>(); foreach (var k in loaded.Keys) if (Mathf.Abs(k - cur) > 1) far.Add(k);
            foreach (var k in far) { Resources.UnloadAsset(loaded[k]); loaded.Remove(k); }
            peak = System.Math.Max(peak, texMem());
            yield return null;
        }
        Add("streaming", "stream_3_zones_async", "peak_texture_mem_mb", MB(peak));
        Add("streaming", "stream_3_zones_async", "max_frame_ms", maxFrame);

        // ================= 4. Compression: textures and audio =================
        string[] texVariants = { "tex_rgba32", "tex_rgba32_mips", "tex_dxt5", "tex_bc7", "tex_dxt1_1024" };
        foreach (var v in texVariants) { var t = Resources.Load<Texture2D>("Compression/" + v); Add("texture_compression", v + "_" + t.format, "runtime_mb", MB(Profiler.GetRuntimeMemorySizeLong(t))); }
        string[] audioVariants = { "audio_pcm", "audio_adpcm", "audio_vorbis", "audio_vorbis_streaming" };
        foreach (var v in audioVariants)
        {
            var a = Resources.Load<AudioClip>("Compression/" + v);
            if (a.loadType != AudioClipLoadType.Streaming) a.LoadAudioData();
            yield return null;
            Add("audio_compression", v, "runtime_mb", MB(Profiler.GetRuntimeMemorySizeLong(a)));
        }
        Save();
        Debug.Log("LAB5 DONE\n" + summary);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    void TakeSnapshot(string name)
    {
        try
        {
            Unity.Profiling.Memory.MemoryProfiler.TakeSnapshot(Path.Combine(outputDir, name + ".snap"),
                (p, ok) => Debug.Log("snapshot " + p + " " + ok),
                Unity.Profiling.Memory.CaptureFlags.ManagedObjects | Unity.Profiling.Memory.CaptureFlags.NativeObjects);
        }
        catch (System.Exception e) { Debug.LogWarning("snapshot failed: " + e.Message); }
    }
}
