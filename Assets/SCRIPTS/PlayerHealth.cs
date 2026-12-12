using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// PlayerHealth keeps track of DIRK's health and shows it as hearts on the screen. It handles:
///  - Taking damage (TakeDamage) and healing (Heal). Health can never go above maxHealth.
///  - Poison and fire, which are damage over time. Each one runs as its own coroutine on the player, so
///    they keep ticking even after the cube that caused them is destroyed, and they can run at the same time.
///  - Curing poison (health cubes do this and also stop the poison sound) and putting out fire (rolling does this).
///  - Pausing the poison and fire ticks while a dialogue box is open.
///  - Loading the Death Screen when health reaches 0.
/// The hearts are updated by UpdateHealthUI() every time health changes.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;
    public string deathScene = "Death Screen";
    public Image[] healthBars;
    public Sprite fullHealth;
    public Sprite halfHealth;
    public Sprite noHealth;

    [Header("Fire")]
    // A child object with a flame sprite, turned on while burning.
    public GameObject flameVisual;
    // The whoosh when a roll puts the fire out.
    public AudioClip extinguishSound;
    [Range(0f, 1f)] public float extinguishVolume = 1f;

    // The running poison, or null if not poisoned.
    private Coroutine poisonRoutine;
    // The running fire, or null if not on fire.
    private Coroutine fireRoutine;
    // Plays the poison sound from the player so it can be stopped.
    private AudioSource poisonAudio;

    // Other scripts can ask if the player is currently burning
    public bool IsOnFire { get { return fireRoutine != null; } }

    // Awake() creates the AudioSource that plays the poison sound. It is in Awake() so it exists before
    // anything can call ApplyPoison() or CurePoison().
    void Awake()
    {
        poisonAudio = gameObject.AddComponent<AudioSource>();
        poisonAudio.playOnAwake = false;
    }

    // Start() is for when the game starts; it sets DIRK's currentHealth = maxHealth, updates the hearts,
    // and hides the flame.
    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
        if (flameVisual != null) flameVisual.SetActive(false);
    }

    // ---------- Damage and healing ----------

    // TakeDamage(int damage) allows DIRK to take damage and die from the slugs, enemies, and negative cubes.
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        Debug.Log("Player endured " + damage + " damage! Health:" + currentHealth);

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // Heal(int amount) restores health, but never above maxHealth. Healing also cures poison, which
    // stops the poison ticks and the poison sound.
    public void Heal(int amount)
    {
        CurePoison();

        Debug.Log("Heal called with " + amount + ". Before: " + currentHealth);
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        Debug.Log("After: " + currentHealth);
        UpdateHealthUI();
    }

    // ---------- Poison ----------

    // ApplyPoison() starts poison: damagePerTick damage every interval seconds, ticks times in total.
    // If a sound is given, it plays from the player so CurePoison() can stop it later.
    // Getting poisoned again restarts the timer instead of stacking.
    public void ApplyPoison(int damagePerTick, int ticks, float interval,
                            AudioClip sound = null, float volume = 1f, bool loop = false)
    {
        if (poisonRoutine != null) StopCoroutine(poisonRoutine);
        poisonRoutine = StartCoroutine(PoisonCoroutine(damagePerTick, ticks, interval));

        if (sound != null)
        {
            poisonAudio.clip = sound;
            poisonAudio.volume = volume;
            poisonAudio.loop = loop;
            poisonAudio.Play();
        }
    }

    // PoisonCoroutine() deals the poison damage one tick at a time. It waits while a dialogue box is open,
    // so the player can't be poisoned to death while reading.
    IEnumerator PoisonCoroutine(int damagePerTick, int ticks, float interval)
    {
        for (int i = 0; i < ticks; i++)
        {
            // Pause the poison timer while dialogue is open
            yield return new WaitUntil(() => !Dialogue.IsActive);
            yield return new WaitForSeconds(interval);
            TakeDamage(damagePerTick);
        }
        poisonRoutine = null;
        // Poison wore off on its own.
        poisonAudio.Stop();
    }

    // CurePoison() stops the poison damage and the poison sound right away.
    public void CurePoison()
    {
        if (poisonRoutine != null)
        {
            StopCoroutine(poisonRoutine);
            poisonRoutine = null;
            Debug.Log("Poison cured!");
        }
        poisonAudio.Stop();
    }

    // ---------- Fire ----------

    // ApplyFire() sets the player on fire. It works like poison, but it shows a flame and rolling puts it out.
    public void ApplyFire(int damagePerTick, int ticks, float interval)
    {
        if (fireRoutine != null) StopCoroutine(fireRoutine);
        fireRoutine = StartCoroutine(FireCoroutine(damagePerTick, ticks, interval));
        if (flameVisual != null) flameVisual.SetActive(true);
    }

    // FireCoroutine() deals the fire damage one tick at a time, pausing during dialogue, and hides the
    // flame when the fire burns out.
    IEnumerator FireCoroutine(int damagePerTick, int ticks, float interval)
    {
        for (int i = 0; i < ticks; i++)
        {
            // Pause the fire timer while dialogue is open
            yield return new WaitUntil(() => !Dialogue.IsActive);
            yield return new WaitForSeconds(interval);
            TakeDamage(damagePerTick);
        }
        fireRoutine = null;
        if (flameVisual != null) flameVisual.SetActive(false);
    }

    // ExtinguishFire() is called by TopDownMovement when the player rolls. If the player was actually
    // burning, it stops the damage and plays the whoosh sound.
    public void ExtinguishFire()
    {
        if (fireRoutine != null)
        {
            StopCoroutine(fireRoutine);
            fireRoutine = null;
            Debug.Log("Fire put out!");

            if (extinguishSound != null)
                AudioSource.PlayClipAtPoint(extinguishSound, transform.position, extinguishVolume);
        }
        if (flameVisual != null) flameVisual.SetActive(false);
    }

    // ---------- Death and UI ----------

    // Die() is for when DIRK dies; it loads the End Screen and the player can now retry.
    void Die()
    {
        Debug.Log("DIRK has DIED!! Loading:" + deathScene);
        SceneManager.LoadScene(deathScene);
    }

    // UpdateHealthUI() updates the hearts so that when you take damage or heal, it updates the hearts
    // automatically. Each heart is worth maxHealth / number of hearts, and a partly filled heart shows
    // the half heart sprite.
    void UpdateHealthUI()
    {
        if (healthBars == null || healthBars.Length == 0) return;

        float healthPercentage = (float)currentHealth / maxHealth;
        int fullHearts = Mathf.FloorToInt(healthPercentage * healthBars.Length);
        bool hasPartial = (healthPercentage * healthBars.Length) > fullHearts;

        // Go through every heart and give it the full, half, or empty sprite
        for (int i = 0; i < healthBars.Length; i++)
        {
            if (i < fullHearts)
            {
                healthBars[i].sprite = fullHealth;
            }
            else if (i == fullHearts && hasPartial)
            {
                healthBars[i].sprite = halfHealth;
            }
            else
            {
                healthBars[i].sprite = noHealth;
            }
        }
    }
}



