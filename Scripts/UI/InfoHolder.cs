using Godot;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;

[GlobalClass]
public partial class InfoHolder : VBoxContainer
{
	[Export] MapManager mapManager;
	[Export] SelectionManager selectionManager;
	[Export] public EncyclopediaManager encyclopedia;
	[Export] Control editorContainer;

	TabBar focusTabBar;
	Label nameLabel;
	Label typeLabel;
	Button encyclopediaButton;
	Button closeInfoButton;

	public NamedObject selectedObject;
	public Region selectedRegion;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Visible = false;
		focusTabBar = GetNode<TabBar>("TabBar");
		nameLabel = GetNode<Label>("%Name");
		typeLabel = GetNode<Label>("%Type");
		closeInfoButton = GetNode<Button>("%CloseInfoButton");
		encyclopediaButton = GetNode<Button>("%EncyclopediaButton");

		focusTabBar.TabChanged += TabSelected;
		mapManager.mapmodeChanged += OnMapModeChanged;

		encyclopediaButton.Pressed += () =>
		{
			encyclopedia.OpenEncyclopedia();
			
			string idToOpen = selectedObject.GetFullId();
			encyclopedia.OpenTab(idToOpen);
		};

		foreach (Node child in FindChildren("*"))
		{
			if (child is InfoPanelBox infoPanel)
			{
				GD.Print("Hi");
				infoPanel.infoHolder = this;
				infoPanel.mapManager = mapManager;
				infoPanel.selectionManager = selectionManager;
			}
		}

		closeInfoButton.Pressed += () =>
		{
			Visible = false;
		};
		selectionManager.RegionSelected += () =>
		{
			if (!editorContainer.Visible) selectedRegion = selectionManager.SelectedRegion;
			Visible = selectedRegion != null && mapManager.mapMode.CanSelectRegion(selectedRegion);
		};
	}
	public override void _Process(double delta)
	{
		if (selectedObject != null && selectedObject.deleted) selectedObject = null;

		if (Visible) Update();
		else selectedObject = null;
	}
	void Update()
	{
		State selectedState = selectedRegion.owner;
		Alliance selectedAlliance = selectedRegion.owner?.GetOverlord().GetAllianceOfType(AllianceType.ALLIANCE);
		Culture selectedCulture = selectedRegion?.largestCulture;
		focusTabBar.SetTabDisabled(1, selectedRegion == null);
		focusTabBar.SetTabDisabled(2, selectedState == null);
		focusTabBar.SetTabDisabled(3, selectedAlliance == null);
		focusTabBar.SetTabDisabled(4, selectedCulture == null);
		focusTabBar.SetTabDisabled(5, true);

		selectedObject = focusTabBar.CurrentTab switch
		{
			1 => selectedState,
			2 => selectedState?.GetPolity(),
			3 => selectedAlliance,
			4 => selectedCulture,
			5 => selectedRegion?.tradeZone,
			_ => selectedRegion,
		};
		selectedObject ??= selectedRegion;
		
		nameLabel.Text = selectedObject.name;
		typeLabel.Text = selectedObject.GetTypeName();	
		if (selectedObject is State s)
		{
			nameLabel.Text = s.baseName;
		}
		if (selectedObject is Alliance a && a.type == AllianceType.REALM)
		{
			typeLabel.Text = "Realm";
			nameLabel.Text = a.leadState.baseName;
		}
	}
	public void OnMapModeChanged(IMapMode newMapMode)
	{
        focusTabBar.CurrentTab = mapManager.mapMode.Id switch
        {
            "polity" => 1,
            "realm" => 2,
            "alliance" => 3,
            "culture" => 4,
            "trade_zone" => 5,
            _ => 0,
        };
    }
	public void TabSelected(long tab)
	{
		Region selectedRegion = selectionManager.GetSelectedRegion();
		switch (tab)
		{
			case 1:
				mapManager.SetMapMode("polity");
				break;
			case 2:
				mapManager.SetMapMode("realm");
				break;
			case 3:
				mapManager.SetMapMode("alliance");
				break;
			case 4:
				mapManager.SetMapMode("culture");
				break;
			case 5:
				mapManager.SetMapMode("trade_zone");
				break;
		}
		selectionManager.focusRegions = tab == 0;
		selectionManager.SelectRegion(selectedRegion);
	}
}
