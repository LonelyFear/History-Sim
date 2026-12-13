using System.Collections.Generic;
using System.Linq;
using Godot;
using MessagePack;
using IgnoreMemberAttribute = MessagePack.IgnoreMemberAttribute;
public class SeaZone : NamedObject
{
    [IgnoreMember] Region _center;
    [IgnoreMember] public Region center
    {
        get
        {
            if (_center == null) 
                _center = ObjectManager.GetRegion(centerId);
            return _center;
        } 
        set
        {
            if (value != null) centerId = value.id;
            _center = value;
        }         
    }
    [IgnoreMember] public HashSet<Region> regions = [];
    [IgnoreMember] public HashSet<Region> coastalRegions = [];
    [IgnoreMember] public HashSet<SeaZone> borderZones = [];
    [Key(8)] List<ulong> regionIds;
    [Key(9)] List<ulong> borderZoneIds;
    [Key(12)] List<ulong> coastalRegionIds;
    [Key(10)] public Color color;
    [Key(11)] ulong centerId;
    public override void PrepareForSave()
    {
        base.PrepareForSave();
        regionIds = [..regions.Select(r => r.id)];
        coastalRegionIds = [..coastalRegions.Select(r => r.id)];
        borderZoneIds = [..borderZones.Select(r => r.id)];
    }
    public override void LoadFromSave()
    {
        base.LoadFromSave();
        regions = [..regionIds.Select(r => ObjectManager.GetRegion(r))];
        coastalRegions = [..coastalRegionIds.Select(r => ObjectManager.GetRegion(r))];
        borderZones = [..borderZoneIds.Select(r => ObjectManager.GetSeaZone(r))];
    }
}