using UnityEngine;
using Drawing;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// VoronoiRoadGenerator.cs
// Generates Voronoi regions, computes centroids, builds MST between centroids,
// finds roads with A* and stores them separately (doesn't overwrite regionMap),
// and optionally smooths roads with a Catmull–Rom spline for nicer rendering.
// NOW: Registers all MST connections, then connects ALL neighboring regions that don't have paths yet.

public class VoronoiDiagramGenerator4 : MonoBehaviour
{
    [Header("Map Settings")]
    public int mapWidth = 50;
    public int mapHeight = 50;
    public int regionCount = 8;
    public float cellSize = 1f;

    [Header("Grid Distribution")]
    [Tooltip("Randomness factor: 0 = seeds at grid centers, 1 = full randomness within cells")]
    [Range(0f, 1f)]
    public float randomnessFactor = 0.7f;

    [Tooltip("Show the distribution grid lines")]
    public bool showGridLines = false;

    [Tooltip("Show region centroids")]
    public bool showCentroids = true;

    [Tooltip("Show MST connections between centroids")]
    public bool showConnections = true;

    [Header("A* Settings")]
    [Tooltip("Penalize crossing into different regions (makes roads prefer staying inside start/goal regions)")]
    public float regionCrossPenalty = 2f;

    [Header("Road Rendering")]
    [Tooltip("Should we smooth roads with Catmull-Rom splines?")]
    public bool smoothRoads = true;
    [Tooltip("Number of interpolated points per segment when smoothing")]
    public int smoothingSegmentsPerSpan = 6;
    [Tooltip("Tension for Catmull-Rom (0.5 is common)")]
    public float catmullTension = 0.5f;
    [Tooltip("Draw cell-aligned road tiles as bright color")]
    public Color roadCellColor = new Color(0f, 1f, 1f, 1f);
    [Tooltip("Draw smoothed road line color")]
    public Color roadLineColor = new Color(0f, 0.9f, 0.9f, 1f);
    [Tooltip("Width of rendered smoothed road lines")]
    public float roadLineWidth = 3f;

    [Header("Debug")]
    [Tooltip("Connect neighbors one by one with Enter key")]
    public bool stepByStepMode = true;

    private Vector2[] seedPoints;
    private Color[] regionColors;
    private int[,] regionMap; // region index per cell
    private bool[,] roadMap; // road cell flags (separate from regionMap)
    private int gridCols;
    private int gridRows;
    private float cellWidth;
    private float cellHeight;
    private Vector2[] centroids;
    private List<(int from, int to)> mstConnections;
    private List<List<Vector2Int>> roadPaths; // store each found A* path as list of grid cells
    
    // NEW: Track which region pairs have road connections
    private HashSet<(int, int)> connectedRegions;
    
    // NEW: For step-by-step debugging
    private List<(int, int)> unconnectedNeighbors;
    private int currentConnectionIndex = 0;

    void Start()
    {
        GenerateRegions();
    }

    [ContextMenu("Generate Regions")]
    public void GenerateRegions()
    {
        seedPoints = new Vector2[regionCount];
        regionColors = new Color[regionCount];
        regionMap = new int[mapWidth, mapHeight];
        roadMap = new bool[mapWidth, mapHeight];
        connectedRegions = new HashSet<(int, int)>();

        // grid distribution
        gridCols = Mathf.CeilToInt(Mathf.Sqrt(regionCount));
        gridRows = Mathf.CeilToInt((float)regionCount / gridCols);

        cellWidth = (float)mapWidth / gridCols;
        cellHeight = (float)mapHeight / gridRows;

        int seedIndex = 0;
        for (int row = 0; row < gridRows && seedIndex < regionCount; row++)
        {
            for (int col = 0; col < gridCols && seedIndex < regionCount; col++)
            {
                float minX = col * cellWidth;
                float maxX = (col + 1) * cellWidth;
                float minY = row * cellHeight;
                float maxY = (row + 1) * cellHeight;

                float centerX = (minX + maxX) / 2f;
                float centerY = (minY + maxY) / 2f;

                float maxOffsetX = (cellWidth / 2f) * randomnessFactor;
                float maxOffsetY = (cellHeight / 2f) * randomnessFactor;

                float x = centerX + Random.Range(-maxOffsetX, maxOffsetX);
                float y = centerY + Random.Range(-maxOffsetY, maxOffsetY);

                x = Mathf.Clamp(x, minX, maxX);
                y = Mathf.Clamp(y, minY, maxY);

                seedPoints[seedIndex] = new Vector2(x, y);
                regionColors[seedIndex] = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.7f, 1f);
                seedIndex++;
            }
        }

