using Godot;
using PixelHistory.Objects.States.Base;

public partial class StateEditor : EditorTab
{
    Button selectStateButton;
    Button toggleDrawButton;

    Label stateLabel;
    ColorRect stateColor;
    State selectedState = null;

    public override void _Ready()
    {
        base._Ready();

        selectStateButton = GetNode<Button>("%StateSelectButton");
        stateLabel = GetNode<Label>("Margin/ToolContainer/StateSelect/StateLabel");
        stateColor = stateLabel.GetNode<ColorRect>("StateColor");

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
