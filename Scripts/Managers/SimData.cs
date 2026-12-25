using System.Collections.Concurrent;
using System.Collections.Generic;
using MessagePack;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.Wars;

[MessagePackObject(keyAsPropertyName: true)]
public class SimData
{   
    public Tile[,] tiles; 
    public int currentTick;
    public string worldName;

    public bool allowWars = true;
    public bool allowAlliances = true;
    public float aiAgressionMultiplier = 1f;
    public ulong currentId = 20;
}