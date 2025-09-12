using System.Collections.Generic;
using UnityEngine;

public class RegionFiller : MonoBehaviour
{
    public VoronoiRegionGenerator regionGenerator;
    public TilemapVisualizer tilemapVisualizer;
    public WFCTile[] tileSet; // assign in Inspector

    public void FillRegions()
    {
        Debug.Log("FillRegions() called");

        int[,] baseMap = regionGenerator.GetFinalMap();
        if (baseMap == null)
        {
            Debug.LogError("RegionFiller: baseMap is null!");
            return;
        }

        // ✅ Get seeds from Voronoi generator
        List<Vector2Int> seeds = regionGenerator.GetSeeds();

        // ✅ Generate roads between seeds
        GenerateRoads(baseMap, seeds);

        int width = baseMap.GetLength(0);
        int height = baseMap.GetLength(1);

        // Run WFC on regions
        WFCSolver solver = new WFCSolver(width, height, tileSet);
        WFCTile[,] solved = solver.Run();
        Debug.Log("WFC solved grid size: " + solved.Length);

        // Paint result
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (baseMap[x, y] == -1)
                {
                    tilemapVisualizer.SetTile(x, y, tilemapVisualizer.roadTile); // road
                }
                else
                {
                    tilemapVisualizer.SetTile(x, y, solved[x, y].tileAsset); // WFC region tile
                }
            }
        }
    }

    private void GenerateRoads(int[,] regionMap, List<Vector2Int> seeds)
    {
        foreach (var seed in seeds)
        {
            var neighbors = GetNeighborSeeds(seed, regionMap, seeds);

            foreach (var n in neighbors)
            {
                List<Vector2Int> path = AStarPathfinder.FindPath(seed, n, regionMap);

                foreach (var p in path)
                {
                    regionMap[p.x, p.y] = -1; // mark as road
                }
            }
        }
    }

    private List<Vector2Int> GetNeighborSeeds(Vector2Int seed, int[,] regionMap, List<Vector2Int> seeds)
    {
        var neighbors = new HashSet<Vector2Int>();
        int width = regionMap.GetLength(0);
        int height = regionMap.GetLength(1);

        int regionId = regionMap[seed.x, seed.y];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (regionMap[x, y] != regionId) continue;

                // Check 4 directions
                Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
                foreach (var d in dirs)
                {
                    int nx = x + d.x;
                    int ny = y + d.y;
                    if (nx >= 0 && ny >= 0 && nx < width && ny < height)
                    {
                        int otherId = regionMap[nx, ny];
                        if (otherId != regionId && otherId >= 0 && otherId < seeds.Count)
                        {
                            Vector2Int neighborSeed = seeds[otherId]; // ✅ safe now
                            neighbors.Add(neighborSeed);
                        }
                    }
                }
            }
        }

        return new List<Vector2Int>(neighbors);
    }
}
