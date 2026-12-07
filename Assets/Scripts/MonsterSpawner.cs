using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns monster instances throughout the generated maze at a safe distance from the player spawn.
/// </summary>
public class MonsterSpawner : MonoBehaviour
{
    [Header("Spawning")]
    [Tooltip("Prefab for the monster (should have NavMeshAgent and MonsterAI).")]
    [SerializeField] private GameObject monsterPrefab;

    [Tooltip("Number of monsters to spawn per run.")]
    [SerializeField, Min(1)] private int monsterCount = 1;

    [Tooltip("Minimum distance in world units from the player's starting cell.")]
    [SerializeField] private float minDistanceFromSpawn = 16f;

    [Tooltip("Vertical offset applied when placing spawned monsters.")]
    [SerializeField] private float spawnHeightOffset = 0f;

    [Header("Escalation")]
    [Tooltip("Spawns an additional monster each time this many coins are collected in a run (0 = disabled).")]
    [SerializeField, Min(0)] private int coinsPerExtraMonster = 10;

    private Transform _monsterContainer;
    private readonly List<GameObject> _spawnedMonsters = new List<GameObject>();
    private int _nextMonsterCoinThreshold;

    private void Start()
    {
        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated += SpawnMonsters;
        }

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged += HandleCoinsChanged;
        }
    }

    private void OnDestroy()
    {
        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated -= SpawnMonsters;
        }

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
        }
    }

    /// <summary>
    /// Clears previously spawned monsters, optionally triggers a NavMesh bake on MazeGenerator,
    /// and spawns <see cref="monsterCount"/> monsters at valid open maze positions.
    /// </summary>
    [ContextMenu("Spawn Monsters")]
    public void SpawnMonsters()
    {
        ClearMonsters();

        MazeGenerator mazeGenerator = MazeGenerator.Instance;
        if (mazeGenerator == null)
        {
            Debug.LogWarning("[MonsterSpawner] Cannot spawn monsters because MazeGenerator.Instance is null.", this);
            return;
        }

        // If a NavMeshSurface is attached to MazeGenerator, bake it now before placing agents.
        mazeGenerator.gameObject.SendMessage("BuildNavMesh", SendMessageOptions.DontRequireReceiver);

        if (monsterPrefab == null)
        {
            Debug.LogWarning("[MonsterSpawner] Cannot spawn monsters because monsterPrefab is not assigned.", this);
            return;
        }

        _nextMonsterCoinThreshold = coinsPerExtraMonster;

        Vector3 playerSpawn = mazeGenerator.GetSpawnPosition();
        EnsureContainer();

        for (int i = 0; i < monsterCount; i++)
        {
            SpawnSingleMonster(playerSpawn);
        }
    }

    private void HandleCoinsChanged(int totalCoins)
    {
        if (coinsPerExtraMonster <= 0)
        {
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        if (RunManager.Instance == null)
        {
            return;
        }

        int runCoins = RunManager.Instance.CoinsCollected;
        if (runCoins < _nextMonsterCoinThreshold)
        {
            return;
        }

        Vector3 avoidPosition = GetPlayerOrSpawnPosition();
        while (runCoins >= _nextMonsterCoinThreshold)
        {
            SpawnSingleMonster(avoidPosition);
            _nextMonsterCoinThreshold += coinsPerExtraMonster;
        }
    }

    private void SpawnSingleMonster(Vector3 avoidPosition)
    {
        MazeGenerator mazeGenerator = MazeGenerator.Instance;
        if (mazeGenerator == null || monsterPrefab == null)
        {
            return;
        }

        List<Vector3> openPositions = mazeGenerator.GetAllOpenPositions();
        if (openPositions == null || openPositions.Count == 0)
        {
            return;
        }

        List<Vector3> validPositions = new List<Vector3>();
        for (int i = 0; i < openPositions.Count; i++)
        {
            if (Vector3.Distance(openPositions[i], avoidPosition) >= minDistanceFromSpawn)
            {
                validPositions.Add(openPositions[i]);
            }
        }

        if (validPositions.Count == 0)
        {
            for (int i = 0; i < openPositions.Count; i++)
            {
                if (Vector3.Distance(openPositions[i], avoidPosition) > 1f)
                {
                    validPositions.Add(openPositions[i]);
                }
            }
        }

        if (validPositions.Count == 0)
        {
            return;
        }

        EnsureContainer();

        Vector3 chosenPos = validPositions[Random.Range(0, validPositions.Count)];
        Vector3 spawnPos = chosenPos + Vector3.up * spawnHeightOffset;

        GameObject monsterInstance = Instantiate(monsterPrefab, spawnPos, Quaternion.identity, _monsterContainer);
        _spawnedMonsters.Add(monsterInstance);

        MonsterAI ai = monsterInstance.GetComponent<MonsterAI>();
        if (ai != null)
        {
            ai.SetState(MonsterState.Patrolling);
        }
    }

    private void EnsureContainer()
    {
        if (_monsterContainer == null)
        {
            GameObject containerObject = new GameObject("MonsterContainer");
            containerObject.transform.SetParent(transform, false);
            _monsterContainer = containerObject.transform;
        }
    }

    private static Vector3 GetPlayerOrSpawnPosition()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            return player.transform.position;
        }

        return MazeGenerator.Instance != null ? MazeGenerator.Instance.GetSpawnPosition() : Vector3.zero;
    }

    /// <summary>
    /// Destroys all spawned monster instances and clears the container.
    /// </summary>
    public void ClearMonsters()
    {
        if (_monsterContainer != null)
        {
            if (Application.isPlaying)
            {
                Destroy(_monsterContainer.gameObject);
            }
            else
            {
                DestroyImmediate(_monsterContainer.gameObject);
            }

            _monsterContainer = null;
        }

        for (int i = 0; i < _spawnedMonsters.Count; i++)
        {
            if (_spawnedMonsters[i] != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_spawnedMonsters[i]);
                }
                else
                {
                    DestroyImmediate(_spawnedMonsters[i]);
                }
            }
        }

        _spawnedMonsters.Clear();
    }
}
