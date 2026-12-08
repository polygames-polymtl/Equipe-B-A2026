using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private Button replayButton;
    [SerializeField] private TMP_Text waitingText;

    private void Start()
    {
        panel.SetActive(false);
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        bool show = gm != null && gm.IsSpawned && gm.State.Value == GameState.GameOver;

        if (panel.activeSelf == show) return;

        panel.SetActive(show);
        if (show) Fill(gm);
    }

    private void Fill(GameManager gm)
    {
        ulong winner = gm.GameWinner.Value;
        List<PlayerHealth> players = GameManager.GetPlayers();
        int index = players.FindIndex(p => p.OwnerClientId == winner);

        if (winner == NetworkManager.Singleton.LocalClientId)
            winnerText.text = "Tu as gagné !";
        else if (index >= 0)
            winnerText.text = $"J{index + 1} a gagné la partie !";
        else
            winnerText.text = "Partie terminée";

        bool isHost = NetworkManager.Singleton.IsHost;
        replayButton.gameObject.SetActive(isHost);
        replayButton.interactable = true;
        waitingText.gameObject.SetActive(!isHost);
    }

    public void Replay()
    {
        replayButton.interactable = false;
        ConnectionManager.Instance.RetourLobby();
    }

    public void Quit()
    {
        ConnectionManager.Instance.Quitter();
    }
}