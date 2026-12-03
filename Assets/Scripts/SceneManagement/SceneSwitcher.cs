using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Button))]
public class SceneSwitcher : MonoBehaviour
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
}