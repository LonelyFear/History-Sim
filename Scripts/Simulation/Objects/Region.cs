using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
using MessagePack;
using IgnoreMemberAttribute = MessagePack.IgnoreMemberAttribute;

using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;

[MessagePackObject(AllowPrivate = true)]
public partial class Region : PopObject, ISaveable
{
    [Key(17)] public List<Vector2I> tiles { get; set; } = [];
    [IgnoreMember] public bool conquered;
    [Key(18)] public bool habitable { get; set; }
    [Key(19)] public bool coastal { get; set; }
    [Key(20)] public bool isWater { get; set; }
    [Key(21)] public int tradeWeight { get; set; } = 0;
    [Key(22)] public float fertility { get; set; }
    [Key(23)] public int linkUpdateCountdown { get; set; } = 12;
    [Key(24)] public Vector2I centerPos { get; set; } 
    [Key(25)] public Vector2I gridPos { get; set; } 
    // trade
    [Key(26)] ulong? tradeZoneId { get; set; } = null;
    [IgnoreMember] public bool isTradeZoneCenter { get
        {
            return tradeZone?.center == this;
        }
    } 
    [Key(27)] public float industrialWealth { get; set; }
    [Key(28)] public float baseWealth { get; set; }
    [Key(29)] public float wealth { get; set; }  
    [Key(30)] public float tradeIncome { get; set; } = 0;
    [Key(31)] public float taxIncome { get; set; }  = 0;
    [Key(32)] public int zoneSize { get; set; }  = 1;

    [Key(33)] public ulong? tradeLinkId { get; set; }
    [Key(34)] public bool tradedUp { get; set; }

    [IgnoreMember] public float navigability;
    [IgnoreMember] public float avgTemperature;
    [IgnoreMember] public float[] avgMonthlyTemps = new float[12];
    [IgnoreMember] public float avgRainfall;
    [IgnoreMember] public float[] avgMonthlyRainfall = new float[12];
    [IgnoreMember] public float avgElevation;
    [IgnoreMember] public Dictionary<string, int> biomes;
    [Key(35)] public int landCount { get; set; }
    [Key(36)] public TerrainType terrainType { get; set; }
    
    [Key(37)] public ulong? claimantId { get; set; }
    [Key(38)] public ulong? ownerId { get; set; }
    [Key(39)] public ulong? corePopId { get; set; }
    [Key(40)] public ulong? oceanId { get; set; }
    [Key(41)] public ulong? seaZoneId { get; set; }

    [Key(42)] public Dictionary<string, float> naturalResources = [];

    // Demographics
    [IgnoreMember] public List<Region> borderingRegions { get; set; } = [];
    [IgnoreMember] public List<Region> connectedRegions { get; set; } = [];
    [IgnoreMember] public List<Region> tradeBorderRegions { get; set; } = [];
    //[IgnoreMember] public List<Region> borderingRegions { get; set; } = [];
    [IgnoreMember] Dictionary<Region, List<Region>> regionPaths = [];

