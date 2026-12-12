using UnityEngine;

/// <summary>
/// EnemyChase goes on each enemy (it also needs a Rigidbody2D and a 2D collider). The enemy stands still
/// until something calls StartChasing(), usually an EnemyActivationZone or EnemyHealth when the enemy is hit.
/// Once chasing, it moves in a straight line toward the player and damages the player on contact, with a
/// cooldown between hits. It freezes during dialogue, and it can be stunned (Stun) so knockback from
/// EnemyHealth is not overwritten by the chase movement.
/// Note: this is a straight-line chase, so enemies can get stuck behind walls.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyChase : MonoBehaviour
{
    [Header("Chase")]
    public float moveSpeed = 2.5f;
    // How close the enemy gets before it stops moving.
    public float stopDistance = 0.5f;
    // Check this for enemies that should chase from the very start.
    public bool startActive = false;

    [Header("Contact damage")]
    public int contactDamage = 10;
    // Seconds between hits so the player isn't drained instantly.
    public float damageCooldown = 1f;

    private Rigidbody2D rb;
    // The player.
    private Transform target;
    private bool chasing;
    private float nextDamageTime;
    // The enemy can't move or attack until this time.
    private float stunUntil;

    // Awake() sets up the Rigidbody2D for top-down movement and decides if the enemy starts chasing.
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        chasing = startActive;
    }

    // Start() finds the player by its tag so the enemy knows who to chase.
    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) target = player.transform;
    }

    // StartChasing() wakes the enemy up. Called by EnemyActivationZone and EnemyHealth.
    public void StartChasing() { chasing = true; }

    // StopChasing() makes the enemy stand still again (for example, when a boss dies or a zone ends).
    public void StopChasing()
    {
        chasing = false;
        rb.linearVelocity = Vector2.zero;
    }

    // Stun() freezes the enemy's chase and attacks for a moment. EnemyHealth uses it so knockback works.
    public void Stun(float seconds) { stunUntil = Time.time + seconds; }

    // FixedUpdate() moves the enemy toward the player in a straight line. It stays still when it hasn't been
    // activated, during dialogue, or once it is close enough to the player. While stunned it does nothing,
    // which lets knockback play out.
    void FixedUpdate()
    {
        if (Time.time < stunUntil) return;

        // Idle until activated, and freeze during dialogue
        if (!chasing || target == null || Dialogue.IsActive)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toPlayer = target.position - transform.position;

        if (toPlayer.magnitude <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = toPlayer.normalized * moveSpeed;
    }

    // These run every frame the enemy is touching something, whether the collider is solid or a trigger.
    void OnCollisionStay2D(Collision2D collision) { TryDamage(collision.collider); }
    void OnTriggerStay2D(Collider2D other) { TryDamage(other); }

    // TryDamage() hurts the player if the enemy is awake, not stunned, no dialogue is open, and the damage
    // cooldown has passed.
    void TryDamage(Collider2D other)
    {
        if (!chasing || Dialogue.IsActive || Time.time < stunUntil || Time.time < nextDamageTime) return;
        if (!other.CompareTag("Player")) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.TakeDamage(contactDamage);
        nextDamageTime = Time.time + damageCooldown;
    }
}
