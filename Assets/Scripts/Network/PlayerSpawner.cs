using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;
using System.Linq;

public class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab;

    private void OnEnable()
    {
        if (ConnectionManager.Instance != null)
        {
            ConnectionManager.Instance.OnMapChargee += QuandMapChargee;
        }
    }

    private void OnDisable()
    {
        if (ConnectionManager.Instance != null)
        {
            ConnectionManager.Instance.OnMapChargee -= QuandMapChargee;
        }
    }

    private void QuandMapChargee(List<ulong> clientsCharges)
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            return;
        }

        List<ulong> clients = clientsCharges.OrderBy(id => id).ToList();

        for (int i = 0; i < clients.Count; i++)
        {
            Vector2 spawnPosition = GameManager.Instance.GetSpawnPosition(i);
            Debug.Log($"Spawn client {clients[i]} at {spawnPosition}");

            GameObject player = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
            player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clients[i], true);
        }
    }
}