    // Buildings
    //[IgnoreMember] public List<Building> buildings = [];
    [Key(43)] public List<string> buildings = [];
    // References
    [Key(44)] public HashSet<ulong> tradeLinkedRegionIds = [];
    [IgnoreMember] public HashSet<Region> tradeLinkedRegions = [];
    [IgnoreMember] public List<(Region, Region)> tradeCenterPairs = [];
    [IgnoreMember] TradeZone _tradeZone;
    [IgnoreMember] public TradeZone tradeZone
    {
        get
        {
            if (_tradeZone == null && tradeZoneId != null) 
                _tradeZone = ObjectManager.GetTradeZone(tradeZoneId);
            return _tradeZone;
        } 
        set
        {
            tradeZoneId = value?.id;
            _tradeZone = value;
        }         
    }
    [IgnoreMember] Region _tradeLink;
    [IgnoreMember] public Region tradeLink { 
        get
        {
            if (_tradeLink == null && tradeLinkId != null) 
                _tradeLink = ObjectManager.GetRegion(tradeLinkId);
            return _tradeLink;
        } 
        set
        {
            tradeLinkId = value?.id;
            _tradeLink = value;
        } 
    }    
    [IgnoreMember] State _owner;
    [IgnoreMember] public State owner { 
        get
        {
            if (_owner == null && ownerId != null) 
                _owner = ObjectManager.GetState(ownerId);
            return _owner;
        } 
        set
        {
            ownerId = value?.id;
            _owner = value;
        } 
    } 
    [IgnoreMember] State _claimant;
    [IgnoreMember] public State claimant { 
        get
        {
            if (_claimant == null && claimantId != null) 
                _claimant = ObjectManager.GetState(claimantId);
            return _claimant;
        } 
        set
        {
            claimantId = value?.id;
            _claimant = value;
        } 
    } 
    [IgnoreMember] Pop _corePop;
    [IgnoreMember] public Pop corePop { 
        get
        {
            if (_corePop == null && corePopId != null) 
                _corePop = ObjectManager.GetPop(corePopId);
            return _corePop;
        } 
        set
        {
            corePopId = value?.id;
            _corePop = value;
        } 
    } 
    [IgnoreMember] Ocean _ocean;
    [IgnoreMember] public Ocean ocean { 
        get
        {
            if (_ocean == null && oceanId != null) 
                _ocean = ObjectManager.GetOcean(oceanId);
            return _ocean;
        } 
        set
        {
            oceanId = value?.id;
            _ocean = value;
        } 
    } 
    [IgnoreMember] SeaZone _seaZone;
    [IgnoreMember] public SeaZone seaZone { 
        get
        {
            if (_seaZone == null && seaZoneId != null) 
                _seaZone = ObjectManager.GetSeaZone(seaZoneId);
            return _seaZone;
        } 
        set
        {
            seaZoneId = value.id;
            _seaZone = value;
        } 
    } 
    [Key(45)] public bool border { get; set; }
    [Key(46)] public bool frontier { get; set; }
    [IgnoreMember] public float arableLand { get; set; }

    public const int populationDensity = 500;
    [IgnoreMember] public long maxPopulation 
    {
        get
        {
            float techBonus = 1f + (tech.societyLevel/4f);

            int additionalPopulation = (int)((tradeIncome + taxIncome) * arableLand) ;
            int baseMaxPopulation = (int)(populationDensity * arableLand);

            int newMaxPopulation = Mathf.RoundToInt((baseMaxPopulation * techBonus) + additionalPopulation);

            return newMaxPopulation;
        }
    }
    [Key(47)] public Tech tech;
    [IgnoreMember] readonly List<float> tradeWeights = [];
    [IgnoreMember] public bool isSeaZoneCenter
    {
        get
        {
            return seaZone?.center == this;
        }
    }
    [IgnoreMember] public bool isSeaRoute = false;
    public override void PrepareForSave()
    {
        base.PrepareForSave();
        tradeLinkedRegionIds = [..tradeLinkedRegions.Select(r => r.id)];
        //buildingIds = [..buildings.Select(b => b.id)];
        //economy.PrepareForSave();
    }
    public override void LoadFromSave()
    {
        base.LoadFromSave();
        tradeLinkedRegions = [..tradeLinkedRegionIds.Select(r => ObjectManager.GetRegion(r))];
        //buildings = [..buildingIds.Select(AssetManager.GetBuilding)];
        //economy.LoadFromSave();
    }
    public override void AddPop(Pop pop)
    {
        base.AddPop(pop);
        corePop ??= pop;
    }
    public override void RemovePop(Pop pop)
    {
        base.RemovePop(pop);
        if (pop == corePop)
        {
            corePop = null;
        }
        if (pops.Count > 0)
        {
            corePop = pops.ToArray()[0];
        }
    }

