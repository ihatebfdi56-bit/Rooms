using System.Collections.Generic;
using UnityEngine;

// What we remember about each generated room (kept even after its geometry is deleted).
public class RoomInfo
{
    public int index;
    public float z0, z1, w, h;     // the room spans z0..z1 and x = -w/2..w/2
    public float entryX, exitX;    // x position of the door you came in / the next door
    public string kind;
    public float darkness;         // 1 = fully lit, 0 = pitch black
    public GameObject root;
    public Door exitDoor;
    public bool built;
}

// Builds the endless string of office rooms, one after another along +Z.
// Room N is entered through door N and left through door N+1.
public class WorldGen
{
    public readonly List<RoomInfo> rooms = new List<RoomInfo> { null }; // index 0 = outside
    readonly Transform worldRoot;

    public const float DoorW = 1.3f, DoorH = 2.3f, WallT = 0.2f;
    const float SharedWallWidth = 32f, SharedWallHeight = 5.6f;

    static readonly string[] Names =
    {
        "DERRICK", "PAM", "GARY", "LINDA", "STEVE", "MARGARET", "TODD", "KAREN", "BRIAN", "SUSAN",
        "PHIL", "DONNA", "KEVIN", "JANET", "RICK", "BEV", "DALE", "SHARON", "VICTOR", "GLENN",
        "DEB", "MORRIS", "TINA", "HOWARD", "NOELLE", "OTIS", "ROSE", "WALT", "IRENE", "STAN"
    };
    static readonly string[] OddNames = { "YOU", "NOBODY", "???", "STILL HERE", "BEHIND YOU", "WAKE UP", "ROOM 0000", "THE DOOR", "NOT A NAME" };
    static readonly string[] Posters =
    {
        "PLEASE KEEP\nDOORS CLOSED", "TEAMWORK", "REMEMBER TO\nCLOCK OUT", "WASH YOUR\nHANDS",
        "QUARTERLY\nGOALS", "DO NOT RUN\nIN THE HALLS", "SMILE!", "WE ARE\nFAMILY", "LOST & FOUND\nSEE FRONT DESK",
        "FIRE EXIT\n(NOT HERE)", "HAVE YOU SEEN\nTHIS CHAIR?", "YOU ARE\nDOING GREAT"
    };
    static readonly string[] OddPosters =
    {
        "THERE IS NO\nCLOCK OUT", "IT CAN'T OPEN\nLOCKERS", "DON'T COUNT\nTHE DOORS", "WHO TURNED\nOFF THE LIGHTS?",
        "THE COURTYARD\nIS GONE", "STAY QUIET", "YOU'VE BEEN\nHERE BEFORE"
    };

    public WorldGen(Transform root) { worldRoot = root; }

    public int LastIndex => rooms.Count - 1;

    public static float Darkness(int k)
    {
        float d = 1f - (k - 1f) / (GameConfig.FullyDarkRoom - 1f);
        return Mathf.Clamp01(d);
    }

    public void EnsureRooms(int upTo)
    {
        while (LastIndex < upTo) Generate(LastIndex + 1);
    }

    public int RoomAt(float z)
    {
        if (z < 0f) return 0;
        for (int i = LastIndex; i >= 1; i--)
            if (z >= rooms[i].z0) return i;
        return 0;
    }

    // Delete rooms far behind the player so the world doesn't grow forever.
    public void Cull(int furthest)
    {
        for (int j = 1; j < furthest - GameConfig.RoomsKeptBehind; j++)
        {
            var r = rooms[j];
            if (!r.built) continue;
            Object.Destroy(r.root);
            r.built = false;
            // Seal off the back of the next room so you can't walk into the void.
            var next = rooms[j + 1];
            if (next.built)
            {
                var m = Build.TiledMat(WallTint(next), Build.Wallpaper, new Vector2(8, 2));
                Build.Box("Sealed Wall", next.root.transform, new Vector3(0, SharedWallHeight / 2, -WallT / 2),
                    new Vector3(SharedWallWidth, SharedWallHeight, WallT), m);
            }
        }
    }

    // ================================================================== generation

    void Generate(int k)
    {
        var prev = k > 1 ? rooms[k - 1] : null;
        var r = new RoomInfo { index = k };
        r.z0 = prev != null ? prev.z1 : 0f;
        r.entryX = prev != null ? prev.exitX : 0f;
        r.darkness = Darkness(k);

        r.kind = k == 1 ? "office" : PickKind();
        float w, L, h = 3f;
        switch (r.kind)
        {
            case "hallway": w = Random.Range(4f, 5.5f); L = Random.Range(14f, 22f); break;
            case "storage": w = Random.Range(7f, 10f); L = Random.Range(7f, 11f); h = 3.4f; break;
            case "breakroom": w = Random.Range(7f, 10f); L = Random.Range(7f, 10f); break;
            case "conference": w = Random.Range(8f, 11f); L = Random.Range(9f, 13f); break;
            case "empty": w = Random.Range(6f, 12f); L = Random.Range(6f, 12f); h = Random.value < 0.3f ? 5f : 3f; break;
            default: w = Random.Range(9f, 14f); L = Random.Range(9f, 14f); break; // office
        }
        w = Mathf.Max(w, 2f * Mathf.Abs(r.entryX) + 2.8f);
        r.w = w; r.h = h;
        r.z1 = r.z0 + L;
        float lim = w / 2f - 1.4f;
        r.exitX = Random.Range(-lim, lim);

        BuildRoom(r);
        rooms.Add(r);
    }

