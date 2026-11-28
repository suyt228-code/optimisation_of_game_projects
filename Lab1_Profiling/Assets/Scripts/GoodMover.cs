using System.Collections.Generic;
using UnityEngine;

/// <summary>Optimised "after" versions of the behaviours.</summary>
public class GoodMover : MonoBehaviour
{
    public Transform target;                 // cached reference, assigned once
    Vector3 start;
    Transform tr;
    MaterialPropertyBlock block;
    Renderer rend;
    static readonly int ColorId = Shader.PropertyToID("_Color");
    float nextColor;
    void Start() { tr = transform; start = tr.position; rend = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); }
    void Update()
    {
        // colour updated 10x per second via PropertyBlock (shared material -> batching/instancing stays intact)
        if (Time.time >= nextColor)
        {
            nextColor = Time.time + 0.1f;
            block.SetColor(ColorId, Color.Lerp(Color.red, Color.blue, Mathf.PingPong(Time.time + start.x, 1f)));
            rend.SetPropertyBlock(block);
        }
        // distance computed once (sqrMagnitude, no loops, no allocations)
        float d = (tr.position - target.position).sqrMagnitude;
        tr.position = start + Vector3.up * Mathf.Sin(Time.time + d * 0.0001f);
    }
}
