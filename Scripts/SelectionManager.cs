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
	public bool focusRegions = false;
	public bool focusEnabled = true;

	public Region HoveredRegion {get; private set;}
	public Region SelectedRegion {get; private set;} = null;
	public Region PressedRegion {get; private set;} = null;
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
            HoveredRegion = ObjectManager.GetRegion(hoveredPos.X, hoveredPos.Y);
        }

		PressedRegion = null;
		if (Input.IsActionPressed("Select") && !pressBlocked)
        {
            PressedRegion = HoveredRegion;
        }
    }
	public void SelectRegion(Region region)
	{
		DeselectRegion();
		if (CanSelectRegion(region))
		{
			SelectedRegion = region;
			RegionSelected?.Invoke();
		}
	}
	public void DeselectRegion()
	{
		if (SelectedRegion != null) RegionDeselected?.Invoke();
		SelectedRegion = null;
	}
	public bool CanSelectRegion(Region region)
	{
        return region != null && selectionEnabled;
    }
    public override void _UnhandledInput(InputEvent evnt)
    {
        if (evnt.IsActionReleased("Select") && HoveredRegion != null)
        {
            SelectRegion(HoveredRegion);
        }
    }
	public bool IsRegionSelected()
	{
		return SelectedRegion != null;
	}
	public Region GetSelectedRegion()
	{
		return SelectedRegion;
	}
	public Culture GetSelectedCulture()
	{
		if (SelectedRegion == null) return null;
		return SelectedRegion.largestCulture;
	}
	public TradeZone GetSelectedTradeZone()
	{
		if (SelectedRegion == null) return null;
		return SelectedRegion.tradeZone;
	}
	public State GetSelectedState()
	{
		if (SelectedRegion == null) return null;
		return SelectedRegion.owner;
	}
	public Polity GetSelectedPolity()
	{
		if (SelectedRegion == null || SelectedRegion.owner == null) return null;
		return SelectedRegion.owner.GetPolity();
	}
	public Alliance GetSelectedAlliance(AllianceType type)
	{
		if (SelectedRegion == null || SelectedRegion.owner == null) return null;
		return SelectedRegion.owner.GetOverlord().GetAllianceOfType(type);
	}
}
