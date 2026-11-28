using UnityEngine;

public class PlayerProfileManager : MonoBehaviour
{
    public static PlayerProfileManager Instance { get; private set; }
    public PlayerProfile Profile { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Profile = new PlayerProfile();
            DontDestroyOnLoad(gameObject);
        }            
        else Destroy(gameObject);
    }
}
