using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds the profiling scene in "bad" or "good" mode and enters Play Mode. Run with -executeMethod LabRunner.RunBad / RunGood</summary>
public static class LabRunner
{
    [MenuItem("Lab Experiments/Run Unoptimized")]
    public static void RunBad() { Build("bad"); }
    [MenuItem("Lab Experiments/Run Optimized")]
    public static void RunGood() { Build("good"); }

    static void Build(string mode)
    {
        bool good = mode == "good";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        UnityEngine.Random.InitState(42);

        var target = new GameObject("Target");
        var cam = Camera.main; cam.transform.position = new Vector3(0, 12, -28); cam.transform.LookAt(Vector3.zero);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Floor";
        floor.transform.localScale = new Vector3(40, 1, 40); floor.transform.position = new Vector3(0, -0.5f, 0);
        floor.isStatic = true;
        if (!good)
        {
            Object.DestroyImmediate(floor.GetComponent<BoxCollider>());
            floor.AddComponent<MeshCollider>();
        }

        var sharedMat = new Material(Shader.Find("Standard")) { enableInstancing = true };
        for (int i = 0; i < 400; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = "Cube" + i;
            c.transform.position = new Vector3((i % 20 - 10) * 1.6f, 1f, (i / 20 - 10) * 1.6f);
            if (good)
            {
                c.GetComponent<Renderer>().sharedMaterial = sharedMat;
                var m = c.AddComponent<GoodMover>(); m.target = target.transform;
            }
            else c.AddComponent<BadMover>();
        }
        for (int i = 0; i < 150; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.transform.position = new Vector3(Random.Range(-15f, 15f), 3f + i * 0.3f, Random.Range(-15f, 15f));
            if (!good)
            {
                Object.DestroyImmediate(s.GetComponent<SphereCollider>());
                var mc = s.AddComponent<MeshCollider>(); mc.convex = true;
            }
            else s.GetComponent<Renderer>().sharedMaterial = sharedMat;
            s.AddComponent<Rigidbody>();
        }
        var spawnerGo = new GameObject("Spawner");
        if (good) spawnerGo.AddComponent<PooledSpawner>(); else spawnerGo.AddComponent<BadSpawner>();

        var rec = new GameObject("Benchmark").AddComponent<BenchmarkRecorder>();
        rec.label = mode; rec.outputDir = "Results";
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Profiling_" + mode + ".unity");
        EditorApplication.EnterPlaymode();
    }
}
