using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class RegionFiller : MonoBehaviour
{
    public VoronoiDiagramGenerator6 regionGenerator;
    public TilemapVisualizer tilemapVisualizer;
    public WFCTile[] tileSet;

    public void FillRegions()
    {
        var totalTimer = System.Diagnostics.Stopwatch.StartNew();
        
        int[,] baseMap = regionGenerator.GetFinalMap();
        if (baseMap == null)
        {
            Debug.LogError("RegionFiller: baseMap is null!");
            return;
        }

        int width = baseMap.GetLength(0);
        int height = baseMap.GetLength(1);

        // Time WFC solving
        var wfcTimer = System.Diagnostics.Stopwatch.StartNew();
        WFCSolver solver = new WFCSolver(width, height, tileSet);
        solver.SetRoadMap(baseMap);
        WFCTile[,] solved = solver.Run();
        wfcTimer.Stop();
        Debug.Log($"⏱️ WFC Solve: {wfcTimer.ElapsedMilliseconds}ms");

        // Time tile batching
        var batchTimer = System.Diagnostics.Stopwatch.StartNew();
        List<Vector3Int> positions = new List<Vector3Int>(width * height);
        List<TileBase> tiles = new List<TileBase>(width * height);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileBase tile = null;
                
                if (baseMap[x, y] == -1)
                {
                    tile = tilemapVisualizer.roadTile;
                }
                else if (solved[x, y] != null)
                {
                    tile = solved[x, y].tileAsset;
                }

                if (tile != null)
                {
                    positions.Add(new Vector3Int(x, y, 0));
                    tiles.Add(tile);
                }
            }
        }
        batchTimer.Stop();
        Debug.Log($"⏱️ Batch Prep: {batchTimer.ElapsedMilliseconds}ms");

        // Time tilemap update
        var drawTimer = System.Diagnostics.Stopwatch.StartNew();
        tilemapVisualizer.tilemap.ClearAllTiles();
        tilemapVisualizer.tilemap.SetTiles(positions.ToArray(), tiles.ToArray());
        drawTimer.Stop();
        Debug.Log($"⏱️ Tilemap Draw: {drawTimer.ElapsedMilliseconds}ms");
        
        totalTimer.Stop();
        Debug.Log($"⏱️ TOTAL: {totalTimer.ElapsedMilliseconds}ms");
    }
}