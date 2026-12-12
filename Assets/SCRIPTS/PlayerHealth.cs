using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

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
    public GameObject flameVisual;
    public AudioClip extinguishSound;
    [Range(0f, 1f)] public float extinguishVolume = 1f;

    private Coroutine poisonRoutine;
    private Coroutine fireRoutine;
    private AudioSource poisonAudio;

    public bool IsOnFire { get { return fireRoutine != null; } }

    void Awake()
    {
        poisonAudio = gameObject.AddComponent<AudioSource>();
        poisonAudio.playOnAwake = false;
    }

    // Start() sets DIRK's currentHealth = maxHealth and updates the hearts.
    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
        if (flameVisual != null) flameVisual.SetActive(false);
    }

    // ---------- Damage and healing ----------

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

    public void Heal(int amount)
    {
        CurePoison();

        Debug.Log("Heal called with " + amount + ". Before: " + currentHealth);
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        Debug.Log("After: " + currentHealth);
        UpdateHealthUI();
    }

    // ---------- Poison ----------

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
        poisonAudio.Stop();   // poison wore off on its own
    }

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

    public void ApplyFire(int damagePerTick, int ticks, float interval)
    {
        if (fireRoutine != null) StopCoroutine(fireRoutine);
        fireRoutine = StartCoroutine(FireCoroutine(damagePerTick, ticks, interval));
        if (flameVisual != null) flameVisual.SetActive(true);
    }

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

    // Die() loads the End Screen so the player can retry.
    void Die()
    {
        Debug.Log("DIRK has DIED!! Loading:" + deathScene);
        SceneManager.LoadScene(deathScene);
    }

    // UpdateHealthUI() updates the hearts automatically when health changes.
    void UpdateHealthUI()
    {
        if (healthBars == null || healthBars.Length == 0) return;

        float healthPercentage = (float)currentHealth / maxHealth;
        int fullHearts = Mathf.FloorToInt(healthPercentage * healthBars.Length);
        bool hasPartial = (healthPercentage * healthBars.Length) > fullHearts;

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





