using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// "Ancient city" scene: 576 stone columns (LOD Group with 4 levels + cross-fade), canyon walls as occluders,
/// directional light and 6 spot lights. Runs a list of configurations and records frame time and render counters.
/// </summary>
public class RenderBench : MonoBehaviour
{
    public string outDir;
    public bool bakedCheck;
    const int Warm = 15, Frames = 100;
    readonly StringBuilder csv = new StringBuilder("config,avg_ms,median_ms,p95_ms,draw_calls,batches,setpass,triangles,shadow_casters,visible_renderers\n");
    Camera cam; RenderTexture rt;
    LODGroup[] lods; Light sun; Light[] spots; Renderer[] columnRenderers; Material columnMat;

    void Awake() { DontDestroyOnLoad(gameObject); }

    void Grab()
    {
        cam = Camera.main; rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt;
        lods = FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        sun = GameObject.Find("Sun").GetComponent<Light>();
        var s = new List<Light>(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Spot) s.Add(l);
        spots = s.ToArray();
        var rs = new List<Renderer>(); foreach (var g in lods) rs.AddRange(g.GetComponentsInChildren<Renderer>());
        columnRenderers = rs.ToArray(); columnMat = columnRenderers[0].sharedMaterial;
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(outDir);
        Grab();
        if (bakedCheck) { yield return BakedPart(); yield break; }

        void Lod(bool on) { foreach (var g in lods) { g.ForceLOD(on ? -1 : 0); } }
        void Spots(bool on) { foreach (var l in spots) l.enabled = on; }

        // ---------- geometry ----------
        Lod(false); columnMat.enableInstancing = false; cam.useOcclusionCulling = false; Spots(false); sun.shadows = LightShadows.None;
        yield return Run("A1_no_LOD");
        Lod(true);
        yield return Run("A2_LOD_4_levels");
        foreach (var g in lods) g.fadeMode = LODFadeMode.CrossFade;
        yield return Run("A3_LOD_crossfade");
        foreach (var g in lods) g.fadeMode = LODFadeMode.None;
        columnMat.enableInstancing = true;
        yield return Run("A4_LOD_GPU_instancing");
        cam.useOcclusionCulling = true;
        yield return Run("A5_LOD_instancing_occlusion");

        // ---------- lighting (geometry fixed = A5) ----------
        QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowDistance = 150; sun.shadows = LightShadows.Soft;
        yield return Run("B1_sun_shadows_distance150");
        QualitySettings.shadowDistance = 40;
        yield return Run("B2_sun_shadows_distance40");
        QualitySettings.shadowCascades = 1;
        yield return Run("B3_shadows_distance40_1cascade");
        sun.shadows = LightShadows.None; Spots(true); QualitySettings.pixelLightCount = 8;
        yield return Run("B4_6spots_forward_pixel8");
        QualitySettings.pixelLightCount = 2;
        yield return Run("B5_6spots_forward_pixel2");
        QualitySettings.pixelLightCount = 8; cam.renderingPath = RenderingPath.DeferredShading;
        yield return Run("B6_6spots_deferred");
        cam.renderingPath = RenderingPath.Forward; Spots(false);

        File.WriteAllText(Path.Combine(outDir, "render_configs.csv"), csv.ToString());
        Debug.Log("LAB3 DONE\n" + csv);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    IEnumerator BakedPart()
    {
        // scene loaded with Shadowmask-baked lighting (spots + sun as Mixed lights)
        cam.useOcclusionCulling = true; columnMat.enableInstancing = true;
        foreach (var l in spots) l.enabled = true;
        yield return Run("C1_mixed_shadowmask_baked");
        foreach (var l in spots) l.enabled = false;
        sun.shadows = LightShadows.None;
        yield return Run("C2_baked_only_no_realtime");
        File.WriteAllText(Path.Combine(outDir, "render_baked.csv"), csv.ToString());
#if UNITY_EDITOR
        if (Application.isBatchMode)
            UnityEditor.EditorApplication.Exit(0);
        else
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    IEnumerator Run(string name)
    {
        using var dc = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        using var bt = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        using var sp = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        using var tr = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        using var sc = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
        using var vr = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Visible Skinned Meshes Count");
        for (int i = 0; i < Warm; i++) yield return null;
        var t = new List<float>(); double d = 0, b = 0, s = 0, tri = 0, cast = 0;
        for (int i = 0; i < Frames; i++)
        {
            yield return null;
            t.Add(Time.unscaledDeltaTime * 1000f);
            d += dc.LastValue; b += bt.LastValue; s += sp.LastValue; tri += tr.LastValue; cast += sc.LastValue;
        }
        int visible = 0; foreach (var r in columnRenderers) if (r.isVisible) visible++;
        float avg = 0; foreach (var x in t) avg += x; avg /= t.Count; t.Sort();
        csv.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1:F2},{2:F2},{3:F2},{4:F0},{5:F0},{6:F0},{7:F0},{8:F0},{9}",
            name, avg, t[t.Count / 2], t[(int)(t.Count * 0.95f)], d / Frames, b / Frames, s / Frames, tri / Frames, cast / Frames, visible));
        RenderTexture.active = rt; var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); shot.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(outDir, name + ".png"), shot.EncodeToPNG()); Destroy(shot);
    }
}
