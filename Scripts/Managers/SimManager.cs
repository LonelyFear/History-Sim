using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MessagePack;
using MessagePack.Resolvers;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;
using FileAccess = Godot.FileAccess;
using PixelHistory.Objects.Wars;

public enum RegionStyle
{
    Square,
    Voronoi
}

[MessagePackObject(keyAsPropertyName: true)]
public class SimManager
{
    // Exported 
    [Export] [IgnoreMember] public TileMapLayer reliefs;

    [Export] [IgnoreMember] public TimeManager timeManager;
    
    // Not Exported
    [IgnoreMember] public SimManagerHolder simHolder;
    [IgnoreMember] public Node2D terrainMap;

    // Config
    public string worldName = "";
    public int tick;

    // Population
    public long worldPopulation { get; set; } = 0;
    public long highestPopulation { get; set; } = 0;
    public uint populatedRegions;
    public float maxWealth = 0;
    public float maxTradeWeight = 0;
    public Tech highestTech;
    public Tech averageTech; 
       
    // Region Lists
    [IgnoreMember] public List<Region> habitableRegions = [];
    [IgnoreMember] public List<Region> paintedRegions = [];
    public Tile[,] tiles; 

    // Map
    [IgnoreMember] public static Vector2I worldSize;
    [IgnoreMember] public WorldGenerator worldGenerator;
    [IgnoreMember] public MapManager mapManager;

    // Lists
    // Saved Data
       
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

    [IgnoreMember] public ConcurrentDictionary<ulong, HistoricalEvent> historicalEventIds = [];

    // Misc
    public uint currentPopBatch = 0;
    public ulong currentId = 20;
    [IgnoreMember] public bool simLoadedFromSave = false;

    // Random
    [IgnoreMember] public Random rng = new Random();

    // Events
    public delegate void ObjectDeletedEvent(ulong id);
    [IgnoreMember] public ObjectDeletedEvent objectDeleted;
    
    // Debug info
    [IgnoreMember] public double totalStepTime;

    // Constants
    [IgnoreMember] public static RegionStyle regionStyle = RegionStyle.Square;
    [IgnoreMember] public const int RegionGlobalWidth = 16;

    // Performance
    [IgnoreMember] public Dictionary<string, double> stepPerformanceInfo = new(){
        {"Pops", 0},
        {"Regions", 0},
        {"States", 0},
        {"Misc", 0}
    };
        
    [IgnoreMember] public Dictionary<string, double> popsPerformanceInfo = [];
    [IgnoreMember] public Dictionary<string, double> regionPerformanceInfo = [];
    [IgnoreMember] public Dictionary<string, double> statePerformanceInfo = [];
    [IgnoreMember] public Dictionary<string, double> miscPerformanceInfo = [];
    //[IgnoreMember] public Dictionary<string, double> countedPerformanceInfo = [];
    [IgnoreMember] Stopwatch stepStopwatch = Stopwatch.StartNew();
    [IgnoreMember] Stopwatch processStopwatch = Stopwatch.StartNew();
    [IgnoreMember] public Vector2 terrainMapScale;

    public Vector2I GlobalToTilePos(Vector2 pos)
    {
        return (Vector2I)(pos / (terrainMap.Scale * RegionGlobalWidth));
    }

