using UnityEngine;
using UnityEngine.SceneManagement;

public class Submenu : MonoBehaviour
{
    public void CreerLobby()
    {
        SceneManager.LoadSceneAsync(2);
    }

    public void Retour()
    {
        SceneManager.LoadSceneAsync(0);
    }
}
