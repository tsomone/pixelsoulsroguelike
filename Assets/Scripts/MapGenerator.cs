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

    private void Start()
    {
        StartCoroutine(GenerateMap());
    }

    private IEnumerator GenerateMap()
    {
        _seedPoints = GenerateSeedsGrid();
        GenerateEuclideanVoronoi();
        _centroids = ComputeRegionCentroids(_regionMap);
        
        // After computing centroids
        _sortedCentroids = _centroids.OrderByDescending(c => c.Value.y)
            .ToList();
        
        yield return null;
    }


    private void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            StartCoroutine(GenerateMap());
        }

        if (_regionMap == null) return;

        // Draw tiles colored by region
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                int region = _regionMap[x, y];
                Color c = _regionColors[region];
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

                seeds.Add(new Vector2Int(x, y));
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
            centroids[kv.Key] = kv.Value / count[kv.Key];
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
}