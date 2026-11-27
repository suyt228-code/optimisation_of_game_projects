using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

/// <summary>
/// Automated, repeatable measurement route for the coursework (identical in the "before" and "after" states).
/// Activated only when the player is started with  -benchmark &lt;outputDir&gt; [-label name] ; otherwise does nothing.
/// Route: MainMenu → ShipsAssigment (fleet placement) → BotGame (placement + full match vs bot) → Tutorial →
/// Statistic → Settings → MainMenu. For every segment: frame time, GC allocations, draw calls (development
/// builds), memory; for every scene: load time. Startup: time from process start to the first rendered frame.
/// </summary>
public sealed class CourseworkBenchmark : MonoBehaviour
{
    string outDir, label;
    readonly StringBuilder csv = new StringBuilder("segment,metric,value\n");
    readonly StringBuilder frames = new StringBuilder("segment,frame,ms,gc_bytes\n");
    long peakSystem, peakUsed, peakGcReserved, peakTexture;
    ProfilerRecorder sysMemRec, gcResRec;

    ProfilerRecorder gcRec, dcRec, batchRec, setPassRec, usedMemRec, texMemRec, mainThreadRec;
    readonly List<(string name, ProfilerRecorder rec)> markerRecs = new List<(string, ProfilerRecorder)>();
    static readonly string[] MarkerNames =
    {
        "PlayerLoop", "BehaviourUpdate", "Canvas.SendWillRenderCanvases", "Canvas.BuildBatch",
        "PostLateUpdate.PlayerUpdateCanvases", "PostLateUpdate.PlayerSendFrameComplete", "UGUI.Rendering.RenderOverlays",
        "EventSystem.Update", "GC.Collect", "Gfx.WaitForPresentOnGfxThread", "Gfx.PresentFrame", "Camera.Render",
        "RenderLoop.Draw", "UGUI.Rendering.UpdateBatches", "Canvas.RenderSubBatch"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-benchmark");
        if (i < 0 || i + 1 >= args.Length) return;
        var go = new GameObject("CourseworkBenchmark");
        DontDestroyOnLoad(go);
        var b = go.AddComponent<CourseworkBenchmark>();
        b.outDir = args[i + 1];
        int l = Array.IndexOf(args, "-label");
        b.label = l >= 0 && l + 1 < args.Length ? args[l + 1] : "run";
        Application.runInBackground = true;      // keep measuring even if the window loses focus
        QualitySettings.vSyncCount = 0;          // uncapped frame rate so frame time reflects real cost
        Application.targetFrameRate = -1;
    }

    static string F(double v) => v.ToString("F3", CultureInfo.InvariantCulture);
    void Put(string seg, string metric, double v) => csv.AppendLine(seg + "," + metric + "," + F(v));

