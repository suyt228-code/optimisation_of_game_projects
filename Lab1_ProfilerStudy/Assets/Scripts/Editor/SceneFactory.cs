using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Builds the asteroid-field scene (naive or tuned) and enters Play Mode.
/// -executeMethod SceneFactory.Naive / SceneFactory.Tuned</summary>
public static class SceneFactory
{
    [MenuItem("Lab Experiments/Run Unoptimized")]
    public static void Naive() { Build(false); }
    [MenuItem("Lab Experiments/Run Optimized")]
    public static void Tuned() { Build(true); }

    static void Build(bool tuned)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Random.InitState(2026);
        var cam = Camera.main; cam.transform.position = new Vector3(0, 18, -38); cam.transform.LookAt(Vector3.zero);

        // URP project: use the pipeline's default lit shader
        Shader lit = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.defaultShader : Shader.Find("Standard");
        var shared = new Material(lit) { enableInstancing = true };

        // 600 asteroids with rigidbodies
        for (int i = 0; i < 600; i++)
        {
            var a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            a.name = "Asteroid" + i;
            a.transform.position = Random.insideUnitSphere * 25f;
            a.transform.localScale = Vector3.one * Random.Range(0.4f, 1.4f);
            var rb = a.AddComponent<Rigidbody>(); rb.useGravity = false;
            if (tuned)
            {
                a.GetComponent<MeshRenderer>().sharedMaterial = shared;
                rb.isKinematic = true; rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                a.AddComponent<TunedAsteroid>();
            }
            else
            {
                // PROBLEM F: non-kinematic bodies moved by Transform + continuous collision detection on every body
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                Object.DestroyImmediate(a.GetComponent<SphereCollider>());
                a.AddComponent<MeshCollider>().convex = true;
                a.AddComponent<NaiveAsteroid>();
            }
        }
        // 150 enemy ships
        for (int i = 0; i < 150; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            s.name = "Ship" + i;
            s.transform.position = Random.insideUnitSphere * 30f;
            s.transform.localScale = Vector3.one * 0.6f;
            Object.DestroyImmediate(s.GetComponent<Collider>());
            if (tuned) { s.GetComponent<MeshRenderer>().sharedMaterial = shared; s.AddComponent<TunedShip>(); }
            else s.AddComponent<NaiveShip>();
        }
        var fx = new GameObject("Explosions");
        if (tuned) fx.AddComponent<PooledExploder>(); else fx.AddComponent<NaiveExploder>();

        var rec = new GameObject("FrameStats").AddComponent<FrameStatsRecorder>();
        rec.variant = tuned ? "tuned" : "naive";
        rec.resultsFolder = "Results";
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/AsteroidField_" + rec.variant + ".unity");
        EditorApplication.EnterPlaymode();
    }
}
