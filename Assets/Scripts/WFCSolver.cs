using UnityEngine;
using System.Collections.Generic;

public class WFCSolver
{
    private int width, height;
    private WFCTile[,] output;
    private HashSet<WFCTile>[,] possibilities; // ✅ Changed to HashSet for O(1) operations
    private WFCTile[] tileSet;
    private int[,] roadMap;
    
    // ✅ Reusable lists to avoid allocations
    private List<Vector2Int> entropyCandidates = new List<Vector2Int>(100);
    private Stack<Vector2Int> propagationStack = new Stack<Vector2Int>(1000);

    public WFCSolver(int width, int height, WFCTile[] tiles)
    {
        this.width = width;
        this.height = height;
        this.tileSet = tiles;

        output = new WFCTile[width, height];
        possibilities = new HashSet<WFCTile>[width, height];

        // Initialize all cells with full possibilities
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                possibilities[x, y] = new HashSet<WFCTile>(tiles);
            }
        }
    }

    public void SetRoadMap(int[,] map)
    {
        roadMap = map;
        
        // Mark road cells as already collapsed
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (roadMap[x, y] == -1)
                {
                    output[x, y] = null;
                    possibilities[x, y].Clear();
                }
            }
        }
    }

    public WFCTile[,] Run()
    {
        int iterations = 0;
        int maxIterations = width * height * 2; // Safety limit
        
        while (!IsComplete() && iterations < maxIterations)
        {
            Vector2Int pos = FindLowestEntropyCell();
            if (pos.x == -1) break;
            
            Collapse(pos);
            PropagateFast(pos); // ✅ Only propagate from collapsed cell
            iterations++;
        }
        
        if (iterations >= maxIterations)
        {
            Debug.LogWarning("WFC hit iteration limit");
        }
        
        return output;
    }

    private bool IsComplete()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (roadMap != null && roadMap[x, y] == -1) continue;
                if (output[x, y] == null) return false;
            }
        }
        return true;
    }

    private Vector2Int FindLowestEntropyCell()
    {
        int minOptions = int.MaxValue;
        entropyCandidates.Clear();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (roadMap != null && roadMap[x, y] == -1) continue;
                if (output[x, y] != null) continue;

                int options = possibilities[x, y].Count;
                if (options > 0)
                {
                    if (options < minOptions)
                    {
                        minOptions = options;
                        entropyCandidates.Clear();
                        entropyCandidates.Add(new Vector2Int(x, y));
                    }
                    else if (options == minOptions)
                    {
                        entropyCandidates.Add(new Vector2Int(x, y));
                    }
                }
            }
        }

        return entropyCandidates.Count > 0 
            ? entropyCandidates[Random.Range(0, entropyCandidates.Count)] 
            : new Vector2Int(-1, -1);
    }

    private void Collapse(Vector2Int pos)
    {
        if (pos.x < 0) return;

        var options = possibilities[pos.x, pos.y];
        if (options.Count == 0)
        {
            Debug.LogWarning($"No valid options at ({pos.x}, {pos.y})");
            return;
        }

        // ✅ Simple fast random selection
        int index = Random.Range(0, options.Count);
        int i = 0;
        WFCTile chosen = null;
        foreach (var tile in options)
        {
            if (i == index)
            {
                chosen = tile;
                break;
            }
            i++;
        }

        output[pos.x, pos.y] = chosen;
        possibilities[pos.x, pos.y].Clear();
    }

    // ✅ Stack-based propagation starting from one cell - much faster!
    private void PropagateFast(Vector2Int start)
    {
        propagationStack.Clear();
        propagationStack.Push(start);

        while (propagationStack.Count > 0)
        {
            Vector2Int pos = propagationStack.Pop();
            
            if (output[pos.x, pos.y] == null) continue;
            
            WFCTile tile = output[pos.x, pos.y];

            // Check all 4 neighbors
            if (ConstrainNeighbor(pos.x + 1, pos.y, tile.right))
                propagationStack.Push(new Vector2Int(pos.x + 1, pos.y));
                
            if (ConstrainNeighbor(pos.x - 1, pos.y, tile.left))
                propagationStack.Push(new Vector2Int(pos.x - 1, pos.y));
                
            if (ConstrainNeighbor(pos.x, pos.y + 1, tile.up))
                propagationStack.Push(new Vector2Int(pos.x, pos.y + 1));
                
            if (ConstrainNeighbor(pos.x, pos.y - 1, tile.down))
                propagationStack.Push(new Vector2Int(pos.x, pos.y - 1));
        }
    }

    // ✅ Returns true if we should continue propagating from this cell
    private bool ConstrainNeighbor(int x, int y, List<WFCTile> allowed)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return false;
        if (roadMap != null && roadMap[x, y] == -1) return false;
        if (output[x, y] != null) return false;

        var options = possibilities[x, y];
        int countBefore = options.Count;
        
        // ✅ HashSet.IntersectWith is very fast
        options.IntersectWith(allowed);
        
        // If we removed options, propagate further from this cell
        bool changed = options.Count < countBefore;
        
        // Auto-collapse if only one option left
        if (changed && options.Count == 1)
        {
            foreach (var tile in options)
            {
                output[x, y] = tile;
                break;
            }
        }
        
        return changed;
    }
}