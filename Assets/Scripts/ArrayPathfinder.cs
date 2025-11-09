using System;
using System.Collections.Generic;
using System.Linq;

public class Node : IComparable<Node>
{
    public int X { get; set; }
    public int Y { get; set; }
    public int G { get; set; } // Cost from start
    public int H { get; set; } // Heuristic cost to goal
    public int F => G + H; // Total cost
    public Node Parent { get; set; }

    public Node(int x, int y, int g = 0, int h = 0, Node parent = null)
    {
        X = x;
        Y = y;
        G = g;
        H = h;
        Parent = parent;
    }

    public int CompareTo(Node other)
    {
        return F.CompareTo(other.F);
    }

    public override bool Equals(object obj)
    {
        if (obj is Node node)
            return X == node.X && Y == node.Y;
        return false;
    }

    public override int GetHashCode()
    {
        return (X, Y).GetHashCode();
    }
}

public static class ArrayPathfinder
{
    // Manhattan distance heuristic
    private static int Heuristic(Node a, Node b)
    {
        return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    // Check if tile is valid and walkable
    private static bool IsValidTile(int[,] map, int x, int y)
    {
        int rows = map.GetLength(0);
        int cols = map.GetLength(1);

        return x >= 0 && x < rows &&
               y >= 0 && y < cols;
    }

    // Get valid neighboring tiles
    private static List<Node> GetNeighbors(int[,] map, Node node)
    {
        var neighbors = new List<Node>();
        
        // 4-directional movement (up, down, left, right)
        var directions = new int[,] { {-1, 0}, {1, 0}, {0, -1}, {0, 1} };
        
        // Uncomment below for 8-directional movement (including diagonals)
        // var directions = new int[,] { {-1, 0}, {1, 0}, {0, -1}, {0, 1}, {-1, -1}, {-1, 1}, {1, -1}, {1, 1} };
        
        for (int i = 0; i < directions.GetLength(0); i++)
        {
            int newX = node.X + directions[i, 0];
            int newY = node.Y + directions[i, 1];
            
            if (IsValidTile(map, newX, newY))
            {
                neighbors.Add(new Node(newX, newY));
            }
        }
        
        return neighbors;
    }

    // Reconstruct path from goal to start
    private static List<(int x, int y)> ReconstructPath(Node goalNode)
    {
        var path = new List<(int x, int y)>();
        Node current = goalNode;
        
        while (current != null)
        {
            path.Insert(0, (current.X, current.Y));
            current = current.Parent;
        }
        
        return path;
    }

    /// <summary>
    /// Find path using A* algorithm and mark path tiles with -1
    /// </summary>
    /// <param name="regionMap">2D array map</param>
    /// <param name="startX">Start tile X coordinate</param>
    /// <param name="startY">Start tile Y coordinate</param>
    /// <param name="goalX">Goal tile X coordinate</param>
    /// <param name="goalY">Goal tile Y coordinate</param>
    /// <returns>PathResult containing success status, path, and modified map</returns>
    public static PathResult FindPath(int[,] regionMap, int startX, int startY, 
                                    int goalX, int goalY)
    {
        // Create a copy of the map to avoid modifying the original
        int rows = regionMap.GetLength(0);
        int cols = regionMap.GetLength(1);
        int[,] workingMap = new int[rows, cols];
        Array.Copy(regionMap, workingMap, regionMap.Length);

        // Validate start and goal positions
        if (!IsValidTile(workingMap, startX, startY) || 
            !IsValidTile(workingMap, goalX, goalY))
        {
            return new PathResult 
            { 
                Success = false, 
                Message = "Start or goal position is invalid or blocked",
                ModifiedMap = workingMap
            };
        }

        var openSet = new List<Node>();
        var closedSet = new HashSet<Node>();
        
        var startNode = new Node(startX, startY, 0, Heuristic(new Node(startX, startY), new Node(goalX, goalY)));
        openSet.Add(startNode);
        
        while (openSet.Count > 0)
        {
            // Find node with lowest f score
            var current = openSet.OrderBy(n => n.F).ThenBy(n => n.H).First();
            openSet.Remove(current);
            closedSet.Add(current);
            
            // Check if we reached the goal
            if (current.X == goalX && current.Y == goalY)
            {
                var path = ReconstructPath(current);
                
                // Mark the path with -1
                foreach (var (x, y) in path)
                {
                    workingMap[x, y] = -1;
                }
                
                return new PathResult
                {
                    Success = true,
                    Path = path,
                    ModifiedMap = workingMap,
                    PathLength = path.Count,
                    Message = $"Path found with length: {path.Count}"
                };
            }
            
            // Check all neighbors
            var neighbors = GetNeighbors(workingMap, current);
            
            foreach (var neighbor in neighbors)
            {
                if (closedSet.Contains(neighbor))
                    continue;
                
                int tentativeG = current.G + 1; // Assuming cost of 1 for each step
                
                var existingNeighbor = openSet.FirstOrDefault(n => n.X == neighbor.X && n.Y == neighbor.Y);
                
                if (existingNeighbor == null)
                {
                    neighbor.G = tentativeG;
                    neighbor.H = Heuristic(neighbor, new Node(goalX, goalY));
                    neighbor.Parent = current;
                    openSet.Add(neighbor);
                }
                else if (tentativeG < existingNeighbor.G)
                {
                    existingNeighbor.G = tentativeG;
                    existingNeighbor.Parent = current;
                }
            }
        }
        
        return new PathResult 
        { 
            Success = false, 
            Message = "No path found",
            ModifiedMap = workingMap
        };
    }
}

public class PathResult
{
    public bool Success { get; set; }
    public List<(int x, int y)> Path { get; set; } = new List<(int x, int y)>();
    public int[,] ModifiedMap { get; set; }
    public int PathLength { get; set; }
    public string Message { get; set; }
}