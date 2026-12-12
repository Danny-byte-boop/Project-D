using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>
/// PauseMenu shows and hides the pause panel and freezes the game. Put this script on an object that stays
/// active (like an empty PauseManager), NOT on the pause panel itself, because a hidden object can't run
/// Update() to unpause. Pressing Escape (or Start on a gamepad) pauses and unpauses. Pausing sets
/// Time.timeScale to 0, which freezes movement, enemies, and the poison/fire timers, and pauses all audio.
/// The buttons on the panel call Resume(), LoadMainMenu(), and QuitGame() through their On Click () lists.
/// Other scripts check PauseMenu.IsPaused so they ignore input while the game is paused.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    // Other scripts check this so they can ignore input while paused
    public static bool IsPaused { get; private set; }

    // The panel that holds the buttons.
    public GameObject pausePanel;
    // Type your menu scene's exact name.
    public string mainMenuScene = "MainMenu";

    // Start() makes sure the game always begins unpaused with the panel hidden.
    void Start()
    {
        Resume();
    }

    // OnDestroy() resets time and audio, because timeScale and AudioListener.pause survive scene loads.
    // Without this, the next scene could start frozen.
    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;
    }

    // Update() watches for the pause button and toggles between paused and unpaused.
    void Update()
    {
        bool pressed =
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        if (pressed)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    // Pause() freezes the game, pauses the audio (including looping sounds like the poison sound),
    // and shows the pause panel.
    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        pausePanel.SetActive(true);
    }

    // Resume() unfreezes the game and hides the pause panel. This is also what the Resume button calls.
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        pausePanel.SetActive(false);
    }

    // LoadMainMenu() resets the time first (so the menu isn't frozen) and then loads the main menu scene.
    public void LoadMainMenu()
    {
        Resume();
        SceneManager.LoadScene(mainMenuScene);
    }

    // QuitGame() closes the game. This does nothing inside the Unity editor, only in a built game.
    public void QuitGame()
    {
        Debug.Log("Quit game");
        Application.Quit();
    }
}