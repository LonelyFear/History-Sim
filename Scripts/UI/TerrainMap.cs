using Godot;
using System;

public partial class TerrainMap : Node2D
{
    public Sprite2D terrainMap;
    public WorldGenerator world;
    [Export] bool switchMap;
    [Export] SimManager simManager;
    bool isBiomeMap = false;
    public override void _Ready()
    {
        terrainMap = GetNode<Sprite2D>("Terrain Map");
        simManager.SimStarted += () => {world = simManager.worldGenerator;};
    }
    public void Init()
    {
        Scale = new Vector2(1, 1) * 80f / world.WorldSize.X;
    }

    public void SetMapImageTexture(Image newTexture)
    {
        terrainMap.Texture = ImageTexture.CreateFromImage(newTexture);
    }
}
