using UnityEngine;
using DG.Tweening;

public class CellsAnimator : MonoBehaviour
{
    public void AnimateAppear(Transform target)
    {
        if (target == null) return;

        target.DOKill();
        target.localScale = Vector3.zero;
        target.DOScale(1f, 0.3f).SetEase(Ease.OutBack);
    }
}
