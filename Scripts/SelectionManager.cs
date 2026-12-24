using System;
using Godot;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;

[GlobalClass]
public partial class SelectionManager : Node
{
	[Export] PlayerCamera playerCamera;
	[Export] SimManager simManager;
	[Export] MapManager mapManager;
	[Export] public bool selectionEnabled = false;

	Vector2I worldSize;
	Vector2 mousePos;
	public Vector2I hoveredPos;

	public Region hoveredRegion {get; private set;}
	Region selectedRegion = null;
	public Region pressedRegion = null;
	public bool focusRegions = false;
	public bool focusEnabled = true;

    public event Action RegionSelected;  
    public event Action RegionDeselected;  

    public override void _Ready()
    {
		simManager.SimStarted += Init;
	}
	public void Init()
	{
		worldSize = SimManager.worldSize;
		ObjectManager.selectionManager = this;
		selectionEnabled = true;
	}
    public override void _Process(double delta)
    {
		Control hoveredControl = GetViewport().GuiGetHoveredControl();
		bool pressBlocked = hoveredControl != null && hoveredControl.MouseFilter == Control.MouseFilterEnum.Stop;
		
		if (simManager == null) return;

		hoveredPos = simManager.GlobalToTilePos(playerCamera.mousePos);

        if (hoveredPos.X >= 0 && hoveredPos.X < worldSize.X && hoveredPos.Y >= 0 && hoveredPos.Y < worldSize.Y)
        {
            hoveredRegion = ObjectManager.GetRegion(hoveredPos.X, hoveredPos.Y);
        }

		pressedRegion = null;
		if (Input.IsActionPressed("Select") && !pressBlocked)
        {
            pressedRegion = hoveredRegion;
        }
    }
	public void SelectRegion(Region region)
	{
		DeselectRegion();
		if (CanSelectRegion(region))
		{
			selectedRegion = region;
			RegionSelected?.Invoke();
		}
	}
	public void DeselectRegion()
	{
		if (selectedRegion != null) RegionDeselected?.Invoke();
		selectedRegion = null;
	}
	public bool CanSelectRegion(Region region)
	{
		if (region == null || !selectionEnabled) return false;
        return mapManager.mapMode.CanSelectRegion(region);
    }
    public override void _UnhandledInput(InputEvent evnt)
    {
        if (evnt.IsActionReleased("Select") && hoveredRegion != null)
        {
            SelectRegion(hoveredRegion);
        }
    }
	public bool IsRegionSelected()
	{
		return selectedRegion != null;
	}
	public Region GetSelectedRegion()
	{
		return selectedRegion;
	}
	public Culture GetSelectedCulture()
	{
		if (selectedRegion == null) return null;
		return selectedRegion.largestCulture;
	}
	public TradeZone GetSelectedTradeZone()
	{
		if (selectedRegion == null) return null;
		return selectedRegion.tradeZone;
	}
	public State GetSelectedState()
	{
		if (selectedRegion == null) return null;
		return selectedRegion.owner;
	}
	public Polity GetSelectedPolity()
	{
		if (selectedRegion == null || selectedRegion.owner == null) return null;
		return selectedRegion.owner.GetPolity();
	}
	public Alliance GetSelectedAlliance(AllianceType type)
	{
		if (selectedRegion == null || selectedRegion.owner == null) return null;
		return selectedRegion.owner.GetOverlord().GetAllianceOfType(type);
	}
}
