using System.Collections.Generic;
using System.Linq;
using Godot;
using MessagePack;
using IgnoreMemberAttribute = MessagePack.IgnoreMemberAttribute;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;

namespace PixelHistory.Objects.Wars;
[MessagePackObject(AllowPrivate = true)]
public partial class War : NamedObject
{
    //[Key(7)] public Dictionary<WarSide, List<ulong>> sideIds = [];
    [IgnoreMember] public State attackerLeader;
    [IgnoreMember] public State defenderLeader;
    [IgnoreMember] public List<State> attackers = [];
    [IgnoreMember] public List<State> defenders = [];
    [IgnoreMember] public List<State> participants = [];
    [Key(7)] ulong attackerLeaderId;
    [Key(8)] ulong defenderLeaderId;
    [Key(9)] List<ulong> attackerIds;
    [Key(10)] List<ulong> defenderIds;
    [Key(11)] List<ulong> participantIds;
    [Key(12)] public WarGoal attackerWarGoal { get; set; } = WarGoal.CONQUEST;
    [Key(13)] public WarGoal defenderWarGoal { get; set; } = WarGoal.CONQUEST;
    [Key(14)] public WarGoal neutralWarGoal { get; set; } = WarGoal.POSESSION;
    [Key(15)] public WarSide ?victor = null;

    public War() {}
    public override void PrepareForSave()
    {
        attackerLeaderId = attackerLeader.id;
        defenderLeaderId = defenderLeader.id;
        attackerIds = [..attackers.Select(s => s.id)];
        defenderIds = [..defenders.Select(s => s.id)];
        participantIds = [..participants.Select(s => s.id)];
        base.PrepareForSave();
    }
    public override void LoadFromSave()
    {
        attackerLeader = ObjectManager.GetState(attackerLeaderId);
        defenderLeader = ObjectManager.GetState(defenderLeaderId);
        attackers = [..attackerIds.Select(i => ObjectManager.GetState(i))];
        defenders = [..defenderIds.Select(i => ObjectManager.GetState(i))];
        participants = [..participantIds.Select(i => ObjectManager.GetState(i))];
        base.LoadFromSave();
    }
    public void NameWar()
    {
        name = $"{attackerLeader.baseName}-{defenderLeader.baseName} War";
    }
    public static WarSide GetOtherSide(WarSide side)
    {
        return (WarSide)Mathf.PosMod((int)side + 1, 2);
    }
    public void AddParticipant(State state, WarSide side)
    {
        if (participants.Contains(state)) RemoveParticipant(state);

        state.wars[this] = side;
        state.lastLiegeId = state.liegeId;

        List<State> alliedSide = GetAllies(state);
        List<State> enemySide = GetEnemies(state);

        state.SetEnemies(enemySide, true);
        //if (warType == WarType.CIVIL_WAR) GD.Print("War Leads Fighting: " + defenderLeader.IsEnemyWithState(attackerLeader));

        alliedSide.Add(state);
        participants.Add(state);

        /*
        foreach (State ally in state.alliances.SelectMany(a => a.memberStates))
        {
            if (ally.sovereignty == Sovereignty.INDEPENDENT && warType != WarType.CONQUEST) continue;
            if (!ally.wars.ContainsKey(this) && ally.sovereignty != Sovereignty.REBELLIOUS)
            {
                AddParticipant(ally, side);
            }
        }
        */
    }

