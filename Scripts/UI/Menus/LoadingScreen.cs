using Godot;
using System;
using System.Threading.Tasks;

public partial class LoadingScreen : Control
{
    [Export] SimManager simManager;
    [Export] StreamlineRenderer streamlineRenderer;
    Task task = Task.CompletedTask;
    TimeManager time;
    GameUI ui;
    Label splash;
    PlayerCamera camera;

    bool textureGenerated = false;
    bool firstFrameDone = false;
    public string savePath = null;
    TerrainMap map;
    WorldSettings worldSettings;
    WorldGenerator generator = null;
    public override void _Ready()
    {
        map = GetNode<TerrainMap>("/root/Game/TerrainMap");
        time = GetNode<TimeManager>("/root/Game/TimeManager");
        ui = GetNode<GameUI>("/root/Game/UI");
        splash = GetNode<Label>("Splash Text");
        camera = GetNode<PlayerCamera>("/root/Game/PlayerCamera");
        ui.forceHide = true;
        Visible = true;
        GetNode<TextureProgressBar>("ProgressBar").Value = 0;
        AssetManager.LoadAssets();
	}
    public void SetWorldSettings(WorldSettings settings)
    {
        worldSettings = settings;
        LoadSimulation();
    }
    public void LoadWorldSettings()
    {
        // Assigns stats to generator
        generator = new WorldGenerator()
        {
            Seed = worldSettings.worldSeed,
            LargeContinents = worldSettings.largeContinents,
            SmallContinents = worldSettings.smallContinents,
            LandCoverage = worldSettings.landCoverage,
            generateRandomMap = worldSettings.useRandomMap,
            generateRivers = worldSettings.useRivers,
            WorldMult = worldSettings.multiplier       
        };
        simManager.simData.worldName = worldSettings.worldName;      
    }
    async void LoadSimulation()
    {  
        try {
            if (savePath != null && DirAccess.Open(savePath) != null){
                GD.Print("Loading Sim From Save");
                simManager.LoadSimFromFile(savePath);
                generator = WorldGenerator.LoadFromSave(savePath);
            } else {
                GD.Print("Generating New Sim");
                LoadWorldSettings();
            }
            simManager.worldGenerator = generator;
            map.world = generator;      

            if (!generator.WorldExists)
            {
                task = Task.Run(generator.GenerateWorld);
                await task;
            }
            
            textureGenerated = true;
            splash.Text = "Settling World...";
            map.Init();
            map.SetMapImageTexture(generator.GetTerrainImage(TerrainMapMode.HEIGHTMAP_REALISTIC));

            await Task.Run(simManager.BuildSimulation);
            simManager.StartSimulation();       
        } 
        catch (Exception e)
        {
            GD.PushError(e);
        }
        camera.controlEnabled = true;
        ui.forceHide = false;
        QueueFree();
    }
    public override void _Process(double delta)
    {
        if (!task.IsCompleted && generator != null)
        {
            GetNode<TextureProgressBar>("ProgressBar").Value = (int)generator.Stage/10f * 100;
            splash.Text = generator.Stage switch
            {
                WorldGenStage.CONTINENTS => "Forming Continents...",
                WorldGenStage.MEASURING => "Measuring Terrain...",
                WorldGenStage.TECTONICS => "Raising Mountains...",
                WorldGenStage.EROSION => "Eroding Continents...",
                WorldGenStage.WIND => "Blowing Winds...",
                WorldGenStage.TEMPERATURE => "Heating Planet...",
                WorldGenStage.SUMMER_RAINFALL => "Forming Clouds...",
                WorldGenStage.WINTER_RAINFALL => "Snowing Snow...",
                WorldGenStage.BIOMES => "Seeding Biomes...",
                WorldGenStage.RIVERS => "Carving Rivers...",
                _ => "Settling World...",
            };
        }
    }
}
