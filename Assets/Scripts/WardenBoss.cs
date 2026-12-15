using UnityEngine;
using UnityEngine.AI;

// THE WARDEN: the boss of level 4.
// It sleeps until the player takes the first crystal. Then it ALWAYS knows where
// the player is and hunts them through the maze with the NavMesh.
// Every crystal the player collects makes it faster.
// It can only be hurt by a powered-up player (Pulse Core). After 3 hits it is destroyed.
// A Chrono Core freezes it like the other robots.
public class WardenBoss : MonoBehaviour
{
    [Header("Speed")]
    public float baseSpeed = 3.4f;
    public float speedPerCrystal = 0.3f;   // gets faster with every crystal collected

    [Header("Health")]
    public int maxHits = 3;
    public float stunAfterHit = 3f;        // stands still after being hit by the player
    public float stunAfterAttack = 1.5f;   // stands still after hurting the player

    [Header("Effects")]
    public Light eyeLight;
    public Renderer bodyRenderer;
    public GameObject warpEffect;
    public GameObject hitEffect;
    public GameObject deathEffect;
    public AudioClip roarSound;
    public AudioClip hitSound;
    public AudioClip deathSound;

    private NavMeshAgent agent;
    private Transform player;
    private PlayerController playerController;
    private Color normalBodyColor;
    private int hitsLeft;
    private float stunTimer = 0f;
    private float roarTimer = 8f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        hitsLeft = maxHits;
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerController = player.GetComponent<PlayerController>();
        normalBodyColor = bodyRenderer.material.color;
    }

    // Called by GameManager when the first crystal is collected.
    public void WakeUp()
    {
        gameObject.SetActive(true);
        Instantiate(warpEffect, transform.position + Vector3.up, Quaternion.identity);
        AudioSource.PlayClipAtPoint(roarSound, Camera.main.transform.position);
        stunTimer = 1.5f; // a short moment before it starts moving
    }

    void Update()
    {
        if (!GameManager.instance.IsPlaying() || GameManager.instance.IsFrozen())
        {
            agent.isStopped = true;
            bodyRenderer.material.color = GameManager.instance.IsFrozen() ? new Color(0.55f, 0.9f, 1f) : normalBodyColor;
            return;
        }

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            agent.isStopped = true;
            // Flash white while stunned
            bodyRenderer.material.color = (int)(stunTimer * 8) % 2 == 0 ? Color.white : normalBodyColor;
            return;
        }

        bodyRenderer.material.color = normalBodyColor;
        agent.isStopped = false;
        agent.speed = baseSpeed + speedPerCrystal * GameManager.instance.CrystalsCollected();

        // Hunt: it always knows where the player is.
        agent.SetDestination(player.position);

        // A powered-up player makes the Warden's eye flicker (it is in danger).
        eyeLight.color = playerController.IsPowered() ? Color.white : new Color(1f, 0.1f, 0.3f);

        // Roar now and then when it is close, so the player hears it coming.
        roarTimer -= Time.deltaTime;
        if (roarTimer <= 0f && Vector3.Distance(transform.position, player.position) < 16f)
        {
            roarTimer = 10f;
            AudioSource.PlayClipAtPoint(roarSound, Camera.main.transform.position, 0.6f);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player") && !playerController.IsPowered())
        {
            stunTimer = stunAfterAttack;
        }
    }

    // Called by PlayerController when a powered-up player touches the Warden.
    public void TakeHit()
    {
        if (stunTimer > 0f) return; // can't be hit again while still stunned

        hitsLeft--;
        GameManager.instance.WardenHit(hitsLeft, maxHits);

        if (hitsLeft <= 0)
        {
            Instantiate(deathEffect, transform.position + Vector3.up, Quaternion.identity);
            AudioSource.PlayClipAtPoint(deathSound, Camera.main.transform.position);
            gameObject.SetActive(false);
            return;
        }

        Instantiate(hitEffect, transform.position + Vector3.up, Quaternion.identity);
        AudioSource.PlayClipAtPoint(hitSound, Camera.main.transform.position);

        // Teleport away to a random room, so the player gets a moment to breathe.
        Vector3 escape = GameManager.instance.maze.RandomRoomPosition();
        agent.Warp(escape);
        Instantiate(warpEffect, escape + Vector3.up, Quaternion.identity);
        stunTimer = stunAfterHit;
    }

    public bool IsStunned()
    {
        return stunTimer > 0f;
    }
}
