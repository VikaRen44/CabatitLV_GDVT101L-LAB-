using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    public void Retry()
    {
        Time.timeScale = 1f;

        // ✅ Retry CURRENT level (do not advance)
        if (LevelSystem.Instance != null)
        {
            LevelSystem.Instance.ReloadCurrentLevel(0f);
            return;
        }

        // fallback
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}