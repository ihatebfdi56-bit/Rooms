using UnityEngine;
using UnityEngine.InputSystem;

// All on-screen UI, drawn with Unity's immediate-mode GUI (OnGUI) so no Canvas setup is needed:
// room counter, tokens, flashlight battery, stamina, prompts, shop, pause menu and death screen.
public class Hud : MonoBehaviour
{
    public static Hud I;

    struct ShopItem { public string id, name, desc; public int price; public bool consumable; }
    static readonly ShopItem[] Items =
    {
        new ShopItem { id = "battery", name = "Spare Battery", desc = "One more battery for this run.", price = 4, consumable = true },
        new ShopItem { id = "bulb", name = "Long-Life Bulb", desc = "Your flashlight drains 60% slower. Permanent.", price = 20 },
        new ShopItem { id = "shoes", name = "Running Shoes", desc = "Sprint 60% longer. Permanent.", price = 30 },
        new ShopItem { id = "gummy", name = "Gummy Flashlight", desc = "Never needs batteries. HOLD R to shake it and recharge. Permanent.", price = 60 },
    };

    enum Screen { Playing, Shop, Paused, Dead }
    Screen screen = Screen.Playing;

    string toast; float toastTime;
    float titleTime;
    int deathRoom; float deathTime;
    bool confirmReset;

    Texture2D white;
    GUIStyle big, mid, small, center, prompt, title, box, button;
    float lastScale = -1;

    void Awake()
    {
        I = this;
        white = Texture2D.whiteTexture;
    }

    public static void Toast(string msg)
    {
        if (!I) return;
        I.toast = msg;
        I.toastTime = 2.5f;
    }

    public void ShowTitle() { titleTime = 6f; screen = Screen.Playing; LockCursor(true); }

    public void OpenShop()
    {
        screen = Screen.Shop;
        shopOpenedFrame = Time.frameCount;
        confirmReset = false;
        LockCursor(false);
    }

    public void ShowDeath(int room)
    {
        deathRoom = room;
        deathTime = 0;
        screen = Screen.Dead;
        LockCursor(false);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (!gm || !gm.player) return;
        var kb = Keyboard.current;
        var mouse = Mouse.current;

        toastTime -= Time.unscaledDeltaTime;
        titleTime -= Time.unscaledDeltaTime;
        deathTime += Time.unscaledDeltaTime;

        gm.player.InputBlocked = screen != Screen.Playing;
        Time.timeScale = screen == Screen.Paused ? 0f : 1f;

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (screen == Screen.Playing) { screen = Screen.Paused; confirmReset = false; LockCursor(false); }
            else if (screen == Screen.Paused || screen == Screen.Shop) { screen = Screen.Playing; LockCursor(true); }
        }
        // E closes the shop too (but not on the same frame it opened).
        if (screen == Screen.Shop && kb != null && kb.eKey.wasPressedThisFrame && Time.frameCount != shopOpenedFrame)
        {
            screen = Screen.Playing;
            LockCursor(true);
        }

