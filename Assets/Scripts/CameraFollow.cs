using UnityEngine;

// Makes the camera follow the player from above, keeping the same distance (offset).
// It can also:
//  - show the whole maze (during the level intro), then glide down to the player
//  - pull back for the "level complete" celebration
//  - shake when something big happens
public class CameraFollow : MonoBehaviour
{
    public Transform target;                          // the player
    public Vector3 offset = new Vector3(0f, 15f, -5f); // high above and a little behind, so the tall walls do not hide the corridors
    public float smoothSpeed = 5f;                    // higher = follows faster
    public float pullBackAmount = 2.2f;               // how much further away the camera goes when the level is complete

    [HideInInspector] public bool showOverview = false;
    [HideInInspector] public bool pullBack = false;
    [HideInInspector] public Vector3 overviewPosition; // set by the MazeGenerator

    private float shakeTimer = 0f;
    private float shakeStrength = 0f;

    void Start()
    {
        // Always look down at the same angle.
        transform.rotation = Quaternion.LookRotation(-offset);
    }

    // LateUpdate runs after all Update functions, so the player has already moved this frame.
    void LateUpdate()
    {
        if (target == null) return;

        Vector3 wantedPosition;
        float speed = smoothSpeed;
        if (showOverview)
        {
            wantedPosition = overviewPosition;
        }
        else if (pullBack)
        {
            wantedPosition = target.position + offset * pullBackAmount;
            speed = 1.5f; // slow, cinematic
        }
        else
        {
            wantedPosition = target.position + offset;
            // Fly in a bit slower when coming down from the overview.
            if (Vector3.Distance(transform.position, wantedPosition) > 10f) speed = 2.5f;
        }

        // Lerp moves part of the way each frame, which makes the camera glide smoothly.
        // unscaledDeltaTime: the camera keeps moving during the short slow-motion moments.
        Vector3 position = Vector3.Lerp(transform.position, wantedPosition, speed * Time.unscaledDeltaTime);

        // Camera shake: push the camera a small random amount each frame.
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            position += Random.insideUnitSphere * shakeStrength;
        }

        transform.position = position;
    }

    public void Shake(float seconds, float strength)
    {
        shakeTimer = seconds;
        shakeStrength = strength;
    }

    // Jump straight to a position (no gliding).
    public void SnapTo(Vector3 position)
    {
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(-offset);
    }
}
