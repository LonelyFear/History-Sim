using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class InfoTab : BaseEncyclopediaTab
{
	[ExportCategory("Base")]
	[Export] Label objName;
	[Export] Label objType;
	[Export] RichTextLabel objDesc;
	[Export] RichTextLabel objStats;
	[Export] RichTextLabel objHist;
	[ExportCategory("Charts")]
	[Export] HBoxContainer chartsContainer;
	[Export] PieChart cultureChart;
	[Export] RichTextLabel cultureList;
	public NamedObject loadedObj;
	
	public override void _Ready() {
		objDesc.MetaClicked += encyclopediaManager.OpenTab;
		objHist.MetaClicked += encyclopediaManager.OpenTab;
		objStats.MetaClicked += encyclopediaManager.OpenTab;	
		cultureList.MetaClicked += encyclopediaManager.OpenTab;	
	}
	public override void InitTab()
	{
		objName.Text = loadedObj.name;
		objType.Text = loadedObj.GetTypeName();
		objDesc.Text = loadedObj.GenerateDescription();
		objStats.Text = GetStatsText();
		objHist.Text = loadedObj.GenerateHistoryText();

		PopObject popObject = loadedObj as PopObject;

		chartsContainer.Visible = popObject != null && popObject.population > 0 && popObject.GetType() != typeof(Culture);
		if (chartsContainer.Visible)
		{
			// Culture Chart
			cultureChart.Clear();
			cultureList.Text = "";
			float remainingPopulation = popObject.population;
			foreach (var pair in popObject.cultures.OrderByDescending(c => c.Value).Take(5))
			{
				Culture culture = pair.Key;
				float cultureSize = pair.Value;
				float proportion = cultureSize/popObject.population;
				if (proportion < 0.01f) break;

				remainingPopulation -= cultureSize;

				cultureChart.AddElement(culture.name, cultureSize, culture.color);
				cultureList.Text += $"{NamedObject.GenerateUrlText(culture, "■ " + culture.name, culture.color)} - {cultureSize:#,##0} ({proportion:0.#%})\n";
			}
			if (remainingPopulation > 0)
			{
				cultureChart.AddElement("Other", remainingPopulation, new Color("white"));
				cultureList.Text += $"■ Other - {remainingPopulation:#,##0}  ({remainingPopulation/popObject.population:0.#%})\n";
			}
			cultureChart.QueueRedraw();
		}
	}
	
	public string GetStatsText()
	{
		string statsText = "";
		switch (loadedObj)
		{
			case PopObject:
				PopObject popObject = loadedObj as PopObject;
				statsText += $"Population: {popObject.population:#,##0}\n";
				float farmers = 0;
				float labourers = 0;
				float merchants = 0;
				float aristocrats = 0;
				List<Region> regionsCalculated = [];
				if (popObject is Region r) regionsCalculated = [r];
				if (popObject is Polity p) regionsCalculated = [..p.regions];
				
				foreach (Region region in regionsCalculated)
				{
					float lowerClassWeight = 10f * region.baseWealth;
					float merchantWeight = region.tradeIncome;
					float aristocratWeight = region.taxIncome;
					
					float totalWeight = lowerClassWeight + merchantWeight + aristocratWeight + 0.01f;

					float farmerWeight = region.baseWealth - region.industrialWealth;
					float labourerWeight = 2f * region.industrialWealth;

					float totalLowerWeight = farmerWeight + labourerWeight + 0.01f;

					long lowerPopulation = (long)Math.Round(lowerClassWeight/totalWeight * region.population);
					merchants += merchantWeight/totalWeight * region.population;
					aristocrats += aristocratWeight/totalWeight * region.population;

					farmers += farmerWeight/totalLowerWeight * lowerPopulation;
					labourers += labourerWeight/totalLowerWeight * lowerPopulation;
				}
				if (regionsCalculated.Count > 0)
				{
					statsText += $"Farmers: {farmers:#,##0} - ({farmers/(popObject.population + 0.01f):0.#%})\n";
					statsText += $"Workers: {labourers:#,##0} - ({labourers/(popObject.population + 0.01f):0.#%})\n";
					statsText += $"Merchants: {merchants:#,##0} - ({merchants/(popObject.population + 0.01f):0.#%})\n";
					statsText += $"Aristocrats: {aristocrats:#,##0} - ({aristocrats/(popObject.population + 0.01f):0.#%})\n";					
				}
				break;
		}
		return statsText;
	}
}
