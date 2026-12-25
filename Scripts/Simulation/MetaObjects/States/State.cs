using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
using MessagePack;
using PixelHistory.Objects.States.Diplomacy;
using PixelHistory.Objects.Wars;
using IgnoreMemberAttribute = MessagePack.IgnoreMemberAttribute;

namespace PixelHistory.Objects.States.Base;
[MessagePackObject(AllowPrivate = true)]

public partial class State : Polity
{
    [Key(50)] public string baseName = "Nation";
    [Key(51)] public string leaderTitle { get; set; } = "King";
    [Key(52)] public Color displayColor;
    [Key(25)] public Color capitalColor;
    [Key(26)] public bool capitualated = false;

    [Key(27)] public GovernmentType government { get; set; } = GovernmentType.AUTOCRACY;
    [Key(28)] public SuccessionType successionType { get; set; } = SuccessionType.ARISTOCRATIC;
    
    // Taxes & Wealth
    [Key(29)] public float mobilizationRate { get; set; } = 0.3f;
    [Key(30)] public float investmentRate { get; set; } = 0.5f;
    //[Key(37)] public float tributeRate { get; set; } = 0.1f;

    [Key(31)] public Sovereignty sovereignty = Sovereignty.INDEPENDENT;
    // Government   
    [Key(32)] public List<ulong?> characterIds = [];
    [Key(33)] public float stability = 1;
    [Key(34)] public uint timeAsVassal = 0;
    [IgnoreMember] Curve collapseChanceCurve = GD.Load<Curve>("res://Curves/Simulation/CollapseChanceCurve.tres");
    // Reference IDs
    [Key(35)] ulong? lastLeaderId = null;
    [Key(36)] ulong? leaderId = null;
    [Key(37)] ulong? rulingPopId;
    [Key(38)] ulong? capitalId;
    [Key(39)] public List<ulong> relationIds { get; set; } = [];
    [IgnoreMember] public Dictionary<State, DiplomaticRelations> relations { get; set; } = [];
    [Key(40)] public Dictionary<ulong, War.WarSide> warIds { get; set; } = [];
    [IgnoreMember] public Dictionary<War, War.WarSide> wars { get; set; } = [];
    [Key(41)] public ulong? liegeId {get; set; } = null;
    [Key(42)] public ulong? lastLiegeId {get; set; } = null;
    [Key(43)] public List<ulong?> allianceIds = [];
    [IgnoreMember] public List<Alliance> alliances = [];
    [Key(44)] public HashSet<ulong?> vassalIds { get; set; } = [];
    [IgnoreMember] public HashSet<State> vassals = [];

    [Key(45)] public HashSet<ulong?> enemyIds = [];
    [IgnoreMember] public HashSet<State> enemies = [];
    [Key(46)] public HashSet<ulong?> claimIds = [];
    [Key(47)] public bool ongoingRebellion = false;
    [Key(48)] public bool rebellious = false;
    [Key(49)] public int tickIndependent = 0;
    [IgnoreMember] public HashSet<Region> claims = [];
    [IgnoreMember] public State occupier {get
        {
            if (capital.owner != capital.claimant)
            {
                return capital.owner;
            }
            return null;
        }
    }
    // References
    [IgnoreMember] public Culture culture;
    [IgnoreMember] Pop _rulingPop;
    [IgnoreMember] public Pop rulingPop { 
        get
        {
            if (_rulingPop == null && rulingPopId != null) 
                _rulingPop = ObjectManager.GetPop(rulingPopId);
            return _rulingPop;
        } 
        set
        {
            rulingPopId = value?.id;
            _rulingPop = value;
        } 
    } 

    [IgnoreMember] Character _leader;
    [IgnoreMember] Character _lastLeader;
    [IgnoreMember] public Character leader { 
        get
        {
            if (_leader == null && leaderId != null) 
                _leader = ObjectManager.GetCharacter(leaderId);
            return _leader;
        } 
        set
        {
            leaderId = value?.id;
            _leader = value;
        } 
    }
    
    [IgnoreMember] public Character lastLeader { 
        get
        {
            if (_lastLeader == null && lastLeaderId != null) 
                _lastLeader = ObjectManager.GetCharacter(lastLeaderId);
            return _lastLeader;
        } 
        set
        {
            lastLeaderId = value?.id;
            _lastLeader = value;
        } 
    }
    [IgnoreMember] Region _capital;
    [IgnoreMember] public Region capital { 
        get
        {
            if (_capital == null && capitalId != null) 
                _capital = ObjectManager.GetRegion(capitalId);
            return _capital;
        } 
        set
        {
            capitalId = value?.id;
            _capital = value;
        } 
    }
    [IgnoreMember] public bool declaredWar = false;
    