    public Vector2 TileToGlobalPos(Vector2 regionPos)
    {
        return regionPos * (terrainMap.Scale * RegionGlobalWidth);
    }
    public void SaveSimToFile(string path)
    {
        regionIds.Values.ToList().ForEach(r => r.PrepareForSave());
        statesIds.Values.ToList().ForEach(r => r.PrepareForSave());
        cultureIds.Values.ToList().ForEach(r => r.PrepareForSave());
        allianceIds.Values.ToList().ForEach(r => r.PrepareForSave());
        warIds.Values.ToList().ForEach(r => r.PrepareForSave());
        oceanIds.Values.ToList().ForEach(r => r.PrepareForSave());

        tick = timeManager.ticks;

        var resolver = CompositeResolver.Create(
            [new Vector2IFormatter(), new ColorFormatter()],
            [StandardResolverAllowPrivate.Instance]
        );

        var options = MessagePackSerializerOptions.Standard.WithResolver(resolver).WithCompression(MessagePackCompression.Lz4BlockArray);

        FileAccess simSave = FileAccess.Open($"{path}/sim_data.pxsave", FileAccess.ModeFlags.Write);
        simSave.StoreBuffer(MessagePackSerializer.Serialize(this, options));

        FileAccess regionsSave = FileAccess.Open($"{path}/regions.pxsave", FileAccess.ModeFlags.Write);
        regionsSave.StoreBuffer(MessagePackSerializer.Serialize(regionIds, options));

        FileAccess popsSave = FileAccess.Open($"{path}/pops.pxsave", FileAccess.ModeFlags.Write);
        popsSave.StoreBuffer(MessagePackSerializer.Serialize(popsIds, options));

        FileAccess statesSave = FileAccess.Open($"{path}/states.pxsave", FileAccess.ModeFlags.Write);
        statesSave.StoreBuffer(MessagePackSerializer.Serialize(statesIds, options));

        FileAccess alliancesSave = FileAccess.Open($"{path}/alliances.pxsave", FileAccess.ModeFlags.Write);
        alliancesSave.StoreBuffer(MessagePackSerializer.Serialize(allianceIds, options));

        FileAccess cultureSave = FileAccess.Open($"{path}/cultures.pxsave", FileAccess.ModeFlags.Write);
        cultureSave.StoreBuffer(MessagePackSerializer.Serialize(cultureIds, options));

        FileAccess tradeSave = FileAccess.Open($"{path}/tradeZones.pxsave", FileAccess.ModeFlags.Write);
        tradeSave.StoreBuffer(MessagePackSerializer.Serialize(tradeZoneIds, options));

        FileAccess charactersSave = FileAccess.Open($"{path}/characters.pxsave", FileAccess.ModeFlags.Write);
        charactersSave.StoreBuffer(MessagePackSerializer.Serialize(characterIds, options));

        FileAccess warsSave = FileAccess.Open($"{path}/wars.pxsave", FileAccess.ModeFlags.Write);
        warsSave.StoreBuffer(MessagePackSerializer.Serialize(warIds, options));

        FileAccess oceansSave = FileAccess.Open($"{path}/oceans.pxsave", FileAccess.ModeFlags.Write);
        oceansSave.StoreBuffer(MessagePackSerializer.Serialize(oceanIds, options));

        FileAccess seaZone = FileAccess.Open($"{path}/seaZones.pxsave", FileAccess.ModeFlags.Write);
        seaZone.StoreBuffer(MessagePackSerializer.Serialize(seaZoneIds, options));

        FileAccess eventsSave = FileAccess.Open($"{path}/events.pxsave", FileAccess.ModeFlags.Write);
        eventsSave.StoreBuffer(MessagePackSerializer.Serialize(historicalEventIds, options));

        FileAccess diplomacySave = FileAccess.Open($"{path}/diplomacy.pxsave", FileAccess.ModeFlags.Write);
        eventsSave.StoreBuffer(MessagePackSerializer.Serialize(relationIds, options));
    }
    public static SimManager LoadSimFromFile(string path)
    {
        if (DirAccess.Open(path) == null && DirAccess.Open(path).FileExists(path + "/terrain_data.pxsave") && DirAccess.Open(path).FileExists(path + "/sim_data.pxsave"))
        {
            GD.PushError($"Save at path {path} not found");
            return null;
        }
        var resolver = CompositeResolver.Create(
            [new Vector2IFormatter(), new ColorFormatter()],
            [StandardResolverAllowPrivate.Instance]
        );
        var options = MessagePackSerializerOptions.Standard.WithResolver(resolver).WithCompression(MessagePackCompression.Lz4BlockArray);
        //FileAccess save = FileAccess.Open($"{path}/sim_data.pxsave", FileAccess.ModeFlags.Read);
        SimManager sim = MessagePackSerializer.Deserialize<SimManager>(FileAccess.GetFileAsBytes($"{path}/sim_data.pxsave"), options);

        // Loads Sim Stuffs
        sim.regionIds = MessagePackSerializer.Deserialize<Dictionary<ulong, Region>>(FileAccess.GetFileAsBytes($"{path}/regions.pxsave"), options);
        sim.popsIds = MessagePackSerializer.Deserialize<Dictionary<ulong, Pop>>(FileAccess.GetFileAsBytes($"{path}/pops.pxsave"), options);
        sim.statesIds = MessagePackSerializer.Deserialize<Dictionary<ulong, State>>(FileAccess.GetFileAsBytes($"{path}/states.pxsave"), options);
        sim.allianceIds = MessagePackSerializer.Deserialize<Dictionary<ulong, Alliance>>(FileAccess.GetFileAsBytes($"{path}/alliances.pxsave"), options);
        sim.cultureIds = MessagePackSerializer.Deserialize<Dictionary<ulong, Culture>>(FileAccess.GetFileAsBytes($"{path}/cultures.pxsave"), options);
        sim.tradeZoneIds = MessagePackSerializer.Deserialize<Dictionary<ulong, TradeZone>>(FileAccess.GetFileAsBytes($"{path}/tradeZones.pxsave"), options);
        sim.characterIds = MessagePackSerializer.Deserialize<ConcurrentDictionary<ulong, Character>>(FileAccess.GetFileAsBytes($"{path}/characters.pxsave"), options);
        sim.warIds = MessagePackSerializer.Deserialize<ConcurrentDictionary<ulong, War>>(FileAccess.GetFileAsBytes($"{path}/wars.pxsave"), options);
        sim.oceanIds = MessagePackSerializer.Deserialize<Dictionary<ulong, Ocean>>(FileAccess.GetFileAsBytes($"{path}/oceans.pxsave"), options);
        sim.seaZoneIds = MessagePackSerializer.Deserialize<Dictionary<ulong, SeaZone>>(FileAccess.GetFileAsBytes($"{path}/seaZones.pxsave"), options);
        sim.relationIds = MessagePackSerializer.Deserialize<Dictionary<ulong, DiplomaticRelations>>(FileAccess.GetFileAsBytes($"{path}/diplomacy.pxsave"), options);
        sim.historicalEventIds = MessagePackSerializer.Deserialize<ConcurrentDictionary<ulong, HistoricalEvent>>(FileAccess.GetFileAsBytes($"{path}/events.pxsave"), options);
        sim.simLoadedFromSave = true;
        return sim;
    }

