using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


// Pathfinder class for A* algorithm
public class Pathfinder
{
    public class Node
    {
        public Vector2 position;
        public int nodeKey;
        public float gCost; // Distance from start
        public float hCost; // Distance to target (heuristic)
        public float fCost => gCost + hCost; // Total cost
        public Node parent;
        
        public Node(Vector2 pos, int key)
        {
            position = pos;
            nodeKey = key;
        }
    }
    
    private Dictionary<int, Vector2> _centroids;
    private Dictionary<int, List<int>> _connectedNodes;
    
    public Pathfinder(Dictionary<int, Vector2> centroids, Dictionary<int, List<int>> connectedNodes)
    {
        _centroids = centroids;
        _connectedNodes = connectedNodes;
    }
    
    public List<Vector2> FindPath(int startNodeKey, int targetNodeKey)
    {
        if (!_centroids.ContainsKey(startNodeKey) || !_centroids.ContainsKey(targetNodeKey))
        {
            return new List<Vector2>();
        }
            
        var openSet = new List<Node>();
        var closedSet = new HashSet<int>();
        
        var startNode = new Node(_centroids[startNodeKey], startNodeKey);
        var targetNode = new Node(_centroids[targetNodeKey], targetNodeKey);
        
        openSet.Add(startNode);
        
        while (openSet.Count > 0)
        {
            // Find node with lowest fCost
            var currentNode = openSet.OrderBy(n => n.fCost).ThenBy(n => n.hCost).First();
            
            openSet.Remove(currentNode);
            closedSet.Add(currentNode.nodeKey);
            
            // Found target
            if (currentNode.nodeKey == targetNodeKey)
            {
                return RetracePath(startNode, currentNode);
            }
            
            // Check neighbors
            if (_connectedNodes.ContainsKey(currentNode.nodeKey))
            {
                foreach (int neighborKey in _connectedNodes[currentNode.nodeKey])
                {
                    if (closedSet.Contains(neighborKey) || !_centroids.ContainsKey(neighborKey))
                        continue;
                        
                    var neighbor = new Node(_centroids[neighborKey], neighborKey);
                    float newGCost = currentNode.gCost + Vector2.Distance(currentNode.position, neighbor.position);
                    
                    var existingNode = openSet.FirstOrDefault(n => n.nodeKey == neighborKey);
                    
                    if (existingNode == null)
                    {
                        neighbor.gCost = newGCost;
                        neighbor.hCost = Vector2.Distance(neighbor.position, targetNode.position);
                        neighbor.parent = currentNode;
                        openSet.Add(neighbor);
                    }
                    else if (newGCost < existingNode.gCost)
                    {
                        existingNode.gCost = newGCost;
                        existingNode.parent = currentNode;
                    }
                }
            }
        }
        
        return new List<Vector2>(); // No path found
    }
    
    private List<Vector2> RetracePath(Node startNode, Node endNode)
    {
        var path = new List<Vector2>();
        var currentNode = endNode;
        
        while (currentNode != null)
        {
            path.Add(currentNode.position);
            currentNode = currentNode.parent;
        }
        
        path.Reverse();
        return path;
    }
}