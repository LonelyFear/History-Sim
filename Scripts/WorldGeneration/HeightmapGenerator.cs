using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mutex = System.Threading.Mutex;
using Vector2 = System.Numerics.Vector2;
using FileAccess = Godot.FileAccess;
public class HeightmapGenerator
{
    float[,] heightmap;
    const int gridSizeX = 10;
    const int gridSizeY = 10;
    int ppcx;
    int ppcy;
    HeightmapCell[,] tiles;
    List<Plate> plates = [];
    List<VoronoiRegion> continentalRegions = [];
    List<VoronoiRegion> voronoiRegions = [];
    Vector2I heightmapSize;
    const int HeightmapWorldSizeMult = 4;
    const float slopeErosionThreshold = 0.1f;
    float baseSeaLevel;
    
    WorldGenerator world;
    Dictionary<Vector2I, VoronoiRegion> points;
    Curve amplitudeCurve = GD.Load<Curve>("res://Curves/Landforms/AmplitudeCurve.tres");
    Curve erosionStrengthCurve = GD.Load<Curve>("res://Curves/Landforms/ErosionStrengthCurve.tres");
    Curve mountainCurve = GD.Load<Curve>("res://Curves/Landforms/MountainCurve.tres");
    Curve oceanRidgeCurve = GD.Load<Curve>("res://Curves/Landforms/OceanRidgeCurve.tres");

    // Public Variables
    public float landCoverage = 0.4f;
    float shelfDepth = 0.02f;
    
    public int largePlates = 7;
    public int smallPlates = 4;
    public int largeContinents = 4;
    public int smallContinents = 2;

