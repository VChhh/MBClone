using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    [Serializable]
    public sealed class Soldier
    {
        public int number,kind,tier,joined,battles,kills,returns,post;
        public bool sworn,guard;
        public House house;
        public Loadout arms;
        public List<string> captains=new();
        [NonSerialized] public bool deployed,fell;
        static readonly string[] names={"Kellan","Rowen","Merrit","Tamsin","Aster","Linden","Ember","Lark","Venn","Hollis","Perrin","Nell","Reed","Jory","Sorrel","Thane"};
        public bool Known=>kills>=3 || kills>=2 && battles>=2;
        public string Name=>Known || sworn?names[(number-1)%names.Length]+" "+number:"Soldier "+number;
        public bool Fit(int day)=>post==0 && returns<=day;
        public bool Matches(int k,int t)=>k==kind && t==tier && !sworn;
        public void Serve(string name)
        {
            if(!string.IsNullOrEmpty(name) && !captains.Contains(name))captains.Add(name);
        }
        public Role Job=>kind switch {1=>Role.Archer,2=>Role.Cavalry,3=>Role.Mage,_=>Role.Infantry};
    }

    public sealed partial class Marches
    {
        public List<Soldier> roll=new();
        public int serial;
        public int SwornCount(bool fit=false)
        {
            int n=0;
            if(roll!=null)foreach(var s in roll)if(s is {sworn:true} && (!fit || s.Fit(day)))n++;
            return n;
        }

        bool RollValid()
        {
            roll??=new();
            var ids=new HashSet<int>();
            foreach(var s in roll)
            {
                if(s==null || (uint)s.kind>=4 || (uint)s.tier>=3 || s.number<=0 || !ids.Add(s.number) ||
                    s.sworn && (s.arms==null || s.post!=0))return false;
                s.captains??=new();
                s.arms?.Check();
                serial=Mathf.Max(serial,s.number);
            }
            RestoreHousehold();
            return SwornCount()<=4;
        }

        // Roster counts also change outside battle, including on older saves.
        // Keep established identities, filling only the unaccounted places.
        public void RollCall()
        {
            var spare=new List<Soldier>();
            var posts=new Dictionary<int,Roster>{{0,troops}};
            for(int i=0;i<posted.Length;i++)if(posted[i].Total>0)posts.Add(i+1,posted[i]);
            foreach(var p in parties)posts[-1-p.hero]=p.men;
            foreach(var s in roll)
                if(!s.sworn && !posts.ContainsKey(s.post))spare.Add(s);
            foreach(var pair in posts)
                for(int k=0;k<4;k++)for(int t=0;t<3;t++)
                {
                    int have=Count(pair.Value,k,t);
                    foreach(var s in roll)
                        if(s.post==pair.Key && s.returns<=day && s.Matches(k,t) && --have<0)spare.Add(s);
                }
            roll.RemoveAll(spare.Contains);
            foreach(var pair in posts)
                for(int k=0;k<4;k++)for(int t=0;t<3;t++)
                {
                    int need=Count(pair.Value,k,t);
                    foreach(var s in roll)
                        if(s.post==pair.Key && s.returns<=day && s.Matches(k,t))need--;
                    while(need-->0)
                    {
                        var s=spare.Find(v=>v.Matches(k,t));
                        if(s!=null)spare.Remove(s);
                        else s=new Soldier{number=++serial,joined=day,kind=k,tier=t,house=Kin(k)};
                        s.post=pair.Key;
                        if(s.post<0)s.Serve(Notables.Pal(-s.post-1));
                        roll.Add(s);
                    }
                }
        }

        public bool SwearIn(int number)
        {
            RollCall();
            var s=roll.Find(a=>a.number==number);
            if(s==null || !s.Known || s.sworn || !s.Fit(day) || s.arms==null || SwornCount()>=4)return false;
            Shift(troops,new Roster(0,0),s.kind,s.tier,1);
            s.sworn=true;
            Blend(side);
            message=s.Name+"   /   Field companion";
            return true;
        }

        void PromoteRecord(int from,int tier,int to,bool advance=true)
        {
            RollCall();
            var s=roll.Find(a=>a.Fit(day) && a.Matches(from,tier));
            if(s==null)return;
            s.kind=to;
            if(advance)s.tier++;
            if(from!=to || advance)s.arms=null;
        }

        // For a fight played in person, consume a known fallen rank before
        // applying the recruits-first rule used by simulated battles.
        int CasualtyTier(int k,int[] left)
        {
            foreach(var s in roll)
                if(s.fell && s.Fit(day) && !s.sworn && s.kind==k && left[s.tier]>0)return s.tier;
            return left[0]>0?0:left[1]>0?1:2;
        }

        void FallenRecord(int k,int t,int until)
        {
            var s=roll.Find(a=>a.fell && a.Fit(day) && a.Matches(k,t)) ??
                  roll.FindLast(a=>a.Fit(day) && a.Matches(k,t));
            if(s==null)return;
            s.fell=false;
            if(until==0){Commemorate(s);roll.Remove(s);}
            else s.returns=until;
        }
    }

    public sealed partial class BattleHud
    {
        RectTransform Book(string heading)
        {
            var r=Page("Field book",Middle,0,0,1140,650);
            Button(r,"Back",Top,-466,-48,144,WorldPage);
            Write(r,-48,heading,27,Accent);
            Slim(Button(r,"Company affairs",Top,405,-48,245,Matters),46);
            Slim(Button(r,"Service records",Top,-393,-109,249,()=>RollPage(0),heading=="Service records"),46);
            Slim(Button(r,"Army service",Top,-131,-109,249,ServicePage,heading=="Army service"),46);
            Slim(Button(r,"Rivalries",Top,131,-109,249,()=>Rivals(0),heading=="Rivalries"),46);
            Slim(Button(r,"Championship",Top,393,-109,249,ChampionshipPage,heading=="Championship"),46);
            return r;
        }

        void Rivals(int page)
        {
            var r=Book("Rivalries");
            var list=Array.FindAll(World.lords,l=>l.Remembers);
            Array.Sort(list,(a,b)=>b.grudge.CompareTo(a.grudge));
            Write(r,-171,"Rivals hunt farther and demand rematches. Show mercy to settle a grudge.",17,Quiet);
            if(list.Length==0)Write(r,-297,"No old scores to settle.",19);
            for(int i=0;i<4 && page*4+i<list.Length;i++)
            {
                var l=list[page*4+i];
                var card=Box(r,Top,0,-240-88*i,1060,80,"1C3944");
                Label(card,Middle,-408,0,216,70,18,Accent).text=l.name+"\n"+(l.gone?"Gone":l.Rivalry?"Personal rival":"Old opponent");
                Label(card,Middle,106,0,780,70,16,Cream).text=
                    $"Your wins {l.beatenByYou}   /   Their wins {l.beatYou}   /   Captured you {l.capturedYou}   /   Grudge {l.grudge}\n"+
                    $"Taken prisoner {l.chains}   /   Humiliations {l.humiliated}   /   Mercy shown {l.mercy}";
            }
            if(page>0)Slim(Button(r,"Previous",Top,-322,-582,184,()=>Rivals(page-1)),44);
            if((page+1)*4<list.Length)Slim(Button(r,"Next",Top,322,-582,184,()=>Rivals(page+1)),44);
        }

        void RollPage(int page)
        {
            var w=World;
            w.RollCall();
            var r=Book("Service records");
            var list=new List<Soldier>(w.roll);
            int Merit(Soldier s)=>s.sworn?3:s.Known?2:s.battles>0?1:0;
            list.Sort((a,b)=>Merit(a)!=Merit(b)?Merit(b).CompareTo(Merit(a)):a.number.CompareTo(b.number));
            int last=Mathf.Max(0,(list.Count-1)/5);
            page=Mathf.Clamp(page,0,last);
            Write(r,-163,"Three kills, or two over two battles, earn a name. Swear in up to four field companions.",17,Quiet);
            for(int i=0;i<5 && page*5+i<list.Count;i++)
            {
                var s=list[page*5+i];
                float y=-222-i*75;
                var card=Box(r,Top,0,y,1060,68,"1C3944");
                Label(card,Middle,-417,0,214,61,16,Accent).text=s.Name+"\n"+Marches.RankName(s.house,s.kind,s.tier);
                int days=Mathf.Max(1,w.day-s.joined+1);
                int year=4*Marches.SeasonDays;
                string service=$"Battles {s.battles}   /   Kills {s.kills}   /   Years {days/year}   /   Days {days%year}";
                Label(card,Middle,-40,0,540,62,16,Cream).text=service+"\n"+string.Join("   /   ",s.captains);
                if(s.Fit(w.day) && !s.sworn && s.Known && s.arms!=null && w.SwornCount()<4)
                    Slim(Button(card,"Swear in",Middle,379,0,230,()=>{w.SwearIn(s.number);battle.SaveWorld();RollPage(page);},true),48);
                else Label(card,Middle,379,0,246,60,17,Quiet).text=s.returns>w.day?$"Returns on day {s.returns}":s.post!=0?"Posted away":s.sworn?"Field companion":s.Known?"Distinguished":"In ranks";
            }
            if(page>0)Slim(Button(r,"Previous",Top,-365,-592,188,()=>RollPage(page-1)),44);
            Write(r,-592,$"{page+1}   /   {last+1}",17);
            if(page<last)Slim(Button(r,"Next",Top,365,-592,188,()=>RollPage(page+1)),44);
        }
    }

    public sealed partial class Skirmish
    {
        void DeployVeterans()
        {
            if(!OnExpedition || InService)return;
            World.RollCall();
            foreach(var s in World.roll)s.deployed=s.fell=false;
            foreach(var u in units)
            {
                if(u==Player || u.Team!=Company.Guard)continue;
                int k=CompanySetup.Index(u.Job);
                var s=World.roll.Find(a=>!a.deployed && a.Fit(World.day) && a.Matches(k,u.Tier));
                if(s==null)continue;
                s.house=u.Folk;s.arms=u.Gear.Copy();
                Record(u,s);
            }
            if(operation is Operation.Rescue or Operation.Manhunt or Operation.Lair)return;
            foreach(var s in World.roll)
            {
                if(!s.sworn || !s.Fit(World.day) || Count(Company.Guard)>=BattlePlan.Most)continue;
                var at=ClearSpawn(Field.Point(-2,Plan.goal==Goal.Hold?Field.North+2:-3-Field.South));
                var u=Spawn(Company.Guard,s.Job,at.x-Field.Center.x,at.z-Field.Center.z,s.arms,s.tier,folk:s.house);
                u.Slot=groups[(int)u.Under]++;
                u.Train(25);
                Record(u,s);
            }
        }

        void Record(Fighter u,Soldier s)
        {
            s.deployed=true;s.battles++;s.Serve(World.captain);
            int id=Plan.formation[s.kind].leader-1;
            if(id>=0 && World.Fit(id))s.Serve(Notables.Pal(id));
            u.Service=s;
            if(s.guard)u.Escort=units.FindAll(v=>v.Escort>=0).Count;
            if(s.Known || s.sworn)u.Title=s.Name;
        }
    }
}
