using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;
using PixelHistory.Objects.Wars;
public static class ObjectManager
{
    public static SelectionManager selectionManager;
    public static SimManager simManager;
    public static TimeManager timeManager;
    public static readonly object locker = new();
    
    public static Region GetRegion(ulong? id)
    {
        if (id == null) return null;
        return simManager.regionIds.TryGetValue((ulong)id, out Region value) ? value : null;
    }
    public static Region GetRegion(int x, int y)
    {
        int lx = Mathf.PosMod(x, SimManager.worldSize.X);
        int ly = Mathf.PosMod(y, SimManager.worldSize.Y);
        Tile tile = simManager.simData.tiles[lx, ly];
        return GetRegion(tile.regionId);
    }
    public static Region GetRegion(Vector2I pos)
    {
        return GetRegion(pos.X, pos.Y);
    }
    public static TradeZone GetTradeZone(ulong? id)
    {
        if (id == null) return null;
        return simManager.tradeZoneIds.TryGetValue((ulong)id, out TradeZone value) ? value : null;
    }
    public static War GetWar(ulong? id)
    {
        if (id == null) return null;
        return simManager.warIds.TryGetValue((ulong)id, out War value) ? value : null;
    }
    public static Region CreateRegion(int x, int y)
    {
        Region region = new Region()
        {
            id = GetId(),
            linkUpdateCountdown = simManager.rng.Next(0, 13),
            centerPos = new Vector2I(x,y),
            gridPos = new Vector2I(x/RegionGenerator.tilesPerRegion,y/RegionGenerator.tilesPerRegion)
        };
        region.AddTile(simManager.simData.tiles[x,y]);
        region.terrainType = simManager.simData.tiles[x,y].terrainType;

        simManager.regionIds.Add(region.id, region);
        return region;
    }
    public static Pop CreatePop(int workforce, int dependents, Region region, Tech tech, Culture culture, string socialClass, Color localCulture)
    {
        simManager.currentPopBatch = (uint)Mathf.PosMod(simManager.currentPopBatch + 1, TimeManager.TicksPerYear);
        
        Pop pop = new()
        {
            id = GetId(),
            batchId = simManager.currentPopBatch,
            socialClass = AssetManager.GetSocialClass(socialClass),
            tech = tech,
            workforce = workforce,
            dependents = dependents,
            population = workforce + dependents,
            localCulture = localCulture
        };

        lock (simManager.popsIds)
        {
            simManager.popsIds.Add(pop.id, pop);
        }
        lock (culture)
        {
            culture.AddPop(pop);
        }
        lock (region)
        {
            region.AddPop(pop);
        }

        return pop;
    }