    // Peak memory from Unity counters (System Used Memory = whole process as seen by Unity; works in release builds)
    void SampleProcessMemory()
    {
        if (sysMemRec.Valid) peakSystem = Math.Max(peakSystem, sysMemRec.LastValue);
        if (usedMemRec.Valid) peakUsed = Math.Max(peakUsed, usedMemRec.LastValue);
        if (gcResRec.Valid) peakGcReserved = Math.Max(peakGcReserved, gcResRec.LastValue);
        if (texMemRec.Valid) peakTexture = Math.Max(peakTexture, texMemRec.LastValue);
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(outDir);
        gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        dcRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        usedMemRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        sysMemRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        gcResRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Reserved Memory");
        texMemRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory");
        mainThreadRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
        bool capture = Array.IndexOf(Environment.GetCommandLineArgs(), "-capture") >= 0;
        if (Debug.isDebugBuild && capture)
        {
            // Profiler capture of the whole route (open in Window > Analysis > Profiler > Load)
            Profiler.logFile = Path.Combine(outDir, label + ".raw");
            Profiler.enableBinaryLog = true;
            Profiler.enabled = true;
        }
        if (Debug.isDebugBuild)
        {
            // CPU markers of interest (only sampled in development builds): UI rebuilds, scripts, rendering
            var names = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(names);
            var sb = new StringBuilder();
            foreach (var h in names)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                sb.AppendLine(d.Category.Name + "\t" + d.Name);
                if (Array.IndexOf(MarkerNames, d.Name) >= 0 && !markerRecs.Exists(x => x.name == d.Name))
                {
                    var r = new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default);
                    r.Start();
                    markerRecs.Add((d.Name, r));
                }
            }
            File.WriteAllText(Path.Combine(outDir, label + "_available_markers.txt"), sb.ToString());
        }

        // ---- startup: process start -> first frame of the first scene ----
        yield return null;
        double startup;
        using (var p = Process.GetCurrentProcess()) startup = (DateTime.Now - p.StartTime).TotalMilliseconds;
        Put("startup", "time_to_first_frame_ms", startup);
        Put("startup", "first_scene_" + SceneManager.GetActiveScene().name, 1);
        Put("build", "development", Debug.isDebugBuild ? 1 : 0);

        yield return Measure("MainMenu_idle", 300, null);

        yield return Load("ShipsAssigment");
        yield return Measure("ShipsAssigment_idle", 200, null);
        yield return Measure("ShipsAssigment_place_fleet", 220, PlaceFleetOnPlacementScreen());

        yield return Load("BotGame");
        yield return Measure("BotGame_idle", 200, null);
        yield return Measure("BotGame_match", 1500, PlayBotMatch());
        if (Debug.isDebugBuild && capture)
        {
            bool done = false;
            Unity.Profiling.Memory.MemoryProfiler.TakeSnapshot(Path.Combine(outDir, label + "_BotGame.snap"), (p, ok) => done = true);
            for (int i = 0; i < 600 && !done; i++) yield return null;
        }

        yield return Load("Tutorial");
        yield return Measure("Tutorial_steps", 600, ClickTutorialNext());

        yield return Load("Statistic");
        yield return Measure("Statistic_idle", 300, null);

        yield return Load("Settings");
        yield return Measure("Settings_idle", 300, null);

        yield return Load("MainMenu");
        yield return Measure("MainMenu_return_idle", 300, null);

        Put("memory", "peak_system_used_mb", peakSystem / 1048576.0);
        Put("memory", "peak_total_used_mb", peakUsed / 1048576.0);
        Put("memory", "peak_gc_reserved_mb", peakGcReserved / 1048576.0);
        Put("memory", "peak_texture_mb", peakTexture / 1048576.0);
        Put("memory", "mono_heap_mb", Profiler.GetMonoHeapSizeLong() / 1048576.0);
        Put("memory", "total_reserved_mb", Profiler.GetTotalReservedMemoryLong() / 1048576.0);
        Put("memory", "gc_collections_total", GC.CollectionCount(0));
        File.WriteAllText(Path.Combine(outDir, label + "_summary.csv"), csv.ToString());
        File.WriteAllText(Path.Combine(outDir, label + "_frames.csv"), frames.ToString());
        Profiler.enabled = false;
        Debug.Log("BENCHMARK DONE " + outDir);
        Application.Quit();
    }

    IEnumerator Load(string scene)
    {
        var sw = Stopwatch.StartNew();
        double maxFrame = 0;
        AsyncOperation op = SceneManager.LoadSceneAsync(scene);
        while (!op.isDone) { yield return null; maxFrame = Math.Max(maxFrame, Time.unscaledDeltaTime * 1000.0); }
        yield return null;                                  // first frame of the new scene rendered
        sw.Stop();
        Put("load_" + scene, "load_ms", sw.Elapsed.TotalMilliseconds);
        SampleProcessMemory();
    }

    /// Records `count` frames while the optional driver coroutine interacts with the scene.
    IEnumerator Measure(string seg, int count, IEnumerator driver)
    {
        if (driver != null) StartCoroutine(driver);
        var t = new List<double>(count);
        long gcSum = 0, dcSum = 0, batchSum = 0, spSum = 0, dcMax = 0; double mainSum = 0;
        int gcBefore = GC.CollectionCount(0);
        var markerSum = new double[markerRecs.Count];
        var markerMax = new double[markerRecs.Count];
        for (int i = 0; i < count; i++)
        {
            yield return null;
            for (int m = 0; m < markerRecs.Count; m++)
            {
                double v = markerRecs[m].rec.Valid ? markerRecs[m].rec.LastValue / 1e6 : 0;   // ns -> ms
                markerSum[m] += v; markerMax[m] = Math.Max(markerMax[m], v);
            }
            double ms = Time.unscaledDeltaTime * 1000.0;
            t.Add(ms);
            long g = gcRec.Valid ? gcRec.LastValue : 0;
            gcSum += g; dcSum += dcRec.LastValue; batchSum += batchRec.LastValue; spSum += setPassRec.LastValue;
            dcMax = Math.Max(dcMax, dcRec.LastValue);
            if (mainThreadRec.Valid) mainSum += mainThreadRec.LastValue / 1e6;
            frames.AppendLine(seg + "," + i + "," + F(ms) + "," + g);
            if (i % 30 == 0) SampleProcessMemory();
        }
        double avg = 0; foreach (var x in t) avg += x; avg /= t.Count;
        t.Sort();
        Put(seg, "avg_frame_ms", avg);
        Put(seg, "fps", 1000.0 / avg);
        Put(seg, "p95_frame_ms", t[(int)(t.Count * 0.95)]);
        Put(seg, "p99_frame_ms", t[(int)(t.Count * 0.99)]);
        Put(seg, "max_frame_ms", t[t.Count - 1]);
        Put(seg, "gc_alloc_bytes_per_frame", gcSum / (double)count);
        Put(seg, "gc_collections", GC.CollectionCount(0) - gcBefore);
        if (dcRec.Valid) { Put(seg, "draw_calls_avg", dcSum / (double)count); Put(seg, "draw_calls_max", dcMax); }
        if (batchRec.Valid) Put(seg, "batches_avg", batchSum / (double)count);
        if (setPassRec.Valid) Put(seg, "setpass_avg", spSum / (double)count);
        if (mainThreadRec.Valid) Put(seg, "main_thread_ms_avg", mainSum / count);
        if (usedMemRec.Valid) Put(seg, "total_used_memory_mb", usedMemRec.LastValue / 1048576.0);
        if (sysMemRec.Valid) Put(seg, "system_used_memory_mb", sysMemRec.LastValue / 1048576.0);
        if (texMemRec.Valid) Put(seg, "texture_memory_mb", texMemRec.LastValue / 1048576.0);
        for (int m = 0; m < markerRecs.Count; m++)
            if (markerRecs[m].rec.Valid)
            {
                Put(seg, "marker_" + markerRecs[m].name + "_avg_ms", markerSum[m] / count);
                Put(seg, "marker_" + markerRecs[m].name + "_max_ms", markerMax[m]);
            }
    }

    // ------------------------------------------------------------------ scene drivers
    static void Click(Component c)
    {
        var b = c != null ? c.GetComponent<Button>() : null;
        if (b != null && b.interactable && b.isActiveAndEnabled) b.onClick.Invoke();
    }

    static T Field<T>(object o, string name) where T : class =>
        o?.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o) as T;

    IEnumerator PlaceFleetOnPlacementScreen()
    {
        var grid = FindFirstObjectByType<GridController>();
        if (grid == null || grid.gridRoot == null) yield break;
        foreach (Vector2Int[] ship in LocalBoard.GenerateRandomFleet(new System.Random(42)))
            foreach (Vector2Int c in ship)
            {
                for (int k = 0; k < 8; k++) yield return null;
                Click(grid.gridRoot.GetChild(c.y * 10 + c.x));
            }
    }

    IEnumerator PlayBotMatch()
    {
        var ui = FindFirstObjectByType<BotGameUIController>();
        if (ui == null) yield break;
        var f = typeof(BotGameUIController).GetField("botShotDelay", BindingFlags.Instance | BindingFlags.NonPublic);
        if (f != null) f.SetValue(ui, 0.1f);                 // same short bot delay in every run
        var player = Field<GameGridView>(ui, "playerField");
        var bot = Field<GameGridView>(ui, "botField");
        foreach (Vector2Int[] ship in LocalBoard.GenerateRandomFleet(new System.Random(42)))
            foreach (Vector2Int c in ship) { yield return null; yield return null; Click(player.cells[c.x, c.y]); }
        Click(Field<Button>(ui, "readyButton"));

        var order = new List<Vector2Int>();
        for (int x = 0; x < 10; x++) for (int y = 0; y < 10; y++) order.Add(new Vector2Int(x, y));
        var rnd = new System.Random(7);
        for (int i = order.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
        foreach (var c in order)
        {
            // wait for our turn (cell buttons are interactable only on the player's turn)
            var btn = bot.cells[c.x, c.y].GetComponent<Button>();
            int guard = 0;
            while (btn != null && !btn.interactable && guard++ < 600)
            {
                if (bot.cells[c.x, c.y].GetState() != GameCellState.Empty) break;
                yield return null;
            }
            for (int k = 0; k < 6; k++) yield return null;
            Click(bot.cells[c.x, c.y]);
        }
    }

    IEnumerator ClickTutorialNext()
    {
        var tut = FindFirstObjectByType<TutorialController>();
        var next = Field<Button>(tut, "nextButton");
        for (int i = 0; i < 8 && next != null; i++)
        {
            for (int k = 0; k < 60; k++) yield return null;
            if (next.interactable) next.onClick.Invoke();
        }
    }

    void OnDestroy()
    {
        gcRec.Dispose(); dcRec.Dispose(); batchRec.Dispose(); setPassRec.Dispose();
        usedMemRec.Dispose(); texMemRec.Dispose(); mainThreadRec.Dispose();
        sysMemRec.Dispose(); gcResRec.Dispose();
        foreach (var m in markerRecs) m.rec.Dispose();
    }
}