        // Clicking the game window re-locks the mouse.
        if (screen == Screen.Playing && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            LockCursor(true);

        if (screen == Screen.Dead && deathTime > 1.5f && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            BackToLobby();
    }
    int shopOpenedFrame = -1;

    void BackToLobby()
    {
        screen = Screen.Playing;
        LockCursor(true);
        GameManager.I.NewRun();
    }

    // ------------------------------------------------------------------ drawing

    void Styles()
    {
        float s = UnityEngine.Screen.height / 1080f;
        if (Mathf.Approximately(s, lastScale) && big != null) return;
        lastScale = s;
        big = new GUIStyle(GUI.skin.label) { fontSize = (int)(46 * s), fontStyle = FontStyle.Bold };
        mid = new GUIStyle(GUI.skin.label) { fontSize = (int)(26 * s) };
        small = new GUIStyle(GUI.skin.label) { fontSize = (int)(19 * s), wordWrap = true };
        center = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
        prompt = new GUIStyle(GUI.skin.label) { fontSize = (int)(24 * s), alignment = TextAnchor.MiddleCenter };
        title = new GUIStyle(GUI.skin.label) { fontSize = (int)(90 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        box = new GUIStyle(GUI.skin.box);
        button = new GUIStyle(GUI.skin.button) { fontSize = (int)(22 * s) };
        foreach (var st in new[] { big, mid, small, center, prompt, title }) st.normal.textColor = Color.white;
    }

    void Rect(float x, float y, float w, float h, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), white);
        GUI.color = old;
    }

    void Shadowed(Rect r, string text, GUIStyle st, Color c)
    {
        var old = st.normal.textColor;
        st.normal.textColor = new Color(0, 0, 0, c.a * 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
        st.normal.textColor = c;
        GUI.Label(r, text, st);
        st.normal.textColor = old;
    }

    void OnGUI()
    {
        var gm = GameManager.I;
        if (!gm || !gm.player) return;
        Styles();
        float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height, s = H / 1080f;
        var p = gm.player;
        var fl = p.flashlight;

        if (screen == Screen.Dead) { DrawDeath(W, H, s); return; }

        // ---- room + tokens (top left)
        string roomText = gm.CurrentRoom == 0 ? (p.transform.position.z < LobbyBuilder.CourtyardStartZ ? "LOBBY" : "COURTYARD") : "ROOM " + gm.CurrentRoom.ToString("0000");
        Shadowed(new Rect(30 * s, 20 * s, 600 * s, 60 * s), roomText, big, new Color(1f, 0.95f, 0.85f));
        Shadowed(new Rect(32 * s, 76 * s, 600 * s, 40 * s), "Tokens: " + SaveData.Tokens + "     Best: " + SaveData.BestRoom.ToString("0000"), mid, new Color(1f, 0.85f, 0.4f));

        // ---- flashlight (bottom left)
        float bx = 30 * s, by = H - 90 * s, bw = 260 * s, bh = 22 * s;
        Shadowed(new Rect(bx, by - 38 * s, 500 * s, 36 * s),
            (fl.gummy ? "Gummy Flashlight" : "Flashlight") + (fl.on ? "" : " (off)") + (fl.gummy ? "" : "    Batteries: " + fl.batteries),
            mid, Color.white);
        Rect(bx, by, bw, bh, new Color(0, 0, 0, 0.6f));
        Color bc = fl.charge > 0.3f ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.3f, 0.2f);
        if (fl.gummy) bc = new Color(1f, 0.45f, 0.75f);
        Rect(bx + 3 * s, by + 3 * s, (bw - 6 * s) * fl.charge, bh - 6 * s, bc);
        string hint = fl.gummy ? (fl.charge < 0.4f ? "Hold R to shake!" : "F: toggle   Hold R: shake")
                               : (fl.charge <= 0.01f ? (fl.batteries > 0 ? "Press R for a new battery" : "Dead. Find a lamp or a cabinet!") : "F: toggle   R: new battery");
        Shadowed(new Rect(bx, by + bh + 4 * s, 600 * s, 30 * s), hint, small, new Color(1, 1, 1, 0.75f));

        // ---- stamina (bottom center)
        if (p.stamina < 0.999f)
        {
            float sw = 300 * s;
            Rect(W / 2 - sw / 2, H - 50 * s, sw, 10 * s, new Color(0, 0, 0, 0.5f));
            Rect(W / 2 - sw / 2, H - 50 * s, sw * p.stamina, 10 * s, new Color(0.7f, 0.9f, 1f, 0.8f));
        }

        // ---- crosshair + prompt
        if (screen == Screen.Playing)
        {
            Rect(W / 2 - 2 * s, H / 2 - 2 * s, 4 * s, 4 * s, new Color(1, 1, 1, 0.7f));
            if (!string.IsNullOrEmpty(p.LookPrompt))
                Shadowed(new Rect(0, H / 2 + 30 * s, W, 40 * s), p.LookPrompt, prompt, Color.white);
        }
        if (p.Hidden)
            Shadowed(new Rect(0, H * 0.78f, W, 40 * s), "You are hiding. Stay put until it passes.", prompt, new Color(0.8f, 0.8f, 0.8f, 0.8f));

        // ---- toast
        if (toastTime > 0 && !string.IsNullOrEmpty(toast))
            Shadowed(new Rect(0, H * 0.22f, W, 40 * s), toast, prompt, new Color(1, 1, 1, Mathf.Clamp01(toastTime)));

        // ---- title card
        if (titleTime > 0)
        {
            float a = Mathf.Clamp01(titleTime / 1.5f);
            Shadowed(new Rect(0, H * 0.3f, W, 120 * s), GameConfig.Title, title, new Color(1f, 0.95f, 0.85f, a));
            Shadowed(new Rect(0, H * 0.3f + 110 * s, W, 40 * s), "Buy supplies at the shop terminal. Then head out through the courtyard.", center, new Color(1, 1, 1, a * 0.8f));
        }

        if (screen == Screen.Shop) DrawShop(W, H, s);
        if (screen == Screen.Paused) DrawPause(W, H, s);
    }

    void DrawShop(float W, float H, float s)
    {
        float w = 760 * s, h = 620 * s, x = W / 2 - w / 2, y = H / 2 - h / 2;
        Rect(0, 0, W, H, new Color(0, 0, 0, 0.5f));
        Rect(x, y, w, h, new Color(0.04f, 0.1f, 0.06f, 0.95f));
        Shadowed(new Rect(x + 30 * s, y + 20 * s, w, 60 * s), "SUPPLY SHOP", big, new Color(0.6f, 1f, 0.7f));
        Shadowed(new Rect(x + 30 * s, y + 75 * s, w, 40 * s), "Tokens: " + SaveData.Tokens + "   (open doors to earn more)", mid, new Color(1f, 0.85f, 0.4f));

        float iy = y + 130 * s;
        var fl = GameManager.I.player.flashlight;
        foreach (var it in Items)
        {
            bool owned = !it.consumable && SaveData.Has(it.id);
            Shadowed(new Rect(x + 30 * s, iy, 460 * s, 34 * s), it.name + (owned ? "  (owned)" : "  -  " + it.price + " tokens"), mid, owned ? new Color(0.6f, 0.8f, 0.6f) : Color.white);
            GUI.Label(new Rect(x + 30 * s, iy + 32 * s, 480 * s, 50 * s), it.desc, small);

            Rect br = new Rect(x + w - 220 * s, iy + 8 * s, 190 * s, 50 * s);
            if (owned)
            {
                if (it.id == "gummy")
                {
                    if (GUI.Button(br, SaveData.UseGummy ? "Using: Gummy" : "Using: Regular", button))
                    {
                        SaveData.UseGummy = !SaveData.UseGummy;
                        Reload();
                    }
                }
                else GUI.Box(br, "Owned", button);
            }
            else
            {
                bool full = it.id == "battery" && (fl.gummy || fl.batteries >= GameConfig.MaxBatteries);
                GUI.enabled = SaveData.Tokens >= it.price && !full;
                if (GUI.Button(br, full ? (fl.gummy ? "Not needed" : "Pockets full") : "Buy", button)) Buy(it);
                GUI.enabled = true;
            }
            iy += 105 * s;
        }
        GUI.Label(new Rect(x + 30 * s, y + h - 50 * s, w, 40 * s), "Press E or Esc to close", small);
    }

    void Buy(ShopItem it)
    {
        if (SaveData.Tokens < it.price) return;
        SaveData.Tokens -= it.price;
        Sfx.Play2D(Sfx.Chime, 0.6f);
        var p = GameManager.I.player;
        if (it.id == "battery") { p.flashlight.AddBattery(); return; }
        SaveData.Give(it.id);
        if (it.id == "gummy") SaveData.UseGummy = true;
        Reload();
    }

    // Re-apply upgrades to the current run (we're in the lobby, so this is fair).
    void Reload()
    {
        var p = GameManager.I.player;
        int keep = p.flashlight.batteries;
        p.runningShoes = SaveData.Has("shoes");
        p.flashlight.ApplyLoadout(SaveData.UseGummy, SaveData.Has("bulb"), keep);
    }

    void DrawPause(float W, float H, float s)
    {
        Rect(0, 0, W, H, new Color(0, 0, 0, 0.7f));
        Shadowed(new Rect(0, H * 0.25f, W, 80 * s), "PAUSED", title, Color.white);
        float bw = 360 * s, bh = 56 * s, x = W / 2 - bw / 2, y = H * 0.45f;
        if (GUI.Button(new Rect(x, y, bw, bh), "Resume", button)) { screen = Screen.Playing; LockCursor(true); }
        if (GUI.Button(new Rect(x, y + 70 * s, bw, bh), "Give up (back to lobby)", button))
        {
            var gm = GameManager.I;
            if (gm.FurthestRoom > SaveData.BestRoom) SaveData.BestRoom = gm.FurthestRoom;
            BackToLobby();
        }
        if (GUI.Button(new Rect(x, y + 140 * s, bw, bh), confirmReset ? "Really erase everything?" : "Erase save data", button))
        {
            if (confirmReset) { SaveData.ResetAll(); BackToLobby(); }
            else confirmReset = true;
        }
        if (GUI.Button(new Rect(x, y + 210 * s, bw, bh), "Quit", button))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    void DrawDeath(float W, float H, float s)
    {
        float a = Mathf.Clamp01(deathTime * 1.5f);
        Rect(0, 0, W, H, new Color(0.15f, 0f, 0f, a * 0.92f));
        Shadowed(new Rect(0, H * 0.3f, W, 120 * s), "CAUGHT", title, new Color(1f, 0.2f, 0.15f, a));
        Shadowed(new Rect(0, H * 0.3f + 120 * s, W, 40 * s), "You made it to room " + deathRoom.ToString("0000") + ".   Best: " + SaveData.BestRoom.ToString("0000"), center, new Color(1, 1, 1, a));
        Shadowed(new Rect(0, H * 0.3f + 165 * s, W, 40 * s), "Your tokens are saved. Spend them in the lobby.", center, new Color(1, 0.85f, 0.4f, a));
        if (deathTime > 1.5f)
        {
            Shadowed(new Rect(0, H * 0.3f + 230 * s, W, 40 * s), "Press SPACE to return to the lobby", center, new Color(1, 1, 1, a));
            if (GUI.Button(new Rect(W / 2 - 180 * s, H * 0.3f + 290 * s, 360 * s, 56 * s), "Back to the lobby", button)) BackToLobby();
        }
    }
}
