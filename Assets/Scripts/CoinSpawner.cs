using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns collectible coins throughout the generated maze using the maze's seed
/// for deterministic, reproducible coin placement.
/// </summary>
public class CoinSpawner : MonoBehaviour
{
    [Header("Spawning")]
    [Tooltip("Prefab for the collectible coin (should have a Coin component and trigger SphereCollider).")]
    [SerializeField] private GameObject coinPrefab;

    [Tooltip("Probability per open maze cell that a coin will spawn there.")]
    [SerializeField, Range(0f, 1f)] private float coinDensity = 0.3f;

    [Tooltip("Minimum distance in world units from the player spawn position before coins can appear.")]
    [SerializeField] private float minDistanceFromSpawn = 8f;

    [Tooltip("Vertical offset applied to each spawned coin above the floor.")]
    [SerializeField] private float coinHeightOffset = 0.75f;

    private Transform _coinContainer;
    private readonly List<GameObject> _spawnedCoins = new List<GameObject>();

    private void Start()
    {
        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated += SpawnCoins;
        }
    }

    private void OnDestroy()
    {
        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated -= SpawnCoins;
        }
    }

    /// <summary>
    /// Clears previously spawned coins and populates the maze with new coins based on
    /// <see cref="MazeGenerator.Instance"/> and its <see cref="MazeGenerator.ActualSeed"/>.
    /// </summary>
    [ContextMenu("Spawn Coins")]
    public void SpawnCoins()
    {
        ClearCoins();

        MazeGenerator mazeGenerator = MazeGenerator.Instance;
        if (mazeGenerator == null)
        {
            Debug.LogWarning("[CoinSpawner] Cannot spawn coins because MazeGenerator.Instance is null.", this);
            return;
        }

        if (coinPrefab == null)
        {
            Debug.LogWarning("[CoinSpawner] Cannot spawn coins because coinPrefab is not assigned.", this);
            return;
        }

        GameObject containerObject = new GameObject("CoinContainer");
        containerObject.transform.SetParent(transform, false);
        _coinContainer = containerObject.transform;

        List<Vector3> openPositions = mazeGenerator.GetAllOpenPositions();
        Vector3 spawnPosition = mazeGenerator.GetSpawnPosition();

        Random.State previousState = Random.state;
        try
        {
            Random.InitState(mazeGenerator.ActualSeed);

            for (int i = 0; i < openPositions.Count; i++)
            {
                Vector3 cellPosition = openPositions[i];
                if (Vector3.Distance(cellPosition, spawnPosition) > minDistanceFromSpawn && Random.value < coinDensity)
                {
                    Vector3 spawnPos = cellPosition + Vector3.up * coinHeightOffset;
                    GameObject coinInstance = Instantiate(coinPrefab, spawnPos, Quaternion.identity, _coinContainer);
                    _spawnedCoins.Add(coinInstance);
                }
            }
        }
        finally
        {
            Random.state = previousState;
        }
    }

    /// <summary>
    /// Destroys all spawned coin instances and the coin container, and clears the tracked list.
    /// </summary>
    public void ClearCoins()
    {
        if (_coinContainer != null)
        {
            if (Application.isPlaying)
            {
                Destroy(_coinContainer.gameObject);
            }
            else
            {
                DestroyImmediate(_coinContainer.gameObject);
            }

            _coinContainer = null;
        }

        for (int i = 0; i < _spawnedCoins.Count; i++)
        {
            if (_spawnedCoins[i] != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_spawnedCoins[i]);
                }
                else
                {
                    DestroyImmediate(_spawnedCoins[i]);
                }
            }
        }

        _spawnedCoins.Clear();
    }
}
