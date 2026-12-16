using UnityEngine;

// Anything you can look at and press E on.
public abstract class Interactable : MonoBehaviour
{
    // Text shown under the crosshair. Return null to show nothing.
    public abstract string Prompt(PlayerController p);
    public abstract void Interact(PlayerController p);
}
