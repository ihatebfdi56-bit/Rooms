using UnityEngine;

// ======================================================================
// FlickerLight — ceiling lights and lamps. Dead lights stay off, flicker lights
// stutter, and everything goes crazy while the monster is coming.
// ======================================================================
public class FlickerLight : MonoBehaviour
{
    public Light lamp;
    public Renderer panel;
    public Material onMat, offMat;
    public float baseIntensity;
    public bool flickery;
    public bool isLamp;     // lamps hold up better while the monster is around
    float seed;
    bool panelOn = true;

    void Start() { seed = Random.value * 100f; }

    void Update()
    {
        if (!lamp) return;
        float k = 1f;
        if (flickery)
        {
            float n = Mathf.PerlinNoise(seed, Time.time * 3f);
            if (n < 0.3f) k = Random.value < 0.5f ? 0.05f : 0.6f;
        }
        var gm = GameManager.I;
        if (gm && gm.Panic > 0f)
        {
            float chance = isLamp ? 0.25f : 0.6f;
            if (Random.value < chance * gm.Panic) k = Random.value * 0.15f;
        }
        lamp.intensity = baseIntensity * k;
        bool on = k > 0.3f;
        if (panel && on != panelOn)
        {
            panelOn = on;
            panel.sharedMaterial = on ? onMat : offMat;
        }
    }
}
