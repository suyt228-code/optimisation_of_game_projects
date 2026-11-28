using System.Linq;
using UnityEngine;

/// <summary>Creates explosion effects.</summary>
public class NaiveExploder : MonoBehaviour
{
    public int perFrame = 4;
    void Update()
    {
        // PROBLEM E: Instantiate + Destroy a ParticleSystem object for every explosion
        for (int i = 0; i < perFrame; i++)
        {
            var go = new GameObject("Explosion");
            go.transform.position = Random.insideUnitSphere * 20f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 0.6f; main.startSpeed = 4f; main.maxParticles = 50; main.duration = 0.3f; main.loop = false;
            ps.Play();
            Destroy(go, 1f);
        }
    }
}
