using UnityEngine;
using System.Collections.Generic;

public class WFCSolver
{
    private int width, height;
    private WFCTile[,] output;
    private List<WFCTile>[,] possibilities;

    private WFCTile[] tileSet;

    public WFCSolver(int width, int height, WFCTile[] tiles)
    {
        this.width = width;
        this.height = height;
        this.tileSet = tiles;

        output = new WFCTile[width, height];
        possibilities = new List<WFCTile>[width, height];

        // Initialize all cells with full possibilities
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                possibilities[x, y] = new List<WFCTile>(tiles);
            }
        }
    }

    public WFCTile[,] Run()
    {
        while (!IsComplete())
        {
            Vector2Int pos = FindLowestEntropyCell();
            Collapse(pos);
            Propagate();
        }
        return output;
    }

    private bool IsComplete()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (output[x, y] == null) return false;
        return true;
    }

    private Vector2Int FindLowestEntropyCell()
    {
        int minOptions = int.MaxValue;
        Vector2Int pos = new Vector2Int(-1, -1);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (output[x, y] != null) continue;

                int options = possibilities[x, y].Count;
                if (options < minOptions)
                {
                    minOptions = options;
                    pos = new Vector2Int(x, y);
                }
            }
        }
        return pos;
    }

    private void Collapse(Vector2Int pos)
    {
        if (pos.x < 0) return;

        var options = possibilities[pos.x, pos.y];
        if (options.Count == 0) return;

        // Pick random tile
        WFCTile chosen = options[Random.Range(0, options.Count)];
        output[pos.x, pos.y] = chosen;

        // Fix to chosen tile
        possibilities[pos.x, pos.y].Clear();
        possibilities[pos.x, pos.y].Add(chosen);
    }

    private void Propagate()
    {
        bool changed;
        do
        {
            changed = false;
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (output[x, y] == null) continue;

                    WFCTile center = output[x, y];
                    changed |= EnforceNeighbor(x + 1, y, center.right);
                    changed |= EnforceNeighbor(x - 1, y, center.left);
                    changed |= EnforceNeighbor(x, y + 1, center.up);
                    changed |= EnforceNeighbor(x, y - 1, center.down);
                }
            }
        } while (changed);
    }

    private bool EnforceNeighbor(int x, int y, List<WFCTile> allowed)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return false;
        if (output[x, y] != null) return false;

        bool removed = false;
        for (int i = possibilities[x, y].Count - 1; i >= 0; i--)
        {
            if (!allowed.Contains(possibilities[x, y][i]))
            {
                possibilities[x, y].RemoveAt(i);
                removed = true;
            }
        }
        return removed;
    }
}
