using System.Collections;
using UnityEngine;

public class OfflineGameController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioManager audioManager;

    [Header("Animation")]
    [SerializeField] private CellsAnimator cellAnimator;
    [SerializeField] private ButtonAnimator buttonAnimator;
    [SerializeField] private WinLineAnimator winLineAnimator;

    [Header("UI")]
    [SerializeField] private OfflineBoardUI boardUI;
    [SerializeField] private OfflineGameResultUI resultUI;
    [SerializeField] private TurnIndicatorUI indicatorUI;

    [Header("Health and setting for healths")]
    [SerializeField] private HealthUI healthUI;
    [SerializeField] private DiceUI diceUI;
    [SerializeField] private int lineDamage = 25;
    [SerializeField] private int healAmount = 15;
    [SerializeField] private int diceDamage = 10;
    [SerializeField] private int turnsToRandomDice = 6;
    [SerializeField] private PlayerHealth xHealth;
    [SerializeField] private PlayerHealth oHealth;

    private BoardState boardState;
    private Mark currentPlayer = Mark.X;
    private Mark playerMark;
    private Mark botMark;
    private bool gameOver = false;
    private int[] winLine = new int[3];
    private SimpleBotAI bot;
    private Coroutine PauseCor;
    private DiceRoller diceRoller;
    private DiceEventSystem diceEventSystem;
    private MatchEffects matchEffects;
    private int turnsWithoutLine;
    
    private void Start()
    {
        bot = new SimpleBotAI();
        boardState = new BoardState();
        diceRoller = new DiceRoller();
        matchEffects = new MatchEffects();
        diceEventSystem = new DiceEventSystem();
        playerMark = GameModeSettings.PlayerMark;
        if (playerMark == Mark.O) botMark = Mark.X;
        else botMark = Mark.O;
        indicatorUI?.ShowTurn(currentPlayer);
        if (GameModeSettings.PlayWithBot && botMark == Mark.X)
        {
            BlockButton(true);
            PauseCor = StartCoroutine(BotMoveDelay());
        }
        healthUI?.Initialize(xHealth.MaxHealth);
        healthUI?.Refresh(xHealth.CurrentHealth, oHealth.CurrentHealth);
    }

    private void CheckInWin()
    {
        gameOver = true;

        resultUI?.ShowWin(currentPlayer);
        winLineAnimator?.AnimateWinLine(boardUI.CellButtons, winLine);
        audioManager?.PlayWin();
        return;
    }

    public void OnCellClicked(int index)
    {
        if (gameOver) return;
        if (!boardState.IsCellEmpty(index)) return;
        if (!gameOver && GameModeSettings.PlayWithBot && currentPlayer == botMark) return;

        buttonAnimator?.AnimateClick(boardUI.CellButtons[index]);
        boardState.SetCell(index, currentPlayer);
        boardUI?.ShowMark(index, currentPlayer);
        cellAnimator?.AnimateAppear(boardUI.GetCellTransform(index));
        boardUI.CellButtons[index].interactable = false;
        if (GameRules.CheckWin(boardState.Cells, currentPlayer, out winLine))
        {
            StartCoroutine(HandleLineCompleted(currentPlayer));
            return;
        }
        if (GameRules.IsDraw(boardState.Cells))
        {
            StartCoroutine(HandleDrawRound());
            return;
        }

        UpdateTurnUI();
        audioManager.PlayPlaceMark();

        if (!gameOver && currentPlayer == botMark && GameModeSettings.PlayWithBot)
        {
            BlockButton(true);
            PauseCor = StartCoroutine(BotMoveDelay());
        }
    }

    private void BotTurn()
    {
        int move = bot.GetMove(boardState.Cells, GameModeSettings.Difficulty, botMark, playerMark);

        if (gameOver) return;
        if (move == -1) return;
        if (!boardState.IsCellEmpty(move)) return;

        boardState.SetCell(move, botMark);
        boardUI?.ShowMark(move, botMark);
        cellAnimator?.AnimateAppear(boardUI.GetCellTransform(move));
        boardUI.CellButtons[move].interactable = false;

        if (GameRules.CheckWin(boardState.Cells, botMark, out winLine))
        {
            GameModeSettings.SetWinStreak(1);
            StartCoroutine(HandleLineCompleted(botMark));
            return;
        }

        if (GameRules.IsDraw(boardState.Cells))
        {
            GameModeSettings.SetWinStreak(0);
            StartCoroutine(HandleDrawRound());
            return;
        }
        audioManager?.PlayPlaceMark();
        UpdateTurnUI();

        if (!gameOver) BlockButton(false);
    }

    private void BlockButton(bool blocked)
    {
        boardUI?.SetButtonsBlocked(blocked, boardState.Cells);
    }

    public void PauseGame()
    {
        if (gameOver) return;

        StopBotDelay();
        BlockButton(true);
    }

    public void ResumeGame()
    {
        if (gameOver) return;

        if (currentPlayer == botMark && GameModeSettings.PlayWithBot && PauseCor == null)
        {
            PauseCor = StartCoroutine(BotMoveDelay());
            return;
        }
        BlockButton(false);
    }

    private void StopBotDelay()
    {
        if (PauseCor == null) return;

        StopCoroutine(PauseCor);
        PauseCor = null;
    }

    private void UpdateTurnUI()
    {
        if (currentPlayer == Mark.X) currentPlayer = Mark.O;
        else currentPlayer = Mark.X;

        indicatorUI?.ShowTurn(currentPlayer);
    }

    public void ResetGameState()
    {
        gameOver = false;
        currentPlayer = Mark.X;
        PauseCor = null;
    }

    public void Restart()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(RestartWithDelay());
    }

    private IEnumerator RestartWithDelay()
    {
        yield return new WaitForSeconds(0.5f);

        StopAllCoroutines();

        ResetGameState();

        turnsWithoutLine = 0;
        xHealth.ResetHealth();
        oHealth.ResetHealth();
        healthUI.Refresh(xHealth.CurrentHealth, oHealth.CurrentHealth);
        diceUI.Hide();
        resultUI?.HideAll();
        indicatorUI?.ShowTurn(currentPlayer);
        boardState.Clear();
        boardUI?.ResetBoard(boardState.Cells);
        if (GameModeSettings.PlayWithBot && currentPlayer == botMark)
        {
            BlockButton(true);
            PauseCor = StartCoroutine(BotMoveDelay());
        }
        else BlockButton(false);
    }

    private IEnumerator HandleDrawRound()
    {
        turnsWithoutLine++;
        BlockButton(true);
        audioManager?.PlayDraw();
        if (turnsWithoutLine >= turnsToRandomDice)
        {
            turnsWithoutLine = 0;

            Mark randomPlayer = GetRandomPlayer();

            int number = diceRoller.Roll();
            DET diceEvent = diceEventSystem.GetEventByRoll(number);
            string description = diceEventSystem.GetDescription(diceEvent);

            yield return StartCoroutine(diceUI.PlayRoll(number, description));

            ApplyDiceEvent(randomPlayer, diceEvent);
        }
        yield return new WaitForSeconds(2f);
        boardState.Clear();
        boardUI?.ResetBoard(boardState.Cells);
        diceUI.Hide();
        if (GameModeSettings.PlayWithBot && currentPlayer == botMark) PauseCor = StartCoroutine(BotMoveDelay());
        else BlockButton(false);
    }

    private IEnumerator BotMoveDelay()
    {
        yield return new WaitForSeconds(1f);
        BotTurn();
        PauseCor = null;
    }

    private IEnumerator HandleLineCompleted(Mark attacker)
    {
        BlockButton(true);
        int damage = CalculateDamage(attacker);
        Mark defender = GetDefender(attacker);
        turnsWithoutLine = 0;
        winLineAnimator?.AnimateWinLine(boardUI.CellButtons, winLine);
        if (defender == Mark.X)
        {
            ApplyDamageToPlayer(Mark.X, damage);
            if (xHealth.IsDead())
            {
                gameOver = true;
                resultUI?.ShowWin(attacker);
            }
        }   
        if (defender == Mark.O)
        {
            ApplyDamageToPlayer(Mark.O, damage);
            if (oHealth.IsDead())
            {
                gameOver = true;
                resultUI?.ShowWin(attacker);
            }
        }
        if (gameOver) yield break;

        int number = diceRoller.Roll();
        DET diceEvent = diceEventSystem.GetEventByRoll(number);
        string description = diceEventSystem.GetDescription(diceEvent);
        yield return StartCoroutine(diceUI.PlayRoll(number, description));

        ApplyDiceEvent(attacker, diceEvent);
        StartCoroutine(StartNextRoundAfterDelay());
    }

    private void ApplyDiceEvent(Mark player, DET eventType)
    {
        Mark randomPlayer = GetRandomPlayer();
        switch (eventType)
        {
            case DET.DamageSelf:
                ApplyDamageToPlayer(player, diceDamage);
                break;
            case DET.SkipEnemyTurn:
                matchEffects.SetSkipTurn(randomPlayer);
                break;
            case DET.DamageEnemy:
                ApplyDamageToPlayer(GetDefender(player), diceDamage);
                break;
            case DET.DoubleNextDamage:
                matchEffects.SetDoubleDamage(player);
                break;
            case DET.HealSelf:
                HealPlayer(player, healAmount);
                break;
            case DET.Nothing:
                break;
        }
    }

    private Mark GetRandomPlayer()
    {
        int number = UnityEngine.Random.Range(0, 2);
        if (number == 0) return Mark.X;
        return Mark.O;
    }

    private Mark GetDefender(Mark attacker)
    {
        if (attacker == Mark.X) return Mark.O;
        return Mark.X;
    }

    private void ApplyDamageToPlayer(Mark target, int damage)
    {
        if (target == Mark.O) oHealth.TakeDamage(damage);
        if (target == Mark.X) xHealth.TakeDamage(damage);

        healthUI?.Refresh(xHealth.CurrentHealth, oHealth.CurrentHealth);
    }

    private void HealPlayer(Mark target, int amount)
    {
        if (target == Mark.O) oHealth.Heal(amount);
        if (target == Mark.X) xHealth.Heal(amount);

        healthUI?.Refresh(xHealth.CurrentHealth, oHealth.CurrentHealth);
    }

    private int CalculateDamage(Mark attacker)
    {
        int damage = lineDamage;

        if (matchEffects.ConsumeDoubleDamage(attacker)) damage *= 2;

        return damage;
    }

    private IEnumerator StartNextRoundAfterDelay()
    {
        yield return new WaitForSeconds(3f);

        if (gameOver) yield break;
        boardState?.Clear();
        boardUI?.ResetBoard(boardState.Cells);

        diceUI.Hide();
        if (GameModeSettings.PlayWithBot && currentPlayer == botMark)
        {
            BlockButton(true);
            PauseCor = StartCoroutine(BotMoveDelay());
        }
        else BlockButton(false);
    }
}