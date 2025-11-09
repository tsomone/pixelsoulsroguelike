using UnityEngine;
using Drawing;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Linq;

public class VoronoiDiagramGenerator6 : MonoBehaviour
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

    [Header("Path Visualization")]
    [Tooltip("Show walkable paths as rectangles")]
    public bool showPaths = true;
    
    [Tooltip("Path cell color")]
    public Color pathColor = new Color(0.2f, 0.2f, 0.2f, 1f); // Dark gray for walkable paths

    [Header("Region Visualization")]
    [Tooltip("Show colored Voronoi regions")]
    public bool showRegions = false;
    
    [Tooltip("Show region borders")]
    public bool showBorders = false;

    private Vector2[] seedPoints;
    private Color[] regionColors;
    private int[,] regionMap;
    private int gridCols;
    private int gridRows;
    private float cellWidth;
    private float cellHeight;
    private Vector2[] centroids;
    private List<CentroidConnection> centroidConnections;
    private int[,] gridIndexMap;
    
    [Header("References")]
    public RegionFiller regionFiller;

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
        
        // ✅ Auto-fill after regenerating
        if (regionFiller != null)
        {
            regionFiller.FillRegions();
        }
    }

    [ContextMenu("Generate Regions")]
    public void GenerateRegions()
    {
        seedPoints = new Vector2[regionCount];
        regionColors = new Color[regionCount];
        regionMap = new int[mapWidth, mapHeight];

        gridCols = Mathf.CeilToInt(Mathf.Sqrt(regionCount));
        gridRows = Mathf.CeilToInt((float)regionCount / gridCols);

        gridIndexMap = new int[gridCols, gridRows];
        for (int i = 0; i < gridCols; i++)
        {
            for (int j = 0; j < gridRows; j++)
            {
                gridIndexMap[i, j] = -1;
            }
        }

        cellWidth = (float)mapWidth / gridCols;
        cellHeight = (float)mapHeight / gridRows;

        int seedIndex = 0;
        for (int row = 0; row < gridRows && seedIndex < regionCount; row++)
        {
            for (int col = 0; col < gridCols && seedIndex < regionCount; col++)
            {
                gridIndexMap[col, row] = seedIndex;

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

        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                regionMap[x, y] = GetNearestSeedIndex(x, y);
            }
        }

        CalculateCentroids();
        GenerateCentroidPaths();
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
            {
                centroids[i] /= cellCounts[i];
            }
        }
    }

    void GenerateCentroidPaths()
    {
        centroidConnections = new List<CentroidConnection>();
        
        if (regionCount < 2) return;

        for (int row = 0; row < gridRows; row++)
        {
            for (int col = 0; col < gridCols; col++)
            {
                int currentIndex = gridIndexMap[col, row];
                if (currentIndex == -1) continue;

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
                        
                        MarkPathInMap(path);
                    }
                }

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
                        
                        MarkPathInMap(path);
                    }
                }
            }
        }
    }

    void MarkPathInMap(List<Vector2> path)
    {
        if (path == null) return;

        // Mark all path cells
        for (int i = 0; i < path.Count; i++)
        {
            int x = Mathf.RoundToInt(path[i].x);
            int y = Mathf.RoundToInt(path[i].y);

            // Validate bounds
            if (x >= 0 && x < mapWidth && y >= 0 && y < mapHeight)
            {
                regionMap[x, y] = -1;
            }

            // Fill diagonal gaps - if this is a diagonal move, mark ONE corner cell
            if (i > 0)
            {
                int prevX = Mathf.RoundToInt(path[i - 1].x);
                int prevY = Mathf.RoundToInt(path[i - 1].y);

                int dx = x - prevX;
                int dy = y - prevY;

                // Check if it's a diagonal move (both x and y changed)
                if (dx != 0 && dy != 0)
                {
                    // Mark only ONE adjacent cell to create a 1-width zigzag path
                    // Alternate between horizontal-first and vertical-first based on index
                    // This creates a consistent zigzag pattern
                    
                    if (i % 2 == 0)
                    {
                        // Even steps: go horizontal first (mark cell sharing Y with previous)
                        if (x >= 0 && x < mapWidth && prevY >= 0 && prevY < mapHeight)
                        {
                            regionMap[x, prevY] = -1;
                        }
                    }
                    else
                    {
                        // Odd steps: go vertical first (mark cell sharing X with previous)
                        if (prevX >= 0 && prevX < mapWidth && y >= 0 && y < mapHeight)
                        {
                            regionMap[prevX, y] = -1;
                        }
                    }
                }
            }
        }
    }
    
    // Add to VoronoiDiagramGenerator6.cs
    public int[,] GetFinalMap()
    {
        return regionMap;
    }

    public List<Vector2Int> GetSeeds()
    {
        List<Vector2Int> seeds = new List<Vector2Int>();
        for (int i = 0; i < seedPoints.Length; i++)
        {
            seeds.Add(new Vector2Int(
                Mathf.RoundToInt(seedPoints[i].x),
                Mathf.RoundToInt(seedPoints[i].y)
            ));
        }
        return seeds;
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
            PathNode current = openDict.Values.OrderBy(n => n.F).ThenBy(n => n.h).First();
            int currentHash = current.x * mapHeight + current.y;
            
            openDict.Remove(currentHash);
            closedSet.Add(currentHash);

            if (current.x == endX && current.y == endY)
            {
                List<Vector2> rawPath = ReconstructPath(current, start, end);
                return SmoothPath(rawPath);
            }

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    int nx = current.x + dx;
                    int ny = current.y + dy;

                    if (nx < 0 || nx >= mapWidth || ny < 0 || ny >= mapHeight) continue;

                    int neighborHash = nx * mapHeight + ny;
                    if (closedSet.Contains(neighborHash)) continue;

                    float moveCost = (dx != 0 && dy != 0) ? 1.414f : 1f;
                    float newG = current.g + moveCost;
                    float h = Mathf.Abs(endX - nx) + Mathf.Abs(endY - ny);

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

        Debug.LogWarning($"No path found from ({startX},{startY}) to ({endX},{endY}), using straight line");
        return new List<Vector2> { start, end };
    }

    List<Vector2> SmoothPath(List<Vector2> path)
    {
        if (path == null || path.Count <= 2) return path;

        List<Vector2> smoothed = new List<Vector2>();
        smoothed.Add(path[0]);

        // Interpolate between path points to create smoother transitions
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector2 current = path[i];
            Vector2 next = path[i + 1];
            
            // Calculate distance between points
            float distance = Vector2.Distance(current, next);
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance));
            
            // Add interpolated points
            for (int j = 1; j <= steps; j++)
            {
                float t = (float)j / steps;
                Vector2 interpolated = Vector2.Lerp(current, next, t);
                smoothed.Add(interpolated);
            }
        }

        return smoothed;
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
            
            // ✅ Auto-fill after regenerating
            if (regionFiller != null)
            {
                regionFiller.FillRegions();
            }
        }

        DrawVoronoi();
    }

    void DrawVoronoi()
    {
        if (seedPoints == null || seedPoints.Length == 0)
            GenerateRegions();

        // Draw all cells based on regionMap array
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                Rect rect = new Rect(x * cellSize, y * cellSize, cellSize, cellSize);

                if (region == -1)
                {
                    // Draw path cells
                    if (showPaths)
                    {
                        using (Draw.WithColor(pathColor))
                            Draw.SolidRectangle(rect);
                    }
                }
                else
                {
                    // Draw region cells
                    if (showRegions)
                    {
                        using (Draw.WithColor(regionColors[region]))
                            Draw.SolidRectangle(rect);
                    }
                }
            }
        }

        // Draw region borders
        if (showBorders)
        {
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

                        // Only draw borders between different regions (not paths)
                        if (current >= 0 && right >= 0 && current != right)
                        {
                            Draw.Line(
                                new Vector3((x + 1) * cellSize, y * cellSize, 0),
                                new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                            );
                        }

                        if (current >= 0 && up >= 0 && current != up)
                        {
                            Draw.Line(
                                new Vector3(x * cellSize, (y + 1) * cellSize, 0),
                                new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                            );
                        }
                    }
                }
            }
        }

        // Draw distribution grid lines
        if (showGridLines)
        {
            using (Draw.WithColor(new Color(1f, 1f, 0f, 0.5f)))
            using (Draw.WithLineWidth(1f))
            {
                for (int col = 0; col <= gridCols; col++)
                {
                    float x = col * cellWidth * cellSize;
                    Draw.Line(
                        new Vector3(x, 0, 0),
                        new Vector3(x, mapHeight * cellSize, 0)
                    );
                }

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

        // Draw centroids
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