    string PickKind()
    {
        float v = Random.value;
        if (v < 0.36f) return "office";
        if (v < 0.54f) return "hallway";
        if (v < 0.68f) return "storage";
        if (v < 0.80f) return "breakroom";
        if (v < 0.92f) return "conference";
        return "empty";
    }

    static Color WallTint(RoomInfo r)
    {
        // Slightly different sickly office colours per room.
        Random.State s = Random.state;
        Random.InitState(r.index * 7919);
        Color c = Color.Lerp(new Color(0.78f, 0.74f, 0.6f), new Color(0.66f, 0.7f, 0.62f), Random.value);
        c = Color.Lerp(c, new Color(0.74f, 0.66f, 0.58f), Random.value * 0.5f);
        Random.state = s;
        return c;
    }

    // ================================================================== room shell

    void BuildRoom(RoomInfo r)
    {
        float L = r.z1 - r.z0, w = r.w, h = r.h, d = r.darkness;
        var root = new GameObject("Room " + r.index.ToString("0000") + " (" + r.kind + ")");
        root.transform.SetParent(worldRoot, false);
        root.transform.localPosition = new Vector3(0, 0, r.z0);
        r.root = root;
        r.built = true;
        var t = root.transform;

        Color wall = WallTint(r);
        Color carpet = Color.Lerp(new Color(0.36f, 0.34f, 0.3f), new Color(0.3f, 0.33f, 0.38f), Random.value);

        Build.Box("Floor", t, new Vector3(0, -0.05f, L / 2), new Vector3(w, 0.1f, L),
            Build.TiledMat(carpet, Build.Carpet, new Vector2(w / 2, L / 2)));
        Build.Box("Ceiling", t, new Vector3(0, h + 0.05f, L / 2), new Vector3(w, 0.1f, L),
            Build.TiledMat(new Color(0.8f, 0.8f, 0.76f), Build.CeilingTile, new Vector2(w / 1.2f, L / 1.2f)));
        var sideMat = Build.TiledMat(wall, Build.Wallpaper, new Vector2(L / 2, h / 2));
        Build.Box("Wall L", t, new Vector3(-w / 2 - WallT / 2, h / 2, L / 2), new Vector3(WallT, h, L), sideMat);
        Build.Box("Wall R", t, new Vector3(w / 2 + WallT / 2, h / 2, L / 2), new Vector3(WallT, h, L), sideMat);
        var trim = Build.Mat(new Color(0.25f, 0.22f, 0.2f));
        Build.Box("Baseboard L", t, new Vector3(-w / 2 + 0.01f, 0.06f, L / 2), new Vector3(0.03f, 0.12f, L), trim, false);
        Build.Box("Baseboard R", t, new Vector3(w / 2 - 0.01f, 0.06f, L / 2), new Vector3(0.03f, 0.12f, L), trim, false);

        r.exitDoor = WallWithDoor(t, L, r.exitX, SharedWallWidth, SharedWallHeight, wall, r.index + 1, null, d);

        bool anomaly = r.index > 3 && Random.value < GameConfig.AnomalyChance;
        string anomalyKind = anomaly ? PickAnomaly() : null;
        bool redRoom = anomalyKind == "red";

        CeilingLights(r, t, redRoom);
        Furnish(r, t, anomalyKind);
    }

    // A wall across the whole corridor at local z, with a doorway at doorX.
    // Returns the door (number > 0 shows a number plate above it).
    public static Door WallWithDoor(Transform parent, float z, float doorX, float width, float height, Color wallColor,
                                    int number, string label, float brightness, Texture tex = null)
    {
        float half = width / 2f;
        float leftW = (doorX - DoorW / 2) + half;
        float rightW = half - (doorX + DoorW / 2);
        var m = Build.TiledMat(wallColor, tex ? tex : Build.Wallpaper, new Vector2(width / 4, height / 2));
        Build.Box("Wall Left Part", parent, new Vector3(-half + leftW / 2, height / 2, z), new Vector3(leftW, height, WallT), m);
        Build.Box("Wall Right Part", parent, new Vector3(half - rightW / 2, height / 2, z), new Vector3(rightW, height, WallT), m);
        Build.Box("Wall Over Door", parent, new Vector3(doorX, (DoorH + height) / 2, z), new Vector3(DoorW, height - DoorH, WallT), m);

        var frame = Build.Mat(new Color(0.85f, 0.84f, 0.8f), null, 0.3f);
        Build.Box("Frame L", parent, new Vector3(doorX - DoorW / 2 - 0.04f, DoorH / 2, z), new Vector3(0.08f, DoorH, WallT + 0.06f), frame, false);
        Build.Box("Frame R", parent, new Vector3(doorX + DoorW / 2 + 0.04f, DoorH / 2, z), new Vector3(0.08f, DoorH, WallT + 0.06f), frame, false);
        Build.Box("Frame Top", parent, new Vector3(doorX, DoorH + 0.04f, z), new Vector3(DoorW + 0.16f, 0.08f, WallT + 0.06f), frame, false);

        var door = MakeDoor(parent, new Vector3(doorX - DoorW / 2, 0, z), number);

        // Sign over the door.
        string sign = label ?? number.ToString("0000");
        float b = Mathf.Lerp(0.35f, 1f, brightness);
        Build.Box("Sign", parent, new Vector3(doorX, DoorH + 0.4f, z - WallT / 2 - 0.02f), new Vector3(0.85f, 0.32f, 0.04f),
            Build.Mat(new Color(0.12f, 0.1f, 0.09f)), false);
        Build.Text(parent, sign, new Vector3(doorX, DoorH + 0.4f, z - WallT / 2 - 0.045f), 0, label != null ? 0.12f : 0.22f,
            new Color(1f * b, 0.9f * b, 0.7f * b, 1f));
        return door;
    }

