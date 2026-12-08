using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Collections;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Rôle : seul point d'entrée du réseau AVANT la partie.
// L'UI appelle ses méthodes publiques et écoute ses événements.
// Il ne touche jamais directement aux éléments d'UI.
public class ConnectionManager : MonoBehaviour
{
    // =====================================================================
    // ÉTAPE 1 — Singleton persistant
    // =====================================================================

    // TODO 1.1 : propriété statique "Instance" (lecture publique, écriture privée)
    public static ConnectionManager Instance {get; private set;}
    // TODO 1.2 : dans Awake()
    void Awake()
    {
    //   - si une Instance existe déjà → détruire ce GameObject et sortir
        if (Instance != null) { Destroy(gameObject); return; }
    //   - sinon → Instance = this
        Instance = this;
    
    //   - garder l'objet entre les scènes (indice : DontDestroyOnLoad)
        DontDestroyOnLoad(gameObject);
    }
    // ✅ Test : lance le jeu, change de scène à la main → l'objet doit rester
    //    dans la Hierarchy, sous "DontDestroyOnLoad"


    // =====================================================================
    // ÉTAPE 2 — Constantes, état et événements pour l'UI
    // =====================================================================

    //constante de la scène de jeu
    public const string SceneJeu = "Game";

    //constante de la scène de menu
    public const string SceneMenu = "MainMenu";    
    //constante avec le minimum de joueurs
    public const int MinJoueurs = 2;

    // TODO 2.1 : constante MaxJoueurs = 4
    public const int MaxJoueurs = 4;
    // TODO 2.2 : constante avec le nom EXACT de la scène du lobby (majuscules comprises)
    public const string SceneLobby = "Lobby";
    // TODO 2.3 : propriété CodePartie (string, lecture publique)
    public string CodePartie {get; private set;}
    // TODO 2.4 : booléen PartieLancee (servira à refuser les connexions après le lancement)
    bool partieLancee;
    //Ajout network pour lancer la partie en pret
    private readonly Dictionary<ulong, bool> joueursPrets = new();

    public IReadOnlyDictionary<ulong, bool> JoueursPrets => joueursPrets;

    private const string MessagePret = "LobbyReady";
    private const string MessageEtat = "LobbyState";
    private const string MessageDemande = "LobbyRequest";

    public event Action OnLobbyModifie;

    public bool TousLesJoueursPrets
    {
        get
        {
            if (joueursPrets.Count < MinJoueurs)
                return false;

            foreach (bool pret in joueursPrets.Values)
            {
                if (!pret)
                    return false;
            }

            return true;
        }
    }
    // TODO 2.5 : événements que l'UI écoutera (indice : event Action<string>)
    //   - OnCodePret  → le code à afficher chez l'hôte
    public event Action<string> OnCodePret;
    //   - OnErreur    → un message d'erreur lisible par un joueur
    public event Action<string> OnErreur;

    //message du retour au menu
    public string MessageRetour {get; private set;}


    // =====================================================================
    // ÉTAPE 3 — Services Unity (obligatoire avant tout appel à Relay)
    // =====================================================================

