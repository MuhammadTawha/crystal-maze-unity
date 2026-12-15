using UnityEngine;
using UnityEngine.InputSystem;

// The "brain" of each level scene (Level1 to Level4).
// It asks the MazeGenerator to build the level, then tracks crystals, health, score,
// the timer and the power-ups, and decides when the level is WON or LOST.
//
// A level goes through these states:
//   Intro         - the title card is shown and the camera flies down to the player
//   Playing       - the normal game
//   LevelComplete - the player reached the exit: celebration, then the stats card
//   GameOver      - out of health or out of time
public class GameManager : MonoBehaviour
{
    public enum GameState { Intro, Playing, LevelComplete, GameOver }

    // static = shared by the class, so any script can write GameManager.instance.LoseHealth()
    public static GameManager instance;

    [Header("Level")]
    public int levelNumber = 1;
    public int totalLevels = 4;
    public string levelTitle = "SURVIVAL";
    [TextArea] public string levelDescription = "Collect the crystals to open the exit.";
    public string nextLevel = "Level2"; // scene to load after this level. Leave EMPTY on the last level.

    [Header("Game Rules")]
    public int startHealth = 3;
    public int maxHealth = 5;
    public float timeLimit = 150f;     // seconds
    public float introTime = 3.5f;     // how long the title card stays

    [Header("Score")]
    public int crystalPoints = 100;
    public int robotPoints = 250;
    public int heartPoints = 50;
    public int wardenHitPoints = 300;
    public int wardenDefeatPoints = 1500;

    [Header("References")]
    public MazeGenerator maze;
    public ExitGate exitGate;
    public HUD hud;
    public CameraFollow cameraFollow;
    public PlayerController player;
    public SceneLoader sceneLoader;
    public AudioSource music;

    [Header("Sounds")]
    public AudioClip levelCompleteSound;
    public AudioClip freezeSound;
    public AudioClip loseSound;
    public GameObject celebrationEffect;

    private GameState state = GameState.Intro;
    private int crystals = 0;
    private int totalCrystals;
    private int health;
    private float timeLeft;
    private int score = 0;              // points scored in THIS level
    private int runScore = 0;           // points from the levels before this one
    private int robotsDestroyed = 0;
    private int damageTaken = 0;
    private int killStreak = 0;         // robots destroyed during one Pulse Core
    private float freezeTimer = 0f;
    private float freezeDuration = 1f;
    private float hitStopTimer = 0f;    // a tiny slow-motion moment when a robot explodes
    private bool wardenDefeated = false;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        health = startHealth;
        timeLeft = timeLimit;

        // Remember which level we are on, so "Try Again" on the Game Over screen can reload it.
        PlayerPrefs.SetString("LastLevelScene", gameObject.scene.name);

        // Level 1 (or a level picked in Level Select) starts a new run: reset the run totals.
        if (levelNumber == 1 || PlayerPrefs.GetInt("NewRun", 0) == 1)
        {
            ResetRun();
        }
        runScore = PlayerPrefs.GetInt("RunScore", 0);

        // Build this level's random maze.
        maze.BuildMaze();
        totalCrystals = maze.crystalCount;

