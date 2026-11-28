using System.Collections.Generic;
using UnityEngine;

public class PooledExploder : MonoBehaviour
{
    public int perFrame = 4;
    readonly Queue<ParticleSystem> pool = new Queue<ParticleSystem>();
    readonly List<(ParticleSystem ps, float until)> active = new List<(ParticleSystem, float)>();

    ParticleSystem Create()
    {
        var go = new GameObject("Explosion");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main; main.startLifetime = 0.6f; main.startSpeed = 4f; main.maxParticles = 50; main.duration = 0.3f; main.loop = false;
        main.playOnAwake = false;
        return ps;
    }
    void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (Time.time >= active[i].until) { var ps = active[i].ps; ps.gameObject.SetActive(false); pool.Enqueue(ps); active.RemoveAt(i); }
        for (int i = 0; i < perFrame; i++)
        {
            var ps = pool.Count > 0 ? pool.Dequeue() : Create();
            ps.gameObject.SetActive(true);
            ps.transform.position = Random.insideUnitSphere * 20f;
            ps.Play();
            active.Add((ps, Time.time + 1f));
        }
    }
}
