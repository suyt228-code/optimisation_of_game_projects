using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class WinLineAnimator : MonoBehaviour
{
    public void AnimateWinLine(Button[] cellButtons, int[] winLine)
    {
        if (cellButtons == null) return;
        if (winLine == null) return;

        foreach (int index in winLine)
        {
            if (index < 0 || index >= cellButtons.Length) continue;
            if (cellButtons[index] == null) continue;

            Image winImage = cellButtons[index].image;
            if (winImage == null) continue;

            winImage.DOKill();
            winImage.type = Image.Type.Filled;
            winImage.fillMethod = Image.FillMethod.Radial360;
            winImage.fillOrigin = 0;
            winImage.fillAmount = 0f;
            winImage.color = new Color(0f, 1f, 0f, 0.8f);
            winImage.DOFillAmount(1f, 0.8f).SetEase(Ease.OutCubic);
        }
    }
}
