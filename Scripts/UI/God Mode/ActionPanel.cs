using System;
using Godot;

public partial class ActionPanel : Panel
{
    [Export] EncyclopediaManager encyclopediaManager;
    [Export] PackedScene pauseMenuScene;
    [Export] SimManager simManager;
    [Export] Control editorContainer;
    PauseMenus pauseMenus;
    Button encyclopediaButton;
    Button menuButton;
    Button editorButton;
    Button statisticsButton;

    Label worldPopulationLabel;
    Label warCountLabel;
    Label stateCountLabel;

    public override void _Ready()
    {
        worldPopulationLabel = GetNode<Label>("%WorldPopulationLabel");
        warCountLabel = GetNode<Label>("%WarCountLabel");
        stateCountLabel = GetNode<Label>("%StateCountLabel");
        
        menuButton = GetNode<Button>("%MenuButton");
        editorButton = GetNode<Button>("%EditorButton");
        statisticsButton = GetNode<Button>("%StatisticsButton");
        encyclopediaButton = GetNode<Button>("%EncyclopediaButton");

        // Connection
        encyclopediaButton.Pressed += OnEncyclopediaClick;
        menuButton.Pressed += TogglePauseMenu;
        
        editorButton.Toggled += toggle =>
        {
            editorContainer.Visible = toggle;
        };
        editorContainer.Visible = false;
    }
    public override void _Process(double delta)
    {
        if (simManager == null) return;
        worldPopulationLabel.Text = $"World Population: {simManager.worldPopulation:#,##0}";
        warCountLabel.Text = $"Wars: {simManager.warIds.Count:#,##0}";
        stateCountLabel.Text = $"States: {simManager.statesIds.Count:#,##0}";
    }
    void OnEncyclopediaClick()
    {
        encyclopediaManager.OpenEncyclopedia();
    }
    void TogglePauseMenu()
    {
        if (IsInstanceValid(pauseMenus))
        {
            pauseMenus.ClosePauseMenu();
        } 
        else
        {
            pauseMenus = (PauseMenus)pauseMenuScene.Instantiate();
            GetParent().GetParent().AddChild(pauseMenus);
        }
    }
}
