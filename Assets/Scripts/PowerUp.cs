using UnityEngine;

// A power-up the player can pick up. There are two kinds:
//   PulseCore  (gold) - level 2+: the player glows and can destroy robots for a few seconds
//   ChronoCore (blue) - level 3+: every robot is frozen in place for a few seconds
// After it is used, it comes back at the same spot after "respawnTime" seconds.
public class PowerUp : MonoBehaviour
{
    public enum PowerType { PulseCore, ChronoCore }

    public PowerType type = PowerType.PulseCore;
    public float duration = 8f;        // how long the power lasts
    public float respawnTime = 20f;    // seconds before it appears again
    public GameObject visual;          // the spinning model (hidden while waiting)
    public GameObject pickupEffect;
    public AudioClip pickupSound;

    private float respawnTimer = 0f;

    void Update()
    {
        // Waiting to come back?
        if (respawnTimer > 0f)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                visual.SetActive(true);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (respawnTimer > 0f || !other.CompareTag("Player")) return;

        if (type == PowerType.PulseCore)
        {
            other.GetComponent<PlayerController>().ActivatePulse(duration);
        }
        else
        {
            GameManager.instance.ActivateFreeze(duration);
        }

        GameManager.instance.AddScore(50);
        Instantiate(pickupEffect, transform.position + Vector3.up, Quaternion.identity);
        AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position);

        visual.SetActive(false);
        respawnTimer = respawnTime;
    }
}
