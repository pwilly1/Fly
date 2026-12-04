using UnityEngine;

public static class GameSettings
{
    private const string VolumeKey = "Fly.MasterVolume";
    private const string LookSpeedKey = "Fly.LookSpeed";
    private const string FullscreenKey = "Fly.Fullscreen";

    public const float DefaultVolume = 0.8f;
    public const float DefaultLookSpeed = 1f;

    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
    public static float LookSpeed => Mathf.Clamp(PlayerPrefs.GetFloat(LookSpeedKey, DefaultLookSpeed), 0.5f, 2f);
    public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, 1) != 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnLaunch()
    {
        AudioListener.volume = Volume;
        if (!Application.isEditor) Screen.fullScreen = Fullscreen;
    }

    public static void SetVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, value);
        AudioListener.volume = value;
        PlayerPrefs.Save();
    }

    public static void SetLookSpeed(float value)
    {
        PlayerPrefs.SetFloat(LookSpeedKey, Mathf.Clamp(value, 0.5f, 2f));
        PlayerPrefs.Save();
    }

    public static void SetFullscreen(bool value)
    {
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        if (!Application.isEditor) Screen.fullScreen = value;
        PlayerPrefs.Save();
    }
}
