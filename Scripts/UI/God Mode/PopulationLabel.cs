using Godot;
using System;
using System.ComponentModel;

public partial class PopulationLabel : Label
{
    [Export] SimManager simManager;

    public override void _Process(double delta)
    {
        if (simManager != null)
        {
            Text = "World Population: " + simManager.worldPopulation.ToString("#,##0\n");
            Text += "Total Events: " + simManager.historicalEventIds.Count.ToString("#,##0\n");
            Text += "Total Characters: " + simManager.characterIds.Count.ToString("#,##0\n");
            Text += "Populated Regions: " + simManager.populatedRegions.ToString("#,##0\n");
            Text += "Total Pops: " + simManager.popsIds.Count.ToString("#,##0\n");
            Text += "Wars: " + simManager.warIds.Count.ToString("#,##0");
        }
        else
        {
            Text = "";
        }
    }

}
