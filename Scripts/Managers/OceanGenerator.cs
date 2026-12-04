using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

public class OceanGenerator
{
    public SimManager simManager;
    public const int SeaZonesX = 15;
    public const int SeaZonesY = 10;

    public OceanGenerator(SimManager sim)
    {
        simManager = sim;
    }

    public void GenerateOceans()
    {
        HashSet<Region> oceanRegions = [..simManager.regionIds.Values.Where(r => r.isWater)];

        while (oceanRegions.Count > 0)
        {
            Ocean ocean = new();

            Region seed = oceanRegions.FirstOrDefault();

            oceanRegions.Remove(seed);
            Queue<Region> frontier = new();
            frontier.Enqueue(seed);
            List<Region> thisOcean = [seed];
            List<Region> coastalRegions = [];

            while (frontier.Count > 0)
            {
                Region region = frontier.Dequeue();
                foreach (Region border in region.directBorderRegions)
                {
                    if ((border.isWater || border.coastal) && border.ocean == null)
                    {
                        border.ocean = ocean;
                        
                        if (border.coastal)
                        {
                            coastalRegions.Add(border);
                        } else
                        {
                            thisOcean.Add(border);
                        }
                        

                        frontier.Enqueue(border);
                        thisOcean.Remove(border);
                    }
                }
            }
            ObjectManager.CreateOcean(thisOcean, coastalRegions);
        }
        GD.Print("Ocean Generation Finished");

        // Sea Zones
        Vector2I worldSize = simManager.worldGenerator.WorldSize;

        int tilesPerCellX = Mathf.FloorToInt(worldSize.X/(float)SeaZonesX);
        int tilesPerCellY = Mathf.FloorToInt(worldSize.Y/(float)SeaZonesY);
        Dictionary<Vector2I, Region> seaZoneSeeds = [];

        for (int gx = 0; gx < SeaZonesX; gx++)
        {
            for (int gy = 0; gy < SeaZonesY; gy++)
            {
                Region seed = null;
                int attempts = 10;
                while ((seed == null || !seed.isWater) && attempts > 0)
                {
                    attempts--;
                    Vector2I seedPos = new(gx * tilesPerCellX + simManager.rng.Next(0, tilesPerCellX), gy * tilesPerCellY + simManager.rng.Next(0, tilesPerCellY));
                    seed = ObjectManager.GetRegion(seedPos.X, seedPos.Y);                    
                }

                if (seed != null && seed.isWater)
                {
                    ObjectManager.CreateSeaZone(seed);
                    seaZoneSeeds.Add(new Vector2I(gx, gy), seed);
                } 
            }
        }

        oceanRegions = [..simManager.regionIds.Values.Where(r => r.isWater || r.coastal)];
        //GD.Print(oceanRegions.Count);
        var partitioner = Partitioner.Create(oceanRegions); 
        Parallel.ForEach(partitioner, (region) =>
        {
            Region closestSeed = null;
            float closestDist = float.PositiveInfinity;
            Vector2I gridPos = new(region.centerPos.X/tilesPerCellX, region.centerPos.Y/tilesPerCellY);
            for (int dx = -1; dx < 2; dx++)
            {
                for (int dy = -1; dy < 2; dy++)
                {
                    Vector2I targetGridPos = new(Mathf.PosMod(gridPos.X + dx, SeaZonesX), Mathf.PosMod(gridPos.Y + dy, SeaZonesY));
                    if (seaZoneSeeds.TryGetValue(targetGridPos, out Region zoneSeed))
                    {
                        float dist = region.centerPos.WrappedDistanceSquared(zoneSeed.centerPos, simManager.worldGenerator.WorldSize);
                        if (dist < closestDist)
                        {
                            closestDist = dist;
                            closestSeed = zoneSeed;
                        }                        
                    }
                }
            }
            if (closestSeed != null)
            {
                region.seaZone = closestSeed.seaZone;
                lock (region.seaZone)
                {
                    closestSeed.seaZone.regions.Add(region);
                    if (region.coastal) closestSeed.seaZone.coastalRegions.Add(region);
                } 
            }
        });
        GD.Print("Sea Zone Generation Finished");
    }
}