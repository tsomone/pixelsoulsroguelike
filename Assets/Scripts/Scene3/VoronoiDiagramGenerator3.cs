using UnityEngine;
using Drawing;
using UnityEngine.InputSystem;

public class VoronoiDiagramGenerator3 : MonoBehaviour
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

    private Vector2[] seedPoints;
    private Color[] regionColors;
    private int[,] regionMap;
    private int gridCols;
    private int gridRows;
    private float cellWidth;
    private float cellHeight;
    private Vector2[] centroids;

    void Start()
    {
        GenerateRegions();
    }

    [ContextMenu("Generate Regions")]
    public void GenerateRegions()
    {
        seedPoints = new Vector2[regionCount];
        regionColors = new Color[regionCount];
        regionMap = new int[mapWidth, mapHeight];

        // Calculate grid dimensions based on region count
        gridCols = Mathf.CeilToInt(Mathf.Sqrt(regionCount));
        gridRows = Mathf.CeilToInt((float)regionCount / gridCols);

        // Calculate cell dimensions for the grid
        cellWidth = (float)mapWidth / gridCols;
        cellHeight = (float)mapHeight / gridRows;

        int seedIndex = 0;
        for (int row = 0; row < gridRows && seedIndex < regionCount; row++)
        {
            for (int col = 0; col < gridCols && seedIndex < regionCount; col++)
            {
                // Define boundaries for this grid cell
                float minX = col * cellWidth;
                float maxX = (col + 1) * cellWidth;
                float minY = row * cellHeight;
                float maxY = (row + 1) * cellHeight;

                // Calculate center of the cell
                float centerX = (minX + maxX) / 2f;
                float centerY = (minY + maxY) / 2f;

                // Calculate maximum offset based on randomness factor
                float maxOffsetX = (cellWidth / 2f) * randomnessFactor;
                float maxOffsetY = (cellHeight / 2f) * randomnessFactor;

                // Generate random seed around the center with controlled randomness
                float x = centerX + Random.Range(-maxOffsetX, maxOffsetX);
                float y = centerY + Random.Range(-maxOffsetY, maxOffsetY);

                // Clamp to ensure we stay within grid cell boundaries
                x = Mathf.Clamp(x, minX, maxX);
                y = Mathf.Clamp(y, minY, maxY);

                seedPoints[seedIndex] = new Vector2(x, y);
                regionColors[seedIndex] = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.7f, 1f);
                
                seedIndex++;
            }
        }

        // Precompute region ownership
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                regionMap[x, y] = GetNearestSeedIndex(x, y);
            }
        }

        // Calculate centroids
        CalculateCentroids();
    }

    void CalculateCentroids()
    {
        centroids = new Vector2[regionCount];
        int[] cellCounts = new int[regionCount];

        // Sum up all cell positions for each region
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                centroids[region] += new Vector2(x, y);
                cellCounts[region]++;
            }
        }

        // Divide by cell count to get average position (centroid)
        for (int i = 0; i < regionCount; i++)
        {
            if (cellCounts[i] > 0)
            {
                centroids[i] /= cellCounts[i];
            }
        }
    }

    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            GenerateRegions();
        }

        DrawVoronoi();
    }

    void DrawVoronoi()
    {
        if (seedPoints == null || seedPoints.Length == 0)
            GenerateRegions();

        // --- 1️⃣ Draw colored Voronoi cells ---
        for (int y = 0; y < mapHeight; y++)
        {
            for (int x = 0; x < mapWidth; x++)
            {
                int region = regionMap[x, y];
                Rect rect = new Rect(x * cellSize, y * cellSize, cellSize, cellSize);

                using (Draw.WithColor(regionColors[region]))
                    Draw.SolidRectangle(rect);
            }
        }

        // --- 2️⃣ Draw Voronoi region borders (straight edges) ---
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

                    Vector3 origin = new Vector3(x * cellSize, y * cellSize, 0);

                    // Draw clean line between distinct regions
                    if (current != right)
                    {
                        // Vertical border between cells
                        Draw.Line(
                            new Vector3((x + 1) * cellSize, y * cellSize, 0),
                            new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                        );
                    }

                    if (current != up)
                    {
                        // Horizontal border between cells
                        Draw.Line(
                            new Vector3(x * cellSize, (y + 1) * cellSize, 0),
                            new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                        );
                    }
                }
            }
        }

        // --- 3️⃣ Draw distribution grid lines ---
        if (showGridLines)
        {
            using (Draw.WithColor(new Color(1f, 1f, 0f, 0.5f))) // Semi-transparent yellow
            using (Draw.WithLineWidth(1f))
            {
                // Draw vertical grid lines
                for (int col = 0; col <= gridCols; col++)
                {
                    float x = col * cellWidth * cellSize;
                    Draw.Line(
                        new Vector3(x, 0, 0),
                        new Vector3(x, mapHeight * cellSize, 0)
                    );
                }

                // Draw horizontal grid lines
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

        // --- 4️⃣ Draw seed points ---
        using (Draw.WithColor(Color.white))
        {
            foreach (var seed in seedPoints)
            {
                Vector3 pos = new Vector3(seed.x * cellSize + cellSize / 2f, seed.y * cellSize + cellSize / 2f, 0);
                Draw.Circle(pos, Vector3.forward, cellSize * 0.5f);
            }
        }

        // --- 5️⃣ Draw centroids ---
        if (showCentroids && centroids != null)
        {
            using (Draw.WithColor(new Color(1f, 0f, 1f, 1f))) // Magenta
            using (Draw.WithLineWidth(3f))
            {
                foreach (var centroid in centroids)
                {
                    Vector3 pos = new Vector3(centroid.x * cellSize + cellSize / 2f, centroid.y * cellSize + cellSize / 2f, 0);
                    
                    // Draw a distinctive cross/plus shape for centroids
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