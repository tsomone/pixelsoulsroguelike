using UnityEngine;
using System.Collections.Generic;
using Drawing;
using UnityEngine.InputSystem;
using System.Linq;

public class VoronoiRegionGenerator : MonoBehaviour
{
    [Header("Map Settings")]
    public int mapWidth = 50;
    public int mapHeight = 50;
    public int regionCount = 8;
    public int minRegionDistance = 6;
    public int borderSize = 3;

    [Header("Path Generation")]
    public bool useAStar = true;
    public float pathWidth = 1.0f;
    public int maxPathConnections = 3;
    public bool connectAllRegions = true;
    
    [Header("Visualization")]
    public TilemapVisualizer tilemapVisualizer;
    public RegionFiller regionFiller;

    // Data structures
    private List<Vector2Int> seedPoints = new List<Vector2Int>();
    private int[,] regionMap;
    private int[,] finalMap;
    private List<PathConnection> pathConnections = new List<PathConnection>();
    private HashSet<Vector2Int> pathTiles = new HashSet<Vector2Int>();
    private List<Vector2> voronoiVertices = new List<Vector2>();
    
    public List<PathConnection> connectionPoints;
    public List<PathConnection> mstConnections;

    // Path connection structure
    [System.Serializable]
    public struct PathConnection
    {
        public int regionA;
        public int regionB;
        public Vector2Int startPoint;
        public Vector2Int endPoint;
        public List<Vector2Int> path;
        public float length;
        
        public PathConnection(int a, int b, Vector2Int start, Vector2Int end)
        {
            regionA = a;
            regionB = b;
            startPoint = start;
            endPoint = end;
            path = new List<Vector2Int>();
            length = Vector2Int.Distance(start, end);
        }
    }

    void Start()
    {
        GenerateHeIsComingMap();
    }

    public void GenerateHeIsComingMap()
    {
        // Clear previous data
        pathConnections.Clear();
        pathTiles.Clear();
        voronoiVertices.Clear();

        // Step 1: Generate well-distributed seed points
        seedPoints = GenerateOptimalSeedPoints();

        // Step 2: Create Voronoi regions
        regionMap = GenerateVoronoiRegions();

        // Step 3: Find optimal connection points between regions
        connectionPoints = FindRegionConnectionPoints();

        // Step 4: Create minimal spanning tree of connections
        mstConnections = CreateMinimalSpanningTree(connectionPoints);

        // Step 5: Generate paths using A* or direct routing
        GeneratePathNetwork(mstConnections);

        // Step 6: Create final map
        CreateFinalMap();

        // Step 7: Visualize results
        if (tilemapVisualizer != null)
        {
            tilemapVisualizer.DrawTiles(finalMap);
        }
    }

    private List<Vector2Int> GenerateOptimalSeedPoints()
    {
        List<Vector2Int> seeds = new List<Vector2Int>();
        int maxAttempts = 2000;
        int attempts = 0;

        // Use Poisson disk sampling for better distribution
        while (seeds.Count < regionCount && attempts < maxAttempts)
        {
            attempts++;

            int x = Random.Range(borderSize, mapWidth - borderSize);
            int y = Random.Range(borderSize, mapHeight - borderSize);
            Vector2Int candidate = new Vector2Int(x, y);

            bool valid = true;
            foreach (var existing in seeds)
            {
                if (Vector2Int.Distance(candidate, existing) < minRegionDistance)
                {
                    valid = false;
                    break;
                }
            }

            if (valid)
            {
                seeds.Add(candidate);
            }
        }

        return seeds;
    }

    private int[,] GenerateVoronoiRegions()
    {
        int[,] map = new int[mapWidth, mapHeight];

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                float minDist = float.MaxValue;
                int closestSeed = 0;

                for (int i = 0; i < seedPoints.Count; i++)
                {
                    float dist = Vector2Int.Distance(new Vector2Int(x, y), seedPoints[i]);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestSeed = i;
                    }
                }

