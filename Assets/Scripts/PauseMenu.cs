using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public string mainMenuSceneName = "MainMenu";
    public SledWeapons sledWeapons; // Arrastra el trineo aquí (o se buscará solo)

    bool isPaused = false;

    void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (sledWeapons == null)
            sledWeapons = FindObjectOfType<SledWeapons>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
            pausePanel.transform.SetAsLastSibling(); // Lo pone siempre por encima de todo en el Canvas
        }

        if (sledWeapons != null)
            sledWeapons.enabled = false; // Apaga el láser mientras estás en pausa

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        isPaused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (sledWeapons != null)
            sledWeapons.enabled = true; // Vuelve a activar el láser

        AudioListener.pause = false;
        Time.timeScale = 1f;
    }

    public void GoToMainMenu()
    {
        AudioListener.pause = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    void OnDestroy()
    {
        AudioListener.pause = false;
    }
}