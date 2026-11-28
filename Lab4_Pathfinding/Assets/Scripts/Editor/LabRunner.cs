using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LabRunner
{
    [MenuItem("Lab Experiments/Run Benchmark")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var map = GridMap.CreateSolvable(32, 0.22f, 7);
        var wallMat = new Material(Shader.Find("Standard")) { color = new Color(0.25f, 0.25f, 0.3f), enableInstancing = true };
        var pathMat = new Material(Shader.Find("Standard")) { color = new Color(0.2f, 0.8f, 0.3f) };
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.position = new Vector3(15.5f, 0, 15.5f); floor.transform.localScale = new Vector3(3.3f, 1, 3.3f); floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.55f, 0.55f, 0.5f) };
        var walls = new GameObject("Walls");
        for (int i = 0; i < map.Blocked.Length; i++)
            if (map.Blocked[i])
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube); w.transform.SetParent(walls.transform);
                w.transform.position = new Vector3(i % 32, 0.5f, i / 32); w.GetComponent<Renderer>().sharedMaterial = wallMat;
                w.isStatic = true;
            }
        // draw the path the agent will take
        var path = new List<int>(); Pathfinders.Fast(map, 0, 32 * 32 - 1, true, path);
        foreach (var c in path)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Quad); p.transform.position = new Vector3(c % 32, 0.02f, c / 32);
            p.transform.rotation = Quaternion.Euler(90, 0, 0); p.GetComponent<Renderer>().sharedMaterial = pathMat;
        }
        var agent = GameObject.CreatePrimitive(PrimitiveType.Capsule); agent.name = "Agent";
        agent.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = Color.red };
        var cam = Camera.main; cam.transform.position = new Vector3(15.5f, 40, 15.5f); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.orthographic = true; cam.orthographicSize = 17;
        var b = new GameObject("Benchmark").AddComponent<Lab4Benchmark>();
        b.agent = agent.transform; b.outputDir = "Results";
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Maze.unity");
        EditorApplication.EnterPlaymode();
    }
}
