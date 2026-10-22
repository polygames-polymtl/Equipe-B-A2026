using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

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

        int index = 0;

        foreach (ulong clientId in clientsCharges)
        {
            Vector3 spawnPosition = new Vector3(index * 3f, 2f, 0f);

            GameObject player =
                Instantiate(playerPrefab, spawnPosition, Quaternion.identity);

            NetworkObject networkObject =
                player.GetComponent<NetworkObject>();

            networkObject.SpawnAsPlayerObject(clientId);

            index++;
        }
    }
}