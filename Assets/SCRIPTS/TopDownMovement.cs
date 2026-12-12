using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Remove this line if ControlScheme already exists in your new project
public enum ControlScheme { Arrows, WASD, Gamepad }

/// <summary>
/// Top-down movement in all four directions, plus:
///  - a roll: a short, fast burst in the direction you're moving
///    (or the direction you last faced if you're standing still)
///  - a hop: a little jump that is animation only
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class TopDownMovement : MonoBehaviour
{
    [Header("Controls")]
    [SerializeField] ControlScheme controlScheme = ControlScheme.WASD;

    [Header("Movement")]
    [SerializeField] float moveSpeed = 5f;

    [Header("Roll")]
    [SerializeField] float rollSpeed = 11f;
    [SerializeField] float rollDuration = 0.35f;
    [SerializeField] float rollCooldown = 0.6f;

    [Header("Hop (animation only)")]
    // How long the hop animation plays
    [SerializeField] float hopTime = 0.5f;

    // Other scripts can read these
    public ControlScheme Scheme => controlScheme;
    public bool IsRolling { get; private set; }
    public bool IsHopping { get; private set; }

    Rigidbody2D rb;
    PlayerHealth playerHealth;
    Animator anim;
    InputAction moveAction;
    InputAction rollAction;
    InputAction hopAction;
    HashSet<string> animParams;

    Vector2 moveInput;
    Vector2 lastDirection = Vector2.down;   // which way the player last faced
    Vector2 rollDirection;
    float rollTimer;
    float cooldownTimer;
    float hopTimer;

    void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;        // top-down: nothing falls
        rb.freezeRotation = true;    // don't tip over when bumping into things
        anim = GetComponent<Animator>();
        CacheAnimatorParameters();

        moveAction = new InputAction("Move", InputActionType.Value);
        rollAction = new InputAction("Roll", InputActionType.Button);
        hopAction = new InputAction("Hop", InputActionType.Button);

        switch (controlScheme)
        {
            case ControlScheme.Arrows:
                moveAction.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow")
                    .With("Down", "<Keyboard>/downArrow")
                    .With("Left", "<Keyboard>/leftArrow")
                    .With("Right", "<Keyboard>/rightArrow");
                rollAction.AddBinding("<Keyboard>/rightCtrl");
                hopAction.AddBinding("<Keyboard>/rightShift");
                break;

            case ControlScheme.WASD:
                moveAction.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w")
                    .With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a")
                    .With("Right", "<Keyboard>/d");
                rollAction.AddBinding("<Keyboard>/leftShift");
                hopAction.AddBinding("<Keyboard>/space");
                break;

            case ControlScheme.Gamepad:
                moveAction.AddBinding("<Gamepad>/leftStick");
                rollAction.AddBinding("<Gamepad>/buttonEast");
                hopAction.AddBinding("<Gamepad>/buttonSouth");
                break;
        }
    }

    void OnEnable()
    {
        moveAction.Enable();
        rollAction.Enable();
        hopAction.Enable();
        rollAction.started += OnRoll;
        hopAction.started += OnHop;
    }

    void OnDisable()
    {
        rollAction.started -= OnRoll;
        hopAction.started -= OnHop;
        moveAction.Disable();
        rollAction.Disable();
        hopAction.Disable();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        IsRolling = false;
        IsHopping = false;
    }

    void OnDestroy()
    {
        moveAction?.Dispose();
        rollAction?.Dispose();
        hopAction?.Dispose();
    }

    void Update()
    { 
        moveInput = moveAction.ReadValue<Vector2>();

        // Remember the last direction so you can roll while standing still
        if (moveInput.sqrMagnitude > 0.01f)
            lastDirection = moveInput.normalized;

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (IsRolling)
        {
            rollTimer -= Time.deltaTime;
            if (rollTimer <= 0f) EndRoll();
        }

        if (IsHopping)
        {
            hopTimer -= Time.deltaTime;
            if (hopTimer <= 0f) EndHop();
        }

        UpdateAnimation();
    }

    void FixedUpdate()
    {
        Debug.Log($"rolling={IsRolling} velocity={rb.linearVelocity}");
        if (IsRolling)
            rb.linearVelocity = rollDirection * rollSpeed;
        else
            rb.linearVelocity = Vector2.ClampMagnitude(moveInput, 1f) * moveSpeed;
    }

    // ---------- Rolling ----------

    void OnRoll(InputAction.CallbackContext ctx)
    {
        // Can't roll while already rolling, hopping, or cooling down
        if (IsRolling || IsHopping || cooldownTimer > 0f) return;

        rollDirection = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : lastDirection;
        IsRolling = true;
        rollTimer = rollDuration;

        if (playerHealth != null) playerHealth.ExtinguishFire();

        anim.SetBool("IsRolling", true);
        anim.SetTrigger("Roll");
    }

    void EndRoll()
    {
        IsRolling = false;
        cooldownTimer = rollCooldown;
        anim.SetBool("IsRolling", false);
    }

    // ---------- Hopping ----------

    void OnHop(InputAction.CallbackContext ctx)
    {
        // Can't hop while rolling or already hopping
        if (IsRolling || IsHopping) return;

        IsHopping = true;
        hopTimer = hopTime;

        SetBool("IsJumping", true);
        SetTrigger("Jump");
    }

    void EndHop()
    {
        IsHopping = false;
        SetBool("IsJumping", false);
    }

    // ---------- Animation ----------
        void UpdateAnimation()
        {
            Vector2 face = IsRolling ? rollDirection : lastDirection;
            SetFloat("MoveX", face.x);
            SetFloat("MoveY", face.y);

            // Walk animation plays only while a movement key is held
            bool walking = moveInput.sqrMagnitude > 0.01f && !IsRolling && !IsHopping;
            anim.SetBool("IsWalking", walking);
            SetFloat("Speed", walking ? moveInput.magnitude : 0f);
        }
    

    // These helpers skip parameters your Animator doesn't have, so a missing one doesn't spam errors
    void CacheAnimatorParameters()
    {
        animParams = new HashSet<string>();
        foreach (var p in anim.parameters)
            animParams.Add(p.name);
    }

    void SetBool(string name, bool value) { if (animParams.Contains(name)) anim.SetBool(name, value); }
    void SetFloat(string name, float value) { if (animParams.Contains(name)) anim.SetFloat(name, value); }
    void SetTrigger(string name) { if (animParams.Contains(name)) anim.SetTrigger(name); }
}
