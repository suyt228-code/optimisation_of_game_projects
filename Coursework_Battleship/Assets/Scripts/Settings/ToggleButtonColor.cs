using UnityEngine;
using UnityEngine.UI;

/// <summary>Switches a button between "selected" and "unselected" colours on every click.</summary>
// Bug fix: the file used to be ChangeButtonColor.cs while the class is ToggleButtonColor, so Unity could not
// load the component in the Settings scene ("missing script"), and OnButtonClick was never subscribed.
public class ToggleButtonColor : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Color selectedColor = Color.green;
    [SerializeField] Color unselectedColor = Color.red;
    private bool isGreen = false;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
    }

    void OnEnable()
    {
        if (button != null) button.onClick.AddListener(OnButtonClick);
        UpdateColor();
    }

    void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(OnButtonClick);
    }

    void OnButtonClick()
    {
        isGreen = !isGreen;
        UpdateColor();
    }

    void UpdateColor()
    {
        if (button == null) return;

        ColorBlock colors = button.colors;
        colors.normalColor = isGreen ? selectedColor : unselectedColor;
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
    }
}
