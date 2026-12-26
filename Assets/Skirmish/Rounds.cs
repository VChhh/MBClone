using System;
using UnityEngine;

namespace Briarwatch
{
    // Breaking off a battle. The enemy keeps its losses, and the choice on the map comes back.
    public sealed partial class Marches
    {
        // How much of their health the captain brings to another fight on the same day, in percent.
        public int vigor=100;
        // The men behind the numbers on the field, before the difficulty changes them.
        [NonSerialized] int faced;

        // Nobody can walk away from a keep or a banner they are defending, or from a duel.
        public static bool Escapable(Goal goal)=>goal is Goal.Rout or Goal.Control or Goal.Siege;

        // down: enemies struck down. kills: those by the captain. health: what the captain has left, in percent.
        public void BreakOff(Operation op,int down,int kills,Roster losses,int health)
        {
            op=AfterContact(op);
            morale=Mathf.Max(0,morale-6);
            Opinion(Nature.Bold,-1);Feel(Act.Flight,6);
            int patients=Casualties(losses,op);
            tally.fled++;tally.downed+=kills;foreach(int n in buried) tally.buried+=n;
            vigor=Mathf.Clamp(health,Perked(Perk.IronWill)?60:20,100);
            int toll=Mathf.RoundToInt(down*(float)faced/Mathf.Max(1,against));
            switch(op)
            {
                case Operation.Meet: case Operation.Sally:
                    if(foe>=0) Bleed(toll);
                    cornered=false;
                    break;
                case Operation.Ambush:
                    ambush=Mathf.Max(1,ambush-toll);
                    if(raid>=0 && raid<bands.Count) bands[raid].Reduce(ambush);
                    break;
                case Operation.Claim: case Operation.Raid: case Operation.Sortie:
                    Site.troops=Mathf.Max(1,Site.troops-toll);
                    break;
            }
            Gain(8*kills);
            CheckGoal();
            message=$"You broke off the fight. Enemies down: {down}.   -6 morale"+(patients>0?$"   /   Wounded {patients}":"");
        }

        // Shares losses among the lords who stood together, by the size of their armies.
        void Bleed(int toll)
        {
            var host=new System.Collections.Generic.List<int>(HostOf(foe));
            int men=Mathf.Max(1,Host(foe)),left=toll;
            foreach(int i in host)
            {
                int share=Mathf.Min(left,Mathf.CeilToInt(toll*(float)lords[i].men/men));
                left-=share;
                lords[i].men=Mathf.Max(1,lords[i].men-share);
            }
        }
    }

    public sealed partial class Skirmish
    {
        const float Contact=12;
        bool brokenOff;

        public bool CanBreakOff=>!InService && !Challenging && OnExpedition && !Finished && !Leaderless && Player.Alive && Marches.Escapable(Plan.goal);
        // An enemy this close would cut the captain down on the way out.
        public bool Pressed=>units.Exists(u=>u.Team==Company.Raider && u.Present && !u.Brain.Fleeing &&
            (u.Position-Player.Position).sqrMagnitude<Contact*Contact);

        public void BreakOff()
        {
            if(!CanBreakOff || Pressed || brokenOff || Withdrawing && !AtRear) return;
            int down=0;
            foreach(var u in units) if(u.Team==Company.Raider && !u.Alive && !u.Summoned) down++;
            string cargo=World.ResolveCart(Plan,false,Field.LoadsLeft);
            DeserterLosses(false);
            World.BreakOff(operation,down,Kills,Losses(),100*Player.Health/Player.MaxHealth);
            if(cargo!=null)World.message+="   /   "+cargo;
            SaveWorld();
            brokenOff=true;
            Restart();
        }

        // A host too large for the field sends the rest once the first line is thin.
        void Relieve()
        {
            // The rest of the allied lords' men come up in the same way.
            if(Plan.support!=null && Count(Company.Guard)-1<=Plan.friends.Total/3)
            {
                var allies=Plan.support;
                Plan.support=null;
                Deploy(Company.Guard,allies);
                Number();
                Physics.SyncTransforms();
                Announce("Your allies' second line is here");
                cues.Play("Horn");
            }
            if(Plan.relief==null || Count(Company.Raider)>Plan.enemies.Total/3) return;
            var fresh=Plan.relief;
            Plan.relief=null;
            Deploy(Company.Raider,fresh);
            Announce("Reinforcements");
            cues.Play("Horn");
        }
    }
}
