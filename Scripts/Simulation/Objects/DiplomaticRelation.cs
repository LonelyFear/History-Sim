using Godot;
using MessagePack;
using PixelHistory.Objects.States.Base;
using IgnoreMemberAttribute = MessagePack.IgnoreMemberAttribute;

[MessagePackObject(AllowPrivate = true)]
public partial class DiplomaticRelations : ISaveable { 
    [Key(0)] public ulong id {get; set;}
    [Key(1)] public float opinion {get; set;} = 0f;
    [Key(2)] int truceEnd {get; set;} = 0;
    [Key(3)] public bool rival {get; set;} = false;  
    [Key(4)] public ulong initiatorId {get; set;}
    [Key(5)] public ulong recipientId {get; set;}
    [IgnoreMember] public State initiator;
    [IgnoreMember] public State recipient;
    public static TimeManager timeManager;
    
    [IgnoreMember] object relationLock = new();

    public void PrepareForSave()
    {
        initiatorId = initiator.id;
        recipientId = recipient.id;
    }

    public void LoadFromSave()
    {
        initiator = ObjectManager.GetState(initiatorId);
        recipient = ObjectManager.GetState(recipientId);
        if (initiator == null || recipient == null) ObjectManager.BreakRelations(this);
    }

    public void ChangeOpinion(float value)
    {
        lock (relationLock)
        {
            opinion = Mathf.Clamp(opinion + value, -1, 1);
        }
    }
    public int GetTruce()
    {
        int timeRemaining = truceEnd - timeManager.ticks;
        return TimeManager.GetYear(timeRemaining);
    }
    public void SetTruce(int ticksLength)
    {
        truceEnd = timeManager.ticks + ticksLength;
    }
}