    public override void PrepareForSave()
    {
        base.PrepareForSave();
        claimIds = [..claims.Select(v => v.id)];
        vassalIds = [..vassals.Select(v => v.id)];
        allianceIds = [..alliances.Select(v => v.id)];
        enemyIds = [..enemies.Select(v => v.id)];
        warIds = new Dictionary<ulong, War.WarSide>(wars.Select(pair => new KeyValuePair<ulong, War.WarSide>(pair.Key.id, pair.Value)).ToDictionary());
        relationIds = [..relations.Select(r => r.Value.id)];
    }

    public override void LoadFromSave()
    {
        base.LoadFromSave();
        claims = [.. claimIds.Select(p => ObjectManager.GetRegion(p))];
        vassals = [..vassalIds.Select(ObjectManager.GetState)];
        alliances = [..allianceIds.Select(ObjectManager.GetAlliance)];
        enemies = [..enemyIds.Select(ObjectManager.GetState)];
        wars = new Dictionary<War, War.WarSide>(warIds.Select(pair => new KeyValuePair<War, War.WarSide>(ObjectManager.GetWar(pair.Key), pair.Value)).ToDictionary());
        foreach (ulong relationId in relationIds)
        {
            DiplomaticRelations relation = simManager.relationIds[relationId];
            if (relation.initiatorId == id)
            {
                relations.Add(ObjectManager.GetState(relation.recipientId), relation);
            } else
            {
                relations.Add(ObjectManager.GetState(relation.initiatorId), relation); 
            }
        }
    }
    public void UpdateCapital()
    {
        switch (sovereignty)
        {
            case Sovereignty.INDEPENDENT:
                capitalColor = new Color(1, 0, 0);
                if (this.GetAllianceOfType(AllianceType.ALLIANCE) != null)
                {
                    capitalColor = new Color(1, 1, 0);
                }
                break;
            case Sovereignty.PUPPET:
                capitalColor = new Color(0.25f, 0, 0);
                break;
            case Sovereignty.PROVINCE:
                capitalColor = new Color(0.5f, 0, 0.5f);
                break;
            case Sovereignty.COLONY:
                capitalColor = new Color(1, 0, 1);
                break;
        }
    }
    public void FindNewRulingPop()
    {
        foreach (Pop pop in capital.pops)
        {
            if (pop.culture == culture)
            {
                rulingPop = pop;
            }
        }
    }
    public void Capitualate()
    {
        capitualated = false; 
        if (capital != null && capital.owner != capital.claimant){
            capitualated = true; 
            // Check for civil conflicts
            War war = this.GetWarWithState(occupier);
            RemoveOccupation();
            if (occupier.GetOverlord() == this.GetOverlord() && war.IsRebellion())
            {
                war.RemoveParticipant(this);
                if (occupier.rebellious)
                {
                    if (sovereignty != Sovereignty.INDEPENDENT)
                    {
                        // Rebel side
                        rebellious = true;
                        // Switches side
                        war.AddParticipant(this, War.WarSide.AGRESSOR);                            
                    } 
                } 
                else
                {
                    // Government side
                    rebellious = false;                   
                }                 
            } 
            else
            {
                // Destroys state if we are too small
                if (claims.Count < Defines.MinVassalizationSize)
                {
                    foreach (Region claim in claims)
                    {
                        occupier.AddRegion(claim, true);
                    }
                   ObjectManager.DeleteState(this);
                   return;
                }

                occupier.GetOverlord().AddVassal(this, Sovereignty.PUPPET, true);
            }
            AddAllClaims();
        }
    } 
    public void AddAllClaims()
    {
        foreach (Region claim in claims)
        {
            AddRegion(claim, true);
        } 
        
    }
    public void RemoveOccupation()
    {
        foreach (Region region in regions)
        {
            region.claimant?.AddRegion(region, true);
        }        
    }
    public void ClaimAllRegions()
    {
        foreach (Region region in regions)
        {
            AddClaim(region);
        }    
    }
    public bool StateCollapse()
    {
        // Die if our capital isnt ours
        if (capital.claimant != this) return true;

        ongoingRebellion = wars.Keys.Any(w => w.IsRebellion());

        // Dont die if we are too stable or fighting in a rebellion
        if (stability > Defines.MinStableStability || ongoingRebellion) return false;

        float civilWarChance = collapseChanceCurve.Sample(stability) * Defines.BaseCivilWarChance;
        float collapseChance = collapseChanceCurve.Sample(stability) * Defines.BaseCollapseChance;
        List<State> potentialRebels = GetRebelliousVassals();

        bool canDestroyVassal = sovereignty == Sovereignty.INDEPENDENT || rng.NextSingle() < 0.25f;
        if (potentialRebels.Count == 0 && rng.NextSingle() < collapseChance && canDestroyVassal) return true;

        if (potentialRebels.Count > 0 && rng.NextSingle() < civilWarChance && simManager.simData.allowWars)
        {
            // Starts a civil war
            State leadRebel = potentialRebels.PickRandom();
            leadRebel.LeaveAllWars();
            leadRebel.rebellious = true;
            War civilWar = ObjectManager.StartWar(leadRebel, War.WarGoal.REBEL_DESTROY, this, War.WarGoal.SUBDUE, War.WarGoal.POSESSION, $"{baseName} Civil War");

            foreach (State rebel in potentialRebels)
            {
                if (rebel == leadRebel) continue;

                rebel.LeaveAllWars();
                rebel.rebellious = true;
                civilWar.AddParticipant(rebel, War.WarSide.AGRESSOR);
            }
            _ = new DeclareWarEvent(leadRebel, this, civilWar);
        }
        return false;
    }
    public void UpdateStability()
    {
        if (rng.NextSingle() >= Defines.StabilityChangeChance) return;

        float stabilityScore = rng.NextSingle();

        float positiveChance = 0.2f;
        if (leader != null)
        {
            positiveChance = leader.GetPersonalityLevel("agression") switch
            {
                TraitLevel.HIGH => 0.75f,
                TraitLevel.MEDIUM => 0.5f,
                TraitLevel.LOW => 0.25f,
                _ => 1f,
            };            
        }

        if (stabilityScore < positiveChance)
        {
            stability += 0.1f;
        } else
        {
            stability -= 0.15f;
        }
        stability = Math.Clamp(stability, 0, 1);
    }
    public List<State> GetRebelliousVassals()
    {
        List<State> rebels = [];
        float rebellionStrength = 0;
        foreach (State vassal in vassals)
        {
            if (rebellionStrength/armyPower < 0.6f || vassal.relations[this].opinion < 0)
            {
                rebels.Add(vassal);
                rebellionStrength = CalcArmyPower(rebels, out _);                
            }
        }
        return rebels;
    }
    public void SuccessionUpdate()
    {
        string newName = NameGenerator.GenerateCharacterName(simManager.rng);
        string lastName = NameGenerator.GenerateCharacterName(simManager.rng);
        Character newLeader = null;
        switch (successionType)
        {
            case SuccessionType.MERITOCRATIC:
                newLeader = ObjectManager.CreateCharacter(newName, lastName, TimeManager.YearsToTicks(rng.Next(25, 65)), this, CharacterRole.LEADER);
                break;
            case SuccessionType.ARISTOCRATIC:
                // Monarchy
                // TODO: Make it relate to families
                // Right now just has a character with the same last name of the last guy
                switch (government)
                {
                    case GovernmentType.REPUBLIC:
                        // Republics
                        newLeader = ObjectManager.CreateCharacter(newName, lastName, TimeManager.YearsToTicks(rng.Next(25, 65)), this, CharacterRole.LEADER);
                        break;
                    default:
                        // Monarchies & Tribes
                        lastName = lastLeader == null ? NameGenerator.GenerateCharacterName(simManager.rng) : lastLeader.lastName;
                        newLeader = ObjectManager.CreateCharacter(newName, lastName, TimeManager.YearsToTicks(rng.Next(18, 25)), this, CharacterRole.LEADER);
                        break;
                }
                break;
        }
        if (newLeader != null)
        {
            SetLeader(newLeader);
            _ = new NewLeaderEvent(this, newLeader);
        }
    }
    public void SetLeader(Character character)
    {
        if (leader != null)
        {
            RemoveLeader();
        }
        character.SetRole(CharacterRole.LEADER);
        leader = character;
    }
    public void RemoveLeader()
    {
        if (leader == null) return;

        leader.SetRole(CharacterRole.FORMER_LEADER);       
        lastLeader = leader;

        leader = null;
    }
    public void UpdateDisplayColor()
    {
        displayColor = color;

        switch (sovereignty)
        {
            case Sovereignty.COLONY:
                displayColor = DiplomacyUtility.GetOverlord(this).color;
                break;
            case Sovereignty.PROVINCE:
                displayColor = DiplomacyUtility.GetOverlord(this).color;
                break;
            case Sovereignty.PUPPET:
                displayColor = DiplomacyUtility.GetOverlord(this).color;
                break;
        }
        if (rebellious)
        {
            displayColor = Utility.MultiColourLerp([DiplomacyUtility.GetOverlord(this).color, new Color(0, 0, 0)], 0.5f);
        }
    }
    public void AddRegion(Region region, bool includeClaim)
    {
        if (region == null || regions.Contains(region)) return;

        region.owner?.RemoveRegion(region);
        region.owner = this;
        if (includeClaim) AddClaim(region);

        regions.Add(region);
        region.conquered = true;
    }
    public void RemoveRegion(Region region)
    {
        if (region == null || !regions.Remove(region)) return;

        region.owner = null;
        region.conquered = true;
    }
    public void AddClaim(Region region)
    {
        if (region.claimant != this) region.claimant?.RemoveClaim(region);
        region.claimant = this;
        claims.Add(region);
    }
    public void RemoveClaim(Region region)
    {
        if (region.owner == this) return;
        region.claimant = region.owner;
        claims.Remove(region);
    }
    // Gets the power used by regions
    public static int CalcArmyPower(IEnumerable<State> states, out int maxSize)
    {
        float size = 0;
        float pop = 0;
        float wealth = 0;     
        float techSum = 0;    
        foreach (State state in states)
        {
            wealth += state.totalWealth;
            size += state.regions.Count;
            pop += state.population;
            techSum += state.regions.Sum(r => r.tech.societyLevel);               
        }
        float avgTech = techSum/size;
        float techFactor = 1 + (0.15f * avgTech) + (0.01f * Mathf.Pow(avgTech,2));
        maxSize = Mathf.FloorToInt(3*Mathf.Pow(avgTech + 1,2));

        float baseStrength = 1 + (Mathf.Pow(wealth, 0.7f) * techFactor);
        float sizeMultiplier = Mathf.Pow(Mathf.E, -36.84f*Mathf.Pow(Mathf.Max(0,size/maxSize - 1), 3));

        return Mathf.FloorToInt(0.1f * baseStrength * sizeMultiplier);
    }
    public override int GetArmyPower()
    {
        int newArmyPower = 0; 
        int newMaxSize = 0;
        if (sovereignty == Sovereignty.INDEPENDENT)
        {
            // Realms
            newArmyPower = CalcArmyPower([this, ..vassals.Where(v => !v.rebellious)], out newMaxSize);
        } 
        else if (rebellious)
        {
            // Rebellion Strength
            War rebellion = wars.Keys.SingleOrDefault(w => w.IsRebellion());
            if (rebellion.attackerLeader == this)
            {
                newArmyPower = CalcArmyPower([this, ..rebellion.attackers.Where(a => a != this)], out newMaxSize);               
            }
        }        
        Alliance alliance = this.GetAllianceOfType(AllianceType.ALLIANCE);
        if (sovereignty == Sovereignty.INDEPENDENT && alliance != null)
        {
            return alliance.armyPower;
        } 
        if (sovereignty != Sovereignty.INDEPENDENT && !rebellious)
        {
            return this.GetOverlord().armyPower;
        }
        if (rebellious)
        {
            War rebellion = wars.Keys.SingleOrDefault(w => w.IsRebellion());;
            if (rebellion.attackerLeader != this)
            {
                return rebellion.attackerLeader.armyPower;
            }
        }     
        maxSize = newMaxSize; 
        return newArmyPower;
    }
    public override int GetManpower()
    {
        return (int)(workforce * 0.05f);
    }
    public override int GetSize()
    {
        State[] states = [this];
        if (sovereignty == Sovereignty.INDEPENDENT)
        {
            // Realms
            states = [this, ..vassals.Where(v => !v.rebellious)];
        } 
        else if (rebellious)
        {
            // Rebellion Strength
            War rebellion = wars.Keys.SingleOrDefault(w => w.IsRebellion());
            if (rebellion.attackerLeader == this)
            {
                states = [this, ..rebellion.attackers.Where(a => a != this)];               
            }
        }    
        return states.Sum(s => s.regions.Count);
    }

    public int GetSovereignAge()
    {
        return timeManager.ticks - tickIndependent;
    }
    public override string GenerateDescription()
    {
        string desc = $"The {name} is a polity in the simulation. It is ";
        switch (sovereignty)
        {
            case Sovereignty.INDEPENDENT:
                desc += "an independent state";
                break;
            default:
                desc += $"a vassal of the {GenerateUrlText(DiplomacyUtility.GetLiege(this), DiplomacyUtility.GetLiege(this).name)}";
                break;
        }
        desc += $" lead by {(leader == null ? "nobody" : GenerateUrlText(leader, leader.name))}. "
        + $"It's capital is {GenerateUrlText(capital, capital.name)}, located at {capital.gridPos.X}, {capital.gridPos.Y}. ";
        return desc;
    }  
}   
public enum Sovereignty
{
    INDEPENDENT = 3,
    PUPPET = 2,
    COLONY = 1,
    PROVINCE = 0
}
public enum GovernmentType {
    REPUBLIC,
    AUTOCRACY,
    TRIBAL
}

public enum SuccessionType {
    MERITOCRATIC,
    ARISTOCRATIC,
}

public enum StateSize {
    TINY,
    SMALL,
    MEDIUM,
    LARGE
}