using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "WFCTile", menuName = "Scriptable Objects/WFCTile")]
public class WFCTile : ScriptableObject
{
    public string tileName;
    public TileBase tileAsset;

    [Header("Allowed Neighbors")]
    public List<WFCTile> up;
    public List<WFCTile> down;
    public List<WFCTile> left;
    public List<WFCTile> right;
}
