using UnityEngine;
using UnityEngine.SceneManagement;

// Functions for the UI buttons. Each button's OnClick() calls one of these.
// The scene names must match the scenes in File > Build Profiles.
public class SceneLoader : MonoBehaviour
{
    public void PlayGame()
    {
        Time.timeScale = 1f; // un-pause in case we came from the pause menu
        SceneManager.LoadScene("Level1"); // a new game always starts at level 1
    }

    // Used by "Try Again" on the Game Over screen: reloads the level the player lost on.
    public void RetryLevel()
    {
        Time.timeScale = 1f;
        string level = PlayerPrefs.GetString("LastLevelScene", "Level1");
        SceneManager.LoadScene(level);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game"); // Application.Quit does nothing inside the Editor
        Application.Quit();
    }
}
