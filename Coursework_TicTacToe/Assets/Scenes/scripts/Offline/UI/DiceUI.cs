using TMPro;
using UnityEngine;
using System.Collections;
using DG.Tweening;

public class DiceUI : MonoBehaviour
{
    [SerializeField] private GameObject dicePanel;
    [SerializeField] private TMP_Text eventDescriptionText;

    [SerializeField] private Transform diceCube;

    [SerializeField] private Vector3 startRotation;
    [SerializeField] private Vector3[] finalRotations = new Vector3[6];

    [SerializeField] private float spinDuration = 1.2f;
    [SerializeField] private float finalRotateDuration = 0.4f;
    [SerializeField] private float resultShowTime = 1.5f;

    public void Hide()
    {
        if (diceCube != null) diceCube.DOKill();

        dicePanel.SetActive(false);
    }

    private Vector3 GetFinalRotation(int number)
    {
        if (finalRotations == null) return Vector3.zero;
        if (finalRotations.Length < 6) return Vector3.zero;
        if (number < 1 || number > 6) return Vector3.zero;

        return finalRotations [number - 1];
    }

    public IEnumerator PlayRoll(int number, string description)
    {
        dicePanel.SetActive(true);

        if (eventDescriptionText != null) eventDescriptionText.text = "Кубик крутится..."; 

        if (diceCube == null)
        {
            if (eventDescriptionText != null) eventDescriptionText.text = description;
            yield break;
        }

        diceCube.DOKill();
        diceCube.localEulerAngles = startRotation;

        Vector3 spinRotation = startRotation + new Vector3(
            720f + UnityEngine.Random.Range(0f, 360f),
            720f + UnityEngine.Random.Range(0f, 360f),
            720f + UnityEngine.Random.Range(0f, 360f)
            );

        Tween spinTween = diceCube
            .DOLocalRotate(spinRotation, spinDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.InOutCubic);

        yield return spinTween.WaitForCompletion();

        Vector3 targetRotation = GetFinalRotation(number);

        Tween finalTween = diceCube
            .DOLocalRotate(targetRotation, finalRotateDuration, RotateMode.Fast)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);

        yield return finalTween.WaitForCompletion();

        if (eventDescriptionText != null) eventDescriptionText.text = description;

        yield return new WaitForSeconds(resultShowTime);
    }
}
