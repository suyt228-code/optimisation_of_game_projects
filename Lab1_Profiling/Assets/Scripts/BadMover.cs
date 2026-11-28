using System.Collections.Generic;
using UnityEngine;

/// <summary>Deliberately inefficient behaviours that act as the "before" version for profiling.</summary>
public class BadMover : MonoBehaviour
{
    Vector3 start;
    void Start() { start = transform.position; }
    void Update()
    {
        // PROBLEM 1: GameObject.Find every frame (scene-wide string search)
        GameObject target = GameObject.Find("Target");
        // PROBLEM 2: GetComponent every frame
        Renderer r = GetComponent<Renderer>();
        // PROBLEM 3: material access creates a per-object material instance -> breaks batching
        r.material.color = Color.Lerp(Color.red, Color.blue, Mathf.PingPong(Time.time + start.x, 1f));
        // PROBLEM 4: string concatenation + temporary list = GC garbage each frame
        string s = "obj" + name + Time.frameCount;
        var tmp = new List<float>();
        for (int i = 0; i < 20; i++) tmp.Add(i * 0.5f + s.Length);
        // PROBLEM 5: expensive per-frame math in a loop
        float d = 0f;
        for (int i = 0; i < 200; i++) d += Vector3.Distance(transform.position, target.transform.position);
        transform.position = start + Vector3.up * Mathf.Sin(Time.time + d * 0.0001f);
    }
}
