using Godot;
using Godot.Collections;
using PixelHistory.Objects.States.Base;
using System;

public partial class StateEditor : VBoxContainer
{
    [Export] SimManager simManager;
    [Export] SelectionManager selectionManager;
    Button selectStateButton;
    Button toggleDrawButton;

    Label stateLabel;
    ColorRect stateColor;
    State selectedState = null;

    public override void _Ready()
    {
        selectStateButton = GetNode<Button>("%StateSelectButton");
        stateLabel = GetNode<Label>("StateSelect/StateLabel");
        stateColor = GetNode<ColorRect>("StateSelect/StateLabel/StateColor");

        UpdateDisplay();

        selectStateButton.Pressed += () => {selectionManager.focusEnabled = false;};
        selectionManager.RegionSelected += () =>
        {
            if (selectStateButton.ButtonPressed)
            {
                selectStateButton.ButtonPressed = false;
                selectedState = selectionManager.GetSelectedState();
                selectionManager.focusEnabled = true;
                selectionManager.DeselectRegion();
                
                UpdateDisplay();
            }
        };

        simManager.ObjectDeleted += id =>
        {
            if (id == selectedState?.id)
            {
                selectedState = null;
                UpdateDisplay();
            } 
        };
    }
    public override void _Process(double delta)
    {
        // Rudementiary Drawing
        /*
        if (selectedState != null && selectionManager.pressedRegion != null)
        {
            selectedState.AddRegion(selectionManager.pressedRegion, true);
        }
        */
    }

    void UpdateDisplay()
    {
        if (selectedState != null)
        {
            stateLabel.Text = selectedState.baseName;
            stateColor.Color = selectedState.displayColor;
        } else
        {
            stateLabel.Text = "Unclaimed";
            stateColor.Color = IMapMode.AnarchyColor;
        }
    }
}
