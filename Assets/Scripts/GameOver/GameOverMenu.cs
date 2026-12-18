using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    [Header("Nombres exactos de tus escenas en Build Settings")]
    public string gameSceneName = "SampleScene";
    public string mainMenuSceneName = "MainMenu";

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayGameOverMusic();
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