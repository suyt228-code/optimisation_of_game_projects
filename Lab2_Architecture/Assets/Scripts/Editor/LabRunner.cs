using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LabRunner
{
    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        // generate 6 large sprite textures into Resources (2048x2048 noise -> PNG)
        Directory.CreateDirectory("Assets/Resources/Sprites");
        for (int n = 0; n < 6; n++)
        {
            string p = "Assets/Resources/Sprites/tex" + n + ".png";
            if (File.Exists(p)) continue;
            var t = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
            var px = new Color32[2048 * 2048]; var r = new System.Random(n);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)r.Next(256), (byte)r.Next(256), (byte)r.Next(256), 255);
            t.SetPixels32(px); File.WriteAllBytes(p, t.EncodeToPNG());
        }
        AssetDatabase.Refresh();

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Bullet"; go.transform.localScale = Vector3.one * 0.3f;
        go.AddComponent<Bullet>(); Object.DestroyImmediate(go.GetComponent<SphereCollider>());
        Directory.CreateDirectory("Assets/Resources");
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Bullet.prefab"); Object.DestroyImmediate(go);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var b = new GameObject("Benchmark").AddComponent<Lab2Benchmark>();
        b.bulletPrefab = prefab.GetComponent<Bullet>(); b.outputDir = "Results";
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorApplication.EnterPlaymode();
    }
}

