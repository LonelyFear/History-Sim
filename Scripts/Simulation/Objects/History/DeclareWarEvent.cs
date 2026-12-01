using System.Collections.Generic;
using MessagePack;
using PixelHistory.Objects.States.Base;
using PixelHistory.Objects.Wars;

[MessagePackObject(AllowPrivate = true)]
public class DeclareWarEvent : HistoricalEvent
{
    public DeclareWarEvent(){}
    public DeclareWarEvent(State agressor, State target, War war)
    {
        text = $"The {NamedObject.GenerateUrlText(war, war.name)} began after the {NamedObject.GenerateUrlText(agressor, agressor.name)} declared war on the {NamedObject.GenerateUrlText(target, target.name)}.";
        if (agressor.sovereignty != Sovereignty.INDEPENDENT)
        {
            int rebellingVassalCount = war.attackers.Count;
            string additionalText = $"{rebellingVassalCount} vassal{(rebellingVassalCount != 1 ? "s" : "")} rose up.";
            text = $"The {NamedObject.GenerateUrlText(war, war.name)} began due to low stability. {additionalText}";
        }

        foreach (State state in war.participants)
        {
            state.historicalEvents.Add(this);
        }
    }
        
}