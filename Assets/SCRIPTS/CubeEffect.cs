using UnityEngine;
using System.Collections;

/// <summary>
/// CubeEffect goes on every cube the player can step on (each cube needs a 2D collider with Is Trigger checked).
/// Each cube is set up in the Inspector as one of these:
///  - Positive: heals the player and cures poison. The heal sound plays after a short delay.
///  - Negative: damages the player once.
///  - Negative + Is Poison: poisons the player (damage over time). The poison sound is handed to PlayerHealth
///    so it can be stopped when the poison is cured.
///  - Negative + Is Fire: sets the player on fire (damage over time). Rolling puts it out. Fire wins if both
///    boxes are checked.
/// A cube can only be used once, and it is destroyed after it is touched.
/// </summary>
public class CubeEffect : MonoBehaviour
{
    public enum CubeType { Positive, Negative }

    [Header("Effect")]
    public CubeType cubeType = CubeType.Positive;
    // Heals if Positive, damages if Negative.
    public int healthAmount = 10;

    [Header("Poison (Negative cubes only)")]
    public bool isPoison = false;
    public int poisonDamagePerTick = 5;
    public int poisonTicks = 5;
    public float poisonInterval = 1f;
    // Check this for short clips so they repeat while poisoned.
    public bool loopPoisonSound = false;

    [Header("Fire (Negative cubes only)")]
    public bool isFire = false;
    public int fireDamagePerTick = 8;
    public int fireTicks = 6;
    public float fireInterval = 0.75f;

    [Header("Sound")]
    public AudioClip sound;
    [Range(0f, 1f)] public float volume = 1f;
    // Positive cubes only: wait this long, then play the sound.
    public float healSoundDelay = 0.5f;

    // Makes sure a cube only works once.
    private bool used = false;

    // OnTriggerEnter2D() runs when something walks into the cube. If it is the player, it plays the sound
    // and applies whichever effect this cube is set up for.
    void OnTriggerEnter2D(Collider2D other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;

        // Poison cubes hand their sound to the player so it can be stopped later,
        // and healing cubes play theirs after a delay, so neither plays the sound right here.
        bool poisonCube = cubeType == CubeType.Negative && isPoison && !isFire;
        bool delayedSound = cubeType == CubeType.Positive && healSoundDelay > 0f;

        if (sound != null && !poisonCube && !delayedSound)
            AudioSource.PlayClipAtPoint(sound, transform.position, volume);

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        Debug.Log("Cube hit. PlayerHealth found: " + (health != null));

        if (health != null)
        {
            if (cubeType == CubeType.Positive)
                // Also cures poison and stops its sound.
                health.Heal(healthAmount);
            else if (isFire)
                health.ApplyFire(fireDamagePerTick, fireTicks, fireInterval);
            else if (isPoison)
                health.ApplyPoison(poisonDamagePerTick, poisonTicks, poisonInterval,
                                   sound, volume, loopPoisonSound);
            else
                health.TakeDamage(healthAmount);
        }

        // Healing cubes stay around (hidden) until their sound has played
        if (delayedSound)
        {
            StartCoroutine(PlayDelayedThenDestroy());
            return;
        }

        Destroy(gameObject);
    }

    // PlayDelayedThenDestroy() hides the cube so it looks picked up, waits healSoundDelay seconds,
    // plays the heal sound, and then destroys the cube. The healing itself already happened instantly.
    IEnumerator PlayDelayedThenDestroy()
    {
        // Hide the cube so it looks picked up while we wait
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        yield return new WaitForSeconds(healSoundDelay);

        if (sound != null)
            AudioSource.PlayClipAtPoint(sound, transform.position, volume);

        Destroy(gameObject);
    }
}