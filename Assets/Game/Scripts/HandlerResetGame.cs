using UnityEngine;
using UnityEngine.SceneManagement;

public class HandlerResetGame : MonoBehaviour
{
    /// <summary>
    /// Полностью перезагружает текущую активную сцену.
    /// </summary>
    public void ReloadCurrentScene()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
    }
}
