using System.ComponentModel;
using Godot;

public partial class ActionPanel : Panel
{
    [Export] public Button encyclopediaButton;
    [Export] EncyclopediaManager encyclopediaManager;
    [Export] PackedScene pauseMenuScene;
    [Export] SimManager simManager;
    PauseMenus pauseMenus;
    Button menuButton;

    Label worldPopulationLabel;
    Label warCountLabel;
    Label stateCountLabel;
    

    public override void _Ready()
    {
        worldPopulationLabel = GetNode<Label>("%WorldPopulationLabel");
        warCountLabel = GetNode<Label>("%WarCountLabel");
        stateCountLabel = GetNode<Label>("%StateCountLabel");
        
        menuButton = GetNode<Button>("%MenuButton");

        encyclopediaButton.Pressed += OnEncyclopediaClick;

        // Connection
        menuButton.Pressed += TogglePauseMenu;
    }
    public override void _Process(double delta)
    {
        if (simManager == null) return;
        
        worldPopulationLabel.Text = $"World Population: {simManager.worldPopulation:#,##0}";
        warCountLabel.Text = $"Wars: {simManager.warIds.Count:#,##0}";
        stateCountLabel.Text = $"States: {simManager.statesIds.Count:#,##0}";
    }
    public void OnEncyclopediaClick()
    {
        encyclopediaManager.OpenEncyclopedia();
    }
    public void TogglePauseMenu()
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
