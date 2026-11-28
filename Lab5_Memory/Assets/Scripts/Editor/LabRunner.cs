using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LabRunner
{
    static void Png(string path, int size, int seed)
    {
        if (File.Exists(path)) return;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false); var px = new Color32[size * size]; var r = new System.Random(seed);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {   // smooth pattern + noise (realistic for compression)
                byte b = (byte)(128 + 100 * Math.Sin(x * 0.02 + seed) * Math.Cos(y * 0.03));
                px[y * size + x] = new Color32(b, (byte)(255 - b), (byte)r.Next(40, 80), 255);
            }
        t.SetPixels32(px); File.WriteAllBytes(path, t.EncodeToPNG());
    }

    static void Wav(string path, int seconds)
    {
        if (File.Exists(path)) return;
        int rate = 44100, ch = 2, n = rate * seconds;
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + n * ch * 2); w.Write("WAVEfmt ".ToCharArray());
            w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(rate); w.Write(rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(n * ch * 2);
            var r = new System.Random(1);
            for (int i = 0; i < n; i++)
            {
                short s = (short)(8000 * Math.Sin(2 * Math.PI * 220 * i / rate) + 3000 * Math.Sin(2 * Math.PI * 330 * i / rate) + r.Next(-500, 500));
                w.Write(s); w.Write(s);
            }
        }
    }

    static void TexImport(string path, TextureImporterFormat fmt, bool mips, int maxSize = 2048)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.mipmapEnabled = mips; ti.isReadable = false; ti.maxTextureSize = maxSize; ti.npotScale = TextureImporterNPOTScale.None;
        var s = ti.GetDefaultPlatformTextureSettings(); s.format = fmt; s.textureCompression = TextureImporterCompression.Compressed; s.maxTextureSize = maxSize;
        ti.SetPlatformTextureSettings(s);
        var st = ti.GetPlatformTextureSettings("Standalone"); st.overridden = true; st.format = fmt; st.maxTextureSize = maxSize; ti.SetPlatformTextureSettings(st);
        ti.SaveAndReimport();
    }

    static void AudioImport(string path, AudioCompressionFormat fmt, AudioClipLoadType load)
    {
        var ai = (AudioImporter)AssetImporter.GetAtPath(path);
        var s = ai.defaultSampleSettings; s.compressionFormat = fmt; s.loadType = load; s.quality = 0.5f; ai.defaultSampleSettings = s;
        ai.SaveAndReimport();
    }

    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Resources/Zones"); Directory.CreateDirectory("Assets/Resources/Compression"); Directory.CreateDirectory("Assets/Scenes");
        for (int z = 0; z < 10; z++) Png("Assets/Resources/Zones/zone" + z + ".png", 2048, z);
        foreach (var v in new[] { "tex_rgba32", "tex_rgba32_mips", "tex_dxt5", "tex_bc7", "tex_dxt1_1024" }) Png("Assets/Resources/Compression/" + v + ".png", 2048, 100);
        foreach (var v in new[] { "audio_pcm", "audio_adpcm", "audio_vorbis", "audio_vorbis_streaming" }) Wav("Assets/Resources/Compression/" + v + ".wav", 20);
        AssetDatabase.Refresh();
        for (int z = 0; z < 10; z++) TexImport("Assets/Resources/Zones/zone" + z + ".png", TextureImporterFormat.RGBA32, false);
        TexImport("Assets/Resources/Compression/tex_rgba32.png", TextureImporterFormat.RGBA32, false);
        TexImport("Assets/Resources/Compression/tex_rgba32_mips.png", TextureImporterFormat.RGBA32, true);
        TexImport("Assets/Resources/Compression/tex_dxt5.png", TextureImporterFormat.DXT5, true);
        TexImport("Assets/Resources/Compression/tex_bc7.png", TextureImporterFormat.BC7, true);
        TexImport("Assets/Resources/Compression/tex_dxt1_1024.png", TextureImporterFormat.DXT1, true, 1024);
        AudioImport("Assets/Resources/Compression/audio_pcm.wav", AudioCompressionFormat.PCM, AudioClipLoadType.DecompressOnLoad);
        AudioImport("Assets/Resources/Compression/audio_adpcm.wav", AudioCompressionFormat.ADPCM, AudioClipLoadType.CompressedInMemory);
        AudioImport("Assets/Resources/Compression/audio_vorbis.wav", AudioCompressionFormat.Vorbis, AudioClipLoadType.CompressedInMemory);
        AudioImport("Assets/Resources/Compression/audio_vorbis_streaming.wav", AudioCompressionFormat.Vorbis, AudioClipLoadType.Streaming);

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Enemy"; go.transform.localScale = Vector3.one * 0.5f;
        go.AddComponent<Enemy>(); UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Enemy.prefab"); UnityEngine.Object.DestroyImmediate(go);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("Benchmark").AddComponent<Lab5Benchmark>().outputDir = "Results";
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MemoryTest.unity");
        EditorApplication.EnterPlaymode();
    }
}