    // TODO 3.1 : méthode privée async Task InitialiserServicesAsync()
    async Task InitialiserServicesAsync()
    {
    //   - initialiser Unity Services SI ce n'est pas déjà fait
    //     (indice : UnityServices.State, UnityServices.InitializeAsync)
    if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }
    //   - se connecter anonymement SI ce n'est pas déjà fait
    //     (indice : AuthenticationService.Instance.IsSignedIn / SignInAnonymouslyAsync)
    if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    //   Pourquoi les "si" : la méthode sera appelée à chaque Créer/Rejoindre
    }
    // TODO 3.2 : petit raccourci privé pour récupérer le UnityTransport
    //   (indice : NetworkManager.Singleton.GetComponent<...>())
    UnityTransport Transport => NetworkManager.Singleton.GetComponent<UnityTransport>();
    

    // =====================================================================
    // ÉTAPE 4 — Créer une partie (hôte)
    // =====================================================================

    // TODO 4.1 : méthode publique async void CreerPartie()
    public async void CreerPartie()
    {
    //   Tout le contenu dans un try/catch → en cas d'exception : log + OnErreur
    //
    try
    {
        //   a) InitialiserServicesAsync()
        await InitialiserServicesAsync();
        //   b) créer une allocation Relay avec MaxJoueurs - 1 places
        //      (l'hôte ne compte pas) → RelayService.Instance.CreateAllocationAsync
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxJoueurs-1);
        //   c) obtenir le code à partir de l'id de l'allocation → GetJoinCodeAsync
        CodePartie = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        //   d) donner l'allocation au transport
        Transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));
        //   e) PartieLancee = false
        partieLancee = false;

        joueursPrets.Clear();
        //   f) démarrer en hôte → NetworkManager.Singleton.StartHost()
        //      si ça renvoie false → OnErreur et sortir
        if (!NetworkManager.Singleton.StartHost())
        {
            OnErreur?.Invoke("Impossible de démarrer la partie.");
            return;
        }

        EnregistrerMessagesLobby();

        joueursPrets[NetworkManager.Singleton.LocalClientId] = false;

        DiffuserEtatLobby();
        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += QuandSceneChargee;
        //   g) déclencher OnCodePret avec le code (+ Debug.Log pour tester)
        Debug.Log("Code de la partie : " + CodePartie);
        OnCodePret?.Invoke(CodePartie);
    }
    
    catch(Exception e)
        {
            Debug.LogException(e);
            OnErreur?.Invoke("Il y a eu une erreur lors du lancement de la partie.");
        }
    }
    // ✅ Test : bouton Créer → le code apparaît dans la Console et tu arrives au lobby


    // =====================================================================
    // ÉTAPE 5 — Rejoindre une partie (client)
    // =====================================================================

    // TODO 5.1 : méthode publique async void RejoindrePartie(string code)
    public async void RejoindrePartie(string code)
    {
        //   a) si le code est vide → OnErreur et sortir
        if (string.IsNullOrWhiteSpace(code))
            {
                OnErreur?.Invoke("Entrez un code valide de partie.");
                return;
            }
            //   b) try :
        try
        {
        //      - InitialiserServicesAsync()
        await InitialiserServicesAsync();
        //      - rejoindre l'allocation avec le code nettoyé (Trim + ToUpper)
        //        → RelayService.Instance.JoinAllocationAsync
        JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code.Trim().ToUpper());
        //      - donner l'allocation au transport (comme en 4.1 d)
        Transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));
        //      - démarrer en client → StartClient() ; si false → OnErreur
        if (!NetworkManager.Singleton.StartClient())
            {
                OnErreur?.Invoke("Impossible de rejoindre.");
                return;
            }
        
        joueursPrets.Clear();

        EnregistrerMessagesLobby();
        //      - PAS besoin de charger le lobby : Netcode amène le client
        //        dans la scène de l'hôte automatiquement
        }
        //   c) catch RelayServiceException → "Code invalide ou partie introuvable"
        catch (RelayServiceException e)
        {
            Debug.LogException(e);
            OnErreur?.Invoke("Code invalide ou partie introuvable.");
        }
        //   d) catch Exception → message d'erreur de connexion générique
        catch (Exception e)
        {
            Debug.LogException(e);
            OnErreur?.Invoke("Erreur de connexion. Impossible de rejoindre.");
        }
        
    }
    // ✅ Test (Multiplayer Play Mode, 2 joueurs) : Créer sur le 1er, entrer le code
    //    sur le 2e → les deux sont dans le lobby. Tester aussi un faux code.


    // =====================================================================
    // ÉTAPE 6 — Filtrer les connexions (côté hôte)
    // =====================================================================

    // TODO 6.1 : dans Start(), brancher ta méthode de vérification
    //   → NetworkManager.Singleton.ConnectionApprovalCallback = ...
    //   (rappel : "Connection Approval" doit être coché sur le NetworkManager)
    void Start()
    {
        NetworkManager.Singleton.ConnectionApprovalCallback = VerifierConnexion;
        NetworkManager.Singleton.OnClientDisconnectCallback += QuandClientDeconnecte;
        NetworkManager.Singleton.OnClientConnectedCallback += QuandJoueurConnecte;
        NetworkManager.Singleton.OnClientDisconnectCallback += QuandJoueurDeconnecte;
    }

    void QuandJoueurConnecte(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        joueursPrets[clientId] = false;

        DiffuserEtatLobby();

        Debug.Log("Joueur connecté : " + clientId);
    }

    void QuandJoueurDeconnecte(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        joueursPrets.Remove(clientId);

        DiffuserEtatLobby();

        Debug.Log("Joueur déconnecté : " + clientId);
    }


    // TODO 6.2 : méthode VerifierConnexion(ConnectionApprovalRequest, ConnectionApprovalResponse)
    void VerifierConnexion(NetworkManager.ConnectionApprovalRequest requete, NetworkManager.ConnectionApprovalResponse reponse)
    {
    //   - partie pleine ? → nombre de ConnectedClientsIds >= MaxJoueurs
    bool partiePleine = NetworkManager.Singleton.ConnectedClientsIds.Count >= MaxJoueurs;
    //   - Approved = ni pleine, ni déjà lancée
    reponse.Approved = !partiePleine && !partieLancee;
    //   - Reason = message lisible selon le cas (sinon null)
    if (partiePleine)
        {
            reponse.Reason = "La partie est pleine.";
        }
    else if (partieLancee)
        {
            reponse.Reason = "La partie a déja commencé.";
        }
    else
        {
            reponse.Reason = null;
        }
    //   - CreatePlayerObject = false  (les personnages, c'est la partie B, sur la carte)
    reponse.CreatePlayerObject = false;
    }
    // ✅ Test : 5 joueurs dans Play Mode → le 5e est refusé


    // =====================================================================
    // ÉTAPE 7 — Informer le client qui est refusé ou déconnecté
    // =====================================================================

    // TODO 7.1 : dans Start(), s'abonner à NetworkManager.Singleton.OnClientDisconnectCallback
    // TODO 7.2 : méthode QuandClientDeconnecte(ulong clientId)
    void QuandClientDeconnecte(ulong clientId)
    {
        //   - ne rien faire si on est l'hôte, ou si ce n'est pas NOUS qui sommes déconnectés
        //     (indice : IsServer, LocalClientId)
        if (NetworkManager.Singleton.IsServer || clientId != NetworkManager.Singleton.LocalClientId)
        {
            return;
        }
        //   - lire la raison → NetworkManager.Singleton.DisconnectReason
        string raison = NetworkManager.Singleton.DisconnectReason;
        //     (vide → message par défaut "Connexion perdue avec l'hôte")
        if (string.IsNullOrEmpty(raison))
        {
            RetourMenu("Connexion perdue avec l'hôte.");
            return;
        }
        //   - déclencher OnErreur avec la raison
        RetourMenu(raison);
    }
    // TODO 7.3 : dans OnDestroy(), se désabonner (si NetworkManager.Singleton n'est pas null)
    void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= QuandClientDeconnecte;
            NetworkManager.Singleton.OnClientConnectedCallback -= QuandJoueurConnecte;
            NetworkManager.Singleton.OnClientDisconnectCallback -= QuandJoueurDeconnecte;
        }
    }
    // ✅ Test : le 5e joueur voit "La partie est pleine" dans l'UI


    // =====================================================================
    // ÉTAPE 8 — Plus tard (après le lobby)
    // =====================================================================

    // TODO 8.1 : LancerPartie() — hôte seulement, 2 joueurs minimum,
    //            PartieLancee = true, charger la scène de jeu pour 
    
    void EnregistrerMessagesLobby()
    {
        var messages = NetworkManager.Singleton.CustomMessagingManager;

        messages.RegisterNamedMessageHandler(
            MessagePret, RecevoirPret);

        messages.RegisterNamedMessageHandler(
            MessageEtat, RecevoirEtatLobby);

        messages.RegisterNamedMessageHandler(
            MessageDemande, RecevoirDemandeLobby);
    }

    void DiffuserEtatLobby()
    {
        var nm = NetworkManager.Singleton;

        if (!nm.IsServer || !nm.IsListening)
            return;

        using var writer = new FastBufferWriter(
            sizeof(int) + MaxJoueurs * (sizeof(ulong) + sizeof(bool)),
            Allocator.Temp);

        writer.WriteValueSafe(joueursPrets.Count);

        foreach (var joueur in joueursPrets)
        {
            writer.WriteValueSafe(joueur.Key);
            writer.WriteValueSafe(joueur.Value);
        }

        foreach (ulong clientId in nm.ConnectedClientsIds)
        {
            if (clientId != nm.LocalClientId)
            {
                nm.CustomMessagingManager.SendNamedMessage(
                    MessageEtat, clientId, writer);
            }
        }

        OnLobbyModifie?.Invoke();
    }

    void RecevoirEtatLobby(ulong senderId, FastBufferReader reader)
    {
        var nm = NetworkManager.Singleton;

        if (nm.IsServer || senderId != NetworkManager.ServerClientId)
            return;

        reader.ReadValueSafe(out int nombreJoueurs);

        if (nombreJoueurs < 0 || nombreJoueurs > MaxJoueurs)
            return;

        joueursPrets.Clear();

        for (int i = 0; i < nombreJoueurs; i++)
        {
            reader.ReadValueSafe(out ulong clientId);
            reader.ReadValueSafe(out bool pret);

            joueursPrets[clientId] = pret;
        }

        OnLobbyModifie?.Invoke();
    }

    public void ChangerEtatPret(bool pret)
    {
    var nm = NetworkManager.Singleton;

        if (!nm.IsListening || !nm.IsConnectedClient)
            return;

        if (nm.IsHost)
        {
            if (partieLancee)
                return;

            joueursPrets[nm.LocalClientId] = pret;
            DiffuserEtatLobby();
        }
        else
        {
            using var writer = new FastBufferWriter(
                sizeof(bool), Allocator.Temp);

            writer.WriteValueSafe(pret);

            nm.CustomMessagingManager.SendNamedMessage(
                MessagePret,
                NetworkManager.ServerClientId,
                writer);
        }
    }

    void RecevoirPret(ulong senderId, FastBufferReader reader)
    {
        if (!NetworkManager.Singleton.IsServer || partieLancee)
            return;

        if (!joueursPrets.ContainsKey(senderId))
            return;

        reader.ReadValueSafe(out bool pret);

        joueursPrets[senderId] = pret;

        DiffuserEtatLobby();
    }

    public void DemanderEtatLobby()
{
    var nm = NetworkManager.Singleton;

    if (nm.IsHost)
    {
        DiffuserEtatLobby();
        return;
    }

    if (!nm.IsConnectedClient)
        return;

    using var writer = new FastBufferWriter(
        sizeof(byte), Allocator.Temp);

    writer.WriteValueSafe((byte)0);

    nm.CustomMessagingManager.SendNamedMessage(
        MessageDemande,
        NetworkManager.ServerClientId,
        writer);
}

