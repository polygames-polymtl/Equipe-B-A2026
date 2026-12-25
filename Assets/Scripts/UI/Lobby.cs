using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Text;
using System.Linq;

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
    [SerializeField] private TMP_Text listeJoueursText;

    [Header("Commun")]
    [SerializeField] private TMP_Text messageText;

    // static : survit � un rechargement de la sc�ne
    private static string codeRejoint;

    private bool estPret = false;

    private void Start()
    {
        if (ConnectionManager.Instance == null)
        {
            Debug.LogError("Aucun ConnectionManager dans la sc�ne.");
            return;
        }

        ConnectionManager.Instance.OnCodePret += QuandCodePret;
        ConnectionManager.Instance.OnErreur += QuandErreur;
        ConnectionManager.Instance.OnLobbyModifie += ActualiserLobby;
        NetworkManager.Singleton.OnClientConnectedCallback += QuandClientConnecte;

        // Si on est d�j� connect� (sc�ne recharg�e), on va direct au lobby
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
        // ConnectionManager survit aux sc�nes : il faut se d�sabonner,
        // sinon il appellera un LobbyMenu d�truit
        if (ConnectionManager.Instance != null)
        {
            ConnectionManager.Instance.OnLobbyModifie -= ActualiserLobby;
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
        AfficherMessage("Cr�ation de la partie...");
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
        ConnectionManager.Instance.ChangerEtatPret(!estPret);
    }

    private void ActualiserLobby()
    {
        var cm = ConnectionManager.Instance;
        var nm = NetworkManager.Singleton;

        if (cm == null || nm == null)
            return;

        StringBuilder texte = new StringBuilder();

        int numero = 1;

        foreach (var joueur in cm.JoueursPrets.OrderBy(j => j.Key))
        {
            texte.Append("Joueur " + numero);

            if (joueur.Key == NetworkManager.ServerClientId)
                texte.Append(" (Hôte)");

            if (joueur.Key == nm.LocalClientId)
                texte.Append(" (Vous)");

            texte.Append(" : ");

            if (joueur.Value)
                texte.AppendLine("<color=green>Prêt</color>");
            else
                texte.AppendLine("<color=red>Pas prêt</color>");

            numero++;
        }

        listeJoueursText.text = texte.ToString();

        estPret = cm.JoueursPrets.TryGetValue(
            nm.LocalClientId, out bool pret) && pret;

        pretText.text = estPret ? "PAS PRÊT" : "PRÊT";

        lancerButton.SetActive(nm.IsHost);

        lancerButton.GetComponent<Button>().interactable =
            nm.IsHost && cm.TousLesJoueursPrets;
    }

    public void Lancer()
    {
        ConnectionManager.Instance.LancerPartie();
    }

    // --- R�actions au r�seau ---

    private void QuandCodePret(string code)
    {
        AfficherLobby(code);
    }

    private void QuandClientConnecte(ulong clientId)
    {
        // Seulement pour le client qui vient de rejoindre, pas pour l'h�te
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

        AfficherMessage("");

        subMenuPanel.SetActive(false);
        lobbyPanel.SetActive(true);

        ActualiserLobby();

        ConnectionManager.Instance.DemanderEtatLobby();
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