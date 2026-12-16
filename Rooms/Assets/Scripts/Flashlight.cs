using UnityEngine;
using UnityEngine.InputSystem;

// F = toggle. R = put in a new battery (regular) or shake to recharge (gummy, hold R).
public class Flashlight : MonoBehaviour
{
    public Light spot;
    public float charge = 1f;          // 0..1 of the current battery
    public int batteries;
    public bool on = true;
    public bool gummy;
    public bool longLife;
    public bool shaking;

    Transform model;
    Material bodyMat;
    float shakeSfxTimer;
    Vector3 modelRest = new Vector3(0.28f, -0.27f, 0.5f);

    public void Setup(Transform cam)
    {
        var lg = new GameObject("Flashlight Beam");
        lg.transform.SetParent(cam, false);
        lg.transform.localPosition = new Vector3(0.2f, -0.15f, 0.2f);
        spot = lg.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.spotAngle = 58f;
        spot.innerSpotAngle = 22f;
        spot.range = 24f;
        spot.color = new Color(1f, 0.95f, 0.85f);
        spot.shadows = LightShadows.Soft;
        spot.shadowStrength = 0.85f;

        model = Build.Group("Flashlight Model", cam, modelRest);
        bodyMat = Build.TiledMat(new Color(0.15f, 0.15f, 0.16f), null, Vector2.one, 0.5f); // own copy (we recolour it)
        var body = Build.Prim(PrimitiveType.Cylinder, "Body", model, Vector3.zero, new Vector3(0.05f, 0.11f, 0.05f), bodyMat, false);
        body.transform.localRotation = Quaternion.Euler(90, 0, 0);
        body.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var head = Build.Prim(PrimitiveType.Cylinder, "Head", model, new Vector3(0, 0, 0.12f), new Vector3(0.075f, 0.03f, 0.075f), bodyMat, false);
        head.transform.localRotation = Quaternion.Euler(90, 0, 0);
        head.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void ApplyLoadout(bool useGummy, bool hasLongLife, int startBatteries)
    {
        gummy = useGummy;
        longLife = hasLongLife;
        batteries = startBatteries;
        charge = 1f;
        on = true;
        // Gummy flashlight is squishy pink.
        Color c = gummy ? new Color(1f, 0.45f, 0.7f) : new Color(0.15f, 0.15f, 0.16f);
        bodyMat.color = c;
        if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", c);
    }

    public bool AddBattery()
    {
        if (gummy) { charge = Mathf.Min(1f, charge + 0.5f); return true; }
        if (batteries >= GameConfig.MaxBatteries) return false;
        batteries++;
        return true;
    }

    public float SecondsPerCharge
    {
        get
        {
            float s = gummy ? GameConfig.GummySeconds : GameConfig.FlashlightSeconds;
            return longLife ? s * 1.6f : s;
        }
    }

    public void Tick(bool canUse)
    {
        var kb = Keyboard.current;
        shaking = false;

        if (canUse && kb != null)
        {
            if (kb.fKey.wasPressedThisFrame)
            {
                on = !on;
                Sfx.Play2D(Sfx.Click, 0.6f);
            }

            if (gummy)
            {
                if (kb.rKey.isPressed)
                {
                    shaking = true;
                    charge = Mathf.Min(1f, charge + GameConfig.GummyShakeRecharge * Time.deltaTime);
                    shakeSfxTimer -= Time.deltaTime;
                    if (shakeSfxTimer <= 0f) { Sfx.Play2D(Sfx.Shake, 0.5f); shakeSfxTimer = 0.16f; }
                }
            }
            else if (kb.rKey.wasPressedThisFrame)
            {
                if (batteries > 0 && charge < 0.95f)
                {
                    batteries--;
                    charge = 1f;
                    Sfx.Play2D(Sfx.Drawer, 0.4f);
                    Hud.Toast("New battery in.");
                }
                else if (batteries == 0) Hud.Toast("No spare batteries. Check cabinets!");
            }
        }

        if (on && charge > 0f) charge = Mathf.Max(0f, charge - Time.deltaTime / SecondsPerCharge);

        float k = 0f;
        if (on && charge > 0f)
        {
            k = 1f;
            if (charge < 0.15f && Random.value < 0.08f) k = Random.Range(0.1f, 0.6f); // dying battery stutters
            k *= Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(charge * 4f));
        }
        spot.intensity = 3.2f * k;

        // Little hand animation.
        Vector3 offset = Vector3.zero;
        if (shaking) offset = new Vector3(Random.Range(-0.03f, 0.03f), Random.Range(-0.04f, 0.04f), 0);
        model.localPosition = Vector3.Lerp(model.localPosition, modelRest + offset, Time.deltaTime * 20f);
    }
}
