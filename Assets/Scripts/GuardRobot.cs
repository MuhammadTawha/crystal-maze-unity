using UnityEngine;
using UnityEngine.AI;

// An enemy robot that patrols between points.
// If it SEES the player (close enough, and no wall in between) it chases them.
// After bumping into the player it stops for a moment so the player can escape.
public class GuardRobot : MonoBehaviour
{
    [Header("Patrol")]
    public Transform[] patrolPoints;   // the robot walks between these points in order
    public float patrolSpeed = 2.5f;

    [Header("Chase")]
    public float chaseSpeed = 4.2f;    // slower than the player (6), so escaping is possible
    public float sightRange = 7f;      // how far the robot can see
    public float stunTime = 1.5f;      // pause after hitting the player

    [Header("Effects")]
    public Light eyeLight;             // yellow = patrolling, red = chasing
    public AudioClip alertSound;

    private NavMeshAgent agent;        // Unity's pathfinding: walks around walls for us
    private Transform player;
    private AudioSource audioSource;
    private int currentPoint = 0;
    private bool isChasing = false;
    private float stunTimer = 0f;

    void Start()
    {
        // Safety check: a robot without patrol points can't move.
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning(name + " has no patrol points!");
            enabled = false;
            return;
        }
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        player = GameObject.FindGameObjectWithTag("Player").transform;

        agent.speed = patrolSpeed;
        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Update()
    {
        // While stunned, stand still and count down.
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
            {
                agent.isStopped = false;
            }
            return;
        }

        if (CanSeePlayer())
        {
            // CHASE: run towards the player's current position.
            if (!isChasing)
            {
                isChasing = true;
                eyeLight.color = Color.red;
                audioSource.PlayOneShot(alertSound);
            }
            agent.speed = chaseSpeed;
            agent.SetDestination(player.position);
        }
        else
        {
            // PATROL: lost the player, go back to the patrol route.
            if (isChasing)
            {
                isChasing = false;
                eyeLight.color = Color.yellow;
                agent.SetDestination(patrolPoints[currentPoint].position);
            }
            agent.speed = patrolSpeed;

            // Reached the current point? Go to the next one (and loop back to the first).
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                currentPoint = (currentPoint + 1) % patrolPoints.Length;
                agent.SetDestination(patrolPoints[currentPoint].position);
            }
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

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // The player handles losing health; the robot just pauses.
            stunTimer = stunTime;
            agent.isStopped = true;
        }
    }
}
