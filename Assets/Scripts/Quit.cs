using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class Buttons : MonoBehaviour
{
    public void quit()
    {
        GetComponent<Button>().onClick.AddListener(QuitGame);
    }

    public void QuitGame()
    {
if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
else
        Application.Quit();
endif
    }
}