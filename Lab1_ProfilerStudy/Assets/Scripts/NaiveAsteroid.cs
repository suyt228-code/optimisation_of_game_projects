using System.Linq;
using UnityEngine;

/// <summary>Asteroid that spins and changes colour.</summary>
public class NaiveAsteroid : MonoBehaviour
{
    Vector3 axis;
    void Start() { axis = Random.onUnitSphere; }
    void Update()
    {
        transform.Rotate(axis, 40f * Time.deltaTime);
        // PROBLEM A: renderer.material clones the material for every asteroid (no batching / instancing)
        GetComponent<MeshRenderer>().material.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.05f + axis.x, 1f), 0.5f, 0.9f);
    }
}