    public void UseEarthHeightmap(WorldGenerator worldAssigned)
    {
        world = worldAssigned;
        heightmapSize = world.WorldSize;
        int[,] map = new int[heightmapSize.X, heightmapSize.Y];
        float pixelPerX = 4320 / (float)heightmapSize.X;
        float pixelPerY = 2160 / (float)heightmapSize.Y;
        world.Stage = WorldGenStage.CONTINENTS;
        int[,] realElevation = ReadBinaryHeightModel("Data/Earth2014.RET2014.5min.geod.bin", 4320, 2160);
        tiles = new HeightmapCell[heightmapSize.X, heightmapSize.Y];

        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                tiles[x,y] = new HeightmapCell()
                {
                    pos = new Vector2I(x,y)
                };
                int px = (int)(x * pixelPerX);
                int py = (int)(y * pixelPerY);
                int flippedPy = (2160 - 1) - py;
                map[x,y] = realElevation[px, flippedPy] - 1;
            }
        }    

        Queue<HeightmapCell> tilesToCheck = new();
        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                for (int dx = -1; dx < 2; dx++)
                {
                    for (int dy = -1; dy < 2; dy++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }
                        Vector2I next = new Vector2I(Mathf.PosMod(x + dx, heightmapSize.X), Mathf.PosMod(y + dy, heightmapSize.Y));
                        if (!tiles[x,y].coastal && map[x,y] > 0 && map[next.X, next.Y] < 0)
                        {
                            tiles[x,y].coastal = true;
                            tiles[x,y].coastDist = 0;
                            tiles[x,y].nearestCoast = tiles[x,y];
                            tilesToCheck.Enqueue(tiles[x,y]);
                        }
                    }
                }
            }
        }  
        GetDists(tilesToCheck, true);
        DeliverHeightData(map);            
    }
    public void DeliverHeightData(int[,] heightData)
    {
        float pixelPerX = heightData.GetLength(0) / (float)world.WorldSize.X;
        float pixelPerY = heightData.GetLength(1) / (float)world.WorldSize.Y;

        for (int x = 0; x < world.WorldSize.X; x++)
        {
            for (int y = 0; y < world.WorldSize.Y; y++)
            {
                int px = (int)(x * pixelPerX);
                int py = (int)(y * pixelPerY);

                world.cells[x,y].elevation = heightData[px,py];
                world.cells[x,y].coastDist = tiles[px,py].coastDist;
            }
        }
    }
    public static int[,] ReadBinaryHeightModel(string path, int width, int height)
    {
        int[,] heightData = new int[width,height];
        FileAccess binaryFile = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                    byte[] bytes = binaryFile.GetBuffer(sizeof(short));
                    
                    bytes = [..bytes.Reverse()];
                    short value = BitConverter.ToInt16(bytes, 0);
                    heightData[x, y] = value;                
            }
        }
        return heightData;
    }
    public void GenerateHeightmap(WorldGenerator worldAssigned)
    {
        world = worldAssigned;
        baseSeaLevel = world.SeaLevel - shelfDepth;

        heightmapSize = WorldGenerator.BaseWorldSize * (int)HeightmapWorldSizeMult;

        smallContinents = world.SmallContinents;
        landCoverage = world.LandCoverage;
        GD.Print(landCoverage);

        int[,] map = new int[heightmapSize.X, heightmapSize.Y];

        heightmap = new float[heightmapSize.X, heightmapSize.Y];

        tiles = new HeightmapCell[heightmapSize.X, heightmapSize.Y];
        GD.Print(heightmapSize);
        points = GeneratePoints();
        GenerateRegions();
        PlaceContinentSeeds();
        world.Stage = WorldGenStage.CONTINENTS;
        GenerateContinents();
        GetDistances();
        world.Stage = WorldGenStage.MEASURING;
        GeneratePlates();
        GetTectonicPressure();
        AdjustHeightMap();
        world.Stage = WorldGenStage.TECTONICS;
        TectonicEffects();

        world.Stage = WorldGenStage.EROSION;
        for (int i = 0; i <= 3; i++)
        {
            ThermalErosion();
        }
        HydraulicErosion(10);
        
        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                int seaLevelElevation = (int)(WorldGenerator.WorldHeight * world.SeaLevel);
                map[x,y] = (int)(heightmap[x,y] * WorldGenerator.WorldHeight) - seaLevelElevation;   
            }
        }
        DeliverHeightData(map);
    }
    public void ThermalErosion()
    {
        float[,] newHeights = new float[heightmapSize.X, heightmapSize.Y];
        int divisions = 1;
        Parallel.For(1, divisions + 1, (i) =>
        {
            for (int x = heightmapSize.X / divisions * (i - 1); x < heightmapSize.X / divisions * i; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    HeightmapCell tile = tiles[x, y];
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            Vector2I testPos = new(Mathf.PosMod(x + dx, heightmapSize.X), Mathf.PosMod(y + dy, heightmapSize.Y));
                            HeightmapCell testTile = tiles[testPos.X, testPos.Y];
                            float slope = heightmap[testPos.X, testPos.Y] - heightmap[x,y];

                            if (Mathf.Abs(slope) > slopeErosionThreshold)
                            {
                                float elevation = heightmap[x,y];
                                float testElevation = heightmap[testPos.X, testPos.Y];

                                heightmap[x,y] = Mathf.Lerp(elevation, testElevation, 0.5f);
                            } else
                            {
                                newHeights[x,y] = heightmap[x,y];
                            }
                        }
                    }
                }
            }
        });
        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                heightmap[x,y] = newHeights[x,y];
            }
        }        
    }
    public void HydraulicErosion(int steps)
    {
        float sedimentCapacityFactor = 4; // Multiplier for how much sediment a droplet can carry
        float minSedimentCapacity = .01f; // Minimum sediment capacity a droplet can have
        // Uses an array to handle mergers later
        List<Droplet>[,] gridDroplets = new List<Droplet>[heightmapSize.X, heightmapSize.Y];

        // Initializes droplet lists
        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                gridDroplets[x,y] = [];
            }
        }

        for (int step = 0; step < steps; step++)
        {
            // Spawns droplets
            // Spawns initial droplets if the step is 1
            int divisions = 1;
            Parallel.For(1, divisions + 1, (i) => 
            {
                for (int x = world.WorldSize.X / divisions * (i - 1); x < world.WorldSize.X / divisions * i; x++)
                {
                    for (int y = 0; y < heightmapSize.Y; y++)
                    {
                        if (gridDroplets[x,y].Count > 0) continue;
                        Droplet droplet = new Droplet()
                        {
                            pos = new Vector2(x + world.rng.NextSingle(), y + world.rng.NextSingle()),
                            size = 0.1f,
                            speed = 1,
                            sediment = 0
                        };
                        if (step == 0)
                        {
                            droplet.size = 1;
                        }
                        gridDroplets[x,y].Add(droplet);
                    }
                }
            });
            // Droplet processing
            divisions = 4;
            Parallel.For(1, divisions + 1, (i) => 
            {
                for (int x = world.WorldSize.X / divisions * (i - 1); x < world.WorldSize.X / divisions * i; x++)
                {
                    for (int y = 0; y < heightmapSize.Y; y++)
                    {
                        if (heightmap[x,y] < baseSeaLevel) continue;
                        Droplet droplet = gridDroplets[x, y][0];

                        float cellOffsetX = droplet.pos.X - x;
                        float cellOffsetY = droplet.pos.Y - y;
                        // Gets latitude for erosion strength modulation
                        float latitudeFactor = Mathf.Abs((y / (float)world.WorldSize.Y) - 0.5f) * 2f;
                        // Strength of erosion at position
                        float erosionStrength = Mathf.Lerp(0.05f, 0.2f, erosionStrengthCurve.Sample(latitudeFactor));
                        // Speed of deposition at position
                        float depositSpeed = 0.1f;

                        // Bilinear interpolates to get the height at droplets position
                        float currentHeight = Utility.BilinearInterpolation(heightmap, droplet.pos.X, droplet.pos.Y);
                        // Gets vector pointing uphill.
                        Vector2 gradient = Utility.GetGradient(heightmap, droplet.pos.X, droplet.pos.Y);

                        // Gets new droplet position going downhill
                        Vector2 newPos = droplet.pos - Vector2.Normalize(gradient);
                        // Wraps new pos
                        newPos = new Vector2(Mathf.PosMod(newPos.X, heightmapSize.X), Mathf.PosMod(newPos.Y, heightmapSize.Y));
                        // Gets height at new position
                        float newHeight = Utility.BilinearInterpolation(heightmap, newPos.X, newPos.Y);
                        // Gets change in height
                        float heightChange = newHeight - currentHeight;
                        // Gets the maximum amount of sediment for our droplet
                        float sedimentLimit = Mathf.Max(-heightChange * droplet.speed * droplet.size * sedimentCapacityFactor, minSedimentCapacity);

                        // If carrying more sediment than capacity, or if flowing uphill:
                        if (droplet.sediment > sedimentLimit || heightChange > 0)
                        {
                            // Gets amount to deposit
                            float amountToDeposit = (heightChange > 0) ? Mathf.Min (heightChange, droplet.sediment) : (droplet.sediment - sedimentLimit) * depositSpeed;
                            droplet.sediment -= amountToDeposit;  

                            // Deposits sediment with bilerp
                            heightmap[x, y] += amountToDeposit * (1 - cellOffsetX) * (1 - cellOffsetY);
                            heightmap[Mathf.PosMod(x + 1, heightmapSize.X), y] += amountToDeposit * cellOffsetX * (1 - cellOffsetY);
                            heightmap[x, Mathf.PosMod(y + 1, heightmapSize.Y)] += amountToDeposit * (1 - cellOffsetX) * cellOffsetY;
                            heightmap[Mathf.PosMod(x + 1, heightmapSize.X), Mathf.PosMod(y + 1, heightmapSize.Y)] += amountToDeposit * cellOffsetX * cellOffsetY;                         
                        } else
                        {
                            // Erode a fraction of the droplet's current carry capacity.
                            float amountToErode = Mathf.Min ((sedimentLimit - droplet.sediment) * erosionStrength, -heightChange);
                            droplet.sediment += amountToErode;
                            // Erodes using bilerp
                            heightmap[x, y] -= amountToErode * (1 - cellOffsetX) * (1 - cellOffsetY);
                            heightmap[Mathf.PosMod(x + 1, heightmapSize.X), y] -= amountToErode * cellOffsetX * (1 - cellOffsetY);
                            heightmap[x, Mathf.PosMod(y + 1, heightmapSize.Y)] -= amountToErode * (1 - cellOffsetX) * cellOffsetY;
                            heightmap[Mathf.PosMod(x + 1, heightmapSize.X), Mathf.PosMod(y + 1, heightmapSize.Y)] -= amountToErode * cellOffsetX * cellOffsetY; 
                        }

                        // Removes droplet from current cell
                        gridDroplets[x,y].Remove(droplet);
                        // Adds droplet to new cell

                        lock (gridDroplets[Mathf.PosMod((int)newPos.X, heightmapSize.X), Mathf.PosMod((int)newPos.Y, heightmapSize.Y)])
                        {
                            gridDroplets[Mathf.PosMod((int)newPos.X, heightmapSize.X), Mathf.PosMod((int)newPos.Y, heightmapSize.Y)].Add(droplet);
                        }
                        
                        droplet.pos = newPos;
                        // Adjusts droplet speed
                        droplet.speed = Mathf.Sqrt (droplet.speed * droplet.speed - heightChange * 4f);
                        // Evaporates droplet
                        droplet.size *= 0.95f;                        
                    }
                }
            });
            // Merges droplets
            divisions = 4;
            Parallel.For(1, divisions + 1, (i) => 
            {
                for (int x = world.WorldSize.X / divisions * (i - 1); x < world.WorldSize.X / divisions * i; x++)
                {
                    for (int y = 0; y < heightmapSize.Y; y++)
                    {
                        int dropletCount = gridDroplets[x,y].Count;
                        if (dropletCount <= 1) continue;

                        Droplet mergedDroplet = new Droplet();

                        foreach (Droplet droplet in gridDroplets[x, y].ToArray())
                        {
                            // Sums up variables
                            mergedDroplet.pos += droplet.pos;
                            mergedDroplet.speed += droplet.speed;
                            mergedDroplet.size += droplet.size;
                            mergedDroplet.sediment += droplet.sediment;

                            // Removes droplet from cell
                            gridDroplets[x, y].Remove(droplet);
                        };

                        // Averages speed and position
                        mergedDroplet.pos /= dropletCount;
                        mergedDroplet.speed /= dropletCount;
                        gridDroplets[x, y].Add(mergedDroplet);
                    }
                }
            });
            GD.Print("Hydraulic Erosion Step " + (step + 1) + " Done!");
        }
    }
    public void TectonicEffects()
    {
        FastNoiseLite widthNoise = new FastNoiseLite(world.rng.Next(-99999, 99999));
        widthNoise.SetFractalType(FastNoiseLite.FractalType.FBm);
        widthNoise.SetFractalOctaves(8);
        widthNoise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        widthNoise.SetFrequency(0.1f);
        FastNoiseLite heightNoise = new FastNoiseLite(world.rng.Next(-99999, 99999));
        heightNoise.SetFractalType(FastNoiseLite.FractalType.FBm);
        heightNoise.SetFractalOctaves(8);
        heightNoise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        heightNoise.SetFrequency(0.1f);
        int divisions = 8;
        Parallel.For(1, divisions + 1, (i) =>
        {
            for (int x = heightmapSize.X / divisions * (i - 1); x < heightmapSize.X / divisions * i; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    float minWidth = 0f;
                    HeightmapCell tile = tiles[x, y];

                    float noiseValue = Mathf.InverseLerp(-1, 1, heightNoise.GetNoise(x, y));
                    float boundaryFactor;
                    HeightmapCell boundary = tile.nearestBoundary;

                    if (boundary == null)
                    {
                        continue;
                    }
                    float widthNoiseValue =  Mathf.InverseLerp(-1, 1, widthNoise.GetNoise(x, y));

                    bool convergent = boundary.pressure > 0;
                    bool boundaryContinental = boundary.region.IsContinental();
                    bool selfContinental = tile.region.IsContinental();
                    
                    if (selfContinental && boundaryContinental)
                    {
                        if (convergent)
                        {
                            // Continental Collisions
                            minWidth = 5f * Mathf.Lerp(0.2f, 1f, widthNoiseValue);
                            boundaryFactor = 1f - (tile.boundaryDist / minWidth);
                            if (tile.boundaryDist <= minWidth)
                            {
                                heightmap[x, y] += 0.5f * mountainCurve.Sample(boundaryFactor) * Mathf.Clamp(boundary.pressure, 0.5f, 1f) * Mathf.Lerp(0.1f, 1f, noiseValue);
                            }                                
                        } 
                        else
                        {
                            // Rift Valleys
                            minWidth = 3f * Mathf.Lerp(0.2f, 1f, widthNoiseValue);
                            boundaryFactor = 1f - (tile.boundaryDist / minWidth);
                            if (tile.boundaryDist <= minWidth)
                            {
                                heightmap[x, y] -= 0.25f * mountainCurve.Sample(boundaryFactor) * Mathf.Clamp(boundary.pressure, 0.5f, 1) * Mathf.Lerp(0.5f, 1f, noiseValue);
                            }                                
                        }
                    } else if (!selfContinental && !boundaryContinental)
                    {
                        float newElevation = 0;
                        // Oceanic Interaction
                        if (!convergent)
                        {
                            // Divergence
                            minWidth = 5f * Mathf.Lerp(0.8f, 1f, widthNoiseValue);
                            boundaryFactor = 1f - (tile.boundaryDist / minWidth);
                            if (tile.boundaryDist <= minWidth)
                            {
                                // Ocean Ridges
                                heightmap[x,y] += 0.4f * oceanRidgeCurve.Sample(boundaryFactor)  * Mathf.Lerp(0.5f, 1f, noiseValue);
                            }
                        } 
                        else
                        {
                            // Convergence
                            minWidth = 5f * Mathf.Lerp(0.2f, 1f, widthNoiseValue);
                            boundaryFactor = 1f - (tile.boundaryDist / minWidth);
                            if (tile.boundaryDist <= minWidth)
                            {
                                // Island Chains
                                heightmap[x,y] += 0.9f * mountainCurve.Sample(boundaryFactor) * Mathf.Clamp(boundary.pressure, 0.5f, 1) * Mathf.Lerp(0.1f, 1f, noiseValue);
                            }                            
                        }     
                        heightmap[x,y] = Mathf.Max(heightmap[x,y], newElevation);                   
                    }
                }
            }
        });       
    }
    public void GetTectonicPressure()
    {
        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                HeightmapCell tile = tiles[x, y];
                if (!tile.fault)
                {
                    continue;
                }
                int otherTiles = 0;
                int density = tile.region.plate.density;

                for (int dx = -10; dx <= 10; dx++)
                {
                    for (int dy = -10; dy <= 10; dy++)
                    {
                        Vector2 testPos = new Vector2(Mathf.PosMod(x + dx, heightmapSize.X), Mathf.PosMod(y + dy, heightmapSize.Y));
                        HeightmapCell next = tiles[(int)testPos.X, (int)testPos.Y];
                        if (next.region.plate != tile.region.plate)
                        {
                            otherTiles++;
                            Vector2 relativeVel = tile.region.plate.dir - next.region.plate.dir;
                            float relativeSpeed = relativeVel.Length();
                            if (relativeVel.Length() * Vector2.Dot(Vector2.Normalize(relativeVel), testPos - new Vector2(x, y)) < 0)
                            {
                                tile.pressure += 1f * relativeSpeed;
                            }
                            else
                            {
                                tile.pressure += -1f * relativeSpeed;
                            }
                            tile.collisionContinental = next.region.IsContinental();
                            
                            int otherDensity = next.region.plate.density;
                            if (!next.region.IsContinental()) {
                                otherDensity += 1000;
                            }
                            tile.sank = density > otherDensity;
                        }
                    }
                }
                tile.pressure /= otherTiles;
                if (tile.pressure >= 1)
                {
                    tile.convergent = true;
                }
            }
        }
    }
    void CreatePlate(float growthChance)
    {
        VoronoiRegion region = voronoiRegions.PickRandom(world.rng);
        while (!region.IsContinental() || region.plate != null)
        {
            region = voronoiRegions.PickRandom(world.rng);
        }
        Plate plate = new Plate()
        {
            plateGrowthChance = growthChance,
            dir = new Vector2(Mathf.Lerp(-1, 1, world.rng.NextSingle()), Mathf.Lerp(-1, 1, world.rng.NextSingle())),
            density = world.rng.Next(0, 100)
        };
        region.plate = plate;
        plates.Add(plate);        
    }

    public void GeneratePlates()
    {
        int nonPlateRegions = voronoiRegions.Count();
        int attempts = 99999;

        // Growth chances
        // Small plates grow slower than big plates.
        for (int i = 0; i < smallPlates; i++)
        {
            CreatePlate(Mathf.Lerp(0.1f, 0.3f, world.rng.NextSingle()));
            nonPlateRegions--;
        }
        for (int i = 0; i < largePlates; i++)
        {
            CreatePlate(Mathf.Lerp(0.75f, 1f, world.rng.NextSingle()));
            nonPlateRegions--;                 
        }

        attempts = 5000;
        // Grows plates
        while (nonPlateRegions > 0 && attempts > 0)
        {
            attempts--;
            foreach (VoronoiRegion region in voronoiRegions)
            {
                if (region.plate == null || region.borderingRegions.Count() < 1)
                {
                    continue;
                }
                VoronoiRegion border = region.borderingRegions.PickRandom(world.rng);
                if (border.plate == null && world.rng.NextSingle() < region.plate.plateGrowthChance)
                {
                    border.plate = region.plate;
                    nonPlateRegions--;
                }
            }
        }
        // Checks if tiles are on a plate border
        int divisions = 8;
        Parallel.For(1, divisions + 1, (i) =>
        {
            for (int x = heightmapSize.X / divisions * (i - 1); x < heightmapSize.X / divisions * i; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    VoronoiRegion region = tiles[x, y].region;
                    Vector2I pos = new Vector2I(x, y);
                    for (int dx = -1; dx < 2; dx++)
                    {
                        for (int dy = -1; dy < 2; dy++)
                        {
                            if ((dx == 0 && dy == 0) || tiles[x, y].fault)
                            {
                                continue;
                            }
                            Vector2I next = new Vector2I(Mathf.PosMod(pos.X + dx, heightmapSize.X), Mathf.PosMod(pos.Y + dy, heightmapSize.Y));
                            VoronoiRegion neighbor = tiles[next.X, next.Y].region;
                            if (neighbor.plate != region.plate)
                            {
                                tiles[x, y].fault = true;
                                region.boundaryTiles.Add(pos);
                            }
                        }
                    }
                }
            }
        });
        // Gets Distance From Nearest Boundary
        Queue<HeightmapCell> tilesToCheck = new();
        foreach (VoronoiRegion region in voronoiRegions)
        {
            foreach (Vector2I boundaryTilePos in region.boundaryTiles)
            {
                HeightmapCell boundaryTile = tiles[boundaryTilePos.X, boundaryTilePos.Y];
                tilesToCheck.Enqueue(boundaryTile);
                boundaryTile.boundaryDist = 0;
                boundaryTile.nearestBoundary = boundaryTile;
            }
        }

        HashSet<HeightmapCell> measuredTiles = new(heightmapSize.X * heightmapSize.Y);

        GetDists(tilesToCheck, false);
    }
    public void GenerateContinents()
    {
        int attempts = 4000;
        int maxContinentalRegions = Mathf.RoundToInt(gridSizeX * gridSizeY * landCoverage);

        while (continentalRegions.Count < Math.Max(maxContinentalRegions, 1) && attempts > 0)
        {
            attempts--;
            foreach (VoronoiRegion region in continentalRegions.ToArray())
            {
                if (region.borderingRegions.Count == 0)
                {
                    continue;
                }
                VoronoiRegion border = region.borderingRegions[world.rng.Next(0, region.borderingRegions.Count)];
                bool borderIsCoastal = false;

                foreach (VoronoiRegion borderBorder in border.borderingRegions)
                {
                    if (borderBorder.IsContinental() && borderBorder.continent != region.continent)
                    {
                        borderIsCoastal = true;
                        break;
                    }
                }

                bool chancePassed = world.rng.NextSingle() < region.continent.growthChance && (!borderIsCoastal || world.rng.NextSingle() < 0.01f);

                if (!border.IsContinental() && continentalRegions.Count < maxContinentalRegions && chancePassed)
                {
                    SetRegionContinental(border, region.continent);                       
                }
            }
        }
    }

    public void AdjustHeightMap()
    {
        FastNoiseLite heightNoise = new FastNoiseLite(world.rng.Next(-99999, 99999));
        heightNoise.SetFractalType(FastNoiseLite.FractalType.FBm);
        heightNoise.SetFractalOctaves(8);
        heightNoise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        heightNoise.SetDomainWarpAmp(3f);
        heightNoise.SetDomainWarpType(FastNoiseLite.DomainWarpType.OpenSimplex2);

        FastNoiseLite erosion = new FastNoiseLite(world.rng.Next(-99999, 99999));
        erosion.SetFractalType(FastNoiseLite.FractalType.Ridged);
        erosion.SetFractalOctaves(8);
        erosion.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        erosion.SetFrequency(0.001f);
        float scale = 4f;

        float maxNoiseValue = float.MinValue;
        float minNoiseValue = float.MaxValue;
        float maxErosionValue= float.MinValue;
        float minErosionValue = float.MaxValue;
        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                float value = heightNoise.GetNoise(x, y);
                float er = erosion.GetNoise(x * scale, y * scale);
                if (value > maxNoiseValue)
                {
                    maxNoiseValue = value;
                }
                if (value < minNoiseValue)
                {
                    minNoiseValue = value;
                }
                if (er > maxErosionValue)
                {
                    maxErosionValue = er;
                }
                if (er < minErosionValue)
                {
                    minErosionValue = er;
                }
            }
        }
        int divisions = 8;
        Parallel.For(1, divisions + 1, (i) =>
        {
            for (int x = heightmapSize.X / divisions * (i - 1); x < heightmapSize.X / divisions * i; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    HeightmapCell cell = tiles[x,y];
                    // Normalizes Noise
                    float noiseValue = Mathf.InverseLerp(minErosionValue, maxErosionValue, erosion.GetNoise(x * scale, y * scale));
                    //noiseValue = 0.5f;
                    float coastMultiplier;
                    if (cell.region.IsContinental())
                    {
                        // The closer land is to sea the flatter it is, modulated by noise
                        coastMultiplier = Mathf.Clamp(tiles[x, y].coastDist / (HeightmapWorldSizeMult * Mathf.Lerp(0, 20f, noiseValue)), 0f, 1f);

                        // Modulates height by distance to the coast
                        heightmap[x, y] = 0.075f * coastMultiplier;
                        // Adds sea level so we are above water
                        heightmap[x, y] += baseSeaLevel;
                    } else
                    {
                        // Undersea Slope to Abyss
                        coastMultiplier = Mathf.Clamp(tiles[x, y].coastDist / (HeightmapWorldSizeMult * Mathf.Lerp(0, 3f, noiseValue)), 0f, 1f);
                        heightmap[x, y] = Mathf.Lerp(0f, baseSeaLevel, 1f - coastMultiplier);
                        //heightmap[x, y] += seaLevel;                     
                    }
                }
            }
        });

        // Initializes our noise
        FastNoiseLite noise = new FastNoiseLite(world.rng.Next(-99999, 99999));
        heightNoise.SetFractalType(FastNoiseLite.FractalType.None);
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        float minNoise = float.MaxValue;
        float maxNoise = float.MinValue;

        Parallel.For(1, divisions + 1, (i) =>
        {
            for (int x = heightmapSize.X / divisions * (i - 1); x < heightmapSize.X / divisions * i; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    HeightmapCell cell = tiles[x,y];
                    // Gets noise that mimics erosion
                    float n = GetSlopeDependentNoise(x, y, noise, 10, 0.007f, 1f, 2.0f, 0.5f);
                    // Normalizes Noise
                    float noiseValue = Mathf.InverseLerp(-1, 1, n);
                    // Maximum and minimum values for debug
                    if (n < minNoise)
                    {
                        minNoise = n;
                    }
                    if (n > maxNoise)
                    {
                        maxNoise = n;
                    }
                    // Adjusts our heightmap
                    if (heightmap[x, y] < baseSeaLevel)
                    {
                        // Below Water
                        heightmap[x, y] += Mathf.Lerp(-0.1f, 0.15f, noiseValue);
                    } else
                    {
                        // Above Water
                        heightmap[x, y] += Mathf.Lerp(-0.02f, 0.1f, noiseValue);
                    }
                }
            }
        });
        GD.Print("Min erosion noise: " + minNoise);
        GD.Print("Max erosion noise: " + maxNoise);
    }
    public float GetSlopeDependentNoise(float x, float y, FastNoiseLite noise, int octaves, float frequency, float amplitude, float lacunarity, float persistence)
    {
        float amp = amplitude;
        float eps = 1f;
        float value = 0f;
        Vector2 p = new(x, y);
        Vector2 d = Vector2.Zero;

        noise.SetFrequency(frequency);
        for (int i = 0; i < octaves; i++)
        {
            float n = Utility.GetWrappedNoise(noise, p.X, p.Y, heightmapSize.X);
            float dx = (Utility.GetWrappedNoise(noise, p.X + eps, p.Y, heightmapSize.X) - Utility.GetWrappedNoise(noise, p.X - eps, p.Y, heightmapSize.X))/(2 * eps);
            float dy = (Utility.GetWrappedNoise(noise, p.X, p.Y + eps, heightmapSize.X) - Utility.GetWrappedNoise(noise, p.X, p.Y - eps, heightmapSize.X))/(2 * eps);
            d += new Vector2(dx, dy);
            //GD.Print(d.Length());
            float w = amplitudeCurve.Sample(d.Length());
            w = Mathf.Clamp(w, 0, 3);
            //GD.Print(w);
            value += amp * n * w;

            p *= lacunarity;
            amp *= persistence;  
        }
        //noise.SetFrequency(frequency);
        return value /= 3f;  
    }


    Dictionary<Vector2I, VoronoiRegion> GeneratePoints()
    {
        ppcx = Mathf.RoundToInt(heightmapSize.X / (float)gridSizeX);
        ppcy = Mathf.RoundToInt(heightmapSize.Y / (float)gridSizeY);
        Dictionary<Vector2I, VoronoiRegion> point = [];
        for (int i = 0; i < gridSizeX; i++) {
            for (int j = 0; j < gridSizeY; j++)
            {
                VoronoiRegion region = new VoronoiRegion
                {
                    color = new Color(world.rng.NextSingle(), world.rng.NextSingle(), world.rng.NextSingle()),
                    seed = new Vector2I(i * ppcx + world.rng.Next(0, ppcx), j * ppcy + world.rng.Next(0, ppcy))
                };
                point.Add(new Vector2I(i, j), region);
                voronoiRegions.Add(region);
            }
        }
        return point;
    }

    
    public void PlaceContinentSeeds()
    {
        int addedLand = 0;
        int attempts = 200;
        while (addedLand < largeContinents && attempts > 0)
        {
            attempts--;
            VoronoiRegion region = voronoiRegions[world.rng.Next(0, voronoiRegions.Count)];
            if (TrySetRegionContinental(region, continentalRegions))
            {
                addedLand += 1;
                SetRegionContinental(region, new TerrainContinent()
                {
                    color = new Color(world.rng.NextSingle(), world.rng.NextSingle(), world.rng.NextSingle()),
                    growthChance = Mathf.Lerp(0.1f,0.3f, world.rng.NextSingle())
                });  
            }
        }  

        addedLand = 0;
        attempts = 200;
        while (addedLand < smallContinents && attempts > 0)
        {
            attempts--;
            VoronoiRegion region = voronoiRegions[world.rng.Next(0, voronoiRegions.Count)];
            if (TrySetRegionContinental(region, continentalRegions))
            {
                addedLand += 1;
                SetRegionContinental(region, new TerrainContinent()
                {
                    color = new Color(world.rng.NextSingle(), world.rng.NextSingle(), world.rng.NextSingle()),
                    growthChance = Mathf.Lerp(0.1f,0.3f, world.rng.NextSingle())
                });  
            }
        }    
    }
    bool TrySetRegionContinental(VoronoiRegion region, List<VoronoiRegion> continentSeeds)
    {
        if (region.IsContinental())
        {
            return false;
        }
        foreach (VoronoiRegion otherSeed in continentSeeds)
        {
            if (Utility.WrappedDistance(region.seed, otherSeed.seed, heightmapSize) < heightmapSize.X / 6f)
            {
                return false;
            }
        }
        return true;     
    }
    public void GenerateRegions()
    {
        // Assigns tiles to their region
        FastNoiseLite xNoise = new FastNoiseLite(world.rng.Next());
        xNoise.SetFractalType(FastNoiseLite.FractalType.FBm);
        xNoise.SetFractalOctaves(8);
        xNoise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);

        FastNoiseLite yNoise = new FastNoiseLite(world.rng.Next());
        yNoise.SetFractalType(FastNoiseLite.FractalType.FBm);
        yNoise.SetFractalOctaves(8);
        yNoise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        GD.Print(new Vector2I(-3, 2).WrappedMidpoint(new Vector2I(5, 2), heightmapSize));

        int divisions = 8;
        Parallel.For(1, divisions + 1, (parallelIterator) =>
        {
            for (int x = heightmapSize.X / divisions * (parallelIterator - 1); x < heightmapSize.X / divisions * parallelIterator; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {

                    HeightmapCell tile = new HeightmapCell();
                    // Domain warping
                    int fx = (int)Mathf.PosMod(x + (xNoise.GetWrappedNoise(x, y, heightmapSize.X) * 40), heightmapSize.X);
                    int fy = (int)Mathf.PosMod(y + (yNoise.GetWrappedNoise(x, y, heightmapSize.Y) * 40), heightmapSize.Y);

                    Vector2I pos = new Vector2I(fx, fy);
                    VoronoiRegion region = null;
                    // Loops through the points
                    int gx = fx / ppcx;
                    int gy = fy / ppcy;

                    PriorityQueue<VoronoiRegion, float> distances = new PriorityQueue<VoronoiRegion, float>();
                    for (int i = -1; i < 2; i++)
                    {
                        for (int j = -1; j < 2; j++)
                        {
                            int gridX = Mathf.PosMod(gx - i, gridSizeX);
                            int gridY = Mathf.PosMod(gy - j, gridSizeY);
                            float dist = pos.WrappedDistanceSquared(points[new Vector2I(gridX, gridY)].seed, heightmapSize);
                            distances.Enqueue(points[new Vector2I(gridX, gridY)], dist);
                        }
                    }
                    region = distances.Dequeue();
                    lock (tiles)
                    {
                        tiles[x, y] = tile;
                    }
                    tile.pos = new Vector2I(x,y);                    
                    region.AddCell(tile);
                }
            }
        });

        // Makes sure regions are connected 
        List<(VoronoiRegion, List<Vector2I>)> enclaves = [];
        foreach (VoronoiRegion region in voronoiRegions)
        {
            HashSet<Vector2I> remainingCells;
            lock (region.cells)
            {
                remainingCells = [.. region.cells.ToArray()];
            }
            
            Queue<Vector2I> cellsToEvaluate = new();
            cellsToEvaluate.Enqueue(region.seed);
            while (cellsToEvaluate.Count > 0)
            {
                Vector2I pos = cellsToEvaluate.Dequeue();
                for (int dx = -1; dx < 2; dx++)
                {
                    for (int dy = -1; dy < 2; dy++)
                    {
                        if ((dx == 0 && dy == 0) || (dx != 0 && dy != 0))
                        {
                            continue;
                        }
                        Vector2I next = new Vector2I(Mathf.PosMod(pos.X + dx, heightmapSize.X), Mathf.PosMod(pos.Y + dy, heightmapSize.Y));
                        if (remainingCells.Contains(next))
                        {
                            cellsToEvaluate.Enqueue(next);
                            remainingCells.Remove(next);
                        }
                    }
                }
            }
            Dictionary<VoronoiRegion, int> potenitalMergers = [];
            // Removes Disconnected
            foreach (Vector2I pos in remainingCells)
            {
                HeightmapCell cell = tiles[pos.X, pos.Y];

                lock (cell.region)
                {
                    cell.region.cells.Remove(pos); 
                    cell.region = null;                  
                }                
            }               
        }

        // Grows regions into enclaves
        Queue<HeightmapCell> cellsJoined = new Queue<HeightmapCell>();

        for (int x = 0; x < heightmapSize.X; x++)
        {
            for (int y = 0; y < heightmapSize.Y; y++)
            {
                if (tiles[x,y].region != null)
                {
                    cellsJoined.Enqueue(tiles[x,y]);
                }
            }
        }

        // Fills in gaps from enclaves
        while (cellsJoined.Count > 0)
        {
            HeightmapCell cell = cellsJoined.Dequeue();
            for (int dx = -1; dx < 2; dx++)
            {
                for (int dy = -1; dy < 2; dy++)
                {
                    if ((dx == 0 && dy == 0) || (dx != 0 && dy != 0))
                    {
                        continue;
                    }
                    Vector2I next = new Vector2I(Mathf.PosMod(cell.pos.X + dx, heightmapSize.X), Mathf.PosMod(cell.pos.Y + dy, heightmapSize.Y));
                    HeightmapCell nextCell = tiles[next.X, next.Y];
                    if (nextCell.region == null)
                    {
                        cell.region.AddCell(nextCell);
                        cellsJoined.Enqueue(nextCell);
                    }
                }
            }            
        }

        Parallel.For(1, divisions + 1, (parallelIterator) =>
        {
            // Gets Region Borders
            for (int x = heightmapSize.X / divisions * (parallelIterator - 1); x < heightmapSize.X / divisions * parallelIterator; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    VoronoiRegion region = tiles[x, y].region;
                    Vector2I pos = new Vector2I(x, y);
                    for (int dx = -1; dx < 2; dx++)
                    {
                        for (int dy = -1; dy < 2; dy++)
                        {
                            if (dx == 0 && dy == 0)
                            {
                                continue;
                            }
                            Vector2I next = new Vector2I(Mathf.PosMod(pos.X + dx, heightmapSize.X), Mathf.PosMod(pos.Y + dy, heightmapSize.Y));
                            VoronoiRegion neighbor = tiles[next.X, next.Y].region;
                            if (neighbor != region)
                            {
                                tiles[x, y].border = true;
                                lock (region)
                                {
                                    if (!region.borderingRegions.Contains(neighbor))
                                    {
                                        region.borderingRegions.Add(neighbor);
                                    }
                                    if (!region.edges.Contains(pos))
                                    {
                                        region.edges.Add(pos);
                                    }                                
                                }
                            }

                        }
                    }
                }
            } 
        });
    }

    void GetDistances()
    {
        ulong startTime = Time.GetTicksMsec();
        int divisions = 8;
        Parallel.For(1, divisions + 1, (i) =>
        {
            for (int x = heightmapSize.X / divisions * (i - 1); x < heightmapSize.X / divisions * i; x++)
            {
                for (int y = 0; y < heightmapSize.Y; y++)
                {
                    VoronoiRegion region = tiles[x, y].region;
                    Vector2I pos = new(x, y);
                    for (int dx = -1; dx < 2; dx++)
                    {
                        for (int dy = -1; dy < 2; dy++)
                        {
                            if (dx == 0 && dy == 0)
                            {
                                continue;
                            }
                            Vector2I next = new Vector2I(Mathf.PosMod(pos.X + dx, heightmapSize.X), Mathf.PosMod(pos.Y + dy, heightmapSize.Y));
                            VoronoiRegion neighbor = tiles[next.X, next.Y].region;
                            if (neighbor != region)
                            {
                                tiles[x, y].border = true;
                                if (!region.borderingRegions.Contains(neighbor))
                                {
                                    region.borderingRegions.Add(neighbor);
                                }
                                if (region.IsContinental() != neighbor.IsContinental() && !region.coastalTiles.Contains(pos))
                                {
                                    region.coastal = true;
                                    tiles[x, y].coastal = true;
                                    region.coastalTiles.Add(pos);                                
                                }
                            }

                        }
                    }
                }
            }
        });
        GD.Print("  Neighbor Time " + ((Time.GetTicksMsec() - startTime) / 1000f).ToString("0.0s"));
        startTime = Time.GetTicksMsec();
        Queue<HeightmapCell> tilesToCheck = new();
        foreach (VoronoiRegion region in voronoiRegions)
        {
            foreach (Vector2I coastalTilePos in region.coastalTiles)
            {
                HeightmapCell coastalTile = tiles[coastalTilePos.X, coastalTilePos.Y];
                tilesToCheck.Enqueue(coastalTile);
                coastalTile.coastDist = 0;
                coastalTile.nearestCoast = coastalTile;
            }
        }
        GetDists(tilesToCheck, true);
        GD.Print("  Coast Dist Time " + ((Time.GetTicksMsec() - startTime) / 1000f).ToString("0.0s")); 
    }
    void GetDists(Queue<HeightmapCell> tilesToCheck, bool coast)
    {
        HashSet<HeightmapCell> measuredTiles = new(heightmapSize.X * heightmapSize.Y);

        while (tilesToCheck.Count > 0)
        {
            HeightmapCell currentTile = tilesToCheck.Dequeue();
            for (int dx = -1; dx < 2; dx++)
            {
                for (int dy = -1; dy < 2; dy++)
                {
                    if ((dx == 0 && dy == 0) || (dx != 0 && dy != 0))
                    {
                        continue;
                    }
                    Vector2I next = new(Mathf.PosMod(currentTile.pos.X + dx, heightmapSize.X), Mathf.PosMod(currentTile.pos.Y + dy, heightmapSize.Y));
                    HeightmapCell neighbor = tiles[next.X, next.Y];  
                    if (((coast && !neighbor.coastal) || (!coast && !neighbor.fault)) && !measuredTiles.Contains(neighbor))
                    {
                        float additionalDistance = 1;
                        measuredTiles.Add(neighbor);
                        if (coast)
                        {
                            neighbor.nearestCoast = currentTile.nearestCoast;
                            neighbor.coastDist = currentTile.coastDist + additionalDistance;                            
                        } else
                        {
                            neighbor.nearestBoundary = currentTile.nearestBoundary;
                            neighbor.boundaryDist = currentTile.boundaryDist + additionalDistance;
                        }
                        tilesToCheck.Enqueue(neighbor);

                        
                    }                                   
                }
            }
        }        
    }

    void SetRegionContinental(VoronoiRegion region, TerrainContinent continent) {

        if (!continentalRegions.Contains(region))
        {
            region.continent = continent;
            continentalRegions.Add(region);
        }
    }
}
public class VoronoiRegion
{

