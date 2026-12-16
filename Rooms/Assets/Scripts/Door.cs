using System.Collections;
using UnityEngine;

// ======================================================================
// Door — swings open into the next room. Numbered doors pay tokens.
// ======================================================================
public class Door : Interactable
{
    public int number;          // 0 = lobby/courtyard door (no tokens)
    public bool opened;
    public bool painted;        // anomaly: a door that's just painted on the wall

    public override string Prompt(PlayerController p) => opened ? null : "Open door  [E]";

    public override void Interact(PlayerController p)
    {
        if (opened) return;
        if (painted)
        {
            Hud.Toast("...it's painted on the wall.");
            Sfx.PlayAt(Sfx.Click, transform.position, 0.8f);
            return;
        }
        opened = true;
        Sfx.PlayAt(Sfx.Door, transform.position + Vector3.up, 0.9f, Random.Range(0.9f, 1.1f));
        StartCoroutine(Swing());
        GameManager.I.OnDoorOpened(this);
    }

    IEnumerator Swing()
    {
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.65f;
            transform.localRotation = Quaternion.Euler(0, -100f * Mathf.SmoothStep(0, 1, t), 0);
            yield return null;
        }
    }
}
