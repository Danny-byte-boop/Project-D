using UnityEngine;
using System.Collections;

/// <summary>
/// EnemyHealth goes on each enemy (along with a Rigidbody2D, a collider, and EnemyChase). It keeps track of
/// the enemy's health and reacts when the player's attack lands (TopDownMovement calls TakeDamage):
///  - Plays a hit sound, flashes the sprite red, and knocks the enemy away from the player.
///  - Briefly stuns the enemy so the knockback isn't overwritten by the chase movement.
///  - Optionally wakes the enemy up and makes it chase the player when hit.
///  - Destroys the enemy (with a death sound) when its health reaches 0.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 30;
    // How hard the enemy is pushed away when hit.
    public float knockbackForce = 6f;
    // How long the enemy is stunned after being hit.
    public float stunTime = 0.2f;
    // Hitting a sleeping enemy makes it start chasing.
    public bool aggroWhenHit = true;

    [Header("Sound")]
    public AudioClip hitSound;
    public AudioClip deathSound;
    [Range(0f, 1f)] public float volume = 1f;

    private int currentHealth;
    private Rigidbody2D rb;
    private EnemyChase chase;
    private SpriteRenderer sr;
    // Remembered so the flash can go back to normal.
    private Color originalColor;

    // Awake() sets starting health and grabs the components used for knockback and the red flash.
    void Awake()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        chase = GetComponent<EnemyChase>();
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) originalColor = sr.color;
    }

    // TakeDamage() is called by the player's attack. attackerPosition is where the hit came from, so the
    // enemy is knocked directly away from it. If health runs out, the enemy dies instead.
    public void TakeDamage(int damage, Vector2 attackerPosition)
    {
        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            if (deathSound != null)
                AudioSource.PlayClipAtPoint(deathSound, transform.position, volume);
            Destroy(gameObject);
            return;
        }

        if (hitSound != null)
            AudioSource.PlayClipAtPoint(hitSound, transform.position, volume);

        // Knock away from the attacker and briefly stop chasing
        Vector2 direction = ((Vector2)transform.position - attackerPosition).normalized;
        if (chase != null)
        {
            chase.Stun(stunTime);
            if (aggroWhenHit) chase.StartChasing();
        }
        rb.linearVelocity = direction * knockbackForce;

        StartCoroutine(Flash());
    }

    // Flash() turns the enemy red for a split second so the player can see the hit landed.
    IEnumerator Flash()
    {
        if (sr == null) yield break;
        sr.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        sr.color = originalColor;
    }
}