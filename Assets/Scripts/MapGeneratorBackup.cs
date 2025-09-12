using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Drawing;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class MapGeneratorBackup : MonoBehaviour
{
    [Header("Map Settings")] public int mapWidth = 50;
    public int mapHeight = 50;
    public int regionCount = 8;

    private List<Vector2Int> seedPoints = new();
    private int[,] regionMap;
    private Color[] regionColors;
    private HashSet<Vector2Int> boundaryCorners = new();

    // NEW: store centroids + edges globally
    private Dictionary<int, Vector2> centroids;
    private HashSet<(int, int)> edges;

    // Stores which edges have been drawn (avoid duplicates)
    private HashSet<(int, int)> drawnEdges = new HashSet<(int, int)>();

    private Coroutine drawRoutine;

    private List<List<Vector2Int>> paths = new();
    private int currentPathIndex = 0;

    private HashSet<Vector2Int> drawnTiles = new();

    private void Start()
    {
        GenerateMap();
    }

    private void GenerateMap()
    {
        seedPoints = GenerateSeeds();
        GenerateEuclideanVoronoi();
        FindBoundaryCorners();

        // Compute centroids + edges once per map
        centroids = ComputeRegionCentroids(regionMap);
        edges = FindRegionNeighbors(regionMap);

        // Precompute all centroid-to-centroid paths with A*
        paths.Clear();
        foreach ((int a, int b) in edges)
        {
            Vector2Int start = RoundToTile(centroids[a]);
            Vector2Int goal = RoundToTile(centroids[b]);

            var path = AStarPath(start, goal);
            if (path != null && path.Count > 0)
                paths.Add(path);
        }
    }

    private void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            GenerateMap();
        }

        if (regionMap == null) return;

        // // Draw tiles colored by region
        // for (int x = 0; x < mapWidth; x++)
        // {
        //     for (int y = 0; y < mapHeight; y++)
        //     {
        //         int region = regionMap[x, y];
        //         Color c = regionColors[region];
        //         using (Draw.WithColor(c))
        //         {
        //             Rect rect = new Rect(x, y, 1, 1);
        //             Draw.xy.SolidRectangle(rect);
        //         }
        //     }
        // }
        //
        // // Draw grid lines
        // using (Draw.WithColor(new Color(0.3f, 0.3f, 0.3f, 1f)))
        // {
        //     for (int x = 0; x <= mapWidth; x++)
        //         Draw.Line(new Vector3(x, 0, 0), new Vector3(x, mapHeight, 0));
        //     for (int y = 0; y <= mapHeight; y++)
        //         Draw.Line(new Vector3(0, y, 0), new Vector3(mapWidth, y, 0));
        // }
        //
        // // Draw seed points
        // using (Draw.WithColor(Color.red))
        // {
        //     foreach (var seed in seedPoints)
        //     {
        //         Vector3 center = new Vector3(seed.x + 0.5f, seed.y + 0.5f, 0);
        //         Draw.Circle(center, Vector3.forward, 0.3f);
        //     }
        // }

        // // Draw boundary corners
        // using (Draw.WithColor(Color.blue))
        // {
        //     foreach (var corner in boundaryCorners)
        //     {
        //         Vector3 pos = new Vector3(corner.x, corner.y, 0);
        //         Draw.Circle(pos, Vector3.forward, 0.25f);
        //     }
        // }

        // Draw centroids
        if (centroids != null)
        {
            using (Draw.WithColor(Color.magenta))
            {
                foreach (var c in centroids.Values)
                {
                    Vector3 pos = new Vector3(c.x, c.y, 0);
                    Draw.Circle(pos, Vector3.forward, 0.3f);
                }
            }
        }

        // Draw Voronoi diagram (centroid graph)
        if (edges != null && centroids != null)
        {
            using (Draw.WithColor(Color.black))
            {
                foreach (var (a, b) in edges)
                {
                    if (!centroids.ContainsKey(a) || !centroids.ContainsKey(b)) continue;

                    Vector3 p1 = centroids[a];
                    Vector3 p2 = centroids[b];
                    Draw.Line(p1, p2);
                }
            }
        }

        // foreach ((int a, int b) in edges)
        // {
        //     Vector2Int start = RoundToTile(centroids[a]);
        //     Vector2Int goal = RoundToTile(centroids[b]);
        //
        //     var path = ManhattanPath(start, goal);
        //
        //     foreach (var tile in path)
        //     {
        //         // color tile black
        //         using (Draw.WithColor(Color.black))
        //             Draw.xy.SolidRectangle(new Rect(tile.x, tile.y, 1, 1));
        //     }
        // }

        // ConnectCentroids(centroids, edges);

        // // Press SPACE to draw the next full path
        // if (Keyboard.current.spaceKey.wasPressedThisFrame)
        // {
        //     StepOnePath();
        // }
        //
        // // Always redraw all drawn tiles
        // foreach (var t in drawnTiles)
        // {
        //     using (Draw.WithColor(Color.black))
        //     {
        //         Rect rect = new Rect(t.x, t.y, 1, 1);
        //         Draw.xy.SolidRectangle(rect);
        //     }
        // }


        // var top = GetTopmostCentroid();
        // // Draw topmost centroid in green
        // using (Draw.WithColor(Color.green))
        // {
        //     Vector3 pos = new Vector3(top.Value.x, top.Value.y, 0);
        //     Draw.Circle(pos, Vector3.forward, 0.5f);
        // }
        //
        // // Get children using your preferred method
        // var children = GetTopmostLeftRightChildren3(top);
        //
        // // Draw children in different colors
        // Color[] childColors = { Color.blue, Color.red };
        //
        // for (int i = 0; i < children.Count; i++)
        // {
        //     using (Draw.WithColor(childColors[i % childColors.Length]))
        //     {
        //         Vector3 childPos = new Vector3(children[i].Value.x, children[i].Value.y, 0);
        //         Draw.Circle(childPos, Vector3.forward, 0.4f);
        //     }
        //
        //     // Optional: Draw line connecting parent to child
        //     using (Draw.WithColor(Color.white))
        //     {
        //         Vector3 parentPos = new Vector3(top.Value.x, top.Value.y, 0);
        //         Vector3 childPos = new Vector3(children[i].Value.x, children[i].Value.y, 0);
        //         Draw.Line(parentPos, childPos);
        //     }
        // }
        
        DrawConnectedCentroidTree(regionMap);
    }

    // Method 3: Find children below the parent (useful for top-down tree visualization)
    private List<KeyValuePair<int, Vector2>> GetBelowChildren(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var candidates = new List<(int id, Vector2 pos, float distance)>();

        // Find all centroids below the parent
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key && centroid.Value.y < parent.Value.y)
            {
                float distance = Vector2.Distance(parent.Value, centroid.Value);
                candidates.Add((centroid.Key, centroid.Value, distance));
            }
        }

        // Sort by distance and take the two closest
        candidates.Sort((a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < Mathf.Min(2, candidates.Count); i++)
        {
            children.Add(new KeyValuePair<int, Vector2>(candidates[i].id, candidates[i].pos));
        }

        return children;
    }

    // Method 2: Find children based on direction (left and right from parent's perspective)
    private List<KeyValuePair<int, Vector2>> GetLeftRightChildren(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var leftChild = new KeyValuePair<int, Vector2>(-1, Vector2.zero);
        var rightChild = new KeyValuePair<int, Vector2>(-1, Vector2.zero);

        float minLeftDistance = float.MaxValue;
        float minRightDistance = float.MaxValue;

        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key)
            {
                Vector2 direction = centroid.Value - parent.Value;
                float distance = direction.magnitude;

                // Check if it's to the left or right (based on x-coordinate)
                if (direction.x < 0) // Left side
                {
                    if (distance < minLeftDistance)
                    {
                        minLeftDistance = distance;
                        leftChild = centroid;
                    }
                }
                else if (direction.x > 0) // Right side
                {
                    if (distance < minRightDistance)
                    {
                        minRightDistance = distance;
                        rightChild = centroid;
                    }
                }
            }
        }

        if (leftChild.Key != -1) children.Add(leftChild);
        if (rightChild.Key != -1) children.Add(rightChild);

        return children;
    }

    // Method 1: Find two closest centroids to a parent (most common approach)
    private List<KeyValuePair<int, Vector2>> GetTwoClosestChildren(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var distances = new List<(int id, Vector2 pos, float distance)>();

        // Calculate distances to all other centroids
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key) // Exclude the parent itself
            {
                float distance = Vector2.Distance(parent.Value, centroid.Value);
                distances.Add((centroid.Key, centroid.Value, distance));
            }
        }

        // Sort by distance and take the two closest
        distances.Sort((a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < Mathf.Min(2, distances.Count); i++)
        {
            children.Add(new KeyValuePair<int, Vector2>(distances[i].id, distances[i].pos));
        }

        return children;
    }

    private List<KeyValuePair<int, Vector2>> GetTopmostLeftRightChildren(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var leftChild = new KeyValuePair<int, Vector2>(-1, Vector2.zero);
        var rightChild = new KeyValuePair<int, Vector2>(-1, Vector2.zero);

        float highestLeftY = float.MinValue;
        float highestRightY = float.MinValue;

        // Find centroids below the parent
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key && centroid.Value.y < parent.Value.y)
            {
                // Check if it's to the left or right of the parent
                if (centroid.Value.x < parent.Value.x) // Left side
                {
                    if (centroid.Value.y > highestLeftY)
                    {
                        highestLeftY = centroid.Value.y;
                        leftChild = centroid;
                    }
                }
                else if (centroid.Value.x > parent.Value.x) // Right side
                {
                    if (centroid.Value.y > highestRightY)
                    {
                        highestRightY = centroid.Value.y;
                        rightChild = centroid;
                    }
                }
            }
        }

        // Add found children to the list
        if (leftChild.Key != -1) children.Add(leftChild);
        if (rightChild.Key != -1) children.Add(rightChild);

        return children;
    }

    private List<KeyValuePair<int, Vector2>> GetTopmostNearestLeftRightChildren(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var leftCandidates = new List<KeyValuePair<int, Vector2>>();
        var rightCandidates = new List<KeyValuePair<int, Vector2>>();

        float highestLeftY = float.MinValue;
        float highestRightY = float.MinValue;

        // First pass: Find the highest Y coordinate on each side
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key && centroid.Value.y < parent.Value.y)
            {
                if (centroid.Value.x < parent.Value.x) // Left side
                {
                    if (centroid.Value.y > highestLeftY)
                        highestLeftY = centroid.Value.y;
                }
                else if (centroid.Value.x > parent.Value.x) // Right side
                {
                    if (centroid.Value.y > highestRightY)
                        highestRightY = centroid.Value.y;
                }
            }
        }

        // Second pass: Collect all centroids at the highest Y level on each side
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key && centroid.Value.y < parent.Value.y)
            {
                if (centroid.Value.x < parent.Value.x && Mathf.Approximately(centroid.Value.y, highestLeftY))
                {
                    leftCandidates.Add(centroid);
                }
                else if (centroid.Value.x > parent.Value.x && Mathf.Approximately(centroid.Value.y, highestRightY))
                {
                    rightCandidates.Add(centroid);
                }
            }
        }

        // Third pass: Find the nearest among the topmost candidates
        if (leftCandidates.Count > 0)
        {
            var nearestLeft = leftCandidates.OrderBy(c => Vector2.Distance(parent.Value, c.Value)).First();
            children.Add(nearestLeft);
        }

        if (rightCandidates.Count > 0)
        {
            var nearestRight = rightCandidates.OrderBy(c => Vector2.Distance(parent.Value, c.Value)).First();
            children.Add(nearestRight);
        }

        return children;
    }

    private List<KeyValuePair<int, Vector2>> GetTopmostLeftRightChildren2(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var allCandidates = new List<(KeyValuePair<int, Vector2> centroid, float distance)>();

        // First: Find all centroids below the parent and calculate distances
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key && centroid.Value.y < parent.Value.y)
            {
                float distance = Vector2.Distance(parent.Value, centroid.Value);
                allCandidates.Add((centroid, distance));
            }
        }

        if (allCandidates.Count == 0)
            return children;

        // Sort by distance to get nearest children first
        allCandidates.Sort((a, b) => a.distance.CompareTo(b.distance));

        // Take a reasonable number of nearest candidates (e.g., first half or minimum 4)
        int candidateCount = Mathf.Max(2, Mathf.Min(allCandidates.Count, allCandidates.Count / 2));
        var nearestCandidates = allCandidates.Take(candidateCount).Select(x => x.centroid).ToList();

        // From nearest candidates, find topmost on left and right sides
        var leftChild = new KeyValuePair<int, Vector2>(-1, Vector2.zero);
        var rightChild = new KeyValuePair<int, Vector2>(-1, Vector2.zero);

        float highestLeftY = float.MinValue;
        float highestRightY = float.MinValue;

        foreach (var candidate in nearestCandidates)
        {
            if (candidate.Value.x < parent.Value.x) // Left side
            {
                if (candidate.Value.y > highestLeftY)
                {
                    highestLeftY = candidate.Value.y;
                    leftChild = candidate;
                }
            }
            else if (candidate.Value.x > parent.Value.x) // Right side
            {
                if (candidate.Value.y > highestRightY)
                {
                    highestRightY = candidate.Value.y;
                    rightChild = candidate;
                }
            }
        }

        // Add found children to the list
        if (leftChild.Key != -1) children.Add(leftChild);
        if (rightChild.Key != -1) children.Add(rightChild);

        return children;
    }

    private List<KeyValuePair<int, Vector2>> GetTopmostLeftRightChildren3(KeyValuePair<int, Vector2> parent)
    {
        var children = new List<KeyValuePair<int, Vector2>>();
        var leftCandidates = new List<(KeyValuePair<int, Vector2> centroid, float xDistance)>();
        var rightCandidates = new List<(KeyValuePair<int, Vector2> centroid, float xDistance)>();

        // First: Find all centroids below the parent and separate by left/right with X-distance
        foreach (var centroid in centroids)
        {
            if (centroid.Key != parent.Key && centroid.Value.y < parent.Value.y)
            {
                float xDistance = Mathf.Abs(centroid.Value.x - parent.Value.x);

                if (centroid.Value.x < parent.Value.x) // Left side
                {
                    leftCandidates.Add((centroid, xDistance));
                }
                else if (centroid.Value.x > parent.Value.x) // Right side
                {
                    rightCandidates.Add((centroid, xDistance));
                }
            }
        }

        // Sort by X-distance to get nearest in X coordinate
        leftCandidates.Sort((a, b) => a.xDistance.CompareTo(b.xDistance));
        rightCandidates.Sort((a, b) => a.xDistance.CompareTo(b.xDistance));

        // Take nearest X candidates (e.g., closest half or minimum 2)
        int leftCandidateCount = Mathf.Max(1, leftCandidates.Count / 2);
        int rightCandidateCount = Mathf.Max(1, rightCandidates.Count / 2);

        var nearestLeftX = leftCandidates.Take(leftCandidateCount).Select(x => x.centroid).ToList();
        var nearestRightX = rightCandidates.Take(rightCandidateCount).Select(x => x.centroid).ToList();

        // From nearest X candidates, find topmost (highest Y) on each side
        if (nearestLeftX.Count > 0)
        {
            var topmostLeft = nearestLeftX.OrderByDescending(c => c.Value.y).First();
            children.Add(topmostLeft);
        }

        if (nearestRightX.Count > 0)
        {
            var topmostRight = nearestRightX.OrderByDescending(c => c.Value.y).First();
            children.Add(topmostRight);
        }

        return children;
    }

    private List<Vector2Int> GenerateSeeds()
    {
        List<Vector2Int> seeds = new List<Vector2Int>();
        for (int i = 0; i < regionCount; i++)
        {
            seeds.Add(new Vector2Int(Random.Range(0, mapWidth), Random.Range(0, mapHeight)));
        }

        return seeds;
    }

    private void GenerateEuclideanVoronoi()
    {
        regionMap = new int[mapWidth, mapHeight];
        regionColors = new Color[regionCount];
        for (int i = 0; i < regionCount; i++)
            regionColors[i] = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.8f, 1f);

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                float minDist = float.MaxValue;
                int closestSeed = -1;

                for (int i = 0; i < seedPoints.Count; i++)
                {
                    Vector2Int seed = seedPoints[i];
                    float dist = Vector2.SqrMagnitude(new Vector2(x, y) - new Vector2(seed.x, seed.y));

                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestSeed = i;
                    }
                }

                regionMap[x, y] = closestSeed;
            }
        }
    }

    private void FindBoundaryCorners()
    {
        boundaryCorners = new HashSet<Vector2Int>();

        for (int x = 0; x < mapWidth - 1; x++)
        {
            for (int y = 0; y < mapHeight - 1; y++)
            {
                HashSet<int> regions = new HashSet<int>
                {
                    regionMap[x, y],
                    regionMap[x + 1, y],
                    regionMap[x, y + 1],
                    regionMap[x + 1, y + 1]
                };

                if (regions.Count >= 2)
                    boundaryCorners.Add(new Vector2Int(x + 1, y + 1));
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

    private void StepOnePath()
    {
        if (currentPathIndex >= paths.Count) return; // all done

        var path = paths[currentPathIndex];
        foreach (var tile in path)
            drawnTiles.Add(tile);

        currentPathIndex++; // move to next path
    }

    private Vector2Int RoundToTile(Vector2 pos)
    {
        return new Vector2Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y));
    }

    // --------------------------
    // A* Pathfinding
    // --------------------------
    private List<Vector2Int> AStarPath(Vector2Int start, Vector2Int goal)
    {
        HashSet<Vector2Int> closedSet = new();
        PriorityQueue<Vector2Int> openSet = new();
        openSet.Enqueue(start, 0);

        Dictionary<Vector2Int, Vector2Int> cameFrom = new();
        Dictionary<Vector2Int, int> gScore = new() { [start] = 0 };

        while (openSet.Count > 0)
        {
            var current = openSet.Dequeue();

            if (current == goal)
                return ReconstructPath(cameFrom, current);

            closedSet.Add(current);

            foreach (var neighbor in GetNeighbors(current, start, goal))
            {
                if (closedSet.Contains(neighbor))
                    continue;

                int tentativeG = gScore[current] + 1;

                if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    int fScore = tentativeG + Heuristic(neighbor, goal);
                    openSet.Enqueue(neighbor, fScore);
                }
            }
        }

        return null; // no path
    }

    private List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
    {
        List<Vector2Int> path = new() { current };
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }

        path.Reverse();
        return path;
    }

    private IEnumerable<Vector2Int> GetNeighbors(Vector2Int pos, Vector2Int start, Vector2Int goal)
    {
        int dx = goal.x - start.x;
        int dy = goal.y - start.y;

        // Dominant direction (printer sweep)
        bool horizontalFirst = Mathf.Abs(dx) >= Mathf.Abs(dy);

        if (horizontalFirst)
        {
            // Always try forward horizontal step first
            yield return pos + new Vector2Int(dx > 0 ? 1 : -1, 0);

            // Side steps (up/down), but no backtracking
            yield return pos + new Vector2Int(0, 1);
            yield return pos + new Vector2Int(0, -1);
        }
        else
        {
            // Always try forward vertical step first
            yield return pos + new Vector2Int(0, dy > 0 ? 1 : -1);

            // Side steps (left/right), but no backtracking
            yield return pos + new Vector2Int(1, 0);
            yield return pos + new Vector2Int(-1, 0);
        }
    }

    private int Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y); // Manhattan distance
    }

    // --------------------------
    // Simple Priority Queue
    // --------------------------
    private class PriorityQueue<T>
    {
        private readonly List<(T item, int priority)> elements = new();

        public int Count => elements.Count;

        public void Enqueue(T item, int priority)
        {
            elements.Add((item, priority));
        }

        public T Dequeue()
        {
            int bestIndex = 0;
            for (int i = 1; i < elements.Count; i++)
            {
                if (elements[i].priority < elements[bestIndex].priority)
                    bestIndex = i;
            }

            T bestItem = elements[bestIndex].item;
            elements.RemoveAt(bestIndex);
            return bestItem;
        }
    }

    private KeyValuePair<int, Vector2> GetTopmostCentroid()
    {
        if (centroids == null || centroids.Count == 0)
            return default;

        KeyValuePair<int, Vector2> topmost = default;
        float maxY = float.MinValue;

        foreach (var kv in centroids)
        {
            if (kv.Value.y > maxY)
            {
                maxY = kv.Value.y;
                topmost = kv;
            }
        }

        return topmost;
    }

    private Dictionary<int, List<int>> BuildAdjacency()
    {
        var adj = new Dictionary<int, List<int>>();

        foreach ((int a, int b) in edges)
        {
            if (!adj.ContainsKey(a)) adj[a] = new List<int>();
            if (!adj.ContainsKey(b)) adj[b] = new List<int>();

            adj[a].Add(b);
            adj[b].Add(a);
        }

        return adj;
    }

    private List<int> GetChildren(int rootId)
    {
        var adj = BuildAdjacency();
        var children = new List<int>();
        var visited = new HashSet<int> { rootId };
        var queue = new Queue<int>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            foreach (var neighbor in adj[current])
            {
                if (!visited.Contains(neighbor))
                {
                    children.Add(neighbor); // direct child relative to this tree traversal
                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }

        return children;
    }

    //
    // Build adjacency list from region edges
    private Dictionary<int, List<int>> BuildAdjacencyList(HashSet<(int, int)> edges)
    {
        var adjacencyList = new Dictionary<int, List<int>>();

        foreach (var (regionA, regionB) in edges)
        {
            // Add regionB as neighbor of regionA
            if (!adjacencyList.ContainsKey(regionA))
                adjacencyList[regionA] = new List<int>();
            adjacencyList[regionA].Add(regionB);

            // Add regionA as neighbor of regionB (undirected graph)
            if (!adjacencyList.ContainsKey(regionB))
                adjacencyList[regionB] = new List<int>();
            adjacencyList[regionB].Add(regionA);
        }

        return adjacencyList;
    }

// Find all nodes connected to the topmost centroid
    private HashSet<int> FindConnectedNodes(int topmostCentroidId, HashSet<(int, int)> regionEdges)
    {
        var adjacencyList = BuildAdjacencyList(regionEdges);
        var visited = new HashSet<int>();
        var queue = new Queue<int>();

        // Start BFS from topmost centroid
        queue.Enqueue(topmostCentroidId);
        visited.Add(topmostCentroidId);

        while (queue.Count > 0)
        {
            int currentNode = queue.Dequeue();

            // Check if this node has neighbors
            if (adjacencyList.ContainsKey(currentNode))
            {
                foreach (int neighbor in adjacencyList[currentNode])
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }
        }

        return visited;
    }

// Find immediate neighbors (directly connected) of a centroid
    private List<int> FindDirectNeighbors(int centroidId, HashSet<(int, int)> regionEdges)
    {
        var neighbors = new List<int>();

        foreach (var (regionA, regionB) in regionEdges)
        {
            if (regionA == centroidId)
                neighbors.Add(regionB);
            else if (regionB == centroidId)
                neighbors.Add(regionA);
        }

        return neighbors;
    }

// Find connected centroids with their positions
    private List<KeyValuePair<int, Vector2>> FindConnectedCentroids(int topmostCentroidId, HashSet<(int, int)> regionEdges)
    {
        var connectedNodeIds = FindConnectedNodes(topmostCentroidId, regionEdges);
        var connectedCentroids = new List<KeyValuePair<int, Vector2>>();

        foreach (int nodeId in connectedNodeIds)
        {
            if (centroids.ContainsKey(nodeId))
            {
                connectedCentroids.Add(new KeyValuePair<int, Vector2>(nodeId, centroids[nodeId]));
            }
        }

        return connectedCentroids;
    }

// Updated method to find children using region connectivity
    private List<KeyValuePair<int, Vector2>> GetConnectedChildren(KeyValuePair<int, Vector2> parent, HashSet<(int, int)> regionEdges)
    {
        var children = new List<KeyValuePair<int, Vector2>>();

        // Get direct neighbors of the parent
        var neighborIds = FindDirectNeighbors(parent.Key, regionEdges);

        // Filter to only neighbors below the parent and separate by left/right
        var leftCandidates = new List<KeyValuePair<int, Vector2>>();
        var rightCandidates = new List<KeyValuePair<int, Vector2>>();

        foreach (int neighborId in neighborIds)
        {
            if (centroids.ContainsKey(neighborId))
            {
                var neighborCentroid = new KeyValuePair<int, Vector2>(neighborId, centroids[neighborId]);

                // Only consider neighbors below the parent
                if (neighborCentroid.Value.y < parent.Value.y)
                {
                    if (neighborCentroid.Value.x < parent.Value.x) // Left side
                    {
                        leftCandidates.Add(neighborCentroid);
                    }
                    else if (neighborCentroid.Value.x > parent.Value.x) // Right side
                    {
                        rightCandidates.Add(neighborCentroid);
                    }
                }
            }
        }

        // Find nearest in X, then topmost in Y from each side
        if (leftCandidates.Count > 0)
        {
            var nearestLeftX = leftCandidates.OrderBy(c => Mathf.Abs(c.Value.x - parent.Value.x)).Take(leftCandidates.Count / 2 + 1);
            var topmostLeft = nearestLeftX.OrderByDescending(c => c.Value.y).First();
            children.Add(topmostLeft);
        }

        if (rightCandidates.Count > 0)
        {
            var nearestRightX = rightCandidates.OrderBy(c => Mathf.Abs(c.Value.x - parent.Value.x)).Take(rightCandidates.Count / 2 + 1);
            var topmostRight = nearestRightX.OrderByDescending(c => c.Value.y).First();
            children.Add(topmostRight);
        }

        return children;
    }
    
    // Usage example
    private void DrawConnectedCentroidTree(int[,] regionMap)
    {
        // Get region edges using your existing method
        var regionEdges = FindRegionNeighbors(regionMap);
    
        // Get topmost centroid
        var top = GetTopmostCentroid();
    
        // Draw topmost centroid in green
        using (Draw.WithColor(Color.green))
        {
            Vector3 pos = new Vector3(top.Value.x, top.Value.y, 0);
            Draw.Circle(pos, Vector3.forward, 0.5f);
        }
    
        // Get connected children using region edges
        var children = GetConnectedChildren(top, regionEdges);
    
        // Draw children
        Color[] childColors = { Color.blue, Color.red };
        for (int i = 0; i < children.Count; i++)
        {
            using (Draw.WithColor(childColors[i % childColors.Length]))
            {
                Vector3 childPos = new Vector3(children[i].Value.x, children[i].Value.y, 0);
                Draw.Circle(childPos, Vector3.forward, 0.4f);
            }
        
            // Draw connection line
            using (Draw.WithColor(Color.white))
            {
                Vector3 parentPos = new Vector3(top.Value.x, top.Value.y, 0);
                Vector3 childPos = new Vector3(children[i].Value.x, children[i].Value.y, 0);
                Draw.Line(parentPos, childPos);
            }
        }
    
        // Optional: Draw all region edges
        using (Draw.WithColor(Color.gray))
        {
            foreach (var (regionA, regionB) in regionEdges)
            {
                if (centroids.ContainsKey(regionA) && centroids.ContainsKey(regionB))
                {
                    Vector3 posA = new Vector3(centroids[regionA].x, centroids[regionA].y, 0);
                    Vector3 posB = new Vector3(centroids[regionB].x, centroids[regionB].y, 0);
                    Draw.Line(posA, posB);
                }
            }
        }
    }
}