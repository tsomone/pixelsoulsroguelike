using UnityEngine;
using Drawing;
using UnityEngine.InputSystem;

public class SimpleVoronoiColored : MonoBehaviour
{
    [Header("Map Settings")]
    public int width = 50;
    public int height = 50;
    public int seedCount = 10;
    public float cellSize = 1f;

    private Vector2[] seeds;
    private Color[] colors;
    private int[,] regions;

    void Start()
    {
        Generate();
    }

    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
            Generate();

        DrawVoronoi();
    }

    [ContextMenu("Generate")]
    void Generate()
    {
        // Random seed points
        seeds = new Vector2[seedCount];
        colors = new Color[seedCount];
        for (int i = 0; i < seedCount; i++)
        {
            seeds[i] = new Vector2(Random.Range(0, width), Random.Range(0, height));
            colors[i] = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
        }

        // Assign each cell to nearest seed
        regions = new int[width, height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                regions[x, y] = GetNearestSeedIndex(x, y);
            }
        }
    }

    void DrawVoronoi()
    {
        if (regions == null) return;

        // --- 1️⃣ Paint regions ---
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int region = regions[x, y];
                Rect rect = new Rect(x * cellSize, y * cellSize, cellSize, cellSize);

                using (Draw.WithColor(colors[region]))
                    Draw.SolidRectangle(rect);
            }
        }

        // --- 2️⃣ Draw borders ---
        using (Draw.WithColor(Color.black))
        using (Draw.WithLineWidth(2f))
        {
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    int current = regions[x, y];
                    int right = regions[x + 1, y];
                    int up = regions[x, y + 1];

                    if (current != right)
                    {
                        Draw.Line(
                            new Vector3((x + 1) * cellSize, y * cellSize, 0),
                            new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                        );
                    }

                    if (current != up)
                    {
                        Draw.Line(
                            new Vector3(x * cellSize, (y + 1) * cellSize, 0),
                            new Vector3((x + 1) * cellSize, (y + 1) * cellSize, 0)
                        );
                    }
                }
            }
        }

        // --- 3️⃣ Draw seed points ---
        using (Draw.WithColor(Color.white))
        {
            foreach (var s in seeds)
            {
                Vector3 pos = new Vector3(s.x * cellSize, s.y * cellSize, 0);
                Draw.Circle(pos, Vector3.forward, cellSize * 0.5f);
            }
        }
    }

    int GetNearestSeedIndex(int x, int y)
    {
        int nearest = 0;
        float best = float.MaxValue;
        Vector2 p = new Vector2(x, y);

        for (int i = 0; i < seeds.Length; i++)
        {
            float d = (seeds[i] - p).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = i;
            }
        }

        return nearest;
    }
}
