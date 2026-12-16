using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Helpers for building the world out of primitives at runtime:
// materials, procedural textures, boxes, 3D text and lights.
public static class Build
{
    static Material baseLit;
    static Shader unlitShader;
    static Font font;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static readonly List<Material> textMats = new List<Material>();

    public static Texture2D Carpet, Wallpaper, CeilingTile, Wood, Grass, Concrete, Brick, Noise;

    public static void Init()
    {
        if (baseLit != null) return;

        // Grab the render pipeline's default Lit material from a throwaway cube.
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseLit = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
        Object.Destroy(tmp);

        unlitShader = Shader.Find("Rooms/Unlit Transparent");
        if (unlitShader == null) Debug.LogError("Missing shader Rooms/Unlit Transparent (Assets/Resources/RoomsUnlit.shader)");

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        string chars = "";
        for (int c = 32; c < 127; c++) chars += (char)c;
        font.RequestCharactersInTexture(chars, 64);
        Font.textureRebuilt += f =>
        {
            if (f != font) return;
            foreach (var m in textMats) if (m) m.mainTexture = font.material.mainTexture;
        };

        MakeTextures();
    }

    // ------------------------------------------------------------------ materials

    public static Material Mat(Color c, Texture tex = null, float smooth = 0.12f, Color? emission = null)
    {
        string key = c + "|" + (tex ? tex.GetHashCode() : 0) + "|" + smooth + "|" + emission;
        if (cache.TryGetValue(key, out var m) && m) return m;
        m = NewMat(c, tex, Vector2.one, smooth, emission);
        cache[key] = m;
        return m;
    }

    // A material with its own texture tiling (not cached — each big surface gets one).
    public static Material TiledMat(Color c, Texture tex, Vector2 tiling, float smooth = 0.1f)
    {
        return NewMat(c, tex, tiling, smooth, null);
    }

