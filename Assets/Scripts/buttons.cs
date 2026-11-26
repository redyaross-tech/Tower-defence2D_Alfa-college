using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Button))]
public class Button : MonoBehaviour
{
    public void MainMenu()
    {
        SceneManager.LoadScene("MainMenu"); // or use the build index
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Level1"); // or use the build index
    }

    public void Pauze()
    {
        SceneManager.LoadScene("PauzeMenu"); // or use the build index
    }

    public void Quit()
    {
#if UNITY_EDITOR
        // Application.Quit() does nothing in the editor, so stop Play mode instead
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}