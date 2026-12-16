using UnityEngine;

// Turns a quad/sprite to face the camera around the Y axis.
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        Vector3 d = transform.position - cam.transform.position;
        d.y = 0;
        if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
    }
}