    public void RebuildAfterSave()
    {
        AssignSimManager();
        AssignRandom();
        timeManager.ticks = tick;
        
        regionIds.Values.ToList().ForEach(r =>
        {
            r.LoadFromSave();
            r.LoadStats();
        });
        CalcBorderingRegions();

        statesIds.Values.ToList().ForEach(r => r.LoadFromSave());
        cultureIds.Values.ToList().ForEach(r => r.LoadFromSave());
        allianceIds.Values.ToList().ForEach(r => r.LoadFromSave());
    }
   public void InitTerrainTiles()
    {
        tiles = new Tile[worldSize.X, worldSize.Y];

        for (int x = 0; x < worldSize.X; x++)
        {
            for (int y = 0; y < worldSize.Y; y++)
            {
                Tile newTile = new(worldGenerator.cells[x,y]);
                tiles[x, y] = newTile;
                newTile.pos = new Vector2I(x,y);
                
                // checks for coasts
                for (int dx = -1; dx < 2; dx++)
                {
                    for (int dy = -1; dy < 2; dy++)
                    {
                        if ((dx != 0 && dy != 0) || (dx == 0 && dy == 0) || newTile.coastal || newTile.IsWater())
                        {
                            continue;
                        }
                        if (newTile.GetBiome().type == Defines.BiomeType.WATER)
                        {
                            newTile.coastal = true;
                        }
                    }
                }
            }
        }
    }
    public void CalcBorderingRegions()
    {
        foreach (var pair in regionIds)
        {
            Region region = pair.Value;
            region.GetBorderingRegions();

            foreach (Region r in region.borderingRegions)
            {
                if (r.habitable || region.habitable && !paintedRegions.Contains(region))
                {
                    paintedRegions.Add(region);
                }                
            }         
        }
    }
    void AssignSimManager()
    {
        ObjectManager.simManager = this;
        ObjectManager.timeManager = timeManager;
        ObjectManager.selectionManager = simHolder.selectionManager;

        terrainMapScale = terrainMap.Scale;

        HistoricalEvent.timeManager = timeManager;

        ObjectManager.simManager = this;
        ObjectManager.timeManager = timeManager;

        NamedObject.simManager = this;

        PopObject.timeManager = timeManager;

        Character.sim = this;

        BaseEncyclopediaTab.simManager = this;

        SaveManager.sim = this;
        SaveManager.world = worldGenerator;

        DiplomaticRelations.timeManager = timeManager;

        StateAIManager.timeManager = timeManager;
        StateAIManager.simManager = this;
    }
    public void AssignRandom()
    {
        Pop.rng = rng;
        NamedObject.rng = rng;
    }
    public void OnWorldgenFinished()
    {
        AssignSimManager();
        AssignRandom();
        worldSize = worldGenerator.WorldSize;

        if (simLoadedFromSave)
        {
            RebuildAfterSave();
            
            regionIds.Values.AsParallel().ForAll(region => region.GetNavalBorders());

            timeManager.SetGameSpeed(TimeManager.GameSpeed.PAUSED);
        }
        else
        {
            InitTerrainTiles();

            RegionGenerator regionGen = new(this);
            regionGen.GenerateRegions();

            CalcBorderingRegions();

            OceanGenerator oceanGenerator = new(this);
            oceanGenerator.GenerateOceans();

            regionIds.Values.AsParallel().ForAll(region => region.GetNavalBorders());
        }
        simHolder.InvokeEvent();

        StartSimulation();
    }

