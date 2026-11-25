using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FlightUI : MonoBehaviour
{
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private GameObject resultsRoot;
    [SerializeField] private RectTransform progressBadge;
    [SerializeField] private RectTransform resultCard;
    [SerializeField] private CanvasGroup resultsGroup;
    [SerializeField] private Text ringValue;
    [SerializeField] private Text timerValue;
    [SerializeField] private Text medalValue;
    [SerializeField] private Text finalTimeValue;
    [SerializeField] private Text thresholdValue;
    [SerializeField] private Text controlsText;
    [SerializeField] private Text speedValue;
    [SerializeField] private Text flapValue;
    [SerializeField] private Image speedFill;
    [SerializeField] private Image flapFill;
    [SerializeField] private GameObject checkpointToast;
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button resultsMenuButton;
    [SerializeField] private BirdFlightController birdFlight;
    [SerializeField] private Image medalImage;
    [SerializeField] private Sprite goldMedal;
    [SerializeField] private Sprite silverMedal;
    [SerializeField] private Sprite bronzeMedal;
    [SerializeField] private Button retryButton;

    private Action restartAction;
    private int displayedRing;
    private float progressChangedAt;
    private float resultsShownAt;
    private float recoveryMessageUntil;
    private string defaultControlsText;
    private float checkpointToastUntil;
    private bool paused;

    private void Awake()
    {
        if (controlsText != null) defaultControlsText = controlsText.text;
        retryButton.onClick.AddListener(OnRetryClicked);
        if (pauseButton != null) pauseButton.onClick.AddListener(Pause);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(RestartFromPause);
        if (menuButton != null) menuButton.onClick.AddListener(ReturnToMenu);
        if (resultsMenuButton != null) resultsMenuButton.onClick.AddListener(ReturnToMenu);
        if (birdFlight == null) birdFlight = FindAnyObjectByType<BirdFlightController>();
        resultsRoot.SetActive(false);
        if (checkpointToast != null) checkpointToast.SetActive(false);
        if (pauseRoot != null) pauseRoot.SetActive(false);
        EnsureEventSystem();
    }

    private void OnDestroy()
    {
        if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        if (pauseButton != null) pauseButton.onClick.RemoveListener(Pause);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartFromPause);
        if (menuButton != null) menuButton.onClick.RemoveListener(ReturnToMenu);
        if (resultsMenuButton != null) resultsMenuButton.onClick.RemoveListener(ReturnToMenu);
        if (paused) Time.timeScale = 1f;
    }

    private void Update()
    {
        if (recoveryMessageUntil > 0f && Time.unscaledTime >= recoveryMessageUntil)
            ClearRecoveryMessage();

        if (checkpointToast != null && checkpointToast.activeSelf && Time.unscaledTime >= checkpointToastUntil)
            checkpointToast.SetActive(false);

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !resultsRoot.activeSelf)
        {
            if (paused) Resume();
            else Pause();
        }

        if (hudRoot.activeSelf)
        {
            float elapsed = Time.unscaledTime - progressChangedAt;
            float bump = Mathf.Clamp01(1f - elapsed / 0.35f);
            progressBadge.localScale = Vector3.one * (1f + 0.09f * bump * bump);
            if (birdFlight != null)
            {
                if (speedValue != null) speedValue.text = birdFlight.CurrentForwardSpeed.ToString("F1");
                if (speedFill != null) speedFill.fillAmount = Mathf.Clamp01(birdFlight.CurrentForwardSpeed / birdFlight.MaxForwardSpeed);
                if (flapFill != null) flapFill.fillAmount = birdFlight.FlapReadyFraction;
                if (flapValue != null) flapValue.text = birdFlight.FlapReadyFraction >= 0.999f ? "READY" : "RECHARGING";
            }
        }

        if (resultsRoot.activeSelf)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - resultsShownAt) / 0.45f);
            resultsGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
            resultCard.localScale = Vector3.one * Mathf.Lerp(0.82f, 1f, Mathf.SmoothStep(0f, 1f, t));
        }
    }

    public void SetRestartAction(Action action)
    {
        restartAction = action;
    }

    public void ShowProgress(int nextRing, int totalRings, float elapsedSeconds)
    {
        resultsRoot.SetActive(false);
        hudRoot.SetActive(true);
        if (displayedRing != nextRing)
        {
            if (displayedRing > 0 && nextRing > displayedRing && checkpointToast != null)
            {
                checkpointToast.SetActive(true);
                checkpointToastUntil = Time.unscaledTime + 1.7f;
            }
            displayedRing = nextRing;
            progressChangedAt = Time.unscaledTime;
        }

        ringValue.text = $"{Mathf.Max(0, nextRing - 1)}/{totalRings}";
        int centiseconds = Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds * 100f));
        int minutes = centiseconds / 6000;
        int seconds = (centiseconds / 100) % 60;
        timerValue.text = $"{minutes:00}:{seconds:00}.{centiseconds % 100:00}";
    }

    public void ShowResults(float finalTimeSeconds, string medal, float goldTimeSeconds, float silverTimeSeconds)
    {
        ClearRecoveryMessage();
        if (checkpointToast != null) checkpointToast.SetActive(false);
        hudRoot.SetActive(false);
        resultsRoot.SetActive(true);
        medalValue.text = $"{medal.ToUpperInvariant()} MEDAL";
        medalImage.sprite = medal == "Gold" ? goldMedal : medal == "Silver" ? silverMedal : bronzeMedal;
        finalTimeValue.text = $"{finalTimeSeconds:F1} SECONDS";
        thresholdValue.text = $"GOLD  {goldTimeSeconds:F0}s OR LESS     SILVER  {silverTimeSeconds:F0}s OR LESS";
        resultsShownAt = Time.unscaledTime;
        resultsGroup.alpha = 0f;
        resultCard.localScale = Vector3.one * 0.82f;
    }

    public void ShowRecovery(float penaltySeconds)
    {
        if (controlsText == null) return;
        controlsText.text = $"BACK TO CHECKPOINT   +{penaltySeconds:F0}s\nR RETURN TO CHECKPOINT";
        recoveryMessageUntil = Time.unscaledTime + 2.5f;
    }

    public void ClearRecoveryMessage()
    {
        recoveryMessageUntil = 0f;
        if (controlsText != null) controlsText.text = defaultControlsText;
    }

    private void OnRetryClicked()
    {
        restartAction?.Invoke();
    }

    public void Pause()
    {
        if (paused || resultsRoot.activeSelf) return;
        paused = true;
        Time.timeScale = 0f;
        if (pauseRoot != null) pauseRoot.SetActive(true);
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
        if (pauseRoot != null) pauseRoot.SetActive(false);
    }

    private void RestartFromPause()
    {
        Resume();
        restartAction?.Invoke();
    }

    private void ReturnToMenu()
    {
        Resume();
        SceneManager.LoadScene("MainMenu");
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        GameObject eventSystem = new GameObject("Fly UI Event System", typeof(EventSystem));
        InputSystemUIInputModule inputModule = eventSystem.AddComponent<InputSystemUIInputModule>();
        inputModule.AssignDefaultActions();
    }
}
