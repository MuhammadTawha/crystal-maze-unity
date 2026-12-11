using UnityEngine;

// The exit of the maze. It starts closed (the door blocks the way).
// GameManager opens it when all crystals are collected.
// Walking into the open gate wins the game.
public class ExitGate : MonoBehaviour
{
    public Animator animator;    // plays the "door slides down" animation
    public Light gateLight;      // red = closed, green = open
    public AudioClip openSound;

    private bool isOpen = false;

    public void OpenGate()
    {
        if (isOpen) return;

        isOpen = true;
        animator.SetTrigger("Open");   // the Animator Controller moves from "Closed" to "Open"
        gateLight.color = Color.green;
        AudioSource.PlayClipAtPoint(openSound, Camera.main.transform.position);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isOpen && other.CompareTag("Player"))
        {
            GameManager.instance.WinGame();
        }
    }
}
