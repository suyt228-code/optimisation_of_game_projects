using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

/// <summary>
/// Tower-defense prototype + architecture experiments (runs in Play Mode, writes Results/experiments.csv):
/// 1) blocking vs awaited asset loading; 2) heavy computation on the main thread vs a background thread (Awaitable);
/// 3) per-enemy path search vs cached flow field; 4) Instantiate/Destroy vs Factory + ObjectPool;
/// 5) eager vs lazy skins; 6) FindObjectsByType lookups vs Service Locator.
/// </summary>
public class TowerDefenseLab : MonoBehaviour
{
    public Enemy enemyPrefab;
    public string outDir;
    readonly StringBuilder csv = new StringBuilder("experiment,variant,metric,value\n");
    void Put(string e, string v, string m, double x) => csv.AppendLine($"{e},{v},{m},{x.ToString("F3", CultureInfo.InvariantCulture)}");
    readonly string[] clips = { "music0", "music1", "music2", "music3", "music4", "music5", "music6", "music7" };

    async void Start()
    {
        Directory.CreateDirectory(outDir);
        if (enemyPrefab == null) enemyPrefab = Resources.Load<Enemy>("Enemy");
        Services.Clear();
        var channel = ScriptableObject.CreateInstance<WaveEventChannel>();
        Services.Register(channel);
        var field = new FlowField(48, 48, new Vector2Int(47, 47));
        Services.Register(field);
        for (int i = 0; i < 30; i++) await Awaitable.NextFrameAsync();

        // ===== 1. blocking vs awaited loading of 8 audio clips =====
        var sw = Stopwatch.StartNew();
        foreach (var c in clips) { var a = Resources.Load<AudioClip>("Audio/" + c); a.LoadAudioData(); }
        sw.Stop();
        Put("loading", "blocking_Resources.Load", "longest_frame_ms", sw.Elapsed.TotalMilliseconds);
        await Resources.UnloadUnusedAssets(); await Awaitable.NextFrameAsync();
        double longest = 0; float t0 = Time.realtimeSinceStartup;
        foreach (var c in clips)
        {
            var req = Resources.LoadAsync<AudioClip>("Audio/" + c);
            while (!req.isDone) { await Awaitable.NextFrameAsync(); longest = System.Math.Max(longest, Time.unscaledDeltaTime * 1000); }
        }
        Put("loading", "await_Resources.LoadAsync", "longest_frame_ms", longest);
        Put("loading", "await_Resources.LoadAsync", "total_s", Time.realtimeSinceStartup - t0);

        // ===== 2. heavy computation (threat heat-map over 512x512 cells) on main vs background thread =====
        float[] heat = new float[512 * 512];
        sw.Restart(); ComputeHeat(heat); sw.Stop();
        Put("threading", "main_thread", "main_thread_block_ms", sw.Elapsed.TotalMilliseconds);
        for (int i = 0; i < 5; i++) await Awaitable.NextFrameAsync();   // let the blocked frame pass before measuring
        double frameMax = 0; var swAll = Stopwatch.StartNew();
        var job = ComputeOnBackground(heat);
        while (!job.IsCompleted) { await Awaitable.NextFrameAsync(); frameMax = System.Math.Max(frameMax, Time.unscaledDeltaTime * 1000); }
        swAll.Stop();
        Put("threading", "Awaitable.BackgroundThreadAsync", "longest_frame_ms", frameMax);
        Put("threading", "Awaitable.BackgroundThreadAsync", "result_ready_ms", swAll.Elapsed.TotalMilliseconds);

        // ===== 3. path finding: BFS per enemy per frame vs cached flow field =====
        var rnd = new System.Random(4);
        for (int i = 0; i < 300; i++) field.SetBlocked(new Vector2Int(rnd.Next(1, 46), rnd.Next(1, 46)), true);
        var cells = new Vector2Int[200]; for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2Int(rnd.Next(0, 10), rnd.Next(0, 10));
        sw.Restart(); for (int f = 0; f < 20; f++) foreach (var c in cells) field.NextStepUncached(c); sw.Stop();
        Put("caching", "bfs_per_enemy", "ms_per_frame_200_enemies", sw.Elapsed.TotalMilliseconds / 20);
        int before = field.Rebuilds;
        sw.Restart(); for (int f = 0; f < 20; f++) { if (f == 10) field.SetBlocked(new Vector2Int(20, 20), true); foreach (var c in cells) field.NextStep(c); } sw.Stop();
        Put("caching", "cached_flow_field", "ms_per_frame_200_enemies", sw.Elapsed.TotalMilliseconds / 20);
        Put("caching", "cached_flow_field", "rebuilds_in_20_frames", field.Rebuilds - before);

        // ===== 4. Instantiate/Destroy vs Factory + ObjectPool (waves of enemies) =====
        using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
        {
            for (int mode = 0; mode < 2; mode++)
            {
                var factory = new EnemyFactory(enemyPrefab, 64);
                var alive = new List<Enemy>(); long gcSum = 0; double spawnSum = 0, spawnMax = 0; int frames = 240;
                int gcCount = System.GC.CollectionCount(0);
                for (int f = 0; f < frames; f++)
                {
                    var s = Stopwatch.StartNew();
                    int burst = (f % 60 < 10) ? 40 : 4;
                    for (int k = 0; k < burst; k++)
                    {
                        var cell = new Vector2Int(rnd.Next(0, 6), rnd.Next(0, 6));
                        Enemy e;
                        if (mode == 0) { e = Instantiate(enemyPrefab); e.Init(cell, 4f, 10); }
                        else e = factory.Spawn((EnemyKind)(k % 3), cell);
                        alive.Add(e);
                    }
                    while (alive.Count > 400) { var e = alive[0]; alive.RemoveAt(0); if (mode == 0) Destroy(e.gameObject); else factory.Release(e); }
                    foreach (var e in alive) e.Tick(Time.deltaTime);
                    s.Stop(); spawnSum += s.Elapsed.TotalMilliseconds; spawnMax = System.Math.Max(spawnMax, s.Elapsed.TotalMilliseconds);
                    await Awaitable.NextFrameAsync(); gcSum += gc.LastValue;
                }
                string v = mode == 0 ? "Instantiate_Destroy" : "Factory_ObjectPool";
                Put("pooling", v, "avg_ms_per_frame", spawnSum / frames); Put("pooling", v, "max_ms_per_frame", spawnMax);
                Put("pooling", v, "gc_kb_per_frame", gcSum / 1024.0 / frames); Put("pooling", v, "gc_collections", System.GC.CollectionCount(0) - gcCount);
                Put("pooling", v, "objects_created", mode == 0 ? 0 : factory.Created);
                foreach (var e in alive) if (mode == 0) Destroy(e.gameObject); else factory.Release(e);
                await Awaitable.NextFrameAsync();
            }
        }

        // ===== 5. eager vs lazy tower skins =====
        string[] skinNames = { "skin0", "skin1", "skin2", "skin3", "skin4", "skin5", "skin6", "skin7" };
        await Resources.UnloadUnusedAssets();
        long eager = 0; foreach (var n in skinNames) eager += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(Resources.Load<Texture2D>("Skins/" + n));
        await Resources.UnloadUnusedAssets();
        var lib = new SkinLibrary(skinNames);
        long lazy = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(lib.Get("skin0"));   // only the skin of the built tower
        Put("lazy_loading", "eager_8_skins", "memory_mb", eager / 1048576.0);
        Put("lazy_loading", "Lazy<T>_used_skins", "memory_mb", lazy / 1048576.0);
        Put("lazy_loading", "Lazy<T>_used_skins", "loaded_count", lib.LoadedCount);

        // ===== 6. scene search vs service locator (1000 lookups) =====
        sw.Restart(); for (int i = 0; i < 1000; i++) FindAnyObjectByType<TowerDefenseLab>(); sw.Stop();
        Put("lookup", "FindAnyObjectByType_x1000", "ms", sw.Elapsed.TotalMilliseconds);
        sw.Restart(); for (int i = 0; i < 1000; i++) Services.Get<FlowField>(); sw.Stop();
        Put("lookup", "ServiceLocator_x1000", "ms", sw.Elapsed.TotalMilliseconds);
        int kills = 0; channel.EnemyKilled += r => kills += r; for (int i = 0; i < 100; i++) channel.RaiseKill(5);
        Put("observer", "event_channel", "reward_received", kills);

        File.WriteAllText(Path.Combine(outDir, "experiments.csv"), csv.ToString());
        UnityEngine.Debug.Log("LAB2 DONE\n" + csv);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    static void ComputeHeat(float[] heat)
    {
        // every cell accumulates influence of 40 towers (sqrt + exp) — ~10 M operations
        for (int i = 0; i < heat.Length; i++)
        {
            float x = i % 512, y = i / 512, s = 0;
            for (int t = 0; t < 40; t++) { float dx = x - (t * 37 % 512), dy = y - (t * 91 % 512); s += Mathf.Exp(-Mathf.Sqrt(dx * dx + dy * dy) * 0.02f); }
            heat[i] = s;
        }
    }

    static async Awaitable ComputeOnBackground(float[] heat)
    {
        await Awaitable.BackgroundThreadAsync();   // continue on a worker thread
        ComputeHeat(heat);
        await Awaitable.MainThreadAsync();         // back to the main thread to apply results
    }
}