    static Material NewMat(Color c, Texture tex, Vector2 tiling, float smooth, Color? emission)
    {
        var m = new Material(baseLit);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (tex)
        {
            m.mainTexture = tex;
            m.mainTextureScale = tiling;
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        return m;
    }

    // Unlit, alpha-blended, fog-aware material (used for 3D text and the monster sprite).
    public static Material UnlitMat(Texture tex, Color tint, bool alphaOnly)
    {
        var m = new Material(unlitShader);
        m.mainTexture = tex;
        m.SetColor("_Color", tint);
        m.SetFloat("_AlphaOnly", alphaOnly ? 1f : 0f);
        return m;
    }

    // ------------------------------------------------------------------ shapes

    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos,
                                  Vector3 scale, Material mat, bool collider = true, float yaw = 0f)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.Destroy(g.GetComponent<Collider>());
        return g;
    }

    public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = true)
        => Prim(PrimitiveType.Cube, name, parent, center, size, mat, collider);

    // Cylinder standing upright: center is its middle, height is full height.
    public static GameObject Cyl(string name, Transform parent, Vector3 center, float diameter, float height, Material mat, bool collider = true)
        => Prim(PrimitiveType.Cylinder, name, parent, center, new Vector3(diameter, height * 0.5f, diameter), mat, collider);

    public static GameObject Ball(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = false)
        => Prim(PrimitiveType.Sphere, name, parent, center, size, mat, collider);

    public static Transform Group(string name, Transform parent, Vector3 localPos, float yaw = 0f)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        g.localPosition = localPos;
        g.localRotation = Quaternion.Euler(0, yaw, 0);
        return g;
    }

    // ------------------------------------------------------------------ text

    // 3D text. It reads correctly when you look at it along its local +Z
    // (so with yaw 0 it faces a viewer standing at -Z).
    public static TextMesh Text(Transform parent, string text, Vector3 localPos, float yaw, float lineHeight, Color color,
                                TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var g = new GameObject("Text");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        // fontSize 64 with characterSize 1 makes a line roughly 6.4 units tall.
        g.transform.localScale = Vector3.one * (lineHeight / 6.4f);

        var tm = g.AddComponent<TextMesh>();
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = 1f;
        tm.anchor = anchor;
        tm.alignment = TextAlignment.Center;
        tm.richText = false;
        tm.text = text;

        var mr = g.GetComponent<MeshRenderer>();
        if (!mr) mr = g.AddComponent<MeshRenderer>();
        var m = UnlitMat(font.material.mainTexture, color, true);
        textMats.Add(m);
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return tm;
    }

    // "HELLO my name is ___" sticker. Faces -Z of the given yaw like Text().
    public static void NameTag(Transform parent, Vector3 localPos, float yaw, string name, float brightness)
    {
        var t = Group("NameTag", parent, localPos, yaw);
        Color white = new Color(0.92f, 0.92f, 0.9f);
        Color red = new Color(0.75f, 0.08f, 0.08f);
        Box("Tag", t, Vector3.zero, new Vector3(0.3f, 0.2f, 0.01f), Mat(white), false);
        Box("Band", t, new Vector3(0, 0.065f, -0.004f), new Vector3(0.3f, 0.07f, 0.005f), Mat(red), false);
        Color tw = Color.white * brightness; tw.a = 1;
        Color tb = new Color(0.05f, 0.05f, 0.08f, 1);
        Text(t, "HELLO", new Vector3(0, 0.068f, -0.009f), 0, 0.05f, tw);
        Text(t, name, new Vector3(0, -0.03f, -0.008f), 0, 0.06f, tb);
    }

    // ------------------------------------------------------------------ lights

    public static Light PointLight(Transform parent, Vector3 localPos, Color c, float intensity, float range)
    {
        var g = new GameObject("Light");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // ------------------------------------------------------------------ textures

    static Texture2D NewTex(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = 4;
        return t;
    }

    static void Fill(Texture2D t, System.Func<int, int, float> f)
    {
        int s = t.width;
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                byte v = (byte)(Mathf.Clamp01(f(x, y)) * 255);
                px[y * s + x] = new Color32(v, v, v, 255);
            }
        t.SetPixels32(px);
        t.Apply(true);
    }

    static float Rnd(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 982451653;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    static void MakeTextures()
    {
        Carpet = NewTex(128);
        Fill(Carpet, (x, y) => 0.72f + (Rnd(x, y, 1) - 0.5f) * 0.28f + (Mathf.PerlinNoise(x * 0.05f, y * 0.05f) - 0.5f) * 0.15f);

        Wallpaper = NewTex(128);
        Fill(Wallpaper, (x, y) =>
        {
            float stripe = (x % 32) < 16 ? 0.04f : 0f;
            float dot = ((x % 32) == 24 && (y % 16) < 2) ? -0.08f : 0f;
            float stain = (Mathf.PerlinNoise(x * 0.03f + 7, y * 0.03f) - 0.5f) * 0.12f;
            return 0.88f + stripe + dot + stain + (Rnd(x, y, 2) - 0.5f) * 0.03f;
        });

        CeilingTile = NewTex(128);
        Fill(CeilingTile, (x, y) =>
        {
            bool edge = x < 3 || y < 3 || x > 124 || y > 124;
            float pin = Rnd(x, y, 3) > 0.985f ? -0.18f : 0f;
            return edge ? 0.55f : 0.95f + pin + (Rnd(x, y, 4) - 0.5f) * 0.04f;
        });

        Wood = NewTex(128);
        Fill(Wood, (x, y) => 0.7f + 0.14f * Mathf.Sin(y * 0.35f + Mathf.PerlinNoise(x * 0.02f, y * 0.1f) * 6f) + (Rnd(x, y, 5) - 0.5f) * 0.05f);

        Grass = NewTex(128);
        Fill(Grass, (x, y) => 0.6f + Rnd(x, y, 6) * 0.35f + (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.3f);

        Concrete = NewTex(128);
        Fill(Concrete, (x, y) => 0.78f + (Rnd(x, y, 7) - 0.5f) * 0.12f + (Mathf.PerlinNoise(x * 0.06f, y * 0.06f) - 0.5f) * 0.18f);

        Brick = NewTex(128);
        Fill(Brick, (x, y) =>
        {
            int row = y / 16;
            int bx = (x + (row % 2) * 16) % 32;
            bool mortar = (y % 16) < 2 || bx < 2;
            return mortar ? 0.55f : 0.8f + (Rnd(x / 4, y / 4, 8) - 0.5f) * 0.15f;
        });

        Noise = NewTex(64);
        Fill(Noise, (x, y) => Rnd(x, y, 9));
    }
}
