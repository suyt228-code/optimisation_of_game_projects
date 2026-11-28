using Mirror;
using TMPro;
using UnityEngine;

public class OnlineMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private TMP_InputField addressInput; // можно оставить пустым для localhost
    [SerializeField] private AudioManager audioManager;

    private bool startingNetwork = false;

    private NetworkManager GetManager()
    {
        var nm = NetworkManager.singleton;
        if (nm == null)
            nm = FindFirstObjectByType<NetworkManager>();
        return nm;
    }

    private string GetNickname()
    {
        string nickname = nicknameInput != null ? nicknameInput.text : "";
        if (string.IsNullOrWhiteSpace(nickname))
            nickname = "guest";
        return nickname.Trim();
    }

    private string GetAddressOrDefault()
    {
        string address = addressInput != null ? addressInput.text : "";
        if (string.IsNullOrWhiteSpace(address))
            return "localhost";
        return address.Trim();
    }

    private void SaveNickname()
    {
        PlayerPrefs.SetString("PlayerNickName", GetNickname());
        PlayerPrefs.Save();
    }

    public void Host()
    {
        // Уже стартуем или сеть уже активна
        if (startingNetwork) return;
        if (NetworkServer.active || NetworkClient.isConnected) return;

        SaveNickname();
        audioManager?.PlayButtonClick();

        var nm = GetManager();
        if (nm == null)
        {
            Debug.LogError("NetworkManager not found");
            return;
        }

        startingNetwork = true;
        nm.StartHost();
    }

    public void Join()
    {
        // Уже стартуем или сеть уже активна
        if (startingNetwork) return;
        if (NetworkServer.active || NetworkClient.isConnected) return;

        SaveNickname();
        audioManager?.PlayButtonClick();

        var nm = GetManager();
        if (nm == null)
        {
            Debug.LogError("NetworkManager not found");
            return;
        }

        nm.networkAddress = GetAddressOrDefault();

        startingNetwork = true;
        nm.StartClient();
    }

    // Если объект выключили/включили, сбрасываем лок
    private void OnEnable()
    {
        startingNetwork = false;
    }

    private void OnDisable()
    {
        startingNetwork = false;
    }

    // Страховка: если сеть не активна, разрешаем повторный клик
    private void Update()
    {
        if (!NetworkServer.active && !NetworkClient.isConnected && !NetworkClient.active)
            startingNetwork = false;
    }
}