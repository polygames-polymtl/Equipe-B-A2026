using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LobbyMenu : MonoBehaviour
{
    [Header("Panneaux")]
    [SerializeField] private GameObject subMenuPanel;
    [SerializeField] private GameObject lobbyPanel;

    [Header("Sous-menu")]
    [SerializeField] private TMP_InputField codeInput;

    [Header("Lobby")]
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private TMP_Text pretText;

    private const string Caracteres = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int LongueurCode = 6;

    private bool estPret = false;

    private void Start()
    {
        AfficherSousMenu();
    }

    // --- Sous-menu ---

    public void CreerLobby()
    {
        AfficherLobby(GenererCode());
    }

    public void RejoindreLobby()
    {
        string code = codeInput.text.Trim().ToUpper();

        if (string.IsNullOrEmpty(code))
        {
            Debug.Log("Aucun code saisi");
            return;
        }

        AfficherLobby(code);
    }

    public void RetourMenuPrincipal()
    {
        SceneManager.LoadSceneAsync("MainMenu");
    }

    // --- Lobby ---

    public void QuitterLobby()
    {
        AfficherSousMenu();
    }

    public void BasculerPret()
    {
        estPret = !estPret;
        pretText.text = estPret ? "PAS PRÊT" : "PRÊT";
    }

    public void Lancer()
    {
        // Temporaire : chargement local, sera remplacé par le lancement réseau
        SceneManager.LoadSceneAsync("Game");
    }

    // --- Interne ---

    private void AfficherLobby(string code)
    {
        codeText.text = "CODE : " + code;
        estPret = false;
        pretText.text = "PRÊT";
        subMenuPanel.SetActive(false);
        lobbyPanel.SetActive(true);
    }

    private void AfficherSousMenu()
    {
        codeInput.text = "";
        lobbyPanel.SetActive(false);
        subMenuPanel.SetActive(true);
    }

    private string GenererCode()
    {
        char[] code = new char[LongueurCode];
        for (int i = 0; i < LongueurCode; i++)
        {
            code[i] = Caracteres[Random.Range(0, Caracteres.Length)];
        }
        return new string(code);
    }
}