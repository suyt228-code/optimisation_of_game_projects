using System.Collections.Generic;
using UnityEngine;

/// <summary>Registry of asteroids: filled once, read by ships (no scene search).</summary>
public static class AsteroidRegistry
{
    public static readonly List<Transform> All = new List<Transform>();
}

