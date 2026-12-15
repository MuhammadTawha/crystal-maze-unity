using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Everything the player SEES on the screen during a level:
// crystals, hearts, timer, score, messages, power-up timers, the boss bar,
// the level intro card and the "level complete" stats card.
// GameManager decides WHAT happens; the HUD only shows it.
public class HUD : MonoBehaviour
{
    [Header("Top bar")]
    public TMP_Text crystalText;
    public TMP_Text timerText;
    public TMP_Text levelText;
    public TMP_Text scoreText;
    public Image[] hearts;              // one heart image per possible health point
    public GameObject scorePopup;       // "+100" that floats up (its Animator plays when it is switched on)
    public TMP_Text scorePopupText;
    public GameObject messagePanel;
    public TMP_Text messageText;

    [Header("Power-up timers")]
    public GameObject pulsePanel;
    public Image pulseFill;             // a ring that empties as time runs out
    public TMP_Text pulseText;
    public GameObject freezePanel;
    public Image freezeFill;
    public TMP_Text freezeText;

    [Header("Screen colour effects")]
    public Image damageFlash;           // red flash when hurt
    public Image pulseOverlay;          // gold glow while powered up
    public Image freezeOverlay;         // icy blue while time is frozen

    [Header("Boss (level 4)")]
    public GameObject bossPanel;
    public Image[] bossSegments;

    [Header("Level intro card")]
    public GameObject introPanel;
    public TMP_Text introLevelText;
    public TMP_Text introTitleText;
    public TMP_Text introDescText;
    public GameObject goText;

    [Header("Level complete")]
    public GameObject completeBanner;
    public GameObject statsPanel;
    public TMP_Text statsTitleText;
    public GameObject[] statRows;       // each row is switched on one after another
    public TMP_Text[] statValues;       // time, crystals, robots, hearts lost, time bonus, health bonus, flawless, level score
    public TMP_Text totalScoreText;
    public Image[] stars;
    public GameObject statsButtons;
    public Button continueButton;
    public TMP_Text continueLabel;

    [Header("Sounds")]
    public AudioSource uiAudio;
    public AudioClip tickSound;
    public AudioClip starSound;
    public AudioClip whooshSound;

    private int lastTickSecond = -1;
    private int shownScore = 0;
    private int levelStars = 0;
    private int totalScore = 0;
    private int levelScore = 0;

    void Start()
    {
        messagePanel.SetActive(false);
        scorePopup.SetActive(false);
        pulsePanel.SetActive(false);
        freezePanel.SetActive(false);
        bossPanel.SetActive(false);
        goText.SetActive(false);
        completeBanner.SetActive(false);
        statsPanel.SetActive(false);
    }

    void Update()
    {
        // Fade the coloured screen effects. unscaledDeltaTime keeps working during slow motion.
        float dt = Time.unscaledDeltaTime;
        damageFlash.color = FadeAlpha(damageFlash.color, 0f, dt * 2f);
        pulseOverlay.color = FadeAlpha(pulseOverlay.color, pulsePanel.activeSelf ? 0.14f : 0f, dt * 3f);
        freezeOverlay.color = FadeAlpha(freezeOverlay.color, freezePanel.activeSelf ? 0.22f : 0f, dt * 3f);

        // The score text "punches" bigger when points are added, then shrinks back.
        scoreText.transform.localScale = Vector3.Lerp(scoreText.transform.localScale, Vector3.one, dt * 8f);
    }

    Color FadeAlpha(Color c, float target, float speed)
    {
        c.a = Mathf.MoveTowards(c.a, target, speed);
        return c;
    }

