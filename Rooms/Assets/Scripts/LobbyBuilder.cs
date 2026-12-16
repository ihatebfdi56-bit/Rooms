using UnityEngine;

// Builds the start of the game:
//   Lobby (z -42..-30)  ->  foggy Courtyard (z -30..0)  ->  door 0001 into the rooms (z 0+)
public static class LobbyBuilder
{
    public const float LobbyStartZ = -42f, CourtyardStartZ = -30f;
    public static readonly Vector3 SpawnPoint = new Vector3(0, 0.05f, -38.5f);

    public static Door Create(Transform worldRoot)
    {
        BuildLobby(worldRoot);
        return BuildCourtyard(worldRoot);
    }

    // ------------------------------------------------------------------ lobby

    static void BuildLobby(Transform worldRoot)
    {
        const float w = 14f, L = 12f, h = 3.6f;
        var t = Build.Group("Lobby", worldRoot, new Vector3(0, 0, LobbyStartZ));
        Color wall = new Color(0.78f, 0.72f, 0.6f);

        Build.Box("Floor", t, new Vector3(0, -0.05f, L / 2), new Vector3(w, 0.1f, L),
            Build.TiledMat(new Color(0.45f, 0.2f, 0.18f), Build.Carpet, new Vector2(w / 2, L / 2)));
        Build.Box("Ceiling", t, new Vector3(0, h + 0.05f, L / 2), new Vector3(w, 0.1f, L),
            Build.TiledMat(new Color(0.85f, 0.84f, 0.8f), Build.CeilingTile, new Vector2(w / 1.2f, L / 1.2f)));
        var wm = Build.TiledMat(wall, Build.Wallpaper, new Vector2(L / 2, h / 2));
        Build.Box("Wall L", t, new Vector3(-w / 2 - 0.1f, h / 2, L / 2), new Vector3(0.2f, h, L), wm);
        Build.Box("Wall R", t, new Vector3(w / 2 + 0.1f, h / 2, L / 2), new Vector3(0.2f, h, L), wm);
        Build.Box("Wall Back", t, new Vector3(0, h / 2, -0.1f), new Vector3(w + 0.4f, h, 0.2f),
            Build.TiledMat(wall, Build.Wallpaper, new Vector2(w / 2, h / 2)));

        // Front wall = building facade, door out to the courtyard.
        WorldGen.WallWithDoor(t, L, 0f, 40f, 6.5f, new Color(0.5f, 0.42f, 0.38f), 0, "COURTYARD", 1f, Build.Brick);

        // Steady, friendly lights.
        var onMat = Build.Mat(Color.white, null, 0.1f, new Color(1f, 0.95f, 0.85f) * 1.6f);
        foreach (var x in new[] { -3.5f, 3.5f })
            foreach (var z in new[] { 3f, 9f })
            {
                Build.Box("Ceiling Light", t, new Vector3(x, h - 0.02f, z), new Vector3(1.2f, 0.04f, 0.6f), onMat, false);
                Build.PointLight(t, new Vector3(x, h - 0.3f, z), new Color(1f, 0.93f, 0.8f), 1.6f, 9f);
            }

        // Title on the back wall (faces +Z, so text yaw 180).
        Build.Text(t, GameConfig.Title, new Vector3(0, 2.55f, 0.02f), 180, 0.5f, new Color(0.25f, 0.12f, 0.1f, 1));
        Build.Text(t, "EMPLOYEE LOBBY", new Vector3(0, 2.05f, 0.02f), 180, 0.18f, new Color(0.3f, 0.25f, 0.2f, 1));
        int best = SaveData.BestRoom;
        Build.Text(t, best > 0 ? "EMPLOYEE RECORD: ROOM " + best.ToString("0000") : "EMPLOYEE RECORD: NONE YET",
            new Vector3(0, 1.6f, 0.02f), 180, 0.13f, new Color(0.3f, 0.25f, 0.2f, 1));
        Build.Text(t, "WASD move   SHIFT sprint   E use   F flashlight   R reload / shake",
            new Vector3(0, 1.25f, 0.02f), 180, 0.09f, new Color(0.35f, 0.3f, 0.25f, 1));

        // Shop counter + terminal against the left wall.
        var wood = Build.Mat(new Color(0.45f, 0.3f, 0.2f), Build.Wood, 0.35f);
        Build.Box("Counter", t, new Vector3(-5.6f, 0.52f, 6f), new Vector3(0.9f, 1.05f, 3.2f), wood);
        var term = Build.Group("Shop Terminal", t, new Vector3(-5.6f, 1.05f, 6f), 90);
        term.gameObject.AddComponent<ShopTerminal>();
        var plastic = Build.Mat(new Color(0.75f, 0.73f, 0.68f), null, 0.3f);
        Build.Box("Monitor", term, new Vector3(0, 0.3f, 0), new Vector3(0.7f, 0.5f, 0.4f), plastic);
        var screen = Build.Mat(Color.black, null, 0.8f, new Color(0.1f, 0.6f, 0.25f) * 1.2f);
        Build.Box("Screen", term, new Vector3(0, 0.31f, 0.205f), new Vector3(0.6f, 0.4f, 0.01f), screen, false);
        Build.Text(term, "SHOP", new Vector3(0, 0.33f, 0.215f), 180, 0.12f, new Color(0.7f, 1f, 0.75f, 1));
        Build.PointLight(term, new Vector3(0, 0.4f, 0.6f), new Color(0.3f, 1f, 0.5f), 0.6f, 3f);
        Build.Text(t, "SUPPLY SHOP", new Vector3(-w / 2 + 0.02f, 2.6f, 6f), -90, 0.3f, new Color(0.25f, 0.12f, 0.1f, 1));

        // Decoration.
        WorldGen.WallItem("couch", t, w, false, 3f);
        WorldGen.WallItem("vending", t, w, false, 5f);
        WorldGen.WallItem("plant", t, w, false, 6.4f);
        WorldGen.WallItem("cooler", t, w, false, 7.4f);
        WorldGen.WallItem("couch", t, w, false, 9.5f);
        WorldGen.WallItem("plant", t, w, true, 1.2f);
        WorldGen.WallItem("lamp", t, w, true, 3f);
        WorldGen.WallItem("locker", t, w, true, 9.5f);
        WorldGen.WallItem("plant", t, w, true, 10.8f);
        WorldGen.WallItem("poster", t, w, false, 4f, "HIDE IN\nLOCKERS");
        WorldGen.WallItem("poster", t, w, false, 8.5f, "BATTERIES ARE\nIN CABINETS");
        WorldGen.WallItem("nametag", t, w, true, 4.3f, "NEW HIRE");
    }

