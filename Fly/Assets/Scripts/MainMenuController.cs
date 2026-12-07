using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject titleScreen;
    [SerializeField] private GameObject mapScreen;
    [SerializeField] private GameObject birdScreen;
    [SerializeField] private GameObject preflightScreen;
    [SerializeField] private GameObject settingsScreen;
    [SerializeField] private GameObject creditsScreen;
    [SerializeField] private AudioSource clickSource;
    [SerializeField] private AudioClip clickClip;

    private bool exiting;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetScreen(titleScreen);
    }

    public void ShowTitle() => Show(titleScreen);
    public void ShowMaps() => Show(mapScreen);
    public void ShowBirds() => Show(birdScreen);
    public void ShowPreflight() => Show(preflightScreen);
    public void ShowSettings() => Show(settingsScreen);
    public void ShowCredits() => Show(creditsScreen);

    public void StartForest()
    {
        if (exiting) return;
        exiting = true;
        PlayClick();
        StartCoroutine(FinishClickThen(() => SceneManager.LoadScene("Forest")));
    }

    public void Quit()
    {
        if (exiting) return;
        exiting = true;
        PlayClick();
        StartCoroutine(FinishClickThen(Application.Quit));
    }

    private void Show(GameObject screen)
    {
        PlayClick();
        SetScreen(screen);
    }

    private void SetScreen(GameObject screen)
    {
        titleScreen.SetActive(screen == titleScreen);
        mapScreen.SetActive(screen == mapScreen);
        birdScreen.SetActive(screen == birdScreen);
        preflightScreen.SetActive(screen == preflightScreen);
        settingsScreen.SetActive(screen == settingsScreen);
        if (creditsScreen != null) creditsScreen.SetActive(screen == creditsScreen);
    }

    private void PlayClick()
    {
        if (clickSource != null && clickClip != null)
            clickSource.PlayOneShot(clickClip);
    }

    private IEnumerator FinishClickThen(System.Action action)
    {
        if (clickSource != null && clickClip != null)
            yield return new WaitForSecondsRealtime(clickClip.length);
        action();
    }
}