    public Color color;
    public Vector2I seed;
    public TerrainContinent continent = null;
    public bool coastal = false;
    public Plate plate;
    public List<Vector2I> cells = [];
    public List<Vector2I> coastalTiles = [];
    public List<Vector2I> boundaryTiles = [];
    public List<VoronoiRegion> borderingRegions = [];
    public List<Vector2I> edges = [];
    //public Dictionary<VoronoiRegion, Vector2I> edges = Dictionary<VoronoiRegion, Vector2I>();
    public bool IsContinental()
    {
        return continent != null;
    }
    public void AddCell(HeightmapCell cell)
    {
        if (cell.region != null)
        {
            lock (cell.region)
            {        
                cell.region.cells.Remove(cell.pos);
                lock (cell)
                {
                    cell.region = null;  
                }                    
            }            
        }

        cell.region = this;   
        lock (cells)
        {
            cells.Add(cell.pos);
        }     
    }
}
public class TerrainContinent
{
    public Color color;
    public float growthChance = 0.0f;

}
public class Droplet
{
    public Vector2 pos;
    public float size;
    public float speed;
    public float sediment;
}
public class HeightmapCell
{
    public Vector2I pos;
    public VoronoiRegion region;
    public float coastDist = Mathf.Inf;
    public float boundaryDist = Mathf.Inf;
    public HeightmapCell nearestBoundary = null;
    public HeightmapCell nearestCoast = null;
    public Dictionary<Vector2I, float> edgeDistancesSquared = [];
    public float pressure = 0f;
    public bool collisionContinental = false;
    public bool convergent;
    public bool coastal;
    public bool border;
    public bool fault;
    public bool sank = false;
    public bool offshore;
}

public class Plate
{
    public List<VoronoiRegion> regions;
    public Vector2 dir;
    public List<HeightmapCell> cells;
    public int density;
    public float plateGrowthChance = 0.0f;
}
