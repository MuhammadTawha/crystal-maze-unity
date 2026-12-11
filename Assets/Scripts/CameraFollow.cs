using UnityEngine;

// Makes the camera follow the player from above, keeping the same distance (offset).
public class CameraFollow : MonoBehaviour
{
    public Transform target;                          // the player
    public Vector3 offset = new Vector3(0f, 15f, -5f); // high above and a little behind, so the tall walls do not hide the corridors
    public float smoothSpeed = 5f;                    // higher = follows faster

    // LateUpdate runs after all Update functions, so the player has already moved this frame.
    void LateUpdate()
    {
        if (target == null) return;

        Vector3 wantedPosition = target.position + offset;

        // Lerp moves part of the way each frame, which makes the camera glide smoothly.
        transform.position = Vector3.Lerp(transform.position, wantedPosition, smoothSpeed * Time.deltaTime);
    }
}
