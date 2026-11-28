using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerProfileUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private TMP_Text winText;
    [SerializeField] private TMP_Text lossText;
    [SerializeField] private TMP_InputField newNameInput;
    [SerializeField] private Button confirmName;
    private PlayerProfile playerProfile;

    private void Start()
    {
        if (PlayerProfileManager.Instance == null) return;
        playerProfile = PlayerProfileManager.Instance.Profile;
        UpdateProfileUI();
        confirmName.onClick.AddListener(OnConfirmNameClicked);
    }

    private void UpdateProfileUI()
    {
        nameText.text = playerProfile.Name;
        levelText.text = $"{playerProfile.Level}";
        experienceText.text = $"{playerProfile.Experience} / {playerProfile.RequiredExperience}";
        winText.text = $"{playerProfile.Wins}";
        lossText.text = $"{playerProfile.Losses}";
    }

    private void OnConfirmNameClicked()
    {
        playerProfile.ChangeName(newNameInput.text);
        UpdateProfileUI();
        newNameInput.text = "";
    }
}
