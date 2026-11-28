using System.Collections;
using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private OfflineGameController game;
    [SerializeField] GameObject panelPause;
    [SerializeField] GameObject panelSettings;
    [SerializeField] AudioManager audioManager;

    public IEnumerator WaitBackPause()
    {
        yield return new WaitForSeconds(0.5f);
        panelPause?.SetActive(true);
        panelSettings?.SetActive(false);
    }
    public IEnumerator WaitPause()
    {
        yield return new WaitForSeconds(0.5f);
        game.PauseGame();
        panelPause?.SetActive(true);
    }

    public IEnumerator WaitReturn()
    {
        yield return new WaitForSeconds(0.5f);
        game.ResumeGame();
        panelPause?.SetActive(false);
    }

    public IEnumerator WaitSettings()
    {
        yield return new WaitForSeconds(0.8f);
        panelPause?.SetActive(false);
        panelSettings?.SetActive(true);
    }

    public void OpenSettings()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitSettings());
    }

    public void OpenPause()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitPause());
    }

    public void SetBackPause()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitBackPause());
    }

    public void ReturnGame()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitReturn());
    }
}
