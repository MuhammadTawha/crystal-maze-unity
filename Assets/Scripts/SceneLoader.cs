using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Loads scenes, with a fade to black in between.
// The UI buttons call these functions from their OnClick() list.
// The scene names must match the scenes in File > Build Profiles.
public class SceneLoader : MonoBehaviour
{
    public Image fadeImage;          // a black image that covers the whole screen
    public float fadeTime = 0.5f;

    private bool isLoading = false;

    void Start()
    {
        // Every scene starts black and fades in.
        StartCoroutine(Fade(1f, 0f));
    }

    public void PlayGame()
    {
        PlayFromLevel(1); // a new game always starts at level 1
    }

    // Used by Level Select: starts a new run from any unlocked level.
    public void PlayFromLevel(int level)
    {
        PlayerPrefs.SetInt("NewRun", 1);
        LoadScene("Level" + level);
    }

    // Used by "Try Again" on the Game Over screen: reloads the level the player lost on.
    public void RetryLevel()
    {
        LoadScene(PlayerPrefs.GetString("LastLevelScene", "Level1"));
    }

    // Used by "Restart" in the pause menu.
    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game"); // Application.Quit does nothing inside the Editor
        Application.Quit();
    }

    public void LoadScene(string sceneName)
    {
        if (isLoading) return;
        isLoading = true;
        Time.timeScale = 1f; // un-pause in case we came from the pause menu
        StartCoroutine(FadeAndLoad(sceneName));
    }

    // A coroutine can wait without freezing the game: fade out first, then load.
    IEnumerator FadeAndLoad(string sceneName)
    {
        yield return Fade(0f, 1f);
        SceneManager.LoadScene(sceneName);
    }

    IEnumerator Fade(float from, float to)
    {
        fadeImage.gameObject.SetActive(true);
        fadeImage.raycastTarget = true; // block clicks while fading
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeTime)
        {
            fadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t));
            yield return null;
        }
        fadeImage.color = new Color(0f, 0f, 0f, to);
        fadeImage.raycastTarget = to > 0f;
    }
}
