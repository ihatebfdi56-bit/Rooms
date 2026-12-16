using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Runs the whole game. It is created automatically when you press Play (see GameBootstrap),
// so the scene itself can stay empty.
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public PlayerController player;
    public WorldGen world;
    public Hud hud;

    public int FurthestRoom { get; private set; }
    public int CurrentRoom { get; private set; }
    public float Panic { get; private set; }            // 0..1 while the monster is coming
    public float MonsterProximity { get; set; }          // 0..1, set by the monster

    Transform worldRoot;
    Monster monster;
    bool monsterEvent;
    int lastMonsterRoom = -999;
    bool firstMonsterDone;

    Volume volume;
    Vignette vignette;
    ChromaticAberration chroma;
    FilmGrain grain;

    Color fogColor = Color.black, ambient = Color.gray;
    float fogDensity = 0.02f;

    void Awake()
    {
        I = this;
        Build.Init();
        Sfx.Init(gameObject);
        Application.targetFrameRate = 120;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.skybox = null;

        player = PlayerController.Create();
        var camData = player.cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        SetupPostFx();

        hud = gameObject.AddComponent<Hud>();
        NewRun();
    }

    void SetupPostFx()
    {
        var g = new GameObject("Post FX");
        g.transform.SetParent(transform, false);
        volume = g.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.35f);
        vignette.smoothness.Override(0.5f);
        chroma = profile.Add<ChromaticAberration>(true);
        chroma.intensity.Override(0f);
        grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Medium3);
        grain.intensity.Override(0.35f);
        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.3f);
        color.saturation.Override(-15f);
        volume.sharedProfile = profile;
    }

    // ------------------------------------------------------------------ runs

    public void NewRun()
    {
        if (monster) Destroy(monster.gameObject);
        monster = null;
        monsterEvent = false;
        StopAllCoroutines();
        Panic = 0;
        MonsterProximity = 0;
        lastMonsterRoom = -999;
        firstMonsterDone = false;
        FurthestRoom = 0;
        CurrentRoom = 0;

        if (worldRoot) Destroy(worldRoot.gameObject);
        worldRoot = new GameObject("World").transform;
        world = new WorldGen(worldRoot);
        LobbyBuilder.Create(worldRoot);
        world.EnsureRooms(GameConfig.RoomsBuiltAhead);

        player.Respawn(LobbyBuilder.SpawnPoint, 0f);
        player.runningShoes = SaveData.Has("shoes");
        player.flashlight.ApplyLoadout(SaveData.UseGummy, SaveData.Has("bulb"), GameConfig.StartingBatteries);

        // Start in lobby lighting straight away.
        fogColor = new Color(0.08f, 0.07f, 0.06f);
        fogDensity = 0.01f;
        ambient = new Color(0.32f, 0.29f, 0.25f);
        hud.ShowTitle();
    }

    public void OnDoorOpened(Door d)
    {
        if (d.number <= 0) return;
        int earned = GameConfig.TokensPerDoor + (d.number % 10 == 0 ? GameConfig.BonusEveryTenDoors : 0);
        SaveData.Tokens += earned;
        Hud.Toast("+" + earned + (earned == 1 ? " token" : " tokens"));
        world.EnsureRooms(d.number + GameConfig.RoomsBuiltAhead);
    }

    public void PlayerDied()
    {
        if (FurthestRoom > SaveData.BestRoom) SaveData.BestRoom = FurthestRoom;
        if (monster) Destroy(monster.gameObject);
        monster = null;
        monsterEvent = false;
        Panic = 0;
        MonsterProximity = 0;
        StopAllCoroutines();
        Sfx.Play2D(Sfx.Scream, 1f);
        hud.ShowDeath(FurthestRoom);
    }

    public void MonsterGone()
    {
        monster = null;
        monsterEvent = false;
        MonsterProximity = 0;
    }

    // ------------------------------------------------------------------ frame

    void Update()
    {
        if (!player) return;
        float z = player.transform.position.z;
        CurrentRoom = world.RoomAt(z);

        if (CurrentRoom > FurthestRoom)
        {
            for (int k = FurthestRoom + 1; k <= CurrentRoom; k++) OnEnterRoom(k);
            FurthestRoom = CurrentRoom;
            world.Cull(FurthestRoom);
        }

        UpdateEnvironment(z);
        DebugKeys();
    }

    void OnEnterRoom(int k)
    {
        if (monsterEvent || player.Dead) return;
        bool trigger = false;
        if (!firstMonsterDone && k == GameConfig.FirstMonsterRoom) trigger = true;
        else if (firstMonsterDone && k - lastMonsterRoom >= GameConfig.MonsterCooldownRooms && Random.value < GameConfig.MonsterChancePerRoom) trigger = true;
        if (trigger) StartCoroutine(MonsterEvent(k));
    }

    IEnumerator MonsterEvent(int k)
    {
        monsterEvent = true;
        firstMonsterDone = true;
        lastMonsterRoom = k;

        // Warning: lights go crazy, the building rumbles.
        var rumble = gameObject.AddComponent<AudioSource>();
        rumble.clip = Sfx.Rumble;
        rumble.loop = true;
        rumble.spatialBlend = 0f;
        rumble.volume = 0f;
        rumble.Play();
        float t = 0;
        while (t < GameConfig.MonsterWarningSeconds)
        {
            t += Time.deltaTime;
            float f = t / GameConfig.MonsterWarningSeconds;
            Panic = Mathf.Lerp(0.3f, 1f, f);
            rumble.volume = f * 0.8f;
            player.AddShake(f * 0.4f);
            yield return null;
        }
        Destroy(rumble);

        // Spawn it a couple of rooms behind you.
        int spawnRoom = Mathf.Max(1, FurthestRoom - 2);
        var r = world.rooms[spawnRoom];
        if (!r.built) { spawnRoom = FurthestRoom; r = world.rooms[spawnRoom]; }
        monster = Monster.Spawn(new Vector3(r.entryX, 0, r.z0 + 0.6f));

        while (monster) { Panic = Mathf.Max(0.35f, MonsterProximity); yield return null; }
        Panic = 0;
        monsterEvent = false;
    }

    void UpdateEnvironment(float z)
    {
        Color targetFog, targetAmbient;
        float targetDensity;
        if (z < LobbyBuilder.CourtyardStartZ)            // lobby
        {
            targetFog = new Color(0.08f, 0.07f, 0.06f);
            targetDensity = 0.01f;
            targetAmbient = new Color(0.32f, 0.29f, 0.25f);
        }
        else if (z < 0f)                                 // foggy courtyard
        {
            targetFog = new Color(0.33f, 0.35f, 0.39f);
            targetDensity = 0.075f;
            targetAmbient = new Color(0.24f, 0.26f, 0.3f);
        }
        else                                             // the rooms: darker and darker
        {
            float d = WorldGen.Darkness(Mathf.Max(1, CurrentRoom));
            targetFog = Color.Lerp(new Color(0.004f, 0.004f, 0.006f), new Color(0.05f, 0.045f, 0.035f), d);
            targetDensity = Mathf.Lerp(0.09f, 0.03f, d);
            targetAmbient = Color.Lerp(new Color(0.008f, 0.008f, 0.012f), new Color(0.2f, 0.19f, 0.16f), d);
        }
        float k = 1f - Mathf.Exp(-Time.deltaTime * 2.5f);
        fogColor = Color.Lerp(fogColor, targetFog, k);
        fogDensity = Mathf.Lerp(fogDensity, targetDensity, k);
        ambient = Color.Lerp(ambient, targetAmbient, k);

        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.ambientLight = ambient * (1f - Panic * 0.5f);
        player.cam.backgroundColor = fogColor;

        // Screen effects when the monster is near.
        vignette.intensity.value = 0.35f + MonsterProximity * 0.3f + (player.Hidden ? 0.15f : 0f);
        vignette.color.value = Color.Lerp(Color.black, new Color(0.35f, 0f, 0f), MonsterProximity);
        chroma.intensity.value = MonsterProximity * 0.9f + Panic * 0.2f;
        grain.intensity.value = 0.35f + MonsterProximity * 0.5f;
    }

    void DebugKeys()
    {
#if UNITY_EDITOR
        if (!GameConfig.DebugKeys) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.f1Key.wasPressedThisFrame) { SaveData.Tokens += 50; Hud.Toast("[debug] +50 tokens"); }
        if (kb.f2Key.wasPressedThisFrame && !monsterEvent && FurthestRoom >= 1) StartCoroutine(MonsterEvent(FurthestRoom));
        if (kb.f3Key.wasPressedThisFrame)
        {
            int next = Mathf.Max(1, CurrentRoom + 1);
            world.EnsureRooms(next + GameConfig.RoomsBuiltAhead);
            var r = world.rooms[next];
            if (CurrentRoom >= 1 && world.rooms[CurrentRoom].exitDoor) world.rooms[CurrentRoom].exitDoor.Interact(player);
            player.Respawn(new Vector3(r.entryX, 0.05f, r.z0 + 1f), 0f);
        }
#endif
    }
}
