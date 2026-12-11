using UnityEngine;
using UnityEngine.InputSystem;

// Pauses and resumes the game when the player presses Escape (or P).
public class PauseMenu : MonoBehaviour
{
    public InputActionReference pauseAction; // Escape / P
    public GameObject pausePanel;            // the UI panel shown while paused

    private bool isPaused = false;

    void OnEnable()
    {
        pauseAction.action.Enable();
    }

    void Start()
    {
        pausePanel.SetActive(false);
    }

    void Update()
    {
        // Don't allow pausing once the level has ended (win or lose).
        if (GameManager.instance != null && GameManager.instance.gameEnded) return;
        // WasPressedThisFrame() is true only on the frame the key goes down.
        if (pauseAction.action.WasPressedThisFrame())
        {
            if (isPaused)
                Resume();
            else
                Pause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f; // freezes movement, physics and timers
    }

    // Also called by the "Resume" button.
    public void Resume()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f; // normal speed again
    }
}
