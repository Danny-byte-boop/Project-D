using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Remove this line if ControlScheme already exists in your new project
public enum ControlScheme { Arrows, WASD, Gamepad }

/// <summary>
/// TopDownMovement controls the main character. It handles:
///  - Walking in all four directions (and diagonals).
///  - A roll: a short, fast burst in the direction you are moving (or the direction you last faced if you
///    are standing still). Rolling also puts out fire and can cancel an attack.
///  - A hop: a little jump that is animation only, it does not move the character.
///  - An attack: a melee swing that hits enemies inside a circle in front of the character. The attack
///    is buffered, so pressing the button slightly early still counts.
/// Everything freezes while a dialogue box is open (Dialogue.IsActive) or the game is paused
/// (PauseMenu.IsPaused). The script talks to the Animator through the SetBool/SetFloat/SetTrigger helpers
/// at the bottom, and the keys are built in code using the new Input System based on the Control Scheme.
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

    [Header("Attack")]
    // Match your attack clip length.
    [SerializeField] float attackDuration = 0.35f;
    // How far into the swing the damage lands.
    [SerializeField] float hitDelay = 0.12f;
    // Short pause before the next swing.
    [SerializeField] float attackCooldown = 0.1f;
    // Press slightly early and it still fires.
    [SerializeField] float attackBufferTime = 0.2f;
    // How fast you can move while swinging.
    [SerializeField] float attackMoveMultiplier = 0.3f;
    [SerializeField] int attackDamage = 10;
    // How far in front the hit circle sits.
    [SerializeField] float attackReach = 0.8f;
    // Size of the hit circle.
    [SerializeField] float attackRadius = 0.6f;
    // Shifts the hit circle (x = right, y = up).
    [SerializeField] Vector2 attackOffset = new Vector2(0.4f, 0f);
    // Which layer(s) the attack can hit.
    [SerializeField] LayerMask enemyLayers;

    // Other scripts can read these
    public ControlScheme Scheme => controlScheme;
    public bool IsRolling { get; private set; }
    public bool IsHopping { get; private set; }
    public bool IsAttacking { get; private set; }

    Rigidbody2D rb;
    PlayerHealth playerHealth;
    Animator anim;
    InputAction moveAction;
    InputAction rollAction;
    InputAction hopAction;
    InputAction attackAction;
    // Names of the parameters that exist in the Animator.
    HashSet<string> animParams;

    Vector2 moveInput;
    // Which way the player last faced.
    Vector2 lastDirection = Vector2.down;
    Vector2 rollDirection;
    Vector2 attackDirection;
    float rollTimer;
    // Roll cooldown.
    float cooldownTimer;
    float hopTimer;
    float attackTimer;
    float attackCooldownTimer;
    float attackBufferTimer;
    // True once the current swing has already dealt its damage.
    bool hitDone;

    // Awake() grabs the components we need and builds the input actions for the chosen control scheme.
    void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
        // Top-down: nothing falls.
        rb.gravityScale = 0f;
        // Don't tip over when bumping into things.
        rb.freezeRotation = true;
        anim = GetComponent<Animator>();
        CacheAnimatorParameters();

        moveAction = new InputAction("Move", InputActionType.Value);
        rollAction = new InputAction("Roll", InputActionType.Button);
        hopAction = new InputAction("Hop", InputActionType.Button);
        attackAction = new InputAction("Attack", InputActionType.Button);

        // Each control scheme gets its own keys for move, roll, hop, and attack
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
                attackAction.AddBinding("<Keyboard>/slash");
                break;

            case ControlScheme.WASD:
                moveAction.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w")
                    .With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a")
                    .With("Right", "<Keyboard>/d");
                rollAction.AddBinding("<Keyboard>/leftShift");
                hopAction.AddBinding("<Keyboard>/space");
                attackAction.AddBinding("<Keyboard>/j");
                break;

            case ControlScheme.Gamepad:
                moveAction.AddBinding("<Gamepad>/leftStick");
                rollAction.AddBinding("<Gamepad>/buttonEast");
                hopAction.AddBinding("<Gamepad>/buttonSouth");
                attackAction.AddBinding("<Gamepad>/buttonWest");
                break;
        }
    }

    // OnEnable() turns the input actions on and subscribes to the button presses.
    void OnEnable()
    {
        moveAction.Enable();
        rollAction.Enable();
        hopAction.Enable();
        attackAction.Enable();
        rollAction.started += OnRoll;
        hopAction.started += OnHop;
        attackAction.started += OnAttack;
    }

    // OnDisable() undoes everything OnEnable() did and makes sure the character stops moving.
    // EndZone disables this script on purpose to freeze the player when the credits start.
    void OnDisable()
    {
        rollAction.started -= OnRoll;
        hopAction.started -= OnHop;
        attackAction.started -= OnAttack;
        moveAction.Disable();
        rollAction.Disable();
        hopAction.Disable();
        attackAction.Disable();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        IsRolling = false;
        IsHopping = false;
        IsAttacking = false;
    }

    // OnDestroy() cleans up the input actions so they don't leak memory.
    void OnDestroy()
    {
        moveAction?.Dispose();
        rollAction?.Dispose();
        hopAction?.Dispose();
        attackAction?.Dispose();
    }

    // Update() reads input, counts down all of the timers, ends rolls/hops/attacks when they are finished,
    // starts a buffered attack when the player is free, and updates the Animator.
    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();

        // Freeze input while dialogue is open
        if (Dialogue.IsActive) moveInput = Vector2.zero;

        // Remember the last direction so you can roll or attack while standing still
        if (moveInput.sqrMagnitude > 0.01f)
            lastDirection = moveInput.normalized;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (attackCooldownTimer > 0f) attackCooldownTimer -= Time.deltaTime;
        if (attackBufferTimer > 0f) attackBufferTimer -= Time.deltaTime;

        if (IsRolling)
        {
            rollTimer -= Time.deltaTime;
            // A roll also ends if dialogue starts.
            if (rollTimer <= 0f || Dialogue.IsActive) EndRoll();
        }

        if (IsHopping)
        {
            hopTimer -= Time.deltaTime;
            if (hopTimer <= 0f) EndHop();
        }

        if (IsAttacking)
        {
            attackTimer -= Time.deltaTime;

            // Land the hit partway through the swing, right when the weapon visibly connects
            if (!hitDone && attackTimer <= attackDuration - hitDelay)
            {
                hitDone = true;
                DoHit();
            }

            if (attackTimer <= 0f || Dialogue.IsActive) EndAttack();
        }

        // A buffered press fires as soon as the player is free to attack
        if (attackBufferTimer > 0f && CanAttack())
        {
            attackBufferTimer = 0f;
            StartAttack();
        }

        UpdateAnimation();
    }

    // FixedUpdate() sets the actual velocity of the character. A roll is fast, an attack is slowed down
    // by attackMoveMultiplier, and normal walking uses moveSpeed. Dialogue freezes everything.
    void FixedUpdate()
    {
        if (Dialogue.IsActive)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (IsRolling)
            rb.linearVelocity = rollDirection * rollSpeed;
        else if (IsAttacking)
            rb.linearVelocity = Vector2.ClampMagnitude(moveInput, 1f) * moveSpeed * attackMoveMultiplier;
        else
            rb.linearVelocity = Vector2.ClampMagnitude(moveInput, 1f) * moveSpeed;
    }

    // ---------- Attacking ----------

    // CanAttack() is true only when the player is free to start a swing.
    bool CanAttack()
    {
        return !Dialogue.IsActive && !PauseMenu.IsPaused && !IsRolling && !IsHopping && !IsAttacking && attackCooldownTimer <= 0f;
    }

    // OnAttack() runs when the attack button is pressed. It only remembers the press (the "buffer");
    // Update() starts the attack as soon as it is allowed, which makes button mashing feel responsive.
    void OnAttack(InputAction.CallbackContext ctx)
    {
        if (Dialogue.IsActive || PauseMenu.IsPaused) return;
        attackBufferTimer = attackBufferTime;
    }

    // StartAttack() begins a swing: picks the direction, starts the timer, and tells the Animator to play it.
    void StartAttack()
    {
        IsAttacking = true;
        hitDone = false;
        attackTimer = attackDuration;

        // Swing the way you are moving, or the way you last faced
        attackDirection = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : lastDirection;
        lastDirection = attackDirection;

        SetBool("IsAttacking", true);
        SetTrigger("Attack");
    }

    // DoHit() deals the damage. It checks a circle in front of the player (plus the offset) for anything on
    // the enemy layer and calls TakeDamage() on each EnemyHealth it finds. The HashSet makes sure an enemy
    // with several colliders only gets hit once per swing.
    void DoHit()
    {
        Vector2 center = (Vector2)transform.position + attackOffset + attackDirection * attackReach;
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, attackRadius, enemyLayers);

        HashSet<EnemyHealth> alreadyHit = new HashSet<EnemyHealth>();
        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null && alreadyHit.Add(enemy))
                enemy.TakeDamage(attackDamage, transform.position);
        }
    }

    // EndAttack() finishes the swing and starts the short cooldown before the next one.
    void EndAttack()
    {
        IsAttacking = false;
        attackCooldownTimer = attackCooldown;
        SetBool("IsAttacking", false);
    }

    // OnDrawGizmosSelected() draws the red hit circle in the Scene view when the player is selected,
    // so you can adjust Attack Reach, Attack Radius, and Attack Offset by eye.
    void OnDrawGizmosSelected()
    {
        Vector2 dir = Application.isPlaying ? attackDirection : Vector2.down;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere((Vector2)transform.position + attackOffset + dir * attackReach, attackRadius);
    }

    // ---------- Rolling ----------

    // OnRoll() starts a roll if allowed. A roll cancels an attack (so the player can always dodge out of a
    // swing) and puts out any fire on the player.
    void OnRoll(InputAction.CallbackContext ctx)
    {
        if (Dialogue.IsActive || PauseMenu.IsPaused) return;
        // Can't roll while already rolling, hopping, or cooling down
        if (IsRolling || IsHopping || cooldownTimer > 0f) return;

        if (IsAttacking) EndAttack();

        rollDirection = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : lastDirection;
        IsRolling = true;
        rollTimer = rollDuration;

        if (playerHealth != null) playerHealth.ExtinguishFire();

        anim.SetBool("IsRolling", true);
        anim.SetTrigger("Roll");
    }

    // EndRoll() finishes the roll and starts the roll cooldown.
    void EndRoll()
    {
        IsRolling = false;
        cooldownTimer = rollCooldown;
        anim.SetBool("IsRolling", false);
    }

    // ---------- Hopping ----------

    // OnHop() starts the hop animation. The hop does not move the character.
    void OnHop(InputAction.CallbackContext ctx)
    {
        if (Dialogue.IsActive || PauseMenu.IsPaused) return;
        // Can't hop while rolling, attacking, or already hopping
        if (IsRolling || IsHopping || IsAttacking) return;

        IsHopping = true;
        hopTimer = hopTime;

        SetBool("IsJumping", true);
        SetTrigger("Jump");
    }

    // EndHop() finishes the hop animation.
    void EndHop()
    {
        IsHopping = false;
        SetBool("IsJumping", false);
    }

    // ---------- Animation ----------

    // UpdateAnimation() sends the facing direction and walking state to the Animator every frame.
    // The walk animation only plays while a movement key is held and nothing else is happening.
    void UpdateAnimation()
    {
        Vector2 face = IsRolling ? rollDirection : lastDirection;
        SetFloat("MoveX", face.x);
        SetFloat("MoveY", face.y);

        bool walking = moveInput.sqrMagnitude > 0.01f && !IsRolling && !IsHopping && !IsAttacking;
        anim.SetBool("IsWalking", walking);
        SetFloat("Speed", walking ? moveInput.magnitude : 0f);
    }

    // CacheAnimatorParameters() remembers which parameters your Animator actually has.
    void CacheAnimatorParameters()
    {
        animParams = new HashSet<string>();
        foreach (var p in anim.parameters)
            animParams.Add(p.name);
    }

    // These helpers skip parameters your Animator doesn't have, so a missing one doesn't spam errors.
    void SetBool(string name, bool value) { if (animParams.Contains(name)) anim.SetBool(name, value); }
    void SetFloat(string name, float value) { if (animParams.Contains(name)) anim.SetFloat(name, value); }
    void SetTrigger(string name) { if (animParams.Contains(name)) anim.SetTrigger(name); }
}