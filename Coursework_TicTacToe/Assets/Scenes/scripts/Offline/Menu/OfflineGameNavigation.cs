using UnityEngine;

public class OfflineGameNavigation : MonoBehaviour
{
    [SerializeField] private string menuSceneName;
    [SerializeField] private float delay = 0.5f;
    [SerializeField] private SceneLoader sceneLoader;
    [SerializeField] private AudioManager audioManager;

    public void ExitToMenu()
    {
        audioManager?.PlayButtonClick();

        if (sceneLoader == null) return;
        StartCoroutine(sceneLoader.LoadSceneWithDelay(menuSceneName, delay));
    }
}