using UnityEngine;

public class OfflineGameResultUI : MonoBehaviour
{
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;
    [SerializeField] private GameObject playerOneWinPanel;
    [SerializeField] private GameObject playerTwoWinPanel;
    [SerializeField] private GameObject drawPanel;
    [SerializeField] private GameObject menuButton;

    public void ShowWin(Mark winner)
    {
        HideAll();
        if (GameModeSettings.PlayWithBot)
        {
            if (winner == GameModeSettings.PlayerMark)
                victoryPanel?.SetActive(true);
            else
                defeatPanel?.SetActive(true);
        }
        else
        {
            if (winner == Mark.X)
                playerOneWinPanel?.SetActive(true);
            else if (winner == Mark.O)
                playerTwoWinPanel?.SetActive(true);
        }
        menuButton?.SetActive(true);
    }

    public void ShowDraw()
    {
        HideAll();

        drawPanel?.SetActive(true);
        menuButton?.SetActive(true);
    }

    public void HideAll()
    {
        playerOneWinPanel?.SetActive(false);
        playerTwoWinPanel?.SetActive(false);
        victoryPanel?.SetActive(false);
        defeatPanel?.SetActive(false);
        drawPanel?.SetActive(false);
        menuButton?.SetActive(false);
    }
}
