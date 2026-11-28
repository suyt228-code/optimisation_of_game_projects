using Mirror;
using UnityEngine;

public class LobbyPlayer : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnNameChanged))]
    private string playerName;
    public string PlayerName => playerName;

    [SyncVar(hook = nameof(OnReadyChanged))]
    private bool isReady;

    [SyncVar]
    private bool isHost;
    public bool IsHost => isHost;
    public bool IsReady => isReady;

    public override void OnStartServer()
    {
        LobbyPlayer[] players = FindObjectsOfType<LobbyPlayer>();
        SetHost(players.Length == 1);
    }

    private void OnNameChanged(string oldValue, string newValue)
    {
        LobbyUI lobbyUI = FindObjectOfType<LobbyUI>();
        if (lobbyUI == null) return;
        lobbyUI.RefreshLobby();
    }

    private void OnReadyChanged(bool oldValue, bool newValue)
    {
        LobbyUI lobbyUI = FindObjectOfType<LobbyUI>();
        if (lobbyUI == null) return;
        lobbyUI.RefreshLobby();
    }

    public override void OnStartLocalPlayer()
    {
        string nickname = PlayerPrefs.GetString("PlayerNickName", "guest");
        CmdSetName(nickname);

        LobbyUI lobbyUI = FindObjectOfType<LobbyUI>();
        if (lobbyUI == null) return;
        lobbyUI.RefreshLobby();
    }

    public void StartGame()
    {
        LobbyUI lobbyUI = FindObjectOfType<LobbyUI>();
        if (lobbyUI == null) return;

        CmdStartGame();
    }

    [TargetRpc]
    private void TargetSetAutoCreate(NetworkConnectionToClient target, bool value)
    {
        if (NetworkManager.singleton != null)
            NetworkManager.singleton.autoCreatePlayer = value;
    }

    [Server]
    public void SetHost(bool value)
    {
        isHost = value;
    }

    [Command]
    private void CmdSetName(string newName)
    {
        playerName = newName;
    }

    [Command]
    private void CmdToggleReady()
    {
        isReady = !isReady;
    }

    [Command]
    private void CmdStartGame()
    {
        if (!isHost) return;

        MyNetworkManager manager = NetworkManager.singleton as MyNetworkManager;
        if (manager == null) return;

        if (manager.isGameStarting) return;

        LobbyPlayer[] players = FindObjectsOfType<LobbyPlayer>();
        if (players.Length != 2) return;
        if (!players[0].IsReady || !players[1].IsReady) return;

        manager.isGameStarting = true;

        // Отключаем автоспавн на сервере и клиентах перед сменой сцены
        manager.autoCreatePlayer = false;
        foreach (LobbyPlayer p in players)
        {
            if (p.connectionToClient != null)
                p.TargetSetAutoCreate(p.connectionToClient, false);
        }

        manager.CacheLobbyPlayers();
        NetworkManager.singleton.ServerChangeScene(manager.gameSceneName);
    }

    public void ToggleReady()
    {
        if (!isLocalPlayer) return;
        CmdToggleReady();
    }
}