    void StartSimulation()
    {
        foreach (Region region in habitableRegions)
        {
            double nodeChance = 0.004;
            //GD.Print(region.Migrateable());
            if (rng.NextDouble() <= nodeChance && region.population == 0 && region.Migrateable())
            {
                
                
                List<Region> seededRegions = [region];
                foreach (Region border in region.borderingRegions)
                {
                    if (border.Migrateable() && border.population == 0 && rng.NextSingle() < 0.5f) seededRegions.Add(border);
                    foreach (Region borderBorder in border.borderingRegions)
                    {
                        if (!seededRegions.Contains(borderBorder) && borderBorder.Migrateable() && borderBorder.population == 0 && rng.NextSingle() < 0.2f) seededRegions.Add(borderBorder);
                    }                    
                }
                float widthProportion = region.centerPos.X / (float)worldSize.X;
                float heightProportion = region.centerPos.Y / (float)worldSize.Y;
                float r = heightProportion;
                float g = 1f - widthProportion;
                float b = (1f - heightProportion) * widthProportion;
                
                Color newCultureColor = new(r,g,b);
                Culture culture = ObjectManager.CreateCulture(newCultureColor);

                foreach (Culture otherCulture in cultureIds.Values)
                {
                    if (otherCulture != culture && otherCulture.GetSimilarity(culture) < Defines.MinCultureDifference)
                    {
                        culture = otherCulture;
                        break;
                    }
                }

                foreach (Region seed in seededRegions)
                {
                    int startingPopulation = rng.Next(600, 1200)/seededRegions.Count;        
                    ObjectManager.CreatePop((int)(startingPopulation * 0.25f), (int)(startingPopulation * 0.75f), seed, new Tech(), culture, "farmer", culture.color);                    
                }
            }
        }
    }
    // Updating pops
    public void UpdatePops()
    {
        Dictionary<string, double> countedPerformanceInfo = [];
        Stopwatch totalTime = Stopwatch.StartNew();

        countedPerformanceInfo["Destroy Time"] = 0; 
        //countedPerformanceInfo["Economy Time"] = 0; 
        //countedPerformanceInfo["Growth Time"] = 0; 
        //countedPerformanceInfo["Migration Time"] = 0; 
        countedPerformanceInfo["Migration-Growth Time"] = 0;
        countedPerformanceInfo["Technology Time"] = 0;

        Stopwatch stopwatch = Stopwatch.StartNew();
        Tech techAvg = new();

        // Deletion and Averages
        foreach (var pair in popsIds.ToArray())
        {
            Pop pop = pair.Value;
            // Deletions
            if (pop.region == null || pop.population <= 1)
            {
                ObjectManager.DestroyPop(pop);
                continue;
            }

            if (pop.tech.GetAdvancement() > highestTech.GetAdvancement())
            {
                highestTech = pop.tech;
            }    
            techAvg = techAvg.AddTech(pop.tech);
        }
        countedPerformanceInfo["Destroy Time"] = stopwatch.Elapsed.TotalMilliseconds;
        stopwatch.Restart();

        // Migration & Growth
        var partitioner = Partitioner.Create(popsIds.ToArray());
        Parallel.ForEach(partitioner, (popsPair) =>
        {
            Pop pop = popsPair.Value;
            pop.politicalPower = pop.CalculatePoliticalPower(); 
              
            if (pop.batchId == Mathf.PosMod(currentPopBatch, TimeManager.TicksPerYear))
            {
                pop.GrowPop();
                pop.Migrate();
            } 
        });
        countedPerformanceInfo["Migration-Growth Time"] = stopwatch.Elapsed.TotalMilliseconds;
        stopwatch.Restart();

        // Technology
        Parallel.ForEach(partitioner, (popsPair) =>
        {
            Pop pop = popsPair.Value;
            if (pop.batchId == Mathf.PosMod(currentPopBatch, TimeManager.TicksPerYear))
            {
                pop.TechnologyUpdate();  
            }           
        });
        countedPerformanceInfo["Technology Time"] = stopwatch.Elapsed.TotalMilliseconds;

        averageTech.fIndustryLevel = techAvg.industryLevel / (float)popsIds.Count;
        averageTech.fMilitaryLevel = techAvg.militaryLevel / (float)popsIds.Count;
        averageTech.fScienceLevel = techAvg.scienceLevel / (float)popsIds.Count;
        averageTech.fSocietyLevel = techAvg.societyLevel / (float)popsIds.Count;
        popsPerformanceInfo = countedPerformanceInfo;
    }
    public void UpdateRegions()
    {
        Dictionary<string, double> countedPerformanceInfo = [];

        float newMaxWealth = 0;
        int newMaxTradeWeight = 0;

        countedPerformanceInfo["Parallel Time"] = 0;
        countedPerformanceInfo["Pop Merging Time"] = 0;
        countedPerformanceInfo["Trade Route Time"] = 0;
        countedPerformanceInfo["Economy Time"] = 0;
        countedPerformanceInfo["State Formation Time"] = 0;
        countedPerformanceInfo["Conquest Time"] = 0;
        countedPerformanceInfo["Border Time"] = 0;
        countedPerformanceInfo["Trade Weight Time"] = 0;
        uint countedPoppedRegions = 0;

        long worldPop = 0;
        long highPop = 0;
        //int regionBatches = 8;
        ulong rStartTime = Time.GetTicksMsec();

        try
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            foreach (Region region in habitableRegions)
            {
                region.UpdateWealth();
            }
            
            var partitioner = Partitioner.Create(habitableRegions);
            Parallel.ForEach(partitioner, (region) =>
            {
                region.conquered = false;
                if (region.pops.Count > 0)
                {
                    region.MergePops();
                    region.CountPopulation();
                    region.DistributeWealth();
                    if (region.corePop != null) region.tech = region.corePop.tech;
                }
                
                if (region.owner != null)
                {
                    region.StateBordering();
                }                

                region.linkUpdateCountdown--;
                region.GetTradeWeight();

                // Tax Income
                region.GetTaxIncome();
                // Base Trade Income
                region.GetTradeIncome();
            });
            countedPerformanceInfo["Parallel Time"] = stopwatch.Elapsed.TotalMilliseconds;
            stopwatch.Restart(); 

            Parallel.ForEach(partitioner, (region) =>
            {
                region.GetRouteIncome();
            }); 
            countedPerformanceInfo["Trade Route Time"] += stopwatch.Elapsed.TotalMilliseconds;
            stopwatch.Restart();        

            foreach (Region region in habitableRegions)
            {
                stopwatch.Restart();
                if (region.pops.Count <= 0) region.linkUpdateCountdown = 0;

                // Economy
                if (region.isTradeZoneCenter) region.EstablishTradeRoutes();
            
                countedPerformanceInfo["Trade Route Time"] += stopwatch.Elapsed.TotalMilliseconds;
                stopwatch.Restart();

                if (region.CanUpdateTrade() && region.pops.Count > 0)
                {
                    region.LinkTrade();
                    region.linkUpdateCountdown = (int)TimeManager.TicksPerYear;
                }
                // Base Wealth
                region.CalcBaseWealth();

                countedPerformanceInfo["Economy Time"] += stopwatch.Elapsed.TotalMilliseconds;
                stopwatch.Restart();

                // States
                region.RandomStateFormation();
                countedPerformanceInfo["State Formation Time"] += stopwatch.Elapsed.TotalMilliseconds;
                stopwatch.Restart();

                if (region.owner != null && !region.conquered)
                {
                    int checks = 10;
                    
                    if (region.frontier)
                    {
                        Region target = region.borderingRegions.PickRandom(rng);
                        while (target.owner != null && checks > 0)
                        {
                            target = region.borderingRegions.PickRandom(rng);
                            checks--;
                        } 
                        region.NeutralConquest(target);
                    }
                    if (region.border)
                    {
                        Region target = region.directBorderRegions.PickRandom(rng);
                        region.MilitaryConquest(target);
                    }
                }  
                countedPerformanceInfo["Conquest Time"] += stopwatch.Elapsed.TotalMilliseconds;  
                // Increments
                stopwatch.Restart();
                lock (this)
                {
                    countedPoppedRegions += 1;
                    worldPop += region.population;
                    highPop = (long)Mathf.Max(highPop, region.population);
                    newMaxWealth = Mathf.Max(newMaxWealth, region.wealth);
                    newMaxTradeWeight = Mathf.Max(region.tradeWeight, newMaxTradeWeight);                    
                }
                countedPerformanceInfo["Trade Weight Time"] += stopwatch.Elapsed.TotalMilliseconds;
            }
            
        }
        catch (Exception e)
        {
            GD.PushError(e);
        }

