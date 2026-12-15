using UnityEngine;

// A heart that gives the player +1 health.
// If the player's health is already full, the heart stays for later.
public class HeartPickup : MonoBehaviour
{
    public AudioClip pickupSound;
    public GameObject pickupEffect;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // AddHealth() returns true only if health was not already full.
            if (GameManager.instance.AddHealth())
            {
                Instantiate(pickupEffect, transform.position + Vector3.up, Quaternion.identity);
                AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position);
                Destroy(gameObject);
            }
        }
    }
}
