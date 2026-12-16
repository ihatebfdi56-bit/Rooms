using System.Collections;
using UnityEngine;

// ======================================================================
// HideLocker — tall locker you can climb into. The monster can't see you inside.
// Its front faces local +Z.
// ======================================================================
public class HideLocker : Interactable
{
    public Transform doorHinge;

    public Vector3 HidePoint => transform.TransformPoint(new Vector3(0, 0.02f, -0.02f));
    public Vector3 ExitPoint => transform.TransformPoint(new Vector3(0, 0.05f, 0.95f));
    public float FacingYaw => transform.eulerAngles.y;

    public override string Prompt(PlayerController p) => "Hide  [E]";

    public override void Interact(PlayerController p)
    {
        p.EnterLocker(this);
    }

    public void Rattle()
    {
        Sfx.PlayAt(Sfx.Locker, transform.position + Vector3.up, 0.8f, Random.Range(0.9f, 1.1f));
        StopAllCoroutines();
        StartCoroutine(Flap());
    }

    IEnumerator Flap()
    {
        if (!doorHinge) yield break;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.4f;
            doorHinge.localRotation = Quaternion.Euler(0, -70f * Mathf.Sin(t * Mathf.PI), 0);
            yield return null;
        }
        doorHinge.localRotation = Quaternion.identity;
    }
}
