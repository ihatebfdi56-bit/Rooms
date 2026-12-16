using UnityEngine;

// All sounds are generated from math at startup, so the project needs no audio files.
// To use your own sounds: put clips in Assets/Resources/Sounds named like the fields
// below (door, chime, rumble, scream, click, shake, drawer, locker, heartbeat, step).
public static class Sfx
{
    public static AudioClip Door, Chime, Rumble, Scream, Click, Shake, Drawer, Locker, Heartbeat, Step;
    static AudioSource ui;
    static System.Random rng = new System.Random(1234);

    public static void Init(GameObject host)
    {
        ui = host.AddComponent<AudioSource>();
        ui.spatialBlend = 0f;
        ui.playOnAwake = false;

        Door = Load("door") ?? MakeDoor();
        Chime = Load("chime") ?? MakeChime();
        Rumble = Load("rumble") ?? MakeRumble();
        Scream = Load("scream") ?? MakeScream();
        Click = Load("click") ?? Make("click", 0.04f, t => Noise() * (1 - t / 0.04f) * 0.6f);
        Shake = Load("shake") ?? Make("shake", 0.12f, t => Noise() * Mathf.Sin(t / 0.12f * Mathf.PI) * 0.35f);
        Drawer = Load("drawer") ?? MakeDrawer();
        Locker = Load("locker") ?? MakeLocker();
        Heartbeat = Load("heartbeat") ?? MakeHeartbeat();
        Step = Load("step") ?? MakeStep();
    }

    static AudioClip Load(string n) => Resources.Load<AudioClip>("Sounds/" + n);

    public static void Play2D(AudioClip c, float vol = 1f)
    {
        if (c && ui) ui.PlayOneShot(c, vol);
    }

    public static void PlayAt(AudioClip c, Vector3 pos, float vol = 1f, float pitch = 1f)
    {
        if (!c) return;
        var g = new GameObject("Sfx " + c.name);
        g.transform.position = pos;
        var s = g.AddComponent<AudioSource>();
        s.clip = c;
        s.volume = vol;
        s.pitch = pitch;
        s.spatialBlend = 1f;
        s.minDistance = 2f;
        s.maxDistance = 30f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.Play();
        Object.Destroy(g, c.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }

    // ------------------------------------------------------------------ synthesis

    static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

    static AudioClip Make(string name, float seconds, System.Func<float, float> f)
    {
        const int sr = 44100;
        int n = Mathf.CeilToInt(sr * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)sr), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeDoor()
    {
        float lp = 0;
        return Make("door", 0.9f, t =>
        {
            float creakEnv = t < 0.6f ? Mathf.Sin(t / 0.6f * Mathf.PI) : 0f;
            float f = 140f + 60f * Mathf.Sin(t * 20f) + 40f * t;
            float creak = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * 0.12f * creakEnv;
            lp += (Noise() - lp) * 0.08f;
            float thud = t > 0.6f ? lp * 2.5f * Mathf.Exp(-(t - 0.6f) * 18f) : 0f;
            return creak + lp * 0.15f * creakEnv + thud;
        });
    }

    static AudioClip MakeChime()
    {
        return Make("chime", 0.6f, t =>
        {
            float a = Mathf.Sin(2 * Mathf.PI * 880f * t) * Mathf.Exp(-t * 8f);
            float b = t > 0.1f ? Mathf.Sin(2 * Mathf.PI * 1320f * t) * Mathf.Exp(-(t - 0.1f) * 7f) : 0f;
            return (a + b) * 0.3f;
        });
    }

    static AudioClip MakeRumble()
    {
        float lp = 0, lp2 = 0;
        // 4 seconds; loops cleanly enough because it's mostly noise.
        return Make("rumble", 4f, t =>
        {
            lp += (Noise() - lp) * 0.02f;
            lp2 += (lp - lp2) * 0.05f;
            float growl = Mathf.Sin(2 * Mathf.PI * 38f * t + Mathf.Sin(t * 9f) * 2f) * 0.35f;
            float edge = Mathf.Min(1f, Mathf.Min(t, 4f - t) * 10f);
            return (lp2 * 6f + growl) * 0.7f * edge;
        });
    }

    static AudioClip MakeScream()
    {
        float lp = 0;
        return Make("scream", 1.4f, t =>
        {
            float env = Mathf.Min(1f, t * 12f) * Mathf.Exp(-t * 1.6f);
            float f = 520f + 380f * Mathf.Sin(t * 13f) - 150f * t;
            float saw = ((f * t) % 1f) * 2f - 1f;
            lp += (Noise() - lp) * 0.4f;
            return (saw * 0.5f + lp * 0.5f) * env * 0.8f;
        });
    }

    static AudioClip MakeDrawer()
    {
        float lp = 0;
        return Make("drawer", 0.45f, t =>
        {
            lp += (Noise() - lp) * 0.15f;
            float slide = t < 0.35f ? lp * 0.5f : 0f;
            float clunk = t > 0.35f ? Mathf.Sin(2 * Mathf.PI * 90f * t) * Mathf.Exp(-(t - 0.35f) * 40f) * 0.6f : 0f;
            return slide + clunk;
        });
    }

    static AudioClip MakeLocker()
    {
        return Make("locker", 0.35f, t =>
        {
            float metal = (Mathf.Sin(2 * Mathf.PI * 310f * t) + 0.6f * Mathf.Sin(2 * Mathf.PI * 467f * t)) * Mathf.Exp(-t * 14f);
            return metal * 0.35f + Noise() * Mathf.Exp(-t * 60f) * 0.4f;
        });
    }

    static AudioClip MakeHeartbeat()
    {
        return Make("heartbeat", 0.8f, t =>
        {
            float b1 = Mathf.Sin(2 * Mathf.PI * 55f * t) * Mathf.Exp(-t * 25f);
            float t2 = t - 0.22f;
            float b2 = t2 > 0 ? Mathf.Sin(2 * Mathf.PI * 50f * t2) * Mathf.Exp(-t2 * 25f) * 0.7f : 0f;
            return (b1 + b2) * 0.9f;
        });
    }

    static AudioClip MakeStep()
    {
        float lp = 0;
        return Make("step", 0.12f, t =>
        {
            lp += (Noise() - lp) * 0.25f;
            return lp * Mathf.Exp(-t * 45f) * 0.6f;
        });
    }
}
