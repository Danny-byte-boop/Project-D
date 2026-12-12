using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    public Dialogue dialogue;
    [TextArea(2, 5)] public string[] lines;
    public bool triggerOnce = true;

    private bool played = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggerOnce && played) return;
        if (Dialogue.IsActive) return;

        played = true;
        dialogue.Begin(lines);
    }
}
