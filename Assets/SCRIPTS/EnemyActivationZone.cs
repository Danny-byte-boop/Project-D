using UnityEngine;

/// <summary>
/// EnemyActivationZone goes on an empty object with a Box Collider 2D (Is Trigger checked) that covers an
/// area of the level. When the player walks into the zone, every enemy in the Enemies list is told to start
/// chasing the player. Until then the enemies stand still. With Trigger Once checked, the zone only works
/// the first time the player enters it.
/// </summary>
public class EnemyActivationZone : MonoBehaviour
{
    // Drag each enemy from the Hierarchy into this list.
    public EnemyChase[] enemies;
    public bool triggerOnce = true;

    private bool triggered = false;

    // OnTriggerEnter2D() runs when something enters the zone. If it is the player, it wakes up every enemy
    // in the list by calling StartChasing() on them.
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggerOnce && triggered) return;
        triggered = true;

        foreach (EnemyChase enemy in enemies)
        {
            // The null check protects against enemies that were already defeated and destroyed
            if (enemy != null) enemy.StartChasing();
        }
    }
}