        maxWealth = newMaxWealth;
        maxTradeWeight = newMaxTradeWeight;

        populatedRegions = countedPoppedRegions;
        worldPopulation = worldPop;
        highestPopulation = highPop;

        regionPerformanceInfo = countedPerformanceInfo;
    }
    public void UpdateTradeZones()
    {
        // TODO
    }
    public void UpdateStates()
    {
        Dictionary<string, double> countedPerformanceInfo = [];
        countedPerformanceInfo["Delete Time"] = 0;
        countedPerformanceInfo["Parallel Time"] = 0;
        countedPerformanceInfo["Ruling Pop Time"] = 0;
        countedPerformanceInfo["Succession Time"] = 0;  
        countedPerformanceInfo["Join Wars Time"] = 0; 
        countedPerformanceInfo["Diplomacy Time"] = 0; 
        countedPerformanceInfo["AI Time"] = 0;
        countedPerformanceInfo["Stats Time"] = 0;

        Stopwatch stopwatch = Stopwatch.StartNew();
        var partitioner = Partitioner.Create(statesIds.Values); 
        foreach (var pair in statesIds.ToArray())
        {
            
            State state = pair.Value;
            if (state.vassals.Count > 0)
            {
                //GD.Print(state.regions.Sum(r => r.pops.Count));
            }
            if (state.rulingPop == null) state.FindNewRulingPop();
            if (state.claims.Count < 1 || state.StateCollapse() || state.rulingPop == null || state.capital == null || state.capital.claimant != state)
            {
                try
                {
                    ObjectManager.DeleteState(state);
                } catch (Exception e)
                {
                    GD.PushError(e);                 
                }
                continue;
            }  
        }        
        countedPerformanceInfo["Delete Time"] += stopwatch.Elapsed.TotalMilliseconds;
        stopwatch.Restart();         

        foreach (var pair in statesIds)
        {
            State state = pair.Value; 
            state.tech = state.rulingPop.tech;
            state.culture = state.rulingPop.culture;

            countedPerformanceInfo["Ruling Pop Time"] += stopwatch.Elapsed.TotalMilliseconds;
            stopwatch.Restart(); 

            state.Capitualate();
            state.UpdateStability();

            if (state.leader == null)
            {
                state.SuccessionUpdate();
            }
            countedPerformanceInfo["Succession Time"] += stopwatch.Elapsed.TotalMilliseconds;
            stopwatch.Restart();  

            state.JoinObligateWars();
            if (Mathf.RoundToInt(Mathf.PosMod(state.id, 12) + 1) == TimeManager.GetMonth(timeManager.ticks)) state.UpdateRelations();  

            countedPerformanceInfo["Join Wars Time"] += stopwatch.Elapsed.TotalMilliseconds;
            stopwatch.Restart();                                   
        }
        stopwatch.Restart(); 
        //UpdateDiplomacy();
        countedPerformanceInfo["Diplomacy Time"] += stopwatch.Elapsed.TotalMilliseconds;
        stopwatch.Restart();
        // Updates
        //  State Ai
        foreach (var pair in statesIds)
        {
            State state = pair.Value;
            StateAIManager.UpdateRelations(state);
        }
        countedPerformanceInfo["AI Time"] = stopwatch.Elapsed.TotalMilliseconds;
        stopwatch.Restart();
        // Counts State Stats
        Parallel.ForEach(partitioner, (state) =>
        {
            state.CountPopulation();
            state.UpdateDisplayColor();
            state.UpdateCapital();
            state.name = NameGenerator.GetStateName(state);
        });

        countedPerformanceInfo["Stats Time"] += stopwatch.Elapsed.TotalMilliseconds;
        stopwatch.Restart();

        statePerformanceInfo = countedPerformanceInfo;
    }
    public void UpdateCultures()
    {
        foreach (var pair in cultureIds)
        {
            Culture culture = pair.Value;

            if (culture.dead)
            {
                ObjectManager.DeleteCulture(culture);
                continue;
            }

            if (culture.pops.Count < 1)
            {
                culture.Die();
                continue;
            }
        }       
    }
    public void UpdateAlliances()
    {
        Partitioner<Alliance> partitioner = Partitioner.Create(allianceIds.Values);
        foreach (var pair in allianceIds)
        {
            Alliance alliance = pair.Value;
            if (alliance.leadState == null) alliance.Die();
            if (alliance.dead) ObjectManager.DeleteAlliance(alliance);
        }
        Parallel.ForEach(partitioner, alliance =>
        {
            alliance.tech = alliance.leadState.tech;
            alliance.CountPopulation();  
        });            
    }
    public void UpdateCharacters()
    {
        foreach (var pair in characterIds)
        {
            Character character = pair.Value;
            // Dead character stuff
            if (character.dead)
            {
                // Deletes characters after 100 years if they are dead
                if (TimeManager.GetYear(timeManager.ticks - character.tickDestroyed) > 100)
                {
                    ObjectManager.DeleteCharacter(character);
                }
                
                continue;
            }

            // Character Death
            // Calculated monthly, characters have a chance to die if they are old enough
            if (TimeManager.GetYear(character.GetAge()) > Character.OldAgeYear && rng.NextSingle() < Character.MonthlyOldAgeDeathChance)
            {
                character.Die();
            }                    
        }      
    }
    public void SimMonth()
    {
        stepStopwatch.Restart();
        processStopwatch.Restart();
        try
        {
            UpdatePops();
            stepPerformanceInfo["Pops"] = processStopwatch.Elapsed.TotalMilliseconds;
            processStopwatch.Restart();

            UpdateRegions();
            stepPerformanceInfo["Regions"] = processStopwatch.Elapsed.TotalMilliseconds;
            processStopwatch.Restart();

            UpdateTradeZones();
            stepPerformanceInfo["Trade Zones"] = processStopwatch.Elapsed.TotalMilliseconds;
            processStopwatch.Restart();

            UpdateStates();
            stepPerformanceInfo["States"] = processStopwatch.Elapsed.TotalMilliseconds;
            processStopwatch.Restart();

            Stopwatch miscStopwatch = Stopwatch.StartNew();
            UpdateCharacters();
            miscPerformanceInfo["Characters"] = miscStopwatch.Elapsed.TotalMilliseconds;
            miscStopwatch.Restart();

            UpdateCultures();
            miscPerformanceInfo["Cultures"] = miscStopwatch.Elapsed.TotalMilliseconds;
            miscStopwatch.Restart();

            UpdateAlliances();
            miscPerformanceInfo["Alliances & States"] = miscStopwatch.Elapsed.TotalMilliseconds;
            miscStopwatch.Restart();

            stepPerformanceInfo["Misc"] = processStopwatch.Elapsed.TotalMilliseconds;
            processStopwatch.Restart();            
        } catch (Exception e)
        {
            GD.PushError(e);
        }
        //stepPerformanceInfo = countedStepPerformanceInfo;
        totalStepTime = stepStopwatch.Elapsed.TotalMilliseconds;
    }
    public void SimYear() {}
}