using Godot;

public static class Defines
{
    public enum GoodsType
    {
        NONE,
        FOOD,
        TOOLS,
        LUXURY,
        WEAPONS,
    }
    public enum BiomeType
    {
        ICE,
        WATER,
        LAND
    }

    public enum BuildingTechScale
    {
        NONE,
        SOCIETY,
        MILITARY,
        SCIENCE,
        AVERAGE
    }

    public enum BuildingType
    {
        INDUSTRY,
        CIVIL,
        MILITARY,
        GOVERNMENT
    }
    // Wars
    public const int TruceLengthYears = 10;
    public const float CivilWarStabilityGain = 0.3f;
    public const int MinVassalizationSize = 2;

    // Tech
    public const float RedTechSeedChance = 0.008f;
    public const float BlueTechSeedChance = 0.001f;
    public const float RedTechBonus = 0.0002f;
    public const float IndTechSeedChance = 0.005f;
    public const float RedTechSpreadChance = 0.005f;
    public const float IndTechSpreadChance = 0.005f;
    public const float BlueTechSpreadChance = 0.0005f;
    public const float IndTechBonus = 0.05f;

    // States
    public const float RandomStateFormationChance = 0.005f;
    public const float BaseCivilWarChance = 0.01f;
    public const float BaseCollapseChance = 0.001f;
    public const float StabilityChangeChance = 0.01f;
    public const float MinStableStability = 0.3f;
    
    // Cultures
    public const float MinCultureDifference = 0.1f;
    public const float BaseCultureDriftChance = 0.001f;
    public const float BaseRegionDriftChance = 0.001f;
    public const float BaseStateDriftChance = 0.1f;

    // Trade
    public const int MaxTradeWeightDepth = 10;
    public const int MaxTradeRouteLength = 20;

    // State AI
    public enum StateStrength
    {
        DOMINANT,
        STRONG,
        EQUAL,
        WEAK,
        PATHETIC
    }
    public const float MaxWarOpinion = 0;
    public const float BaseWarChance = 0.1f;
    public const float WarChanceRelationsMultiplier = 0.2f;
    public const float BasePeaceChance = 0.4f;
    public const float PeaceChanceRelationsMultiplier = 0.2f;
    public const float RelationUpdateChance = 0.5f;

    // Curves
    public static Curve OversizeCurve = GD.Load<Curve>("res://CurvesSimulation/OversizeCurve.tres");
}