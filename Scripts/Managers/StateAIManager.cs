using System;
using Godot;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.States.Diplomacy;
using PixelHistory.Objects.Wars;

public static class StateAIManager
{
    public static TimeManager timeManager;
    public static SimManager simManager;
    static Random rng = new();

    const int RelationUpdates = 4;
    public static void UpdateRelations(State state)
    {
        state.declaredWar = false;
        
        bool isStateIndependent = state.sovereignty == Sovereignty.INDEPENDENT || state.sovereignty == Sovereignty.REBELLIOUS;

        if (state.tech.industryLevel > 0 || Mathf.PosMod(state.id, RelationUpdates) == Mathf.PosMod(timeManager.ticks, RelationUpdates))
        {
            foreach (var pair in state.relations)
            {
                State target = pair.Key;
                DiplomaticRelations relations = pair.Value;
                if (rng.NextSingle() < Defines.RelationUpdateChance)
                {
                    ChangeOpinion(state, target, relations);
                }
                if (relations.opinion < Defines.MaxWarOpinion && state.CanFightState(target) && !state.declaredWar)
                {
                    CheckDeclareWar(state, target, relations);
                }
            }            
        }

        if (state.wars.Count > 0 && isStateIndependent)
        {
            foreach (War war in state.wars.Keys)
            {
                // ending wars
                CheckEndWar(state, war);
            }
        }
    }
    public static float GetStrengthRatio(State state, State target)
    {
        return state.armyPower/(state.armyPower + target.armyPower + 0.01f);
    }
    public static void CheckDeclareWar(State state, State target, DiplomaticRelations relations){
        float agression = 0.5f;
        if (state.leader != null)
        {
            agression = state.leader.personality["agression"];
        }
        float warChance = Defines.BaseWarChance - (relations.opinion * Defines.WarChanceRelationsMultiplier);
        if (agression < GetStrengthRatio(target, state) && rng.NextSingle() < warChance)
        {
            // Declare war
            state.declaredWar = true;
            War war = ObjectManager.StartWar(state, War.WarGoal.CONQUEST, target, War.WarGoal.CONQUEST, War.WarGoal.POSESSION);
            _ = new DeclareWarEvent(state, target, war);
            return;
        }
    }
    public static void CheckEndWar(State state, War war){
        if (!war.IsStateWarLead(state) || war.GetAge() <= 1) return;

        War.WarSide alliedSide = state.wars[war];
        War.WarSide enemySide = alliedSide == War.WarSide.AGRESSOR ? War.WarSide.DEFENDER : War.WarSide.AGRESSOR;

        State enemyWarLead = state == war.attackerLeader ? war.defenderLeader : war.attackerLeader;
        float warEndChance = (war.victor == null && enemyWarLead != null) ? 0f : 1f; // If the war already has a victor then we can just evaluate ending
        War.WarSide potentialVictor = War.WarSide.NEUTRAL; // If war ends victor is neutral by default    

        if (warEndChance < 1f) {
            DiplomaticRelations relations = (enemyWarLead == null || !state.relations.TryGetValue(enemyWarLead, out var value)) ? null : value;

            float agression = state.leader == null ? 0.5f : state.leader.personality["agression"];
            float enemyAgression = enemyWarLead.leader == null ? 0.5f : enemyWarLead.leader.personality["agression"];
            bool sharesBorder = false;
            foreach (State enemy in war.GetEnemies(state))
            {
                if (state.adjacentStates.Contains(enemy))
                {
                    sharesBorder = true;
                    break;
                } 
            }
            switch (war.GetWarGoal(state)) {
                case War.WarGoal.CONQUEST:
                    // If both sides are too strong for eachother
                    bool unwillingToFight = agression > GetStrengthRatio(enemyWarLead, state) && enemyAgression > GetStrengthRatio(state, enemyWarLead);
                    if (unwillingToFight || relations?.opinion > Defines.MaxWarOpinion) {
                        // Surrender
                        if (unwillingToFight) potentialVictor = enemySide;

                        // Wars can also end if opinion rises above the maximum for wars
                        warEndChance = Defines.BasePeaceChance;
                        if (relations != null) warEndChance += relations.opinion * Defines.PeaceChanceRelationsMultiplier;
                    }
                    break;
            }        
            if (!sharesBorder) warEndChance = 1f;    
        }
        

        if (rng.NextSingle() < warEndChance)
        {
            war.TrySetVictor(potentialVictor);
            EvaluateWarEnd(war);
        }
    }
    public static void EvaluateWarEnd(War war, bool whitePeace = false)
    {
        switch (war.GetVictoriousWarGoal())
        {
            case War.WarGoal.CONQUEST:
                // White Peace
                if (whitePeace)
                {
                    foreach (State participant in war.participants)
                    {
                        participant.RemoveOccupation();
                        participant.AddAllClaims();
                        participant.GetLastLiege()?.AddVassal(participant, Sovereignty.PUPPET);
                    }
                }
                break; 
            case War.WarGoal.SUBDUE:
                // Rebels Defeat
                foreach (State rebel in war.GetDefeatedStates())
                {
                    rebel.sovereignty = Sovereignty.PROVINCE;
                }         
                war.GetVictorWarLead().stability += Defines.CivilWarStabilityGain;      
                break;
            case War.WarGoal.REBEL_DESTROY:
                war.GetDefeatedWarLead().RemoveAllVassals();
                break;
            case War.WarGoal.POSESSION:
                // Rebellious vassals break away
                foreach (State state in war.participants)
                {
                    if (state.sovereignty == Sovereignty.REBELLIOUS) state.GetLiege().RemoveVassal(state);
                }
                break;
            case War.WarGoal.WHITE_PEACE:
                // Rebels rejoin country;
                foreach (State state in war.participants)
                {
                    if (state.sovereignty == Sovereignty.REBELLIOUS) state.sovereignty = Sovereignty.PROVINCE;
                }
                break;
        }    

        foreach (State attacker in war.attackers)
        {
            foreach (State defender in war.defenders)
            {
                if (attacker.relations.TryGetValue(defender, out DiplomaticRelations relations))
                {
                    relations.SetTruce(TimeManager.YearsToTicks(Defines.TruceLengthYears));
                }
            }
        }
        _ = new EndWarEvent(war, whitePeace);
        war.EndWar();    
    }
    public static void ChangeOpinion(State state, State target, DiplomaticRelations relations)
    {
        Character leader = state.leader;
        float relationImproveChance = 0.5f;

        if (leader != null)
        {
            if (state.GetLiege() == target)
            {
                // Vassal -> Liege
                relationImproveChance = leader.GetPersonalityLevel("ambition") switch
                {
                    TraitLevel.HIGH => 0.3f,
                    TraitLevel.MEDIUM => 0.5f,
                    TraitLevel.LOW => 0.7f,
                    _ => 0.5f,
                };
            } 
            else
            {
                // Anything else
                relationImproveChance = leader.GetPersonalityLevel("agression") switch
                {
                    TraitLevel.HIGH => 0.25f,
                    TraitLevel.MEDIUM => 0.5f,
                    TraitLevel.LOW => 0.75f,
                    _ => 0.5f,
                };            
            }            
        }

        // Makes states more inclined to improve relations with similar cultures
        if (target.culture == state.culture) relationImproveChance += 0.1f;

        // Makes states more inclined to improve relations with stronger neighbors
        relationImproveChance += Mathf.Lerp(1f, -1f, GetStrengthRatio(state, target)) * 0.1f;

        float diplomacyScore = rng.NextSingle();

        if (diplomacyScore < relationImproveChance) 
            relations.ChangeOpinion(0.1f);
        else 
            relations.ChangeOpinion(-0.1f);
    }
}