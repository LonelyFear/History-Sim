using Godot;
using PixelHistory.Objects.States.Base;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;

[GlobalClass]
public partial class EncyclopediaManager : CanvasLayer
{
	[Export] PackedScene infoTabScene;
	//[Export] PackedScene polityTabScene;
	[Export] PackedScene indexTabScene;
	[Export] TimeManager timeManager;
	[Export] GameUI gameUi;
	[Export] PlayerCamera playerCamera;
	[Export] SimManagerHolder simHolder;
	[Export] SelectionManager selectionManager;
	[Export] MapManager mapManager;
	public SimManager simManager;

	TabManager encyclopediaMenu;
	EncyclopediaMainMenu mainMenu;
	Control encyclopediaHolder;
	Button closeEncyclopediaButton;
	Dictionary<ulong, BaseEncyclopediaTab> infoTabs = [];

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        BaseEncyclopediaTab.encyclopediaManager = this;

		simHolder.simStartEvent += OnSimStart;
		encyclopediaMenu.TabClosePressed += CloseTab;
		closeEncyclopediaButton.Pressed += CloseEncyclopedia;
		mainMenu.text.MetaClicked += OnMetaClicked;

		encyclopediaMenu = GetNode<TabManager>("%TabManager");
		mainMenu = GetNode<EncyclopediaMainMenu>("%MainMenu");
		encyclopediaHolder = GetNode<Control>("EncyclopediaHolder");
		closeEncyclopediaButton = GetNode<Button>("%ExitEncyclopediaButton");
    }
	public void OnSimStart()
	{
		simManager = simHolder.simManager;
		simManager.objectDeleted += OnObjectDeleted;
	}
	public void OpenEncyclopedia()
	{
		encyclopediaHolder.Visible = true;
		playerCamera.controlEnabled = false;
		gameUi.forceHide = true;
		timeManager.forcePause = true;
		InitTabs();
	}
	async void InitTabs()
	{
		await timeManager.tickTask;
		foreach (BaseEncyclopediaTab tab in infoTabs.Values)
		{
			tab.InitTab();
		}		
	}
	public void CloseEncyclopedia()
	{
		encyclopediaHolder.Visible = false;
		playerCamera.controlEnabled = true;
		gameUi.forceHide = false;
		timeManager.forcePause = false;
	}
	public void OpenTab(Variant metaData)
	{
		OpenEncyclopedia();

		string meta = metaData.ToString();
		if (meta.Contains("Index"))
        {
			// Opens an index
			OpenIndexTab(NamedObject.GetTypeFromId(meta));
            return;
        }
		OpenTab(meta);
    }
	public void OpenIndexTab(string objectType)
    {
		ulong id = objectType switch
		{
			"stateIndex" => 0,
			"regionIndex" => 1,
			"characterIndex" => 2,
			"warIndex" => 3,
			_ => 9999999
		};
		//GD.Print(objectType);
		// If we already have a tab open for this object switch to it
		if (infoTabs.ContainsKey(id))
		{
			encyclopediaMenu.CurrentTab = infoTabs[id].GetIndex();
			return;
		}
		IndexTab newTab = indexTabScene.Instantiate<IndexTab>();
		newTab.type = objectType;
		newTab.InitTab();
		encyclopediaMenu.OpenTab(newTab);

		infoTabs.Add(id, newTab);
		encyclopediaMenu.CurrentTab = newTab.GetIndex();		
    }
	public void OpenTab(string fullId)
	{
		OpenEncyclopedia();

		ulong id = NamedObject.GetNumFromId(fullId);

		// If we already have a tab open for this object switch to it
		if (infoTabs.ContainsKey(id))
		{
			encyclopediaMenu.CurrentTab = infoTabs[id].GetIndex();
			return;
		}
		
		BaseEncyclopediaTab newTab;
		NamedObject obj = NamedObject.GetNamedObject(fullId);

		newTab = infoTabScene.Instantiate<InfoTab>();
		((InfoTab)newTab).loadedObj = obj;			

		newTab.Name = obj.name;
		newTab.InitTab();

		encyclopediaMenu.OpenTab(newTab);
		infoTabs.Add(id, newTab);

		encyclopediaMenu.CurrentTab = infoTabs[id].GetIndex();
	}
	public void CloseTab(long index)
	{
		if (index == 0)
		{
			return;
		}

		ulong id = infoTabs.Keys.ToArray()[index - 1];

		if (!infoTabs.ContainsKey(id))
		{
			return;
		}
		Control infoTab = infoTabs[id];
		encyclopediaMenu.CloseTab(infoTab);
		//encyclopediaMenu.CurrentTab = Mathf.Max(encyclopediaMenu.CurrentTab - 1, 0);
		infoTabs.Remove(id);
    }
	public void OnObjectDeleted(ulong id)
	{
		if (infoTabs.ContainsKey(id) == false)
		{
			return;
		}
		Control tab = infoTabs[id];
		encyclopediaMenu.CloseTab(tab);
		infoTabs.Remove(id);
    }

    public void OnMetaClicked(Variant meta)
    {
        OpenTab(meta);
    }

	public void OpenMap(NamedObject mapObject)
	{
		CloseEncyclopedia();
		switch (mapObject)
		{
			case State:
				State mapState = (State)mapObject;
				
				if (mapState.sovereignty == Sovereignty.INDEPENDENT) mapManager.SetMapMode("realm");
				else mapManager.SetMapMode("polity");
				
				selectionManager.SelectRegion(mapState.capital);
				break;
			case Alliance:
				Alliance mapAlliance = (Alliance)mapObject;
				
				if (mapAlliance.type == AllianceType.REALM)
				{
					mapManager.SetMapMode("realm");
				} else
				{
					mapManager.SetMapMode("alliance");
				}
				selectionManager.SelectRegion(mapAlliance.leadState.capital);
				break;
		}
	}
}
