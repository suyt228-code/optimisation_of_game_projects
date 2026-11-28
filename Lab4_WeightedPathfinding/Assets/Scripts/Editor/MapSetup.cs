using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MapSetup
{
    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Map";
        quad.transform.position = new Vector3(32, 0, 32); quad.transform.rotation = Quaternion.Euler(90, 0, 0); quad.transform.localScale = new Vector3(64, 64, 1);
        quad.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture"));
        var unit = GameObject.CreatePrimitive(PrimitiveType.Sphere); unit.name = "Unit"; unit.transform.localScale = Vector3.one * 1.6f;
        unit.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = Color.black };
        var cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 33; cam.transform.position = new Vector3(32, 50, 32); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        var lab = new GameObject("StrategyMapLab").AddComponent<StrategyMapLab>();
        lab.mapQuad = quad.GetComponent<Renderer>(); lab.unit = unit.transform; lab.outDir = "Results";
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/StrategyMap.unity");
        EditorApplication.EnterPlaymode();
    }
}
