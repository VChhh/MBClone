using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // A battle or a siege between the houses that is still being fought somewhere on the map.
    [Serializable]
    public sealed class Strife
    {
        public int site, began;
        public bool siege;
        public House attacker, defender;
        public float x, y;
        // When a battle is decided, in hours since the war began. How far a siege has come, in days of work.
        public float until, works;
        // The lords on both sides of a battle. A siege is whoever stands before the walls.
        public List<int> first=new(), second=new();
        // The side the player has taken: 1 for the attacker, 2 for the defender.
        public int sided;
        public Vector2 At { get=>new(x,y); set{x=value.x;y=value.y;} }
    }

    // Lords who meet fight for half a day or longer, and towns hold out for days, so there is time to come and take part.
    public sealed partial class Marches
    {
        public const int BattleHours=10, SiegeLimit=12;
        public List<Strife> strifes=new();
        public float Clockwork=>day*24+hour;

        public Strife FightOf(int lord)=>strifes.Find(s=>!s.siege && (s.first.Contains(lord) || s.second.Contains(lord)));
        public Strife SiegeOf(int site)=>strifes.Find(s=>s.siege && s.site==site);
        // The battle the player is about to join.
        public Strife Fray { get { if(foe<0) return null; var s=FightOf(foe);return s!=null && s.sided>0?s:null; } }
        bool Cause(House h){var s=Fray;return s!=null && h==(s.sided==1?s.attacker:s.defender);}
        // A battle close enough to ride into.
        public Strife Nearby=>strifes.Find(s=>!s.siege && (afield?(s.At-Spot).sqrMagnitude<42*42:s.site==here));
        // Old friends report battles, and everyone sees smoke.
        public bool Heard(Strife s)=>Sees(s.At) || Ally(s.attacker) || Ally(s.defender);
        public static int SiegeDays(SiteType type)=>type==SiteType.Keep?3:2;
        public int HoursLeft(Strife s)=>Mathf.Max(1,Mathf.CeilToInt(s.until-Clockwork));

        public int Strength(Strife s,bool attackers)
        {
            int n=0;
            if(s.siege)
            {
                if(!attackers) return Defenders(s.site);
                foreach(int i in LordsAt(s.site)) if(lords[i].house==s.attacker && FightOf(i)==null) n+=lords[i].men;
                return n;
            }
            foreach(int i in Side(s,attackers)) n+=lords[i].men;
            return n;
        }
        // Lords who still fight on one side of a battle.
        public List<int> Side(Strife s,bool attackers)
        {
            var house=attackers?s.attacker:s.defender;
            return (attackers?s.first:s.second).FindAll(i=>lords[i].held==0 && lords[i].men>0 && lords[i].house==house);
        }
        int Greatest(List<int> of)
        {
            int best=-1;
            foreach(int i in of) if(best<0 || lords[i].men>lords[best].men) best=i;
            return best;
        }

        // Open ground beside a settlement where two armies have room.
        static Vector2 Meadow(int site,float reach)
        {
            foreach(var way in new Vector2[]{new(.75f,-.66f),new(-.75f,-.66f),new(.75f,.66f),new(-.75f,.66f)})
                if(LandAt(Map[site]+way*reach) is not (Land.Deep or Land.Water)) return Map[site]+way*reach;
            return Map[site];
        }

        // Where an army stands: in its settlement, in a battle or before the walls.
        Vector2 Post(int lord)
        {
            var l=lords[lord];
            var s=FightOf(lord);
            if(s!=null)
            {
                bool first=s.first.Contains(lord);
                int k=(first?s.first:s.second).IndexOf(lord);
                return s.At+new Vector2(first?-15:15,k*13-6);
            }
            s=SiegeOf(l.at);
            return s!=null && s.attacker==l.house?s.At+new Vector2(lord%3*15-15,lord%2*10):Map[l.at];
        }

        // Once a day: hostile lords in the same place begin a battle, and latecomers join the one that is being fought.
        void Clash()
        {
            bool Ready(int i)=>lords[i].held==0 && lords[i].men>0 && lords[i].follow==0 && FightOf(i)==null;
            foreach(var s in strifes)
            {
                if(s.siege) continue;
                for(int i=0;i<lords.Length;i++)
                    if(Ready(i) && lords[i].at==s.site)
                    {
                        if(lords[i].house==s.attacker) s.first.Add(i);
                        else if(lords[i].house==s.defender) s.second.Add(i);
                    }
            }
            for(int a=0;a<lords.Length;a++) for(int b=a+1;b<lords.Length;b++)
            {
                var x=lords[a];var y=lords[b];
                if(x.at!=y.at || !Ready(a) || !Ready(b) || !AtWar(x.house,y.house) || strifes.Exists(f=>!f.siege && f.site==x.at)) continue;
                bool hosted=places[x.at].owner==x.house;
                var s=new Strife{site=x.at,began=day,attacker=hosted?y.house:x.house,defender=hosted?x.house:y.house,At=Meadow(x.at,44)};
                for(int i=0;i<lords.Length;i++)
                    if(Ready(i) && lords[i].at==s.site){if(lords[i].house==s.attacker) s.first.Add(i);else if(lords[i].house==s.defender) s.second.Add(i);}
                s.until=Clockwork+BattleHours+Fortune(60+s.site,15);
                strifes.Add(s);
                Tell($"{lords[Greatest(s.first)].name} and {lords[Greatest(s.second)].name} are fighting near {places[s.site].name}.");
            }
        }

        // Battles whose time has come, and those that have lost their reason.
        void Rage()
        {
            for(int k=strifes.Count-1;k>=0;k--)
            {
                var s=strifes[k];
                if(s.siege || s==Fray) continue;
                if(Strength(s,true)==0 || Strength(s,false)==0 || !AtWar(s.attacker,s.defender)){strifes.RemoveAt(k);continue;}
                if(Clockwork<s.until) continue;
                strifes.RemoveAt(k);
                Decide(s);
            }
        }
        void Decide(Strife s)
        {
            int a=Strength(s,true),b=Strength(s,false);
            var siege=SiegeOf(s.site);
            // The garrison helps whoever comes to relieve it, and armies know their own country.
            int home=siege!=null && siege.attacker==s.attacker?-Defenders(s.site)/3:places[s.site].owner==s.defender?-4:0;
            Decide(s,a+home+Fortune(s.site*9+began(s),7)-3>=b);
            static int began(Strife s)=>s.began%9;
        }
        void Decide(Strife s,bool first)
        {
            var winners=Side(s,first);var losers=Side(s,!first);
            if(winners.Count==0 || losers.Count==0) return;
            int men=0,beaten=0;
            foreach(int i in winners) men+=lords[i].men;
            foreach(int i in losers) beaten+=lords[i].men;
            foreach(int i in winners) lords[i].men=Mathf.Max(3,lords[i].men-Mathf.RoundToInt(beaten*.5f*lords[i].men/men));
            var first_=lords[Greatest(winners)];
            first_.bound=Mathf.Min(40,first_.bound+beaten/6);
            string hero=first_.name,place=places[s.site].name;
            foreach(int i in losers) Tell($"{hero} {(Rout(i,s.site)?"captured":"defeated")} {lords[i].name} near {place}.");
        }
        // One beaten lord in three is taken. The others escape to their nearest holding with what is left.
        bool Rout(int lord,int site)
        {
            var l=lords[lord];
            if(Fortune(100+lord*9+site,3)==0){Take(l);return true;}
            l.men=Mathf.Max(3,l.men/3);l.under=0;l.called=0;
            int refuge=Nearest(site,s=>places[s].owner==l.house && s!=site);
            if(refuge>=0) l.at=refuge;
            return false;
        }

        // Once a day before every settlement that hostile lords have reached.
        void Assault()
        {
            for(int s=0;s<Sites;s++)
            {
                var place=places[s];
                var siege=SiegeOf(s);
                House attacker=siege!=null?siege.attacker:place.owner;
                int force=0;
                bool busy=false;
                foreach(int i in LordsAt(s))
                {
                    if(!AtWar(lords[i].house,place.owner) || lords[i].follow>0) continue;
                    if(FightOf(i)!=null){busy|=lords[i].house==attacker;continue;}
                    if(force==0 && siege==null || lords[i].house==attacker){attacker=lords[i].house;force+=lords[i].men;}
                }
                if(siege!=null && (attacker==place.owner || force==0 && !busy || day-siege.began>SiegeLimit))
                {
                    strifes.Remove(siege);
                    if(attacker!=place.owner) Tell($"House {attacker} has given up the siege of {place.name}.");
                    if(force>0) foreach(int i in new List<int>(LordsAt(s))) if(lords[i].house==attacker) Homeward(lords[i]);
                    continue;
                }
                if(force==0) continue;
                // The player's presence turns an assault into an encounter instead.
                if(s==here && !afield && Ally(place.owner)) continue;
                if(Ravage(s,attacker,force)) continue;
                bool barred=attacker==side && Great(s);
                if(siege==null)
                {
                    // Nobody camps before walls that hold as many men as they brought.
                    if(!Capital(s) && place.type!=SiteType.Village && force>Defenders(s)*SiegeOdds+2)
                    {
                        strifes.Add(new Strife{siege=true,site=s,began=day,attacker=attacker,defender=place.owner,At=Meadow(s,40)});
                        Tell($"House {attacker} lays siege to {place.name}."+(fief[s]?" It is your fief.":""));
                        continue;
                    }
                    if(Capital(s) || place.type!=SiteType.Village || force<=Defenders(s)*1.15f+2 || Fortune(200+s,5)>1){Wear(s,1);continue;}
                }
                else
                {
                    siege.works++;
                    Wear(s,1+force/40);
                    // Friendly lords leave the storming of the three old keeps to the player, so the campaign cannot finish by itself.
                    if(barred && siege.works==SiegeDays(place.type)) Tell($"Your lords are ready to storm {place.name}. They wait for you.");
                    if(barred || siege.works<SiegeDays(place.type) || force<=Defenders(s)*1.15f+2) continue;
                    strifes.Remove(siege);
                }
                int cost=Defenders(s)/2;
                foreach(int i in new List<int>(LordsAt(s)))
                {
                    if(lords[i].house!=attacker) continue;
                    int share=Mathf.Min(cost,lords[i].men-3);
                    if(share>0){lords[i].men-=share;cost-=share;}
                }
                string lost=fief[s]?" Your fief is lost.":"";
                Change(s,attacker,6);
                Tell($"House {attacker} took {place.name}.{lost}");
            }
        }
        // Arrows and hunger take the garrison first, and then the soldiers the player left there.
        void Wear(int site,int men)
        {
            var place=places[site];
            if(place.troops<=3) Fall(posted[site],1);
            place.troops=Mathf.Max(3,place.troops-men);
        }
        void Homeward(Lord l)
        {
            int home=Nearest(l.at,s=>places[s].owner==l.house && s!=l.at);
            if(home>=0) l.at=home;
            l.under=0;
        }

        // A lord close to a besieged settlement of the same house marches there, if together they have a chance.
        int Relief(int lord)
        {
            var l=lords[lord];
            if(l.men<12) return -1;
            foreach(var s in strifes)
            {
                if(!s.siege || places[s.site].owner!=l.house) continue;
                var d=Distances(s.site);
                if(d[l.at]>3) continue;
                int help=Defenders(s.site)/3;
                foreach(var o in lords) if(o.house==l.house && o.held==0 && o.men>=12 && d[o.at]<=3) help+=o.men;
                if(help>=Strength(s,true)*.8f) return s.site;
            }
            return -1;
        }

        // Riding to a battle and joining it.
        public void Approach(Strife s)
        {
            if(s==null || !strifes.Contains(s)) return;
            if(!afield && s.site==here && !s.siege){message="The battle is close by.";return;}
            if(Leave(s.At)){toStrife=true;message=(s.siege?"Marching to the siege of ":"Marching to the battle near ")+places[s.site].name+".";}
        }
        [NonSerialized] bool toStrife;

        // One may help one side against an enemy. A captain without a house may choose freely, and pays for it.
        public bool CanSide(Strife s,bool attackers)
        {
            var with=attackers?s.attacker:s.defender;var against=attackers?s.defender:s.attacker;
            return !Hostile(with) && !Ally(against) && (Hostile(against) || unsworn) && (spouse<0 || !Side(s,!attackers).Contains(spouse));
        }
        public bool TakeSide(Strife s,bool attackers)
        {
            if(Barred || s==null || Nearby!=s || !CanSide(s,attackers)){message="You cannot join that side.";return false;}
            int lead=Greatest(Side(s,!attackers));
            if(lead<0) return false;
            var against=attackers?s.defender:s.attacker;
            if(!Hostile(against)){bounty[(int)against]+=60;Slight(against,6);}
            foreach(var o in strifes) o.sided=0;
            s.sided=attackers?1:2;
            Confront(lead,false);cornered=false;
            message=$"You ride to the aid of House {(attackers?s.attacker:s.defender)}.";
            return true;
        }
        // What the battle was worth to the side the player took.
        void Conclude(Strife s,bool won)
        {
            strifes.Remove(s);
            bool attackers=s.sided==1;
            var with=attackers?s.attacker:s.defender;
            if(won)
            {
                if(with!=side) Regard(with,5);
                if(!Ally(with)){crowns+=60;message+="   /   House "+with+" thanks you with 60 crowns";}
                return;
            }
            foreach(int i in Side(s,!attackers)) lords[i].men=Mathf.Max(3,lords[i].men*2/3);
            foreach(int i in Side(s,attackers)) Rout(i,s.site);
        }
        // Whoever beats the besiegers has saved the settlement.
        void Relieved(int site,House besieger)
        {
            var siege=SiegeOf(site);
            if(siege==null || siege.attacker!=besieger || Strength(siege,true)>0) return;
            strifes.Remove(siege);
            if(!Ally(places[site].owner)) return;
            Favor(site,10);renown+=3;
            foreach(var l in lords) if(l.house==places[site].owner && l.held==0) l.favor+=2;
            message+="   /   You broke the siege of "+places[site].name;
            Tell("You broke the siege of "+places[site].name+".");
        }

        bool Contested()
        {
            strifes??=new();
            strifes.RemoveAll(s=>s==null || (uint)s.site>=Sites || (uint)s.attacker>3 || (uint)s.defender>3 || s.first==null || s.second==null || float.IsNaN(s.x+s.y+s.until+s.works));
            foreach(var s in strifes){s.first.RemoveAll(i=>(uint)i>=lords.Length);s.second.RemoveAll(i=>(uint)i>=lords.Length);}
            return true;
        }
    }
}
