using System.Collections.Generic;
using UnityEngine;

public class TunedShip : MonoBehaviour
{
    float hp = 100f; Transform tr; Transform target; float retarget;
    void Awake() { tr = transform; }
    void Update()
    {
        // re-target 4 times per second, linear scan with squared distances, no allocations
        if (Time.time >= retarget || target == null)
        {
            retarget = Time.time + 0.25f + Random.value * 0.05f;
            float best = float.MaxValue; Vector3 p = tr.position;
            var list = AsteroidRegistry.All;
            for (int i = 0; i < list.Count; i++)
            {
                float d = (list[i].position - p).sqrMagnitude;
                if (d < best) { best = d; target = list[i]; }
            }
        }
        if (target == null) return;
        tr.position = Vector3.MoveTowards(tr.position, target.position, 3f * Time.deltaTime);
        Damage(0.05f);                      // direct call instead of SendMessage
    }
    void Damage(float v) { hp -= v; if (hp < 0) hp = 100f; }
}

