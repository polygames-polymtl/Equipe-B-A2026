using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

public enum GameState { InRound, RoundOver, GameOver }

public class GameManager : NetworkBehaviour
{
    public const int RoundsToWin = 3;
    public const ulong NoWinner = ulong.MaxValue;

    public static GameManager Instance { get; private set; }

    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float delayBetweenRounds = 3f;

    public NetworkVariable<GameState> State = new NetworkVariable<GameState>(GameState.InRound);
    public NetworkVariable<ulong> RoundWinner = new NetworkVariable<ulong>(NoWinner);
    public NetworkVariable<ulong> GameWinner = new NetworkVariable<ulong>(NoWinner);

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        PlayerHealth.OnDeath += HandleDeath;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleDisconnect;
    }

    public override void OnNetworkDespawn()
    {
        PlayerHealth.OnDeath -= HandleDeath;
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleDisconnect;
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    public static List<PlayerHealth> GetPlayers()
    {
        return FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)
            .Where(p => p.IsSpawned)
            .OrderBy(p => p.OwnerClientId)
            .ToList();
    }

    private void HandleDeath(PlayerHealth dead)
    {
        CheckRoundEnd(NoWinner);
    }

    private void HandleDisconnect(ulong clientId)
    {
        if (State.Value == GameState.GameOver) return;

        List<PlayerHealth> remaining = GetPlayers().Where(p => p.OwnerClientId != clientId).ToList();

        if (remaining.Count < 2)
        {
            StopAllCoroutines();
            GameWinner.Value = remaining.Count == 1 ? remaining[0].OwnerClientId : NoWinner;
            State.Value = GameState.GameOver;
            Debug.Log("Game over: not enough players left");
            return;
        }

        CheckRoundEnd(clientId);
    }

    private void CheckRoundEnd(ulong leavingClient)
    {
        if (State.Value != GameState.InRound) return;

        List<PlayerHealth> alive = GetPlayers()
            .Where(p => !p.IsDead && p.OwnerClientId != leavingClient)
            .ToList();

        if (alive.Count > 1) return;

        State.Value = GameState.RoundOver;

        if (alive.Count == 1)
        {
            PlayerScore score = alive[0].GetComponent<PlayerScore>();
            score.RoundWins.Value++;
            RoundWinner.Value = alive[0].OwnerClientId;
            Debug.Log($"Round won by player {alive[0].OwnerClientId} ({score.RoundWins.Value}/{RoundsToWin})");
        }
        else
        {
            RoundWinner.Value = NoWinner;
            Debug.Log("Round over: draw");
        }

        StartCoroutine(EndRoundRoutine());
    }

    private IEnumerator EndRoundRoutine()
    {
        yield return new WaitForSeconds(delayBetweenRounds);

        foreach (PlayerHealth p in GetPlayers())
        {
            if (p.GetComponent<PlayerScore>().RoundWins.Value >= RoundsToWin)
            {
                GameWinner.Value = p.OwnerClientId;
                State.Value = GameState.GameOver;
                Debug.Log($"Game won by player {p.OwnerClientId}");
                yield break;
            }
        }

        StartNewRound();
    }

    private void StartNewRound()
    {
        List<PlayerHealth> players = GetPlayers();

        for (int i = 0; i < players.Count; i++)
        {
            players[i].Revive();
            players[i].GetComponent<PlayerMovement>().TeleportRpc(GetSpawnPosition(i));
        }

        RoundWinner.Value = NoWinner;
        State.Value = GameState.InRound;
        Debug.Log("New round");
    }

    public Vector2 GetSpawnPosition(int index)
    {
        if (spawnPoints != null && index < spawnPoints.Length && spawnPoints[index] != null)
            return spawnPoints[index].position;

        return new Vector2(index * 3f, 2f);
    }
}