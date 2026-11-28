using UnityEngine;
using UnityEngine.UI;

public class OfflineBoardUI : MonoBehaviour
{
    [SerializeField] private Sprite Xsprite;
    [SerializeField] private Sprite Osprite;
    [SerializeField] private Sprite RestartSprite;

    [SerializeField] private Image[] cellImages;
    [SerializeField] private Button[] cellButtons;

    public Button[] CellButtons => cellButtons;

    public void ShowMark(int index, Mark mark)
    {
        if (index < 0 || index >= cellImages.Length) return;
        if (cellImages[index] == null) return;

        cellImages[index].sprite = mark == Mark.X ? Xsprite : Osprite;

        Color color = cellImages[index].color;
        color.a = 1f;
        cellImages[index].color = color;

        if (cellButtons[index] != null)
        {
            cellButtons[index].image.color = new Color(0f, 140f / 255f, 170f / 255f);
            cellButtons[index].interactable = false;
        }
    }

    public void SetButtonsBlocked(bool blocked, Mark[] cells)
    {
        if (cells == null) return;

        for (int i = 0; i < cellButtons.Length; i++)
        {
            if (cellButtons[i] == null) continue;

            if (blocked)
            {
                cellButtons[i].interactable = false;
                cellButtons[i].image.color = new Color(0f, 140f / 255f, 170f / 255f);
            }
            else
            {
                bool empty = i < cells.Length && cells[i] == Mark.Empty;
                cellButtons[i].interactable = empty;
                cellButtons[i].image.color = empty ? Color.white : cellButtons[i].image.color;
            }
        }
    }

    public void ResetBoard(Mark[] cells)
    {
        if (cells == null) return;

        for (int i = 0; i < cells.Length; i++)
        {
            if (cellImages[i] != null)
            {
                cellImages[i].sprite = RestartSprite;
                cellImages[i].transform.localScale = Vector3.one;

                Color color = cellImages[i].color;
                color.a = 0f;
                cellImages[i].color = color;
            }

            if (cellButtons[i] != null)
            {
                cellButtons[i].interactable = true;
                cellButtons[i].image.color = Color.white;
            }
        }
    }

    public Transform GetCellTransform(int index)
    {
        if (index < 0 || index >= cellImages.Length) return null;
        if (cellImages[index] == null) return null;

        return cellImages[index].transform;
    }
}
