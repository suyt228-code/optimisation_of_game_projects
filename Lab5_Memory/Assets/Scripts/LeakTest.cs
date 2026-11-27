using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Simulates "level load / unload" cycles. Leaky version reproduces 4 typical leaks; fixed version removes them.</summary>
public static class GameEvents
{
    public static event Action OnTick;                 // static event: subscribers stay reachable forever unless they unsubscribe
    public static void Tick() { OnTick?.Invoke(); }
    public static int SubscriberCount => OnTick == null ? 0 : OnTick.GetInvocationList().Length;
    public static void Reset() { OnTick = null; }
}

public static class LevelCache
{
    public static readonly List<byte[]> LevelData = new List<byte[]>();    // static cache that is never cleared (leak #3)
}

