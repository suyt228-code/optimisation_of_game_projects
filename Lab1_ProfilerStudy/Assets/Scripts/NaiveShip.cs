using System.Linq;
using UnityEngine;

/// <summary>Enemy ship that hunts the nearest asteroid.</summary>
public class NaiveShip : MonoBehaviour
{
    float hp = 100f;
    void Update()
    {
        // PROBLEM B: scene-wide search every frame + LINQ sort (O(n log n) and garbage) for every ship => O(n^2)
        var asteroids = FindObjectsByType<NaiveAsteroid>(FindObjectsSortMode.None);
        var target = asteroids.OrderBy(a => Vector3.Distance(a.transform.position, transform.position)).FirstOrDefault();
        if (target == null) return;
        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, 3f * Time.deltaTime);
        // PROBLEM C: SendMessage uses reflection-like lookup by string
        SendMessage("Damage", 0.05f);
        // PROBLEM D: logging from Update (string building + log write)
        if (Time.frameCount % 30 == 0) Debug.Log("Ship " + name + " hp=" + hp + " target=" + target.name);
    }
    void Damage(float v) { hp -= v; if (hp < 0) hp = 100f; }
}

