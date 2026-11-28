using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

/// <summary>Runs the architecture experiments in sequence inside Play Mode and writes results.csv.</summary>
public class Lab2Benchmark : MonoBehaviour
{
    public Bullet bulletPrefab;
    public string outputDir;
    readonly StringBuilder report = new StringBuilder("experiment,variant,metric,value\n");
    static string F(double d) { return d.ToString("F3", CultureInfo.InvariantCulture); }
    void Add(string exp, string variant, string metric, double v) { report.AppendLine(exp + "," + variant + "," + metric + "," + F(v)); }

    IEnumerator Start()
    {
        Directory.CreateDirectory(outputDir);
        if (bulletPrefab == null) bulletPrefab = Resources.Load<Bullet>("Bullet");
        string[] names = { "tex0", "tex1", "tex2", "tex3", "tex4", "tex5" };
        for (int i = 0; i < 30; i++) yield return null;

        // ===== 1. Sync vs async loading (frame hitch) =====
        ResourceManager.Instance.UnloadAll(); yield return null; yield return null;
        var sw = Stopwatch.StartNew();
        foreach (var n in names) ResourceManager.Instance.GetLazy(n);   // all six in a single frame
        sw.Stop();
        yield return null;
        Add("loading", "sync_all_in_one_frame", "longest_frame_ms", sw.Elapsed.TotalMilliseconds);
        ResourceManager.Instance.UnloadAll(); yield return null; yield return null;

        double maxFrame = 0; float t0 = Time.realtimeSinceStartup; int frameCount = 0;
        for (int k = 0; k < names.Length; k++)
        {
            StartCoroutine(ResourceManager.Instance.LoadAsync(names[k], null));
            while (ResourceManager.Instance.CachedCount < k + 1)
            {
                var f0 = Stopwatch.StartNew(); yield return null; frameCount++;
                double ms = Time.unscaledDeltaTime * 1000.0; if (ms > maxFrame) maxFrame = ms;
            }
        }
        Add("loading", "async_coroutine", "longest_frame_ms", maxFrame);
        Add("loading", "async_coroutine", "frames_used", frameCount);
        Add("loading", "async_coroutine", "total_load_s", Time.realtimeSinceStartup - t0);

        // ===== 2. Eager vs lazy memory =====
        ResourceManager.Instance.UnloadAll(); yield return null; yield return null;
        long eager = 0;
        foreach (var n in names) eager += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(ResourceManager.Instance.GetLazy(n));
        ResourceManager.Instance.UnloadAll(); yield return null; yield return null;
        long lazy = 0;   // first level only needs two sprites; others are loaded when requested
        lazy += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(ResourceManager.Instance.GetLazy("tex0"));
        lazy += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(ResourceManager.Instance.GetLazy("tex1"));
        Add("lazy_loading", "eager_6_textures", "memory_mb", eager / 1048576.0);
        Add("lazy_loading", "lazy_2_textures", "memory_mb", lazy / 1048576.0);
        // repeated request served from cache
        sw.Restart(); for (int i = 0; i < 1000; i++) ResourceManager.Instance.GetLazy("tex0"); sw.Stop();
        Add("lazy_loading", "cached_lookup_x1000", "ms", sw.Elapsed.TotalMilliseconds);

        // ===== 3. Caching heavy computation =====
        var asteroids = new Vector3[3000]; var rnd = new System.Random(1);
        for (int i = 0; i < asteroids.Length; i++) asteroids[i] = new Vector3((float)rnd.NextDouble() * 100, 0, (float)rnd.NextDouble() * 100);
        Vector3 player = new Vector3(50, 0, 50);
        System.Func<int> heavy = () =>
        {   // "threat ranking": sort all asteroids by distance to player
            var idx = new int[asteroids.Length]; var key = new float[asteroids.Length];
            for (int i = 0; i < idx.Length; i++) { idx[i] = i; key[i] = (asteroids[i] - player).sqrMagnitude; }
            System.Array.Sort(key, idx); return idx[0];
        };
        int frames = 300; int cached = -1;
        sw.Restart(); for (int f = 0; f < frames; f++) heavy(); sw.Stop();
        Add("caching", "recompute_every_frame", "ms_per_frame", sw.Elapsed.TotalMilliseconds / frames);
        sw.Restart();
        for (int f = 0; f < frames; f++) { if (f % 30 == 0) cached = heavy(); }   // recompute only when data is 'dirty'
        sw.Stop();
        Add("caching", "cached_30_frame_interval", "ms_per_frame", sw.Elapsed.TotalMilliseconds / frames);

        // ===== 4. Object pool vs Instantiate/Destroy =====
        var gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        var pool = new ObjectPool<Bullet>(bulletPrefab, 50);
        for (int mode = 0; mode < 2; mode++)
        {
            var live = new Queue<Bullet>(); long gc = 0; double sum = 0, max = 0; int N = 200;
            int collBefore = System.GC.CollectionCount(0);
            for (int f = 0; f < N; f++)
            {
                var spawn = Stopwatch.StartNew();
                for (int k = 0; k < 50; k++)
                {
                    Bullet b = mode == 0 ? Instantiate(bulletPrefab) : pool.Get();
                    b.transform.position = Random.insideUnitSphere * 10; b.life = 30; live.Enqueue(b);
                }
                while (live.Count > 50 * 30) { var o = live.Dequeue(); if (mode == 0) Destroy(o.gameObject); else pool.Release(o); }
                spawn.Stop();
                yield return null; gc += gcRec.LastValue;
                double ms = spawn.Elapsed.TotalMilliseconds; sum += ms; if (ms > max) max = ms;
            }
            string v = mode == 0 ? "instantiate_destroy" : "object_pool";
            Add("pooling", v, "avg_spawn_ms", sum / N); Add("pooling", v, "max_spawn_ms", max);
            Add("pooling", v, "gc_kb_per_frame", gc / (double)N / 1024.0);
            Add("pooling", v, "gc_collections", System.GC.CollectionCount(0) - collBefore);
            while (live.Count > 0) { var o = live.Dequeue(); if (mode == 0) Destroy(o.gameObject); else pool.Release(o); }
            yield return null; yield return null;
        }
        Add("pooling", "object_pool", "objects_created_total", pool.CreatedTotal);
        Add("pooling", "instantiate_destroy", "objects_created_total", 200 * 50);

        // ===== 5. Observer (event) vs polling UI =====
        int listeners = 5000; int[] shown = new int[listeners]; int polled = 0;
        System.Action<int> handler = s => { for (int i = 0; i < listeners; i++) shown[i] = s; };
        EventBus.Clear();
        sw.Restart();
        for (int f = 0; f < 600; f++)
        {   // every UI element checks the score each frame
            int score = GameManager.Instance.Score;
            for (int i = 0; i < listeners; i++) if (shown[i] != score) { shown[i] = score; polled++; }
            if (f % 60 == 0) GameManager.Instance.AddScore(10);
        }
        sw.Stop(); Add("observer", "polling_every_frame", "ms_600_frames", sw.Elapsed.TotalMilliseconds);
        EventBus.ScoreChanged += handler;
        sw.Restart();
        for (int f = 0; f < 600; f++) { if (f % 60 == 0) GameManager.Instance.AddScore(10); }
        sw.Stop(); Add("observer", "event_driven", "ms_600_frames", sw.Elapsed.TotalMilliseconds);

        File.WriteAllText(Path.Combine(outputDir, "results.csv"), report.ToString());
        UnityEngine.Debug.Log("LAB2 DONE\n" + report);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }
}

