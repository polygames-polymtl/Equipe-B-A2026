using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private PlayerSlotUI[] slots;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private float refreshInterval = 0.5f;

    private List<PlayerHealth> players = new List<PlayerHealth>();
    private float nextRefresh;

    private void Update()
    {
        if (Time.time >= nextRefresh)
        {
            players = GameManager.GetPlayers();
            nextRefresh = Time.time + refreshInterval;
        }

        UpdateSlots();
        UpdateBanner();
    }

    private void UpdateSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (i < players.Count && players[i] != null)
            {
                PlayerHealth p = players[i];
                string playerName = $"J{i + 1}" + (p.IsOwner ? " (toi)" : "");
                int wins = p.GetComponent<PlayerScore>().RoundWins.Value;
                slots[i].Show(playerName, (float)p.Health / p.MaxHealth, wins);
            }
            else
            {
                slots[i].Hide();
            }
        }
    }

    private void UpdateBanner()
    {
        GameManager gm = GameManager.Instance;

        if (gm == null || !gm.IsSpawned || gm.State.Value != GameState.RoundOver)
        {
            bannerText.gameObject.SetActive(false);
            return;
        }

        bannerText.gameObject.SetActive(true);

        ulong winner = gm.RoundWinner.Value;
        if (winner == GameManager.NoWinner)
        {
            bannerText.text = "Égalité !";
            return;
        }

        int index = players.FindIndex(p => p != null && p.OwnerClientId == winner);
        bannerText.text = $"J{index + 1} gagne la manche !";
    }
}