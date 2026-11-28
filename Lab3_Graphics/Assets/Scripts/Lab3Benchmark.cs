using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Runs a fixed list of rendering configurations on the same scene and records frame time, draw calls, triangles, texture memory.</summary>
public class Lab3Benchmark : MonoBehaviour
{
    public string outputDir;
    public int warmup = 20, frames = 120;
    public bool bakedOnly;
    readonly StringBuilder csv = new StringBuilder("config,avg_ms,fps,p95_ms,draw_calls,setpass,triangles,vertices,shadow_casters,texture_mem_mb\n");
    Camera cam; RenderTexture rt;

    void Awake() { DontDestroyOnLoad(gameObject); }

    void Find(out LODGroup[] lods, out Light sun, out Light[] points, out GameObject props)
    {
        cam = Camera.main;
        rt = new RenderTexture(640, 360, 24); cam.targetTexture = rt;
        lods = FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        sun = GameObject.Find("Sun").GetComponent<Light>();
        var pl = new List<Light>(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Point) pl.Add(l);
        points = pl.ToArray();
        props = GameObject.Find("Props");
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(outputDir);
        Find(out var lods, out var sun, out var points, out var props);
        if (bakedOnly)
        {   // verification run: Baked scene opened directly (no scene switch during the test)
            cam.useOcclusionCulling = true; StaticBatchingUtility.Combine(props);
            for (int i = 0; i < 60; i++) yield return null;
            yield return Measure("10b_baked_direct_open");
            LightmapSettings.lightmaps = new LightmapData[0];
            yield return Measure("10c_same_scene_lightmaps_removed");
            File.WriteAllText(Path.Combine(outputDir, "graphics_baked_check.csv"), csv.ToString());
#if UNITY_EDITOR
            if (Application.isBatchMode)
                UnityEditor.EditorApplication.Exit(0);
            else
                UnityEditor.EditorApplication.ExitPlaymode();
#endif
            yield break;
        }
        System.Action<bool> setLod = on => { foreach (var g in lods) g.ForceLOD(on ? -1 : 0); };
        System.Action<bool> setPoints = on => { foreach (var p in points) p.enabled = on; };
        System.Action<LightShadows> setPointShadows = s => { foreach (var p in points) p.shadows = s; };

        // ---------- geometry optimisation ----------
        setLod(false); cam.useOcclusionCulling = false; setPoints(false); sun.shadows = LightShadows.None;
        yield return Measure("01_baseline_noLOD");
        setLod(true);
        yield return Measure("02_LOD");
        cam.useOcclusionCulling = true;
        yield return Measure("03_LOD_occlusion");
        StaticBatchingUtility.Combine(props);       // props share one material -> combined into a few batches
        yield return Measure("04_LOD_occlusion_batching");

        // ---------- lighting comparison (geometry settings fixed = config 04) ----------
        QualitySettings.shadows = ShadowQuality.HardOnly; sun.shadows = LightShadows.Hard;
        yield return Measure("05_sun_hard_shadows");
        QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.VeryHigh; sun.shadows = LightShadows.Soft;
        yield return Measure("06_sun_soft_shadows_veryhigh");
        sun.shadows = LightShadows.None; setPoints(true);
        yield return Measure("07_sun_8point_forward");
        setPointShadows(LightShadows.Hard); sun.shadows = LightShadows.Soft;
        yield return Measure("08_8point_shadows_forward");
        setPointShadows(LightShadows.None); sun.shadows = LightShadows.None;
        cam.renderingPath = RenderingPath.DeferredShading;
        yield return Measure("09_sun_8point_deferred");
        cam.renderingPath = RenderingPath.Forward;

        // ---------- baked lighting scene (same geometry, all lights baked into lightmaps) ----------
        SceneManager.LoadScene("Baked");
        yield return null; yield return null;
        Find(out lods, out sun, out points, out props);
        cam.useOcclusionCulling = true;
        StaticBatchingUtility.Combine(props);
        yield return Measure("10_baked_lighting");

        File.WriteAllText(Path.Combine(outputDir, "graphics.csv"), csv.ToString());
        Debug.Log("LAB3 DONE\n" + csv);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    IEnumerator Measure(string name)
    {
        using (var dc = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
        using (var sp = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
        using (var tr = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
        using (var vx = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count"))
        using (var sc = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count"))
        using (var tm = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory"))
        {
            for (int i = 0; i < warmup; i++) yield return null;
            var t = new List<float>(); long d = 0, s = 0, tri = 0, v = 0, cast = 0;
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                t.Add(Time.unscaledDeltaTime * 1000f);
                d += dc.LastValue; s += sp.LastValue; tri += tr.LastValue; v += vx.LastValue; cast += sc.LastValue;
            }
            float avg = 0; foreach (var x in t) avg += x; avg /= t.Count; t.Sort();
            csv.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1:F2},{2:F1},{3:F2},{4},{5},{6},{7},{8},{9:F1}",
                name, avg, 1000f / avg, t[(int)(t.Count * 0.95f)], d / frames, s / frames, tri / frames, v / frames, cast / frames, tm.LastValue / 1048576.0));
        }
        // screenshot of this configuration
        RenderTexture.active = rt; var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(outputDir, name + ".png"), tex.EncodeToPNG()); Destroy(tex);
        File.WriteAllText(Path.Combine(outputDir, "graphics_partial.csv"), csv.ToString());
    }
}
