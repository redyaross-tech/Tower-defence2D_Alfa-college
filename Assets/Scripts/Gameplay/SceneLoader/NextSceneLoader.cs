using UnityEngine;
using Utilities.Inspector;
using UnityEngine.SceneManagement;

namespace UIToolkitDemo
{
    public class NextSceneLoader
    {
        public void LoadNextScene(SceneField sceneToLoad)
        {
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}
