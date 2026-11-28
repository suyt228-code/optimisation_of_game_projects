using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Global registries used by the leak test.</summary>
public static class GameHub
{
    public static readonly List<Action> OnSave = new List<Action>();                       // callbacks kept by a static list
    public static readonly Dictionary<string, Texture2D> PortraitCache = new Dictionary<string, Texture2D>();
}

/// <summary>
/// UI panel created for every visited level. The naive version leaks four kinds of resources,
/// the fixed version releases them in OnDestroy.
/// </summary>
public class MinimapPanel : MonoBehaviour
{
    static long nextPortraitId;

    public bool fixedVersion;
    public string levelId;
    RenderTexture minimap; Mesh deformed; Texture2D portrait; Action saveHandler;

    void Awake()
    {
        // 1) render target for the minimap camera
        minimap = new RenderTexture(512, 512, 16);
        minimap.Create();
        // 2) MeshFilter.mesh silently creates a per-object COPY of the mesh
        var mf = GetComponent<MeshFilter>();
        deformed = fixedVersion ? Instantiate(mf.sharedMesh) : mf.mesh;
        if (fixedVersion) mf.sharedMesh = deformed;
        var v = deformed.vertices; for (int i = 0; i < v.Length; i++) v[i] *= 1.01f; deformed.vertices = v;
        // 3) generated portrait texture cached in a static dictionary
        portrait = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        if (!fixedVersion) GameHub.PortraitCache[levelId + "_" + ++nextPortraitId] = portrait;
        // 4) subscription through a static callback list (closure keeps the panel alive)
        saveHandler = () => { if (minimap != null) minimap.name = "saved"; };
        GameHub.OnSave.Add(saveHandler);
    }

    void OnDestroy()
    {
        if (!fixedVersion) return;               // naive version: nothing released
        GameHub.OnSave.Remove(saveHandler);
        if (minimap != null) { minimap.Release(); Destroy(minimap); }
        Destroy(deformed); Destroy(portrait);
    }
}
