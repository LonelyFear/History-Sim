using System.Reflection;
using MessagePack;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.Wars;

[MessagePackObject(AllowPrivate = true)]
public class EndWarEvent : HistoricalEvent
{
    public EndWarEvent(){}
    public EndWarEvent(War war, bool whitePeace = false)
    {
        if (war.victor != War.WarSide.NEUTRAL)
        {
            switch (war.victor == War.WarSide.AGRESSOR ? war.attackerWarGoal : war.defenderWarGoal)
            {
                case War.WarGoal.SUBDUE:
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended with the rebels being crushed."; 
                    break;
                case War.WarGoal.REBEL_DESTROY:
                    text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended in a rebel victory. The {NamedObject.GenerateUrlText(war.defenderLeader, war.defenderLeader.name)} has collapsed!"; 
                    break;
                default:
                    if (war.victor == War.WarSide.AGRESSOR) {
                        text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended in an attacker victory."; 
                    } else if (war.victor == War.WarSide.DEFENDER) {
                        text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended in a defender victory."; 
                    }
                break;
            }
        } 
        else
        {
            text = $"The {NamedObject.GenerateUrlText(war, war.name)} ended.";
        }

        foreach (State state in war.participants)
        {
            state.historicalEvents.Add(this);
        }
    }
        
}