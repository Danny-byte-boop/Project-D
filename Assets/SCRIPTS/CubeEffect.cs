using UnityEngine;
using System.Collections;

public class CubeEffect : MonoBehaviour
{
    public enum CubeType { Positive, Negative }

    [Header("Effect")]
    public CubeType cubeType = CubeType.Positive;
    public int healthAmount = 10;   // heals if Positive, damages if Negative

    [Header("Poison (Negative cubes only)")]
    public bool isPoison = false;
    public int poisonDamagePerTick = 5;
    public int poisonTicks = 5;
    public float poisonInterval = 1f;
    public bool loopPoisonSound = false;

    [Header("Fire (Negative cubes only)")]
    public bool isFire = false;
    public int fireDamagePerTick = 8;
    public int fireTicks = 6;
    public float fireInterval = 0.75f;

    [Header("Sound")]
    public AudioClip sound;
    [Range(0f, 1f)] public float volume = 1f;
    public float healSoundDelay = 0.5f;   // Positive cubes only

    private bool used = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;

        bool poisonCube = cubeType == CubeType.Negative && isPoison && !isFire;
        bool delayedSound = cubeType == CubeType.Positive && healSoundDelay > 0f;

        if (sound != null && !poisonCube && !delayedSound)
            AudioSource.PlayClipAtPoint(sound, transform.position, volume);

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        Debug.Log("Cube hit. PlayerHealth found: " + (health != null));

        if (health != null)
        {
            if (cubeType == CubeType.Positive)
                health.Heal(healthAmount);   // also cures poison and stops its sound
            else if (isFire)
                health.ApplyFire(fireDamagePerTick, fireTicks, fireInterval);
            else if (isPoison)
                health.ApplyPoison(poisonDamagePerTick, poisonTicks, poisonInterval,
                                   sound, volume, loopPoisonSound);
            else
                health.TakeDamage(healthAmount);
        }

        if (delayedSound)
        {
            StartCoroutine(PlayDelayedThenDestroy());
            return;
        }

        Destroy(gameObject);
    }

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