using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedurally generates a 3D maze using iterative depth-first search (recursive backtracking with an explicit stack).
/// Implements a singleton pattern so other systems can query spawn positions, open cells, and generation seed.
/// </summary>
public class MazeGenerator : MonoBehaviour
{
    /// <summary>
    /// Singleton instance of the <see cref="MazeGenerator"/>.
    /// </summary>
    public static MazeGenerator Instance { get; private set; }

    private const int NORTH = 0;
    private const int SOUTH = 1;
    private const int EAST = 2;
    private const int WEST = 3;

    [Header("Maze Dimensions")]
    [Tooltip("Number of cells along the X axis.")]
    [SerializeField] private int mazeWidth = 30;

    [Tooltip("Number of cells along the Z axis.")]
    [SerializeField] private int mazeHeight = 30;

    [Tooltip("Width and depth of each maze cell in world units.")]
    [SerializeField] private float cellSize = 4f;

    [Header("Prefabs")]
    [Tooltip("Unit cube prefab that will be scaled to form maze walls.")]
    [SerializeField] private GameObject wallPrefab;

    [Tooltip("Unit quad or plane prefab that will be scaled to form cell floors.")]
    [SerializeField] private GameObject floorPrefab;

    [Tooltip("Optional unit quad or plane prefab that will be scaled to form cell ceilings.")]
    [SerializeField] private GameObject ceilingPrefab;

    [Tooltip("Whether to instantiate ceiling tiles above each cell.")]
    [SerializeField] private bool generateCeiling = true;

    [Header("Appearance")]
    [Tooltip("Height of the maze walls in world units.")]
    [SerializeField] private float wallHeight = 3.5f;

    [Tooltip("Thickness of the maze walls in world units.")]
    [SerializeField] private float wallThickness = 0.2f;

    [Header("Generation")]
    [Tooltip("Seed used for procedural generation. Set to -1 for a random seed.")]
    [SerializeField] private int seed = -1;

    [Tooltip("0 = long winding hallways (pure DFS); higher values create more frequent branches and intersections.")]
    [SerializeField, Range(0f, 1f)] private float branchFactor = 0.25f;

    [Tooltip("Probability of opening a dead-end wall to create loops and alternate routes.")]
    [SerializeField, Range(0f, 1f)] private float loopChance = 0.35f;

    [Tooltip("Number of small open chambers (2x2 or 3x3) carved inside the maze for variety.")]
    [SerializeField] private int roomCount = 4;

    [Header("Atmosphere")]
    [Tooltip("Disables directional lights, skybox, and ambient light so only the player's flashlight illuminates the maze.")]
    [SerializeField] private bool forcePitchBlackAtmosphere = true;

    [Tooltip("Adds pitch-black exponential fog so distant corridors fade into darkness.")]
    [SerializeField] private bool enableDarkFog = true;

    [SerializeField, Range(0f, 0.3f)] private float fogDensity = 0.08f;

    private int _actualSeed;
    private MazeCell[,] _grid;
    private Transform _mazeContainer;

    /// <summary>
    /// The actual seed used in the most recent maze generation pass.
    /// </summary>
    public int ActualSeed => _actualSeed;

    /// <summary>
    /// Width of the maze in cells.
    /// </summary>
    public int MazeWidth => mazeWidth;

    /// <summary>
    /// Height of the maze in cells.
    /// </summary>
    public int MazeHeight => mazeHeight;

    /// <summary>
    /// Size of a single cell in world units.
    /// </summary>
    public float CellSize => cellSize;

    /// <summary>
    /// Represents a single cell in the maze grid with wall flags and visitation state.
    /// </summary>
    private class MazeCell
    {
        public bool[] walls = { true, true, true, true };
        public bool visited;
    }

