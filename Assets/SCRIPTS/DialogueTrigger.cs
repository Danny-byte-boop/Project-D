using UnityEngine;

/// <summary>
/// DialogueTrigger goes on an empty object with a Box Collider 2D (Is Trigger checked) placed wherever you
/// want a conversation to start. When the player walks into the zone, the lines typed into this script are
/// sent to the Dialogue textbox, and the player is frozen until they have read all of them.
/// Drag the object that has the Dialogue script into the Dialogue slot. With Trigger Once checked, the
/// conversation only plays the first time.
/// </summary>
public class DialogueTrigger : MonoBehaviour
{
    // The Dialogue object that shows the textbox.
    public Dialogue dialogue;
    // The conversation, one entry per textbox.
    [TextArea(2, 5)] public string[] lines;
    public bool triggerOnce = true;

    private bool played = false;

    // OnTriggerEnter2D() runs when something enters the zone. If it is the player (and the zone hasn't
    // already played, and no other dialogue is open), it starts the conversation with Begin().
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggerOnce && played) return;
        if (Dialogue.IsActive) return;

        played = true;
        dialogue.Begin(lines);
    }
}