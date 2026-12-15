using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// The main menu: shows the high score, the Level Select cards (locked or unlocked,
// with the best stars for each level), and slowly turns the camera around the scene.
public class MenuScreen : MonoBehaviour
{
    public TMP_Text highScoreText;
    public Button[] levelButtons;      // one per level
    public Image[] levelStars;         // 3 star images per level (level 1 = 0,1,2; level 2 = 3,4,5; ...)
    public GameObject[] levelLocks;    // the lock icon on each locked level
    public GameObject playButton;      // selected first, for keyboard / gamepad
    public Transform cameraPivot;      // the camera is a child of this, so turning it orbits the camera
    public float orbitSpeed = 4f;      // degrees per second

    void Start()
    {
        int high = PlayerPrefs.GetInt("HighScore", 0);
        float best = PlayerPrefs.GetFloat("BestTime", 0f);
        highScoreText.text = "HIGH SCORE  " + high.ToString("N0")
                           + (best > 0f ? "     BEST TIME  " + (int)(best / 60) + ":" + ((int)(best % 60)).ToString("00") : "");
        RefreshLevels();
        EventSystem.current.SetSelectedGameObject(playButton);
    }

    void Update()
    {
        cameraPivot.Rotate(0f, orbitSpeed * Time.deltaTime, 0f);

        // Demo shortcut for showing the game: F2 unlocks every level.
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
        {
            PlayerPrefs.SetInt("UnlockedLevel", levelButtons.Length);
            RefreshLevels();
        }
    }

    void RefreshLevels()
    {
        int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 1);
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool open = i + 1 <= unlocked;
            levelButtons[i].interactable = open;
            levelLocks[i].SetActive(!open);
            // Gold = earned, faint = not earned yet
            int stars = PlayerPrefs.GetInt("BestStars" + (i + 1), 0);
            for (int k = 0; k < 3; k++)
            {
                levelStars[i * 3 + k].color = k < stars ? new Color(1f, 0.82f, 0.2f) : new Color(1f, 1f, 1f, 0.15f);
            }
        }
    }
}
