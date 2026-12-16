using System.Collections;
using UnityEngine;

// ======================================================================
// StorageLocker — small cabinet that might have a battery or tokens in it.
// ======================================================================
public class StorageLocker : Interactable
{
    public enum Loot { Nothing, Battery, Tokens }
    public Loot loot;
    public int tokenAmount;
    public Transform drawer;
    bool searched;

    public override string Prompt(PlayerController p) => searched ? null : "Search cabinet  [E]";

    public override void Interact(PlayerController p)
    {
        if (searched) return;
        searched = true;
        Sfx.PlayAt(Sfx.Drawer, transform.position + Vector3.up * 0.6f, 0.9f);
        StartCoroutine(Slide());

        switch (loot)
        {
            case Loot.Battery:
                if (p.flashlight.AddBattery()) { Hud.Toast("Found a battery!"); Sfx.Play2D(Sfx.Chime, 0.5f); }
                else Hud.Toast("A battery... but your pockets are full.");
                break;
            case Loot.Tokens:
                SaveData.Tokens += tokenAmount;
                Hud.Toast("Found " + tokenAmount + " tokens!");
                Sfx.Play2D(Sfx.Chime, 0.5f);
                break;
            default:
                Hud.Toast(Random.value < 0.5f ? "Empty." : "Just old paperwork.");
                break;
        }
    }

    IEnumerator Slide()
    {
        if (!drawer) yield break;
        Vector3 a = drawer.localPosition, b = a + new Vector3(0, 0, 0.35f);
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.35f;
            drawer.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
    }
}