    public void AddTile(Tile tile)
    {
        if (tiles.Contains(tile.pos)) return;

        if (tile.regionId != null)
        {
            ObjectManager.GetRegion(tile.regionId).RemoveTile(tile);
        }

        tile.regionId = id;
        tiles.Add(tile.pos);
    }
    public void RemoveTile(Tile tile)
    {
        if (!tiles.Contains(tile.pos)) return;

        tiles.Remove(tile.pos);
        tile.regionId = null;
    }
    public void LoadStats()
    {
        CalcAverages();
        CheckHabitability();
        RemoveInvalidBorders();
    }
    public void InitRegion()
    {
        LoadStats();
        NameRegion();   
        CountNaturalResources();
    }
    public void NameRegion()
    {
        name = NameGenerator.GenerateRegionName(this, simManager.rng);
    }
    void RemoveInvalidBorders()
    {
        foreach (Region border in borderingRegions.ToArray())
        {
            if (!simManager.regionIds.ContainsKey(border.id)){
                RemoveBorder(border);
            }
        }
    }
    public void GetBorderingRegions()
    {
        borderingRegions = [];
        foreach (Vector2I tilePos in tiles)
        {
            Tile tile = simManager.tiles[tilePos.X, tilePos.Y];
            for (int dx = -1; dx < 2; dx++)
            {
                for (int dy = -1; dy < 2; dy++)
                {
                    if ((dx == 0 && dy == 0) || (dx != 0 && dy != 0)) continue;
                    Vector2I nPos = new(Mathf.PosMod(tile.pos.X + dx, SimManager.worldSize.X), tile.pos.Y + dy);
                    
                    if (nPos.Y < 0 || nPos.Y >= SimManager.worldSize.Y)
                    {
                        continue;
                    } 
                    Tile border = simManager.tiles[nPos.X, nPos.Y];
                    Region borderRegion = ObjectManager.GetRegion(border.regionId);
                    
                    if (!borderingRegions.Contains(borderRegion) && borderRegion != this) borderingRegions.Add(borderRegion);   
                    if (!isWater && !coastal) coastal = borderRegion.isWater;                     
                }
            }
        }
    }
    public void GetConnections()
    {
        connectedRegions = [..borderingRegions];
        if (!coastal) return;

        Queue<Region> frontier = new();
        frontier.Enqueue(this);

        HashSet<Region> checkedRegions = [];
        while (frontier.Count > 0)
        {
            Region region = frontier.Dequeue();
            foreach (Region border in region.borderingRegions)
            {
                if (!checkedRegions.Contains(border) && border.ocean == ocean && border.gridPos.WrappedDistanceSquared(gridPos, worldSize) < 144)
                {
                    frontier.Enqueue(border);
                    checkedRegions.Add(border);
                    if (border.coastal && border != this) connectedRegions.Add(border);
                } 
            }
        }
    }
    public void GetTradeBorders()
    {
        if (habitable || isSeaZoneCenter) tradeBorderRegions.AddRange(borderingRegions);
        if (seaZone == null || (!coastal && !isSeaZoneCenter)) return;

        List<SeaZone> checkedZones = [seaZone];
        if (isSeaZoneCenter)
        {
            checkedZones = [..seaZone.borderZones];
        }
        List<Region> path;
        foreach (SeaZone zone in checkedZones)
        {
            path = GetSeaPath(this, zone.center, 100);
            foreach (Region seaRoute in path)
            {
                foreach (Region border in seaRoute.borderingRegions)
                {
                    if (path.Contains(border))
                    {
                        seaRoute.tradeBorderRegions.Add(border);
                        border.isSeaRoute = true;
                    } 
                }
            }            
        }
    }
    public void RemoveBorder(Region region)
    {
        borderingRegions.Remove(region);          
    }
    void CalcAverages()
    {
        landCount = 0;
        int waterCount = 0;
        
        Dictionary<TerrainType, int> terrainTypes = [];
        biomes = [];

        foreach (Vector2I tilePos in tiles)
        {
            Tile tile = simManager.tiles[tilePos.X, tilePos.Y];
            avgTemperature += tile.GetAverageTemp();
            avgRainfall += tile.GetAnnualRainfall();
            avgElevation += tile.elevation;

            for (int month = 0; month < 12; month++)
            {
                avgMonthlyTemps[month] += tile.GetTempForMonth(month);
                avgMonthlyRainfall[month] +=tile.GetRainfallForMonth(month);
            }

            if (!terrainTypes.TryAdd(tile.terrainType, 1))
            {
                terrainTypes[tile.terrainType]++;
            }

            if (!biomes.ContainsKey(tile.biomeId))
            {
                biomes.Add(tile.biomeId, 0);
            }
            biomes[tile.biomeId]++;

            if (tile.IsWater())
            {
                waterCount++;
            }
            if (tile.IsLand())
            {
                landCount++;
                arableLand += tile.arability;
                navigability += tile.navigability;
            }
        }
        isWater = (tiles.Count - waterCount) == 0;

        GetTerrainType(terrainTypes);

        if (!isWater) navigability /= Mathf.Max(landCount, 1);
        else navigability = 1;

        fertility = arableLand/landCount;
        switch (terrainType)
        {
            case TerrainType.MOUNTAINS:
                navigability *= 0.1f;
                fertility *= 0.25f;
                break;
            case TerrainType.HILLS:
                navigability *= 0.25f;
                fertility *= 0.5f;
                break;
            case TerrainType.RIVER:
                fertility += 0.25f;
                break;
        }
        navigability = Mathf.Clamp(navigability, 0, 1);

        avgTemperature /= tiles.Count;
        avgRainfall /= tiles.Count;
        avgElevation /= tiles.Count;
        
        for (int month = 0; month < 12; month++)
        {
            avgMonthlyTemps[month] /= tiles.Count;
            avgMonthlyRainfall[month] /= tiles.Count;
        }
    }
    void GetTerrainType(Dictionary<TerrainType, int> terrainTypes)
    {
        TerrainType largestType = TerrainType.ICE;
        int largestSize = -1;

        foreach (var pair in terrainTypes)
        {
            TerrainType type = pair.Key;
            int size = pair.Value;
            if (!isWater && (type == TerrainType.DEEP_WATER || type == TerrainType.SHALLOW_WATER)) continue;
            if (landCount > 0 && type == TerrainType.ICE) continue;
            if (size > largestSize)
            {
                largestType = type;
            }
        }
        terrainType = largestType;        
    }
    void CheckHabitability()
    {
        habitable = landCount > 0;
    }
    public void CountNaturalResources()
    {
        foreach (Vector2I tilePos in tiles)
        {
            Tile tile = simManager.tiles[tilePos.X, tilePos.Y];
            foreach (NaturalResource resource in tile.GetBiome().naturalResources.Keys)
            {
                float resourceAmount = tile.GetBiome().naturalResources[resource];
                
                if (naturalResources.ContainsKey(resource.id))
                {
                    naturalResources[resource.id] += resourceAmount;
                } else
                {
                    naturalResources[resource.id] = resourceAmount;
                }
            }
        }
    }
    public void RandomStateFormation()
    {
        if (TimeManager.GetMonth(timeManager.ticks) != Mathf.PosMod(id, TimeManager.TicksPerYear)) return;
        if (rng.NextSingle() < Defines.RandomStateFormationChance * (tech.societyLevel + 1) && population > 500)
        {
            ObjectManager.CreateState(this);
            if (owner == null) return;
            // Sets Leader
            ObjectManager.CreateCharacter(NameGenerator.GenerateCharacterName(simManager.rng), NameGenerator.GenerateCharacterName(simManager.rng), TimeManager.YearsToTicks(rng.Next(18, 25)), owner, CharacterRole.LEADER);       
        }
    }
    public void StateBordering()
    {
        border = false;
        frontier = false;
        foreach (Region region in borderingRegions)
        {     
            if (region.owner == null && region.habitable)
            {
                frontier = true;
            }
            if (region.owner != null && region.owner != owner)
            {
                border = true;
            }
        }  
    }


