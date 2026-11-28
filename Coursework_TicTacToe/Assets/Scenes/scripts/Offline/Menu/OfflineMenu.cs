using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class OfflineMenu : MonoBehaviour
{
    [SerializeField] string offlineScene = "OfflineGame";
    [SerializeField] AudioManager audioManager;
    [SerializeField] private SceneLoader sceneLoader;
    [SerializeField] private Button buttonX;
    [SerializeField] private Button buttonO;
    [SerializeField] private ButtonAnimator buttonAnimator;

    public void Start()
    {
        if (GameModeSettings.PlayerMark == Mark.Empty) return;
        if (GameModeSettings.PlayerMark == Mark.O) buttonAnimator.AnimateSelection(buttonO, buttonX);
        else buttonAnimator.AnimateSelection(buttonX, buttonO);
    }

    public void PlayVsPlayer()
    {
        StartCoroutine(PlayOffline(false));
    }

    public void PlayVsEasyBot()
    {
        GameModeSettings.SetDifficulty(BotDifficulty.Easy);
        StartCoroutine(PlayOffline(true));
    }

    public void PlayVsNormalBot()
    {
        GameModeSettings.SetDifficulty(BotDifficulty.Normal);
        StartCoroutine(PlayOffline(true));
    }

    public void PlayVsHardBot()
    {
        GameModeSettings.SetDifficulty(BotDifficulty.Hard);
        StartCoroutine(PlayOffline(true));
    }

    public IEnumerator PlayOffline(bool playWithBot)
    {
        audioManager.PlayButtonClick();
        yield return new WaitForSeconds(0.5f);
        GameModeSettings.SetPlayWithBot(playWithBot);
        sceneLoader?.LoadScene(offlineScene);
    }

    public void SelectX()
    {
        GameModeSettings.SetPlayerMark(Mark.X);
        buttonAnimator.AnimateSelection(buttonX, buttonO);
    }

    public void SelectO()
    {
        GameModeSettings.SetPlayerMark(Mark.O);
        buttonAnimator.AnimateSelection(buttonO, buttonX);
    }
}
