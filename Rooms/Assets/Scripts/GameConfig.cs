// =====================================================================
//  GameConfig — every number worth tweaking lives here.
//  Change a value, press Play, see what happens.
// =====================================================================
public static class GameConfig
{
    // Shown on the lobby wall and the title card. Rename it to whatever you like.
    public const string Title = "AFTER HOURS";

    // ---------- Player ----------
    public const float WalkSpeed = 3.8f;
    public const float SprintSpeed = 6.4f;
    public const float SprintSeconds = 4f;        // stamina, in seconds of sprinting
    public const float MouseSensitivity = 0.09f;  // degrees per pixel of mouse movement

    // ---------- Flashlight ----------
    public const float FlashlightSeconds = 95f;   // how long one battery lasts
    public const float GummySeconds = 45f;        // how long a full gummy charge lasts
    public const float GummyShakeRecharge = 0.35f;// charge per second while shaking (hold R)
    public const int StartingBatteries = 1;       // spare batteries every run starts with
    public const int MaxBatteries = 6;

    // ---------- Rooms ----------
    public const int FullyDarkRoom = 45;          // by this room almost every ceiling light is dead
    public const int RoomsBuiltAhead = 3;         // rooms generated past the last opened door
    public const int RoomsKeptBehind = 4;         // rooms kept behind the furthest room reached
    public const float AnomalyChance = 0.14f;     // chance a room gets something "off" in it

    // ---------- Monster ----------
    public const int FirstMonsterRoom = 13;       // the monster ALWAYS shows up here first
    public const float MonsterChancePerRoom = 0.17f; // after that: chance per new room
    public const int MonsterCooldownRooms = 3;    // minimum rooms between appearances
    public const float MonsterWarningSeconds = 3.5f; // lights flicker this long before it comes
    public const float MonsterSpeed = 7.6f;       // a bit faster than sprinting. Hide!
    public const float MonsterKillDistance = 1.15f;

    // ---------- Economy ----------
    public const int TokensPerDoor = 1;
    public const int BonusEveryTenDoors = 5;

    // Debug keys in the editor: F1 = +50 tokens, F2 = summon monster, F3 = skip to next door
    public static readonly bool DebugKeys = true;
}