        // assign each cell to nearest seed
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                regionMap[x, y] = GetNearestSeedIndex(x, y);
                roadMap[x, y] = false;
            }
        }

        // compute centroids
        CalculateCentroids();

        // build MST between adjacent regions
        BuildMST();

        // clear old paths
        roadPaths = new List<List<Vector2Int>>();

        // mark MST path cells using A* and register connections
        MarkMSTPathCellsWithAStar();

        // NEW: Connect all remaining neighboring regions
        if (stepByStepMode)
        {
            PrepareUnconnectedNeighbors();
        }
        else
        {
            ConnectAllNeighboringRegions();
        }
    }

    void CalculateCentroids()
    {
        centroids = new Vector2[regionCount];
        int[] cellCounts = new int[regionCount];

        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                centroids[region] += new Vector2(x, y);
                cellCounts[region]++;
            }
        }

        for (int i = 0; i < regionCount; i++)
        {
            if (cellCounts[i] > 0)
                centroids[i] /= cellCounts[i];
            else
                centroids[i] = Vector2.zero;
        }
    }

    void BuildMST()
    {
        // find adjacent region pairs by scanning neighbors
        HashSet<(int, int)> adjacencies = new HashSet<(int, int)>();

        for (int y = 0; y < mapHeight - 1; y++)
        {
            for (int x = 0; x < mapWidth - 1; x++)
            {
                int current = regionMap[x, y];
                int right = regionMap[x + 1, y];
                int down = regionMap[x, y + 1];

                if (current != right)
                {
                    int a = Mathf.Min(current, right);
                    int b = Mathf.Max(current, right);
                    adjacencies.Add((a, b));
                }

                if (current != down)
                {
                    int a = Mathf.Min(current, down);
                    int b = Mathf.Max(current, down);
                    adjacencies.Add((a, b));
                }
            }
        }

        // build edges list
        List<Edge> edges = new List<Edge>();
        foreach (var (a, b) in adjacencies)
        {
            float dist = Vector2.Distance(centroids[a], centroids[b]);
            edges.Add(new Edge(a, b, dist));
        }

        edges.Sort((e1, e2) => e1.distance.CompareTo(e2.distance));

        int[] parent = new int[regionCount];
        for (int i = 0; i < regionCount; i++) parent[i] = i;

        mstConnections = new List<(int, int)>();

        foreach (var edge in edges)
        {
            int rootA = Find(parent, edge.from);
            int rootB = Find(parent, edge.to);
            if (rootA != rootB)
            {
                mstConnections.Add((edge.from, edge.to));
                Union(parent, rootA, rootB);
            }
        }
    }

    void MarkMSTPathCellsWithAStar()
    {
        foreach (var (from, to) in mstConnections)
        {
            Vector2Int start = new Vector2Int(
                Mathf.RoundToInt(centroids[from].x),
                Mathf.RoundToInt(centroids[from].y)
            );
            Vector2Int end = new Vector2Int(
                Mathf.RoundToInt(centroids[to].x),
                Mathf.RoundToInt(centroids[to].y)
            );

            List<Vector2Int> path = FindPathAStar(start, end, from, to);

            // store path and mark roadMap
            if (path != null && path.Count > 0)
            {
                roadPaths.Add(path);
                foreach (var cell in path)
                {
                    if (cell.x >= 0 && cell.x < mapWidth && cell.y >= 0 && cell.y < mapHeight)
                        roadMap[cell.x, cell.y] = true;
                }
                
                // Register this connection
                RegisterConnection(from, to);
            }
        }
    }

    // NEW: Prepare list of unconnected neighbors for step-by-step connection
    void PrepareUnconnectedNeighbors()
    {
        unconnectedNeighbors = new List<(int, int)>();
        currentConnectionIndex = 0;

        // Find all neighboring region pairs
        HashSet<(int, int)> allNeighbors = new HashSet<(int, int)>();

        for (int y = 0; y < mapHeight - 1; y++)
        {
            for (int x = 0; x < mapWidth - 1; x++)
            {
                int current = regionMap[x, y];
                int right = regionMap[x + 1, y];
                int down = regionMap[x, y + 1];

                if (current != right)
                {
                    int a = Mathf.Min(current, right);
                    int b = Mathf.Max(current, right);
                    allNeighbors.Add((a, b));
                }

                if (current != down)
                {
                    int a = Mathf.Min(current, down);
                    int b = Mathf.Max(current, down);
                    allNeighbors.Add((a, b));
                }
            }
        }

        // Filter to only unconnected neighbors that need direct connection
        // Skip if they're already connected through at most 1 intermediate region
        foreach (var (from, to) in allNeighbors)
        {
            if (!IsConnected(from, to))
            {
                // Check if there's a path through at most 1 intermediate neighbor
                if (!HasPathWithMaxOneIntermediate(from, to))
                {
                    unconnectedNeighbors.Add((from, to));
                }
                else
                {
                    Debug.Log($"Skipping direct connection {from}-{to}: already connected via 1 intermediate region");
                }
            }
        }

        Debug.Log($"Found {unconnectedNeighbors.Count} unconnected neighboring region pairs that need direct paths. Press ENTER to connect them one by one.");
    }

    // NEW: Check if two regions have a path through at most 1 intermediate region
    bool HasPathWithMaxOneIntermediate(int from, int to)
    {
        // Get all neighbors of 'from' region
        HashSet<int> fromNeighbors = GetNeighborRegions(from);
        
        // Check if any neighbor of 'from' is directly connected to 'to'
        foreach (int intermediate in fromNeighbors)
        {
            if (intermediate == to) continue; // Skip if it's the target itself
            
            if (IsConnected(from, intermediate) && IsConnected(intermediate, to))
            {
                Debug.Log($"Path found: {from} -> {intermediate} -> {to}");
                return true;
            }
        }
        
        return false;
    }

    // NEW: Get all neighboring regions for a given region
    HashSet<int> GetNeighborRegions(int region)
    {
        HashSet<int> neighbors = new HashSet<int>();

        for (int y = 0; y < mapHeight - 1; y++)
        {
            for (int x = 0; x < mapWidth - 1; x++)
            {
                int current = regionMap[x, y];
                
                if (current == region)
                {
                    // Check right neighbor
                    if (x + 1 < mapWidth)
                    {
                        int right = regionMap[x + 1, y];
                        if (right != region)
                            neighbors.Add(right);
                    }
                    
                    // Check down neighbor
                    if (y + 1 < mapHeight)
                    {
                        int down = regionMap[x, y + 1];
                        if (down != region)
                            neighbors.Add(down);
                    }
                    
                    // Check left neighbor
                    if (x > 0)
                    {
                        int left = regionMap[x - 1, y];
                        if (left != region)
                            neighbors.Add(left);
                    }
                    
                    // Check up neighbor
                    if (y > 0)
                    {
                        int up = regionMap[x, y - 1];
                        if (up != region)
                            neighbors.Add(up);
                    }
                }
            }
        }

        return neighbors;
    }

    // NEW: Connect next unconnected neighbor (called when Enter is pressed)
    void ConnectNextNeighbor()
    {
        if (unconnectedNeighbors == null || currentConnectionIndex >= unconnectedNeighbors.Count)
        {
            Debug.Log("All neighbors are now connected!");
            return;
        }

        var (from, to) = unconnectedNeighbors[currentConnectionIndex];

        Vector2Int start = new Vector2Int(
            Mathf.RoundToInt(centroids[from].x),
            Mathf.RoundToInt(centroids[from].y)
        );
        Vector2Int end = new Vector2Int(
            Mathf.RoundToInt(centroids[to].x),
            Mathf.RoundToInt(centroids[to].y)
        );

        List<Vector2Int> path = FindPathAStar(start, end, from, to);

        if (path != null && path.Count > 0)
        {
            roadPaths.Add(path);
            foreach (var cell in path)
            {
                if (cell.x >= 0 && cell.x < mapWidth && cell.y >= 0 && cell.y < mapHeight)
                    roadMap[cell.x, cell.y] = true;
            }
            
            RegisterConnection(from, to);
            Debug.Log($"[{currentConnectionIndex + 1}/{unconnectedNeighbors.Count}] Connected regions {from} and {to}. Remaining: {unconnectedNeighbors.Count - currentConnectionIndex - 1}");
        }

        currentConnectionIndex++;
    }

    // NEW: Connect all neighboring regions that don't have paths yet
    void ConnectAllNeighboringRegions()
    {
        // Find all neighboring region pairs
        HashSet<(int, int)> allNeighbors = new HashSet<(int, int)>();

        for (int y = 0; y < mapHeight - 1; y++)
        {
            for (int x = 0; x < mapWidth - 1; x++)
            {
                int current = regionMap[x, y];
                int right = regionMap[x + 1, y];
                int down = regionMap[x, y + 1];

                if (current != right)
                {
                    int a = Mathf.Min(current, right);
                    int b = Mathf.Max(current, right);
                    allNeighbors.Add((a, b));
                }

                if (current != down)
                {
                    int a = Mathf.Min(current, down);
                    int b = Mathf.Max(current, down);
                    allNeighbors.Add((a, b));
                }
            }
        }

        // Connect unconnected neighbors that don't have path through 1 intermediate
        foreach (var (from, to) in allNeighbors)
        {
            // Skip if already connected
            if (IsConnected(from, to))
                continue;

            // Skip if there's a path through at most 1 intermediate region
            if (HasPathWithMaxOneIntermediate(from, to))
            {
                Debug.Log($"Skipping direct connection {from}-{to}: already connected via 1 intermediate region");
                continue;
            }

            Vector2Int start = new Vector2Int(
                Mathf.RoundToInt(centroids[from].x),
                Mathf.RoundToInt(centroids[from].y)
            );
            Vector2Int end = new Vector2Int(
                Mathf.RoundToInt(centroids[to].x),
                Mathf.RoundToInt(centroids[to].y)
            );

            List<Vector2Int> path = FindPathAStar(start, end, from, to);

            if (path != null && path.Count > 0)
            {
                roadPaths.Add(path);
                foreach (var cell in path)
                {
                    if (cell.x >= 0 && cell.x < mapWidth && cell.y >= 0 && cell.y < mapHeight)
                        roadMap[cell.x, cell.y] = true;
                }
                
                // Register this new connection
                RegisterConnection(from, to);
                Debug.Log($"Connected neighboring regions {from} and {to}");
            }
        }
    }

    // NEW: Register a connection between two regions (bidirectional)
    void RegisterConnection(int from, int to)
    {
        int a = Mathf.Min(from, to);
        int b = Mathf.Max(from, to);
        connectedRegions.Add((a, b));
        
        Debug.Log($"Registered connection: {from} <-> {to} (stored as {a},{b})");
    }

    // NEW: Check if two regions are already connected
    bool IsConnected(int from, int to)
    {
        int a = Mathf.Min(from, to);
        int b = Mathf.Max(from, to);
        return connectedRegions.Contains((a, b));
    }

    List<Vector2Int> FindPathAStar(Vector2Int start, Vector2Int goal, int startRegion, int goalRegion)
    {
        // A* implementation with Manhattan heuristic and region cross penalty
        HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
        Dictionary<Vector2Int, AStarNode> openSet = new Dictionary<Vector2Int, AStarNode>();

        AStarNode startNode = new AStarNode
        {
            position = start,
            gCost = 0,
            hCost = GetHeuristic(start, goal),
            parent = null
        };
        startNode.fCost = startNode.gCost + startNode.hCost;
        openSet[start] = startNode;

        while (openSet.Count > 0)
        {
            // extract node with lowest fCost (linear scan is fine for small maps)
            Vector2Int current = start;
            float lowestF = float.MaxValue;
            foreach (var kvp in openSet)
            {
                if (kvp.Value.fCost < lowestF)
                {
                    lowestF = kvp.Value.fCost;
                    current = kvp.Key;
                }
            }

            AStarNode currentNode = openSet[current];

            // goal reached
            if (current == goal)
            {
                return ReconstructPath(currentNode);
            }

            openSet.Remove(current);
            closedSet.Add(current);

            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1)
            };

            foreach (var dir in directions)
            {
                Vector2Int neighbor = current + dir;
                if (neighbor.x < 0 || neighbor.x >= mapWidth || neighbor.y < 0 || neighbor.y >= mapHeight)
                    continue;
                if (closedSet.Contains(neighbor))
                    continue;

                float moveCost = 1f;

                int neighborRegion = regionMap[neighbor.x, neighbor.y];
                if (neighborRegion != startRegion && neighborRegion != goalRegion)
                {
                    // don't penalize if it's already a road cell (encourages using existing roads)
                    if (!roadMap[neighbor.x, neighbor.y])
                        moveCost += regionCrossPenalty;
                }

                float tentativeG = currentNode.gCost + moveCost;

                if (!openSet.ContainsKey(neighbor) || tentativeG < openSet[neighbor].gCost)
                {
                    AStarNode neighborNode = new AStarNode
                    {
                        position = neighbor,
                        gCost = tentativeG,
                        hCost = GetHeuristic(neighbor, goal),
                        parent = currentNode
                    };
                    neighborNode.fCost = neighborNode.gCost + neighborNode.hCost;
                    openSet[neighbor] = neighborNode;
                }
            }
        }

        // No path found: fallback to straight Bresenham line
        return BresenhamLine(start, goal);
    }

    float GetHeuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    List<Vector2Int> ReconstructPath(AStarNode endNode)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        AStarNode current = endNode;
        while (current != null)
        {
            path.Add(current.position);
            current = current.parent;
        }
        path.Reverse();
        return path;
    }

    List<Vector2Int> BresenhamLine(Vector2Int start, Vector2Int end)
    {
        List<Vector2Int> line = new List<Vector2Int>();

        int x0 = start.x;
        int y0 = start.y;
        int x1 = end.x;
        int y1 = end.y;

        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            line.Add(new Vector2Int(x0, y0));
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }

        return line;
    }

    int Find(int[] parent, int i)
    {
        if (parent[i] != i)
            parent[i] = Find(parent, parent[i]);
        return parent[i];
    }

    void Union(int[] parent, int x, int y)
    {
        parent[x] = y;
    }

    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            GenerateRegions();
        }

        if (Keyboard.current.enterKey.wasPressedThisFrame && stepByStepMode)
        {
            ConnectNextNeighbor();
        }

        DrawVoronoi();
    }

    void DrawVoronoi()
    {
        if (seedPoints == null || seedPoints.Length == 0)
            GenerateRegions();

        // 1) Draw cells (colored)
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                Rect rect = new Rect(x * cellSize, y * cellSize, cellSize, cellSize);

                if (roadMap[x, y])
                {
                    using (Draw.WithColor(roadCellColor))
                        Draw.SolidRectangle(rect);
                }
                else
                {
                    using (Draw.WithColor(regionColors[region]))
                        Draw.SolidRectangle(rect);
                }
            }
        }

        // 2) Draw Voronoi borders (skip road cells so roads look clean)
        using (Draw.WithColor(Color.black))
        using (Draw.WithLineWidth(2f))
        {
            for (int y = 1; y < mapHeight - 1; y++)
            {
                for (int x = 1; x < mapWidth - 1; x++)
                {
                    int current = regionMap[x, y];
                    int right = regionMap[x + 1, y];
                    int up = regionMap[x, y + 1];

                    if (roadMap[x, y] || (x + 1 < mapWidth && roadMap[x + 1, y]) || (y + 1 < mapHeight && roadMap[x, y + 1]))
                        continue;

                    if (current != right)
                    {
                        Draw.Line(new Vector3((x + 1) * cellSize, y * cellSize, 0), new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0));
                    }
                    if (current != up)
                    {
                        Draw.Line(new Vector3(x * cellSize, (y + 1) * cellSize, 0), new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0));
                    }
                }
            }
        }

        // 3) Draw distribution grid lines
        if (showGridLines)
        {
            using (Draw.WithColor(new Color(1f, 1f, 0f, 0.5f)))
            using (Draw.WithLineWidth(1f))
            {
                for (int col = 0; col <= gridCols; col++)
                {
                    float x = col * cellWidth * cellSize;
                    Draw.Line(new Vector3(x, 0, 0), new Vector3(x, mapHeight * cellSize, 0));
                }
                for (int row = 0; row <= gridRows; row++)
                {
                    float y = row * cellHeight * cellSize;
                    Draw.Line(new Vector3(0, y, 0), new Vector3(mapWidth * cellSize, y, 0));
                }
            }
        }

        // 4) Draw MST connections (straight centroid-to-centroid)
        if (showConnections && mstConnections != null)
        {
            using (Draw.WithColor(new Color(0f, 1f, 0f, 0.8f)))
            using (Draw.WithLineWidth(2f))
            {
                foreach (var (from, to) in mstConnections)
                {
                    Vector3 startPos = new Vector3(centroids[from].x * cellSize + cellSize / 2f, centroids[from].y * cellSize + cellSize / 2f, 0);
                    Vector3 endPos = new Vector3(centroids[to].x * cellSize + cellSize / 2f, centroids[to].y * cellSize + cellSize / 2f, 0);
                    Draw.Line(startPos, endPos);
                }
            }
        }

        // 5) Draw seed points
        using (Draw.WithColor(Color.white))
        {
            foreach (var seed in seedPoints)
            {
                Vector3 pos = new Vector3(seed.x * cellSize + cellSize / 2f, seed.y * cellSize + cellSize / 2f, 0);
                Draw.Circle(pos, Vector3.forward, cellSize * 0.5f);
            }
        }

        // 6) Draw centroids
        if (showCentroids && centroids != null)
        {
            using (Draw.WithColor(new Color(1f, 0f, 1f, 1f)))
            using (Draw.WithLineWidth(3f))
            {
                foreach (var centroid in centroids)
                {
                    Vector3 pos = new Vector3(centroid.x * cellSize + cellSize / 2f, centroid.y * cellSize + cellSize / 2f, 0);
                    float size = cellSize * 0.8f;
                    Draw.Line(pos + new Vector3(-size, 0, 0), pos + new Vector3(size, 0, 0));
                    Draw.Line(pos + new Vector3(0, -size, 0), pos + new Vector3(0, size, 0));
                }
            }
        }

        // 7) Draw road lines (smoothed or straight)
        if (roadPaths != null && roadPaths.Count > 0)
        {
            if (smoothRoads)
            {
                using (Draw.WithColor(roadLineColor))
                using (Draw.WithLineWidth(roadLineWidth))
                {
                    foreach (var path in roadPaths)
                    {
                        if (path.Count < 2) continue;

                        // convert to Vector3 control points in world-space
                        List<Vector3> controls = new List<Vector3>(path.Count);
                        foreach (var p in path)
                        {
                            Vector3 w = new Vector3(p.x * cellSize + cellSize / 2f, p.y * cellSize + cellSize / 2f, 0);
                            controls.Add(w);
                        }

                        List<Vector3> smooth = CatmullRomSpline(controls, catmullTension, smoothingSegmentsPerSpan);
                        for (int i = 0; i < smooth.Count - 1; i++)
                        {
                            Draw.Line(smooth[i], smooth[i + 1]);
                        }
                    }
                }
            }
            else
            {
                using (Draw.WithColor(roadLineColor))
                using (Draw.WithLineWidth(roadLineWidth))
                {
                    foreach (var path in roadPaths)
                    {
                        for (int i = 0; i < path.Count - 1; i++)
                        {
                            Vector3 a = new Vector3(path[i].x * cellSize + cellSize / 2f, path[i].y * cellSize + cellSize / 2f, 0);
                            Vector3 b = new Vector3(path[i + 1].x * cellSize + cellSize / 2f, path[i + 1].y * cellSize + cellSize / 2f, 0);
                            Draw.Line(a, b);
                        }
                    }
                }
            }
        }
    }

    int GetNearestSeedIndex(int x, int y)
    {
        int nearest = 0;
        float nearestDist = float.MaxValue;
        Vector2 p = new Vector2(x, y);

        for (int i = 0; i < seedPoints.Length; i++)
        {
            float dist = Vector2.SqrMagnitude(seedPoints[i] - p);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = i;
            }
        }

        return nearest;
    }

    // Catmull-Rom spline for smoothing road paths
    List<Vector3> CatmullRomSpline(List<Vector3> points, float tension, int segmentsPerSpan)
    {
        List<Vector3> result = new List<Vector3>();
        if (points.Count < 2) return result;

        // duplicate end points for natural endpoint tangents
        for (int i = -1; i < points.Count - 2; i++)
        {
            Vector3 p0 = (i < 0) ? points[0] : points[i];
            Vector3 p1 = points[i + 1];
            Vector3 p2 = points[i + 2];
            Vector3 p3 = (i + 3 >= points.Count) ? points[points.Count - 1] : points[i + 3];

            for (int j = 0; j <= segmentsPerSpan; j++)
            {
                float t = j / (float)segmentsPerSpan;
                // Catmull-Rom basis functions (centripetal/cubic-like)
                Vector3 a = 2f * p1;
                Vector3 b = p2 - p0;
                Vector3 c = 2f * p0 - 5f * p1 + 4f * p2 - p3;
                Vector3 d = -p0 + 3f * p1 - 3f * p2 + p3;

                Vector3 pt = 0.5f * (a + (b * t) + (c * (t * t)) + (d * (t * t * t)));
                result.Add(pt);
            }
        }

        return result;
    }

    struct Edge
    {
        public int from;
        public int to;
        public float distance;
        public Edge(int f, int t, float d) { from = f; to = t; distance = d; }
    }

    class AStarNode
    {
        public Vector2Int position;
        public float gCost;
        public float hCost;
        public float fCost;
        public AStarNode parent;
    }
}