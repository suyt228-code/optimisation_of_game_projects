using UnityEngine;

public static class VolumeSettings
{
    private const string VolumeKey = "Volume";

    public static float LoadVolume(float defaultVolume = 0.5f)
    {
        return PlayerPrefs.GetFloat(VolumeKey, defaultVolume);
    }

    public static void SaveVolume(float volume)
    {
        PlayerPrefs.SetFloat(VolumeKey, volume);
        PlayerPrefs.Save();
    }
}