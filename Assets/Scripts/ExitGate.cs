using UnityEngine;

// The exit of the maze. It starts closed (the door blocks the way).
// GameManager opens it when all crystals are collected.
// Walking into the open gate completes the level.
public class ExitGate : MonoBehaviour
{
    public Animator animator;    // plays the "door slides down" animation
    public Light gateLight;      // red = closed, green = open
    public GameObject beacon;    // a fountain of green light, so the exit is easy to spot
    public AudioClip openSound;

    private bool isOpen = false;

    void Start()
    {
        beacon.SetActive(false);
    }

    public void OpenGate()
    {
        if (isOpen) return;

        isOpen = true;
        animator.SetTrigger("Open");   // the Animator Controller moves from "Closed" to "Open"
        gateLight.color = Color.green;
        gateLight.range = 12f;
        beacon.SetActive(true);
        AudioSource.PlayClipAtPoint(openSound, Camera.main.transform.position);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isOpen && other.CompareTag("Player"))
        {
            GameManager.instance.WinLevel();
        }
    }
}
