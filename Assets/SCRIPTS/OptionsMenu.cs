using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// OptionsMenu goes on an empty object in the Options Menu scene. It connects the sliders and the toggle on
/// the screen to the game's settings:
///  - Master volume slider: controls the volume of all audio in the game.
///  - Music volume slider: controls only the background music (through the AudioManager).
///  - Fullscreen toggle: switches between fullscreen and windowed (this only shows in a built game,
///    not in the Unity editor).
/// Every setting is saved with PlayerPrefs, so it is remembered the next time the game is opened.
/// The AudioManager also loads the saved volumes when the game starts, so the settings work from the very
/// first scene even if the player never opens this menu.
/// Setup: add two Sliders (Min Value 0, Max Value 1, Whole Numbers off) and one Toggle to the Canvas, then
/// drag them into the slots below. The AudioManager needs a SetMusicVolume() method for the music slider.
/// </summary>
public class OptionsMenu : MonoBehaviour
{
    // The slider that controls the volume of everything
    public Slider masterSlider;
    // The slider that controls only the music
    public Slider musicSlider;
    // The checkbox for fullscreen
    public Toggle fullscreenToggle;

    // Start() puts the sliders and toggle where the player left them last time, then listens for changes.
    void Start()
    {
        // Load the saved volumes (the 1f is the default, so the first time the game runs it starts at full volume)
        masterSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
        musicSlider.value = PlayerPrefs.GetFloat("MusicVolume", 1f);
        // Show the toggle as checked if the game is currently fullscreen
        fullscreenToggle.isOn = Screen.fullScreen;

        // Whenever the player moves a slider or clicks the toggle, call the matching method below
        masterSlider.onValueChanged.AddListener(SetMasterVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    // SetMasterVolume() changes the volume of all audio (music and sound effects) and saves it.
    public void SetMasterVolume(float value)
    {
        // AudioListener.volume is the master volume, from 0 (silent) to 1 (full)
        AudioListener.volume = value;
        // Save the setting so it is remembered next time
        PlayerPrefs.SetFloat("MasterVolume", value);
    }

    // SetMusicVolume() changes only the background music volume and saves it.
    public void SetMusicVolume(float value)
    {
        // Pass the new volume to the AudioManager, which owns the music AudioSource.
        // The null check keeps this from crashing if the AudioManager isn't in the scene.
        if (AudioManager.instance != null) AudioManager.instance.SetMusicVolume(value);
        // Save the setting so it is remembered next time
        PlayerPrefs.SetFloat("MusicVolume", value);
    }

    // SetFullscreen() switches between fullscreen and windowed mode.
    public void SetFullscreen(bool isFullscreen)
    {
        // This only has a visible effect in a built game, not in the editor
        Screen.fullScreen = isFullscreen;
    }
}