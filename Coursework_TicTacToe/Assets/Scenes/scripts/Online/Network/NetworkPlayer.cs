using System.Collections;
using Mirror;
using UnityEngine;

public class NetworkPlayer : NetworkBehaviour
{
    private NetworkGameManager gameManager;

    [SyncVar(hook = nameof(OnMarkChange))]
    private Mark playerMark;
    public Mark PlayerMark => playerMark;

    [SyncVar] private string playerName;
    [SyncVar] private bool isHost;

    public string PlayerName => playerName;
    public bool IsHost => isHost;

    public override void OnStartServer()
    {
        gameManager = FindObjectOfType<NetworkGameManager>();
        if (gameManager == null)
        {
            Debug.LogError("[NetworkPlayer] NetworkGameManager not found on server");
            return;
        }

        gameManager.AddPlayer(this);
        Debug.Log($"[NetworkPlayer] Added on server. conn={connectionToClient?.connectionId}, name={playerName}");
    }

    public override void OnStopServer()
    {
        if (gameManager == null)
            gameManager = FindObjectOfType<NetworkGameManager>();

        if (gameManager != null)
            gameManager.RemovePlayer(this);
    }

    public override void OnStartLocalPlayer()
    {
        StartCoroutine(BindBoardWhenReady());
    }

    private IEnumerator BindBoardWhenReady()
    {
        BoardUI board = null;
        float timeout = 5f;
        float t = 0f;

        while (board == null && t < timeout)
        {
            board = FindObjectOfType<BoardUI>();
            if (board == null)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        if (board == null)
        {
            Debug.LogError("[NetworkPlayer] BoardUI not found for local player");
            yield break;
        }

        board.SetLocalPlayer(this);
        board.RefreshBoard();
        board.BlockCell();

        Debug.Log($"[NetworkPlayer] Local player bound to BoardUI. mark={PlayerMark}");
    }

    private void OnMarkChange(Mark oldValue, Mark newValue)
    {
        BoardUI board = FindObjectOfType<BoardUI>();
        if (board == null) return;

        board.BlockCell();
    }

    public void SetMark(Mark mark)
    {
        if (!isServer) return;
        playerMark = mark;
        Debug.Log($"[NetworkPlayer] SetMark => {mark}");
    }

    public void RequestMove(int index)
    {
        if (!isLocalPlayer) return;
        CmdRequestMove(index);
    }

    [Command]
    private void CmdRequestMove(int index)
    {
        if (gameManager == null)
            gameManager = FindObjectOfType<NetworkGameManager>();

        if (gameManager == null)
        {
            Debug.LogError("[NetworkPlayer] CmdRequestMove: gameManager is NULL");
            return;
        }

        gameManager.TryMakeMove(this, index);
    }

    [Server]
    public void SetupFromLobby(string newName, bool newIsHost)
    {
        playerName = newName;
        isHost = newIsHost;
    }
}