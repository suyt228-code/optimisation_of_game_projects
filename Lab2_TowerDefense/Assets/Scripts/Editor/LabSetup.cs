using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LabSetup
{
    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Resources/Audio"); Directory.CreateDirectory("Assets/Resources/Skins");
        for (int n = 0; n < 8; n++)
        {
            string wav = "Assets/Resources/Audio/music" + n + ".wav";
            if (!File.Exists(wav))
            {
                int rate = 44100, len = rate * 12;
                using (var w = new BinaryWriter(File.Create(wav)))
                {
                    w.Write("RIFF".ToCharArray()); w.Write(36 + len * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
                    w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(len * 2);
                    for (int i = 0; i < len; i++) w.Write((short)(6000 * Math.Sin(2 * Math.PI * (200 + 40 * n) * i / rate)));
                }
            }
            string png = "Assets/Resources/Skins/skin" + n + ".png";
            if (!File.Exists(png))
            {
                var t = new Texture2D(1024, 1024, TextureFormat.RGBA32, false); var px = new Color32[1024 * 1024]; var r = new System.Random(n);
                for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)r.Next(256), (byte)(i % 251), (byte)(n * 30), 255);
                t.SetPixels32(px); File.WriteAllBytes(png, t.EncodeToPNG());
            }
        }
        AssetDatabase.Refresh();
        // audio: decompress on load (load cost is visible)
        for (int n = 0; n < 8; n++)
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath("Assets/Resources/Audio/music" + n + ".wav");
            var s = ai.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; ai.defaultSampleSettings = s; ai.SaveAndReimport();
        }
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Enemy"; go.transform.localScale = Vector3.one * 0.5f;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>()); go.AddComponent<Enemy>();
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Enemy.prefab"); UnityEngine.Object.DestroyImmediate(go);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("TowerDefenseLab").AddComponent<TowerDefenseLab>().outDir = "Results";
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/TowerDefense.unity");
        EditorApplication.EnterPlaymode();
    }
}
