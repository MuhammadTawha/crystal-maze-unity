using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// The "brain" of the Gameplay scene.
// Tracks crystals, health and the countdown timer, updates the UI,
// opens the exit gate, and decides when the player WINS or LOSES.
public class GameManager : MonoBehaviour
{
    // static = shared by the class, so any script can write GameManager.instance.LoseHealth()
    public static GameManager instance;

    [Header("Game Rules")]
    public int totalCrystals = 3;
    public int startHealth = 3;
    public int maxHealth = 5;
    public float timeLimit = 150f; // seconds

    [Header("References")]
    public ExitGate exitGate;

    [Header("UI (drag from the Canvas)")]
    public TMP_Text crystalText;
    public TMP_Text timerText;
    public Image[] hearts;          // one heart image per possible health point
    public GameObject messagePanel;
    public TMP_Text messageText;

    // Other scripts can read this, but it is hidden in the Inspector.
    [HideInInspector] public bool gameEnded = false;

    private int crystals = 0;
    private int health;
    private float timeLeft;
    private string nextScene;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        health = startHealth;
        timeLeft = timeLimit;
        Time.timeScale = 1f;
        UpdateUI();
        ShowMessage("Find " + totalCrystals + " crystals to open the exit!");
    }

    void Update()
    {
        if (gameEnded) return;

        // Count down the timer.
        timeLeft -= Time.deltaTime;

        // FAILURE CONDITION 1: time is up.
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateUI();
            ShowMessage("Time's up!");
            EndGame("GameOver");
            return;
        }

        UpdateUI();
    }

    // Called by Crystal.cs
    public void CollectCrystal()
    {
        crystals++;
        UpdateUI();

        if (crystals >= totalCrystals)
        {
            exitGate.OpenGate();
            ShowMessage("The exit gate is OPEN! Escape!");
        }
        else
        {
            ShowMessage("Crystal found! " + (totalCrystals - crystals) + " left");
        }
    }

    // Called by PlayerController.cs when the player is hurt.
    public void LoseHealth()
    {
        health--;
        UpdateUI();

        // FAILURE CONDITION 2: no health left.
        if (health <= 0)
        {
            ShowMessage("You were caught!");
            EndGame("GameOver");
        }
    }

    // Called by HeartPickup.cs. Returns false if health is already full.
    public bool AddHealth()
    {
        if (health >= maxHealth) return false;

        health++;
        UpdateUI();
        return true;
    }

    // Called by ExitGate.cs. WIN CONDITION: reach the open gate.
    public void WinGame()
    {
        if (gameEnded) return;
        ShowMessage("You escaped!");
        EndGame("Victory");
    }

    void UpdateUI()
    {
        crystalText.text = crystals + " / " + totalCrystals;

        // Turn seconds into minutes:seconds, e.g. 75 -> "1:15"
        int minutes = (int)(timeLeft / 60);
        int seconds = (int)(timeLeft % 60);
        timerText.text = minutes + ":" + seconds.ToString("00");
        timerText.color = timeLeft < 20f ? Color.red : Color.white; // warning when time is low

        // Show one heart image for each health point.
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].enabled = i < health;
        }
    }

    void ShowMessage(string message)
    {
        messageText.text = message;
        messagePanel.SetActive(true);
        CancelInvoke("HideMessage");   // restart the 3-second timer if a message is already showing
        Invoke("HideMessage", 3f);
    }

    void HideMessage()
    {
        messagePanel.SetActive(false);
    }

    void EndGame(string sceneToLoad)
    {
        if (gameEnded) return;
        gameEnded = true;

        // Save the results so the GameOver / Victory scene can show them.
        float timeUsed = timeLimit - timeLeft;
        PlayerPrefs.SetInt("LastCrystals", crystals);
        PlayerPrefs.SetInt("TotalCrystals", totalCrystals);
        PlayerPrefs.SetFloat("LastTime", timeUsed);

        // Best (fastest) escape time is only saved when the player wins.
        if (sceneToLoad == "Victory")
        {
            float best = PlayerPrefs.GetFloat("BestTime", 0f);
            if (best == 0f || timeUsed < best)
            {
                PlayerPrefs.SetFloat("BestTime", timeUsed);
            }
        }
        PlayerPrefs.Save();

        // Wait 1.5 seconds so the player can see what happened, then change scene.
        nextScene = sceneToLoad;
        Invoke("LoadNextScene", 1.5f);
    }

    void LoadNextScene()
    {
        SceneManager.LoadScene(nextScene);
    }
}
