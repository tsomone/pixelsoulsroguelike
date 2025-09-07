using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapVisualizer : MonoBehaviour
{
    public Tilemap tilemap;
    public TileBase roadTile;
    public TileBase[] regionTiles; // Assign different colors/textures in inspector

    public void DrawTiles(int[,] map)
    {
        Debug.Log("Drawing tiles");
        tilemap.ClearAllTiles();
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int id = map[x, y];
                Vector3Int pos = new Vector3Int(x, y, 0);

                if (id == -1)
                {
                    tilemap.SetTile(pos, roadTile);
                }
                else
                {
                    tilemap.SetTile(pos, regionTiles[id % regionTiles.Length]);
                }
            }
        }
    }

    // 👇 NEW: allows other scripts (like RegionFiller) to place tiles directly
    public void SetTile(int x, int y, TileBase tile)
    {
        Vector3Int pos = new Vector3Int(x, y, 0);
        tilemap.SetTile(pos, tile);
    }
}