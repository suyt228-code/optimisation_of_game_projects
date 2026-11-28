using System.Collections.Generic;
using UnityEngine;

public class TunedAsteroid : MonoBehaviour
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int LegacyColor = Shader.PropertyToID("_Color");
    Vector3 axis; Transform tr; MeshRenderer mr; MaterialPropertyBlock mpb; float nextTint;
    void Awake() { tr = transform; mr = GetComponent<MeshRenderer>(); mpb = new MaterialPropertyBlock(); AsteroidRegistry.All.Add(tr); }
    void OnDestroy() { AsteroidRegistry.All.Remove(tr); }
    void Start() { axis = Random.onUnitSphere; }
    void Update()
    {
        tr.Rotate(axis, 40f * Time.deltaTime);
        // colour through a property block (shared material keeps GPU instancing); updated 5x per second
        if (Time.time < nextTint) return;
        nextTint = Time.time + 0.2f;
        Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.05f + axis.x, 1f), 0.5f, 0.9f);
        mpb.SetColor(BaseColor, c); mpb.SetColor(LegacyColor, c);
        mr.SetPropertyBlock(mpb);
    }
}

