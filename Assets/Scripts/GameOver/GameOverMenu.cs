using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    [Header("Nombres exactos de tus escenas en Build Settings")]
    public string gameSceneName = "SampleScene";
    public string mainMenuSceneName = "MainMenu";

    [Header("Audio")]
    public bool isVictory = false;
    public bool stopMusicOnVictory = true;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (AudioManager.Instance != null)
        {
            if (isVictory)
            {
                if (stopMusicOnVictory)
                    AudioManager.Instance.StopMusic();

                AudioManager.Instance.PlayVictory();
            }
            else
            {
                AudioManager.Instance.PlayGameOverMusic();
            }
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }
}