    public void RemoveParticipant(State state)
    {
        // Gets the side this state is on
        List<State> alliedSide = GetAllies(state);
        List<State> enemySide = GetEnemies(state);

        state.SetEnemies(enemySide, false);
        
        if (IsStateWarLead(state))
        {
            TrySetVictor(GetOtherSide(state.wars[this]));
        }

        // Removes from participants list
        state.wars.Remove(this, out WarSide side);
        alliedSide.Remove(state);

        // Claims
        // Gives owner a claim to the conquered land
        if (!state.capitualated)
        {
            foreach (Region region in state.regions)
            {
                if (!state.IsEnemyWithState(region.claimant))
                {
                    region.owner.AddClaim(region);
                }
            }        
        }
        // Truces
        foreach (State enemy in enemySide)
        {
            if (state.relations.TryGetValue(enemy, out DiplomaticRelations relations))
            {
                relations.SetTruce(TimeManager.YearsToTicks(Defines.TruceLengthYears));
            }
        }
        if (IsRebellion()) state.rebellious = false;    

        participants.Remove(state);
    }
    public int GetSideCombatPower(WarSide side)
    {
        int power = 0;
        List<State> alliedSide = side == WarSide.AGRESSOR ? attackers : defenders;

        foreach (State state in alliedSide)
        {
            if (state.capitualated) continue;
            
            power += state.armyPower;
        }
        return power;
    }
    public List<State> GetAllies(State state)
    {
        if (state.wars.TryGetValue(this, out WarSide stateSide))
        {
            return stateSide == WarSide.AGRESSOR ? attackers : defenders;
        }
        return [];
    }
    public List<State> GetEnemies(State state)
    {
        if (state.wars.TryGetValue(this, out WarSide stateSide))
        {
            return stateSide == WarSide.DEFENDER ? attackers : defenders;
        }
        return [];
    }
    public WarGoal GetWarGoal(State state)
    {
        if (state.wars.TryGetValue(this, out WarSide stateSide))
        {
            return stateSide == WarSide.DEFENDER ? defenderWarGoal : attackerWarGoal;
        }
        return WarGoal.CONQUEST;      
    }
    public void EndWar()
    {
        foreach (State attacker in attackers)
        {
            foreach (State defender in defenders)
            {
                if (attacker.relations.TryGetValue(defender, out DiplomaticRelations relations))
                {
                    relations.SetTruce(TimeManager.YearsToTicks(Defines.TruceLengthYears));
                }
            }
        }
        dead = true;
        foreach (State state in participants.ToArray())
        {
            if (state.rebellious)
            {
                state.rebellious = false;
                if (state.GetLiege() == null) state.sovereignty = Sovereignty.INDEPENDENT;
            }
            RemoveParticipant(state);
        }
        // Clears all participants (Needed for claim transfer)
        participants = [];
        attackerLeader = null;
        defenderLeader = null;
        ObjectManager.ForgetWar(this);
    }
    public bool IsStateWarLead(State state)
    {
        return attackerLeader == state || defenderLeader == state;
    }
    public void TrySetVictor(WarSide winner)
    {
        victor ??= winner;
    }
    public State GetVictorWarLead()
    {
        if (victor == null || victor == WarSide.NEUTRAL) return null;
        return victor == WarSide.AGRESSOR ? attackerLeader : defenderLeader;
    }
    public State GetDefeatedWarLead()
    {
        if (victor == null || victor == WarSide.NEUTRAL) return null;
        return victor == WarSide.DEFENDER ? attackerLeader : defenderLeader;
    }
    public IEnumerable<State> GetVictoriousStates()
    {
        if (victor == null || victor == WarSide.NEUTRAL) return [];
        return victor == WarSide.AGRESSOR ? attackers : defenders;
    }
    public IEnumerable<State> GetDefeatedStates()
    {
        if (victor == null || victor == WarSide.NEUTRAL) return [];
        return victor == WarSide.DEFENDER ? attackers : defenders;
    }
    public WarGoal GetVictoriousWarGoal()
    {
        if (victor == WarSide.AGRESSOR)
        {
            return attackerWarGoal;
        } else if (victor == WarSide.DEFENDER)
        {
            return defenderWarGoal;
        }
        return neutralWarGoal;
    }
    public bool IsRebellion()
    {
        return attackerWarGoal == WarGoal.SUBDUE || attackerWarGoal == WarGoal.REBEL_DESTROY || attackerWarGoal == WarGoal.INDEPENDENCE
        || defenderWarGoal == WarGoal.SUBDUE || defenderWarGoal == WarGoal.REBEL_DESTROY || defenderWarGoal == WarGoal.INDEPENDENCE;
    }
    public enum WarSide
    {
        AGRESSOR = 0,
        DEFENDER = 1,
        NEUTRAL = 2
    }
    public enum WarGoal
    {
        CONQUEST, // Conquer as much of enemy as possible until they capitualate
        ANNEXATION, // Totally annex enemy

        // Internal War Goals
        SUBDUE, // Bring Rebels back into the fold
        REBEL_DESTROY, // Make enemy release all vassals
        INDEPENDENCE, // Break away from enemy

        // Neutral War Goals
        POSESSION, // Both sides keep what they control
        WHITE_PEACE // Both sides return occupied land
    }
}
public enum WarType
{
    CONQUEST,
    CIVIL_WAR,
    REVOLT
}