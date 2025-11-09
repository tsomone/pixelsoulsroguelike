using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Drawing;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class MapGenerator : MonoBehaviour
{
    [Header("Map Settings")] public int mapWidth = 50;
    public int mapHeight = 50;
    public int regionCount = 8;

    private List<Vector2Int> _seedPoints = new();
    private int[,] _regionMap;
    private Color[] _regionColors;

    private Dictionary<int, Vector2> _centroids;
    private List<KeyValuePair<int, Vector2>> _sortedCentroids;

    // Connected nodes
    private HashSet<(int, int)> _neighborEdges;
    private Dictionary<int, List<int>> _connectedNodes;

    // Highlighting
    private int _currentHighlightIndex = -1;

    private void Start()
    {
        StartCoroutine(GenerateMap());
    }

    private IEnumerator GenerateMap()
    {
        _regionMap = new int[mapWidth, mapHeight];
        _seedPoints = GenerateSeedsGrid();
        GenerateEuclideanVoronoi();
        _centroids = ComputeRegionCentroids(_regionMap);

        // After computing centroids
        _sortedCentroids = _centroids.OrderByDescending(c => c.Value.y)
            .ToList();

        // Generate connected nodes list
        _neighborEdges = FindRegionNeighbors(_regionMap);
        _connectedNodes = BuildConnectedNodesList();

        // Draw A* paths between all connected nodes
        // DrawAllPaths();
        GeneratePaths();

        // // Reset highlight index when regenerating
        // _currentHighlightIndex = -1;

        yield return null;
    }

    private void DrawAllPaths()
    {
        if (_centroids != null && _connectedNodes != null)
        {
            var pathfinder = new Pathfinder(_centroids, _connectedNodes);
            HashSet<(int, int)> processedConnections = new HashSet<(int, int)>();

            foreach (var centroid in _centroids)
            {
                int nodeKey = centroid.Key;

                // Draw A* paths to ALL connected nodes
                if (_connectedNodes.ContainsKey(nodeKey))
                {
                    foreach (int connectedNodeKey in _connectedNodes[nodeKey])
                    {
                        if (_centroids.ContainsKey(connectedNodeKey))
                        {
                            // Avoid drawing the same connection twice (A->B and B->A)
                            int minKey = Mathf.Min(nodeKey, connectedNodeKey);
                            int maxKey = Mathf.Max(nodeKey, connectedNodeKey);

                            if (!processedConnections.Contains((minKey, maxKey)))
                            {
                                processedConnections.Add((minKey, maxKey));

                                // Find A* path between connected centroids
                                var path = pathfinder.FindPath(nodeKey, connectedNodeKey);

                                if (path.Count > 1)
                                {
                                    // Set ALL path positions to -1 in region map
                                    foreach (var pathPoint in path)
                                    {
                                        int x = Mathf.RoundToInt(pathPoint.x);
                                        int y = Mathf.RoundToInt(pathPoint.y);

                                        // Make sure coordinates are within bounds
                                        if (x >= 0 && x < mapWidth && y >= 0 && y < mapHeight)
                                        {
                                            _regionMap[x, y] = -1;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    private void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            StartCoroutine(GenerateMap());
        }

        // if (Keyboard.current.spaceKey.wasPressedThisFrame)
        // {
        //     if (_sortedCentroids != null && _sortedCentroids.Count > 0)
        //     {
        //         _currentHighlightIndex++;
        //         if (_currentHighlightIndex >= _sortedCentroids.Count)
        //         {
        //             _currentHighlightIndex = 0; // Loop back to start
        //         }
        //
        //         Debug.Log(
        //             $"Highlighting Node {_sortedCentroids[_currentHighlightIndex].Key} at position {_sortedCentroids[_currentHighlightIndex].Value}");
        //     }
        // }

        if (_regionMap == null) return;

        // Draw tiles colored by region
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                int region = _regionMap[x, y];
                Color c;

                if (region == -1)
                {
                    // Path tiles - use white color
                    c = Color.yellow;
                }
                else
                {
                    // c = _regionColors[region];
                    c = Color.black;
                }

                using (Draw.WithColor(c))
                {
                    Rect rect = new Rect(x, y, 1, 1);
                    Draw.xy.SolidRectangle(rect);
                }
            }
        }

        // Draw centroids
        if (_centroids != null)
        {
            using (Draw.WithColor(Color.magenta))
            {
                foreach (var c in _centroids.Values)
                {
                    Vector3 pos = new Vector3(c.x, c.y, 0);
                    Draw.Circle(pos, Vector3.forward, 0.3f);
                }
            }
        }
    }

    private void GeneratePaths()
    {
        HashSet<(int, int)> processedConnections = new HashSet<(int, int)>();

        foreach (var centroid in _centroids)
        {
            int nodeKey = centroid.Key;
            Vector2 nodePos = centroid.Value;

            if (_connectedNodes.TryGetValue(nodeKey, out List<int> connected))
            {
                // Sort connected nodes by distance
                var closest = connected
                    .Select(id => new
                    {
                        id,
                        dist = Vector2.Distance(nodePos, _centroids[id])
                    })
                    .OrderBy(x => x.dist)
                    .Take(2) // keep only 2 closest
                    .ToList();

                foreach (var c in closest)
                {
                    int minKey = Mathf.Min(nodeKey, c.id);
                    int maxKey = Mathf.Max(nodeKey, c.id);

                    if (!processedConnections.Contains((minKey, maxKey)))
                    {
                        processedConnections.Add((minKey, maxKey));

                        // Convert centroids to tile indices
                        int x0 = Mathf.RoundToInt(nodePos.x - 0.5f);
                        int y0 = Mathf.RoundToInt(nodePos.y - 0.5f);
                        int x1 = Mathf.RoundToInt(_centroids[c.id].x - 0.5f);
                        int y1 = Mathf.RoundToInt(_centroids[c.id].y - 0.5f);

                        // Bounds check
                        if (x0 >= 0 && x0 < mapWidth && y0 >= 0 && y0 < mapHeight &&
                            x1 >= 0 && x1 < mapWidth && y1 >= 0 && y1 < mapHeight)
                        {
                            // Path between the centroids
                            var result = ArrayPathfinder.FindPath(_regionMap, x0, y0, x1, y1);

                            if (result.Success)
                            {
                                foreach (var (x, y) in result.Path)
                                {
                                    _regionMap[x, y] = -1; // mark path
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    private List<Vector2Int> GenerateSeedsGrid()
    {
        List<Vector2Int> seeds = new List<Vector2Int>();

        // How many cells per row/column
        int gridSize = Mathf.CeilToInt(Mathf.Sqrt(regionCount));

        // Cell dimensions
        float cellW = (float)mapWidth / gridSize;
        float cellH = (float)mapHeight / gridSize;

        for (int gx = 0; gx < gridSize; gx++)
        {
            for (int gy = 0; gy < gridSize; gy++)
            {
                if (seeds.Count >= regionCount)
                    break;

                // Random jitter inside this cell
                int x = Mathf.Clamp(
                    Mathf.RoundToInt(gx * cellW + Random.Range(0f, cellW)),
                    0, mapWidth - 1);
                int y = Mathf.Clamp(
                    Mathf.RoundToInt(gy * cellH + Random.Range(0f, cellH)),
                    0, mapHeight - 1);

                var seed = new Vector2Int(x, y);
                seeds.Add(seed);
            }
        }

        return seeds;
    }

    private void GenerateEuclideanVoronoi()
    {
        _regionMap = new int[mapWidth, mapHeight];
        _regionColors = new Color[regionCount];
        for (int i = 0; i < regionCount; i++)
            _regionColors[i] = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.8f, 1f);

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                float minDist = float.MaxValue;
                int closestSeed = -1;

                for (int i = 0; i < _seedPoints.Count; i++)
                {
                    Vector2Int seed = _seedPoints[i];
                    float dist = Vector2.SqrMagnitude(new Vector2(x, y) - new Vector2(seed.x, seed.y));

                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestSeed = i;
                    }
                }

                _regionMap[x, y] = closestSeed;
            }
        }
    }

    private Dictionary<int, Vector2> ComputeRegionCentroids(int[,] regionMap)
    {
        int w = regionMap.GetLength(0);
        int h = regionMap.GetLength(1);

        Dictionary<int, Vector2> sum = new Dictionary<int, Vector2>();
        Dictionary<int, int> count = new Dictionary<int, int>();

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                int region = regionMap[x, y];
                if (region < 0) continue;

                if (!sum.ContainsKey(region))
                {
                    sum[region] = Vector2.zero;
                    count[region] = 0;
                }

                sum[region] += new Vector2(x + 0.5f, y + 0.5f);
                count[region]++;
            }
        }

        Dictionary<int, Vector2> centroids = new Dictionary<int, Vector2>();
        foreach (var kv in sum)
        {
            Vector2 centroid = kv.Value / count[kv.Key];
            centroids[kv.Key] = centroid;

            // ✅ convert to array index (round to nearest tile)
            int cx = Mathf.RoundToInt(centroid.x - 0.5f);
            int cy = Mathf.RoundToInt(centroid.y - 0.5f);

            // ✅ bounds check before writing
            if (cx >= 0 && cx < w && cy >= 0 && cy < h)
            {
                regionMap[cx, cy] = -1;
            }
        }

        return centroids;
    }

    private HashSet<(int, int)> FindRegionNeighbors(int[,] regionMap)
    {
        int w = regionMap.GetLength(0);
        int h = regionMap.GetLength(1);

        HashSet<(int, int)> edges = new HashSet<(int, int)>();

        for (int x = 0; x < w - 1; x++)
        {
            for (int y = 0; y < h - 1; y++)
            {
                int a = regionMap[x, y];
                if (a < 0) continue;

                // Right neighbor
                int b = regionMap[x + 1, y];
                if (b >= 0 && b != a)
                    edges.Add((Mathf.Min(a, b), Mathf.Max(a, b)));

                // Top neighbor
                b = regionMap[x, y + 1];
                if (b >= 0 && b != a)
                    edges.Add((Mathf.Min(a, b), Mathf.Max(a, b)));
            }
        }

        return edges;
    }

    private Dictionary<int, List<int>> BuildConnectedNodesList()
    {
        Dictionary<int, List<int>> connectedNodes = new Dictionary<int, List<int>>();

        // Initialize all centroids with empty connection lists
        foreach (var centroid in _centroids.Keys)
        {
            connectedNodes[centroid] = new List<int>();
        }

        // Build the adjacency list from neighbor edges
        foreach (var edge in _neighborEdges)
        {
            int regionA = edge.Item1;
            int regionB = edge.Item2;

            // Add bidirectional connections
            if (connectedNodes.ContainsKey(regionA) && connectedNodes.ContainsKey(regionB))
            {
                connectedNodes[regionA].Add(regionB);
                connectedNodes[regionB].Add(regionA);
            }
        }

        // Print the connected nodes list for debugging
        // Debug.Log("=== Connected Nodes List ===");
        // foreach (var node in connectedNodes.Keys.OrderBy(x => x))
        // {
        //     string connections = string.Join(", ", connectedNodes[node].OrderBy(x => x));
        //     Debug.Log($"Node {node}: [{connections}]");
        // }

        return connectedNodes;
    }
}