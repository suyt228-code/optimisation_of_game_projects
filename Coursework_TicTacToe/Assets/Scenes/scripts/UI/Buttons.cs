using System.Collections;
using UnityEngine;

public class Buttons : MonoBehaviour
{
    [SerializeField] GameObject panelOnline;
    [SerializeField] GameObject panelOffline;
    [SerializeField] GameObject panelMain;
    [SerializeField] GameObject panelSettings;
    [SerializeField] GameObject panelBot;
    [SerializeField] GameObject panelProfile;
    [SerializeField] AudioManager audioManager;

    public static bool playWithBot;

    public IEnumerator WaitMain()
    {
        yield return new WaitForSeconds(0.8f);
        panelMain?.SetActive(true);
        panelOffline?.SetActive(false);
        panelSettings?.SetActive(false);
        panelOnline?.SetActive(false);
    }

    public IEnumerator WaitProfile()
    {
        yield return new WaitForSeconds(0.8f);
        panelMain?.SetActive(false);
        panelOffline?.SetActive(false);
        panelSettings?.SetActive(false);
        panelOnline?.SetActive(false);
        panelProfile?.SetActive(true);
    }

    public IEnumerator WaitOffline()
    {
        yield return new WaitForSeconds(0.8f);
        panelMain?.SetActive(false);
        panelOffline?.SetActive(true);
        panelOnline?.SetActive(false);
        panelSettings?.SetActive(false);
    }

    public IEnumerator WaitOnline()
    {
        yield return new WaitForSeconds(0.8f);
        panelMain?.SetActive(false);
        panelOffline?.SetActive(false);
        panelOnline?.SetActive(true);
        panelSettings?.SetActive(false);
    }

    public IEnumerator WaitSettings()
    {
        yield return new WaitForSeconds(0.8f);
        panelMain?.SetActive(false);
        panelSettings?.SetActive(true);
        panelOffline?.SetActive(false);
        panelOnline?.SetActive(false);
    }

    public IEnumerator WaitBack()
    {
        yield return new WaitForSeconds(0.5f);
        panelMain?.SetActive(true);
        panelSettings?.SetActive(false);
        panelOffline?.SetActive(false);
        panelOnline?.SetActive(false);
        panelProfile?.SetActive(false);
    }

    public IEnumerator WaitBackBot()
    {
        yield return new WaitForSeconds(0.5f);
        panelBot?.SetActive(false);
        panelMain?.SetActive(false);
        panelSettings?.SetActive(false);
        panelOffline?.SetActive(true);
        panelOnline?.SetActive(false);
    }

    public IEnumerator WaitDifficultyBot()
    {
        yield return new WaitForSeconds(0.5f);
        panelBot?.SetActive(true);
        panelMain?.SetActive(false);
        panelOffline?.SetActive(false);
        panelOnline?.SetActive(false);
        panelSettings?.SetActive(false);
    }

    public void OpenMain()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitMain());
    }

    public void OpenOffline()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitOffline());
    }

    public void OpenOnline()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitOnline());
    }

    public void OpenSettings()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitSettings());
    }

    public void OpenDifficultyBot()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitDifficultyBot());
    }

    public void OpenProfile()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitProfile());
    }

    public void SetBack()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitBack());
    }

    public void SetBackBotMenu()
    {
        audioManager?.PlayButtonClick();
        StartCoroutine(WaitBackBot());
    }

    public void Exit()
    {
        audioManager?.PlayButtonClick();
        Application.Quit();
    }
}
