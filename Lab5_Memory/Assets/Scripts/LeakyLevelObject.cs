using UnityEngine;

public class LeakyLevelObject : MonoBehaviour
{
    public bool fixedVersion;
    Texture2D tex; Material mat; Mesh mesh;
    byte[] data;

    void Awake()
    {
        // runtime-created native assets: NOT freed by Destroy(gameObject)
        tex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
        mat = new Material(Shader.Find("Standard")) { mainTexture = tex };
        mesh = Instantiate(GetComponent<MeshFilter>().sharedMesh);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<Renderer>().sharedMaterial = mat;
        data = new byte[64 * 1024];
        GameEvents.OnTick += Tick;                       // leak #2 when never unsubscribed
        if (!fixedVersion) LevelCache.LevelData.Add(data); // leak #3: reference kept by static list
    }
    void Tick() { data[0]++; }

    void OnDestroy()
    {
        if (!fixedVersion) return;                       // leaky version: nothing is cleaned up
        GameEvents.OnTick -= Tick;                       // fix #2: unsubscribe
        Destroy(tex); Destroy(mat); Destroy(mesh);        // fix #1: release runtime native assets
        data = null;
    }
}
