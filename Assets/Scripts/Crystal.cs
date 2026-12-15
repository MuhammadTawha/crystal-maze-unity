using UnityEngine;

// A crystal the player must collect. Collect all of them to open the exit gate.
// (The spinning comes from its Animator, not from code.)
public class Crystal : MonoBehaviour
{
    public AudioClip collectSound;
    public GameObject collectEffect;   // sparkle burst

    // Called automatically when another collider enters this trigger.
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.instance.CollectCrystal();
            Instantiate(collectEffect, transform.position + Vector3.up, Quaternion.identity);
            // PlayClipAtPoint keeps playing even after this object is destroyed.
            AudioSource.PlayClipAtPoint(collectSound, Camera.main.transform.position);
            Destroy(gameObject);
        }
    }
}
