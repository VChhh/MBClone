using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class BattleHud
    {
        public bool Overlay {get;private set;}
        RectTransform minimap;
        Text orderText;
        readonly List<RectTransform> dots=new();
        const string Dark="0B202AF8", Quiet="A8C3C7";
        public void Camp()
        {
            Overlay=false;
            var r=Page("Camp",new(0,.5f),324,0,520,650);
            Box(r,Top,0,-2,520,4,Accent);
            Box(r,Top,0,-43,18,18,Accent).localRotation=Quaternion.Euler(0,0,45);
            Box(r,Top,-75,-43,96,2,"E5B361");
            Box(r,Top,75,-43,96,2,"E5B361");
            Write(r,-84,"T H E   E M B E R   P A S S",17,Accent);
            Write(r,-139,"BRIARWATCH",52,Cream,75);
            Write(r,-203,"Choose your company. Take the field.",18,Quiet);
            Button(r,"Campaign",Top,0,-268,434,OpenWorld,true);
            Button(r,"Custom battle",Top,0,-337,434,()=>{battle.RecallPlan();Setup();});
            Button(r,"Quick battle",Top,-111,-406,212,()=>battle.Quick());
            Button(r,"Practice",Top,111,-406,212,()=>battle.Quick(true));
            Button(r,"Duel",Top,-111,-475,212,()=>battle.Quick(duel:true));
            Button(r,"Quit",Top,111,-475,212,()=>Application.Quit());
            Button(r,"Tutorial",Top,-111,-544,212,battle.Learn,!Options.Taught);
            Button(r,"Options",Top,111,-544,212,()=>OptionsPage(Camp));
            Write(r,-610,"ENTER    Quick battle        /        T    Practice",15,Quiet);
        }

        RectTransform Page(string title,Vector2 anchor,float x,float y,int width,int height)
        {
            if(menu) {menu.gameObject.SetActive(false); UnityEngine.Object.Destroy(menu.gameObject);}
            menu=Stretch(safe,title);
            Image(menu,Overlay || battle.Finished ? "0B1C2780" : "0D27341A");
            return Box(menu,anchor,x,y,width,height,Dark);
        }

        void Write(Transform r,float y,string caption,int size=18,string color=Cream,int height=40)
        {
            Label(r,Top,0,y,((RectTransform)r).sizeDelta.x-20,height,size,color).text=caption;
        }

        void Results(Phase state)
        {
            bool paused=state==Phase.Paused,loot=!paused && !battle.InTown && battle.OnExpedition && World!=null && World.haul.Count>0;
            var card=Page("Report",Middle,0,0,610,loot?580:510);
            Box(card,Top,0,-2,610,4,Accent);
            Write(card,-48,"B R I A R W A T C H",16,Accent);
            Write(card,-107,paused?"PAUSED":state==Phase.Lost?"DEFEAT":battle.Dummy?"TARGET DOWN":"VICTORY",46,Cream,70);
            if(battle.InTown)
            {
                Write(card,-200,"Take your time. No days pass while you visit.",18,Quiet);
                Button(card,"Resume",Top,0,-290,450,battle.TogglePause,true);
                Button(card,"Options",Top,0,-359,450,()=>OptionsPage(()=>SetScreen(battle.State)));
                Button(card,"Return to the map",Top,0,-428,450,battle.Restart);
                return;
            }
            Write(card,-181,$"{battle.Kills} defeats    /    {battle.DamageDealt} damage    /    {battle.Elapsed:0.0} s",19);
            Write(card,-222,$"Allied losses   {battle.LostGuard}       Enemy losses   {battle.RaiderLoss}",17,Quiet);
            Write(card,-274,paused?battle.Withdrawing?battle.WithdrawalGoal:battle.Leaderless?"You are down. The company can finish this without you.":battle.CanBreakOff?battle.Pressed?"The enemy is too close to break off. Giving up counts as a defeat.":"Break off to keep your survivors. You can fight on from the map.":battle.OnExpedition?"Leaving counts as a defeat.":"Orders and combat are frozen.":battle.Report,16,Accent,65);
            if(paused && battle.OrdersAvailable)
            {
                Button(card,"Resume",Top,-115,-350,220,battle.TogglePause,true);
                Button(card,"Field orders",Top,115,-350,220,FieldOrdersPage);
            }
            else if(paused) Button(card,"Resume",Top,0,-350,450,battle.TogglePause,true);
            else Button(card,battle.OnExpedition?"Return to the map":"Return to camp",Top,0,-350,450,battle.Restart,true);
            if(paused && battle.CanBreakOff)
            {
                Button(card,"Options",Top,-155,-419,140,()=>OptionsPage(()=>SetScreen(battle.State)));
                Button(card,"Break off",Top,0,-419,150,()=>{if(battle.Pressed) SetScreen(battle.State);else battle.BreakOff();});
                Button(card,"Give up",Top,155,-419,140,battle.Restart);
                Write(card,-477,"ESC    Resume",15,Quiet);
                return;
            }
            if(paused) Button(card,"Options",Top,-115,-419,220,()=>OptionsPage(()=>SetScreen(battle.State)));
            else if(!battle.Dummy) Button(card,"Battle report",Top,-115,-419,220,ReportPage);
            if(loot) Button(card,$"Share the spoils   /   {World.shares} of {World.haul.Count}",Top,0,-488,450,()=>SpoilsPage(()=>SetScreen(battle.State)),true);
            Button(card,paused?battle.Leaderless?"Skip to the end":"Leave battle":"Quit",Top,paused || !battle.Dummy?115:0,-419,paused || !battle.Dummy?220:450,()=>{if(!paused)Application.Quit();else if(battle.Leaderless)battle.Decide();else battle.Restart();});
            Write(card,loot?-546:-477,paused?"ESC    Resume     /     R    Leave":"ENTER    Continue",15,Quiet);
        }

        static T Next<T>(T v) where T:struct,Enum => (T)Enum.ToObject(typeof(T),
            (Convert.ToInt32(v)+1)%Enum.GetValues(typeof(T)).Length);

        public void Setup()
        {
            Overlay=true;
            var panel=Page("Custom battle",Middle,0,0,1180,672);
            var plan=battle.Plan;
            var hero=plan.captain;
            Write(panel,-46,"CUSTOM BATTLE",32);
            Write(panel,-86,"Select an option to cycle it. The captain takes one allied slot.",16,Quiet);
            RectTransform Column(int index,string title)
            {
                var col=Box(panel,Top,(index-1)*380,-342,362,442,"19353F");
                Write(col,-31,title,17,Accent);
                return col;
            }
            var rules=Column(0,"BATTLEFIELD");
            void Pick(RectTransform col,int row,string text,Action change)
            {
                bool tight=col==rules;
                var b=Button(col,text,Top,0,tight?-76-row*48:-88-row*62,322,()=>{change();plan.Validate();Setup();});
                if(tight) Slim(b,43);
            }
            Pick(rules,0,"Objective    /    "+plan.goal,()=>plan.goal=Next(plan.goal));
            Pick(rules,1,"Terrain    /    "+plan.region,()=>plan.region=Next(plan.region));
            Pick(rules,2,"Time    /    "+plan.hour,()=>plan.hour=Next(plan.hour));
            Pick(rules,3,"Weather    /    "+plan.weather,()=>plan.weather=Next(plan.weather));
            Pick(rules,4,"Enemy skill    /    "+plan.difficulty,()=>plan.difficulty=Next(plan.difficulty));
            Pick(rules,5,"Reserve waves    /    "+plan.waves,()=>plan.waves=(plan.waves+1)%4);
            Pick(rules,6,"Guard    /    "+(plan.manualBlock?"Manual":"Assisted"),()=>plan.manualBlock=!plan.manualBlock);
            Pick(rules,7,"Friendly fire    /    "+(plan.friendlyFire?"On":"Off"),()=>plan.friendlyFire=!plan.friendlyFire);
            var forces=Column(1,"COMPANIES");
            void Troops(int row,Roster roster,bool ally)
            {
                int limit=ally?BattlePlan.Most-1:BattlePlan.Most;
                var house=ally?plan.allied:plan.opposing;
                Pick(forces,row,$"{(ally?"Allies":"Rivals")}    /    {house}    /    {roster.Total+(ally?1:0)}",()=>
                {
                    if(ally)plan.allied=Next(house);
                    else {plan.opposing=Next(house);if(plan.opposing==plan.allied)plan.opposing=Next(plan.opposing);}
                });
                for(int j=0;j<4;j++)
                {
                    int index=j;
                    float x=j%2==0?-82:82;
                    float y=-88-(row+1+j/2)*62;
                    string label=new[]{"Foot","Archers","Riders","Mages"}[j];
                    Label(forces,Top,x,y,94,44,14,Cream).text=$"{label} {roster[j]}";
                    // Large divisions change by five at a time.
                    void Adjust(int n)
                    {
                        if(roster[index]>=20+(n<0?5:0)) n*=5;
                        roster[index]+=Mathf.Min(n,limit-roster.Total);Setup();
                    }
                    Button(forces,"-",Top,x-62,y,34,()=>Adjust(-1));
                    Button(forces,"+",Top,x+62,y,34,()=>Adjust(1));
                }
            }
            Troops(0,plan.friends,true);
            Troops(3,plan.enemies,false);
            var kit=Column(2,"CAPTAIN");
            Pick(kit,0,"Class    /    "+hero.calling,()=>hero.Choose(Next(hero.calling)));
            Pick(kit,1,"Weapon    /    "+hero.weapon,()=>hero.weapon=Next(hero.weapon));
            Pick(kit,2,"Ranged    /    "+hero.ranged,()=>hero.ranged=Next(hero.ranged));
            Pick(kit,3,"Armor    /    "+hero.mail,()=>hero.mail=Next(hero.mail));
            Pick(kit,4,"Crest    /    "+new[]{"Sun","Ivory","Night"}[hero.crest],()=>hero.crest=(hero.crest+1)%3);
            bool hold=plan.goal==Goal.Hold;
            if(hold)Button(kit,"Raid engines    /    "+(plan.raidWorks?"On":"Off"),Top,85,-398,166,()=>{plan.raidWorks=!plan.raidWorks;Setup();});
            Button(kit,"Field equipment",Top,hold?-85:0,-398,hold?166:322,()=>KitPage(false));
            Button(panel,"Camp",Top,-512,-612,104,()=>{plan.Store();Camp();});
            Button(panel,"12 vs 12",Top,-396,-612,118,()=>Preset(6,3,1,1));
            Button(panel,"50 vs 50",Top,-272,-612,118,()=>Preset(27,12,6,4));
            Button(panel,"100 vs 100",Top,-141,-612,132,()=>Preset(54,24,13,8));
            Button(panel,plan.deploy?"Edit deployment":"Set formation",Top,33,-612,205,()=>FormationPage());
            Button(panel,plan.goal==Goal.Duel?"Start duel":$"Deploy   {plan.friends.Total+1} vs {plan.enemies.Total}",Top,346,-612,408,()=>{plan.Store();battle.Begin(false);},true);
            void Preset(int foot,int bows,int cavalry,int mages)
            {
                plan.friends=new Roster(foot,bows,cavalry,mages);
                plan.enemies=new Roster(foot+1,bows,cavalry,mages);
                plan.goal=Goal.Rout;Setup();
            }
        }

        void BuildTacticalMap()
        {
            minimap=Box(play,new(0,1),192,-268,346,508,Dark);
            Box(minimap,Top,0,-163,290,290,"29444A");
            Box(minimap,Top,0,-163,1,290,"58716E");
            Box(minimap,Top,0,-163,290,1,"58716E");
            orderText=Label(minimap,Top,0,-405,335,184,14,Cream);
            minimap.gameObject.SetActive(false);
        }

        void RefreshMap()
        {
            if(minimap.gameObject.activeSelf!=battle.Tactical) minimap.gameObject.SetActive(battle.Tactical);
            if(!battle.Tactical) return;
            int n=0;
            float scale=136/battle.Field.Span;
            void Dot(Vector3 p,string color,float size)
            {
                if(n==dots.Count) dots.Add(Box(minimap,Top,0,0,9,9,Accent));
                var dot=dots[n++];
                dot.gameObject.SetActive(true);
                dot.GetComponent<Image>().color=Tint(color);
                dot.sizeDelta=Vector2.one*size;
                p-=battle.Field.Middle;
                dot.anchoredPosition=new Vector2(scale*p.x,scale*p.z-163);
            }
            // High ground and trees first, so that everybody is drawn on top of them.
            foreach(var h in battle.Field.Hills) Dot(battle.Field.Center+new Vector3(h.at.x,0,h.at.y),"4B6A55",h.radius*1.5f*scale);
            foreach(var g in battle.Field.Groves) Dot(battle.Field.Center+new Vector3(g.x,0,g.y),"1E3A34",9*scale);
            if(battle.Plan.goal is Goal.Siege or Goal.Hold or Goal.Control or Goal.Defend) Dot(battle.Field.Objective,Accent,19);
            foreach(var cart in battle.Field.Wagons)
                Dot(cart.at,cart.loads==0?"625348":cart.danger>0?"FF684B":"FFCD60",14);
            if(battle.Raiding)
            {
                Dot(battle.Field.Door,Accent,15);
                if(battle.Ram!=null)Dot(battle.Ram.Position,"FFCD60",14);
                if(battle.Tower!=null)Dot(battle.Tower.Position,"FFCD60",14);
                if(battle.Engine!=null)Dot(battle.Engine.Position,"FFCD60",14);
            }
            var d=battle.Orders(battle.Selected);
            foreach(var u in battle.Units)
            {
                if(!u.Present || u.Team==Company.Raider && !battle.Spotted(u)) continue;
                bool marked=u.Team==Company.Raider && d.Priority==u.Division;
                if(marked) Dot(u.Position,Accent,15);
                Dot(u.Position,u==battle.Player?Cream:u.Cloth,u==battle.Player?14:8);
            }
            if(d.Order is Order.Hold or Order.Advance or Order.Withdraw) Dot(d.Point,Accent,11);
            for(int i=n;i<dots.Count;i++) dots[i].gameObject.SetActive(false);
            string K(string id)=>battle.Controls.Name(id);
            orderText.text=$"{battle.Selected}  /  {d.Order}  /  {d.Shape}  /  {d.Interval:0.0}m\n"+
                $"{K("Cohort")}  Group     {K("Ranks")}  Shape     {K("Gap")}  Spacing\n{K("Order0")}  Charge    {K("Order1")}  Follow    {K("Order2")}  Hold here\n{K("Order3")}  Advance    {K("Order4")}  Back    {K("Order5")}  Retreat\n{K("Volley")}  Fire control      {K("Saddle")}  Mounts      {K("Split")}  Split\n{K("Face")}  Face this way      {K("Lead")}  {(battle.Delegated?"Take command back":"Hand over command")}\n"+
                (battle.Controls.Pad?"LB + X   One pass     LB + ↓   Volley fire":$"{K("RideThrough")}  One pass      {K("Salvo")}  Volley fire")+"\n"+
                (battle.PreparingVolley(battle.Selected)?"Volley ready":battle.Delegated || d.Led?"Your lieutenant commands":d.HoldFire?"Hold fire":"Fire at will")+"   /   "+battle.OpponentPlan+"\n"+
                (d.Priority==Group.All?"Aim at a division to charge it":"Target   /   "+d.Priority);
        }
    }
}
