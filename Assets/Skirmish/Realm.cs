using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    [Serializable]
    public sealed class Lord
    {
        public string name;
        public House house;
        public int at, men, favor, held, follow, gift, deeds;
        // under: the marshal this lord marches with, plus one. until: the day that ends.
        // called: whether the lord has answered the player's call. hero: the companion this lord once was, plus one.
        public int under, until, called, hero;
        // Where the army is on the map, and where and when the player last had word of it.
        public float x, y, sx, sy;
        public int seen, count;
        // Where the player keeps this lord, and for how many days. See Nobles.cs.
        public int cell, kept;
        // Soldiers of other houses this lord drags along in chains, and whether the lord has left the country for good.
        public int bound, bid;
        public bool gone;
        public int beatenByYou,beatYou,chains,mercy,humiliated,capturedYou,grudge,rematchDay;
        public bool Rivalry=>grudge>=3;
        public bool Remembers=>beatenByYou+beatYou+chains+mercy+humiliated+capturedYou+grudge>0;

        public void Grudge(int amount)=>grudge=Mathf.Clamp(grudge+amount,0,10);
        public void Freed(){mercy++;Grudge(-5);}
        public Vector2 At { get=>new(x,y); set{x=value.x;y=value.y;} }
        public Lord(string name,House house,int at,int men){this.name=name;this.house=house;this.at=at;this.men=men;}
    }

    // Lords, wars and allegiance. Everything advances once per campaign day.
    public sealed partial class Marches
    {
        public const int LordBase=100;
        public House side=House.Tide;
        public Lord[] lords={
            new("Maren",House.Tide,1,14),new("Osric",House.Tide,2,16),new("Wyla",House.Tide,0,12),
            new("Garran",House.Thorn,5,18),new("Petra",House.Thorn,3,13),new("Voss",House.Thorn,4,15),
            new("Eldrin",House.Ash,8,18),new("Sabet",House.Ash,6,13),new("Corvane",House.Ash,7,15),
            new("Halden",House.Tide,15,15),new("Ysmay",House.Tide,16,14),new("Corrin",House.Tide,17,12),
            new("Brannoc",House.Thorn,18,15),new("Thessa",House.Thorn,19,16),new("Ruark",House.Thorn,20,12),
            new("Lioren",House.Ash,21,15),new("Isaura",House.Ash,22,16),new("Mordane",House.Ash,23,12)
        };
        // Truces between Tide-Thorn, Tide-Ash and Thorn-Ash while the player serves neither.
        public int[] pacts={0,0,0};
        public bool[] fief=new bool[Sites];
        public List<string> news=new();
        public int foe=-1, prisoner=-1, spouse=-1, quietUntil=4;
        public bool cornered;
        [NonSerialized] Roster aid;
        // Lords who fight at the player's side in this battle, and the men they brought.
        [NonSerialized] readonly List<(int lord,int men)> helpers=new();

        static readonly int[] capitals={0,4,7};
        public static bool Capital(int site)=>Array.IndexOf(capitals,site)>=0;
        static readonly int[] towns={0,4,7,15,18,21};
        public static bool Town(int site)=>Array.IndexOf(towns,site)>=0;
        public static House Origin(int site)=>site is <3 or 9 or 10 or >14 and <18?House.Tide:site is <6 or 11 or 12 or >17 and <21?House.Thorn:House.Ash;

        public bool AtWar(House a,House b)
        {
            if(a==b || Gone(a) || Gone(b)) return false;
            if(a==side || b==side)
            {
                var other=a==side?b:a;
                if(unsworn) return Quarrel(other);
                return other==House.Free || peaceUntil[(int)other]<=day;
            }
            if(a==House.Free || b==House.Free) return true;
            return pacts[(int)a+(int)b-1]<=day;
        }
        public bool Hostile(House h)=>h!=side && (AtWar(side,h) || bounty[(int)h]>=100);
        public Lord Foe=>foe>=0?lords[foe]:null;
        public int Fiefs { get { int n=0; foreach(bool b in fief) if(b) n++; return n; } }
        public House Rival(int site)
        {
            var owner=places[site].owner;
            if((unsworn || Allied(owner)) && !Hostile(owner)) return Stranger(owner);
            if(owner!=side) return owner;
            foreach(var h in new[]{House.Thorn,House.Ash,House.Tide}) if(h!=side && AtWar(side,h)) return h;
            return side==House.Thorn?House.Ash:House.Thorn;
        }

        // Different for every new campaign, so that no two wars are alike.
        public int fate;
        int Chance(int salt)=>new System.Random(fate*9176+day*7919+here*613+wins*31+salt*104729).Next(100);
        // Luck in the war between the houses, which does not depend on what the player does.
        int Fortune(int salt,int sides)=>new System.Random(fate*9176+day*7919+salt*104729).Next(sides);
        void Tell(string text)
        {
            news.Insert(0,$"Day {day}   {text}");
            if(news.Count>8) news.RemoveRange(8,news.Count-8);
        }

        public IEnumerable<int> LordsAt(int site)
        {
            for(int i=0;i<lords.Length;i++) if(lords[i].held==0 && lords[i].men>0 && lords[i].at==site) yield return i;
        }
        // A spouse never raises arms against the captain, whatever their house does.
        public bool Enemy(int lord)=>lord!=spouse && Hostile(lords[lord].house);
        public bool EnemyNear(int site)
        {
            foreach(int i in LordsAt(site)) if(Enemy(i)) return true;
            return false;
        }
        public int EnemyHere()
        {
            for(int i=0;i<lords.Length;i++) if(Beside(i) && Enemy(i) && FightOf(i)==null) return i;
            return -1;
        }
        // Whether a lord's army is close enough to talk to, help or fight.
        public bool Beside(int lord)
        {
            var l=lords[lord];
            return l.held==0 && l.men>0 && (afield?(l.At-Spot).sqrMagnitude<42*42:l.at==here);
        }
        // Lords of one house who stand together fight together.
        public IEnumerable<int> HostOf(int lord)
        {
            var first=lords[lord];
            var battle=FightOf(lord);
            yield return lord;
            for(int i=0;i<lords.Length;i++)
                if(i!=lord && lords[i].house==first.house && i!=spouse && Beside(i) && FightOf(i)==battle) yield return i;
        }
        public int Host(int lord)
        {
            int n=0;
            foreach(int i in HostOf(lord)) n+=lords[i].men;
            return n;
        }

        // Breadth-first distance along the roads.
        static int[] Distances(int from)
        {
            var d=new int[Sites];
            for(int i=0;i<Sites;i++) d[i]=99;
            d[from]=0;
            var open=new Queue<int>();
            open.Enqueue(from);
            while(open.Count>0)
            {
                int a=open.Dequeue();
                for(int b=0;b<Sites;b++) if(Linked(a,b) && d[b]>d[a]+1){d[b]=d[a]+1;open.Enqueue(b);}
            }
            return d;
        }

        int Nearest(int from,Func<int,bool> suits)
        {
            var d=Distances(from);
            int best=-1;
            for(int i=0;i<Sites;i++) if(suits(i) && (best<0 || d[i]<d[best])) best=i;
            return best;
        }
        public int Haven()
        {
            int site=places[0].owner==side?0:Nearest(here,i=>places[i].owner==side);
            if(site<0) site=Nearest(here,i=>!Hostile(places[i].owner));
            return site<0?here:site;
        }

        // The strength of a lord on the open map: everyone of the same house who rides close by.
        int Force(int lord)
        {
            int n=0;
            foreach(var l in lords) if(l.held==0 && l.house==lords[lord].house && (l.At-lords[lord].At).sqrMagnitude<50*50) n+=l.men;
            return n;
        }

        void MarchLords()
        {
            Campaign();
            // Enemies who woke up in the same place fight before anybody can leave.
            Clash();
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.gone) continue;
                if(day%6==0) l.bound-=(l.bound+2)/3;
                if(l.held>0)
                {
                    if(l.cell>0 || --l.held>0) continue;
                    int home=Nearest(l.at,s=>places[s].owner==l.house);
                    if(home<0){l.held=5;continue;}
                    l.at=home;l.men=7;
                    Tell(l.name+" is free and raising men in "+places[home].name+".");
                    continue;
                }
                if(l.follow>0){l.follow--;l.at=here;continue;}
                if(FightOf(i)!=null) continue;
                bool home2=places[l.at].owner==l.house;
                if(home2 && l.men<Banner(day)) l.men=Mathf.Min(Banner(day),l.men+(places[l.at].type==SiteType.Town?3:2)+Mathf.Min(2,day/80)+(l.house==side && Stands(Law.Muster)?1:0)+Desperate(l.house));
                // Orders and besieged friends do not wait for a rest day.
                int need=Obeyed(i);
                if(need<0 && !(SiegeOf(l.at) is {} ours && ours.attacker==l.house)) need=Relief(i);
                if((day+i)%2==0 && l.under==0 && need<0) continue;
                // Snow on the roads costs everybody a day now and then.
                if(Time==Season.Winter && (day+i)%5==0) continue;
                int orders=Marshalled(i);
                // Nobody leaves a siege that is going well.
                if(need<0 && l.men>=11 && SiegeOf(l.at) is {} camped && camped.attacker==l.house) continue;
                int goal=need>=0?need:orders>=0?orders:feast>=0 && places[feast].owner==l.house?feast:l.men<11?Nearest(l.at,s=>places[s].owner==l.house):i%3==2?Threatened(l):Target(l);
                if(goal<0 || goal==l.at) continue;
                var d=Distances(goal);
                int step=l.at;
                for(int s=0;s<Sites;s++) if(Linked(l.at,s) && d[s]<d[step]) step=s;
                l.at=step;
            }
            Clash();
            Rage();
            Assault();
            // One pair of houses outside the player's own wars rests every twelve days.
            if(day%12==0) pacts[day/12%3]=day+8;
            if(foe<0 && day>=quietUntil)
            {
                int enemy=EnemyHere();
                // A lord avoids a company that clearly outnumbers him, except when defending or besieging.
                if(enemy>=0 && Dares(enemy,Host(enemy))){Confront(enemy,true);cornered=false;message=lords[enemy].name+" of House "+lords[enemy].house+" has found you.";}
            }
        }

        // A house that has lost much of its land calls up everyone who can hold a spear.
        public int Desperate(House h)=>h==House.Free?0:Mathf.Clamp(7-LandsOf(h),0,3);

        // The most men a lord keeps under arms. It grows as the war goes on.
        public static int Banner(int day)=>Mathf.Min(80,18+day/5);

        // From time to time a house gathers its lords around the strongest one. They meet first and then attack together.
        void Unite()
        {
            Fear();
            for(int h=0;h<4;h++)
            {
                if(day%12!=h*3 || (House)h==side && Ruler) continue;
                int lead=-1,others=0;
                for(int i=0;i<lords.Length;i++)
                {
                    var l=lords[i];
                    if(l.house!=(House)h || l.held>0 || l.follow>0 || l.men<8) continue;
                    others++;
                    if(lead<0 || l.men>lords[lead].men) lead=i;
                }
                if(others<2 || !AtWarNow((House)h)) continue;
                // The strongest lord and the three who have the shortest way.
                var near=Distances(lords[lead].at);
                var host=new List<int>();
                for(int i=0;i<lords.Length;i++) if(i!=lead && lords[i].house==(House)h && lords[i].held==0 && lords[i].follow==0 && !Foes(i,lead)) host.Add(i);
                host.Sort((a,b)=>near[lords[a].at]!=near[lords[b].at]?near[lords[a].at]-near[lords[b].at]:a-b);
                if(host.Count>3) host.RemoveRange(3,host.Count-3);
                host.Add(lead);
                foreach(int i in host){lords[i].under=lead+1;lords[i].until=day+9;}
                HireSwords(lead);
                Expect(lead);
                Tell($"House {(House)h} is gathering its lords around {lords[lead].name}.");
            }
        }
        bool AtWarNow(House h)
        {
            foreach(var o in new[]{House.Tide,House.Thorn,House.Ash,House.Free}) if((o!=House.Free || side==o) && AtWar(h,o)) return true;
            return false;
        }
        // Where a lord on campaign goes next, or -1 to use the lord's own judgment.
        int Marshalled(int i)
        {
            var l=lords[i];
            if(l.under==0) return -1;
            var lead=lords[Mathf.Min(l.under-1,lords.Length-1)];
            if(day>=l.until || lead.held>0 || lead.house!=l.house || lead.men<6){l.under=l.until=0;return -1;}
            if(lead!=l) return lead.at;
            // The marshal waits a few days for the others before setting out.
            if(day<l.until-5) foreach(var o in lords) if(o.under==l.under && o.held==0 && o.at!=l.at) return l.at;
            return Target(l);
        }

        int Threatened(Lord l)
        {
            foreach(var other in lords)
                if(other.held==0 && other.men>0 && AtWar(l.house,other.house) && places[other.at].owner==l.house) return other.at;
            return Nearest(l.at,s=>places[s].owner==l.house && s!=l.at);
        }

        // A siege begins when the army has this share of the defenders. Hunger does the rest.
        const float SiegeOdds=.6f;
        const int ArmyPrize=24,LonePrize=8;
        int Target(Lord l)
        {
            var d=Distances(l.at);
            int best=-1,score=999,army=0;
            foreach(var o in lords) if(o==l || l.under>0 && o.under==l.under && o.held==0 && o.at==l.at) army+=o.men;
            for(int s=0;s<Sites;s++)
            {
                if(Capital(s) || !AtWar(l.house,places[s].owner)) continue;
                // Friendly lords leave the three old keeps to the player, so the campaign cannot finish by itself.
                if(l.house==side && Great(s)) continue;
                int value=Defenders(s)+3*d[s];
                // Whoever is strong enough for a siege wants the walls, and an army above all.
                if(places[s].type!=SiteType.Village && army>Defenders(s)*SiegeOdds+2) value-=l.under>0?ArmyPrize:LonePrize;
                if(value<score){score=value;best=s;}
            }
            return best<0?Nearest(l.at,s=>places[s].owner==l.house):best;
        }

        static void Take(Lord l){l.men=0;l.cell=0;l.held=7;l.follow=0;l.under=0;l.called=0;}

        // Choices when a hostile lord stops the company.
        public int Toll=>foe<0?0:20+4*Host(foe);
        public void PayToll()
        {
            if(foe<0 || !Pay(Toll)) return;
            Opinion(Nature.Bold,-1);
            message=lords[foe].name+" took your crowns and stood aside.";
            foe=-1;quietUntil=day+3;
        }
        public int SlipChance=>Mathf.Min(90,35+(FreeCompanion(1)?15:0)+craft[3]*10+4*Helps(Office.Scout)+(Perked(Perk.NightOwl)?20:0));
        public void Slip()
        {
            if(foe<0 || cornered) return;
            if(Chance(foe)<SlipChance){message="You slipped away before dawn.";foe=-1;quietUntil=day+3;}
            else{cornered=true;message=lords[foe].name+" caught your rear guard. You must fight or pay.";}
        }

        // An allied lord who falls in battle goes home to recover.
        public void Wounded(int lord)
        {
            var l=lords[lord];
            l.follow=0;l.under=0;
            Tell(l.name+" was wounded near "+Site.name+".");
        }

        // What to do with a defeated lord.
        public void Ransomed()
        {
            if(prisoner<0) return;
            var l=lords[prisoner];crowns+=140;l.Grudge(1);l.favor-=5;l.held=5;prisoner=-1;message=l.name+"'s family paid 140 crowns.";
        }
        public void Released()
        {
            if(prisoner<0) return;
            var l=lords[prisoner];l.Freed();l.favor+=20;l.held=2;Echo(prisoner,8);prisoner=-1;renown+=3;Honor(3);Opinion(Nature.Kind,2);Feel(Act.Mercy,6);Regard(l.house,5);message=l.name+" will remember this.   +20 favor, +3 renown";
        }

        // Lords of one's own side who are present lend their men.
        // Raider hunts and village raids are the company's own business, unless a lord is riding along.
        void Muster(BattlePlan plan,bool own,bool defending,bool relieving=false)
        {
            aid=null;helpers.Clear();
            for(int i=0;i<lords.Length;i++)
                if(Beside(i) && FightOf(i)==Fray && (Ally(lords[i].house) || Cause(lords[i].house)) && (!own || lords[i].follow>0)){helpers.Add((i,lords[i].men));plan.lords.Add((i,lords[i].name,false));}
            int room=BattlePlan.Most-1-plan.friends.Total;
            void Join(Roster home)
            {
                var sent=home.Copy();sent.Resize(room);
                if(sent.Total==0) return;
                room-=sent.Total;kin.Add((home,sent));
                aid??=new Roster(0,0);
                for(int k=0;k<4;k++) aid.Add(k,sent[k],sent.veterans[k],sent.elites[k]);
            }
            foreach(var p in parties)
            {
                if(!Beside(p)) continue;
                Join(p.men);
                if(heroes[p.hero].rest<=0) plan.heroes.Add((p.hero,heroes[p.hero]));
            }
            foreach(var c in companies) if(c.hired==1) Join(c.men);
            foreach(var roll in militia)
            {
                int before=room;
                Join(roll.men);
                for(int i=room;i<before;i++)plan.volunteers.Add(Origin(roll.site));
            }
            // Half the garrison joins when the settlement itself is attacked, and all of one's own soldiers there.
            if(defending && !afield) Join(posted[here]);
            garrison=defending && !afield?Mathf.Min(room,Site.troops/2):relieving?Mathf.Min(room,Site.troops/3):0;
            int men=garrison;
            foreach(var h in helpers) men+=h.men;
            Roster Lend(int n)
            {
                var lent=Army(side,n);
                aid??=new Roster(0,0);
                for(int k=0;k<4;k++) aid.Add(k,lent[k],lent.veterans[k],lent.elites[k]);
                return lent;
            }
            int first=Mathf.Min(room,men),later=Mathf.Min(BattlePlan.Most,men-first);
            if(first>0) Lend(first);
            if(aid!=null) for(int k=0;k<4;k++) plan.friends.Add(k,aid[k],aid.veterans[k],aid.elites[k]);
            // Whoever finds no room on the field comes when the first line has thinned out.
            if(later>0) plan.support=Lend(later);
        }
        [NonSerialized] int garrison;
        // Losses among the helpers fall on the garrison and the lord in proportion.
        void Mourn(int dead)
        {
            if(aid==null || dead<=0) return;
            int lent=aid.Total;
            foreach(var (_,sent) in kin) lent-=sent.Total;
            if(lent<=0) return;
            int local=Mathf.RoundToInt(dead*(float)garrison/lent);
            Site.troops=Mathf.Max(1,Site.troops-local);
            int men=0,left=dead-local;
            foreach(var h in helpers) men+=h.men;
            foreach(var (i,sent) in helpers)
            {
                int share=Mathf.Min(left,Mathf.CeilToInt((dead-local)*(float)sent/Mathf.Max(1,men)));
                left-=share;
                lords[i].men=Mathf.Max(1,lords[i].men-share);
            }
        }
        public string Helper=>helpers.Count==0?null:string.Join(", ",helpers.ConvertAll(h=>lords[h.lord].name));

        // Each house favors different troops. Veterans become common as the war goes on.
        public Roster Army(House house,int n)
        {
            int riders=house==House.Thorn?n/4:n/7, mages=house==House.Ash?n/5:n/9, bows=house==House.Tide?n/3:n/4;
            var r=new Roster(n-riders-mages-bows,bows,riders,mages);
            float veteran=Mathf.Min(.5f,.05f*(level-1)+day*.003f);
            for(int i=0;i<4;i++)
            {
                r.veterans[i]=(int)(r[i]*veteran);
                r.elites[i]=(int)(r[i]*veteran*.35f);
            }
            return r;
        }

        // Allegiance.
        public bool CanSwear(House h)=>h!=side && h!=House.Free && renown>=OathPrice && !afield && Site.owner==h && !Hostile(h);
        public void Swear(House h)
        {
            if(!CanSwear(h)){message=$"Stand in one of their settlements, under a truce, with {OathPrice} renown.";return;}
            var old=side;
            for(int i=0;i<Sites;i++)
            {
                if(old==House.Free && places[i].owner==old) places[i].owner=h;
                else {fief[i]=false;if(places[i].owner==old) Release(i);}
            }
            bool rover=unsworn;
            unsworn=false;employer=0;hirePay=0;
            Turn(old,h,rover);
            message="You swore to House "+h+".";
        }
        public void Renounce()
        {
            if(side==House.Free && !unsworn){message="You already ride under your own banner.";return;}
            if(renown<BannerAt){message=$"Earn {BannerAt} renown before raising your own banner.";return;}
            var old=side;
            bool rover=unsworn;
            unsworn=false;employer=0;hirePay=0;
            for(int i=0;i<Sites;i++) if(fief[i]) places[i].owner=House.Free; else if(places[i].owner==old) Release(i);
            for(int h=0;h<3;h++) peaceUntil[h]=Mathf.Max(peaceUntil[h],day+6);
            Turn(old,House.Free,rover);Recognize(renown/10);
            message="You raised your own banner."+(rover?"":" House "+old+" gives you three days.");
        }
        // Land the player leaves behind forgets its governor.
        void Release(int site)
        {
            if(governor[site]>=0) governor[site]=-1;
            if(posted[site].Total>0) Rejoin(posted[site]);
            grant[site]=-1;
        }
        void Turn(House old,House to,bool rover=false)
        {
            camp=-1;engines=0;making=0;sortie=false;
            side=to;marshal=false;foe=-1;offer=-1;laws=0;tribute=new int[3];
            Forsake(old,to);
            saga=0;sagaMark=wins;
            foreach(var l in lords)
            {
                l.follow=0;
                // Sworn lords follow their ruler into a new house.
                if(old==House.Free && l.house==old) l.house=to;
            }
            // A spouse who served the old house leaves it together with the captain.
            if(spouse>=0 && lords[spouse].house==old) lords[spouse].house=to;
            if(old!=House.Free) peaceUntil[(int)old]=day+3;
            for(int i=0;i<Sites;i++) if(places[i].owner==old) Favor(i,-10);
            if(rover) Tell(to==House.Free?"You raised your own banner.":"You swore to House "+to+".");
            else Tell("You left "+(old==House.Free?"your own banner":"House "+old)+" for "+(unsworn?"the open road":to==House.Free?"your own banner":"House "+to)+".");
        }

        // Holding all three keeps for anyone but Tide has its own ending.
        void Triumph()
        {
            // The houses of Thorn and Ash end their stories in a conversation. See Sagas.cs.
            if(side!=House.Free || unsworn || Told(side) || Holds<3) return;
            told|=1<<(int)side;ending=4;finale=true;
        }

        // Conversations with lords.
        public static bool IsLord(int who)=>who is >=LordBase and <MarkBase;
        public string NameOf(int who)=>who>=RoadBase?FolkName(Folk(who-RoadBase)):who>=ClaimBase?Claimants[who-ClaimBase].name:who>=CompanyBase?companies[who-CompanyBase].captain:who>=MarkBase?Marks[who-MarkBase].name:who>=LordBase?lords[who-LordBase].name:Notables.Name(who);
        public string TitleOf(int who)
        {
            if(who>=RoadBase) return FolkTitle(Folk(who-RoadBase));
            if(who>=ClaimBase) return Claimants[who-ClaimBase].title;
            if(who>=CompanyBase) return CompanyTitle(companies[who-CompanyBase]);
            if(who>=MarkBase) return Marks[who-MarkBase].about;
            if(who<LordBase) return Notables.Title(who);
            var l=lords[who-LordBase];
            return (who-LordBase==spouse?"Your spouse   /   ":"")+(l.house==House.Free?"Sworn to you":"House "+l.house)+$"   /   {NatureOf(who-LordBase)}   /   {l.men} men   /   Favor {l.favor}";
        }

        Speech Parley(int id)
        {
            var l=lords[id];
            var s=new Speech();
            bool ally=Ally(l.house), leader=(marshal || side==House.Free && !unsworn) && !Allied(l.house);
            int friend=FriendAt(id),gift=GiftWorth(id);
            s.Line=id==spouse?"The hall is too quiet when you are away.":
                l.Rivalry?"There is still a debt between us. Let our next meeting settle it.":
                l.mercy>0?"I remember the day you set me free.":Greeting(id,ally);
            Mediate(id,s);
            if(ally && l.follow==0)
                s.Add(l.favor>=friend || leader || id==spouse?"Ride with me for six days.":$"Ride with me.   (needs {friend} favor)",()=>
                {
                    if(l.favor<friend && !leader && id!=spouse){message="Prove yourself to me first.";return;}
                    l.follow=6;message=l.men+" of us will ride with you.";
                });
            var letter=contracts.Find(c=>c.kind==Errand.Letter && !c.done && c.target==id);
            if(letter!=null) s.Add("I carry a letter for you.",()=>{Settle(letter);l.favor+=3;message="At last. "+message;});
            if(contracts.Find(c=>c.kind==Errand.Debt && !c.done && c.target==id) is {} debt) Dun(id,debt,s);
            // A second gift in the same week would look like a bribe.
            if(cargo[2]>0 && day>=l.gift) s.Add($"A gift of silk.   +{gift} favor",()=>{cargo[2]--;l.favor+=gift;l.gift=day+6;message="That is well made. Thank you.";});
            if(!ally && l.favor>=JoinFavor(id) && leader)
                s.Add($"Join my banner.   {JoinPrice(id)} crowns",()=>
                {
                    if(!Pay(JoinPrice(id))) return;
                    var old=l.house;l.house=side;Recognize(3);Echo(id,8);message="Then my sword is yours.";
                    Tell(l.name+" left House "+old+" to follow you.");
                });
            if(spouse<0 && l.favor>=40)
                s.Add("Marry me.   120 crowns",()=>
                {
                    if(l.deeds<1){message="Kind words and silk. Now do something for me, and ask again.";return;}
                    if(!Pay(120)) return;
                    spouse=id;renown+=20;l.favor+=20;Regard(l.house,20);Recognize(10);Echo(id,16);
                    if(l.house!=side && l.house!=House.Free) peaceUntil[(int)l.house]=Mathf.Max(peaceUntil[(int)l.house],day+30);
                    message="Yes. I had wondered how long you would take.";
                    Tell("You married "+l.name+".");
                });
            Work(LordBase+id,s);
            if(unsworn && !Hired && l.house!=House.Free)
            {
                s.Add($"Does your house pay for swords?   {Retainer} a day",()=>HireOut(l.house));
                if(id!=spouse) s.Add("Your purse, or your life.",()=>Waylay(id));
            }
            if(!ally && l.house!=House.Free && s.Replies.Count<6) s.Add(Vowed(l.house)?"Yes. I swear to House "+l.house+".":"I would serve House "+l.house+".",()=>Vow(l.house));
            return s;
        }
    }
}
