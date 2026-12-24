using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        public Marches World {get;private set;}
        public bool OnExpedition {get;private set;}
        public string Report {get;private set;}="The company awaits your orders.";
        public string SaveProblem {get;private set;}
        public int Slot {get;private set;}=1;
        public string CampaignPath=>Chronicle.PathFor(Slot);
        Operation operation;
        static int returnSlot;

        public void ChooseSlot(int slot)
        {
            Slot=Mathf.Clamp(slot,1,3);
            SaveProblem=null;World=null;
            string path=CampaignPath;
            if(!File.Exists(path)){World=new Marches();return;}
            try{World=Chronicle.Read(path);}
            catch(Exception)
            {
                try {World=Chronicle.Read(path+".bak");World.message="Recovered the last backup.";}
                catch(Exception){SaveProblem="Cannot read this slot. The original is preserved. Choose another slot.";}
            }
        }

        public bool SaveWorld()
        {
            if(World==null)return false;
            try{Chronicle.Save(CampaignPath,World); SaveProblem=null;return true;}
            catch(Exception e){SaveProblem="Could not save. "+e.Message;return false;}
        }

        public void Depart(Operation mission)
        {
            if(State!=Phase.Ready || World==null || !World.Plan(mission,Plan) || !SaveWorld())return;
            SelectArt(World.art);
            operation=mission;OnExpedition=true;
            Begin(false);
        }

        void Conclude(bool won)
        {
            if(!OnExpedition)
            {
                Report=Dummy?"Practice complete":$"{Count(Company.Guard)} allies standing    /    {Wounded} nonlethal defeats";
                return;
            }
            var losses=new Roster(0,0);
            foreach(var unit in units)
                if(unit.Team==Company.Guard && unit!=Player && !unit.Alive)
                    losses[(int)unit.Division-1]++;
            World.Finish(operation,won,Kills,Wounded,losses);
            Report=SaveWorld()?World.message:SaveProblem;
        }
    }

    public sealed partial class BattleHud
    {
        int tab;
        readonly string[] pages={"Marches","Company","People","Market","Captain","Council"};
        Marches World=>battle.World;

        public void OpenWorld()
        {
            tab=0;
            if(World==null)battle.ChooseSlot(battle.Slot);
            WorldPage();
        }

        void Change(Action action)
        {
            action();
            battle.SaveWorld();
            WorldPage();
        }

        void WorldPage()
        {
            Overlay=true;
            var r=Page("The Marches",Middle,0,0,1204,678);
            if(battle.InTown)
            {
                Button(r,"Back to "+World.Site.name,Top,-430,-49,300,Dismiss,true);
                Write(r,-49,pages[tab].ToUpperInvariant(),24);
            }
            else
            {
                Button(r,"Camp",Top,-532,-49,108,Camp);
                for(int i=0;i<pages.Length;i++)
                {
                    int index=i;
                    Button(r,pages[i],Top,-381+152*i,-49,142,()=>{tab=index;WorldPage();},tab==i);
                }
                Button(r,"Slot "+battle.Slot,Top,530,-49,108,()=>
                {
                    battle.ChooseSlot(battle.Slot%3+1);
                    WorldPage();
                });
            }
            if(World==null){Write(r,-250,battle.SaveProblem,16,Accent);return;}
            Write(r,-111,$"Day {World.day}      /      {World.crowns} crowns      /      Company {World.Size}      /      Level {World.level}      /      Renown {World.renown}      /      Keeps {World.Holds} of 3      /      Grain {World.cargo[0]}      /      Morale {World.morale}",16);
            Box(r,Top,0,-142,1136,2,"365661");
            var content=Box(r,Top,0,-371,1138,428,"122C36");
            switch(tab)
            {
                case 0: MapPage(content);break;
                case 1: CompanyPage(content);break;
                case 2: PeoplePage(content);break;
                case 3: Market(content);break;
                case 4: Captain(content);break;
                case 5: Council(content);break;
            }
            Label(r,Top,-100,-630,920,62,17,Accent).text=battle.SaveProblem??World.message;
            Button(r,"Save",Top,487,-628,158,()=>Change(()=>World.message="Saved to slot "+battle.Slot+"."));
        }

        void MapPage(RectTransform r)
        {
            var chart=Box(r,Middle,-196,0,730,420,"223E44");
            Vector2 Map(int index)=>Vector2.Scale(Marches.Map[index],new Vector2(1,.78f))+new Vector2(0,12);
            for(int i=0;i<Marches.Roads.GetLength(0);i++)
            {
                int a=Marches.Roads[i,0],b=Marches.Roads[i,1];
                Vector2 delta=Map(b)-Map(a),mid=(Map(a)+Map(b))*.5f;
                var road=Box(chart,Middle,mid.x,mid.y,delta.magnitude,3,
                    World.here==a || World.here==b?"E1BA71":"577576");
                road.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            }
            for(int i=0;i<9;i++)
            {
                int to=i;var place=World.places[i];var p=Map(i);
                string tag=World.courier==i || World.StorySite==i || World.contracts.Exists(c=>(c.done || c.kind==Errand.Supply?c.giver:c.target)==i)?" *":World.merchant==i?" +":World.opposition==i?" !":"";
                var node=Button(chart,place.name+tag,Middle,p.x,p.y,146,()=>Change(()=>World.Travel(to)),i==World.here);
                Box(node,Bottom,0,2,146,6,BattlePlan.Color(place.owner));
            }
            var side=Box(r,Middle,370,0,380,416,"1A3540");
            Write(side,-38,World.Site.name,28);
            Write(side,-78,$"{World.Site.owner} {World.Site.type}   /   {World.Site.troops} defenders",16,Quiet);
            Write(side,-116,"Choose a gold road to travel.",16);
            Button(side,"Hunt raiders",Top,0,-172,326,()=>Fight(Operation.Patrol),true);
            Button(side,World.Home?"Defend settlement":World.Site.type==SiteType.Keep?"Besiege keep":"Claim territory",
                Top,0,-236,326,()=>Fight(World.Home?Operation.Guard:Operation.Claim));
            Button(side,"Rest",Top,-84,-301,156,()=>Change(()=>World.Travel(World.here)));
            Button(side,"Visit",Top,84,-301,156,battle.Visit);
            Write(side,-352," *   Quest      +   Caravan      !   War party",15,Quiet);
            Wrap(side,-388,World.StoryGoal,14,Accent,360,36);
            void Fight(Operation op)
            {
                battle.Depart(op);
                if(!battle.Playing) WorldPage();
            }
        }

        void CompanyPage(RectTransform r)
        {
            Write(r,-42,$"RECRUIT    /    {World.Site.stock} volunteers      /      {World.Wages} crowns and {(World.Size+11)/12} grain daily      /      {World.drill} training points",18,Accent);
            for(int i=0;i<4;i++)
            {
                int n=i;
                float x=-417+278*i;
                var p=Box(r,Top,x,-181,258,190,"1C3944");
                Write(p,-35,new[]{"Infantry","Archers","Cavalry","Mages"}[i]+"    "+World.troops[i],21);
                Button(p,"Hire    "+Marches.HireCost(i),Top,0,-87,218,()=>Change(()=>World.Hire(n)),true);
                if(i>0) Button(p,i==3?"Train archer":"Train infantry",Top,0,-151,218,()=>Change(()=>World.Promote(n)));
            }
            Write(r,-305,"Promotion costs 10 crowns and one training point.   Companions:  "+Companions()+"",16,Quiet);
            if(!battle.InTown)
                Button(r,"Formation   /   "+(World.drilled?"Drilled":"Default"),Top,-230,-371,430,()=>Ranks(World.formation,World.troops,true,
                    ()=>Change(()=>World.drilled=false),()=>Change(()=>{World.drilled=true;World.message="The company will deploy as drilled.";})));
            Button(r,$"Ransom   /   {World.captives} prisoners",Top,230,-371,430,()=>Change(World.Ransom));
        }

        string Companions()
        {
            string text="";
            for(int i=0;i<4;i++)
                if(World.Has(i)) text+=(text==""?"":", ")+Notables.Name(Notables.Companion+i);
            return text==""?"none yet":text;
        }

        void Market(RectTransform r)
        {
            Write(r,-43,$"{World.Site.name}   /   {World.Site.stock} market supplies   /   One item per purchase",18,Accent);
            for(int i=0;i<3;i++)
            {
                int n=i;float x=-353+353*i;
                var p=Box(r,Top,x,-200,312,232,"1C3944");
                Write(p,-45,$"{(TradeGood)i}    /    {World.cargo[i]} held",21);
                Button(p,"Buy    "+World.Price(n),Top,0,-114,260,()=>Change(()=>World.Trade(n,true)),true);
                Button(p,"Sell    "+Mathf.Max(1,World.Price(n)-2),Top,0,-180,260,()=>Change(()=>World.Trade(n,false)));
            }
            Write(r,-360,"Villages export grain, keeps export iron and towns export silk. A visiting caravan reduces prices.",17,Quiet);
        }

        void Captain(RectTransform r)
        {
            var k=World.gear;
            Write(r,-32,$"CAPTAIN     /     {World.xp} of {World.level*70} XP     /     {World.talents} talents     /     Purchase once to own",17,Accent);
            void Item(int slot,int index,string name,int selected)
            {
                bool owned=(World.purchased[slot]&(1<<index))!=0;
                Button(r,name+(owned?"":"   "+(25+index*15)),Top,-408+index*272,-96-65*slot,254,
                    ()=>Change(()=>World.Equip(slot,index)),index==selected);
            }
            for(int i=0;i<4;i++)
            {
                Item(0,i,((Weapon)i).ToString(),(int)k.weapon);
                if(i<3)Item(1,i,((Launcher)i).ToString(),(int)k.ranged);
                Item(2,i,((Mail)i).ToString(),(int)k.mail);
                int stat=i;
                Button(r,new[]{"Power","Weapon skill","Focus","Riding"}[i]+"   "+new[]{k.power,k.skill,k.focus,k.riding}[i]+"  +",
                    Top,-408+272*i,-365,254,()=>Change(()=>World.Train(stat)));
            }
            Button(r,"Crest   "+(k.crest+1),Top,408,-161,254,()=>Change(()=>k.crest=(k.crest+1)%3));
            Button(r,"Helm    "+(k.helm?"On":"Off"),Top,-272,-291,255,()=>Change(()=>k.helm=!k.helm));
            Button(r,"Boots    "+(k.boots?"On":"Off"),Top,0,-291,255,()=>Change(()=>k.boots=!k.boots));
            Button(r,"Art    "+World.art,Top,272,-291,255,()=>Change(()=>World.art=Next(World.art)));
        }

        void Council(RectTransform r)
        {
            Write(r,-54,"HOUSE TIDE    /    "+(World.marshal?"MARSHAL":"CAPTAIN"),25,Accent);
            Write(r,-113,"The marshal governs taxes. Hold the three keeps to unite the valley.",18);
            for(int i=1;i<=2;i++)
            {
                int n=i;
                Button(r,((House)n).ToString()+(World.peaceUntil[i]>World.day?
                    $"   /   Break truce ({World.peaceUntil[i]-World.day} days)":"   /   Buy truce   70"),Top,i==1?-248:248,-183,476,
                    ()=>Change(()=>World.Diplomacy((House)n)));
            }
            Button(r,"Improve "+World.Site.name+"    /    65 crowns",Top,-248,-257,476,()=>Change(World.Fortify));
            Button(r,World.marshal?"Change tax   /   "+World.tax:"Become marshal   /   30 renown",Top,248,-257,476,()=>Change(World.Govern),true);
            Write(r,-346,"Each improvement adds four defenders and increases daily income. Higher taxes attract larger raids.",17,Quiet);
        }
    }
}