    public static void DestroyPop(Pop pop)
    {
        if (pop.region != null && pop.region.owner != null && pop.region.owner.rulingPop == pop)
        {
            lock (pop.region.owner)
            {
                pop.region.owner.rulingPop = null;
            }
        }
        pop.region?.RemovePop(pop);
        pop.culture?.RemovePop(pop);
        simManager.popsIds.Remove(pop.id);
    }
    public static Pop GetPop(ulong? id)
    {
        if (id == null) return null;
        return simManager.popsIds.TryGetValue((ulong)id, out Pop value) ? value : null;
    }
    public static Culture CreateCulture(Color color)
    {
        Culture culture = new()
        {
            id = GetId(),
            name = NameGenerator.GenerateCultureName(simManager.rng),
            color = color,
            tickCreated = timeManager.ticks,
        };
        simManager.cultureIds.Add(culture.id, culture);
        return culture;
    }
    public static void DeleteCulture(Culture culture)
    {
        foreach (Pop pop in culture.pops)
        {
            culture.RemovePop(pop);
        }
        culture.deleted = true;
        simManager.cultureIds.Remove(culture.id);
    }
    public static Culture GetCulture(ulong? id)
    {
        if (id == null) return null;
        return simManager.cultureIds.TryGetValue((ulong)id, out Culture value) ? value : null;
    }
    public static void CreateState(Region region)
    {
        try
        {
            if (region.owner == null)
            {
                float r = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
                float g = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
                float b = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
                string name = NameGenerator.GenerateNationName(simManager.rng);

                if (name.Equals("koria", StringComparison.CurrentCultureIgnoreCase))
                {
                    return;
                }

                State state = new()
                {
                    id = GetId(),
                    baseName = name,
                    color = Utility.MultiColourLerp([new Color(r, g, b), region.largestCulture.color], 0.3f),
                    capital = region,
                    tickCreated = timeManager.ticks,
                    tickIndependent = timeManager.ticks
                };
                state.name = NameGenerator.GetStateName(state);
                state.AddRegion(region, true);
                
                state.rulingPop = region.pops.First();
                state.tech = state.rulingPop.tech;
                state.population = region.population;
                
                simManager.statesIds.Add(state.id, state);      
            }            
        } catch (Exception e)
        {
            GD.PushError(e);
        }
    }
    public static void DeleteState(State deletedState)
    {
        if (selectionManager.GetSelectedState() == deletedState)
        {
            selectionManager.SelectRegion(null);
        }
        deletedState.GetLiege()?.RemoveVassal(deletedState);
        deletedState.LeaveAllWars();
        deletedState.RemoveAllVassals();
        foreach (State state in simManager.statesIds.Values)
        {
            state.relations.Remove(deletedState);
            state.borderingStates.Remove(deletedState);
        }    
        foreach (ulong characterId in deletedState.characterIds.ToArray())
        {
            GetCharacter(characterId).LeaveState();
        }
        foreach (Alliance alliance in deletedState.alliances.ToArray())
        {
            alliance.RemoveMember(deletedState);
        }      
        foreach (Region region in deletedState.regions.ToArray())
        {
            if (region.claimant != region.owner)
            {
                region.claimant.AddRegion(region, true);
            }
            else deletedState.RemoveRegion(region);
        }        
        foreach (Region claim in deletedState.claims.ToArray())
        {
            deletedState.RemoveClaim(claim);
        }      
        deletedState.deleted = true;
        simManager.InvokeObjectDeleted(deletedState.id);
        simManager.statesIds.Remove(deletedState.id);
    }
    public static State GetState(ulong? id)
    {
        if (id == null) return null;
        return simManager.statesIds.TryGetValue((ulong)id, out State value) ? value : null;
    }
    public static Character GetCharacter(ulong? id)
    {
        if (id == null) return null;
        return simManager.characterIds.TryGetValue((ulong)id, out Character value) ? value : null;
    }
    public static Character GetCharacter(ulong id)
    {
        return simManager.characterIds.TryGetValue(id, out Character value) ? value : null;
    }
    public static Character CreateCharacter(string firstName, string lastName, int age, State state, CharacterRole role)
    {
        Character character = new Character()
        {
            // Gives character id
            id = GetId(),

            // Names character
            firstName = firstName,
            lastName = lastName,
            tickCreated = timeManager.ticks - age,
        };
        foreach (string trait in character.personality.Keys)
        {
            character.personality[trait] = simManager.rng.NextSingle();
        }
        // Adds character to state and gives it role
        character.name = $"{character.firstName} {character.lastName}";
        character.JoinState(state);
        character.SetRole(role);
        // Documents character
        if (simManager.characterIds.TryAdd(character.id, character))
        {
            return character;
        }
        return null;
    }
    public static void DeleteCharacter(Character character)
    {

        character.LeaveState();
        // Removes reference to character from it children
        foreach (ulong charId in character.childIds)
        {
            Character child = simManager.characterIds[charId];
            child.parentIds.Remove(charId);
        }
        // And removes reference as child from parent
        foreach (ulong? parentId in character.parentIds)
        {
            Character parent = GetCharacter(parentId);
            parent.childIds.Remove(character.id);
        }
        character.deleted = true;
        simManager.InvokeObjectDeleted(character.id);
        simManager.characterIds.Remove(character.id, out _);
    }
    public static Alliance CreateAlliance(State founder, AllianceType type = AllianceType.ALLIANCE, bool exclusive = true)
    {
        Alliance alliance = new Alliance()
        {
            id = GetId(),
            tickCreated = timeManager.ticks,
            type = type,
            exclusive = exclusive
        };
        if (type == AllianceType.REALM) alliance.tickCreated = founder.tickIndependent;

        alliance.SetLeader(founder);
        alliance.AddMember(founder);

        simManager.allianceIds.Add(alliance.id, alliance);
        return alliance;
    }
    public static void DeleteAlliance(Alliance alliance)
    {
        foreach (State member in alliance.memberStates)
        {
            alliance.RemoveMember(member);
        }
        alliance.deleted = true;
        simManager.InvokeObjectDeleted(alliance.id);
        simManager.allianceIds.Remove(alliance.id);
    }
    public static Alliance GetAlliance(ulong? id)
    {
        if (id == null) return null;
        return simManager.allianceIds.TryGetValue((ulong)id, out Alliance value) ? value : null;
    }
    public static void EstablishRelations(State initiator, State target)
    {
        try
        {
            if (initiator.relations.ContainsKey(target)) return;
            
            DiplomaticRelations relations = new()
            {
                id = GetId(),
                initiator = initiator,
                recipient = target
            };
            initiator.relations[target] = relations;
            target.relations[initiator] = relations;

            simManager.relationIds.Add(relations.id, relations);            
        } catch (Exception e)
        {
            GD.PushError(e);
        }
    }
    public static void BreakRelations(DiplomaticRelations relations)
    {
        State initiator = relations.initiator;
        State target = relations.recipient;

        initiator.relations.Remove(target);
        target.relations.Remove(initiator);
        
        simManager.relationIds.Remove(relations.id);
    }
    public static TradeZone CreateTradeZone(Region region)
    {
        TradeZone zone = new()
        {
            id = GetId(),
            color = new Color(simManager.rng.NextSingle(), simManager.rng.NextSingle(), simManager.rng.NextSingle()),
            center = region,
            tickCreated = timeManager.ticks,
            name = region.name + " Market"
        };
        zone.AddRegion(region);
        simManager.tradeZoneIds.TryAdd(zone.id, zone);
        return zone;
    }
    public static void DeleteTradeZone(TradeZone tradeZone)
    {
        if (tradeZone == null) return;
        foreach (Region region in tradeZone.regions.ToArray())
        {
            tradeZone.RemoveRegion(region);
        }
        tradeZone.deleted = true;
        simManager.InvokeObjectDeleted(tradeZone.id);
        simManager.tradeZoneIds.Remove(tradeZone.id);     
    }
    public static War StartWar(State agressorLeader, War.WarGoal attackerWarGoal,  State defenderLeader, War.WarGoal defenderWarGoal, War.WarGoal neutralWarGoal, string warName = "")
    {
        if (agressorLeader == defenderLeader || agressorLeader == null || defenderLeader == null)
        {
            return null;
        }
        War war = new()
        {
            id = GetId(),
            attackerWarGoal = attackerWarGoal,
            defenderWarGoal = defenderWarGoal,
            neutralWarGoal = neutralWarGoal,
            tickCreated = timeManager.ticks,
            attackerLeader = agressorLeader,
            defenderLeader = defenderLeader,
            name = warName
        };

        war.AddParticipant(agressorLeader, War.WarSide.AGRESSOR);
        war.AddParticipant(defenderLeader, War.WarSide.DEFENDER);
        if (war.name.Length < 1) war.NameWar();

        simManager.warIds.TryAdd(war.id, war);
        return war;
    }
    public static void ForgetWar(War war)
    {
        if (!war.dead) war.EndWar();
        war.deleted = true;
        simManager.warIds.Remove(war.id, out _);          
    }
    public static Ocean CreateOcean(IEnumerable<Region> waterRegions, IEnumerable<Region> coastalRegions)
    {
        float r = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
        float g = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
        float b = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
        Ocean ocean = new Ocean()
        {
            id = GetId(),
            color = new Color(r, g, b),
            waterRegions = [..waterRegions],
            coastalRegions = [..coastalRegions]
        };
        Region[] regions = [..waterRegions, ..coastalRegions];
        foreach (Region region in regions)
        {
            region.ocean = ocean;
        }
        simManager.oceanIds.Add(ocean.id, ocean);
        return ocean;
    }
    public static Ocean GetOcean(ulong? id)
    {
        if (id == null)
        {
            return null;
        }
        return simManager.oceanIds.TryGetValue((ulong)id, out Ocean value) ? value : null;
    }
    public static SeaZone CreateSeaZone(Region center)
    {
        float r = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
        float g = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
        float b = Mathf.Lerp(0.2f, 1f, simManager.rng.NextSingle());
        SeaZone seaZone = new()
        {
            id = GetId(),
            color = new Color(r, g, b),
            center = center
        };
        center.seaZone = seaZone;
        seaZone.regions.Add(center);
        simManager.seaZoneIds.Add(seaZone.id, seaZone);
        return seaZone;
    }
    public static SeaZone GetSeaZone(ulong? id)
    {
        if (id == null)
        {
            return null;
        }
        return simManager.seaZoneIds.TryGetValue((ulong)id, out SeaZone value) ? value : null;
    }
    static ulong GetId()
    {
        lock (locker)
        {
            simManager.currentId++;
            if (simManager.currentId == ulong.MaxValue)
            {
                simManager.currentId = 1;
            }
            return simManager.currentId;              
        }
    }
}