    // ------------------------------------------------------------------ courtyard

    static Door BuildCourtyard(Transform worldRoot)
    {
        const float L = 30f, half = 20f;
        var t = Build.Group("Courtyard", worldRoot, new Vector3(0, 0, CourtyardStartZ));

        Build.Box("Grass", t, new Vector3(0, -0.05f, L / 2), new Vector3(half * 2, 0.1f, L),
            Build.TiledMat(new Color(0.24f, 0.29f, 0.21f), Build.Grass, new Vector2(20, 15)));
        Build.Box("Path", t, new Vector3(0, 0.005f, L / 2), new Vector3(2.6f, 0.02f, L),
            Build.TiledMat(new Color(0.55f, 0.55f, 0.52f), Build.Concrete, new Vector2(1.3f, 15)), false);

        var brick = Build.TiledMat(new Color(0.45f, 0.38f, 0.34f), Build.Brick, new Vector2(15, 3.5f));
        Build.Box("Wall West", t, new Vector3(-half - 0.2f, 3.5f, L / 2), new Vector3(0.4f, 7f, L), brick);
        Build.Box("Wall East", t, new Vector3(half + 0.2f, 3.5f, L / 2), new Vector3(0.4f, 7f, L), brick);
        var hedge = Build.Mat(new Color(0.12f, 0.2f, 0.12f), Build.Noise, 0.1f);
        Build.Box("Hedge West", t, new Vector3(-half + 0.7f, 0.7f, L / 2), new Vector3(1.4f, 1.4f, L - 1f), hedge);
        Build.Box("Hedge East", t, new Vector3(half - 0.7f, 0.7f, L / 2), new Vector3(1.4f, 1.4f, L - 1f), hedge);

        // The office building, with door 0001.
        var firstDoor = WorldGen.WallWithDoor(t, L, 0f, half * 2, 9f, new Color(0.5f, 0.46f, 0.42f), 1, null, 1f, Build.Brick);
        Build.Text(t, "NORTH OFFICE BLOCK", new Vector3(0, 3.5f, L - 0.13f), 0, 0.35f, new Color(0.75f, 0.72f, 0.65f, 1));
        Windows(t, L - 0.11f, 0, true);
        Windows(t, 0.11f, 180, false);

        // Lamp posts along the path.
        int i = 0;
        foreach (var z in new[] { 4f, 10.5f, 17f, 23.5f })
        {
            float x = (i++ % 2 == 0) ? -2.2f : 2.2f;
            LampPost(t, new Vector3(x, 0, z), i == 3);
        }

        // Benches, trees, a dry fountain.
        Bench(t, new Vector3(-3.4f, 0, 7.5f), 90);
        Bench(t, new Vector3(3.4f, 0, 13.5f), -90);
        Bench(t, new Vector3(-3.4f, 0, 20f), 90);
        Bench(t, new Vector3(3.4f, 0, 26f), -90);
        Fountain(t, new Vector3(-9f, 0, 15f));
        Vector3[] trees = { new Vector3(-14, 0, 5), new Vector3(-6, 0, 24), new Vector3(-15, 0, 22), new Vector3(8, 0, 6),
                            new Vector3(13, 0, 15), new Vector3(7, 0, 23), new Vector3(16, 0, 27), new Vector3(-12, 0, 11) };
        foreach (var p in trees) DeadTree(t, p);

        return firstDoor;
    }

