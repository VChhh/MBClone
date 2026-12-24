using System;
using System.Collections.Generic;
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
            {
                if(unit.Team!=Company.Guard || unit==Player || unit.Alive) continue;
                if(unit.Champion>=0) World.Injured(unit.Champion);
                else losses[(int)unit.Division-1]++;
            }
            World.Finish(operation,won,Kills,Wounded,losses,!Player.Alive);
            Report=SaveWorld()?World.message:SaveProblem;
        }
    }

    public sealed partial class BattleHud
    {
        int tab;
        readonly string[] pages={"Marches","Company","People","Market","Captain","Pack","Council","Holdings"};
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
            if(World!=null && World.Fresh && !battle.InTown){OriginPage();return;}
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
                    Button(r,pages[i],Top,-413+118*i,-49,112,()=>{tab=index;WorldPage();},tab==i);
                }
                Button(r,"Slot "+battle.Slot,Top,530,-49,108,()=>SlotsPage());
            }
            if(World==null){Write(r,-250,battle.SaveProblem,16,Accent);return;}
            Write(r,-111,$"Day {World.day}, {World.Sky}      /      {World.crowns} crowns      /      Company {World.Size}      /      Level {World.level}      /      Renown {World.renown}      /      Keeps {World.Holds} of 3      /      Grain {World.cargo[0]}      /      Morale {World.morale}",16);
            Box(r,Top,0,-142,1136,2,"365661");
            var content=Box(r,Top,0,-371,1138,428,"122C36");
            switch(tab)
            {
                case 0: MapPage(content);break;
                case 1: CompanyPage(content);break;
                case 2: PeoplePage(content);break;
                case 3: Market(content);break;
                case 4: Captain(content);break;
                case 5: PackPage(content);break;
                case 6: Council(content);break;
                case 7: Holdings(content);break;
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
                string tag=World.courier==i || World.StorySite==i || World.contracts.Exists(c=>World.Lead(c)==i)?" *":World.merchant==i?" +":World.EnemyNear(i)?" !":"";
                var node=Button(chart,place.name+tag,Middle,p.x,p.y,146,()=>Change(()=>World.Travel(to)),i==World.here);
                Box(node,Bottom,0,2,146,6,World.Shade(place.owner));
                // One flag for each lord, with the number of men.
                int flag=0;
                foreach(int id in World.LordsAt(i))
                {
                    var chip=Box(chart,Middle,p.x-58+34*flag++,p.y+38,31,20,World.Shade(World.lords[id].house));
                    Label(chip,Middle,0,0,31,20,13,Cream).text=World.lords[id].men.ToString();
                }
            }
            var side=Box(r,Middle,370,0,380,416,"1A3540");
            void Row(float y,params (string text,Action act,bool on)[] cells)
            {
                float w=(338f-(cells.Length-1)*6)/cells.Length;
                for(int i=0;i<cells.Length;i++)
                    Slim(Button(side,cells[i].text,Top,-169+w*.5f+i*(w+6),y,w,cells[i].act,cells[i].on),48);
            }
            Action Do(Action act)=>()=>Change(act);
            Action Go(Operation op)=>()=>Fight(op);
            Write(side,-30,World.Site.name,28);
            Write(side,-64,$"{World.Site.owner} {World.Site.type}   /   {World.Site.troops} defenders"+(World.fief[World.here]?"   /   Your fief":""),16,Quiet);
            if(World.ambush>0)
            {
                Wrap(side,-124,$"{World.ambush} raiders attack your wagons on the road.",18,Cream,340,56);
                Row(-190,("Fight",Go(Operation.Ambush),true));
                Row(-246,("Pay "+World.Bribe+" crowns",Do(World.Pacify),false));
                Row(-302,("Leave the wagons",Do(World.Abandon),false));
                return;
            }
            if(World.sortie)
            {
                Wrap(side,-134,"The garrison has left its gates to burn your camp. Fight them here, or strike the camp and go.",18,Cream,340,80);
                Row(-210,("Fight",Go(Operation.Sortie),true));
                Row(-266,("Strike the camp",Do(World.Decamp),false));
                return;
            }
            if(World.foe>=0)
            {
                var foe=World.Foe;
                bool walls=World.Home && World.Site.type==SiteType.Keep;
                Wrap(side,-124,walls?$"{foe.name} of House {foe.house} is before the walls with {foe.men} men.":$"{foe.name} of House {foe.house} bars the road with {foe.men} men.",18,Cream,340,56);
                if(walls) Row(-190,("Hold the walls",Go(Operation.Meet),true),("Sally out",Go(Operation.Sally),false));
                else Row(-190,("Fight",Go(Operation.Meet),true));
                Row(-246,("Pay "+World.Toll+" crowns",Do(World.PayToll),false));
                if(!World.cornered) Row(-302,($"Slip away   /   {World.SlipChance}%",Do(World.Slip),false));
                return;
            }
            if(World.prisoner>=0)
            {
                Wrap(side,-124,World.lords[World.prisoner].name+" is your prisoner.",18,Cream,340,56);
                Row(-190,("Ransom for 140 crowns",Do(World.Ransomed),true));
                Row(-246,("Release with honor",Do(World.Released),false));
                return;
            }
            int enemy=World.EnemyHere();
            if(World.Besieging)
            {
                string built=(World.Siegeworks&Engines.Ram)!=0?"Ram ready":"No ram";
                built+="   /   "+((World.Siegeworks&Engines.Mangonel)!=0?"Mangonel ready":"No mangonel");
                Write(side,-96,$"Siege, day {World.campDays}   /   {World.cargo[3]} timber",16,Accent);
                Write(side,-122,World.making!=0?$"Building the {((Engines)World.making).ToString().ToLowerInvariant()}: {World.makingLeft} days left":built,15,Quiet);
                Row(-162,("Ram   2 timber",Do(()=>World.Make(Engines.Ram)),false),("Mangonel   3",Do(()=>World.Make(Engines.Mangonel)),false));
                Row(-216,("Storm the walls",Go(Operation.Claim),true),("Demand surrender",Do(World.Demand),World.WouldYield));
                Row(-270,("Wait a day",Do(()=>World.Travel(World.here)),false),("Strike the camp",Do(World.Decamp),false));
                if(enemy>=0) Row(-324,("Attack "+World.lords[enemy].name,Go(Operation.Meet),true));
                Wrap(side,-378,"Hunger wears the garrison down. It may also strike first.",15,Quiet,350,50);
                return;
            }
            string present="";
            foreach(int id in World.LordsAt(World.here)) present+="   "+World.lords[id].name;
            Write(side,-92,present==""?"Choose a gold road to travel.":"Here:"+present,15);
            if(enemy>=0) Row(-134,("Hunt raiders",Go(Operation.Patrol),false),("Attack "+World.lords[enemy].name,Go(Operation.Meet),true));
            else Row(-134,("Hunt raiders",Go(Operation.Patrol),true));
            bool keep=World.Site.type==SiteType.Keep;
            if(World.Home) Row(-188,("Defend settlement",Go(Operation.Guard),false));
            else if(keep) Row(-188,("Storm the keep",Go(Operation.Claim),false),("Lay siege",Do(World.Encamp),false));
            else if(World.Site.type==SiteType.Village) Row(-188,("Claim territory",Go(Operation.Claim),false),("Raid village",Go(Operation.Raid),false));
            else Row(-188,("Claim territory",Go(Operation.Claim),false));
            var work=new List<(string,Action,bool)>();
            if(World.Job(Errand.Lair)!=null) work.Add(("Clear the camp",Go(Operation.Lair),true));
            if(World.Job(Errand.Rescue)!=null) work.Add(("Free the prisoner",Go(Operation.Rescue),true));
            if(World.Feasting) work.Add(("Attend the feast",Do(World.Attend),true));
            if(work.Count>0) Row(-242,work.ToArray());
            Row(work.Count>0?-296:-242,("Rest",Do(()=>World.Travel(World.here)),false),("Visit",()=>{battle.Visit();if(!battle.Playing)WorldPage();},false));
            Write(side,-336,"*  Quest    +  Caravan    !  Enemy lord    12  Lord's men",13,Quiet);
            Wrap(side,-378,World.StoryGoal,15,Accent,360,60);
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
                var t=World.troops;
                var p=Box(r,Top,x,-196,258,262,"1C3944");
                Write(p,-28,new[]{"Infantry","Archers","Cavalry","Mages"}[i]+"    "+t[i],21);
                Write(p,-60,$"{t.Recruits(i)} {Marches.RankName(World.side,i,0)}   {t.veterans[i]} {Marches.RankName(World.side,i,1)}   {t.elites[i]} {Marches.RankName(World.side,i,2)}",12,Quiet);
                bool elite=t.Recruits(i)==0 && t.veterans[i]>0;
                Slim(Button(p,"Hire    "+Marches.HireCost(i),Top,0,-104,230,()=>Change(()=>World.Hire(n)),true),50);
                Slim(Button(p,elite?"Raise to elite    30":"Raise to veteran    14",Top,0,-162,230,()=>Change(()=>World.Upgrade(n))),50);
                if(i>0) Slim(Button(p,i==3?"Convert an archer":"Convert infantry",Top,0,-220,230,()=>Change(()=>World.Promote(n))),50);
            }
            Write(r,-346,"Veteran: 1 training point.  Elite: 2.  Convert: 10 crowns and 1.   Companions:  "+Companions(),15,Quiet);
            if(!battle.InTown)
                Button(r,"Formation   /   "+(World.drilled?"Drilled":"Default"),Top,-376,-394,360,()=>Ranks(World.formation,World.troops,true,
                    ()=>Change(()=>World.drilled=false),()=>Change(()=>{World.drilled=true;World.message="The company will deploy as drilled.";})));
            Button(r,$"Ransom   /   {World.captives} prisoners",Top,0,-394,360,()=>Change(World.Ransom));
            Button(r,"Recruit a prisoner   6",Top,376,-394,360,()=>Change(World.Enlist));
        }

        string Companions()
        {
            string text="";
            for(int i=0;i<4;i++)
                if(World.Has(i)) text+=(text==""?"":"   ")+Notables.Name(Notables.Companion+i);
            return text==""?"none yet":text;
        }

        void Market(RectTransform r)
        {
            Write(r,-18,$"{World.Site.name}   /   {World.Site.stock} market supplies   /   Wagons {World.Load} of {World.Wagons}",17,Accent);
            for(int i=0;i<Marches.Goods;i++)
            {
                int n=i;float x=-376+376*(i%3),y=-82-i/3*96;
                var p=Box(r,Top,x,y,360,90,"1C3944");
                Write(p,-20,$"{(TradeGood)i}    /    {World.cargo[i]} held"+(Marches.Exports(World.here,World.Site.type,i)?"    /    Local":""),17);
                Slim(Button(p,"Buy    "+World.Price(n),Top,-87,-62,168,()=>Change(()=>World.Trade(n,true)),true),42);
                Slim(Button(p,"Sell    "+Mathf.Max(1,World.Price(n)-2),Top,87,-62,168,()=>Change(()=>World.Trade(n,false))),42);
            }
            void Cell(int row,int column,int of,string text,Action act,bool on=false)
            {
                float w=(1112f-(of-1)*12)/of;
                Slim(Button(r,text,Top,-556+w*.5f+column*(w+12),-256-row*52,w,()=>Change(act),on),46);
            }
            for(int i=0;i<3;i++)
            {
                int n=i;
                bool owned=(World.stable&(1<<i))!=0;
                Cell(0,i,3,new[]{"Cob","Courser   fast, light","Destrier   slow, tough"}[i]+(owned?"":"   "+(60+i*45)),()=>World.BuyHorse(n),(int)World.gear.breed==i);
            }
            int shop=World.shops[World.here];
            if(World.Site.type!=SiteType.Town) Wrap(r,-308,"Workshops and caravans are bought in towns.",15,Quiet,900,40);
            else
            {
                if(shop!=0) Cell(1,0,2,$"Sell the {((Shop)shop).ToString().ToLowerInvariant()}   {Marches.ShopCost/2}   /   +{World.Takings(World.here)} daily",()=>World.OpenShop(Shop.None),true);
                else for(int i=1;i<4;i++){int n=i;Cell(1,i-1,4,$"{(Shop)n}   {Marches.ShopCost}",()=>World.OpenShop((Shop)n));}
                Cell(1,shop!=0?1:3,shop!=0?2:4,World.convoys.Count>=2?"Two caravans under way":$"Send a caravan   {Marches.ConvoyCost}",World.Outfit);
            }
            int fine=World.bounty[(int)World.Site.owner];
            Cell(2,0,3,"Steal goods",World.Steal);
            Cell(2,1,3,"Sell gear from your pack",()=>tab=5);
            if(fine>0) Cell(2,2,3,"Pay your fine   "+fine,World.PayFine);
            Write(r,-406,"Local goods are cheap. Selling a lot in one place lowers its price for a while.",15,Quiet);
        }

        // Land of the player's side: what each place earns, who runs it and what can be built.
        int estate=-1, heir;
        void Holdings(RectTransform r)
        {
            var mine=new List<int>();
            for(int i=0;i<9;i++) if(World.places[i].owner==World.side) mine.Add(i);
            if(!mine.Contains(estate)) estate=mine.Contains(World.here)?World.here:mine.Count>0?mine[0]:-1;
            Label(r,Top,-380,-22,360,36,16,Accent).text=$"+{World.Income} crowns, -{World.Wages} wages daily";
            for(int k=0;k<mine.Count;k++)
            {
                int i=mine[k];
                var row=Button(r,$"{World.places[i].name}   /   {World.places[i].troops} men   /   +{World.Yield(i)}",Top,-380,-62-k*42,360,()=>{estate=i;WorldPage();},i==estate);
                Slim(row,38);
            }
            var p=Box(r,Middle,190,0,740,408,"1A3540");
            if(estate<0){Write(p,-180,"Your side holds no land.",18,Quiet);return;}
            int site=estate;
            var place=World.places[site];
            Write(p,-28,place.name,26);
            string holder=World.fief[site]?"Your fief":World.grant[site]>=0?"Held by "+World.lords[World.grant[site]].name:World.Ruler?"Under your rule":"Held by the house";
            Write(p,-60,$"{holder}   /   Prosperity {place.prosperity} of {World.Wealth(site)}   /   Defenders {place.troops} of {World.Quarters(site)}",16,Quiet);
            if(!World.Rules(site)){Wrap(p,-190,"Only a ruler or the holder of a fief gives orders here. Win land in battle or become marshal.",18,Cream,620,80);return;}
            int n=0;
            foreach(var w in new[]{Works.Market,Works.Granary,Works.Barracks,Works.Walls})
            {
                if(!World.Fits(site,w)) continue;
                float x=n%2==0?-182:182,y=-112-n++/2*84;
                bool built=World.Built(site,w),rising=World.rising[site]==(int)w;
                Slim(Button(p,built?$"{w}   built":rising?$"{w}   ready on day {World.ready[site]}":$"Build {w.ToString().ToLowerInvariant()}   {Marches.WorkCost(w)}",Top,x,y,352,()=>Change(()=>World.Build(site,w)),built),46);
                Label(p,Top,x,y-37,352,24,14,Quiet).text=Marches.WorkUse(w);
            }
            int g=World.governor[site];
            Slim(Button(p,"Governor   /   "+(g<0?"none":Notables.Name(Notables.Companion+g)),Top,-182,-288,352,()=>Change(()=>World.Appoint(site))),46);
            if(site==World.here) Slim(Button(p,"Reinforce   45",Top,182,-288,352,()=>Change(World.Fortify)),46);
            if(World.Ruler && World.grant[site]<0 && !Marches.Capital(site))
            {
                var lords=new List<int>();
                for(int i=0;i<World.lords.Length;i++) if(World.lords[i].house==World.side && Array.IndexOf(World.grant,i)<0) lords.Add(i);
                if(lords.Count>0)
                {
                    int to=lords[heir%lords.Count];
                    Slim(Button(p,$"Grant to {World.lords[to].name}   /   favor {World.lords[to].favor}",Top,-182,-344,352,()=>Change(()=>World.Grant(site,to))),46);
                    Slim(Button(p,"Another lord",Top,182,-344,352,()=>{heir++;WorldPage();}),46);
                }
            }
            Wrap(p,-388,"A governor adds income and recruits, and stays behind when you march.",14,Quiet,700,30);
        }

        // Loot on the left, and what to do with the selected piece on the right.
        int picked;
        void PackPage(RectTransform r)
        {
            Label(r,Top,-205,-28,700,40,17,Accent).text=$"PACK    /    {World.pack.Count} of {Marches.PackSize}    /    Quality runs from worn to master";
            for(int i=0;i<World.pack.Count;i++)
            {
                int n=i;
                Button(r,World.pack[i].Name,Top,-440+i%3*228,-86-i/3*66,218,()=>{picked=n;WorldPage();},picked==i);
            }
            if(World.pack.Count==0) Write(r,-200,"Your pack is empty.",18,Quiet);
            var side=Box(r,Middle,370,-14,380,388,"1A3540");
            bool any=picked<World.pack.Count;
            Write(side,-24,any?World.pack[picked].Name:"COMPANIONS",18,Accent);
            int row=0;
            void Line(int who)
            {
                var kit=who<0?World.gear:World.heroes[who].gear;
                string state=who<0?"You":Notables.Name(Notables.Companion+who)+$"  {World.heroes[who].level}"+(World.heroes[who].rest>0?$"  (rests {World.heroes[who].rest} days)":"");
                Slim(Button(side,$"{state}\n{kit.weaponGrade} {kit.weapon}, {kit.mailGrade} {kit.mail}",Top,0,-72-row++*54,350,()=>{if(any)Change(()=>World.Use(picked,who));}),50);
            }
            Line(-1);
            for(int i=0;i<4;i++) if(World.Has(i)) Line(i);
            if(any) Slim(Button(side,"Sell   "+World.pack[picked].Value,Top,0,-354,350,()=>Change(()=>World.Sell(picked)),true),46);
            Wrap(r,-386,"Select an item, then who should use it. Companions fight on foot, gain levels and rest four days after a fall.",15,Quiet,690,44).rectTransform.anchoredPosition=new(-205,-386);
        }

        void Captain(RectTransform r)
        {
            var k=World.gear;
            Write(r,-32,$"{World.captain}     /     {World.xp} of {World.level*70} XP     /     {World.talents} talents     /     Purchase once to own",17,Accent);
            void Item(int slot,int index,string name,int selected)
            {
                bool owned=(World.purchased[slot]&(1<<index))!=0;
                Put(slot,index,name+(owned?"":"   "+(25+index*15)),()=>World.Equip(slot,index),index==selected);
            }
            void Put(int row,int column,string name,Action act,bool on=false)=>
                Slim(Button(r,name,Top,-408+column*272,-82-56*row,254,()=>Change(act),on),50);
            for(int i=0;i<4;i++)
            {
                Item(0,i,((Weapon)i).ToString(),k.weaponGrade==Grade.Plain?(int)k.weapon:-1);
                if(i<3)Item(1,i,((Launcher)i).ToString(),k.rangedGrade==Grade.Plain?(int)k.ranged:-1);
                Item(2,i,((Mail)i).ToString(),k.mailGrade==Grade.Plain?(int)k.mail:-1);
                int stat=i;
                Put(4,i,new[]{"Power","Weapon skill","Focus","Riding"}[i]+"   "+new[]{k.power,k.skill,k.focus,k.riding}[i]+"  +",()=>World.Train(stat));
                Put(5,i,Marches.Crafts[i]+"   "+World.craft[i]+"  +",()=>World.Train(stat+4));
            }
            Put(1,3,"Crest   "+(k.crest+1),()=>k.crest=(k.crest+1)%3);
            Put(3,0,"Helm    "+(k.helm?"On":"Off"),()=>k.helm=!k.helm);
            Put(3,1,"Boots    "+(k.boots?"On":"Off"),()=>k.boots=!k.boots);
            Put(3,3,"Banner color",()=>World.banner=(World.banner+1)%Marches.Banners.Length);
            Put(3,2,"Art    "+World.art,()=>World.art=Next(World.art));
            Write(r,-404,$"Wearing   {World.Wearing(0)}   /   {World.Wearing(1)}   /   {World.Wearing(2)}   /   {World.Wearing(3)}",15,Quiet);
        }

        void Council(RectTransform r)
        {
            var left=Box(r,Middle,-284,0,556,404,"1A3540");
            var right=Box(r,Middle,284,0,556,404,"1A3540");
            bool free=World.side==House.Free;
            Write(left,-30,(free?"YOUR OWN BANNER":"HOUSE "+World.side.ToString().ToUpperInvariant())+"    /    "+(free?"RULER":World.marshal?"MARSHAL":"CAPTAIN"),22,Accent);
            Write(left,-64,$"{World.Fiefs} fiefs    /    {World.Holds} of 3 keeps"+(World.spouse>=0?"    /    Married to "+World.lords[World.spouse].name:""),16,Quiet);
            int row=0;
            void Row(params (string text,Action act,bool on)[] cells)
            {
                float w=(528f-(cells.Length-1)*8)/cells.Length;
                for(int i=0;i<cells.Length;i++)
                {
                    var act=cells[i].act;
                    Slim(Button(left,cells[i].text,Top,-264+w*.5f+i*(w+8),-106-row*50,w,()=>Change(act),cells[i].on),45);
                }
                row++;
            }
            for(int i=0;i<3;i++)
            {
                var house=(House)i;
                if(house==World.side) continue;
                int calm=World.peaceUntil[i]-World.day;
                Row(($"House {house}   /   "+(calm>0?$"Break truce ({calm} days)":"At war. Buy truce   "+World.TruceCost(house)),()=>World.Diplomacy(house),false));
            }
            if(World.Ruler)
            {
                Row(("Law   /   "+World.law,World.Decree,false),("Tax rate   /   "+World.tax,World.marshal?World.Govern:()=>{World.marshal=true;World.Govern();},false));
                Row(("Hold a feast   100 and 2 wine",World.Host,false));
            }
            else Row(("Become marshal   /   30 renown",World.Govern,true));
            bool other=World.Site.owner!=World.side && World.Site.owner!=House.Free;
            var swear=("Swear to House "+World.Site.owner,(Action)(()=>World.Swear(World.Site.owner)),false);
            var raise=("Raise your own banner   30",(Action)World.Renounce,false);
            if(other && !free) Row(swear,raise); else if(other) Row(swear); else if(!free) Row(raise);
            Row(("Difficulty   /   "+Marches.TrialName(World.trial),()=>{World.trial=Next(World.trial);World.message=Marches.TrialUse(World.trial);},false));
            Write(left,-388,World.Ruler?"Law: "+Marches.LawUse(World.law):"A marshal sets laws and taxes.",14,Quiet,26);
            Write(right,-30,"NEWS",18,Accent);
            for(int i=0;i<World.news.Count;i++) Wrap(right,-72-i*41,World.news[i],15,Cream,524,38);
            if(World.news.Count==0) Write(right,-80,"No news has reached you yet.",16,Quiet);
        }
    }
}