    public void NeutralConquest(Region target)
    {
        bool canColonize = (owner.tech.industryLevel >= 10 || target.pops.Count > 0) && target.habitable;
        bool checks = !target.conquered  && canColonize && target.owner == null;
        if (!checks) return;

        long attackerPower;
        attackerPower = owner.armyPower;

        if (Battle.CalcBattle(target, attackerPower, 10000))
        {
            if (borderingRegions.Contains(target))
            {
                owner.AddRegion(target, true);
                return;
            }
            if (target.pops.Count > 0)
            {
                // Checks if we can aggregate colonies
                foreach (Region adjacency in target.borderingRegions)
                {
                    if (adjacency.owner?.GetOverlord() == owner.GetOverlord())
                    {
                        adjacency.owner.AddRegion(target, true);
                        return;
                    }
                }

                // Establishes Colony
                ObjectManager.CreateState(target);

                string lastName = NameGenerator.GenerateCharacterName(simManager.rng);
                if (owner.GetOverlord().leader != null) lastName = owner.GetOverlord().leader.lastName;

                ObjectManager.CreateCharacter(NameGenerator.GenerateCharacterName(simManager.rng), lastName, TimeManager.YearsToTicks(rng.Next(18, 25)), owner, CharacterRole.LEADER); 
                owner.GetOverlord().AddVassal(target.owner, Sovereignty.COLONY);                
            }
        }
    }

