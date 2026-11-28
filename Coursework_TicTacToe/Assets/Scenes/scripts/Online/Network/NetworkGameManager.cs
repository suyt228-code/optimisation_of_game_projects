using Mirror;
using System.Collections.Generic;
using UnityEngine;

public class SyncListMark : SyncList<Mark> { }

public class NetworkGameManager : NetworkBehaviour
{
    public readonly SyncListMark cells = new SyncListMark();
    [SyncVar(hook = nameof(OnCurrentTurnChanged))]
    public Mark currentturn;
    [SyncVar(hook = nameof(OnGameOverChanged))]
    public bool gameover = false;
    [SyncVar(hook = nameof(OnMatchStartChanged))]
    public bool matchstart = false;
    [SyncVar(hook = nameof(OnWinMarkChanged))]
    public Mark winMark;
    private BoardUI board;
    private NetworkPlayer playerX;
    private NetworkPlayer playerO;
    private int[] winLine = new int[3];
    private List<NetworkPlayer> playerList = new List<NetworkPlayer>();


    public override void OnStartClient()
    {
        base.OnStartClient();

        cells.OnAdd += OnCellAdded;
        cells.OnSet += OnCellSet;
        cells.OnClear += OnCellCleared;
    }

    public override void OnStopClient()
    {
        base.OnStopClient();

        cells.OnAdd -= OnCellAdded;
        cells.OnSet -= OnCellSet;
        cells.OnClear -= OnCellCleared;
    }

    private void OnCellAdded(int index)
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.RefreshBoard();
        board.BlockCell();
    }

    private void OnCellSet(int index, Mark oldValue)
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.RefreshBoard();
        board.BlockCell();
    }

    private void OnCellCleared()
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.RefreshBoard();
        board.BlockCell();
    }

    private Mark[] GetCellArray()
    {
        Mark[] result = new Mark[cells.Count];

        for (int i = 0; i < cells.Count; i++) result[i] = cells[i];
        return result;
    }

    public void StartMatch(NetworkPlayer firstplayer, NetworkPlayer secondplayer)
    {
        matchstart = true;
        playerX = firstplayer;
        playerO = secondplayer;
        winMark = Mark.Empty;
        firstplayer.SetMark(Mark.X);
        secondplayer.SetMark(Mark.O);
        ClearBoard();
        currentturn = Mark.X;
        gameover = false;
        board?.RefreshBoard();
        board?.BlockCell();
    }

    private void OnCurrentTurnChanged(Mark oldValue, Mark newValue)
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.BlockCell();
    }

    private void OnMatchStartChanged(bool oldValue, bool newValue)
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.BlockCell();
    }

    private void OnGameOverChanged(bool oldValue, bool newValue)
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.BlockCell();
    }

    private void OnWinMarkChanged(Mark oldValue, Mark newValue)
    {
        if (board == null) board = FindAnyObjectByType<BoardUI>();
        if (board == null) return;

        board.BlockCell();
        board.ShowResult(newValue);
    }

    public void AddPlayer(NetworkPlayer player)
    {
        if (playerList.Contains(player)) return;
        else playerList.Add(player);
        if (playerList.Count == 2) StartMatch(playerList[0], playerList[1]);
    }

    public void RemovePlayer(NetworkPlayer player)
    {
        playerList.Remove(player);
        matchstart = false;
        gameover = false;
        ClearBoard();
        board?.BlockCell();
    }

    [Server]
    public void ClearBoard()
    {
        cells.Clear();
        for (int i = 0; i < 9; i++)
            cells.Add(Mark.Empty);
    }

    public void ChangeTurn()
    {
        if (currentturn == Mark.X) currentturn = Mark.O;
        else currentturn = Mark.X;
    }

    public void TryMakeMove(NetworkPlayer player, int index)
    {
        if (gameover)
        {
            Debug.Log("[TryMakeMove] reject: gameover");
            return;
        }

        if (index < 0 || index > 8)
        {
            Debug.Log("[TryMakeMove] reject: bad index");
            return;
        }

        if (player.PlayerMark != currentturn)
        {
            Debug.Log("[TryMakeMove] reject: not your turn");
            return;
        }

        if (cells[index] != Mark.Empty)
        {
            Debug.Log("[TryMakeMove] reject: cell not empty");
            return;
        }

        cells[index] = player.PlayerMark;
        Debug.Log($"[TryMakeMove] accepted: set {player.PlayerMark} at {index}");

        Mark[] currentCells = GetCellArray();

        if (GameRules.CheckWin(currentCells, player.PlayerMark, out winLine))
        {
            gameover = true;
            winMark = player.PlayerMark;
            board?.RefreshBoard();
            board?.BlockCell();
            return;
        }

        if (GameRules.IsDraw(currentCells))
        {
            gameover = true;
            winMark = Mark.Empty;
            board?.RefreshBoard();
            board?.BlockCell();
            return;
        }

        ChangeTurn();
    }

    [ClientRpc]
    public void RpcRefreshBoard()
    {
        if (board == null) return;
        board.RefreshBoard();
        board.BlockCell();
    }
}
