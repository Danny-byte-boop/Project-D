using UnityEngine;
using UnityEngine.SceneManagement;
public class MainMenuButtonsManagement : MonoBehaviour
{
    //StartGame() is for when you hit the ready button; it automatically starts the game.
    public void StartGame()
    {
        SceneManager.LoadSceneAsync("Sound Effect Level");
    }
    //This instance of BackButton() method brings you back to the Main Menu.
    public void BackButton()
    {
        SceneManager.LoadSceneAsync("Main Menu");
    }
    //GuideButton() brings the player to the Controls Menu Scene.
    public void ControlsButton()
    {
        SceneManager.LoadSceneAsync("Controls Menu");
    }
    //MainStoryButton() brings the player to the Plot Menu Scene
    public void ThePlotButton()
    {
        SceneManager.LoadSceneAsync("The Plot Menu");
    }
    public void OptionsButton()
    {
        SceneManager.LoadSceneAsync("Options Menu");
    }
    //EndCreditsButton() brings you to the End Credits Scene
    public void EndCreditsButton()
    {
        SceneManager.LoadSceneAsync("End Credits");
    }
}
