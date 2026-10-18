using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LobbyMenu : MonoBehaviour
{
    [Header("Panneaux")]
    [SerializeField] private GameObject subMenuPanel;
    [SerializeField] private GameObject lobbyPanel;

    [Header("Sous-menu")]
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private Button creerButton;
    [SerializeField] private Button rejoindreButton;

    [Header("Lobby")]
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private TMP_Text pretText;
    [SerializeField] private GameObject lancerButton;

    [Header("Commun")]
    [SerializeField] private TMP_Text messageText;

    // static : survit à un rechargement de la scène
    private static string codeRejoint;

    private bool estPret = false;

    private void Start()
    {
        if (ConnectionManager.Instance == null)
        {
            Debug.LogError("Aucun ConnectionManager dans la scène.");
            return;
        }

        ConnectionManager.Instance.OnCodePret += QuandCodePret;
        ConnectionManager.Instance.OnErreur += QuandErreur;
        NetworkManager.Singleton.OnClientConnectedCallback += QuandClientConnecte;

        // Si on est déjà connecté (scène rechargée), on va direct au lobby
        if (EstConnecte())
        {
            AfficherLobby(CodeActuel());
        }
        else
        {
            AfficherSousMenu();
        }
    }

    private void OnDestroy()
    {
        // ConnectionManager survit aux scènes : il faut se désabonner,
        // sinon il appellera un LobbyMenu détruit
        if (ConnectionManager.Instance != null)
        {
            ConnectionManager.Instance.OnCodePret -= QuandCodePret;
            ConnectionManager.Instance.OnErreur -= QuandErreur;
        }

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= QuandClientConnecte;
        }
    }

    // --- Boutons du sous-menu ---

    public void CreerLobby()
    {
        AfficherMessage("Création de la partie...");
        ActiverBoutons(false);
        ConnectionManager.Instance.CreerPartie();
    }

    public void RejoindreLobby()
    {
        string code = codeInput.text.Trim().ToUpper();

        if (string.IsNullOrEmpty(code))
        {
            AfficherMessage("Entrez un code de partie.");
            return;
        }

        codeRejoint = code;
        AfficherMessage("Connexion...");
        ActiverBoutons(false);
        ConnectionManager.Instance.RejoindrePartie(code);
    }

    public void RetourMenuPrincipal()
    {
        SceneManager.LoadSceneAsync("MainMenu");
    }

    // --- Boutons du lobby ---

    public void QuitterLobby()
    {
        ConnectionManager.Instance.Quitter();
    }

    public void BasculerPret()
    {
        // Local seulement : rien côté réseau pour l'instant
        estPret = !estPret;
        pretText.text = estPret ? "PAS PRÊT" : "PRÊT";
    }

    public void Lancer()
    {
        ConnectionManager.Instance.LancerPartie();
    }

    // --- Réactions au réseau ---

    private void QuandCodePret(string code)
    {
        AfficherLobby(code);
    }

    private void QuandClientConnecte(ulong clientId)
    {
        // Seulement pour le client qui vient de rejoindre, pas pour l'hôte
        if (NetworkManager.Singleton.IsHost) return;
        if (clientId != NetworkManager.Singleton.LocalClientId) return;

        AfficherLobby(codeRejoint);
    }

    private void QuandErreur(string message)
    {
        AfficherMessage(message);
        ActiverBoutons(true);
    }

    // --- Interne ---

    private bool EstConnecte()
    {
        NetworkManager nm = NetworkManager.Singleton;
        return nm != null && (nm.IsHost || nm.IsConnectedClient);
    }

    private string CodeActuel()
    {
        return NetworkManager.Singleton.IsHost
            ? ConnectionManager.Instance.CodePartie
            : codeRejoint;
    }

    private void AfficherLobby(string code)
    {
        codeText.text = "CODE : " + code;
        estPret = false;
        pretText.text = "PRÊT";
        lancerButton.SetActive(NetworkManager.Singleton.IsHost);
        AfficherMessage("");
        subMenuPanel.SetActive(false);
        lobbyPanel.SetActive(true);
    }

    private void AfficherSousMenu()
    {
        codeInput.text = "";
        AfficherMessage("");
        ActiverBoutons(true);
        lobbyPanel.SetActive(false);
        subMenuPanel.SetActive(true);
    }

    private void AfficherMessage(string message)
    {
        messageText.text = message;
    }

    private void ActiverBoutons(bool actif)
    {
        creerButton.interactable = actif;
        rejoindreButton.interactable = actif;
    }
}