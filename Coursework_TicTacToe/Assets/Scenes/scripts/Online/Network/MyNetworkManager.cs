using Mirror;
using System.Collections.Generic;
using UnityEngine;

public class MyNetworkManager : NetworkManager
{
    private class LobbyPlayerData
    {
        public NetworkConnectionToClient conn;
        public string playerName;
        public bool isHost;
    }

    [Header("Game Settings")]
    public GameObject networkPlayerPrefab;
    public string gameSceneName = "OnlineGame";

    private readonly List<LobbyPlayerData> cachedPlayers = new List<LobbyPlayerData>();

    [HideInInspector] public bool isGameStarting;

    [Server]
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        if (conn.identity != null)
        {
            Debug.LogWarning($"Skip AddPlayer: connection {conn.connectionId} already has player");
            return;
        }

        base.OnServerAddPlayer(conn);
    }

    [Server]
    public void CacheLobbyPlayers()
    {
        cachedPlayers.Clear();

        LobbyPlayer[] players = FindObjectsOfType<LobbyPlayer>();
        foreach (LobbyPlayer player in players)
        {
            cachedPlayers.Add(new LobbyPlayerData
            {
                conn = player.connectionToClient,
                playerName = player.PlayerName,
                isHost = player.IsHost
            });
        }
    }

    public override void OnServerSceneChanged(string sceneName)
    {
        if (sceneName == gameSceneName)
        {
            foreach (LobbyPlayerData data in cachedPlayers)
            {
                if (data.conn == null) continue;

                GameObject newPlayerObject = Instantiate(networkPlayerPrefab);
                NetworkPlayer newPlayer = newPlayerObject.GetComponent<NetworkPlayer>();
                newPlayer.SetupFromLobby(data.playerName, data.isHost);

                if (data.conn.identity != null)
                    NetworkServer.RemovePlayerForConnection(data.conn);

                NetworkServer.AddPlayerForConnection(data.conn, newPlayerObject);
            }

            cachedPlayers.Clear();
            isGameStarting = false;
            return;
        }

        // Возврат в не-игровую сцену (лобби/меню)
        autoCreatePlayer = true;
        isGameStarting = false;
    }

    public override void OnStopServer()
    {
        base.OnStopServer();
        autoCreatePlayer = true;
        isGameStarting = false;
        cachedPlayers.Clear();
    }
}