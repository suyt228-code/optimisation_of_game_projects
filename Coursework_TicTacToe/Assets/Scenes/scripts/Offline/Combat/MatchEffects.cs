using UnityEngine;

public class MatchEffects : MonoBehaviour
{
    private bool xDoubleDamage;
    private bool oDoubleDamage;
    private bool xSkipTurn;
    private bool oSkipTurn;

    public void SetDoubleDamage(Mark player)
    {
        if (player == Mark.Empty) return;
        if (player == Mark.X) xDoubleDamage = true;
        else if (player == Mark.O) oDoubleDamage = true;
    }

    public bool ConsumeDoubleDamage(Mark player)
    {
        if (player == Mark.X && xDoubleDamage)
        {
            xDoubleDamage = false;
            return true;
        }
        if (player == Mark.O && oDoubleDamage)
        {
            oDoubleDamage = false;
            return true;
        }
        return false;
    }

    public void SetSkipTurn(Mark player)
    {
        if (player == Mark.Empty) return;
        if (player == Mark.X) xSkipTurn = true;
        else if (player == Mark.O) oSkipTurn = true;
    }

    public bool ConsumeSkipTurn(Mark player)
    {
        if (player == Mark.X && xSkipTurn)
        {
            xSkipTurn = false;
            return true;
        }
        if (player == Mark.O && oSkipTurn)
        {
            oSkipTurn = false;
            return true;
        }
        return false;
    }

    public void ResetEffects()
    {
        xDoubleDamage = false;
        oDoubleDamage = false;
        xSkipTurn = false;
        oSkipTurn = false;
    }
}
