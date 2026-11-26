using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        SceneManager.LoadScene("Level1"); // or use the build index
    }

    public void QuitGame()
    {
        Debug.Log("Quit"); // Application.Quit() does nothing in the editor
        Application.Quit();
    }
}