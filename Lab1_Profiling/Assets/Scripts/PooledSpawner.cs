using System.Collections.Generic;
using UnityEngine;

public class PooledSpawner : MonoBehaviour
{
    public int perFrame = 20;
    readonly Queue<GameObject> pool = new Queue<GameObject>();
    readonly Queue<GameObject> live = new Queue<GameObject>();
    GameObject Get()
    {
        GameObject go;
        if (pool.Count > 0) { go = pool.Dequeue(); go.SetActive(true); }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.localScale = Vector3.one * 0.4f;
            go.AddComponent<Rigidbody>();
        }
        return go;
    }
    void Update()
    {
        for (int i = 0; i < perFrame; i++)
        {
            var go = Get();
            go.transform.position = new Vector3(Random.Range(-15f, 15f), 12f, Random.Range(-15f, 15f));
            go.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            live.Enqueue(go);
        }
        while (live.Count > perFrame * 10) { var o = live.Dequeue(); o.SetActive(false); pool.Enqueue(o); }
    }
}
