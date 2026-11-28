using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LobbyUI : MonoBehaviour
{
    [SerializeField] TMP_Text Text_Room;
    [SerializeField] TMP_Text Player1_Name;
    [SerializeField] TMP_Text Player1_Role;
    [SerializeField] TMP_Text Player1_Ready;
    [SerializeField] TMP_Text Player2_Name;
    [SerializeField] TMP_Text Player2_Role;
    [SerializeField] TMP_Text Player2_Ready;
    [SerializeField] GameObject Button_Ready;
    [SerializeField] GameObject Button_Start;
    [SerializeField] GameObject Button_Leave;
    public LobbyPlayer localPlayer;
    private AudioManager audioManager;

    private void Start()
    {
        Debug.Log("LobbyUI found");
    }
    public void RefreshLobby()
    {
        Player1_Name.text = "Empty";
        Player1_Role.text = "-----";
        Player1_Ready.text = "Not Ready";
        Player2_Name.text = "Empty";
        Player2_Role.text = "-----";
        Player2_Ready.text = "Not Ready";

        LobbyPlayer[] players = FindObjectsOfType<LobbyPlayer>();

        foreach (LobbyPlayer player in players)
        {
            if (player.isLocalPlayer)
            {
                localPlayer = player;
                break;
            }
        }

        if (players.Length > 0 )
        {
            Player1_Name.text = players[0].PlayerName;
            Player1_Role.text = players[0].IsHost ? "Host" : "Client";
            if (players[0].IsReady == true) Player1_Ready.text = "Ready";
            else Player1_Ready.text = "Not Ready";
        }

        if (players.Length > 1 )
        {
            Player2_Name.text = players[1].PlayerName;
            Player2_Role.text = players[1].IsHost ? "Host" : "Client";
            if (players[1].IsReady == true) Player2_Ready.text = "Ready";
            else Player2_Ready.text = "Not Ready";
        }

        Text_Room.text = "Игроков в комнате: " + players.Length + "/2";

        bool bothReady = players.Length == 2 && players[0].IsReady && players[1].IsReady;
        bool localHost = localPlayer != null && localPlayer.IsHost;
        if (Button_Start == null) return;
        Button_Start.SetActive(false);
        if (localPlayer == null || players.Length < 2) Button_Start.SetActive(false);
        if (bothReady && localHost) Button_Start.SetActive(true);
    }

    public void OnStartClicked()
    {
        if (localPlayer == null) return;
        localPlayer.StartGame();
    }

    public void OnReadyClicked()
    {
        if (localPlayer == null) return;
        localPlayer.ToggleReady();
    }
    public IEnumerator WaitExit()
    {
        yield return new WaitForSeconds(0.5f);
        SceneManager.LoadScene("Menu");
    }
    public void ExitM()
    {
        audioManager.PlayButtonClick();
        StartCoroutine(WaitExit());
    }
}
