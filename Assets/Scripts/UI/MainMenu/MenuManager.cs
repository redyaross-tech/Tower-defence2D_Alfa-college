using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private GameObject stageSelectorCanvas;
    [SerializeField] private StageSelectUI stageSelectUI;

    void Start()
    {
        stageSelectUI.OnBackClicked += BackToMainMenu;
        stageSelectUI.OnStageSelected += LoadStage;

        Debug.Log("MenuManager initialized successfully.");
    }

    public void OpenStageSelector()
    {
        mainMenuCanvas.SetActive(false);
        stageSelectorCanvas.SetActive(true);
    }

    public void BackToMainMenu()
    {
        stageSelectorCanvas.SetActive(false);
        mainMenuCanvas.SetActive(true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadStage(int stageNumber)
    {
        string sceneName = "Stage" + stageNumber;

        Debug.Log("Attempting to load scene: " + sceneName);

        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogError("Scene not found or not included in Build Profiles: " + sceneName);
        }
    }
}