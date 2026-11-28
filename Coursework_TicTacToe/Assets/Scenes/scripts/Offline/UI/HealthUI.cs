using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [SerializeField] private Slider xHealthSlider;
    [SerializeField] private Slider oHealthSlider;
    [SerializeField] private TMP_Text xHealthText;
    [SerializeField] private TMP_Text oHealthText;

    public void Initialize(int maxHealth)
    {
        if (xHealthSlider != null)
        {
            xHealthSlider.maxValue = maxHealth;
            xHealthSlider.value = maxHealth;
        }
        if (oHealthSlider != null)
        {
            oHealthSlider.maxValue = maxHealth;
            oHealthSlider.value = maxHealth;
        }
    }

    public void Refresh(int xHealth, int oHealth)
    {
        if (xHealthSlider != null) xHealthSlider.value = xHealth;
        if (oHealthSlider != null) oHealthSlider.value = oHealth;
        if (xHealthText != null) xHealthText.text = $"{xHealth} / {(int)xHealthSlider.maxValue}";
        if (oHealthText != null) oHealthText.text = $"{oHealth} / {(int)oHealthSlider.maxValue}";
    }
}
