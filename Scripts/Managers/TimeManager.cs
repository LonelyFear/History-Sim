using System;
using System.Threading.Tasks;
using Godot;

public partial class TimeManager : Node
{
    static readonly string[] months = ["January", "Febuary", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    public const uint MonthsPerTick = 1;
    public const uint TicksPerYear = 12/MonthsPerTick;
    public int ticks = 0;
    public ulong monthStartTime = 0;
    public double tickDelta = 1;
    public SimManager simManager;
    public MapManager mapManager;
    [Export] SimManagerHolder simHolder;
    bool simStart = false;
    //Task tickTask;
    public Task tickTask = Task.CompletedTask;
    double currentTime;
    public GameSpeed gameSpeed = GameSpeed.UNLIMITED;
    GameSpeed lastSpeed = GameSpeed.UNLIMITED;
    public bool forcePause = false;
    double tickStartTime;

    public override void _Ready()
    {
        mapManager = GetNode<MapManager>("%MapManager");
        // Connection
		simHolder.simStartEvent += OnSimStart;
	}

    public void OnSimStart()
    {
        simStart = true;
        simManager = simHolder.simManager;
	}
    public void SetGameSpeed(GameSpeed desiredSpeed)
    {
        lastSpeed = gameSpeed;
        gameSpeed = desiredSpeed;
    }
    public override void _Process(double delta)
    {
        if (!mapManager.initialized) return;

        if (Input.IsActionJustPressed("Pause"))
        {
            if (gameSpeed == GameSpeed.PAUSED)
            {
                SetGameSpeed(lastSpeed);
            } else
            {
                SetGameSpeed(GameSpeed.PAUSED);
            }
        }

        currentTime += delta;

        if (forcePause)
        {
            return;
        }
        
        if (simStart && tickTask.IsCompleted)
        {
            tickTask = UpdateTimeManager();
        } 
    }
    async Task UpdateTimeManager()
    {
        if (currentTime <= GetWaitTime()) return;
        currentTime = 0;
        
        
        await Task.Run(simManager.SimMonth);

        if (Mathf.PosMod(ticks, TicksPerYear) == 0){
            await Task.Run(simManager.SimYear);
        }
        tickDelta = (Time.GetTicksMsec() - tickStartTime) / 1000d;
        tickStartTime = Time.GetTicksMsec(); 
        
        ticks++;
    }

    float GetWaitTime()
    {
        return gameSpeed switch
        {
            GameSpeed.PAUSED => float.MaxValue,
            GameSpeed.ONE_MONTH_PER_SECOND => 1f / MonthsPerTick,
            GameSpeed.SIX_MONTHS_PER_SECOND => 1f / (6/MonthsPerTick),
            GameSpeed.ONE_YEAR_PER_SECOND => 1f / (12/MonthsPerTick),
            GameSpeed.FIVE_YEARS_PER_SECOND => 1f / (60/MonthsPerTick),
            GameSpeed.ONE_DECADE_PER_SECOND => 1f / (120/MonthsPerTick),
            _ => 0,
        };

    }

    public enum GameSpeed{
        PAUSED,
        ONE_MONTH_PER_SECOND,
        SIX_MONTHS_PER_SECOND,
        ONE_YEAR_PER_SECOND,
        FIVE_YEARS_PER_SECOND,
        ONE_DECADE_PER_SECOND,
        UNLIMITED
    }
    public static int GetMonth(int tick){
        return (int)(Mathf.PosMod(tick * MonthsPerTick, 12) + 1);
    }
    public static int GetYear(int tick)
    {
        return (int)(tick / TicksPerYear);
    }
    public static int YearsToTicks(int years)
    {
        return (int)(years * TicksPerYear);
    }
    public static float TicksToYears(int ticks)
    {
        return ticks / (float)TicksPerYear;
    }
    public string GetStringMonth(int tick = 0)
    {
        if (tick == 0)
        {
            tick = ticks;
        }
        return months[GetMonth(tick) - 1];
    }
    public static string GetStringDate(int tick){
        string date = "";
        
        string month = months[GetMonth(tick) - 1];
        string year = GetYear(tick).ToString();
        date = $"{month} of {year}";   

        return date;
    }
}
