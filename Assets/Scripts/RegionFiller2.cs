using UnityEngine;
using System.Collections.Generic;
using Drawing;

public class RegionFiller2 : MonoBehaviour
{
    [Header("Color Settings")]
    public float minSaturation = 0.5f;
    public float maxSaturation = 0.9f;
    public float minBrightness = 0.6f;
    public float maxBrightness = 0.9f;
    public float cellSize = 1f;
    
    private Dictionary<int, Color> regionColors = new Dictionary<int, Color>();
    private int[,] currentMap;
    private int mapWidth;
    private int mapHeight;
    
    public void SetMap(int[,] map)
    {
        currentMap = map;
        mapWidth = map.GetLength(0);
        mapHeight = map.GetLength(1);
        
        // Find unique regions and generate colors
        HashSet<int> uniqueRegions = new HashSet<int>();
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                if (map[x, y] >= 0)
                {
                    uniqueRegions.Add(map[x, y]);
                }
            }
        }
        
        // Generate random colors for each region
        regionColors.Clear();
        foreach (int regionId in uniqueRegions)
        {
            regionColors[regionId] = GenerateRandomColor();
        }
    }
    
    public void DrawRegions()
    {
        if (currentMap == null) return;
        
        // Draw filled squares for each cell
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                int value = currentMap[x, y];
                
                if (value >= 0 && regionColors.ContainsKey(value))
                {
                    // Draw filled region cell
                    using (Draw.WithColor(regionColors[value]))
                    {
                        Vector3 center = new Vector3(x, y, 0);
                        DrawFilledSquare(center, cellSize * 0.5f);
                    }
                }
            }
        }
    }
    
    private void DrawFilledSquare(Vector3 center, float halfSize)
    {
        // Draw a filled square using triangles
        Vector3 topLeft = center + new Vector3(-halfSize, halfSize, 0);
        Vector3 topRight = center + new Vector3(halfSize, halfSize, 0);
        Vector3 bottomLeft = center + new Vector3(-halfSize, -halfSize, 0);
        Vector3 bottomRight = center + new Vector3(halfSize, -halfSize, 0);
        
        // Draw two triangles to fill the square
        Draw.SolidTriangle(topLeft, topRight, bottomLeft);
        Draw.SolidTriangle(bottomLeft, topRight, bottomRight);
    }
    
    private Color GenerateRandomColor()
    {
        // Generate colors using HSV for better visual variety
        float hue = Random.Range(0f, 1f);
        float saturation = Random.Range(minSaturation, maxSaturation);
        float brightness = Random.Range(minBrightness, maxBrightness);
        
        return Color.HSVToRGB(hue, saturation, brightness);
    }
    
    public Color GetRegionColor(int regionId)
    {
        if (regionColors.ContainsKey(regionId))
        {
            return regionColors[regionId];
        }
        return Color.white;
    }
}