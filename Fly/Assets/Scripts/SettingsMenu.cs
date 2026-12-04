using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Text volumeValue;
    [SerializeField] private Slider lookSpeedSlider;
    [SerializeField] private Text lookSpeedValue;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Text fullscreenValue;

    private void OnEnable()
    {
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        lookSpeedSlider.SetValueWithoutNotify(GameSettings.LookSpeed);
        fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        UpdateVolumeLabel(GameSettings.Volume);
        UpdateLookSpeedLabel(GameSettings.LookSpeed);
        UpdateFullscreenLabel(GameSettings.Fullscreen);

        volumeSlider.onValueChanged.AddListener(ChangeVolume);
        lookSpeedSlider.onValueChanged.AddListener(ChangeLookSpeed);
        fullscreenToggle.onValueChanged.AddListener(ChangeFullscreen);
    }

    private void OnDisable()
    {
        volumeSlider.onValueChanged.RemoveListener(ChangeVolume);
        lookSpeedSlider.onValueChanged.RemoveListener(ChangeLookSpeed);
        fullscreenToggle.onValueChanged.RemoveListener(ChangeFullscreen);
    }

    private void ChangeVolume(float value)
    {
        GameSettings.SetVolume(value);
        UpdateVolumeLabel(value);
    }

    private void ChangeLookSpeed(float value)
    {
        GameSettings.SetLookSpeed(value);
        UpdateLookSpeedLabel(value);
    }

    private void ChangeFullscreen(bool value)
    {
        GameSettings.SetFullscreen(value);
        UpdateFullscreenLabel(value);
    }

    private void UpdateVolumeLabel(float value)
    {
        volumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void UpdateLookSpeedLabel(float value)
    {
        lookSpeedValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void UpdateFullscreenLabel(bool value)
    {
        fullscreenValue.text = value ? "On" : "Off";
    }
}