    static void Windows(Transform t, float z, float yaw, bool facade)
    {
        var lit = Build.Mat(Color.black, null, 0.9f, new Color(1f, 0.85f, 0.5f) * 0.7f);
        var dark = Build.Mat(new Color(0.05f, 0.06f, 0.08f), null, 0.95f);
        float[] rows = facade ? new[] { 4.6f, 7f } : new[] { 4.6f };
        foreach (float y in rows)
            for (float x = -18f; x <= 18f; x += 3f)
            {
                if (Mathf.Abs(x) < 2.5f) continue;
                var g = Build.Box("Window", t, new Vector3(x, y, z), new Vector3(1.4f, 1.3f, 0.02f), Random.value < 0.2f ? lit : dark, false);
                g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            }
        if (facade)
            for (float x = -18f; x <= 18f; x += 3f)
            {
                if (Mathf.Abs(x) < 2.5f) continue;
                Build.Box("Window", t, new Vector3(x, 2.1f, z), new Vector3(1.4f, 1.3f, 0.02f), Random.value < 0.12f ? lit : dark, false);
            }
    }

    static void LampPost(Transform t, Vector3 pos, bool flickery)
    {
        var g = Build.Group("Lamp Post", t, pos);
        var iron = Build.Mat(new Color(0.1f, 0.1f, 0.11f), null, 0.5f);
        Build.Cyl("Pole", g, new Vector3(0, 1.8f, 0), 0.12f, 3.6f, iron);
        var glassOn = Build.Mat(Color.white, null, 0.2f, new Color(0.8f, 0.85f, 1f) * 1.5f);
        var head = Build.Box("Head", g, new Vector3(0, 3.7f, 0), new Vector3(0.35f, 0.35f, 0.35f), glassOn, false);
        var l = Build.PointLight(g, new Vector3(0, 3.4f, 0), new Color(0.75f, 0.82f, 1f), 2.6f, 11f);
        var f = l.gameObject.AddComponent<FlickerLight>();
        f.lamp = l; f.baseIntensity = l.intensity; f.isLamp = true; f.flickery = flickery;
        f.panel = head.GetComponent<Renderer>(); f.onMat = glassOn; f.offMat = Build.Mat(new Color(0.3f, 0.3f, 0.32f));
    }

    static void Bench(Transform t, Vector3 pos, float yaw)
    {
        var g = Build.Group("Bench", t, pos, yaw);
        var wood = Build.Mat(new Color(0.35f, 0.25f, 0.18f), Build.Wood, 0.2f);
        var iron = Build.Mat(new Color(0.1f, 0.1f, 0.1f));
        Build.Box("Seat", g, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.06f, 0.45f), wood);
        Build.Box("Back", g, new Vector3(0, 0.8f, -0.2f), new Vector3(1.6f, 0.4f, 0.05f), wood, false);
        Build.Box("Leg", g, new Vector3(-0.7f, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.4f), iron, false);
        Build.Box("Leg", g, new Vector3(0.7f, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.4f), iron, false);
    }

    static void Fountain(Transform t, Vector3 pos)
    {
        var g = Build.Group("Fountain", t, pos);
        var stone = Build.Mat(new Color(0.55f, 0.55f, 0.52f), Build.Concrete, 0.1f);
        Build.Cyl("Basin", g, new Vector3(0, 0.3f, 0), 3.4f, 0.6f, stone);
        Build.Cyl("Water", g, new Vector3(0, 0.32f, 0), 3.0f, 0.6f, Build.Mat(new Color(0.05f, 0.07f, 0.08f), null, 0.95f), false);
        Build.Cyl("Pillar", g, new Vector3(0, 1f, 0), 0.4f, 2f, stone);
        Build.Cyl("Bowl", g, new Vector3(0, 2f, 0), 1.2f, 0.2f, stone, false);
    }

    static void DeadTree(Transform t, Vector3 pos)
    {
        var g = Build.Group("Dead Tree", t, pos, Random.Range(0, 360));
        var bark = Build.Mat(new Color(0.16f, 0.13f, 0.11f), Build.Noise, 0.05f);
        float hgt = Random.Range(3.5f, 5.5f);
        Build.Cyl("Trunk", g, new Vector3(0, hgt / 2, 0), 0.35f, hgt, bark);
        int n = Random.Range(3, 6);
        for (int i = 0; i < n; i++)
        {
            float len = Random.Range(1.2f, 2.2f);
            var b = Build.Prim(PrimitiveType.Cylinder, "Branch", g, Vector3.zero, new Vector3(0.12f, len / 2, 0.12f), bark, false);
            Quaternion rot = Quaternion.Euler(0, i * (360f / n) + Random.Range(-20f, 20f), Random.Range(35f, 65f));
            b.transform.localRotation = rot;
            b.transform.localPosition = new Vector3(0, hgt * Random.Range(0.55f, 0.95f), 0) + rot * new Vector3(0, len / 2, 0);
        }
    }
}
