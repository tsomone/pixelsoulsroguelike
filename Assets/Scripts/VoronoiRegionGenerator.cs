using UnityEngine;
using System.Collections.Generic;

public class VoronoiRegionGenerator : MonoBehaviour
{
    [Header("Map Settings")]
    public int mapWidth = 50;
    public int mapHeight = 50;
    public int regionSeedCount = 8;

    [Header("References")]
    public TilemapVisualizer tilemapVisualizer;

    private List<Vector2Int> seedPoints;  // Voronoi seeds
    private int[,] regionMap;             // region IDs per tile
    private int[,] finalMap;              // final map (regions + roads)
    
    [Header("Region Filler")]
    public RegionFiller regionFiller;

    void Start()
    {
        GenerateVoronoiMap();
    }

    public void GenerateVoronoiMap()
    {
        // Step 1: Generate seed points
        seedPoints = GenerateSeedPoints(regionSeedCount, mapWidth, mapHeight);

        // Step 2: Assign region IDs to each tile
        regionMap = GenerateVoronoi(regionSeedCount, seedPoints);

        // Step 3: Mark borders as roads
        finalMap = MarkVoronoiBordersAsRoads(regionMap);

        // Step 4: Draw result
        tilemapVisualizer.DrawTiles(finalMap);
        
        // If RegionFiller exists, tell it to fill
        // RegionFiller filler = GetComponent<RegionFiller>();
        Debug.Log(regionFiller);
        if (regionFiller != null)
        {
            regionFiller.FillRegions();
        }
    }

    private List<Vector2Int> GenerateSeedPoints(int count, int width, int height)
    {
        List<Vector2Int> seeds = new List<Vector2Int>();
        for (int i = 0; i < count; i++)
        {
            int x = Random.Range(0, width);
            int y = Random.Range(0, height);
            seeds.Add(new Vector2Int(x, y));
        }
        return seeds;
    }

    private int[,] GenerateVoronoi(int seedCount, List<Vector2Int> seeds)
    {
        int[,] map = new int[mapWidth, mapHeight];

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                float minDist = float.MaxValue;
                int closestSeed = 0;

                // Find nearest seed
                for (int i = 0; i < seeds.Count; i++)
                {
                    float dist = Vector2Int.Distance(new Vector2Int(x, y), seeds[i]);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestSeed = i;
                    }
                }

                map[x, y] = closestSeed; // Assign region ID
            }
        }
        return map;
    }
    
    private int[,] MarkVoronoiBordersAsRoads(int[,] map)
    {
        int[,] final = new int[mapWidth, mapHeight];

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                int regionID = map[x, y];
                bool isBorder = false;

                // Check neighbors
                if (x > 0 && map[x - 1, y] != regionID && regionID > map[x - 1, y]) isBorder = true;
                if (x < mapWidth - 1 && map[x + 1, y] != regionID && regionID > map[x + 1, y]) isBorder = true;
                if (y > 0 && map[x, y - 1] != regionID && regionID > map[x, y - 1]) isBorder = true;
                if (y < mapHeight - 1 && map[x, y + 1] != regionID && regionID > map[x, y + 1]) isBorder = true;

                final[x, y] = isBorder ? -1 : regionID;
            }
        }

        return final;
    }
    
    public int[,] GetFinalMap()
    {
        return finalMap;
    }


    // private int[,] MarkVoronoiBordersAsRoads(int[,] map)
    // {
    //     int[,] final = new int[mapWidth, mapHeight];
    //
    //     for (int x = 0; x < mapWidth; x++)
    //     {
    //         for (int y = 0; y < mapHeight; y++)
    //         {
    //             int regionID = map[x, y];
    //
    //             // Check 4 neighbors
    //             bool isBorder = false;
    //             if (x > 0 && map[x - 1, y] != regionID) isBorder = true;
    //             if (x < mapWidth - 1 && map[x + 1, y] != regionID) isBorder = true;
    //             if (y > 0 && map[x, y - 1] != regionID) isBorder = true;
    //             if (y < mapHeight - 1 && map[x, y + 1] != regionID) isBorder = true;
    //
    //             // Mark road (ID = -1), otherwise keep region
    //             final[x, y] = isBorder ? -1 : regionID;
    //         }
    //     }
    //     return final;
    // }
}
