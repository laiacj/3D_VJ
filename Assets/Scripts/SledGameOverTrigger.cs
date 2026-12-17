using UnityEngine;
using UnityEngine.SceneManagement;

public class SledGameOverTrigger : MonoBehaviour
{
    [Header("Configuración de Game Over")]
    public string gameOverSceneName = "GameOver";
    public float delayBeforeLoad = 0.5f; // Pequeña pausa opcional antes de cambiar

    private bool isLoading = false;

    // Llama a este método desde tu script de vida cuando las vidas lleguen a 0
    public void TriggerGameOver()
    {
        if (isLoading) return;
        isLoading = true;

        Time.timeScale = 1f;
        Invoke(nameof(LoadGameOverScene), delayBeforeLoad);
    }

    private void LoadGameOverScene()
    {
        SceneManager.LoadScene(gameOverSceneName);
    }
}