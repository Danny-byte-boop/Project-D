using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>
/// Dialogue is the dynamic textbox. One Dialogue object stays in the scene (put this script on the Canvas or
/// an empty manager object, NOT on the panel itself, because a hidden object can't run its own Update).
/// Other scripts start a conversation by calling Begin() with an array of lines, and DialogueTrigger zones
/// do this when the player walks into them. The lines are typed out one letter at a time, and the player
/// clicks the left mouse button to finish a line or move on to the next one.
/// While a dialogue is open, Dialogue.IsActive is true, and the player, enemies, and poison/fire timers
/// check it so they freeze until the player has read everything.
/// For an intro scene, check Play On Start, fill in Lines, and type a Scene To Load After.
/// </summary>
public class Dialogue : MonoBehaviour
{
    // Other scripts (movement, enemies, health) check this to know if they should be frozen
    public static bool IsActive { get; private set; }

    [Header("UI")]
    // The text that the letters are typed into.
    public TextMeshProUGUI textComponent;
    // The textbox background, shown and hidden as needed.
    public GameObject panel;
    // Seconds between letters (0 shows the whole line at once).
    public float textSpeed = 0.03f;

    [Header("Intro scene only (leave empty in normal levels)")]
    public bool playOnStart = false;
    public string[] lines;
    public string sceneToLoadAfter = "";

    // The lines of the conversation that is playing right now.
    private string[] currentLines;
    // Which line we are on.
    private int index;

    // Start() hides the textbox, and starts the lines typed in the Inspector if Play On Start is checked.
    void Start()
    {
        IsActive = false;
        textComponent.text = string.Empty;
        if (panel != null) panel.SetActive(false);

        if (playOnStart) Begin(lines);
    }

    // OnDestroy() resets the flag because static values survive scene loads.
    void OnDestroy()
    {
        IsActive = false;
    }

    // Begin() starts a conversation from anywhere. It shows the textbox, freezes the game by setting
    // IsActive, and starts typing the first line. It does nothing if a conversation is already playing.
    public void Begin(string[] newLines)
    {
        if (IsActive || newLines == null || newLines.Length == 0) return;

        currentLines = newLines;
        index = 0;
        IsActive = true;

        if (panel != null) panel.SetActive(true);
        textComponent.text = string.Empty;
        StartCoroutine(TypeLine());
    }

    // Update() makes the textbox go to the next line when the player hits the left mouse button. If the
    // line is still being typed, the click finishes it instantly instead.
    void Update()
    {
        if (!IsActive || PauseMenu.IsPaused) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (textComponent.text == currentLines[index])
            {
                NextLine();
            }
            else
            {
                StopAllCoroutines();
                textComponent.text = currentLines[index];
            }
        }
    }

    // TypeLine() adds the current line to the textbox one letter at a time, waiting textSpeed seconds
    // between each letter, which creates the typewriter effect.
    IEnumerator TypeLine()
    {
        foreach (char c in currentLines[index].ToCharArray())
        {
            textComponent.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
    }

    // NextLine() grabs the next line from the dialogue that I manually wrote. When there are no lines left,
    // the dialogue ends.
    void NextLine()
    {
        if (index < currentLines.Length - 1)
        {
            index++;
            textComponent.text = string.Empty;
            StartCoroutine(TypeLine());
        }
        else
        {
            EndDialogue();
        }
    }

    // EndDialogue() hides the textbox and unfreezes the game. If a Scene To Load After was set (for the
    // intro scene), it loads that scene.
    void EndDialogue()
    {
        Debug.Log("Dialogue has concluded");
        IsActive = false;
        textComponent.text = string.Empty;
        if (panel != null) panel.SetActive(false);

        if (!string.IsNullOrEmpty(sceneToLoadAfter))
            SceneManager.LoadScene(sceneToLoadAfter);
    }

    // https://www.youtube.com/watch?v=8oTYabhj248 this is my source. It helped me with being able to do
    // the dynamic textbox
}