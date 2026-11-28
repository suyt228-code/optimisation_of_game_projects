using UnityEngine;
using UnityEngine.UI;

public class TurnIndicatorUI : MonoBehaviour
{
    [SerializeField] private Image playerOneImage;
    [SerializeField] private Image playerTwoImage;
    [SerializeField] private Color colorActive;
    [SerializeField] private Color colorInactive;

    public void ShowTurn(Mark currentPlayer)
    {
        if (currentPlayer == Mark.X)
        {
            playerOneImage.color = colorActive;
            playerTwoImage.color = colorInactive;
        }
        else if (currentPlayer == Mark.O)
        {
            playerOneImage.color = colorInactive;
            playerTwoImage.color = colorActive;
        }
    }
}
