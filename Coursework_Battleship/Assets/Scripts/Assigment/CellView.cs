using UnityEngine;
using UnityEngine.UI;

public class CellView : MonoBehaviour
{
    public int x;
    public int y;

    // Bug fix: these fields were added after Cell.prefab was created, so the prefab stored no values and
    // both colours defaulted to (0,0,0,0) — fully transparent. Clicking toggled the cell state, but the
    // colour went from transparent to transparent, so nothing visible happened. Defaults now match the
    // game palette (GameCellPrefab) and are also serialized in Cell.prefab.
    [Header("Cell colors")]
    [SerializeField] Color emptyColor = new Color(0.1059f, 0.2235f, 0.298f, 1f);
    [SerializeField] Color shipColor = new Color(0.2235f, 0.6627f, 0.7059f, 1f);

    private bool hasShip = false;
    private Image image;

    public System.Action<int, int, bool> OnCellToggled;

    void Awake()
    {
        image = GetComponent<Image>();
        UpdateVisual();
    }

    public void Init(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public void Toggle()
    {
        hasShip = !hasShip;
        UpdateVisual();
        OnCellToggled?.Invoke(x, y, hasShip);
    }

    public void SetShip(bool value)
    {
        hasShip = value;
        UpdateVisual();
        OnCellToggled?.Invoke(x, y, hasShip);
    }

    public void SetShipWithoutNotify(bool value)
    {
        hasShip = value;
        UpdateVisual();
    }

    void UpdateVisual()
    {
        if (image == null) return;
        image.color = hasShip ? shipColor : emptyColor;
    }
}
