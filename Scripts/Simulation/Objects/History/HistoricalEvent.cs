using Godot;
using MessagePack;
using IgnoreMemberAttribute = MessagePack.IgnoreMemberAttribute;

[UnionTag<NewLeaderEvent>(0)]
[UnionTag<NewOverlordLeaderEvent>(1)]
[UnionTag<CharacterDeathEvent>(2)]
[UnionTag<DeclareWarEvent>(3)]
[UnionTag<EndWarEvent>(4)]

[MessagePackObject]
public abstract class HistoricalEvent
{
    public static TimeManager timeManager;
    [Key(0)] public int tickOccured {get; set;} = timeManager.ticks;
    [Key(1)] public string text {get; set;}
}