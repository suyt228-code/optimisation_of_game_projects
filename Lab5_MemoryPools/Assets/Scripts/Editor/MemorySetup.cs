using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MemorySetup
{
    static void Png(string path, int size, int seed)
    {
        if (File.Exists(path)) return;
        var t = new Texture2D(size, size, TextureFormat.RGB24, false); var px = new Color32[size * size]; var r = new System.Random(seed);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {   // terrain-like: smooth gradients + small noise
                double h = Math.Sin(x * 0.011 + seed) + Math.Cos(y * 0.017 - seed) + Math.Sin((x + y) * 0.004);
                byte g = (byte)Math.Max(0, Math.Min(255, 120 + 50 * h + r.Next(-12, 12)));
                px[y * size + x] = new Color32((byte)(g * 0.7), g, (byte)(g * 0.5), 255);
            }
        t.SetPixels32(px); File.WriteAllBytes(path, t.EncodeToPNG());
    }
    static void Wav(string path, int rate, int ch, int seconds)
    {
        if (File.Exists(path)) return;
        int n = rate * seconds;
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + n * ch * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)ch);
            w.Write(rate); w.Write(rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n * ch * 2);
            for (int i = 0; i < n; i++) { short s = (short)(7000 * Math.Sin(2 * Math.PI * 330 * i / rate) * Math.Exp(-(i % rate) / (double)rate * 3)); for (int c = 0; c < ch; c++) w.Write(s); }
        }
    }
    static void Tex(string path, TextureImporterFormat fmt, bool crunch, int max = 2048)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.mipmapEnabled = true; ti.isReadable = false; ti.npotScale = TextureImporterNPOTScale.None;
        ti.crunchedCompression = crunch; ti.compressionQuality = 50; ti.maxTextureSize = max;
        var s = ti.GetPlatformTextureSettings("Standalone"); s.overridden = true; s.format = fmt; s.maxTextureSize = max; s.crunchedCompression = crunch; s.compressionQuality = 50;
        ti.SetPlatformTextureSettings(s); ti.SaveAndReimport();
    }
    static void Audio(string path, AudioCompressionFormat fmt, float quality, bool mono, uint rate, AudioClipLoadType load = AudioClipLoadType.DecompressOnLoad)
    {
        var ai = (AudioImporter)AssetImporter.GetAtPath(path); ai.forceToMono = mono;
        var s = ai.defaultSampleSettings; s.compressionFormat = fmt; s.quality = quality; s.loadType = load;
        s.sampleRateSetting = rate > 0 ? AudioSampleRateSetting.OverrideSampleRate : AudioSampleRateSetting.PreserveSampleRate; if (rate > 0) s.sampleRateOverride = rate;
        ai.defaultSampleSettings = s; ai.SaveAndReimport();
    }

    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Resources/Chunks"); Directory.CreateDirectory("Assets/Resources/Formats"); Directory.CreateDirectory("Assets/Scenes");
        for (int c = 0; c < 16; c++) Png("Assets/Resources/Chunks/chunk" + c + ".png", 2048, c);
        foreach (var n in new[] { "tex_RGB24", "tex_DXT1", "tex_DXT1_crunched", "tex_BC7", "tex_DXT1_1024" }) Png("Assets/Resources/Formats/" + n + ".png", 2048, 99);
        foreach (var n in new[] { "sfx_PCM_44k_stereo", "sfx_PCM_22k_mono", "sfx_ADPCM_22k_mono", "sfx_Vorbis_q30", "sfx_Vorbis_q30_inmemory" }) Wav("Assets/Resources/Formats/" + n + ".wav", 44100, 2, 15);
        AssetDatabase.Refresh();
        for (int c = 0; c < 16; c++) Tex("Assets/Resources/Chunks/chunk" + c + ".png", TextureImporterFormat.RGB24, false);
        Tex("Assets/Resources/Formats/tex_RGB24.png", TextureImporterFormat.RGB24, false);
        Tex("Assets/Resources/Formats/tex_DXT1.png", TextureImporterFormat.DXT1, false);
        Tex("Assets/Resources/Formats/tex_DXT1_crunched.png", TextureImporterFormat.DXT1Crunched, true);
        Tex("Assets/Resources/Formats/tex_BC7.png", TextureImporterFormat.BC7, false);
        Tex("Assets/Resources/Formats/tex_DXT1_1024.png", TextureImporterFormat.DXT1, false, 1024);
        Audio("Assets/Resources/Formats/sfx_PCM_44k_stereo.wav", AudioCompressionFormat.PCM, 1f, false, 0);
        Audio("Assets/Resources/Formats/sfx_PCM_22k_mono.wav", AudioCompressionFormat.PCM, 1f, true, 22050);
        Audio("Assets/Resources/Formats/sfx_ADPCM_22k_mono.wav", AudioCompressionFormat.ADPCM, 1f, true, 22050);
        Audio("Assets/Resources/Formats/sfx_Vorbis_q30.wav", AudioCompressionFormat.Vorbis, 0.3f, false, 0);
        Audio("Assets/Resources/Formats/sfx_Vorbis_q30_inmemory.wav", AudioCompressionFormat.Vorbis, 0.3f, false, 0, AudioClipLoadType.CompressedInMemory);

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Projectile"; go.transform.localScale = Vector3.one * 0.2f;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<SphereCollider>()); go.AddComponent<Projectile>();
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Projectile.prefab"); UnityEngine.Object.DestroyImmediate(go);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("MemoryLab").AddComponent<MemoryLab>().outDir = "Results";
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MemoryLab.unity");
        EditorApplication.EnterPlaymode();
    }
}