    public void MilitaryConquest(Region target)
    {
        if (rng.NextSingle() > 0.5f) return;

        if (target == null || target.conquered || owner == null || !owner.enemies.Contains(target.owner))
        {
            return;
        }      
        
        State attacker = owner;
        State enemy = target.owner;

        if (Battle.CalcBattle(target, attacker.armyPower, enemy.armyPower))
        {
            if (attacker.IsAlliedToState(target.claimant) && !attacker.enemies.Contains(target.claimant))
            {
                target.claimant.AddRegion(target, false);
                return;
            }
            attacker.AddRegion(target, false);
        }         
    }
    public void CalcBaseWealth()
    {
        baseWealth = population * 0.005f;
        // Industry 10 is 2.5x more productive
        // Industry 20 is 9x more productive
        float industryFactor = 1 + (0.05f * tech.industryLevel) + (0.02f * Mathf.Pow(tech.industryLevel,2));
        industrialWealth = (baseWealth * industryFactor) - baseWealth;

        baseWealth += industrialWealth;
    }
    public void LinkTrade()
    {
        // Default is that we are linked to nobody
        Region selectedLink = null;
        bool highestLocalTradeWeight = true;

        foreach (Region potentialLink in connectedRegions)
        {
            if (potentialLink.tradeWeight >= tradeWeight) highestLocalTradeWeight = false;

            // Links our cell to a cell with higher demand
            if (potentialLink.tradeWeight > tradeWeight)
            {
                // If this potentialLink has a greater trade weight than our current link, link to it
                if (selectedLink == null || potentialLink.tradeWeight > selectedLink.tradeWeight)
                {
                    selectedLink = potentialLink;
                }         
            }
        }

        if (selectedLink != null)
        {
            if (tradeZone?.center == this)
            {
                // If we have a trade zone delete it
                ObjectManager.DeleteTradeZone(tradeZone);
            }            
            if (selectedLink.tradeZone != tradeZone)
            {
                // Join new link's trade zone
                selectedLink.tradeZone?.AddRegion(this);
            }
        } 
        else
        {
            if (highestLocalTradeWeight && (tradeZone == null || tradeZone.center != this))
            {
                // Then create a new tradeZone
                tradeZone = ObjectManager.CreateTradeZone(this);
            }       
        }
        
        // Finally updates our trade link
        SetTradeLink(selectedLink);
    }
    public void SetTradeLink(Region newTradeLink)
    {
        if (tradeLink != null && tradeLink.tradeLinkedRegions.Remove(this))
        {
            Region nextLink = tradeLink.tradeLink;
            while (nextLink != null && nextLink.tradeLinkedRegions.Remove(this))
            {
                nextLink = nextLink.tradeLink;
            }
        }        
        if (newTradeLink != null && newTradeLink.tradeLinkedRegions.Add(this))
        {
            Region nextLink = newTradeLink.tradeLink;
            while (nextLink != null && nextLink.tradeLinkedRegions.Add(this))
            {
                nextLink = nextLink.tradeLink;
            }         
        }        
        tradeLink = newTradeLink;       
    }
    public void GetInvestment()
    {
        if (owner == null)
        {
            taxIncome = 0;
            return;
        } 
        State taxingState = owner.GetOverlord();
        Polity taxingPolity = owner.GetPolity();

        float distributedTaxes = taxingPolity.baseWealth * taxingState.investmentRate;
        if (taxingState.capital == this)
        {
            taxIncome = distributedTaxes * 0.1f;
            return;
        }
        taxIncome = distributedTaxes * 0.9f/taxingPolity.regions.Count;
    }
    public float GetTradeIncome()
    {
        tradeIncome = tradeLinkedRegions.Sum(link => link.baseWealth) * 0.2f;
        return tradeIncome;
    }
    
