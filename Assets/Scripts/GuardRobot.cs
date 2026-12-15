using UnityEngine;
using UnityEngine.AI;

// An enemy robot. Each frame it picks ONE behaviour, checked in this order:
//   Frozen  - the player used a Chrono Core: stand still (ice blue)
//   Stunned - just hit the player: pause so the player can escape
//   Flee    - the player is powered up: run away (blue, can be destroyed)
//   Chase   - it can SEE the player: run at them (red eye)
//   Search  - lost sight: go to where it last saw the player (orange eye, level 3+)
//   Patrol  - otherwise: walk to random rooms of the maze (yellow eye)
// The MazeGenerator sets the speeds and "smartness" for each level.
public class GuardRobot : MonoBehaviour
{
    [Header("Speed")]
    public float patrolSpeed = 2.5f;
    public float chaseSpeed = 4.2f;    // slower than the player (6), so escaping is possible
    public float fleeSpeed = 3.2f;     // slower than the powered-up player, so they can be caught

    [Header("Senses")]
    public float sightRange = 7f;      // how far the robot can see
    public float memoryTime = 0f;      // seconds it keeps searching after losing sight (0 = off)
    public float alertRadius = 0f;     // tells robots this close where the player is (0 = off)
    public float stunTime = 1.5f;      // pause after hitting the player

    [Header("When destroyed")]
    public float respawnTime = 10f;
    public GameObject explosionEffect;
    public GameObject warpEffect;
    public AudioClip destroyedSound;

    [Header("Effects")]
    public Light eyeLight;
    public Renderer bodyRenderer;
    public AudioClip alertSound;

    private NavMeshAgent agent;
    private Transform player;
    private PlayerController playerController;
    private AudioSource audioSource;
    private Color normalBodyColor;
    private Vector3 spawnPosition;

    private bool isChasing = false;
    private float stunTimer = 0f;
    private float searchTimer = 0f;
    private Vector3 lastSeenPosition;
    private float fleeTimer = 0f;      // how often we pick a new place to flee to
    private bool isDead = false;
    private float deadTimer = 0f;

    void Start()
    {
        // Safety check: a robot needs the maze to pick rooms to patrol.
        if (GameManager.instance == null || GameManager.instance.maze == null)
        {
            Debug.LogWarning(name + " has no maze to patrol!");
            enabled = false;
            return;
        }
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerController = player.GetComponent<PlayerController>();
        normalBodyColor = bodyRenderer.material.color;
        spawnPosition = transform.position;

        agent.speed = patrolSpeed;
        agent.SetDestination(GameManager.instance.maze.RandomRoomPosition());
    }

    void Update()
    {
        // Destroyed: wait, then come back at the starting point.
        if (isDead)
        {
            deadTimer -= Time.deltaTime;
            if (deadTimer <= 0f) Respawn();
            return;
        }

        // Stop during the level intro, the "level complete" screen and after game over.
        if (!GameManager.instance.IsPlaying())
        {
            agent.isStopped = true;
            return;
        }

        // FROZEN by the Chrono Core
        if (GameManager.instance.IsFrozen())
        {
            agent.isStopped = true;
            SetLook(Color.cyan, new Color(0.55f, 0.9f, 1f));
            return;
        }

        // STUNNED after hitting the player
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            agent.isStopped = true;
            return;
        }
        agent.isStopped = false;

        // FLEE from a powered-up player
        if (playerController.IsPowered())
        {
            Flee();
            return;
        }

        if (CanSeePlayer())
        {
            // CHASE: run towards the player's current position.
            if (!isChasing)
            {
                isChasing = true;
                audioSource.PlayOneShot(alertSound);
                AlertOtherRobots();
            }
            lastSeenPosition = player.position;
            searchTimer = memoryTime;
            agent.speed = chaseSpeed;
            agent.SetDestination(player.position);
            SetLook(Color.red, normalBodyColor);
        }
        else if (searchTimer > 0f)
        {
            // SEARCH: hurry to where the player was last seen.
            isChasing = false;
            searchTimer -= Time.deltaTime;
            agent.speed = chaseSpeed;
            agent.SetDestination(lastSeenPosition);
            SetLook(new Color(1f, 0.5f, 0f), normalBodyColor);
        }
        else
        {
            // PATROL: walk to a random room, then pick another one.
            if (isChasing)
            {
                isChasing = false;
                agent.SetDestination(GameManager.instance.maze.RandomRoomPosition());
            }
            agent.speed = patrolSpeed;
            SetLook(Color.yellow, normalBodyColor);

            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                agent.SetDestination(GameManager.instance.maze.RandomRoomPosition());
            }
        }
    }

    void Flee()
    {
        isChasing = false;
        agent.speed = fleeSpeed;
        SetLook(new Color(0.3f, 0.5f, 1f), new Color(0.2f, 0.35f, 1f));

        // Twice a second, pick a point 8 m away from the player and run there.
        fleeTimer -= Time.deltaTime;
        if (fleeTimer > 0f) return;
        fleeTimer = 0.5f;

        Vector3 away = (transform.position - player.position).normalized;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position + away * 8f, out hit, 5f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    bool CanSeePlayer()
    {
        Vector3 eyePosition = transform.position + Vector3.up * 0.8f;
        Vector3 toPlayer = player.position - eyePosition;

        // Too far away?
        if (toPlayer.magnitude > sightRange) return false;

        // Shoot a ray towards the player. If the first thing it hits is the player,
        // nothing (like a wall) is in the way, so the robot can see them.
        RaycastHit hit;
        if (Physics.Raycast(eyePosition, toPlayer.normalized, out hit, sightRange, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.CompareTag("Player");
        }
        return false;
    }

    // Smarter robots (level 4) call for help: nearby robots come to search.
    void AlertOtherRobots()
    {
        if (alertRadius <= 0f) return;

        foreach (GuardRobot other in FindObjectsByType<GuardRobot>(FindObjectsSortMode.None))
        {
            if (other != this && Vector3.Distance(other.transform.position, transform.position) < alertRadius)
            {
                other.HearAlert(player.position);
            }
        }
    }

    public void HearAlert(Vector3 position)
    {
        lastSeenPosition = position;
        searchTimer = Mathf.Max(memoryTime, 3f);
    }

    void SetLook(Color eyeColor, Color bodyColor)
    {
        eyeLight.color = eyeColor;
        bodyRenderer.material.color = bodyColor;
    }

    void OnCollisionEnter(Collision collision)
    {
        // The player handles losing health; the robot just pauses.
        if (collision.gameObject.CompareTag("Player") && !playerController.IsPowered())
        {
            stunTimer = stunTime;
        }
    }

    // Called by PlayerController when a powered-up player touches this robot.
    public void Destroyed()
    {
        if (isDead) return;

        isDead = true;
        deadTimer = respawnTime;
        Instantiate(explosionEffect, transform.position + Vector3.up, Quaternion.identity);
        AudioSource.PlayClipAtPoint(destroyedSound, Camera.main.transform.position);
        GameManager.instance.RobotDestroyed(transform.position);
        ShowRobot(false);
    }

    void Respawn()
    {
        isDead = false;
        agent.Warp(spawnPosition);
        Instantiate(warpEffect, spawnPosition + Vector3.up, Quaternion.identity);
        ShowRobot(true);
        agent.SetDestination(GameManager.instance.maze.RandomRoomPosition());
    }

    // Hides or shows the robot without turning the whole GameObject off.
    void ShowRobot(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        GetComponent<Collider>().enabled = visible;
        eyeLight.enabled = visible;
        agent.isStopped = !visible;
    }

    public bool IsDead()
    {
        return isDead;
    }
}