void RecevoirDemandeLobby(
    ulong senderId, FastBufferReader reader)
    {
        if (!NetworkManager.Singleton.IsServer || partieLancee)
            return;

        if (!joueursPrets.ContainsKey(senderId))
            return;

        DiffuserEtatLobby();
    }

    public void LancerPartie()
    {
        var nm = NetworkManager.Singleton;

        if (!nm.IsHost || partieLancee)
            return;

        if (nm.ConnectedClientsIds.Count < MinJoueurs)
        {
            OnErreur?.Invoke("Il n'y a pas assez de joueurs.");
            return;
        }

        foreach (ulong clientId in nm.ConnectedClientsIds)
        {
            if (!joueursPrets.TryGetValue(clientId, out bool pret) || !pret)
            {
                OnErreur?.Invoke("Tous les joueurs doivent être prêts.");
                return;
            }
        }

        partieLancee = true;

        var statut = nm.SceneManager.LoadScene(
            SceneJeu, LoadSceneMode.Single);

        if (statut != SceneEventProgressStatus.Started)
        {
            partieLancee = false;
            OnErreur?.Invoke("Impossible de charger la partie.");
        }
    }
    // TODO 8.2 : événement OnCarteChargee pour la partie B
    //            (indice : NetworkManager.Singleton.SceneManager.OnLoadEventCompleted)
    public event Action<List<ulong>> OnMapChargee;
    void QuandSceneChargee(string nomScene, LoadSceneMode mode, List<ulong> clientsCharges, List<ulong> clientsEnRetard)             
    {
        if (nomScene != SceneJeu) {return;}
        OnMapChargee?.Invoke(clientsCharges);
    }
    
    public void Quitter()
    {
        RetourMenu();
    }

    void RetourMenu(string message = null)
    {
        MessageRetour = message;
        if (NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= QuandSceneChargee;
        }
        if (NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }
        CodePartie = null;
        partieLancee = false;

        joueursPrets.Clear();
        //load la scene du menu avec le scene manager
        //  vu que le networkmanager est shutdown
        SceneManager.LoadScene(SceneMenu);
    }

    public void RetourLobby()
    {
        var nm = NetworkManager.Singleton;

        if (!nm.IsHost || !partieLancee)
            return;

        partieLancee = false;

        foreach (ulong clientId in new List<ulong>(joueursPrets.Keys))
            joueursPrets[clientId] = false;

        var statut = nm.SceneManager.LoadScene(SceneLobby, LoadSceneMode.Single);

        if (statut != SceneEventProgressStatus.Started)
        {
            partieLancee = true;
            OnErreur?.Invoke("Impossible de retourner au lobby.");
            return;
        }

        DiffuserEtatLobby();
    }
}