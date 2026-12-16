using UnityEngine;

// The monster: a flat animated PNG that always faces you and rushes through the rooms.
// Its frames are the PNGs in Assets/Resources/Monster (frame0.png, frame1.png, ...).
// Draw your own and drop them in to change how it looks!
public class Monster : MonoBehaviour
{
    public const float Width = 1.7f, Height = 2.8f;
    public const float AnimFps = 9f;

    Texture2D[] frames;
    Material mat;
    Transform sprite;
    Light glow;
    AudioSource loop;
    float life, fadeOut = -1f;
    bool leaving;
    float heartbeatTimer;

    public static Monster Spawn(Vector3 pos)
    {
        var frames = Resources.LoadAll<Texture2D>("Monster");
        System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        if (frames.Length == 0) Debug.LogError("No monster frames found in Assets/Resources/Monster");

        var g = new GameObject("Monster");
        g.transform.position = pos;
        var m = g.AddComponent<Monster>();
        m.frames = frames;

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Monster Sprite";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(g.transform, false);
        quad.transform.localScale = new Vector3(Width, Height, 1);
        quad.transform.localPosition = new Vector3(0, Height / 2 + 0.05f, 0);
        m.sprite = quad.transform;
        m.mat = Build.UnlitMat(frames.Length > 0 ? frames[0] : null, Color.white, false);
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = m.mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        m.glow = Build.PointLight(g.transform, new Vector3(0, 1.6f, 0), new Color(1f, 0.1f, 0.08f), 2.2f, 7f);

        m.loop = g.AddComponent<AudioSource>();
        m.loop.clip = Sfx.Rumble;
        m.loop.loop = true;
        m.loop.spatialBlend = 1f;
        m.loop.minDistance = 3f;
        m.loop.maxDistance = 45f;
        m.loop.rolloffMode = AudioRolloffMode.Linear;
        m.loop.volume = 1f;
        m.loop.Play();

        Sfx.PlayAt(Sfx.Scream, pos + Vector3.up * 1.5f, 1f);
        return m;
    }

    void Update()
    {
        var gm = GameManager.I;
        var player = gm.player;
        var world = gm.world;
        float dt = Time.deltaTime;
        life += dt;

        // ---------- animation: cycle frames + jitter
        if (frames.Length > 0) mat.mainTexture = frames[(int)(Time.time * AnimFps) % frames.Length];
        float pulse = 1f + Mathf.Sin(Time.time * 17f) * 0.03f;
        sprite.localScale = new Vector3(Width * pulse, Height / pulse, 1);
        sprite.localPosition = new Vector3(Random.Range(-0.03f, 0.03f), Height / 2 + 0.05f + Random.Range(-0.03f, 0.03f), 0);
        Vector3 toCam = sprite.position - player.cam.transform.position;
        toCam.y = 0;
        if (toCam.sqrMagnitude > 0.001f) sprite.rotation = Quaternion.LookRotation(toCam);
        glow.intensity = 2.2f * Random.Range(0.7f, 1.1f);

        // ---------- fading out
        if (fadeOut >= 0f)
        {
            fadeOut += dt;
            float a = 1f - fadeOut / 1.2f;
            mat.SetColor("_Color", new Color(1, 1, 1, Mathf.Clamp01(a)));
            loop.volume = Mathf.Clamp01(a);
            glow.intensity *= Mathf.Clamp01(a);
            if (a <= 0f) { gm.MonsterGone(); Destroy(gameObject); }
            return;
        }

        // ---------- movement through the rooms
        Vector3 pos = transform.position;
        int mr = world.RoomAt(pos.z);
        int pr = world.RoomAt(player.transform.position.z);
        Vector3 target;
        bool reachedDeadEnd = false;

        if (mr == pr && !player.Hidden && !leaving)
        {
            target = player.transform.position;                         // same room: go straight for you
        }
        else if (mr > pr && !player.Hidden && !leaving)
        {
            target = DoorPoint(world, mr, false, pos);                  // you went backwards: follow you
        }
        else
        {
            if (mr == pr && player.Hidden) leaving = true;              // it lost you
            if (mr < pr && !leaving) target = DoorPoint(world, mr, true, pos);       // catch up
            else
            {
                // Leaving: carry on forward and vanish at the first closed door.
                if (mr < 1) { StartFade(); return; }
                var r = world.rooms[mr];
                target = DoorPoint(world, mr, true, pos);
                bool doorOpen = r.exitDoor != null && r.exitDoor.opened;
                if (!doorOpen && pos.z > r.z1 - 1.2f && Mathf.Abs(pos.x - r.exitX) < 0.6f) reachedDeadEnd = true;
                // If you come out of hiding while it's still close, it chases you again.
                if (!player.Hidden && Vector3.Distance(pos, player.transform.position) < 9f && mr == pr) leaving = false;
            }
        }
        if (mr < 1 && pr < 1) target = player.transform.position;      // out in the courtyard

        if (reachedDeadEnd || life > 75f) { StartFade(); return; }

        target.y = 0;
        pos.y = 0;
        Vector3 step = Vector3.MoveTowards(pos, target, GameConfig.MonsterSpeed * dt);
        transform.position = step;

        // ---------- effects + catching the player
        float dist = Vector3.Distance(new Vector3(step.x, 0, step.z), new Vector3(player.transform.position.x, 0, player.transform.position.z));
        float near = Mathf.Clamp01(1f - dist / 16f);
        gm.MonsterProximity = near;
        player.AddShake(near * 0.6f);
        heartbeatTimer -= dt;
        if (near > 0.2f && heartbeatTimer <= 0f)
        {
            Sfx.Play2D(Sfx.Heartbeat, near);
            heartbeatTimer = Mathf.Lerp(0.9f, 0.4f, near);
        }

        if (!player.Hidden && !player.Dead && dist < GameConfig.MonsterKillDistance)
            player.Kill();
    }

    // The point to walk to in order to go through a room's exit door (forward) or entry door (backward).
    static Vector3 DoorPoint(WorldGen world, int roomIndex, bool forward, Vector3 pos)
    {
        // Room 0 is the courtyard: its "exit door" is door 0001 at x = 0, z = 0.
        var r = roomIndex >= 1 ? world.rooms[roomIndex] : null;
        float doorX = r == null ? 0f : (forward ? r.exitX : r.entryX);
        float wallZ = r == null ? 0f : (forward ? r.z1 : r.z0);
        float dir = forward ? 1f : -1f;
        // First line up in front of the doorway, then go straight through it.
        bool lined = Mathf.Abs(pos.x - doorX) < 0.35f;
        if (lined) return new Vector3(doorX, 0, wallZ + dir * 1.2f);
        return new Vector3(doorX, 0, wallZ - dir * 0.8f);
    }

    void StartFade()
    {
        if (fadeOut < 0f) fadeOut = 0f;
    }

    public void Vanish()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