        // Show the title card while the camera looks at the whole maze.
        hud.ShowIntro(levelNumber, levelTitle, levelDescription);
        cameraFollow.showOverview = true;
        UpdateHUD();
        Invoke("StartPlaying", introTime);
    }

    void ResetRun()
    {
        PlayerPrefs.SetInt("NewRun", 0);
        PlayerPrefs.SetInt("RunScore", 0);
        PlayerPrefs.SetFloat("TotalTime", 0f);
        PlayerPrefs.SetInt("RunRobots", 0);
        PlayerPrefs.SetInt("RunCrystals", 0);
        PlayerPrefs.SetInt("RunDamage", 0);
        PlayerPrefs.SetInt("RunWarden", 0);
        PlayerPrefs.SetInt("RunFirstLevel", levelNumber);
        for (int i = 1; i <= totalLevels; i++)
        {
            PlayerPrefs.DeleteKey("L" + i + "_Score");
        }
    }

    void StartPlaying()
    {
        if (state != GameState.Intro) return;

        CancelInvoke("StartPlaying");
        state = GameState.Playing;
        hud.HideIntro();
        cameraFollow.showOverview = false;
        hud.ShowMessage("Find " + totalCrystals + " crystals to open the exit!");
    }

    void Update()
    {
        // Hit-stop: the game runs in slow motion for a split second, then back to normal.
        if (hitStopTimer > 0f)
        {
            hitStopTimer -= Time.unscaledDeltaTime;
            if (hitStopTimer <= 0f && Time.timeScale > 0f) Time.timeScale = 1f;
        }

        // Any key skips the intro.
        if (state == GameState.Intro && Time.timeSinceLevelLoad > 0.8f && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            StartPlaying();
        }

        if (state != GameState.Playing) return;

        // Count down the timer.
        timeLeft -= Time.deltaTime;

        // The Chrono Core freeze counts down too.
        if (freezeTimer > 0f)
        {
            freezeTimer -= Time.deltaTime;
            hud.ShowFreezeTimer(freezeTimer, freezeDuration);
            if (freezeTimer <= 0f)
            {
                hud.HideFreezeTimer();
                music.pitch = 1f;
                hud.ShowMessage("The robots are moving again!");
            }
        }

        // FAILURE CONDITION 1: time is up.
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateHUD();
            LoseLevel("Time's up!");
            return;
        }

        UpdateHUD();
    }

    // ------------------------------------------------------------ Questions other scripts ask
    public bool IsPlaying()
    {
        return state == GameState.Playing;
    }

    public bool IsFrozen()
    {
        return freezeTimer > 0f;
    }

    public int CrystalsCollected()
    {
        return crystals;
    }

    // ------------------------------------------------------------ Events from other scripts
    public void AddScore(int points)
    {
        score += points;
        hud.ShowScorePopup(points);
        UpdateHUD();
    }

    // Called by Crystal.cs
    public void CollectCrystal()
    {
        crystals++;
        AddScore(crystalPoints);

        if (crystals >= totalCrystals)
        {
            exitGate.OpenGate();
            player.exitTarget = exitGate.transform;  // the arrow now points at the exit
            hud.ShowMessage("The exit gate is OPEN! Follow the arrow!");
        }
        else if (crystals == 1 && maze.warden != null)
        {
            // Level 4: the first crystal wakes the boss.
            maze.warden.WakeUp();
            hud.ShowBossBar(true);
            hud.ShowMessage("THE WARDEN HAS WOKEN UP! RUN!");
            cameraFollow.Shake(0.5f, 0.6f);
        }
        else
        {
            hud.ShowMessage("Crystal found! " + (totalCrystals - crystals) + " left");
        }
    }

    // Called by PlayerController.cs when the player is hurt.
    public void LoseHealth()
    {
        health--;
        damageTaken++;
        hud.FlashDamage();
        cameraFollow.Shake(0.25f, 0.35f);
        UpdateHUD();

        // FAILURE CONDITION 2: no health left.
        if (health <= 0)
        {
            LoseLevel("You were caught!");
        }
    }

    // Called by HeartPickup.cs. Returns false if health is already full.
    public bool AddHealth()
    {
        if (health >= maxHealth) return false;

        health++;
        AddScore(heartPoints);
        return true;
    }

    // Called by PlayerController when a Pulse Core is picked up.
    public void PulseStarted()
    {
        killStreak = 0;
        hud.ShowMessage("PULSE CORE! Smash the robots!");
    }

    // Called by GuardRobot when it is destroyed. Each robot in a row is worth more.
    public void RobotDestroyed(Vector3 position)
    {
        robotsDestroyed++;
        killStreak++;
        AddScore(robotPoints * killStreak);
        if (killStreak > 1) hud.ShowMessage("COMBO x" + killStreak + "!");

        cameraFollow.Shake(0.3f, 0.5f);
        HitStop(0.08f);
    }

    // Called by PowerUp.cs (Chrono Core).
    public void ActivateFreeze(float duration)
    {
        freezeTimer = duration;
        freezeDuration = duration;
        music.pitch = 0.6f;                 // the music slows down too
        AudioSource.PlayClipAtPoint(freezeSound, Camera.main.transform.position);
        hud.ShowMessage("TIME FREEZE! The robots can't move!");
    }

    // Called by WardenBoss when a powered-up player hits it.
    public void WardenHit(int hitsLeft, int maxHits)
    {
        hud.SetBossHealth(hitsLeft, maxHits);
        cameraFollow.Shake(0.4f, 0.7f);
        HitStop(0.12f);

        if (hitsLeft > 0)
        {
            AddScore(wardenHitPoints);
            hud.ShowMessage("DIRECT HIT! " + hitsLeft + " more!");
        }
        else
        {
            wardenDefeated = true;
            AddScore(wardenDefeatPoints);
            hud.ShowMessage("THE WARDEN IS DESTROYED!");
            hud.ShowBossBar(false);
        }
    }

    void HitStop(float seconds)
    {
        Time.timeScale = 0.05f;
        hitStopTimer = seconds;
    }

    // ------------------------------------------------------------ Winning
    // Called by ExitGate.cs. WIN CONDITION: reach the open gate.
    public void WinLevel()
    {
        if (state != GameState.Playing) return;
        state = GameState.LevelComplete;
        Time.timeScale = 1f;

        // Bonuses
        int timeBonus = Mathf.RoundToInt(timeLeft) * 5;
        int healthBonus = health * 100;
        int flawlessBonus = damageTaken == 0 ? 500 : 0;
        score += timeBonus + healthBonus + flawlessBonus;

        // Stars: 1 for finishing, 1 for being fast, 1 for losing at most one heart.
        int stars = 1;
        if (timeLeft >= timeLimit * 0.35f) stars++;
        if (damageTaken <= 1) stars++;

        float timeUsed = timeLimit - timeLeft;
        SaveLevelResults(stars, timeUsed);

        // Celebration: sound, fireworks, the camera pulls back.
        music.Stop();
        AudioSource.PlayClipAtPoint(levelCompleteSound, Camera.main.transform.position);
        Instantiate(celebrationEffect, player.transform.position + Vector3.up, Quaternion.identity);
        Instantiate(celebrationEffect, exitGate.transform.position + Vector3.up * 2f, Quaternion.identity);
        cameraFollow.pullBack = true;
        hud.HidePulseTimer();
        hud.HideFreezeTimer();
        hud.ShowLevelComplete();

        // The stats card, after 2 seconds.
        hud.PrepareStats(levelNumber, levelTitle, timeUsed, crystals, totalCrystals, robotsDestroyed, damageTaken,
                         timeBonus, healthBonus, flawlessBonus, score, runScore + score, stars, nextLevel == "");
        Invoke("ShowStats", 2.2f);
    }

    void ShowStats()
    {
        hud.ShowStats();
    }

    void SaveLevelResults(int stars, float timeUsed)
    {
        PlayerPrefs.SetInt("RunScore", runScore + score);
        PlayerPrefs.SetFloat("TotalTime", PlayerPrefs.GetFloat("TotalTime", 0f) + timeUsed);
        PlayerPrefs.SetInt("RunRobots", PlayerPrefs.GetInt("RunRobots", 0) + robotsDestroyed);
        PlayerPrefs.SetInt("RunCrystals", PlayerPrefs.GetInt("RunCrystals", 0) + crystals);
        PlayerPrefs.SetInt("RunDamage", PlayerPrefs.GetInt("RunDamage", 0) + damageTaken);
        if (wardenDefeated) PlayerPrefs.SetInt("RunWarden", 1);

        // This level's results, for the Victory screen
        PlayerPrefs.SetInt("L" + levelNumber + "_Score", score);
        PlayerPrefs.SetFloat("L" + levelNumber + "_Time", timeUsed);
        PlayerPrefs.SetInt("L" + levelNumber + "_Stars", stars);

        // Best stars ever, and unlock the next level (for Level Select)
        if (stars > PlayerPrefs.GetInt("BestStars" + levelNumber, 0)) PlayerPrefs.SetInt("BestStars" + levelNumber, stars);
        if (levelNumber + 1 > PlayerPrefs.GetInt("UnlockedLevel", 1)) PlayerPrefs.SetInt("UnlockedLevel", levelNumber + 1);

        // Finished the whole game? Check for a new high score and best time.
        if (nextLevel == "")
        {
            int total = runScore + score;
            PlayerPrefs.SetInt("NewHighScore", total > PlayerPrefs.GetInt("HighScore", 0) ? 1 : 0);
            if (total > PlayerPrefs.GetInt("HighScore", 0)) PlayerPrefs.SetInt("HighScore", total);

            // Best time only counts for a full run from level 1.
            float totalTime = PlayerPrefs.GetFloat("TotalTime", 0f);
            float best = PlayerPrefs.GetFloat("BestTime", 0f);
            if (PlayerPrefs.GetInt("RunFirstLevel", 1) == 1 && (best == 0f || totalTime < best))
            {
                PlayerPrefs.SetFloat("BestTime", totalTime);
            }
        }
        PlayerPrefs.Save();
    }

    // Called by the CONTINUE button on the stats card.
    public void ContinueToNextLevel()
    {
        if (nextLevel == "")
            sceneLoader.LoadScene("Victory");
        else
            sceneLoader.LoadScene(nextLevel);
    }

    // ------------------------------------------------------------ Losing
    void LoseLevel(string reason)
    {
        if (state != GameState.Playing) return;
        state = GameState.GameOver;
        Time.timeScale = 1f;

        hud.ShowMessage(reason);
        music.Stop();
        AudioSource.PlayClipAtPoint(loseSound, Camera.main.transform.position);

        // Save the results so the GameOver scene can show them.
        PlayerPrefs.SetString("LoseReason", reason);
        PlayerPrefs.SetInt("LevelReached", levelNumber);
        PlayerPrefs.SetInt("TotalLevels", totalLevels);
        PlayerPrefs.SetInt("LastCrystals", crystals);
        PlayerPrefs.SetInt("TotalCrystals", totalCrystals);
        PlayerPrefs.SetInt("LostScore", runScore + score);
        PlayerPrefs.Save();

        // Wait so the player can see what happened, then change scene.
        Invoke("LoadGameOver", 2f);
    }

    void LoadGameOver()
    {
        sceneLoader.LoadScene("GameOver");
    }

    // ------------------------------------------------------------ HUD
    void UpdateHUD()
    {
        hud.UpdateStats(crystals, totalCrystals, health, timeLeft, runScore + score, levelNumber, totalLevels);
    }
}
