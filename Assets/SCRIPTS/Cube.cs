using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int score = 0;
    public int lives = 3;

    void Awake()
    {
        Instance = this;
    }

    public void AddScore(int amount)
    {
        score += amount;
        Debug.Log("Score: " + score);
    }

    public void PlayerHitBad()
    {
        lives--;
        Debug.Log("Hit a bad cube! Lives: " + lives);

        if (lives <= 0)
        {
            Debug.Log("Game over");
            // Load your death screen here, e.g. SceneManager.LoadScene("Death Screen");
        }
    }
}
