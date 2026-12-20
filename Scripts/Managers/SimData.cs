using System.Collections.Concurrent;
using System.Collections.Generic;
using MessagePack;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.Wars;

[MessagePackObject(keyAsPropertyName: true)]
public class SimData
{
    [IgnoreMember] public Dictionary<ulong, Region> regionIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, Pop> popsIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, Culture> cultureIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, State> statesIds { get; set; } = [];
    [IgnoreMember] public List<ulong> deletedStateIds = [];
    [IgnoreMember] public Dictionary<ulong, TradeZone> tradeZoneIds { get; set; } = [];
    [IgnoreMember] public ConcurrentDictionary<ulong, Character> characterIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, Alliance> allianceIds { get; set; } = [];
    [IgnoreMember] public ConcurrentDictionary<ulong, War> warIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, Ocean> oceanIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, SeaZone> seaZoneIds { get; set; } = [];
    [IgnoreMember] public Dictionary<ulong, DiplomaticRelations> relationIds { get; set; } = [];    
    public Tile[,] tiles; 
    public int currentTick;
    public string worldName;
}