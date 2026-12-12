using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// EndZone goes on an empty object at the end of the level, with a Box Collider 2D (Is Trigger checked)
/// covering the finish area. When the player has been standing inside the trigger for the Hold Time, they
/// freeze and the End Credits scene loads. Players Required is how many characters must be inside at once
/// (1 for this game). The credits scene must be added under File > Build Profiles > Scene List.
/// </summary>
public class EndZone : MonoBehaviour
{
    // This is how many players must be inside the EndZone to bring up the End Credits Scene
    [SerializeField] int playersRequired = 1;
    // This is how long the player must stay in the zone
    [SerializeField] float holdTime = 0.5f;
    // This just has a string for the End Credits Scene
    [SerializeField] string creditsSceneName = "End Credits";
    // There is a short pause before the scene changes
    [SerializeField] float loadDelay = 0.5f;

    // The players that are currently inside the EndZone
    readonly HashSet<TopDownMovement> inside = new HashSet<TopDownMovement>();
    // This keeps track of how long the player has been inside
    float timer;
    // This is true once the credits have been started
    bool triggered;

    // OnTriggerEnter2D() runs when a player's collider enters the zone, and adds them to the list.
    void OnTriggerEnter2D(Collider2D other)
    {
        var p = other.GetComponentInParent<TopDownMovement>();
        if (p != null) inside.Add(p);
    }

    // OnTriggerExit2D() runs when a player's collider leaves the zone, and removes them from the list.
    void OnTriggerExit2D(Collider2D other)
    {
        var p = other.GetComponentInParent<TopDownMovement>();
        if (p != null) inside.Remove(p);
    }

    // Update() counts up while enough players are inside, and starts the credits once they have stayed
    // long enough. If the player leaves, the timer starts over.
    void Update()
    {
        if (triggered) return;

        if (inside.Count >= playersRequired)
        {
            timer += Time.deltaTime;
            if (timer >= holdTime) StartCredits();
        }
        else
        {
            timer = 0f;
        }
    }

    // StartCredits() freezes the player (stops any sliding and turns off their input), then loads the
    // credits after a short pause using Invoke().
    void StartCredits()
    {
        triggered = true;

        foreach (var p in FindObjectsByType<TopDownMovement>(FindObjectsSortMode.None))
        {
            var rb = p.GetComponent<Rigidbody2D>();
            // This stops any sliding
            if (rb != null) rb.linearVelocity = Vector2.zero;
            // No more input is allowed
            p.enabled = false;
        }

        Invoke(nameof(LoadCredits), loadDelay);
    }

    // LoadCredits() loads the End Credits scene, and you beat the game, CONGRATS!
    void LoadCredits()
    {
        SceneManager.LoadScene(creditsSceneName);
    }
}