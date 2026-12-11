using UnityEngine;
using UnityEngine.SceneManagement;

// Functions for the UI buttons. Each button's OnClick() calls one of these.
// The scene names must match the scenes in File > Build Profiles.
public class SceneLoader : MonoBehaviour
{
    public void PlayGame()
    {
        Time.timeScale = 1f; // un-pause in case we came from the pause menu
        SceneManager.LoadScene("Gameplay");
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