    // Demand Propagation
    public void GetTradeWeight()
    {
        int depth = 0;
        tradeWeights.Clear();
        float multiplier = 1.0f;
        Region currentRegion = this;

        do
        {
            depth++;
            multiplier -= 1f/Defines.MaxTradeWeightDepth;
            Region nextRegion = currentRegion.tradeLink;

            // If the region is linked
            if (nextRegion != null)
            {
                if (!currentRegion.borderingRegions.Contains(nextRegion))
                {
                    float distance = nextRegion.gridPos.WrappedDistance(currentRegion.gridPos, worldSize);
                    multiplier -= 1f/Defines.MaxTradeWeightDepth * distance;
                } 
                tradeWeights.Add(nextRegion.GetBaseTradeWeight() * multiplier * nextRegion.fertility);
            }
            currentRegion = nextRegion;
        } while (currentRegion != null && depth < Defines.MaxTradeWeightDepth);

        float highestTradeWeight = tradeWeights.Count > 0 ? tradeWeights.Max() : 0;
        tradeWeight = Mathf.RoundToInt(Math.Max(highestTradeWeight, GetBaseTradeWeight()));
    }
    public int GetBaseTradeWeight()
    {
        float fertilityTradeWeight = fertility * 20;
        float populationTradeWeight = population * 0.0005f;

        float zoneSizeTradeWeight = 0;
        if (isTradeZoneCenter && tradeZone != null)
        {
            zoneSizeTradeWeight = tradeZone.GetZoneSize() * 0.5f;
        }

        float politySizeTradeWeight = 0f;
        if (owner != null && owner.capital == this)
        {
            politySizeTradeWeight = owner.regions.Count;
            if (owner.sovereignty == Sovereignty.INDEPENDENT && owner.GetRealm() != null)
            {
                politySizeTradeWeight = owner.GetRealm().GetSize();
            }
        }

        return (int)((fertilityTradeWeight + populationTradeWeight + politySizeTradeWeight + zoneSizeTradeWeight) * fertility);
    } 
    public void EstablishTradeRoutes()
    {
        foreach (var pair in simManager.tradeZoneIds.ToArray())
        {
            Region tradeZoneCenter = pair.Value.center;

            if (!regionPaths.TryGetValue(tradeZoneCenter, out List<Region> path))
            {
                path = GetTradePath(this, tradeZoneCenter, Defines.MaxTradeRouteLength);

                regionPaths[tradeZoneCenter] = path;
                tradeZoneCenter.regionPaths[this] = path;

                foreach (Region tradeRoute in path)
                {
                    tradeRoute.tradeCenterPairs.Add((this, tradeZoneCenter));
                }                
            }

        }
    }
    public void GetRouteIncome()
    {
        foreach ((Region, Region) tradingPairs in tradeCenterPairs.ToArray())
        {
            if (!tradingPairs.Item1.isTradeZoneCenter || !tradingPairs.Item2.isTradeZoneCenter)
            {
                tradeCenterPairs.Remove(tradingPairs);
                continue;
            }
            tradeIncome = Mathf.Max(tradeIncome, Mathf.Min(tradingPairs.Item1.tradeIncome, tradingPairs.Item2.tradeIncome) * 0.5f);
        }
    }
    public void UpdateWealth()
    {
        wealth = baseWealth + taxIncome + tradeIncome;
    }
    public void DistributeWealth()
    {
        foreach (Pop pop in pops)
        {
            pop.wealth = (tradeIncome + taxIncome) * (pop.population / (float)population);
        }
    }
    public bool CanUpdateTrade()
    {
        return linkUpdateCountdown < 0 || pops.Count < 0 || tradeLink == null;
    }

    public void MergePops()
    {
        if (pops.Count < 2)
        {
            return;
        }

        Queue<Pop> popsToCheck = new(pops);
        while (popsToCheck.Count > 0)
        {
            Pop pop = popsToCheck.Dequeue();
            if (pop.population < 1)
            {
                continue;
            }
            foreach (Pop merger in popsToCheck)
            {
                if (Pop.CanPopsMerge(pop, merger))
                {
                    lock (pop)
                    {
                        pop.ChangePopulation(merger.workforce, merger.dependents);
                        pop.wealth += merger.wealth;                        
                    }
                    lock (merger)
                    {
                        merger.ChangePopulation(-merger.workforce, -merger.dependents);
                        merger.wealth -= merger.wealth;                        
                    }
                    break;
                }
            }
        }
    }

