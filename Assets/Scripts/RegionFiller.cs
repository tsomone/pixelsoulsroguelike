using UnityEngine;

public class RegionFiller : MonoBehaviour
{
    public VoronoiRegionGenerator regionGenerator;
    public TilemapVisualizer tilemapVisualizer;
    public WFCTile[] tileSet; // assign in Inspector

    // public void Start()
    // {
    //     FillRegions(); this method is called in VoronoiRegionGenerator.cs at the end of the GenerateVoronoiMap method.
    // }
    
    public void FillRegions()
    {
        Debug.Log("FillRegions() called");
        int[,] baseMap = regionGenerator.GetFinalMap();
        int width = baseMap.GetLength(0);
        int height = baseMap.GetLength(1);

        WFCSolver solver = new WFCSolver(width, height, tileSet);
        WFCTile[,] solved = solver.Run();
        Debug.Log("solved " + solved.Length);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                if (baseMap[x, y] == -1)
                    tilemapVisualizer.SetTile(x, y, tilemapVisualizer.roadTile); // draw road
                else
                    tilemapVisualizer.SetTile(x, y, solved[x, y].tileAsset); // WFC tile
            }
        }
    }

    
    // public void FillRegions()
    // {
    //     int[,] baseMap = regionGenerator.GetFinalMap();
    //     if (baseMap == null) return;
    //
    //     int width = baseMap.GetLength(0);
    //     int height = baseMap.GetLength(1);
    //
    //     WFCSolver solver = new WFCSolver(width, height, tileSet);
    //     WFCTile[,] solved = solver.Run();
    //
    //     for (int x = 0; x < width; x++)
    //     {
    //         for (int y = 0; y < height; y++)
    //         {
    //             if (baseMap[x, y] == -1) continue; // leave roads as is
    //             tilemapVisualizer.SetTile(x, y, solved[x, y].tileAsset); // overwrite only non-road tiles
    //         }
    //     }
    // }

    // public void FillRegions()
    // {
    //     int[,] baseMap = regionGenerator.GetFinalMap();
    //     int width = baseMap.GetLength(0);
    //     int height = baseMap.GetLength(1);
    //
    //     // Run WFC only on region area
    //     WFCSolver solver = new WFCSolver(width, height, tileSet);
    //     WFCTile[,] solved = solver.Run();
    //
    //     // Paint results
    //     for (int x = 0; x < width; x++)
    //     {
    //         for (int y = 0; y < height; y++)
    //         {
    //             if (baseMap[x, y] == -1)
    //             {
    //                 tilemapVisualizer.SetTile(x, y, tilemapVisualizer.roadTile);
    //             }
    //             else
    //             {
    //                 tilemapVisualizer.SetTile(x, y, solved[x, y].tileAsset);
    //             }
    //         }
    //     }
    // }
}