    // ------------------------------------------------------------ Top bar
    public void UpdateStats(int crystals, int totalCrystals, int health, float timeLeft, int score, int level, int totalLevels)
    {
        crystalText.text = crystals + " / " + totalCrystals;
        levelText.text = "LEVEL " + level + " / " + totalLevels;

        if (score != shownScore)
        {
            shownScore = score;
            scoreText.text = score.ToString("N0");
        }

        // Turn seconds into minutes:seconds, e.g. 75 -> "1:15"
        int minutes = (int)(timeLeft / 60);
        int seconds = (int)(timeLeft % 60);
        timerText.text = minutes + ":" + seconds.ToString("00");
        timerText.color = timeLeft < 20f ? new Color(1f, 0.3f, 0.3f) : Color.white; // warning when time is low

        // Tick every second in the last 10 seconds.
        if (timeLeft < 10f && seconds != lastTickSecond && timeLeft > 0f)
        {
            lastTickSecond = seconds;
            uiAudio.PlayOneShot(tickSound);
        }

        // Show one heart image for each health point.
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].enabled = i < health;
        }
    }

    public void ShowScorePopup(int points)
    {
        scorePopupText.text = "+" + points;
        // Switching it off and on again restarts its float-up animation.
        scorePopup.SetActive(false);
        scorePopup.SetActive(true);
        scoreText.transform.localScale = Vector3.one * 1.3f;
    }

    public void ShowMessage(string message)
    {
        messageText.text = message;
        messagePanel.SetActive(false);
        messagePanel.SetActive(true);
        CancelInvoke("HideMessage");   // restart the 3-second timer if a message is already showing
        Invoke("HideMessage", 3f);
    }

    void HideMessage()
    {
        messagePanel.SetActive(false);
    }

    public void FlashDamage()
    {
        damageFlash.color = FadeAlpha(damageFlash.color, 0.45f, 1f);
    }

    // ------------------------------------------------------------ Power-ups
    public void ShowPulseTimer(float timeLeft, float duration)
    {
        pulsePanel.SetActive(true);
        pulseFill.fillAmount = timeLeft / duration;
        pulseText.text = timeLeft.ToString("0.0");
    }

    public void HidePulseTimer()
    {
        pulsePanel.SetActive(false);
    }

    public void ShowFreezeTimer(float timeLeft, float duration)
    {
        freezePanel.SetActive(true);
        freezeFill.fillAmount = timeLeft / duration;
        freezeText.text = timeLeft.ToString("0.0");
    }

    public void HideFreezeTimer()
    {
        freezePanel.SetActive(false);
    }

    // ------------------------------------------------------------ Boss bar
    public void ShowBossBar(bool show)
    {
        bossPanel.SetActive(show);
    }

    public void SetBossHealth(int hitsLeft, int maxHits)
    {
        for (int i = 0; i < bossSegments.Length; i++)
        {
            bossSegments[i].color = i < hitsLeft ? new Color(1f, 0.15f, 0.3f) : new Color(1f, 1f, 1f, 0.12f);
        }
    }

    // ------------------------------------------------------------ Level intro
    public void ShowIntro(int level, string title, string description)
    {
        introLevelText.text = "LEVEL " + level;
        introTitleText.text = title;
        introDescText.text = description;
        introPanel.SetActive(true);
        uiAudio.PlayOneShot(whooshSound);
    }

    public void HideIntro()
    {
        introPanel.SetActive(false);
        goText.SetActive(true);
        Invoke("HideGo", 1f);
    }

    void HideGo()
    {
        goText.SetActive(false);
    }

    // ------------------------------------------------------------ Level complete
    public void ShowLevelComplete()
    {
        messagePanel.SetActive(false);
        completeBanner.SetActive(true);
    }

    // GameManager gives us all the numbers first...
    public void PrepareStats(int level, string title, float timeUsed, int crystals, int totalCrystals, int robots, int heartsLost,
                             int timeBonus, int healthBonus, int flawlessBonus, int score, int total, int starCount, bool lastLevel)
    {
        statsTitleText.text = "LEVEL " + level + " COMPLETE  -  " + title;
        statValues[0].text = (int)(timeUsed / 60) + ":" + ((int)(timeUsed % 60)).ToString("00");
        statValues[1].text = crystals + " / " + totalCrystals;
        statValues[2].text = robots.ToString();
        statValues[3].text = heartsLost.ToString();
        statValues[4].text = "+" + timeBonus;
        statValues[5].text = "+" + healthBonus;
        statValues[6].text = flawlessBonus > 0 ? "+" + flawlessBonus : "-";
        statValues[7].text = "0";
        totalScoreText.text = "TOTAL  " + (total - score).ToString("N0");
        levelScore = score;
        totalScore = total;
        levelStars = starCount;
        continueLabel.text = lastLevel ? "FINAL RESULTS" : "NEXT LEVEL";
    }

    // ...then shows the card.
    public void ShowStats()
    {
        completeBanner.SetActive(false);
        statsPanel.SetActive(true);
        StartCoroutine(RevealStats());
    }

    // A coroutine is a function that can pause ("yield") and carry on later.
    // Here it reveals the card one row at a time, counts the score up and pops the stars.
    IEnumerator RevealStats()
    {
        foreach (GameObject row in statRows) row.SetActive(false);
        foreach (Image star in stars) star.color = new Color(1f, 1f, 1f, 0.15f);
        statsButtons.SetActive(false);
        yield return new WaitForSecondsRealtime(0.4f);

        // Rows one by one
        foreach (GameObject row in statRows)
        {
            row.SetActive(true);
            uiAudio.PlayOneShot(tickSound);
            yield return new WaitForSecondsRealtime(0.12f);
        }

        // Count the level score and the total up from zero
        float t = 0f;
        int startTotal = totalScore - levelScore;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.9f;
            statValues[7].text = Mathf.RoundToInt(levelScore * Mathf.Min(t, 1f)).ToString("N0");
            totalScoreText.text = "TOTAL  " + Mathf.RoundToInt(startTotal + levelScore * Mathf.Min(t, 1f)).ToString("N0");
            yield return null;
        }

        // Stars
        for (int i = 0; i < levelStars; i++)
        {
            yield return new WaitForSecondsRealtime(0.25f);
            stars[i].color = new Color(1f, 0.82f, 0.2f);
            stars[i].transform.localScale = Vector3.one * 1.5f;
            uiAudio.PlayOneShot(starSound);
            // shrink back to normal size
            for (float s = 0f; s < 1f; s += Time.unscaledDeltaTime * 5f)
            {
                stars[i].transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, s);
                yield return null;
            }
            stars[i].transform.localScale = Vector3.one;
        }

        yield return new WaitForSecondsRealtime(0.2f);
        statsButtons.SetActive(true);
        // Select the button so Enter / Space (or a gamepad) presses it.
        EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
    }
}
