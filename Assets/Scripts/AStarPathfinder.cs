using System.Collections.Generic;
using UnityEngine;

public static class AStarPathfinder
{
    private class Node
    {
        public Vector2Int pos;
        public float gCost; // cost from start
        public float hCost; // heuristic
        public float fCost => gCost + hCost;
        public Node parent;

        public Node(Vector2Int p) { pos = p; }
    }

    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, int[,] map)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        var openSet = new List<Node>();
        var closedSet = new HashSet<Vector2Int>();
        var allNodes = new Dictionary<Vector2Int, Node>();

        Node startNode = new Node(start) { gCost = 0, hCost = Heuristic(start, goal) };
        openSet.Add(startNode);
        allNodes[start] = startNode;

        while (openSet.Count > 0)
        {
            // Pick lowest fCost
            openSet.Sort((a, b) => a.fCost.CompareTo(b.fCost));
            Node current = openSet[0];
            openSet.RemoveAt(0);

            if (current.pos == goal)
                return ReconstructPath(current);

            closedSet.Add(current.pos);

            foreach (var neighborPos in GetNeighbors(current.pos, width, height))
            {
                if (closedSet.Contains(neighborPos)) continue;

                // Cost: avoid obstacles (water, dungeon, etc.)
                // For now every tile has cost = 1
                float tentativeG = current.gCost + 1;

                if (!allNodes.TryGetValue(neighborPos, out Node neighbor))
                {
                    neighbor = new Node(neighborPos);
                    allNodes[neighborPos] = neighbor;
                }

                if (tentativeG < neighbor.gCost || !openSet.Contains(neighbor))
                {
                    neighbor.gCost = tentativeG;
                    neighbor.hCost = Heuristic(neighborPos, goal);
                    neighbor.parent = current;

                    if (!openSet.Contains(neighbor))
                        openSet.Add(neighbor);
                }
            }
        }

        return new List<Vector2Int>(); // no path
    }

    private static float Heuristic(Vector2Int a, Vector2Int b)
    {
        // Manhattan distance for 4-way grid
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private static List<Vector2Int> GetNeighbors(Vector2Int pos, int width, int height)
    {
        var neighbors = new List<Vector2Int>();

        Vector2Int[] dirs = {
            new Vector2Int(1,0),
            new Vector2Int(-1,0),
            new Vector2Int(0,1),
            new Vector2Int(0,-1)
        };

        foreach (var d in dirs)
        {
            Vector2Int np = pos + d;
            if (np.x >= 0 && np.y >= 0 && np.x < width && np.y < height)
                neighbors.Add(np);
        }

        return neighbors;
    }

    private static List<Vector2Int> ReconstructPath(Node node)
    {
        var path = new List<Vector2Int>();
        while (node != null)
        {
            path.Add(node.pos);
            node = node.parent;
        }
        path.Reverse();
        return path;
    }
}
