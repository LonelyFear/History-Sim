using MessagePack;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.Wars;

[MessagePackObject(AllowPrivate = true)]
public class EndWarEvent : HistoricalEvent
{
    public EndWarEvent(){}
    public EndWarEvent(War war, bool whitePeace = false)
    {
        switch (war.warType)
        {
            case WarType. CIVIL_WAR:
                if (war.victor == War.WarSide.AGRESSOR) {
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended in a rebel victory. The {NamedObject.GenerateUrlText(war.defenderLeader, war.defenderLeader.name)} has collapsed!"; 
                } 
                else if (war.victor == War.WarSide.DEFENDER) {
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended with the rebels being crushed."; 
                } else {
                    if (whitePeace) {
                        text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended with the {NamedObject.GenerateUrlText(war.defenderLeader, war.defenderLeader.name)} reforming."; 
                    } else {
                        text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended with the rebels breaking away."; 
                    }
                } 
                break;
            default:
                if (war.victor == War.WarSide.AGRESSOR && war.attackerLeader != null) {
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended in an attacker victory."; 
                } else if (war.victor == War.WarSide.DEFENDER && war.defenderLeader != null) {
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended in a defender victory."; 
                } else {
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended.";
                }  
                break;
        }

        foreach (State state in war.participants)
        {
            state.historicalEvents.Add(this);
        }
    }
        
}