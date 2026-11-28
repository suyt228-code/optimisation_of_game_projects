using System;
using UnityEngine;

// ---------------- Observer: event channel stored as a ScriptableObject (decouples sender and listeners) -------------
public class WaveEventChannel : ScriptableObject
{
    public event Action<int> WaveStarted;
    public event Action<int> EnemyKilled;
    public void RaiseWave(int n) => WaveStarted?.Invoke(n);
    public void RaiseKill(int reward) => EnemyKilled?.Invoke(reward);
}