                map[x, y] = closestSeed;
            }
        }

        return map;
    }

    private List<PathConnection> FindRegionConnectionPoints()
    {
        List<PathConnection> connections = new List<PathConnection>();
        
        // Find all potential connections between adjacent regions
        for (int x = 1; x < mapWidth - 1; x++)
        {
            for (int y = 1; y < mapHeight - 1; y++)
            {
                int currentRegion = regionMap[x, y];
                
                // Check right neighbor
                if (x < mapWidth - 1 && regionMap[x + 1, y] != currentRegion)
                {
                    int neighborRegion = regionMap[x + 1, y];
                    Vector2Int connectionPoint = new Vector2Int(x, y);
                    Vector2Int neighborPoint = new Vector2Int(x + 1, y);
                    
                    // Find the best connection points for these regions
                    var bestConnection = FindBestConnectionBetweenRegions(currentRegion, neighborRegion);
                    if (bestConnection.HasValue)
                    {
                        connections.Add(bestConnection.Value);
                    }
                }
                
                // Check top neighbor
                if (y < mapHeight - 1 && regionMap[x, y + 1] != currentRegion)
                {
                    int neighborRegion = regionMap[x, y + 1];
                    var bestConnection = FindBestConnectionBetweenRegions(currentRegion, neighborRegion);
                    if (bestConnection.HasValue)
                    {
                        connections.Add(bestConnection.Value);
                    }
                }
            }
        }

        // Remove duplicates and keep only the best connection per region pair
        return RemoveDuplicateConnections(connections);
    }

    private PathConnection? FindBestConnectionBetweenRegions(int regionA, int regionB)
    {
        Vector2Int seedA = seedPoints[regionA];
        Vector2Int seedB = seedPoints[regionB];

        // Find the border between regions
        List<Vector2Int> borderPoints = new List<Vector2Int>();
        
        for (int x = 0; x < mapWidth - 1; x++)
        {
            for (int y = 0; y < mapHeight - 1; y++)
            {
                if ((regionMap[x, y] == regionA && regionMap[x + 1, y] == regionB) ||
                    (regionMap[x, y] == regionB && regionMap[x + 1, y] == regionA))
                {
                    borderPoints.Add(new Vector2Int(x, y));
                }
                
                if ((regionMap[x, y] == regionA && regionMap[x, y + 1] == regionB) ||
                    (regionMap[x, y] == regionB && regionMap[x, y + 1] == regionA))
                {
                    borderPoints.Add(new Vector2Int(x, y));
                }
            }
        }

        if (borderPoints.Count == 0) return null;

        // Find the border point closest to the midpoint between seeds
        Vector2Int midpoint = new Vector2Int(
            (seedA.x + seedB.x) / 2,
            (seedA.y + seedB.y) / 2
        );

        Vector2Int bestBorderPoint = borderPoints
            .OrderBy(p => Vector2Int.Distance(p, midpoint))
            .First();

        return new PathConnection(regionA, regionB, seedA, seedB);
    }

    private List<PathConnection> RemoveDuplicateConnections(List<PathConnection> connections)
    {
        var uniqueConnections = new List<PathConnection>();
        var processedPairs = new HashSet<string>();

        foreach (var connection in connections)
        {
            string key1 = $"{connection.regionA}-{connection.regionB}";
            string key2 = $"{connection.regionB}-{connection.regionA}";

            if (!processedPairs.Contains(key1) && !processedPairs.Contains(key2))
            {
                uniqueConnections.Add(connection);
                processedPairs.Add(key1);
                processedPairs.Add(key2);
            }
        }

        return uniqueConnections;
    }

    private List<PathConnection> CreateMinimalSpanningTree(List<PathConnection> allConnections)
    {
        if (!connectAllRegions || allConnections.Count == 0)
            return allConnections.Take(maxPathConnections).ToList();

        // Kruskal's algorithm for MST
        var mst = new List<PathConnection>();
        var sortedConnections = allConnections.OrderBy(c => c.length).ToList();
        var unionFind = new UnionFind(regionCount);

        foreach (var connection in sortedConnections)
        {
            if (unionFind.Find(connection.regionA) != unionFind.Find(connection.regionB))
            {
                unionFind.Union(connection.regionA, connection.regionB);
                mst.Add(connection);
                
                if (mst.Count >= regionCount - 1)
                    break;
            }
        }

        return mst;
    }

    private void GeneratePathNetwork(List<PathConnection> connections)
    {
        foreach (var connection in connections)
        {
            List<Vector2Int> path;
            
            if (useAStar)
            {
                path = FindAStarPath(connection.startPoint, connection.endPoint);
            }
            else
            {
                path = FindOrthogonalPath(connection.startPoint, connection.endPoint);
            }

            if (path != null && path.Count > 0)
            {
                var updatedConnection = connection;
                updatedConnection.path = path;
                pathConnections.Add(updatedConnection);

                // Add all path points to pathTiles
                foreach (var point in path)
                {
                    pathTiles.Add(point);
                }
            }
        }
    }

    private List<Vector2Int> FindAStarPath(Vector2Int start, Vector2Int end)
    {
        var openSet = new List<AStarNode>();
        var closedSet = new HashSet<Vector2Int>();
        var allNodes = new Dictionary<Vector2Int, AStarNode>();

        var startNode = new AStarNode(start, null, 0, GetHeuristic(start, end));
        openSet.Add(startNode);
        allNodes[start] = startNode;

        while (openSet.Count > 0)
        {
            // Get node with lowest F cost
            var current = openSet.OrderBy(n => n.F).ThenBy(n => n.H).First();
            openSet.Remove(current);
            closedSet.Add(current.position);

            if (current.position == end)
            {
                return ReconstructAStarPath(current);
            }

            // Check all 4 orthogonal neighbors
            var neighbors = new Vector2Int[]
            {
                current.position + Vector2Int.up,
                current.position + Vector2Int.down,
                current.position + Vector2Int.left,
                current.position + Vector2Int.right
            };

            foreach (var neighborPos in neighbors)
            {
                if (!IsValidPosition(neighborPos) || closedSet.Contains(neighborPos))
                    continue;

                float tentativeG = current.G + GetMovementCost(current.position, neighborPos);

                if (allNodes.TryGetValue(neighborPos, out var existingNode))
                {
                    if (tentativeG < existingNode.G)
                    {
                        existingNode.parent = current;
                        existingNode.G = tentativeG;
                    }
                }
                else
                {
                    var newNode = new AStarNode(neighborPos, current, tentativeG, GetHeuristic(neighborPos, end));
                    openSet.Add(newNode);
                    allNodes[neighborPos] = newNode;
                }
            }
        }

        return null; // No path found
    }

    private List<Vector2Int> FindOrthogonalPath(Vector2Int start, Vector2Int end)
    {
        var path = new List<Vector2Int>();
        var current = start;
        path.Add(current);

        // Simple orthogonal pathfinding - go horizontal first, then vertical
        while (current.x != end.x)
        {
            current.x += current.x < end.x ? 1 : -1;
            path.Add(current);
        }

        while (current.y != end.y)
        {
            current.y += current.y < end.y ? 1 : -1;
            path.Add(current);
        }

        return path;
    }

    private float GetHeuristic(Vector2Int from, Vector2Int to)
    {
        // Manhattan distance for orthogonal movement
        return Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
    }

    private float GetMovementCost(Vector2Int from, Vector2Int to)
    {
        // Prefer staying in same region, but allow crossing
        float baseCost = 1f;
        
        if (regionMap[from.x, from.y] != regionMap[to.x, to.y])
        {
            baseCost *= 1.5f; // Slightly higher cost for crossing regions
        }

        // Slight preference for continuing in straight lines
        return baseCost;
    }

    private bool IsValidPosition(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < mapWidth && pos.y >= 0 && pos.y < mapHeight;
    }

    private List<Vector2Int> ReconstructAStarPath(AStarNode endNode)
    {
        var path = new List<Vector2Int>();
        var current = endNode;

        while (current != null)
        {
            path.Add(current.position);
            current = current.parent;
        }

        path.Reverse();
        return path;
    }

    private void CreateFinalMap()
    {
        finalMap = new int[mapWidth, mapHeight];

        // Initialize with region IDs
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                finalMap[x, y] = regionMap[x, y];
            }
        }

        // Add paths
        foreach (var pathTile in pathTiles)
        {
            if (IsValidPosition(pathTile))
            {
                finalMap[pathTile.x, pathTile.y] = -1; // -1 represents path
            }
        }

        // Add seed points as special tiles
        for (int i = 0; i < seedPoints.Count; i++)
        {
            var seed = seedPoints[i];
            if (IsValidPosition(seed))
            {
                finalMap[seed.x, seed.y] = -2; // -2 represents region centers
            }
        }
    }

    // A* Node class
    private class AStarNode
    {
        public Vector2Int position;
        public AStarNode parent;
        public float G; // Cost from start
        public float H; // Heuristic cost to end
        public float F => G + H; // Total cost

        public AStarNode(Vector2Int pos, AStarNode par, float g, float h)
        {
            position = pos;
            parent = par;
            G = g;
            H = h;
        }
    }

    // Union-Find data structure for MST
    private class UnionFind
    {
        private int[] parent;
        private int[] rank;

        public UnionFind(int size)
        {
            parent = new int[size];
            rank = new int[size];
            for (int i = 0; i < size; i++)
            {
                parent[i] = i;
                rank[i] = 0;
            }
        }

        public int Find(int x)
        {
            if (parent[x] != x)
                parent[x] = Find(parent[x]);
            return parent[x];
        }

        public void Union(int x, int y)
        {
            int rootX = Find(x);
            int rootY = Find(y);

            if (rootX != rootY)
            {
                if (rank[rootX] < rank[rootY])
                    parent[rootX] = rootY;
                else if (rank[rootX] > rank[rootY])
                    parent[rootY] = rootX;
                else
                {
                    parent[rootY] = rootX;
                    rank[rootX]++;
                }
            }
        }
    }

    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            GenerateHeIsComingMap();
        }

        // Visualization
        if (seedPoints == null || seedPoints.Count == 0) return;

        // Draw seed points (region centers)
        using (Draw.WithColor(Color.red))
        {
            foreach (var seed in seedPoints)
            {
                DrawSeed(seed, 0.3f);
            }
        }

        // Draw path connections
        using (Draw.WithColor(Color.yellow))
        {
            foreach (var connection in pathConnections)
            {
                if (connection.path != null && connection.path.Count > 1)
                {
                    for (int i = 0; i < connection.path.Count - 1; i++)
                    {
                        Vector3 start = new Vector3(connection.path[i].x, connection.path[i].y, 0);
                        Vector3 end = new Vector3(connection.path[i + 1].x, connection.path[i + 1].y, 0);
                        Draw.Line(start, end);
                    }
                }
            }
        }
        
        // Draw start markers
        using (Draw.WithColor(Color.purple))
        {
            foreach (var connection in pathConnections)
            {
                Draw.Circle(new Vector3(connection.startPoint.x, connection.startPoint.y, 0), Vector3.forward, 0.2f);
            }
        }

// Draw end markers
        using (Draw.WithColor(Color.green))
        {
            foreach (var connection in pathConnections)
            {
                Draw.Circle(new Vector3(connection.endPoint.x, connection.endPoint.y, 0), Vector3.forward, 0.2f);
            }
        }

        // Draw path tiles
        using (Draw.WithColor(Color.cyan))
        {
            foreach (var tile in pathTiles)
            {
                Vector3 pos = new Vector3(tile.x, tile.y, 0);
                Draw.Circle(pos, Vector3.forward, 0.1f);
            }
        }
    }

    void DrawSeed(Vector2Int pos, float size = 0.2f)
    {
        Vector3 center = new Vector3(pos.x, pos.y, 0);
        Draw.Circle(center, Vector3.forward, size);
    }

    // Public accessors
    public List<Vector2Int> GetSeeds() => seedPoints;
    public int[,] GetFinalMap() => finalMap;
    public List<PathConnection> GetPathConnections() => pathConnections;
}