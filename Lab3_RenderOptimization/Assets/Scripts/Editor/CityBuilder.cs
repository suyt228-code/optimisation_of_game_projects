using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds the "ancient city" scene: procedural columns with 4 LODs, canyon walls, lights; bakes occlusion.
/// -executeMethod CityBuilder.Realtime  (LOD / instancing / occlusion / lighting configurations)
/// -executeMethod CityBuilder.Baked     (same scene with Mixed lights baked as Shadowmask)</summary>
public static class CityBuilder
{
    static Mesh Column(int sides, int rings, string name)
    {
        // fluted column: radius varies with angle (flutes) and height (entasis)
        var v = new List<Vector3>(); var tris = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float y = r / (float)rings * 6f;
            float entasis = 1f - 0.12f * Mathf.Pow(r / (float)rings - 0.35f, 2);
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                float rad = 0.5f * entasis * (1f + 0.06f * Mathf.Cos(a * 16f));
                v.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                int i = r * (sides + 1) + s;
                tris.AddRange(new[] { i, i + sides + 1, i + 1, i + 1, i + sides + 1, i + sides + 2 });
            }
        var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(v); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
        Unwrapping.GenerateSecondaryUVSet(m);
        AssetDatabase.CreateAsset(m, "Assets/Generated/" + name + ".asset");
        return m;
    }

    [MenuItem("Lab Experiments/Run Realtime Lighting")]
    public static void Realtime() { Build(false); }
    [MenuItem("Lab Experiments/Run Baked Lighting")]
    public static void Baked() { Build(true); }

    static void Build(bool baked)
    {
        Directory.CreateDirectory("Assets/Generated"); Directory.CreateDirectory("Assets/Scenes");
        Mesh[] lodMeshes = File.Exists("Assets/Generated/Column_LOD0.asset")
            ? new[] { 0, 1, 2, 3 }.Select(i => AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Generated/Column_LOD" + i + ".asset")).ToArray()
            : new[] { Column(128, 96, "Column_LOD0"), Column(48, 32, "Column_LOD1"), Column(20, 10, "Column_LOD2"), Column(6, 1, "Column_LOD3") };
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Stone.mat");
        if (stone == null) { stone = new Material(Shader.Find("Standard")) { color = new Color(0.82f, 0.76f, 0.62f) }; AssetDatabase.CreateAsset(stone, "Assets/Generated/Stone.mat"); }
        var rock = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Rock.mat");
        if (rock == null) { rock = new Material(Shader.Find("Standard")) { color = new Color(0.45f, 0.4f, 0.38f) }; AssetDatabase.CreateAsset(rock, "Assets/Generated/Rock.mat"); }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var flags = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | (baked ? StaticEditorFlags.ContributeGI : 0);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.position = new Vector3(70, 0, 70);
        ground.transform.localScale = new Vector3(16, 1, 16); ground.GetComponent<Renderer>().sharedMaterial = rock;
        GameObjectUtility.SetStaticEditorFlags(ground, flags);

        // 24 x 24 columns
        for (int i = 0; i < 576; i++)
        {
            var c = new GameObject("Column" + i); c.transform.position = new Vector3((i % 24) * 6f, 0, (i / 24) * 6f);
            var rs = new Renderer[4];
            for (int k = 0; k < 4; k++)
            {
                var child = new GameObject("LOD" + k); child.transform.SetParent(c.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = lodMeshes[k];
                var mr = child.AddComponent<MeshRenderer>(); mr.sharedMaterial = stone; rs[k] = mr;
                GameObjectUtility.SetStaticEditorFlags(child, StaticEditorFlags.OccludeeStatic | (baked ? StaticEditorFlags.ContributeGI : 0));
                if (baked) { var so = new SerializedObject(mr); so.FindProperty("m_ScaleInLightmap").floatValue = 0.15f; so.ApplyModifiedProperties(); }
            }
            var g = c.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(0.3f, new[] { rs[0] }), new LOD(0.12f, new[] { rs[1] }), new LOD(0.04f, new[] { rs[2] }), new LOD(0.008f, new[] { rs[3] }) });
        }
        // canyon walls (occluders) along the view direction
        for (int w = 0; w < 8; w++)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Canyon" + w;
            float side = (w % 2 == 0) ? 20f : 118f;
            wall.transform.position = new Vector3(side, 9, 18 + (w / 2) * 34); wall.transform.localScale = new Vector3(30, 18, 3);
            wall.GetComponent<Renderer>().sharedMaterial = rock; GameObjectUtility.SetStaticEditorFlags(wall, flags);
        }
        var cross = GameObject.CreatePrimitive(PrimitiveType.Cube); cross.name = "Gate";
        cross.transform.position = new Vector3(69, 10, 60); cross.transform.localScale = new Vector3(70, 20, 3);
        cross.GetComponent<Renderer>().sharedMaterial = rock; GameObjectUtility.SetStaticEditorFlags(cross, flags);

        var sun = GameObject.Find("Directional Light"); sun.name = "Sun";
        var sl = sun.GetComponent<Light>(); sl.lightmapBakeType = baked ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;
        sun.transform.rotation = Quaternion.Euler(35, -40, 0);
        for (int i = 0; i < 6; i++)
        {
            var l = new GameObject("Spot" + i).AddComponent<Light>(); l.type = LightType.Spot; l.range = 30; l.spotAngle = 70; l.intensity = 3;
            l.color = Color.HSVToRGB(i / 6f, 0.5f, 1f);
            l.transform.position = new Vector3(15 + (i % 3) * 50, 12, 10 + (i / 3) * 50); l.transform.rotation = Quaternion.Euler(90, 0, 0);
            l.lightmapBakeType = baked ? LightmapBakeType.Mixed : LightmapBakeType.Realtime; l.enabled = baked;
        }
        var cam = Camera.main; cam.transform.position = new Vector3(69, 4, -10); cam.transform.rotation = Quaternion.Euler(6, 0, 0); cam.farClipPlane = 260;

        var bench = new GameObject("RenderBench").AddComponent<RenderBench>();
        bench.outDir = "Results"; bench.bakedCheck = baked;

        string path = "Assets/Scenes/" + (baked ? "City_Shadowmask" : "City_Realtime") + ".unity";
        EditorSceneManager.SaveScene(scene, path);
        StaticOcclusionCulling.smallestOccluder = 4; StaticOcclusionCulling.smallestHole = 0.3f;
        StaticOcclusionCulling.Compute();
        if (baked)
        {
            var ls = new LightingSettings { lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, lightmapResolution = 2, lightmapMaxSize = 1024,
                directSampleCount = 16, indirectSampleCount = 64, environmentSampleCount = 64, maxBounces = 1, bakedGI = true, realtimeGI = false,
                mixedBakeMode = MixedLightingMode.Shadowmask, autoGenerate = false };
            Lightmapping.lightingSettings = ls;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Lightmapping.Bake();
            File.WriteAllText("Results_bake_time.txt", sw.Elapsed.TotalSeconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            QualitySettings.shadowmaskMode = ShadowmaskMode.Shadowmask;
        }
        EditorSceneManager.SaveScene(scene, path);
        EditorApplication.EnterPlaymode();
    }
}