    static Door MakeDoor(Transform parent, Vector3 hingePos, int number)
    {
        var hinge = Build.Group("Door " + number, parent, hingePos);
        var door = hinge.gameObject.AddComponent<Door>();
        door.number = number;
        var wood = Build.Mat(new Color(0.55f, 0.4f, 0.28f), Build.Wood, 0.25f);
        Build.Box("Panel", hinge, new Vector3(DoorW / 2, DoorH / 2, 0), new Vector3(DoorW - 0.02f, DoorH - 0.01f, 0.06f), wood);
        var brass = Build.Mat(new Color(0.75f, 0.62f, 0.3f), null, 0.7f);
        Build.Ball("Knob", hinge, new Vector3(DoorW - 0.14f, 1.0f, -0.06f), Vector3.one * 0.07f, brass);
        Build.Ball("Knob", hinge, new Vector3(DoorW - 0.14f, 1.0f, 0.06f), Vector3.one * 0.07f, brass);
        return door;
    }

    // ================================================================== lights

    void CeilingLights(RoomInfo r, Transform t, bool red)
    {
        float L = r.z1 - r.z0, d = r.darkness;
        int nx = Mathf.Max(1, Mathf.RoundToInt(r.w / 4.5f));
        int nz = Mathf.Max(1, Mathf.RoundToInt(L / 4.5f));
        Color lc = red ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.96f, 0.84f);
        var onMat = Build.Mat(Color.white, null, 0.1f, lc * Mathf.Lerp(0.6f, 1.6f, d));
        var offMat = Build.Mat(new Color(0.55f, 0.55f, 0.52f));
        float deadChance = 0.05f + (1f - d) * 0.9f;
        for (int ix = 0; ix < nx; ix++)
            for (int iz = 0; iz < nz; iz++)
            {
                float x = -r.w / 2 + r.w * (ix + 0.5f) / nx;
                float z = L * (iz + 0.5f) / nz;
                bool dead = Random.value < deadChance;
                var panel = Build.Box("Ceiling Light", t, new Vector3(x, r.h - 0.02f, z), new Vector3(1.2f, 0.04f, 0.6f),
                    dead ? offMat : onMat, false);
                if (dead) continue;
                var l = Build.PointLight(t, new Vector3(x, r.h - 0.3f, z), lc, 1.5f * Mathf.Lerp(0.45f, 1f, d), 7.5f);
                var f = l.gameObject.AddComponent<FlickerLight>();
                f.lamp = l; f.baseIntensity = l.intensity;
                f.panel = panel.GetComponent<Renderer>(); f.onMat = onMat; f.offMat = offMat;
                f.flickery = Random.value < 0.12f + 0.3f * (1f - d);
            }
    }

    static FlickerLight FloorLamp(Transform parent, Vector3 pos)
    {
        var g = Build.Group("Floor Lamp", parent, pos);
        var dark = Build.Mat(new Color(0.15f, 0.14f, 0.13f), null, 0.4f);
        Build.Cyl("Base", g, new Vector3(0, 0.02f, 0), 0.35f, 0.04f, dark);
        Build.Cyl("Pole", g, new Vector3(0, 0.8f, 0), 0.04f, 1.6f, dark, false);
        var shadeOn = Build.Mat(new Color(0.95f, 0.85f, 0.65f), null, 0.1f, new Color(1f, 0.7f, 0.4f) * 0.9f);
        var shade = Build.Cyl("Shade", g, new Vector3(0, 1.62f, 0), 0.45f, 0.32f, shadeOn, false);
        var l = Build.PointLight(g, new Vector3(0, 1.45f, 0), new Color(1f, 0.72f, 0.45f), 1.4f, 6f);
        var f = l.gameObject.AddComponent<FlickerLight>();
        f.lamp = l; f.baseIntensity = l.intensity; f.isLamp = true;
        f.panel = shade.GetComponent<Renderer>(); f.onMat = shadeOn; f.offMat = Build.Mat(new Color(0.5f, 0.45f, 0.35f));
        f.flickery = Random.value < 0.15f;
        return f;
    }

    // ================================================================== furniture placement

    struct Slot { public Vector3 pos; public float yaw; public bool left; }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }

    void Furnish(RoomInfo r, Transform t, string anomaly)
    {
        float L = r.z1 - r.z0, w = r.w, d = r.darkness;

        // Wall slots (things against the side walls). Items face into the room (+Z local of the item).
        var slots = new List<Slot>();
        for (float z = 1.5f; z < L - 1.3f; z += 1.15f)
        {
            slots.Add(new Slot { pos = new Vector3(-w / 2, 0, z), yaw = 90f, left = true });
            slots.Add(new Slot { pos = new Vector3(w / 2, 0, z), yaw = -90f, left = false });
        }
        Shuffle(slots);
        int si = 0;
        System.Func<Slot?> take = () => si < slots.Count ? slots[si++] : (Slot?)null;

        // Interior spots, kept away from the straight walking line between the two doors.
        Vector2 a = new Vector2(r.entryX, 0), b = new Vector2(r.exitX, L);
        var spots = new List<Vector3>();
        for (float x = -w / 2 + 1.7f; x <= w / 2 - 1.7f; x += 2.3f)
            for (float z = 2f; z <= L - 2f; z += 2.5f)
                if (DistToSegment(new Vector2(x, z), a, b) > 1.7f)
                    spots.Add(new Vector3(x + Random.Range(-0.2f, 0.2f), 0, z + Random.Range(-0.2f, 0.2f)));
        Shuffle(spots);

        // Anomaly: everything gets built into a group we can flip/tilt afterwards.
        Transform furn = Build.Group("Furniture", t, Vector3.zero);

        // --- Hiding lockers: always at least one, hallways get more.
        int hide = r.kind == "hallway" ? Random.Range(2, 4) : Random.Range(1, 3);
        if (r.index >= GameConfig.FirstMonsterRoom - 2) hide++;
        for (int i = 0; i < hide; i++) { var s = take(); if (s.HasValue) HideLockerAt(t, s.Value); }

        // --- Storage cabinets (batteries!). More of them the darker it gets.
        int cabinets = Random.Range(0, 2) + (Random.value < 0.5f * (1f - d) + 0.2f ? 1 : 0);
        if (r.kind == "storage") cabinets += 2;
        for (int i = 0; i < cabinets; i++) { var s = take(); if (s.HasValue) Cabinet(furn, s.Value, d); }

        // --- Lamps (light when your flashlight is dead).
        if (Random.value < 0.28f + 0.4f * (1f - d)) { var s = take(); if (s.HasValue) FloorLamp(t, Inset(s.Value, 0.5f)); }

        // --- Kind-specific stuff
        switch (r.kind)
        {
            case "office":
                foreach (var p in spots) Desk(furn, p, Random.value < 0.5f ? 0 : 180, d, anomaly == "names");
                for (int i = 0; i < 2; i++) { var s = take(); if (s.HasValue) Plant(furn, Inset(s.Value, 0.4f)); }
                break;
            case "hallway":
                for (int i = 0; i < 3; i++) { var s = take(); if (s.HasValue) { if (Random.value < 0.5f) Plant(furn, Inset(s.Value, 0.4f)); else WaterCooler(furn, s.Value); } }
                break;
            case "storage":
                for (int i = 0; i < 4; i++) { var s = take(); if (s.HasValue) Shelf(furn, s.Value); }
                foreach (var p in spots) if (Random.value < 0.6f) Boxes(furn, p);
                break;
            case "breakroom":
                { var s = take(); if (s.HasValue) VendingMachine(t, s.Value, d); }
                { var s = take(); if (s.HasValue) WaterCooler(furn, s.Value); }
                { var s = take(); if (s.HasValue) Couch(furn, s.Value); }
                for (int i = 0; i < Mathf.Min(2, spots.Count); i++) TableWithChairs(furn, spots[i]);
                break;
            case "conference":
                foreach (var p in spots) ConferenceTable(furn, p);
                break;
            case "empty":
                if (spots.Count > 0 && Random.value < 0.5f) Chair(furn, spots[0], Random.Range(0, 360));
                break;
        }

        // --- Posters and name tags on the walls
        int posters = Random.Range(0, 3);
        for (int i = 0; i < posters; i++)
        {
            var s = take(); if (!s.HasValue) break;
            bool odd = Random.value < 0.08f + 0.25f * (1f - d);
            Poster(t, s.Value, odd ? OddPosters[Random.Range(0, OddPosters.Length)] : Posters[Random.Range(0, Posters.Length)], r.h, d);
        }
        int tags = Random.Range(1, 4);
        for (int i = 0; i < tags; i++)
        {
            var s = take(); if (!s.HasValue) break;
            WallNameTag(t, s.Value, PickName(d, anomaly == "names"), d);
        }

        // --- Anomalies
        switch (anomaly)
        {
            case "upside":   // all the furniture is on the ceiling
                // Flipping 180 degrees around X maps (x, y, z) to (x, h - y, L - z): still inside the room.
                furn.localPosition = new Vector3(0, r.h, L);
                furn.localRotation = Quaternion.Euler(180, 0, 0);
                break;
            case "tilted":   // every piece of furniture is a little crooked
                foreach (Transform child in furn)
                    child.localRotation *= Quaternion.Euler(0, Random.Range(-35f, 35f), Random.Range(-7f, 7f));
                break;
            case "giantchair":
                if (spots.Count > 0) { var g = Chair(t, spots[0], Random.Range(0, 360)); g.localScale = Vector3.one * 2.6f; }
                break;
            case "chairtower":
                if (spots.Count > 0)
                    for (int i = 0; i * 0.42f + 1.1f < r.h; i++)
                        Chair(t, spots[0] + Vector3.up * (i * 0.42f), i * 37f);
                break;
            case "painteddoor":
                {
                    var s = take();
                    if (s.HasValue) PaintedDoor(t, s.Value);
                }
                break;
            case "coworker":
                {
                    var s = take();
                    if (s.HasValue) Coworker(t, Inset(s.Value, 0.6f));
                }
                break;
            case "clock":
                WallClock(t, r, "13:61");
                break;
        }
        if (anomaly == null && Random.value < 0.3f) WallClock(t, r, Random.Range(1, 13) + ":" + Random.Range(0, 60).ToString("00"));
    }

    // Used by the lobby to reuse room furniture.
    public static void WallItem(string what, Transform parent, float w, bool left, float z, string text = null)
    {
        var s = new Slot { pos = new Vector3(left ? -w / 2 : w / 2, 0, z), yaw = left ? 90f : -90f, left = left };
        switch (what)
        {
            case "couch": Couch(parent, s); break;
            case "vending": VendingMachine(parent, s, 1f); break;
            case "cooler": WaterCooler(parent, s); break;
            case "plant": Plant(parent, Inset(s, 0.4f)); break;
            case "lamp": FloorLamp(parent, Inset(s, 0.5f)); break;
            case "locker": HideLockerAt(parent, s); break;
            case "shelf": Shelf(parent, s); break;
            case "poster": Poster(parent, s, text, 3.6f, 1f); break;
            case "nametag": WallNameTag(parent, s, text, 1f); break;
        }
    }

    string PickAnomaly()
    {
        string[] all = { "upside", "tilted", "giantchair", "chairtower", "painteddoor", "coworker", "names", "red", "clock" };
        return all[Random.Range(0, all.Length)];
    }

    static string PickName(float d, bool allYou)
    {
        if (allYou) return "YOU";
        if (Random.value < 0.04f + 0.18f * (1f - d)) return OddNames[Random.Range(0, OddNames.Length)];
        return Names[Random.Range(0, Names.Length)];
    }

    static Vector3 Inset(Slot s, float amount) => s.pos + new Vector3(s.left ? amount : -amount, 0, 0);

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // ================================================================== furniture pieces
    // Every piece is built "facing +Z" around its own origin, then rotated by yaw.

    static Transform Against(Transform parent, Slot s, float depth, string name)
    {
        return Build.Group(name, parent, Inset(s, depth / 2 + 0.02f), s.yaw);
    }

    static void HideLockerAt(Transform parent, Slot s)
    {
        var g = Against(parent, s, 0.72f, "Hiding Locker");
        var locker = g.gameObject.AddComponent<HideLocker>();
        Color c = Color.Lerp(new Color(0.35f, 0.42f, 0.48f), new Color(0.45f, 0.45f, 0.42f), Random.value);
        var metal = Build.Mat(c, Build.Noise, 0.45f);
        var inside = Build.Mat(c * 0.5f);
        Build.Box("Back", g, new Vector3(0, 1.05f, -0.34f), new Vector3(0.9f, 2.1f, 0.04f), inside);
        Build.Box("Side", g, new Vector3(-0.43f, 1.05f, 0), new Vector3(0.04f, 2.1f, 0.72f), metal);
        Build.Box("Side", g, new Vector3(0.43f, 1.05f, 0), new Vector3(0.04f, 2.1f, 0.72f), metal);
        Build.Box("Top", g, new Vector3(0, 2.1f, 0), new Vector3(0.9f, 0.04f, 0.72f), metal);
        Build.Box("Bottom", g, new Vector3(0, 0.02f, 0), new Vector3(0.9f, 0.04f, 0.72f), metal, false);

        // Door with slats at eye level, so you can peek out while hiding.
        var hinge = Build.Group("Locker Door", g, new Vector3(-0.45f, 0, 0.36f));
        locker.doorHinge = hinge;
        Build.Box("Door Low", hinge, new Vector3(0.45f, 0.72f, 0), new Vector3(0.9f, 1.44f, 0.03f), metal);
        Build.Box("Door High", hinge, new Vector3(0.45f, 1.97f, 0), new Vector3(0.9f, 0.26f, 0.03f), metal);
        for (int i = 0; i < 4; i++)
            Build.Box("Slat", hinge, new Vector3(0.45f, 1.49f + i * 0.09f, 0), new Vector3(0.9f, 0.035f, 0.03f), metal);
        Build.Box("Handle", hinge, new Vector3(0.8f, 1.1f, 0.03f), new Vector3(0.03f, 0.18f, 0.03f), Build.Mat(new Color(0.2f, 0.2f, 0.2f)), false);
    }

    static void Cabinet(Transform parent, Slot s, float d)
    {
        var g = Against(parent, s, 0.6f, "Storage Cabinet");
        var cab = g.gameObject.AddComponent<StorageLocker>();
        float roll = Random.value;
        float batteryChance = 0.35f + 0.3f * (1f - d);
        if (roll < batteryChance) cab.loot = StorageLocker.Loot.Battery;
        else if (roll < batteryChance + 0.2f) { cab.loot = StorageLocker.Loot.Tokens; cab.tokenAmount = Random.Range(1, 4); }
        else cab.loot = StorageLocker.Loot.Nothing;

        Color c = Color.Lerp(new Color(0.45f, 0.47f, 0.45f), new Color(0.5f, 0.45f, 0.35f), Random.value);
        var metal = Build.Mat(c, Build.Noise, 0.4f);
        Build.Box("Body", g, new Vector3(0, 0.55f, -0.02f), new Vector3(0.55f, 1.1f, 0.56f), metal);
        var drawer = Build.Group("Drawer", g, new Vector3(0, 0.78f, 0.27f));
        cab.drawer = drawer;
        Build.Box("Drawer Front", drawer, Vector3.zero, new Vector3(0.5f, 0.3f, 0.04f), metal);
        Build.Box("Drawer Handle", drawer, new Vector3(0, 0.05f, 0.03f), new Vector3(0.16f, 0.025f, 0.03f), Build.Mat(new Color(0.2f, 0.2f, 0.2f)), false);
        Build.Box("Lower Drawer", g, new Vector3(0, 0.38f, 0.27f), new Vector3(0.5f, 0.36f, 0.03f), metal, false);
        Build.Box("Label", g, new Vector3(0, 0.88f, 0.295f), new Vector3(0.12f, 0.05f, 0.01f), Build.Mat(new Color(0.9f, 0.88f, 0.8f)), false);
    }

    static void Desk(Transform parent, Vector3 pos, float yaw, float d, bool allYou)
    {
        var g = Build.Group("Desk", parent, pos, yaw);
        var top = Build.Mat(new Color(0.6f, 0.5f, 0.38f), Build.Wood, 0.3f);
        var legs = Build.Mat(new Color(0.2f, 0.2f, 0.2f), null, 0.5f);
        Build.Box("Top", g, new Vector3(0, 0.74f, 0), new Vector3(1.4f, 0.05f, 0.7f), top);
        foreach (var lx in new[] { -0.65f, 0.65f })
            Build.Box("Leg Panel", g, new Vector3(lx, 0.36f, 0), new Vector3(0.04f, 0.72f, 0.65f), legs);
        Build.Box("Modesty", g, new Vector3(0, 0.45f, -0.32f), new Vector3(1.3f, 0.5f, 0.03f), legs, false);

        // Monitor (sometimes still glowing)
        var plastic = Build.Mat(new Color(0.75f, 0.73f, 0.68f), null, 0.3f);
        Build.Box("Monitor", g, new Vector3(0, 1.0f, -0.12f), new Vector3(0.5f, 0.38f, 0.32f), plastic, false);
        bool glow = Random.value < 0.15f + 0.3f * d;
        var screen = glow ? Build.Mat(Color.black, null, 0.8f, new Color(0.2f, 0.45f, 0.55f) * 0.8f) : Build.Mat(new Color(0.05f, 0.06f, 0.06f), null, 0.9f);
        Build.Box("Screen", g, new Vector3(0, 1.01f, 0.045f), new Vector3(0.42f, 0.3f, 0.01f), screen, false);
        Build.Box("Keyboard", g, new Vector3(0, 0.775f, 0.17f), new Vector3(0.45f, 0.02f, 0.15f), plastic, false);
        if (Random.value < 0.4f) Build.Box("Papers", g, new Vector3(0.45f, 0.775f, 0.05f), new Vector3(0.22f, 0.02f, 0.3f), Build.Mat(new Color(0.92f, 0.92f, 0.88f)), false);
        if (Random.value < 0.3f) Build.Cyl("Mug", g, new Vector3(-0.5f, 0.82f, 0.1f), 0.08f, 0.1f, Build.Mat(new Color(Random.value, Random.value, Random.value)), false);

        Chair(g, new Vector3(Random.Range(-0.2f, 0.2f), 0, 0.75f), 180 + Random.Range(-30f, 30f));

        // Name tag on the front of the desk (the side away from the chair).
        Build.NameTag(g, new Vector3(Random.Range(-0.3f, 0.3f), 0.55f, -0.345f), 0, PickName(d, allYou), Mathf.Lerp(0.4f, 1f, d));
    }

    static Transform Chair(Transform parent, Vector3 pos, float yaw)
    {
        var g = Build.Group("Chair", parent, pos, yaw);
        var fabric = Build.Mat(new Color(0.2f, 0.25f, 0.35f), Build.Carpet, 0.1f);
        var metal = Build.Mat(new Color(0.15f, 0.15f, 0.15f), null, 0.6f);
        Build.Box("Seat", g, new Vector3(0, 0.47f, 0), new Vector3(0.48f, 0.08f, 0.46f), fabric);
        Build.Box("Back", g, new Vector3(0, 0.82f, -0.22f), new Vector3(0.46f, 0.55f, 0.06f), fabric, false);
        Build.Cyl("Pole", g, new Vector3(0, 0.24f, 0), 0.05f, 0.42f, metal, false);
        Build.Box("Base", g, new Vector3(0, 0.03f, 0), new Vector3(0.55f, 0.04f, 0.08f), metal, false);
        Build.Box("Base", g, new Vector3(0, 0.03f, 0), new Vector3(0.08f, 0.04f, 0.55f), metal, false);
        return g;
    }

    static void Plant(Transform parent, Vector3 pos)
    {
        var g = Build.Group("Plant", parent, pos);
        Build.Cyl("Pot", g, new Vector3(0, 0.22f, 0), 0.4f, 0.44f, Build.Mat(new Color(0.5f, 0.32f, 0.22f)));
        var leaf = Build.Mat(new Color(0.2f, 0.32f, 0.18f), Build.Noise, 0.2f);
        for (int i = 0; i < 4; i++)
            Build.Ball("Leaves", g, new Vector3(Random.Range(-0.15f, 0.15f), 0.65f + i * 0.2f, Random.Range(-0.15f, 0.15f)),
                Vector3.one * Random.Range(0.3f, 0.45f), leaf);
    }

    static void WaterCooler(Transform parent, Slot s)
    {
        var g = Against(parent, s, 0.4f, "Water Cooler");
        Build.Box("Body", g, new Vector3(0, 0.5f, 0), new Vector3(0.35f, 1f, 0.35f), Build.Mat(new Color(0.85f, 0.85f, 0.82f)));
        Build.Cyl("Bottle", g, new Vector3(0, 1.22f, 0), 0.3f, 0.44f, Build.Mat(new Color(0.35f, 0.55f, 0.8f), null, 0.9f), false);
    }

    static void Shelf(Transform parent, Slot s)
    {
        var g = Against(parent, s, 0.5f, "Shelf");
        var metal = Build.Mat(new Color(0.4f, 0.4f, 0.42f), null, 0.4f);
        Build.Box("Upright", g, new Vector3(-0.52f, 1.1f, 0), new Vector3(0.04f, 2.2f, 0.5f), metal);
        Build.Box("Upright", g, new Vector3(0.52f, 1.1f, 0), new Vector3(0.04f, 2.2f, 0.5f), metal);
        var cardboard = Build.Mat(new Color(0.6f, 0.45f, 0.3f), Build.Noise, 0.05f);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.15f + i * 0.6f;
            Build.Box("Shelf", g, new Vector3(0, y, 0), new Vector3(1.04f, 0.03f, 0.5f), metal);
            if (i < 3 && Random.value < 0.8f)
                Build.Box("Box", g, new Vector3(Random.Range(-0.25f, 0.25f), y + 0.2f, 0), new Vector3(Random.Range(0.3f, 0.5f), 0.36f, 0.38f), cardboard, false);
        }
    }

    static void Boxes(Transform parent, Vector3 pos)
    {
        var g = Build.Group("Boxes", parent, pos, Random.Range(0, 360));
        var cardboard = Build.Mat(new Color(0.6f, 0.45f, 0.3f), Build.Noise, 0.05f);
        int n = Random.Range(1, 4);
        for (int i = 0; i < n; i++)
            Build.Box("Box", g, new Vector3(Random.Range(-0.1f, 0.1f), 0.25f + i * 0.5f, Random.Range(-0.1f, 0.1f)), new Vector3(0.6f, 0.5f, 0.5f), cardboard);
    }

    static void VendingMachine(Transform parent, Slot s, float d)
    {
        var g = Against(parent, s, 0.8f, "Vending Machine");
        Build.Box("Body", g, new Vector3(0, 0.95f, 0), new Vector3(0.95f, 1.9f, 0.8f), Build.Mat(new Color(0.6f, 0.1f, 0.1f), null, 0.5f));
        bool on = Random.value < 0.4f + 0.6f * d;
        var front = on ? Build.Mat(Color.black, null, 0.8f, new Color(0.7f, 0.8f, 1f) * 0.9f) : Build.Mat(new Color(0.08f, 0.08f, 0.1f), null, 0.9f);
        Build.Box("Window", g, new Vector3(-0.1f, 1.15f, 0.405f), new Vector3(0.6f, 1.2f, 0.01f), front, false);
        if (on) Build.PointLight(g, new Vector3(0, 1.1f, 0.8f), new Color(0.7f, 0.8f, 1f), 0.5f, 3f);
    }

    static void Couch(Transform parent, Slot s)
    {
        var g = Against(parent, s, 0.85f, "Couch");
        var fabric = Build.Mat(new Color(0.35f, 0.38f, 0.3f), Build.Carpet, 0.05f);
        Build.Box("Seat", g, new Vector3(0, 0.25f, 0.05f), new Vector3(1.0f, 0.4f, 0.75f), fabric);
        Build.Box("Back", g, new Vector3(0, 0.65f, -0.32f), new Vector3(1.0f, 0.6f, 0.2f), fabric);
    }

    static void TableWithChairs(Transform parent, Vector3 pos)
    {
        var g = Build.Group("Table", parent, pos, Random.Range(0, 90));
        var top = Build.Mat(new Color(0.85f, 0.83f, 0.78f), null, 0.4f);
        Build.Cyl("Top", g, new Vector3(0, 0.74f, 0), 1.0f, 0.04f, top);
        Build.Cyl("Leg", g, new Vector3(0, 0.37f, 0), 0.08f, 0.72f, Build.Mat(new Color(0.2f, 0.2f, 0.2f)), false);
        for (int i = 0; i < 3; i++)
        {
            float ang = i * 120f + Random.Range(-20f, 20f);
            Vector3 p = Quaternion.Euler(0, ang, 0) * new Vector3(0, 0, 0.8f);
            Chair(g, p, ang + 180f);
        }
    }

    static void ConferenceTable(Transform parent, Vector3 pos)
    {
        var g = Build.Group("Conference Table", parent, pos);
        var top = Build.Mat(new Color(0.35f, 0.24f, 0.17f), Build.Wood, 0.5f);
        Build.Box("Top", g, new Vector3(0, 0.74f, 0), new Vector3(2.0f, 0.06f, 1.1f), top);
        Build.Box("Base", g, new Vector3(0, 0.36f, 0), new Vector3(1.4f, 0.72f, 0.5f), top);
        Chair(g, new Vector3(-0.5f, 0, 0.8f), 180);
        Chair(g, new Vector3(0.5f, 0, 0.8f), 180);
        Chair(g, new Vector3(-0.5f, 0, -0.8f), 0);
        Chair(g, new Vector3(0.5f, 0, -0.8f), 0);
    }

    static void Poster(Transform parent, Slot s, string text, float h, float d)
    {
        var g = Build.Group("Poster", parent, Inset(s, 0.012f) + Vector3.up * Random.Range(1.4f, Mathf.Min(1.8f, h - 0.7f)), s.yaw);
        Color paper = Color.Lerp(new Color(0.9f, 0.88f, 0.8f), new Color(0.75f, 0.82f, 0.9f), Random.value);
        Build.Box("Paper", g, Vector3.zero, new Vector3(0.7f, 0.5f, 0.01f), Build.Mat(paper), false);
        // Poster faces +Z (into the room), so text needs yaw 180 to face the viewer.
        Build.Text(g, text, new Vector3(0, 0, 0.008f), 180, 0.09f, new Color(0.1f, 0.1f, 0.15f, 1) * Mathf.Lerp(0.6f, 1f, d));
    }

    static void WallNameTag(Transform parent, Slot s, string name, float d)
    {
        // Build.NameTag faces -Z of its yaw, the room is on +Z of the slot, so flip it.
        Build.NameTag(parent, Inset(s, 0.012f) + Vector3.up * Random.Range(1.1f, 1.7f), s.yaw + 180f, name, Mathf.Lerp(0.4f, 1f, d));
    }

    static void WallClock(Transform parent, RoomInfo r, string time)
    {
        float L = r.z1 - r.z0;
        float x = r.exitX > 0 ? r.exitX - 2f : r.exitX + 2f;
        if (Mathf.Abs(x) > r.w / 2 - 0.4f) return;
        var g = Build.Group("Clock", parent, new Vector3(x, 2.3f, L - WallT / 2 - 0.03f));
        var face = Build.Prim(PrimitiveType.Cylinder, "Face", g, Vector3.zero, new Vector3(0.4f, 0.01f, 0.4f), Build.Mat(new Color(0.92f, 0.92f, 0.9f)), false);
        face.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Build.Text(g, time, new Vector3(0, 0, -0.02f), 0, 0.1f, new Color(0.1f, 0.1f, 0.1f, 1));
    }

    static void PaintedDoor(Transform parent, Slot s)
    {
        var g = Build.Group("Painted Door", parent, Inset(s, 0.015f), s.yaw);
        var door = g.gameObject.AddComponent<Door>();
        door.painted = true;
        var paint = Build.Mat(new Color(0.5f, 0.38f, 0.27f), Build.Wood, 0.05f);
        Build.Box("Painted Panel", g, new Vector3(0, DoorH / 2, 0), new Vector3(DoorW, DoorH, 0.02f), paint);
        Build.Ball("Painted Knob", g, new Vector3(DoorW / 2 - 0.15f, 1f, 0.015f), new Vector3(0.07f, 0.07f, 0.01f), Build.Mat(new Color(0.7f, 0.6f, 0.3f)));
        Build.Text(g, "????", new Vector3(0, DoorH + 0.35f, 0.015f), 180, 0.2f, new Color(0.6f, 0.55f, 0.45f, 1));
    }

    // A flat cut-out "coworker" that always turns to face you. Harmless. Probably.
    static void Coworker(Transform parent, Vector3 pos)
    {
        var g = Build.Group("Coworker", parent, pos);
        var b = Build.Group("Cutout", g, Vector3.zero);
        b.gameObject.AddComponent<Billboard>();
        var suit = Build.Mat(new Color(0.12f, 0.12f, 0.14f));
        var skin = Build.Mat(new Color(0.85f, 0.75f, 0.65f));
        Build.Box("Body", b, new Vector3(0, 0.95f, 0), new Vector3(0.5f, 1.1f, 0.02f), suit, false);
        Build.Box("Head", b, new Vector3(0, 1.68f, 0), new Vector3(0.28f, 0.34f, 0.02f), skin, false);
        Build.Box("Leg", b, new Vector3(-0.12f, 0.2f, 0), new Vector3(0.16f, 0.4f, 0.02f), suit, false);
        Build.Box("Leg", b, new Vector3(0.12f, 0.2f, 0), new Vector3(0.16f, 0.4f, 0.02f), suit, false);
        Build.NameTag(b, new Vector3(0.1f, 1.3f, -0.02f), 0, "ME", 1f);
    }
}
