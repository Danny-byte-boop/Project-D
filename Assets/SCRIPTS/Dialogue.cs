using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class Dialogue : MonoBehaviour
{
    // Other scripts (like movement) check this to know if the player should be frozen
    public static bool IsActive { get; private set; }

    [Header("UI")]
    public TextMeshProUGUI textComponent;
    public GameObject panel;            // the textbox background/panel to show and hide
    public float textSpeed = 0.03f;

    [Header("Intro scene only (leave empty in normal levels)")]
    public bool playOnStart = false;
    public string[] lines;
    public string sceneToLoadAfter = "";

    private string[] currentLines;
    private int index;

    void Start()
    {
        IsActive = false;
        textComponent.text = string.Empty;
        if (panel != null) panel.SetActive(false);

        if (playOnStart) Begin(lines);
    }

    void OnDestroy()
    {
        IsActive = false;   // statics survive scene loads, so always reset
    }

    // Call this from anywhere to play a set of lines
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

    void Update()
    {
        if (!IsActive) return;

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

    IEnumerator TypeLine()
    {
        foreach (char c in currentLines[index].ToCharArray())
        {
            textComponent.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
    }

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

    void EndDialogue()
    {
        Debug.Log("Dialogue has concluded");
        IsActive = false;
        textComponent.text = string.Empty;
        if (panel != null) panel.SetActive(false);

        if (!string.IsNullOrEmpty(sceneToLoadAfter))
            SceneManager.LoadScene(sceneToLoadAfter);
    }
}