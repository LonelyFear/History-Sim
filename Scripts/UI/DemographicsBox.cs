using Godot;
using PixelHistory.Objects.States.Base;
using System;

public partial class DemographicsBox : VBoxContainer
{
	[Export] InfoHolder infoHolder;
	[Export] MapManager mapManager;
	[Export] SelectionManager selectionManager;

	[ExportCategory("Labels")]
	Label populationLabel;
	Label foundedLabel;
	Label ageLabel;
	Label strengthLabel;
	Label fertilityLabel;
	Label techLabel;
	public override void _Ready()
	{
		populationLabel = GetNode<Label>("PopulationLabel");
		foundedLabel = GetNode<Label>("FoundLabel");
		ageLabel = GetNode<Label>("AgeLabel");
		strengthLabel = GetNode<Label>("StrengthLabel");
		fertilityLabel = GetNode<Label>("FertilityLabel");
		techLabel = GetNode<Label>("TechLabel");
	}
	public override void _Process(double delta)
	{
		if (infoHolder.selectedObject == null) return;
		populationLabel.Text = "";
		if (infoHolder.selectedObject is PopObject popObject)
		{
			populationLabel.Text = $"Population: {popObject.population:#,##0}";
		}

		foundedLabel.Visible = !(infoHolder.selectedObject is Region);
		ageLabel.Visible = !(infoHolder.selectedObject is Region);

		NamedObject obj = infoHolder.selectedObject;
		if (obj is Alliance a && a.type == AllianceType.REALM)
		{
			obj = a.leadState;
		}

		if (obj != null)
		{

			foundedLabel.Text = $"Founded: Month {TimeManager.GetMonth(obj.tickCreated)} of {TimeManager.GetYear(obj.tickCreated)}";
			int years = TimeManager.GetYear(obj.GetAge());
			int months = TimeManager.GetMonth(obj.GetAge());
			if (obj is State state)
			{
				if (state.tickCreated != state.tickIndependent)
				{
					string term = state.sovereignty == Sovereignty.INDEPENDENT ? "Independent" : "Vassalized";
					foundedLabel.Text += $"\n{term}: Month {TimeManager.GetMonth(state.tickIndependent)} of {TimeManager.GetYear(state.tickIndependent)}";
				}
				years = TimeManager.GetYear(state.GetSovereignAge());
				months = TimeManager.GetMonth(state.GetSovereignAge());
			}
			ageLabel.Text = $"Age: {years} Year{(years == 1 ? "" : "s")}, {months} Month{(months == 1 ? "" : "s")}";			
		}

		strengthLabel.Visible = false;
		if (infoHolder.selectedObject is Polity polity)
		{
			strengthLabel.Visible = true;
			strengthLabel.Text = $"Strength: {polity.armyPower:#,##0}";	
			strengthLabel.Text += $"\nSize: {polity.size:#,##0}/{polity.maxSize:#,##0}";
		}

		fertilityLabel.Visible = false;
		if (infoHolder.selectedObject is Region region)
		{
			fertilityLabel.Visible = true;
			fertilityLabel.Text = $"Fertility: {region.fertility:0%}";
			fertilityLabel.Text += $"\nNavigability: {region.navigability:0%}";
		}
		

		techLabel.Visible = false;
	}
}
