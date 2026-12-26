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
            try{Chronicle.Save(CampaignPath,World); SaveProblem=null;ArchiveByDay();return true;}
            catch(Exception e)
            {
                Debug.LogWarning("The campaign was not saved. "+e.Message);
                SaveProblem="The campaign could not be saved. Check the free space on your disk.";
                return false;
            }
        }

        public void Depart(Operation mission)=>Depart(mission,false);
        public void Depart(Operation mission,bool raidWorks,int traveler=-1)
        {
            if(State!=Phase.Ready || World==null || !World.Plan(mission,Plan,traveler) || !SaveWorld())return;
            Archive(0);
            Plan.raidWorks=raidWorks && mission==Operation.Meet && Plan.goal==Goal.Hold;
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
            CompanyTies(won);
            DeserterLosses(!won);
            var losses=Losses();
            if(!won && World.foe>=0 && operation is Operation.Meet or Operation.Sally or Operation.Waylay)
                foreach(var u in units)
                    if(!u.Alive && u.Team==Company.Guard && u.Champion>=0 && World.SeizeCompanion(u.Champion,World.foe))break;
            // A lord who was struck down is taken. One who rode away has an even chance.
            var enemy=units.Find(u=>u.Lord>=0 && u.Lord==World.foe);
            bool caught=!enemy || !enemy.Alive || !enemy.Routed || Kills%2==0;
            World.subdued=Subdued.Copy();
            string cargo=World.ResolveCart(Plan,won,Field.LoadsLeft);
            World.Finish(operation,won,operation==Operation.Bout?won?Plan.waves+1:Wave-1:Kills,Wounded,losses,!Player.Alive,caught:caught,recovered:won && !Plan.arena && !InService?RecoverField():null);
            if(cargo!=null)World.message+="   /   "+cargo;
            Report=SaveWorld()?World.message:SaveProblem;
        }

        // Soldiers who fell on the player's side. Named allies are sent home to recover.
        Roster Losses()
        {
            var losses=new Roster(0,0);
            foreach(var unit in units)
            {
                if(unit.Team!=Company.Guard || unit==Player || unit.Alive || unit.Summoned) continue;
                if(unit.Service is {sworn:true} companion){companion.returns=World.day+3;continue;}
                if(unit.Service!=null)unit.Service.fell=true;
                if(unit.ReliefFor>=0 && unit.Lord<0)
                {
                    var lord=World.lords[unit.ReliefFor];
                    lord.men=Mathf.Max(0,lord.men-1);
                }
                else if(unit.Champion>=0) World.Injured(unit.Champion);
                else if(unit.Lord>=0) World.Wounded(unit.Lord);
                else losses[(int)unit.Division-1]++;
            }
            return losses;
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
            land=null;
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
                    Button(r,pages[i],Top,-413+118*i,-49,112,()=>{smelting=null;tab=index;WorldPage();},tab==i);
                }
                Button(r,"Slot "+battle.Slot,Top,530,-49,108,()=>SlotsPage());
            }
            if(World==null){Write(r,-250,battle.SaveProblem,16,Accent);return;}
            Write(r,-111,$"Day {World.day}, {World.Sky}    /    {World.crowns} crowns    /    Company {World.Size} of {World.Limit}    /    Level {World.level}    /    Renown {World.renown}    /    Keeps {World.Holds} of 3    /    Food {World.Food}    /    Morale {World.morale}",16);
            Box(r,Top,0,-142,1136,2,"365661");
            var content=Box(r,Top,0,-371,1138,428,"122C36");
            // Counters and people are only found inside a settlement.
            if(World.afield && tab is 3)
            {
                Write(content,-190,"You are in open country. March to a settlement first.",20,Quiet);
                Button(content,"Back to the map",Top,-155,-250,290,()=>{tab=0;WorldPage();},true);
                Button(content,"Price book",Top,155,-250,290,()=>PriceBook());
            }
            else switch(tab)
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

        void CompanyPage(RectTransform r)
        {
            Label(r,Top,-171,-34,757,50,15,Accent).text=$"{(World.afield?0:World.Site.stock)} volunteers    /    {World.Wages} crowns and {World.Rations} food daily    /    {World.drill} training points    /    Fit {World.ReadyCount}    /    Wounded {World.wounded.Count}"+
                (World.wounded.Count>0?$"    /    Next return on day {World.NextReturn}":"");
            if(!battle.InTown)Slim(Button(r,"Field book",Top,286,-34,154,()=>RollPage(0)),40);
            if(!battle.InTown)Slim(Button(r,"Ambitions",Top,462,-34,184,AmbitionPage,World.ambition!=Ambition.None),40);
            for(int i=0;i<4;i++)
            {
                int n=i;
                float x=-417+278*i;
                var t=World.troops;
                var kin=World.Kin(i);
                string mix=World.Mix(i);
                var p=Box(r,Top,x,-196,258,262,"1C3944");
                int recovering=0;
                foreach(var patient in World.wounded)if(patient.kind==n) recovering++;
                Write(p,-28,new[]{"Infantry","Archers","Cavalry","Mages"}[i]+"    "+t[i]+(recovering>0?$"    /    Wounded {recovering}":""),17);
                if(mix!="") Write(p,-69,mix,12,Accent,18);
                Write(p,mix==""?-60:-51,$"{t.Recruits(i)} {Marches.RankName(kin,i,0)}   {t.veterans[i]} {Marches.RankName(kin,i,1)}   {t.elites[i]} {Marches.RankName(kin,i,2)}",12,Quiet);
                Slim(Button(p,"Hire    "+World.HiringFee(i),Top,0,-104,230,()=>Change(()=>World.Hire(n)),true),50);
                Slim(Button(p,"Promotion tree   /   "+DivisionName(i),Top,0,-162,230,()=>PromotionTree(n)),50);
                if(i==0) Slim(Button(p,"Field equipment",Top,0,-220,230,()=>KitPage(true)),50);
                else Slim(Button(p,i==3?"Convert an archer":"Convert infantry",Top,0,-220,230,()=>Change(()=>World.Promote(n))),50);
            }
            Write(r,-346,"Veteran: 1 training point.  Elite: 2.  Convert: 10 crowns and 1.   Companions:  "+Companions(),15,Quiet);
            if(!battle.InTown)
                Button(r,"Formation   /   "+(World.drilled?"Drilled":"Default"),Top,-420,-394,268,()=>Ranks(World.formation,World.troops,true,
                    ()=>Change(()=>World.drilled=false),()=>Change(()=>{World.drilled=true;World.message="The company will deploy as drilled.";})));
            Button(r,"Companions",Top,-140,-394,268,RetinuePage);
            int lords=0;foreach(int _ in World.Kept()) lords++;
            Button(r,$"Prisoners   /   {World.captives+lords}",Top,140,-394,268,PrisonPage);
            Button(r,"Morale and money",Top,420,-394,268,StatePage);
        }

        string Companions()
        {
            string text="";
            if(World.Retinue>5) return World.Retinue+" with you";
            for(int i=0;i<Marches.Friends;i++)
                if(World.Has(i)) text+=(text==""?"":"   ")+Notables.Pal(i);
            return text==""?"none yet":text;
        }

        void Market(RectTransform r)
        {
            Write(r,-18,$"{World.Site.name}   /   {World.Site.stock} market supplies   /   Wagons {World.Load} of {World.Wagons}",17,Accent);
            for(int i=0;i<Marches.Goods;i++)
            {
                int n=i;float x=-376+376*(i%3),y=-66-i/3*63;
                var p=Box(r,Top,x,y,360,59,"1C3944");
                Label(p,Top,-86,-29,176,54,16,Cream).text=$"{(TradeGood)i}    /    {World.cargo[i]} held"+(Marches.Exports(World.here,World.Site.type,i)?"\nLocal":Marches.Edible(i)?"\nFood":"");
                Slim(Button(p,"Buy    "+World.Price(n),Top,48,-29,86,()=>Change(()=>World.Trade(n,true)),true),44);
                Slim(Button(p,"Sell    "+World.Offered(World.Price(n)),Top,136,-29,86,()=>Change(()=>World.Trade(n,false))),44);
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
                Cell(0,i,4,new[]{"Cob","Courser   fast, light","Destrier   slow, tough"}[i]+(owned?"":"   "+(60+i*45)),()=>World.BuyHorse(n),(int)World.gear.breed==i);
            }
            Cell(0,3,4,$"Spare horse   {Marches.HorsePrice}   /   {World.herd} led",World.BuySpare,World.herd>0);
            int shop=World.shops[World.here];
            if(World.Site.type!=SiteType.Town) Wrap(r,-308,"Workshops and caravans are bought in towns.",15,Quiet,900,40);
            else
            {
                if(shop!=0)
                {
                    Cell(1,0,3,$"Sell the {((Shop)shop).ToString().ToLowerInvariant()}   {Marches.ShopCost/2}   /   +{World.Takings(World.here)} daily",()=>World.OpenShop(Shop.None));
                    Slim(Button(r,"Warehouse",Top,0,-308,362,WarehousePage,true),46);
                }
                else for(int i=1;i<4;i++){int n=i;Cell(1,i-1,4,$"{(Shop)n}   {Marches.ShopCost}",()=>World.OpenShop((Shop)n));}
                Slim(Button(r,"Caravans   /   "+World.convoys.Count,Top,shop!=0?376:421,-308,shop!=0?362:269,CaravanPage),46);
            }
            int fine=World.bounty[(int)World.Site.owner];
            int cells=2+(fine>0?1:0)+(World.herd>0?1:0);
            Cell(2,0,cells,"Steal goods",World.Steal);
            Cell(2,1,cells,"Sell gear from your pack",()=>tab=5);
            if(World.herd>0) Cell(2,2,cells,"Sell a spare horse   "+Marches.HorseSale,World.SellSpare);
            if(fine>0) Cell(2,cells-1,cells,"Pay your fine   "+fine,World.PayFine);
            if(World.Site.type==SiteType.Town)
            {
                Slim(Button(r,"Guild bank",Top,-375,-406,362,BankPage),36);
                Slim(Button(r,"Forge",Top,0,-406,362,()=>ForgePage()),36);
            }
            else Label(r,Top,-180,-406,715,36,15,Quiet).text="Local goods are cheap. Selling a lot in one place lowers its price for a while.";
            Slim(Button(r,"Price book",Top,375,-406,362,()=>PriceBook()),36);
        }

        // Land of the player's side: what each place earns, who runs it and what can be built.
        int estate=-1, heir, estatePage;
        void Holdings(RectTransform r)
        {
            var mine=new List<int>();
            for(int i=0;i<Marches.Sites;i++) if(World.places[i].owner==World.side) mine.Add(i);
            if(!mine.Contains(estate)) estate=mine.Contains(World.here)?World.here:mine.Count>0?mine[0]:-1;
            Label(r,Top,-380,-22,360,36,16,Accent).text=$"+{World.Income} crowns, -{World.Wages} wages daily";
            const int shown=11;
            int pages=(mine.Count+shown-1)/shown,leaf=pages>1?Mathf.Clamp(estatePage,0,pages-1):0;
            float step=Mathf.Min(42,346f/Mathf.Max(1,Mathf.Min(shown,mine.Count)));
            for(int k=leaf*shown;k<mine.Count && k<(leaf+1)*shown;k++)
            {
                int i=mine[k];
                var row=Button(r,$"{World.places[i].name}   /   {World.Defenders(i)} men   /   +{World.Yield(i)}{(World.loyal[i]<Marches.Restless?"   /   !":"")}",Top,-380,-62-k%shown*step,360,()=>{estate=i;WorldPage();},i==estate);
                Slim(row,step-4);
            }
            if(pages>1) Slim(Button(r,$"More   /   {leaf+1} of {pages}",Top,-380,-406,360,()=>{estatePage=(leaf+1)%pages;WorldPage();}),32);
            var p=Box(r,Middle,190,0,740,408,"1A3540");
            if(estate<0){Write(p,-180,"Your side holds no land.",18,Quiet);return;}
            int site=estate;
            var place=World.places[site];
            Write(p,-22,place.name,24);
            string holder=World.fief[site]?"Your fief":World.grant[site]>=0?"Held by "+World.lords[World.grant[site]].name:World.Ruler?"Under your rule":"Held by the house";
            Write(p,-72,$"{Marches.PeopleName(Marches.Origin(site))}   /   {Marches.MoodOf(World.loyal[site])}   /   Loyalty {World.loyal[site]}, heading for {World.Devotion(site)}",15,World.loyal[site]<Marches.Restless?Accent:Quiet);
            Write(p,-49,$"{holder}   /   Prosperity {place.prosperity} of {World.Wealth(site)}   /   Defenders {place.troops} of {World.Quarters(site)}{(World.posted[site].Total>0?$"   /   Your soldiers {World.posted[site].Total}":"")}",16,Quiet);
            if(!World.Rules(site)){Wrap(p,-190,"Only a ruler or the holder of a fief gives orders here. Win land in battle or become marshal.",18,Cream,620,80);return;}
            Slim(Button(p,"Militia",Top,262,-22,164,()=>MilitiaPage(site),World.Serving(site)!=null),34);
            int n=0;
            foreach(var w in new[]{Works.Market,Works.Granary,Works.Barracks,Works.Walls})
            {
                if(!World.Fits(site,w)) continue;
                float x=n%2==0?-182:182,y=-112-n++/2*74;
                bool built=World.Built(site,w),rising=World.rising[site]==(int)w;
                Slim(Button(p,built?$"{w}   built":rising?$"{w}   ready on day {World.ready[site]}":$"Build {w.ToString().ToLowerInvariant()}   {Marches.WorkCost(w)}",Top,x,y,352,()=>Change(()=>World.Build(site,w)),built),46);
                Label(p,Top,x,y-34,352,24,14,Quiet).text=Marches.WorkUse(w);
            }
            int g=World.governor[site];
            Slim(Button(p,"Governor   /   "+(g<0?"none":Notables.Pal(g)),Top,-182,-258,352,()=>Change(()=>World.Appoint(site))),44);
            if(site==World.here && !World.afield) 
            {
                Slim(Button(p,"Reinforce   45",Top,92,-258,172,()=>Change(World.Fortify)),44);Slim(Button(p,"Garrison",Top,272,-258,172,()=>ExchangePage(-1)),44);
                Slim(Button(p,$"Give bread   {Marches.Bread} grain",Top,-182,-306,352,()=>Change(World.Feed)),44);
                Slim(Button(p,"Punish the ringleaders",Top,182,-306,352,()=>Change(World.Punish)),44);
            }
            if(World.Ruler && World.grant[site]<0 && !Marches.Capital(site))
            {
                var lords=new List<int>();
                for(int i=0;i<World.lords.Length;i++) if(World.lords[i].house==World.side && Array.IndexOf(World.grant,i)<0) lords.Add(i);
                for(int i=0;i<Marches.Friends;i++) if(World.CanInvest(i)) lords.Add(Marches.LordBase+i);
                if(lords.Count>0)
                {
                    int to=lords[heir%lords.Count];
                    if(to>=Marches.LordBase) Slim(Button(p,$"Make {Notables.Pal(to-Marches.LordBase)} a lord here   {Marches.InvestCost}",Top,-182,-354,352,()=>Change(()=>World.Invest(to-Marches.LordBase,site)),true),44);
                    else Slim(Button(p,$"Grant to {World.lords[to].name}   /   favor {World.lords[to].favor}",Top,-182,-354,352,()=>Change(()=>World.Grant(site,to))),44);
                    Slim(Button(p,"Another lord",Top,182,-354,352,()=>{heir++;WorldPage();}),44);
                }
            }
            Wrap(p,-392,"A governor adds income and recruits, and stays behind when you march.",14,Quiet,700,30);
        }

        // Loot on the left, and what to do with the selected piece on the right.
        int picked;
        Item smelting;
        void PackPage(RectTransform r)
        {
            Label(r,Top,World.haul.Count>0?-330:-205,-28,World.haul.Count>0?440:700,40,17,Accent).text=$"PACK    /    {World.pack.Count} of {Marches.PackSize}"+(World.haul.Count>0?"":"    /    Quality runs from worn to master");
            if(World.haul.Count>0) Slim(Button(r,$"Share the spoils   /   {World.shares}",Top,20,-28,250,()=>SpoilsPage(WorldPage),true),42);
            for(int i=0;i<World.pack.Count;i++)
            {
                int n=i;
                Button(r,World.pack[i].Name,Top,-440+i%3*228,-86-i/3*66,218,()=>{smelting=null;picked=n;WorldPage();},picked==i);
            }
            if(World.pack.Count==0) Write(r,-200,"Your pack is empty.",18,Quiet);
            var side=Box(r,Middle,370,-14,380,388,"1A3540");
            bool any=picked<World.pack.Count;
            Write(side,-24,any?World.pack[picked].Name:"COMPANIONS",18,Accent);
            int row=0;
            // Room for the captain and every companion above the button that sells.
            float high=Mathf.Min(54,264f/(1+World.Retinue));
            void Line(int who)
            {
                var kit=who<0?World.gear:World.heroes[who].gear;
                if(high<40){Slim(Button(side,who<0?"You":Notables.Pal(who)+"   /   "+kit.weaponGrade+" "+kit.weapon,Top,0,-46-high*.5f-row++*high,350,()=>{if(any)Change(()=>World.Use(picked,who));}),high-2);return;}
                string state=who<0?"You":Notables.Pal(who)+$"  {World.heroes[who].level}"+(World.heroes[who].rest>0?$"  (rests {World.heroes[who].rest} days)":"");
                Slim(Button(side,$"{state}\n{kit.weaponGrade} {kit.weapon}, {kit.mailGrade} {kit.mail}{(who>=0 && World.heroes[who].rides?", "+kit.breed:"")}",Top,0,-46-high*.5f-row++*high,350,()=>{if(any)Change(()=>World.Use(picked,who));}),high-3);
            }
            Line(-1);
            for(int i=0;i<Marches.Friends;i++) if(World.Has(i)) Line(i);
            if(any) Slim(Button(side,"Sell   "+World.Resale(World.pack[picked]),Top,0,-354,350,()=>Change(()=>World.Sell(picked)),true),46);
            if(any && World.pack[picked].slot==0 && !World.afield && World.Welcome && World.Site.type==SiteType.Town)
            {
                var item=World.pack[picked];
                bool confirm=smelting==item;
                Slim(Button(r,confirm?"Confirm smelting   /   "+item.Name:"Smelt for one iron",Top,-205,-375,536,()=>
                {
                    if(!confirm){smelting=item;WorldPage();return;}
                    smelting=null;
                    Change(()=>World.Smelt(picked));
                }),48);
            }
            else Wrap(r,-386,"Select an item, then who should use it. Companions ride if you give them a horse, gain levels, and rest four days after a fall.",15,Quiet,690,44).rectTransform.anchoredPosition=new(-205,-386);
        }

        void Captain(RectTransform r)
        {
            var k=World.gear;
            Label(r,Top,0,-30,1080,44,17,Accent).text=$"{World.captain}     /     {World.xp} of {World.level*70} XP     /     {World.talents} talents     /     Purchase once to own";
            void Item(int slot,int index,string name,int selected)
            {
                bool owned=(World.purchased[slot]&(1<<index))!=0;
                Put(slot,index,name+(owned?"":"   "+(25+index*15)),()=>World.Equip(slot,index),index==selected);
            }
            void Put(int row,int column,string name,Action act,bool on=false)=>
                Slim(Button(r,name,Top,-408+column*272,-82-56*row,254,()=>Change(act),on),50);
            for(int i=0;i<4;i++) Item(2,i,((Mail)i).ToString(),k.mailGrade==Grade.Plain?(int)k.mail:-1);
            void Page(int row,int column,string name,Action open,bool on=false)=>
                Slim(Button(r,name,Top,-408+column*272,-82-56*row,254,open,on),50);
            Page(0,0,"Melee weapons",()=>ArmsPage(0));
            Page(0,1,"Ranged weapons",()=>ArmsPage(1));
            Page(0,2,"Armor pieces",PiecePage);
            Page(0,3,"Field equipment",()=>KitPage(true));
            void Small(int column,string name,Action open,bool on=false)=>Slim(Button(r,name,Top,-450+column*180,-138,170,open,on),50);
            Small(0,World.PerksWaiting>0?"Perks   /   "+World.PerksWaiting:"Perks",PerkPage,World.PerksWaiting>0);
            Small(1,"Weapon practice",PracticePage);
            Small(2,"Books",BooksPage);
            Small(3,"Record",RecordPage);
            Small(4,"Crest   "+(k.crest+1),()=>Change(()=>k.crest=(k.crest+1)%3));
            Small(5,"Banner color",()=>Change(()=>World.banner=(World.banner+1)%Marches.Banners.Length));
            // A talent raises a skill at once. The bar shows how close practice is to raising it.
            for(int i=0;i<8;i++)
            {
                int stat=i,value=World.Skill(i);
                float x=-408+i%4*272,y=-262-i/4*62;
                Slim(Button(r,Marches.Skills[i]+"   "+value+"  +",Top,x,y,254,()=>Change(()=>World.Train(stat))),44);
                var bar=Bar(r,0,0,254,6,"52C8B2");
                var track=(RectTransform)bar.transform.parent;
                track.anchorMin=track.anchorMax=Top;track.anchoredPosition=new(x,y-27);
                bar.rectTransform.localScale=new(value>=Marches.MostByUse?0:(float)World.effort[i]/Marches.Effort(value),1,1);
            }
            Write(r,-372,"Skills also grow with use: fight, cast, ride, lead, trade, tend the wounded and travel.",15,Quiet);
            Write(r,-404,$"Wearing   {World.Wearing(0)}   /   {World.Wearing(1)}   /   {World.Wearing(2)}   /   {World.Wearing(3)}",15,Quiet);
        }

        void Council(RectTransform r)
        {
            var left=Box(r,Middle,-284,0,556,404,"1A3540");
            var right=Box(r,Middle,284,0,556,404,"1A3540");
            bool rover=World.unsworn,free=World.side==House.Free && !rover;
            Write(left,-30,rover?World.Hired?"PAID BY HOUSE "+World.Employer.ToString().ToUpperInvariant():"INDEPENDENT":(World.cause>0?"THE CAUSE OF "+World.Claimant.ToUpperInvariant():free?"YOUR OWN BANNER":"HOUSE "+World.side.ToString().ToUpperInvariant())+"    /    "+(World.cause>0?"CAPTAIN":free?"RULER":World.marshal?"MARSHAL":"CAPTAIN"),22,Accent);
            Write(left,-60,$"{World.Fiefs} fiefs   /   {World.Holds} of 3 keeps   /   Honor {World.honor}   /   Right to rule {World.right}"+(World.spouse>=0?"   /   Married to "+World.lords[World.spouse].name:""),World.spouse>=0?13:15,Quiet);
            var rows=new List<(string text,Action act,bool on)[]>();
            void Row(params (string text,Action act,bool on)[] cells)=>rows.Add(cells);
            // Buttons that open a page instead of changing something.
            var opens=new HashSet<Action>{EnvoyPage,ArmyPage,LawPage};
            void Draw(int row,float step)
            {
                var cells=rows[row];
                float w=(528f-(cells.Length-1)*8)/cells.Length;
                for(int i=0;i<cells.Length;i++)
                {
                    var act=cells[i].act;
                    bool page=opens.Contains(act);
                    Slim(Button(left,cells[i].text,Top,-264+w*.5f+i*(w+8),-106-row*step,w,()=>{if(page) act(); else Change(act);},cells[i].on),step-5);
                }
            }
            (string,Action,bool) envoys=("Envoys and votes",EnvoyPage,World.motion!=Motion.None || World.call>=0);
            for(int i=0;i<3;i++)
            {
                var house=(House)i;
                if(house==World.side || World.Gone(house)) continue;
                int calm=World.peaceUntil[i]-World.day;
                if(World.Hired && World.Employer==house){Row(($"Contract until day {World.hiredUntil}   /   {World.hirePay} daily",()=>World.message=World.StoryGoal,true),("Break the contract",World.Quit,false));continue;}
                if(rover){Row(($"House {house}   /   "+(World.Hostile(house)?"Hostile":"No quarrel"),()=>World.Diplomacy(house),false));continue;}
                if(World.offer==i && calm<=0){Row(("Peace   /   "+World.OfferTitle,World.Accept,true),("Refuse",World.Refuse,false));continue;}
                if(World.Allied(house) || World.Trading(house)){Row(($"House {house}   /   "+(World.Allied(house)?$"Allied until day {World.alliedUntil[i]}":$"Trade pact until day {World.tradeUntil[i]}"),EnvoyPage,false));continue;}
                var truce=($"House {house}   /   "+(calm>0?$"Break truce ({calm} days)"+(World.Paid(house)!=0?$"   /   {World.Paid(house):+0;-0} a day":""):"At war. Buy truce   "+World.TruceCost(house)),(Action)(()=>World.Diplomacy(house)),false);
                if(calm>0 || !World.Ruler){Row(truce);continue;}
                Action terms=()=>TermsPage(house);
                opens.Add(terms);
                Row(truce,("Make terms",terms,false));
            }
            if(World.Ruler)
            {
                Row(($"Laws   /   {World.LawsInForce} in force",LawPage,false),("Tax rate   /   "+World.tax,World.marshal?World.Govern:()=>{World.marshal=true;World.Govern();},false));
                Row(("Hold a feast",World.Host,false),("The army",ArmyPage,World.summons!=Summons.None),("Envoys, votes",envoys.Item2,envoys.Item3));
            }
            else if(!rover) Row(($"Become marshal   /   {Marches.MarshalAt} renown",World.Govern,World.renown>=Marches.MarshalAt),envoys);
            bool other=!World.afield && World.Site.owner!=World.side && World.Site.owner!=House.Free;
            // Oaths cannot be taken back, so both are asked for twice.
            (string,Action,bool) Oath(House h,string text)=>(World.Vowed(h)?"Really?   "+text:text,()=>World.Vow(h),World.Vowed(h));
            var swear=Oath(World.Site.owner,"Swear to House "+World.Site.owner);
            var raise=Oath(House.Free,$"Raise your own banner   {Marches.BannerAt}");
            if(other && !free) Row(swear,raise); else if(other) Row(swear); else if(!free) Row(raise);
            (string,Action,bool) trial=("Difficulty   /   "+Marches.TrialName(World.trial),()=>{World.trial=Next(World.trial);World.message=Marches.TrialUse(World.trial);},false);
            if(free || rover) Row(trial); else Row(((World.Parting?"Really?   ":"")+"Leave House "+World.side,World.Part,World.Parting),trial);
            for(int i=0;i<rows.Count;i++) Draw(i,Mathf.Min(50,246f/Mathf.Max(1,rows.Count-1)));
            Write(left,-388,World.Ruler?"Lords remember what you decide without them.":rover?"Lords of any house may offer a contract. Meet them on the road or in their halls.":"A marshal sets laws and taxes.",14,Quiet,26);
            Write(right,-30,"NEWS",18,Accent);
            Slim(Button(right,"Sow discord",Top,169,-28,188,DiscordPage,World.Plotting),35);
            for(int i=0;i<World.news.Count;i++) Wrap(right,-72-i*41,World.news[i],15,Cream,524,38);
            if(World.news.Count==0) Write(right,-80,"No news has reached you yet.",16,Quiet);
        }
    }
}
