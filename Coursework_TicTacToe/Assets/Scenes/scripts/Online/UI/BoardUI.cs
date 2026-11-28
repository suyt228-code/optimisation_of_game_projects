using System;
using UnityEngine;
using UnityEngine.UI;

public class BoardUI : MonoBehaviour
{
    [SerializeField] private Sprite Xsprite;
    [SerializeField] private Sprite Osprite;
    [SerializeField] private Image[] cellImages;
    [SerializeField] private Button[] cellButtons;
    [SerializeField] GameObject xwin;
    [SerializeField] GameObject owin;
    [SerializeField] GameObject Draw;

    private NetworkPlayer localPlayer;
    private NetworkGameManager gameManager;

    private void Awake()
    {
        gameManager = FindFirstObjectByType<NetworkGameManager>();
        RefreshBoard();
        BlockCell();
    }

    public void SetLocalPlayer(NetworkPlayer player)
    {
        localPlayer = player;
        RefreshBoard();
        BlockCell();
    }

    public void OnCellClicked(int index)
    {
        if (localPlayer == null) return;
        localPlayer.RequestMove(index);
    }

    public void RefreshBoard()
    {
        if (gameManager == null) gameManager = FindObjectOfType<NetworkGameManager>();
        if (gameManager == null) return;
        var cells = gameManager.cells;
        for (int i = 0; i < cells.Count; i++)
        {
            if (cells[i] == Mark.Empty) 
            {
                Color c = cellImages[i].color;
                c.a = 0f;
                cellImages[i].color = c;
                cellImages[i].sprite = null; 
            }
            else if (cells[i] == Mark.X) 
            {
                Color c = cellImages[i].color;
                c.a = 1f;
                cellImages[i].color = c;
                cellImages[i].sprite = Xsprite; 
            }
            else if (cells[i] == Mark.O) 
            {
                Color c = cellImages[i].color;
                c.a = 1f;
                cellImages[i].color = c;
                cellImages[i].sprite = Osprite; 
            }
        }
    }

    public void BlockCell()
    {
        if (gameManager == null) return;
        if (localPlayer == null) return;
        var cells = gameManager.cells;
        if (gameManager.matchstart == false || localPlayer.PlayerMark != gameManager.currentturn || gameManager.gameover == true)
            for (int i = 0; i < cells.Count; i++) cellButtons[i].interactable = false;
        else
        {
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i] == Mark.Empty) cellButtons[i].interactable = true;
                else cellButtons[i].interactable = false;
            }
        }
    }

    public void ShowResult(Mark mark)
    {
        if (gameManager == null) return;
        if (gameManager.gameover == false) return;

        owin?.SetActive(false);
        xwin?.SetActive(false);
        Draw?.SetActive(false);

        if (mark == Mark.O) owin?.SetActive(true);
        else if (mark == Mark.X) xwin?.SetActive(true);
        else if (mark == Mark.Empty) Draw?.SetActive(true);
    }
}
