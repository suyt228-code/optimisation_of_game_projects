using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds two identical scenes (realtime / baked), generates 3 LOD meshes, bakes occlusion + lightmaps, then enters Play Mode.</summary>
public static class LabRunner
{
    static Mesh Sphere(int seg, string name)
    {
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int y = 0; y <= seg; y++)
            for (int x = 0; x <= seg; x++)
            {
                float u = x / (float)seg, v = y / (float)seg;
                float th = u * Mathf.PI * 2, ph = v * Mathf.PI;
                // bumpy "tree crown" so detail levels are visibly different
                float r = 1f + 0.08f * Mathf.Sin(th * 7) * Mathf.Sin(ph * 5);
                verts.Add(new Vector3(Mathf.Cos(th) * Mathf.Sin(ph), Mathf.Cos(ph), Mathf.Sin(th) * Mathf.Sin(ph)) * r);
                uvs.Add(new Vector2(u, v));
            }
        for (int y = 0; y < seg; y++)
            for (int x = 0; x < seg; x++)
            {
                int i = y * (seg + 1) + x;
                tris.Add(i); tris.Add(i + 1); tris.Add(i + seg + 1);
                tris.Add(i + 1); tris.Add(i + seg + 2); tris.Add(i + seg + 1);
            }
        var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
        Unwrapping.GenerateSecondaryUVSet(m);       // lightmap UVs for the baked scene
        AssetDatabase.CreateAsset(m, "Assets/Meshes/" + name + ".asset");
        return m;
    }

    [MenuItem("Lab Experiments/Run Baked Lighting Check")]
    public static void RunBakedCheck()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Baked.unity");
        var b = new GameObject("Benchmark").AddComponent<Lab3Benchmark>(); b.outputDir = "Results"; b.bakedOnly = true;
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Meshes"); Directory.CreateDirectory("Assets/Scenes");
        var lod0 = Sphere(128, "Tree_LOD0");   // ~32k triangles
        var lod1 = Sphere(40, "Tree_LOD1");    // ~3.2k
        var lod2 = Sphere(12, "Tree_LOD2");    // ~290
        var treeMat = new Material(Shader.Find("Standard")) { color = new Color(0.2f, 0.6f, 0.25f), enableInstancing = true };
        var propMat = new Material(Shader.Find("Standard")) { color = new Color(0.7f, 0.5f, 0.3f) };
        var wallMat = new Material(Shader.Find("Standard")) { color = new Color(0.6f, 0.6f, 0.65f) };
        AssetDatabase.CreateAsset(treeMat, "Assets/Meshes/Tree.mat"); AssetDatabase.CreateAsset(propMat, "Assets/Meshes/Prop.mat"); AssetDatabase.CreateAsset(wallMat, "Assets/Meshes/Wall.mat");

        // Lighting settings for a quick CPU bake
        var ls = new LightingSettings { lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, lightmapResolution = 2, lightmapMaxSize = 1024,
            directSampleCount = 16, indirectSampleCount = 64, environmentSampleCount = 64, maxBounces = 1, bakedGI = true, realtimeGI = false,
            autoGenerate = false, mixedBakeMode = MixedLightingMode.IndirectOnly };
        AssetDatabase.CreateAsset(ls, "Assets/Scenes/Lighting.lighting");

        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var baked in new[] { false, true })
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Lightmapping.lightingSettings = ls;
            var stat = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | (baked ? StaticEditorFlags.ContributeGI : 0) | StaticEditorFlags.BatchingStatic;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.position = new Vector3(76, 0, 80);
            floor.transform.localScale = new Vector3(20, 1, 20); floor.GetComponent<Renderer>().sharedMaterial = wallMat;
            GameObjectUtility.SetStaticEditorFlags(floor, stat);

            // 20 x 20 trees with LOD Group
            for (int i = 0; i < 400; i++)
            {
                var t = new GameObject("Tree" + i); t.transform.position = new Vector3((i % 20) * 8, 1.5f, (i / 20) * 8 + 4);
                t.transform.localScale = Vector3.one * 1.5f;
                var rs = new Renderer[3]; var meshes = new[] { lod0, lod1, lod2 };
                for (int k = 0; k < 3; k++)
                {
                    var c = new GameObject("LOD" + k); c.transform.SetParent(t.transform, false);
                    c.AddComponent<MeshFilter>().sharedMesh = meshes[k];
                    var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = treeMat; rs[k] = mr;
                    GameObjectUtility.SetStaticEditorFlags(c, stat & ~StaticEditorFlags.BatchingStatic);
                    if (baked) { var so = new SerializedObject(mr); so.FindProperty("m_ScaleInLightmap").floatValue = 0.2f; so.ApplyModifiedProperties(); }
                }
                var g = t.AddComponent<LODGroup>();
                g.SetLODs(new[] { new LOD(0.25f, new[] { rs[0] }), new LOD(0.08f, new[] { rs[1] }), new LOD(0.015f, new[] { rs[2] }) });
            }
            // occluder walls (buildings) across the field
            for (int w = 0; w < 6; w++)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Wall" + w;
                wall.transform.position = new Vector3(20 + (w % 3) * 50, 6, 30 + (w / 3) * 50); wall.transform.localScale = new Vector3(40, 12, 2);
                wall.GetComponent<Renderer>().sharedMaterial = wallMat; GameObjectUtility.SetStaticEditorFlags(wall, stat);
            }
            // 600 small props with a shared material (batching candidates) — not marked batching-static, combined at runtime
            var props = new GameObject("Props"); var rnd = new System.Random(3);
            for (int i = 0; i < 600; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube); p.transform.SetParent(props.transform);
                p.transform.position = new Vector3((float)rnd.NextDouble() * 156, 0.3f, (float)rnd.NextDouble() * 160);
                p.transform.localScale = Vector3.one * 0.6f; p.GetComponent<Renderer>().sharedMaterial = propMat;
                Object.DestroyImmediate(p.GetComponent<BoxCollider>());
                GameObjectUtility.SetStaticEditorFlags(p, stat & ~StaticEditorFlags.BatchingStatic);
            }
            var sun = GameObject.Find("Directional Light"); sun.name = "Sun";
            var sunL = sun.GetComponent<Light>();
            sunL.lightmapBakeType = baked ? LightmapBakeType.Baked : LightmapBakeType.Realtime;
            for (int i = 0; i < 8; i++)
            {
                var l = new GameObject("Point" + i).AddComponent<Light>(); l.type = LightType.Point; l.range = 25; l.intensity = 2;
                l.color = Color.HSVToRGB(i / 8f, 0.6f, 1f); l.transform.position = new Vector3(10 + (i % 4) * 40, 4, 15 + (i / 4) * 60);
                l.lightmapBakeType = baked ? LightmapBakeType.Baked : LightmapBakeType.Realtime;
                l.shadows = baked ? LightShadows.Soft : LightShadows.None;
                if (!baked) l.enabled = false;
            }
            var cam = Camera.main; cam.transform.position = new Vector3(76, 6, -12); cam.transform.rotation = Quaternion.Euler(8, 0, 0);
            cam.farClipPlane = 300;
            if (!baked) new GameObject("Benchmark").AddComponent<Lab3Benchmark>().outputDir = "Results";

            string path = "Assets/Scenes/" + (baked ? "Baked" : "Realtime") + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            StaticOcclusionCulling.smallestOccluder = 3; StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.Compute();
            if (baked)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Lightmapping.Bake();
                File.WriteAllText("bake_time.txt", "lightmap_bake_seconds=" + sw.Elapsed.TotalSeconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            }
            EditorSceneManager.SaveScene(scene, path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorSceneManager.OpenScene("Assets/Scenes/Realtime.unity");
        EditorApplication.EnterPlaymode();
    }
}
