using Godot;
using PixelHistory.Objects.Wars;
using System;

public partial class GlobalOptions : ScrollContainer
{
    [Export] SimManager simManager;
    CheckBox warsCheckbox;
    CheckBox diplomacyCheckbox;
    Button endWarButton;

    public override void _Ready()
    {
        warsCheckbox = GetNode<CheckBox>("%WarsCheckBox");
        diplomacyCheckbox = GetNode<CheckBox>("%DiplomacyCheckBox");
        endWarButton = GetNode<Button>("%EndWarButton");

        warsCheckbox.Pressed += UpdateToggles;
        diplomacyCheckbox.Pressed += UpdateToggles;
        
        VisibilityChanged += () =>
        {
            warsCheckbox.ButtonPressed = simManager.simData.allowWars;
            diplomacyCheckbox.ButtonPressed = simManager.simData.allowAlliances;
        };
        endWarButton.Pressed += () =>
        {
            foreach (War war in simManager.warIds.Values)
            {
                war.EndWar();
            }
        };
    }
    void UpdateToggles()
    {
        simManager.simData.allowWars = warsCheckbox.ButtonPressed;
        simManager.simData.allowAlliances = diplomacyCheckbox.ButtonPressed;
    }
}
