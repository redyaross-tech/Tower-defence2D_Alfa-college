using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    private static bool openStageSelectorOnNextLoad;

    [SerializeField] private GameObject mainMenuCanvas;
    [SerializeField] private GameObject stageSelectorCanvas;
    [SerializeField] private StageSelectUI stageSelectUI;

    public static void RequestStageSelectorOnNextLoad()
    {
        openStageSelectorOnNextLoad = true;
    }

    void Start()
    {
        if (mainMenuCanvas == null || stageSelectorCanvas == null)
        {
            Debug.LogError("MenuManager: assign the MainMenu and StageSelectorCanvas objects.", this);
            return;
        }

        if (stageSelectUI == null)
        {
            stageSelectUI = stageSelectorCanvas.GetComponent<StageSelectUI>();
        }

        if (stageSelectUI != null)
        {
            stageSelectUI.OnBackClicked += BackToMainMenu;
            stageSelectUI.OnStageSelected += LoadStage;
        }
        else
        {
            Debug.LogError("MenuManager: StageSelectorCanvas is missing its StageSelectUI component.", this);
        }

        if (openStageSelectorOnNextLoad)
        {
            openStageSelectorOnNextLoad = false;
            OpenStageSelector();
        }
    }

    void OnDestroy()
    {
        if (stageSelectUI != null)
        {
            stageSelectUI.OnBackClicked -= BackToMainMenu;
            stageSelectUI.OnStageSelected -= LoadStage;
        }
    }

    public void OpenStageSelector()
    {
        if (mainMenuCanvas == null || stageSelectorCanvas == null)
        {
            Debug.LogError("MenuManager: cannot open stage selection because a menu canvas is not assigned.", this);
            return;
        }

        mainMenuCanvas.SetActive(false);
        stageSelectorCanvas.SetActive(true);
    }

    public void BackToMainMenu()
    {
        if (mainMenuCanvas == null || stageSelectorCanvas == null)
        {
            Debug.LogError("MenuManager: cannot return to the main menu because a canvas is not assigned.", this);
            return;
        }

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