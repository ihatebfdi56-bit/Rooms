using UnityEngine;
using UnityEngine.InputSystem;

// First-person player: walk, sprint, look, use things, hide in lockers.
public class PlayerController : MonoBehaviour
{
    public Camera cam;
    public Flashlight flashlight;
    public CharacterController cc;

    public float stamina = 1f;           // 0..1
    public bool runningShoes;
    public bool Hidden => locker != null;
    public bool Dead { get; private set; }
    public bool InputBlocked;            // shop / pause menus
    public string LookPrompt { get; private set; }

    HideLocker locker;
    float yaw, pitch, lockerYaw;
    float verticalVel;
    float sprintCooldown;
    float bobTime, stepTimer;
    Vector3 camRest = new Vector3(0, 1.62f, 0);
    float shake;

    public static PlayerController Create()
    {
        var g = new GameObject("Player");
        var p = g.AddComponent<PlayerController>();
        p.cc = g.AddComponent<CharacterController>();
        p.cc.height = 1.8f;
        p.cc.radius = 0.33f;
        p.cc.center = new Vector3(0, 0.9f, 0);
        p.cc.stepOffset = 0.3f;
        p.cc.slopeLimit = 50f;

        var cg = new GameObject("Player Camera");
        cg.tag = "MainCamera";
        cg.transform.SetParent(g.transform, false);
        cg.transform.localPosition = p.camRest;
        p.cam = cg.AddComponent<Camera>();
        p.cam.nearClipPlane = 0.03f;
        p.cam.farClipPlane = 80f;
        p.cam.fieldOfView = 72f;
        p.cam.clearFlags = CameraClearFlags.SolidColor;
        p.cam.backgroundColor = Color.black;
        cg.AddComponent<AudioListener>();

        p.flashlight = g.AddComponent<Flashlight>();
        p.flashlight.Setup(cg.transform);
        return p;
    }

    public void Respawn(Vector3 pos, float facingYaw)
    {
        locker = null;
        Dead = false;
        InputBlocked = false;
        cc.enabled = false;
        transform.position = pos;
        cc.enabled = true;
        yaw = facingYaw;
        pitch = 0;
        verticalVel = 0;
        stamina = 1f;
        ApplyLook();
    }

    public void AddShake(float amount) => shake = Mathf.Max(shake, amount);

    public void Kill()
    {
        if (Dead) return;
        Dead = true;
        if (locker) ExitLocker();
        GameManager.I.PlayerDied();
    }

    void Update()
    {
        if (Dead) { flashlight.Tick(false); return; }

        var kb = Keyboard.current;
        var mouse = Mouse.current;
        bool canAct = !InputBlocked && kb != null && mouse != null;

        // ---------------- look
        if (canAct && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 md = mouse.delta.ReadValue() * GameConfig.MouseSensitivity;
            yaw += md.x;
            pitch = Mathf.Clamp(pitch - md.y, -85f, 85f);
            if (Hidden)
            {
                yaw = lockerYaw + Mathf.Clamp(Mathf.DeltaAngle(lockerYaw, yaw), -40f, 40f);
                pitch = Mathf.Clamp(pitch, -30f, 30f);
            }
        }
        ApplyLook();

        // ---------------- hiding
        if (Hidden)
        {
            LookPrompt = "Leave locker  [E]";
            if (canAct && kb.eKey.wasPressedThisFrame) ExitLocker();
            flashlight.Tick(canAct);
            CameraEffects(false, 0f);
            return;
        }

        // ---------------- move
        Vector2 input = Vector2.zero;
        if (canAct)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
        }
        input = Vector2.ClampMagnitude(input, 1f);
        bool moving = input.sqrMagnitude > 0.01f;

        float maxStamina = runningShoes ? GameConfig.SprintSeconds * 1.6f : GameConfig.SprintSeconds;
        bool wantSprint = canAct && kb.leftShiftKey.isPressed && moving && input.y > 0.1f;
        bool sprinting = wantSprint && stamina > 0f && sprintCooldown <= 0f;
        if (sprinting)
        {
            stamina -= Time.deltaTime / maxStamina;
            if (stamina <= 0f) { stamina = 0f; sprintCooldown = 1.2f; }
        }
        else
        {
            sprintCooldown -= Time.deltaTime;
            if (sprintCooldown <= 0f) stamina = Mathf.Min(1f, stamina + Time.deltaTime * 0.22f);
        }

        float speed = sprinting ? GameConfig.SprintSpeed : GameConfig.WalkSpeed;
        if (flashlight.shaking) speed *= 0.6f;
        Vector3 move = Quaternion.Euler(0, yaw, 0) * new Vector3(input.x, 0, input.y) * speed;

        if (cc.isGrounded && verticalVel < 0) verticalVel = -2f;
        verticalVel += -20f * Time.deltaTime;
        move.y = verticalVel;
        cc.Move(move * Time.deltaTime);

        // footsteps
        if (moving && cc.isGrounded)
        {
            stepTimer -= Time.deltaTime * (sprinting ? 1.6f : 1f);
            if (stepTimer <= 0f)
            {
                stepTimer = 0.5f;
                Sfx.PlayAt(Sfx.Step, transform.position, sprinting ? 0.55f : 0.35f, Random.Range(0.85f, 1.15f));
            }
        }

        // ---------------- interact
        LookPrompt = null;
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 2.6f, ~0, QueryTriggerInteraction.Ignore))
        {
            var it = hit.collider.GetComponentInParent<Interactable>();
            if (it)
            {
                LookPrompt = it.Prompt(this);
                if (LookPrompt != null && canAct && kb.eKey.wasPressedThisFrame) it.Interact(this);
            }
        }

        flashlight.Tick(canAct);
        CameraEffects(moving, sprinting ? 1.6f : 1f);

        if (transform.position.y < -20f) Kill(); // fell out of the world somehow
    }

    void ApplyLook()
    {
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    void CameraEffects(bool moving, float bobSpeed)
    {
        Vector3 pos = camRest;
        if (moving)
        {
            bobTime += Time.deltaTime * 9f * bobSpeed;
            pos += new Vector3(Mathf.Cos(bobTime * 0.5f) * 0.03f, Mathf.Abs(Mathf.Sin(bobTime * 0.5f)) * 0.05f, 0);
        }
        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.08f;
            shake = Mathf.Max(0f, shake - Time.deltaTime * 1.5f);
        }
        cam.transform.localPosition = Vector3.Lerp(cam.transform.localPosition, pos, Time.deltaTime * 15f);
    }

    // ---------------------------------------------------------------- lockers

    public void EnterLocker(HideLocker l)
    {
        locker = l;
        l.Rattle();
        cc.enabled = false;
        transform.position = l.HidePoint;
        lockerYaw = l.FacingYaw;
        yaw = lockerYaw;
        pitch = 0;
        ApplyLook();
        cam.transform.localPosition = camRest;
    }

    public void ExitLocker()
    {
        if (!locker) { locker = null; return; }
        locker.Rattle();
        transform.position = locker.ExitPoint;
        locker = null;
        cc.enabled = true;
    }
}
