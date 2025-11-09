using UnityEngine;
using Drawing;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;

public class VoronoiDiagramGenerator5 : MonoBehaviour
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
    public bool showCentroids = false;

    [Header("Centroid Paths")]
    [Tooltip("Show paths connecting centroids")]
    public bool showCentroidPaths = true;
    
    [Tooltip("Path line width")]
    public float pathLineWidth = 3f;
    
    [Tooltip("Path color")]
    public Color pathColor = new Color(0f, 1f, 0f, 0.8f); // Green

    private Vector2[] seedPoints;
    private Color[] regionColors;
    private int[,] regionMap;
    private int gridCols;
    private int gridRows;
    private float cellWidth;
    private float cellHeight;
    private Vector2[] centroids;
    private List<CentroidConnection> centroidConnections;
    private int[,] gridIndexMap; // Maps grid position to centroid index

    private class CentroidConnection
    {
        public int fromIndex;
        public int toIndex;
        public List<Vector2> path;

        public CentroidConnection(int from, int to, List<Vector2> pathPoints)
        {
            fromIndex = from;
            toIndex = to;
            path = pathPoints;
        }
    }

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

        // Calculate grid dimensions based on region count
        gridCols = Mathf.CeilToInt(Mathf.Sqrt(regionCount));
        gridRows = Mathf.CeilToInt((float)regionCount / gridCols);

        // Initialize grid index map
        gridIndexMap = new int[gridCols, gridRows];
        for (int i = 0; i < gridCols; i++)
        {
            for (int j = 0; j < gridRows; j++)
            {
                gridIndexMap[i, j] = -1; // -1 means no region
            }
        }

        // Calculate cell dimensions for the grid
        cellWidth = (float)mapWidth / gridCols;
        cellHeight = (float)mapHeight / gridRows;

        int seedIndex = 0;
        for (int row = 0; row < gridRows && seedIndex < regionCount; row++)
        {
            for (int col = 0; col < gridCols && seedIndex < regionCount; col++)
            {
                // Store which centroid is in which grid cell
                gridIndexMap[col, row] = seedIndex;

                // Define boundaries for this grid cell
                float minX = col * cellWidth;
                float maxX = (col + 1) * cellWidth;
                float minY = row * cellHeight;
                float maxY = (row + 1) * cellHeight;

                // Calculate center of the cell
                float centerX = (minX + maxX) / 2f;
                float centerY = (minY + maxY) / 2f;

                // Calculate maximum offset based on randomness factor
                float maxOffsetX = (cellWidth / 2f) * randomnessFactor;
                float maxOffsetY = (cellHeight / 2f) * randomnessFactor;

                // Generate random seed around the center with controlled randomness
                float x = centerX + Random.Range(-maxOffsetX, maxOffsetX);
                float y = centerY + Random.Range(-maxOffsetY, maxOffsetY);

                // Clamp to ensure we stay within grid cell boundaries
                x = Mathf.Clamp(x, minX, maxX);
                y = Mathf.Clamp(y, minY, maxY);

                seedPoints[seedIndex] = new Vector2(x, y);
                regionColors[seedIndex] = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.7f, 1f);
                
                seedIndex++;
            }
        }

        // Precompute region ownership
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                regionMap[x, y] = GetNearestSeedIndex(x, y);
            }
        }

        // Calculate centroids
        CalculateCentroids();
        
        // Generate paths between centroids
        GenerateCentroidPaths();
    }

    void CalculateCentroids()
    {
        centroids = new Vector2[regionCount];
        int[] cellCounts = new int[regionCount];

        // Sum up all cell positions for each region
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                centroids[region] += new Vector2(x, y);
                cellCounts[region]++;
            }
        }

        // Divide by cell count to get average position (centroid)
        for (int i = 0; i < regionCount; i++)
        {
            if (cellCounts[i] > 0)
            {
                centroids[i] /= cellCounts[i];
            }
        }
    }

    void GenerateCentroidPaths()
    {
        centroidConnections = new List<CentroidConnection>();
        
        if (regionCount < 2) return;

        // Create grid-based connections (rectangular lattice)
        // Connect each centroid to its right and top neighbors in the grid
        for (int row = 0; row < gridRows; row++)
        {
            for (int col = 0; col < gridCols; col++)
            {
                int currentIndex = gridIndexMap[col, row];
                if (currentIndex == -1) continue; // No region in this grid cell

                // Connect to right neighbor
                if (col + 1 < gridCols)
                {
                    int rightIndex = gridIndexMap[col + 1, row];
                    if (rightIndex != -1)
                    {
                        List<Vector2> path = FindAStarPath(
                            centroids[currentIndex],
                            centroids[rightIndex]
                        );
                        centroidConnections.Add(new CentroidConnection(
                            currentIndex,
                            rightIndex,
                            path
                        ));
                    }
                }

                // Connect to top neighbor
                if (row + 1 < gridRows)
                {
                    int topIndex = gridIndexMap[col, row + 1];
                    if (topIndex != -1)
                    {
                        List<Vector2> path = FindAStarPath(
                            centroids[currentIndex],
                            centroids[topIndex]
                        );
                        centroidConnections.Add(new CentroidConnection(
                            currentIndex,
                            topIndex,
                            path
                        ));
                    }
                }
            }
        }
    }

    private class PathNode
    {
        public int x, y;
        public float g, h;
        public PathNode parent;

        public float F => g + h;

        public PathNode(int x, int y, float g, float h, PathNode parent)
        {
            this.x = x;
            this.y = y;
            this.g = g;
            this.h = h;
            this.parent = parent;
        }
    }

    List<Vector2> FindAStarPath(Vector2 start, Vector2 end)
    {
        int startX = Mathf.RoundToInt(start.x);
        int startY = Mathf.RoundToInt(start.y);
        int endX = Mathf.RoundToInt(end.x);
        int endY = Mathf.RoundToInt(end.y);

        // Clamp to valid bounds
        startX = Mathf.Clamp(startX, 0, mapWidth - 1);
        startY = Mathf.Clamp(startY, 0, mapHeight - 1);
        endX = Mathf.Clamp(endX, 0, mapWidth - 1);
        endY = Mathf.Clamp(endY, 0, mapHeight - 1);

        Dictionary<int, PathNode> openDict = new Dictionary<int, PathNode>();
        HashSet<int> closedSet = new HashSet<int>();
        
        int startHash = startX * mapHeight + startY;
        PathNode startNode = new PathNode(startX, startY, 0, 
            Mathf.Abs(endX - startX) + Mathf.Abs(endY - startY), null);
        openDict[startHash] = startNode;

        while (openDict.Count > 0)
        {
            // Get node with lowest F score
            PathNode current = openDict.Values.OrderBy(n => n.F).ThenBy(n => n.h).First();
            int currentHash = current.x * mapHeight + current.y;
            
            openDict.Remove(currentHash);
            closedSet.Add(currentHash);

            // Check if we reached the goal
            if (current.x == endX && current.y == endY)
            {
                return ReconstructPath(current, start, end);
            }

            // Check 8 neighbors (including diagonals)
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    int nx = current.x + dx;
                    int ny = current.y + dy;

                    // Validate bounds
                    if (nx < 0 || nx >= mapWidth || ny < 0 || ny >= mapHeight) continue;

                    int neighborHash = nx * mapHeight + ny;
                    if (closedSet.Contains(neighborHash)) continue;

                    // Calculate cost
                    float moveCost = (dx != 0 && dy != 0) ? 1.414f : 1f;
                    float newG = current.g + moveCost;
                    float h = Mathf.Abs(endX - nx) + Mathf.Abs(endY - ny); // Manhattan distance

                    // Check if this path to neighbor is better
                    if (openDict.TryGetValue(neighborHash, out PathNode existingNode))
                    {
                        if (newG < existingNode.g)
                        {
                            existingNode.g = newG;
                            existingNode.parent = current;
                        }
                    }
                    else
                    {
                        PathNode neighbor = new PathNode(nx, ny, newG, h, current);
                        openDict[neighborHash] = neighbor;
                    }
                }
            }
        }

        // If no path found (shouldn't happen), return straight line
        Debug.LogWarning($"No path found from ({startX},{startY}) to ({endX},{endY}), using straight line");
        return new List<Vector2> { start, end };
    }

    List<Vector2> ReconstructPath(PathNode endNode, Vector2 actualStart, Vector2 actualEnd)
    {
        List<Vector2> path = new List<Vector2>();
        PathNode current = endNode;

        while (current != null)
        {
            path.Add(new Vector2(current.x, current.y));
            current = current.parent;
        }

        path.Reverse();

        // Ensure the path includes the exact start and end centroids
        if (path.Count > 0)
        {
            path[0] = actualStart;
            path[path.Count - 1] = actualEnd;
        }
        else
        {
            path.Add(actualStart);
            path.Add(actualEnd);
        }

        return path;
    }

    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            GenerateRegions();
        }

        DrawVoronoi();
    }

    void DrawVoronoi()
    {
        if (seedPoints == null || seedPoints.Length == 0)
            GenerateRegions();

        // --- 1️⃣ Draw colored Voronoi cells ---
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                Rect rect = new Rect(x * cellSize, y * cellSize, cellSize, cellSize);

                using (Draw.WithColor(regionColors[region]))
                    Draw.SolidRectangle(rect);
            }
        }

        // --- 2️⃣ Draw Voronoi region borders (straight edges) ---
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

                    // Draw clean line between distinct regions
                    if (current != right)
                    {
                        // Vertical border between cells
                        Draw.Line(
                            new Vector3((x + 1) * cellSize, y * cellSize, 0),
                            new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                        );
                    }

                    if (current != up)
                    {
                        // Horizontal border between cells
                        Draw.Line(
                            new Vector3(x * cellSize, (y + 1) * cellSize, 0),
                            new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                        );
                    }
                }
            }
        }

        // --- 3️⃣ Draw distribution grid lines ---
        if (showGridLines)
        {
            using (Draw.WithColor(new Color(1f, 1f, 0f, 0.5f))) // Semi-transparent yellow
            using (Draw.WithLineWidth(1f))
            {
                // Draw vertical grid lines
                for (int col = 0; col <= gridCols; col++)
                {
                    float x = col * cellWidth * cellSize;
                    Draw.Line(
                        new Vector3(x, 0, 0),
                        new Vector3(x, mapHeight * cellSize, 0)
                    );
                }

                // Draw horizontal grid lines
                for (int row = 0; row <= gridRows; row++)
                {
                    float y = row * cellHeight * cellSize;
                    Draw.Line(
                        new Vector3(0, y, 0),
                        new Vector3(mapWidth * cellSize, y, 0)
                    );
                }
            }
        }

        // --- 4️⃣ Draw centroid paths ---
        if (showCentroidPaths && centroidConnections != null)
        {
            using (Draw.WithColor(pathColor))
            using (Draw.WithLineWidth(pathLineWidth))
            {
                foreach (var connection in centroidConnections)
                {
                    if (connection.path != null && connection.path.Count >= 2)
                    {
                        // Draw each segment of the path
                        for (int i = 0; i < connection.path.Count - 1; i++)
                        {
                            Vector3 start = new Vector3(
                                connection.path[i].x * cellSize + cellSize / 2f,
                                connection.path[i].y * cellSize + cellSize / 2f,
                                -0.1f // Slightly forward to be visible above cells
                            );
                            Vector3 end = new Vector3(
                                connection.path[i + 1].x * cellSize + cellSize / 2f,
                                connection.path[i + 1].y * cellSize + cellSize / 2f,
                                -0.1f
                            );

                            Draw.Line(start, end);
                        }
                    }
                    else if (connection.path == null || connection.path.Count < 2)
                    {
                        // Fallback: draw direct line if path is invalid
                        Vector3 start = new Vector3(
                            centroids[connection.fromIndex].x * cellSize + cellSize / 2f,
                            centroids[connection.fromIndex].y * cellSize + cellSize / 2f,
                            -0.1f
                        );
                        Vector3 end = new Vector3(
                            centroids[connection.toIndex].x * cellSize + cellSize / 2f,
                            centroids[connection.toIndex].y * cellSize + cellSize / 2f,
                            -0.1f
                        );
                        Draw.Line(start, end);
                    }
                }
            }
        }

        // --- 5️⃣ Draw seed points ---
        using (Draw.WithColor(Color.white))
        {
            foreach (var seed in seedPoints)
            {
                Vector3 pos = new Vector3(seed.x * cellSize + cellSize / 2f, seed.y * cellSize + cellSize / 2f, 0);
                Draw.Circle(pos, Vector3.forward, cellSize * 0.5f);
            }
        }

        // --- 6️⃣ Draw centroids ---
        if (showCentroids && centroids != null)
        {
            using (Draw.WithColor(new Color(1f, 0f, 1f, 1f))) // Magenta
            using (Draw.WithLineWidth(3f))
            {
                foreach (var centroid in centroids)
                {
                    Vector3 pos = new Vector3(centroid.x * cellSize + cellSize / 2f, centroid.y * cellSize + cellSize / 2f, 0);
                    
                    // Draw a distinctive cross/plus shape for centroids
                    float size = cellSize * 0.8f;
                    Draw.Line(pos + new Vector3(-size, 0, 0), pos + new Vector3(size, 0, 0));
                    Draw.Line(pos + new Vector3(0, -size, 0), pos + new Vector3(0, size, 0));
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
}