using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Lazy loading of secondary assets: each tower skin is a Lazy&lt;Texture2D&gt; and is read from disk on first use.</summary>
public sealed class SkinLibrary
{
    readonly Dictionary<string, Lazy<Texture2D>> skins = new Dictionary<string, Lazy<Texture2D>>();
    public SkinLibrary(IEnumerable<string> names)
    {
        foreach (var n in names)
        {
            string path = "Skins/" + n;
            skins[n] = new Lazy<Texture2D>(() => Resources.Load<Texture2D>(path));
        }
    }
    public Texture2D Get(string name) => skins[name].Value;            // loaded once, then cached
    public int LoadedCount { get { int c = 0; foreach (var s in skins.Values) if (s.IsValueCreated) c++; return c; } }
}
