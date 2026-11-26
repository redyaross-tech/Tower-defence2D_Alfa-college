using UnityEngine;
using UnityEngine.SceneManagement;

public class PauzeMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;                    // the panel with your buttons
    [SerializeField] private UnityEngine.UI.Button resumeButton;       // optional
    [SerializeField] private UnityEngine.UI.Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPaused;

    void Start()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;

        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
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
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}