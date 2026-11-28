using System.Collections.Generic;
using UnityEngine;

public class BadSpawner : MonoBehaviour
{
    public int perFrame = 20;
    readonly List<GameObject> live = new List<GameObject>();
    void Update()
    {
        // PROBLEM 6: Instantiate/Destroy every frame instead of pooling
        for (int i = 0; i < perFrame; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = new Vector3(Random.Range(-15f, 15f), 12f, Random.Range(-15f, 15f));
            go.transform.localScale = Vector3.one * 0.4f;
            go.AddComponent<Rigidbody>();
            live.Add(go);
        }
        while (live.Count > perFrame * 10) { Destroy(live[0]); live.RemoveAt(0); }
    }
}
