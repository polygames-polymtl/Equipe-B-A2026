using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{

    public void PlayButton()
    {
        SceneManager.LoadSceneAsync(1);
    }

    public void QuitButton()
    {
        Application.Quit();
    }


}