    /// <summary>
    /// Invoked after <see cref="GenerateMaze"/> finishes building the maze geometry.
    /// </summary>
    public event System.Action OnMazeGenerated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (forcePitchBlackAtmosphere)
        {
            ApplyPitchBlackAtmosphere();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted += GenerateMaze;
        }
    }

    /// <summary>
    /// Removes ambient, skybox, reflection, and directional lighting so the world is pitch black
    /// outside the player's flashlight beam.
    /// </summary>
    public void ApplyPitchBlackAtmosphere()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.ambientIntensity = 0f;
        RenderSettings.reflectionIntensity = 0f;

        if (enableDarkFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.black;
            RenderSettings.fogDensity = fogDensity;
        }

        Light[] sceneLights = FindObjectsOfType<Light>();
        foreach (Light sceneLight in sceneLights)
        {
            if (sceneLight != null && sceneLight.type == LightType.Directional)
            {
                sceneLight.enabled = false;
            }
        }

        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = Color.black;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted -= GenerateMaze;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Clears any existing maze, initializes the PRNG seed, carves the maze using iterative
    /// backtracking, and instantiates the 3D geometry.
    /// </summary>
    [ContextMenu("Generate Maze")]
    public void GenerateMaze()
    {
        ClearMaze();

        mazeWidth = Mathf.Max(1, mazeWidth);
        mazeHeight = Mathf.Max(1, mazeHeight);

        _actualSeed = seed == -1 ? Random.Range(0, int.MaxValue) : seed;

        Random.State previousState = Random.state;
        try
        {
            Random.InitState(_actualSeed);

            InitializeGrid();
            CarveMazeIterative();
            AddLoops();
            CarveRooms();
        }
        finally
        {
            Random.state = previousState;
        }

        BuildMaze();
        OnMazeGenerated?.Invoke();
    }

    /// <summary>
    /// Destroys the current maze container and all instantiated maze geometry.
    /// </summary>
    public void ClearMaze()
    {
        if (_mazeContainer != null)
        {
            if (Application.isPlaying)
            {
                Destroy(_mazeContainer.gameObject);
            }
            else
            {
                DestroyImmediate(_mazeContainer.gameObject);
            }

            _mazeContainer = null;
        }
    }

    /// <summary>
    /// Returns the world-space center position of the starting cell (0, 0) at y = 0.
    /// </summary>
    /// <returns>World position of cell (0, 0).</returns>
    public Vector3 GetSpawnPosition()
    {
        return CellToWorld(0, 0);
    }

    /// <summary>
    /// Returns a random cell center position in world space, excluding the spawn cell (0, 0)
    /// when the maze contains more than one cell.
    /// </summary>
    /// <returns>World position of a random open cell.</returns>
    public Vector3 GetRandomOpenPosition()
    {
        int totalCells = mazeWidth * mazeHeight;
        if (totalCells <= 1)
        {
            return CellToWorld(0, 0);
        }

        // Index 0 maps to (0, 0), so picking in [1, totalCells) guarantees a non-spawn cell in O(1).
        int randomIndex = Random.Range(1, totalCells);
        int x = randomIndex % mazeWidth;
        int y = randomIndex / mazeWidth;
        return CellToWorld(x, y);
    }

    /// <summary>
    /// Returns a list of world-space center positions for all cells in the maze.
    /// </summary>
    /// <returns>List of all cell center positions.</returns>
    public List<Vector3> GetAllOpenPositions()
    {
        List<Vector3> positions = new List<Vector3>(mazeWidth * mazeHeight);

        for (int x = 0; x < mazeWidth; x++)
        {
            for (int y = 0; y < mazeHeight; y++)
            {
                positions.Add(CellToWorld(x, y));
            }
        }

        return positions;
    }

    /// <summary>
    /// Converts grid coordinates (x, y) into a world-space cell center position at y = 0.
    /// </summary>
    /// <param name="x">Grid X coordinate.</param>
    /// <param name="y">Grid Y coordinate.</param>
    /// <returns>World-space center position of the specified cell.</returns>
    public Vector3 CellToWorld(int x, int y)
    {
        return new Vector3(x * cellSize + cellSize / 2f, 0f, y * cellSize + cellSize / 2f);
    }

    /// <summary>
    /// Allocates and initializes the 2D array of <see cref="MazeCell"/> instances.
    /// </summary>
    private void InitializeGrid()
    {
        _grid = new MazeCell[mazeWidth, mazeHeight];
        for (int x = 0; x < mazeWidth; x++)
        {
            for (int y = 0; y < mazeHeight; y++)
            {
                _grid[x, y] = new MazeCell();
            }
        }
    }

    /// <summary>
    /// Carves pathways through the grid using a Growing Tree algorithm that blends
    /// depth-first corridors with random branching for frequent intersections.
    /// </summary>
    private void CarveMazeIterative()
    {
        List<Vector2Int> activeCells = new List<Vector2Int>();
        List<Vector2Int> unvisitedNeighbors = new List<Vector2Int>(4);

        Vector2Int start = Vector2Int.zero;
        _grid[start.x, start.y].visited = true;
        activeCells.Add(start);

        while (activeCells.Count > 0)
        {
            // Pick either the newest cell (DFS hallway) or a random active cell (branching junction).
            int index = Random.value < branchFactor
                ? Random.Range(0, activeCells.Count)
                : activeCells.Count - 1;

            Vector2Int current = activeCells[index];
            GetUnvisitedNeighbors(current, unvisitedNeighbors);

            if (unvisitedNeighbors.Count > 0)
            {
                Vector2Int chosenNeighbor = unvisitedNeighbors[Random.Range(0, unvisitedNeighbors.Count)];
                RemoveWallsBetween(current, chosenNeighbor);
                _grid[chosenNeighbor.x, chosenNeighbor.y].visited = true;
                activeCells.Add(chosenNeighbor);
            }
            else
            {
                activeCells.RemoveAt(index);
            }
        }
    }

    /// <summary>
    /// Opens a percentage of dead-end walls so the maze contains loops and alternate escape routes.
    /// </summary>
    private void AddLoops()
    {
        if (loopChance <= 0f)
        {
            return;
        }

        List<Vector2Int> closedNeighbors = new List<Vector2Int>(4);

        for (int x = 0; x < mazeWidth; x++)
        {
            for (int y = 0; y < mazeHeight; y++)
            {
                if (CountOpenings(x, y) != 1 || Random.value >= loopChance)
                {
                    continue;
                }

                closedNeighbors.Clear();
                if (y + 1 < mazeHeight && _grid[x, y].walls[NORTH]) closedNeighbors.Add(new Vector2Int(x, y + 1));
                if (y - 1 >= 0 && _grid[x, y].walls[SOUTH]) closedNeighbors.Add(new Vector2Int(x, y - 1));
                if (x + 1 < mazeWidth && _grid[x, y].walls[EAST]) closedNeighbors.Add(new Vector2Int(x + 1, y));
                if (x - 1 >= 0 && _grid[x, y].walls[WEST]) closedNeighbors.Add(new Vector2Int(x - 1, y));

                if (closedNeighbors.Count > 0)
                {
                    Vector2Int target = closedNeighbors[Random.Range(0, closedNeighbors.Count)];
                    RemoveWallsBetween(new Vector2Int(x, y), target);
                }
            }
        }
    }

    /// <summary>
    /// Carves small open 2x2 or 3x3 chambers inside the maze to break up corridors.
    /// </summary>
    private void CarveRooms()
    {
        if (roomCount <= 0 || mazeWidth < 5 || mazeHeight < 5)
        {
            return;
        }

        for (int i = 0; i < roomCount; i++)
        {
            int roomW = Random.Range(2, 4);
            int roomH = Random.Range(2, 4);
            int startX = Random.Range(1, Mathf.Max(2, mazeWidth - roomW));
            int startY = Random.Range(1, Mathf.Max(2, mazeHeight - roomH));

            for (int x = startX; x < startX + roomW && x < mazeWidth; x++)
            {
                for (int y = startY; y < startY + roomH && y < mazeHeight; y++)
                {
                    if (x + 1 < startX + roomW && x + 1 < mazeWidth)
                    {
                        RemoveWallsBetween(new Vector2Int(x, y), new Vector2Int(x + 1, y));
                    }

                    if (y + 1 < startY + roomH && y + 1 < mazeHeight)
                    {
                        RemoveWallsBetween(new Vector2Int(x, y), new Vector2Int(x, y + 1));
                    }
                }
            }
        }
    }

    private int CountOpenings(int x, int y)
    {
        int count = 0;
        for (int i = 0; i < 4; i++)
        {
            if (!_grid[x, y].walls[i])
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Populates <paramref name="results"/> with all unvisited orthogonally adjacent coordinates.
    /// </summary>
    private void GetUnvisitedNeighbors(Vector2Int cell, List<Vector2Int> results)
    {
        results.Clear();

        if (cell.y + 1 < mazeHeight && !_grid[cell.x, cell.y + 1].visited)
        {
            results.Add(new Vector2Int(cell.x, cell.y + 1));
        }

        if (cell.y - 1 >= 0 && !_grid[cell.x, cell.y - 1].visited)
        {
            results.Add(new Vector2Int(cell.x, cell.y - 1));
        }

        if (cell.x + 1 < mazeWidth && !_grid[cell.x + 1, cell.y].visited)
        {
            results.Add(new Vector2Int(cell.x + 1, cell.y));
        }

        if (cell.x - 1 >= 0 && !_grid[cell.x - 1, cell.y].visited)
        {
            results.Add(new Vector2Int(cell.x - 1, cell.y));
        }
    }

    /// <summary>
    /// Removes the shared wall between two adjacent cells.
    /// </summary>
    private void RemoveWallsBetween(Vector2Int current, Vector2Int neighbor)
    {
        int dx = neighbor.x - current.x;
        int dy = neighbor.y - current.y;

        if (dy == 1)
        {
            _grid[current.x, current.y].walls[NORTH] = false;
            _grid[neighbor.x, neighbor.y].walls[SOUTH] = false;
        }
        else if (dy == -1)
        {
            _grid[current.x, current.y].walls[SOUTH] = false;
            _grid[neighbor.x, neighbor.y].walls[NORTH] = false;
        }
        else if (dx == 1)
        {
            _grid[current.x, current.y].walls[EAST] = false;
            _grid[neighbor.x, neighbor.y].walls[WEST] = false;
        }
        else if (dx == -1)
        {
            _grid[current.x, current.y].walls[WEST] = false;
            _grid[neighbor.x, neighbor.y].walls[EAST] = false;
        }
    }

    /// <summary>
    /// Instantiates floor, ceiling, and wall GameObjects for the carved maze grid and assigns
    /// them to the "Maze" layer (falling back to Default if the layer is not defined).
    /// </summary>
    private void BuildMaze()
    {
        GameObject containerObject = new GameObject("MazeContainer");
        containerObject.transform.SetParent(transform, false);
        _mazeContainer = containerObject.transform;

        int mazeLayer = LayerMask.NameToLayer("Maze");
        if (mazeLayer == -1)
        {
            mazeLayer = 0; // Fallback to Default layer.
        }

        float halfCell = cellSize * 0.5f;
        float halfWallHeight = wallHeight * 0.5f;

        for (int x = 0; x < mazeWidth; x++)
        {
            for (int y = 0; y < mazeHeight; y++)
            {
                MazeCell cell = _grid[x, y];
                Vector3 cellCenter = CellToWorld(x, y);

                if (floorPrefab != null)
                {
                    InstantiateHorizontalSurface(floorPrefab, cellCenter, mazeLayer);
                }

                if (generateCeiling && ceilingPrefab != null)
                {
                    InstantiateHorizontalSurface(ceilingPrefab, cellCenter + Vector3.up * wallHeight, mazeLayer);
                }

                // North and East walls are always owned by the current cell.
                if (cell.walls[NORTH])
                {
                    InstantiateWall(
                        cellCenter + new Vector3(0f, halfWallHeight, halfCell),
                        new Vector3(cellSize, wallHeight, wallThickness),
                        mazeLayer);
                }

                if (cell.walls[EAST])
                {
                    InstantiateWall(
                        cellCenter + new Vector3(halfCell, halfWallHeight, 0f),
                        new Vector3(wallThickness, wallHeight, cellSize),
                        mazeLayer);
                }

                // South and West walls are only instantiated on the outer perimeter to avoid duplicate overlapping interior walls.
                if (y == 0 && cell.walls[SOUTH])
                {
                    InstantiateWall(
                        cellCenter + new Vector3(0f, halfWallHeight, -halfCell),
                        new Vector3(cellSize, wallHeight, wallThickness),
                        mazeLayer);
                }

                if (x == 0 && cell.walls[WEST])
                {
                    InstantiateWall(
                        cellCenter + new Vector3(-halfCell, halfWallHeight, 0f),
                        new Vector3(wallThickness, wallHeight, cellSize),
                        mazeLayer);
                }
            }
        }

        SetLayerRecursively(containerObject, mazeLayer);
    }

    /// <summary>
    /// Instantiates a floor or ceiling prefab scaled to cellSize x cellSize in world XZ.
    /// Supports both XZ-aligned prefabs (cubes/planes) and 90-degree rotated quads.
    /// </summary>
    private void InstantiateHorizontalSurface(GameObject prefab, Vector3 position, int layer)
    {
        GameObject instance = Instantiate(prefab, position, prefab.transform.rotation, _mazeContainer);

        // If the prefab is a rotated quad (local up perpendicular to world up), scale local X and Y.
        bool isRotatedQuad = Mathf.Abs(Vector3.Dot(prefab.transform.up, Vector3.up)) < 0.1f;
        instance.transform.localScale = isRotatedQuad
            ? new Vector3(cellSize, cellSize, prefab.transform.localScale.z)
            : new Vector3(cellSize, prefab.transform.localScale.y, cellSize);

        SetLayerRecursively(instance, layer);
    }

    /// <summary>
    /// Instantiates a wall prefab at the given position and scale under the maze container.
    /// </summary>
    private void InstantiateWall(Vector3 position, Vector3 scale, int layer)
    {
        if (wallPrefab == null)
        {
            return;
        }

        GameObject wall = Instantiate(wallPrefab, position, Quaternion.identity, _mazeContainer);
        wall.transform.localScale = scale;

        if (wall.GetComponentInChildren<Collider>() == null)
        {
            wall.AddComponent<BoxCollider>();
        }

        SetLayerRecursively(wall, layer);
    }

    /// <summary>
    /// Recursively sets the layer on a GameObject and all of its children.
    /// </summary>
    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        Transform targetTransform = target.transform;
        for (int i = 0; i < targetTransform.childCount; i++)
        {
            SetLayerRecursively(targetTransform.GetChild(i).gameObject, layer);
        }
    }
}