    public bool Migrateable(Pop pop = null)
    {
        bool migrateable = true;
        if (fertility <= 0.11f)
        {
            migrateable = false;
        }
        return migrateable && habitable;
    }
    public Region PickRandomConnection(bool mustBeLiveable = false)
    {
        List<Region> regionsChecked = connectedRegions;
        if (mustBeLiveable) regionsChecked = [..connectedRegions.Where(r => r.habitable)];

        if (regionsChecked.Count == 0) return null;
        return regionsChecked.PickRandom();
    }
    public IEnumerable<Pop> GetLinkedPops()
    {
        List<Pop> linkedPops = [..pops];
        
        foreach (Region region in connectedRegions)
        {
            foreach (Pop pop in region.pops.ToArray())
            {
                linkedPops.Add(pop);
            }
        }
        if (owner != null && owner.capital != this) linkedPops.Add(owner.rulingPop);
        if (tradeZone != null) linkedPops.AddRange(tradeZone.center.pops);  

        return linkedPops; 
    }
    public override string GenerateDescription()
    {
        // Region position
        string desc = $"{name} is a region";

        if (population > 0)
        {
            // Region controller
            desc += " under the control of ";
            // Pretty straightforward
            if (owner == null)
            {
                desc += " no established factions.";
            } else
            {
                if (claimant != owner)
                {
                    desc += $"{GenerateUrlText(owner, owner.name)} as occupied territory. ";
                } else
                {
                    desc += $"{GenerateUrlText(owner, owner.name)}. ";
                }
            }
            // If it is the capital add to description
            if (owner != null && owner.capital == this)
            {
                desc += $" It is the capital of the {GenerateUrlText(owner, owner.name)}";
            }             
        }

        // Looks Like 
        // Name is a region under the control of blank. It has a population of blank
        desc += (population > 0) ?
        // If the region is populated
        $" It has a population of {population:#,###0}."
        // Otherwise
        : ". It is uninhabited.";
        // The rest is irrelevant if the region is unpopulated
        if (population == 0)
        {
            return desc;
        }

        return desc;        
    }
    public static List<Region> GetTradePath(Region start, Region target, int maxDist = -1)
    {
        return GetPath(start, target, maxDist, "border", true, true);
    }
    public static List<Region> GetSeaPath(Region start, Region target, int maxDist = -1)
    {
        return GetPath(start, target, maxDist, "border", false, false, true);
    }
    public static List<Region> GetPath(Region start, Region target, int maxDist = -1, string graph = "", bool mustBeHabitable = false, bool mustBeInhabited = false, bool mustBeWater = false)
    {
        PriorityQueue<Region, float> frontier = new();
        Dictionary<Region, float> costSoFar = [];
        Dictionary<Region, Region> cameFrom = [];
        List<Region> path = [];

        frontier.Enqueue(start, 0);
        costSoFar[start] = 0;
        cameFrom[start] = null;


        while (frontier.Count > 0)
        {
            Region current = frontier.Dequeue();

            if (current == target || (maxDist > 0 && Heuristic(start, target) > Mathf.Pow(maxDist, 2)))
            {
                break;
            }

            List<Region> borderArray = graph switch
            {
                "trade" => current.tradeBorderRegions,
                "connection" => current.connectedRegions,
                _ => current.borderingRegions,
            };

            foreach (Region next in borderArray)
            {
                if (next == null || (mustBeInhabited && next.population < 1 && next.habitable) || (mustBeWater && !next.isWater)
                || (mustBeHabitable && !next.habitable))
                {
                    continue;
                }

                float newCost = costSoFar[current] + (1.1f - next.navigability);
                if (!costSoFar.TryGetValue(next, out float value) || newCost < value)
                {
                    costSoFar[next] = newCost;
                    frontier.Enqueue(next, newCost + Heuristic(target, next));
                    cameFrom[next] = current;
                }
            }
        }

        if (cameFrom.ContainsKey(target))
        {
            Region nextInPath = target;
            while (nextInPath != null)
            {
                path.Add(nextInPath);
                nextInPath = cameFrom[nextInPath];
            }            
        }


        return path;
    }

    static float Heuristic(Region source, Region target)
    {
        return source.gridPos.WrappedDistanceSquared(target.gridPos, source.worldSize);
    }
}   
