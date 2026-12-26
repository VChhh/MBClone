using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class BattleHud
    {
        readonly List<(Villager who,Text tag)> tags=new();
        GameObject[] combatOnly;
        Text hints;

        void PeoplePage(RectTransform r)
        {
            var log=Box(r,Middle,-226,0,662,404,"1C3944");
            Write(log,-28,"JOURNAL",18,Accent);
            Wrap(log,-78,World.StoryGoal,18,Cream,620,54);
            int line=0;
            void Entry(string text)=>Wrap(log,-140-line++*46,text,16,Quiet,620,44);
            if(World.courier>=0) Entry($"Dispatch: reach {World.places[World.courier].name} by day {World.due}");
            if(World.Quarreling) Entry($"{World.lords[World.quarrelA-1].name} and {World.lords[World.quarrelB-1].name} quarrel over {World.places[World.quarrelOver].name}. Speak with one of them before day {World.quarrelEnds}");
            foreach(var c in World.contracts) Entry(World.Describe(c));
            if(line==0) Entry("No other work. Ask the people you meet.");
            Button(log,World.courier>=0?"Dispatch under way":"Carry a dispatch",Top,-158,-366,300,()=>Change(World.Dispatch));
            Button(log,World.messengers.Count>0?"Messengers   /   "+World.messengers.Count:"Send a messenger",Top,158,-366,300,MessengerPage);

            var side=Box(r,Middle,340,0,436,404,"1C3944");
            Write(side,-28,World.afield?"ON THE ROAD":"IN "+World.Site.name.ToUpperInvariant()+"    /    STANDING "+World.standing[World.here],18,Accent);
            int row=0;
            var people=new List<int>(World.PeopleHere());
            // Companions who travel with the company always have a moment to talk.
            for(int i=0;i<Marches.Friends;i++) if(World.Has(i) && World.heroes[i].herald<=0) people.Add(Notables.Friend(i));
            people.AddRange(World.Followers());
            // A large company stands in a grid below the people of the place.
            int fellows=0,friends=people.FindAll(p=>Notables.Joins(p) && World.Has(Notables.Which(p))).Count;
            bool crowded=people.Count>7 && friends>3;
            int rows=crowded?people.Count-friends+(friends+2)/3:people.Count;
            float step=Mathf.Min(66,250f/(Mathf.Max(1,rows)-.5f));
            foreach(int who in people)
            {
                int person=who;
                bool lord=Marches.IsLord(who), friend=Notables.Joins(who) && World.Has(Notables.Which(who));
                if(crowded && friend) continue;
                Slim(Button(side,World.NameOf(who)+"    /    "+(lord?World.lords[who-Marches.LordBase].house+$" lord, {World.lords[who-Marches.LordBase].men} men":friend?Told(Notables.Which(who)):who<Marches.LordBase?Notables.Title(who):Brief(World.TitleOf(who))),
                    Top,0,-86-row++*step,396,()=>Talk(person)),Mathf.Min(56,step-4));
            }
            if(crowded) foreach(int who in people)
            {
                if(!Notables.Joins(who) || !World.Has(Notables.Which(who))) continue;
                int person=who,id=Notables.Which(who);
                // A star marks whoever has something to say.
                bool calls=World.heroes[id].mood<35 || id<4 && World.bond[id] is 0 or 2;
                Slim(Button(side,World.NameOf(who)+(calls?"   *":""),Top,-134+fellows%3*134,-86-(row+fellows/3)*step,128,()=>Talk(person)),Mathf.Min(48,step-4));
                fellows++;
            }
            if(World.afield) Button(side,"Back to the map",Top,0,-366,396,()=>{tab=0;WorldPage();},true);
            else Button(side,"Walk around "+World.Site.name,Top,0,-366,396,()=>{battle.Visit();if(!battle.Playing)WorldPage();},true);

            // Two facts are enough for a list.
            string Brief(string title){var facts=title.Split("   /   ");return facts.Length>2?facts[0]+"   /   "+facts[1]:title;}
            string Told(int id)=>World.heroes[id].mood<35?"wants to leave":id>3?"travels with you":World.bond[id] switch {0 or 2=>"wants to talk",1=>"asked for help",_=>"travels with you"};
        }

        void Talk(int who,string answer=null)
        {
            Overlay=true;
            battle.FreePointer(true);
            var card=Page("Conversation",Middle,0,0,860,560);
            bool joining=Notables.Joins(who) && !World.Has(Notables.Which(who));
            var speech=World.Converse(who);
            Write(card,-44,World.NameOf(who).ToUpperInvariant(),30);
            Write(card,-80,World.TitleOf(who),16,Quiet);
            Wrap(card,-172,answer??speech.Line,20,Cream,780,130);
            int row=0;
            foreach(var reply in speech.Replies)
            {
                var act=reply.act;
                float step=Mathf.Min(64,224f/Mathf.Max(1,speech.Replies.Count-1));
                Slim(Button(card,reply.text,Top,0,-256-row++*step,740,()=>
                {
                    act();
                    battle.SaveWorld();
                    if(World.finale){World.finale=false;Ending();}
                    else if(joining && World.Has(Notables.Which(who))) Leave(who);
                    else if(World.Barred) Leave(-1);
                    else Talk(who,World.message);
                },row==1),Mathf.Min(56,step-4));
            }
            var t=who>=Marches.RoadBase?World.Folk(who-Marches.RoadBase):null;
            if(World.CanFightForCart(t))
            {
                Button(card,World.Ally(t.house)?"Defend caravan":"Intercept caravan",Top,-170,-514,320,()=>
                {
                    battle.Depart(Operation.Caravan,false,t.id);
                    if(battle.Playing)Overlay=false;
                    else Talk(who,World.message);
                },true);
                Button(card,"Farewell",Top,170,-514,300,()=>Leave(-1));
            }
            else Button(card,"Farewell",Top,0,-514,300,()=>Leave(-1));
        }

        void Leave(int joined)
        {
            if(joined>=0) battle.Dismiss(joined);
            if(battle.InTown) Dismiss();
            else {tab=World.afield || World.Barred?0:2;WorldPage();}
        }

        void Ending()
        {
            Overlay=true;
            var card=Page("Ending",Middle,0,0,900,560);
            var text=World.Epilogue;
            Box(card,Top,0,-2,900,4,Accent);
            Write(card,-70,text[0],36,Accent,60);
            Wrap(card,-220,text[1],21,Cream,780,200);
            Write(card,-362,$"Day {World.day}    /    {World.wins} victories    /    {World.renown} renown    /    Level {World.level}",18,Quiet);
            Button(card,"Keep playing",Top,0,-450,420,()=>Leave(-1),true);
        }

        // Someone in the settlement: a conversation, or a counter that opens one campaign page.
        public void Meet(Villager who)
        {
            if(who.Person>=0){Talk(who.Person);return;}
            battle.FreePointer(true);
            if(who.Desk==Counter.Tavern){Tavern();return;}
            tab=who.Desk==Counter.Market?3:1;
            WorldPage();
        }

        // Close a menu opened during a visit and return to the street.
        public void Dismiss()
        {
            if(menu){menu.gameObject.SetActive(false);UnityEngine.Object.Destroy(menu.gameObject);}
            Overlay=false;
            battle.FreePointer(false);
        }

        // Counters inside a settlement that are not campaign pages.
        void Desk(string title,string about,params (string text,Action act)[] choices)
        {
            Overlay=true;
            battle.FreePointer(true);
            bool more=choices.Length>4;
            var card=Page(title,Middle,0,0,760,more?566:500);
            Write(card,-46,title.ToUpperInvariant(),30);
            Write(card,-88,World.crowns+" crowns",16,Quiet);
            Wrap(card,-140,about,18,Cream,680,64);
            for(int i=0;i<choices.Length;i++)
            {
                bool six=choices.Length==6;
                var button=Button(card,choices[i].text,Top,0,-208-i*(six?51:60),660,choices[i].act,i==0);
                if(six)Slim(button,47);
            }
            Button(card,"Leave",Top,0,more?-522:-460,300,Dismiss);
        }
        void Tavern(string news=null)
        {
            void Do(Action act){act();battle.SaveWorld();Tavern(World.message);}
            Desk("The common room",news??"Warm, loud and only slightly on fire.",
                ("Drinks for the company   /   15",()=>Do(World.Drink)),
                ($"Hire a veteran mercenary   /   48   /   {World.swords[World.here]} here",()=>Do(World.Mercenary)),
                ("Ask for news",()=>Tavern(World.Rumor())));
        }
        public void Smith(string news=null)
        {
            void Do(int slot){World.Reforge(slot);battle.SaveWorld();Smith(World.message);}
            Desk("The smithy",news??"Eighty crowns improves one piece by a grade, up to fine work.",
                ("Weapon   /   "+World.Wearing(0),()=>Do(0)),("Ranged weapon   /   "+World.Wearing(1),()=>Do(1)),
                ("Armor   /   "+World.Wearing(2),()=>Do(2)),("Horse tack   /   "+World.Wearing(3),()=>Do(3)),
                ("Helm, gloves and boots",()=>SmithPieces()));
        }
        void SmithPieces(string news=null)
        {
            void Do(int slot){World.Reforge(slot);battle.SaveWorld();SmithPieces(World.message);}
            Desk("The smithy",news??"Eighty crowns improves one piece by a grade, up to fine work.",
                ("Head   /   "+World.Wearing(4),()=>Do(4)),("Hands   /   "+World.Wearing(5),()=>Do(5)),
                ("Legs   /   "+World.Wearing(6),()=>Do(6)),("Forge",()=>ForgePage(true)));
        }
        Text Wrap(Transform r,float y,string caption,int size,string color,float width,float height)
        {
            var t=Label(r,Top,0,y,width,height,size,color);
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=t.resizeTextForBestFit?VerticalWrapMode.Truncate:VerticalWrapMode.Overflow;
            if(Words.On) ((Caption)t).Fold(caption,width,height); else t.text=caption;
            return t;
        }

        void ShowVisit()
        {
            foreach(var part in combatOnly) part.SetActive(!battle.InTown);
            shown=null;
            if(!battle.InTown)
            {
                foreach(var (_,tag) in tags) UnityEngine.Object.Destroy(tag.gameObject);
                tags.Clear();
                return;
            }
            RefreshHints();
            if(tags.Count!=0) return;
            foreach(var p in battle.Folk)
                if(p.Notable)
                {
                    var tag=Label(play,Middle,0,0,220,26,16,p.Person>=0?Accent:Cream);
                    tag.gameObject.AddComponent<Outline>().effectColor=Tint("11252EE6");
                    tag.text=p.Name;
                    tags.Add((p,tag));
                }
        }

        void RefreshVisit()
        {
            counts.text=World.Site.name.ToUpperInvariant();
            goal.text=$"{World.Site.owner} {World.Site.type}    /    {World.crowns} crowns";
            RefreshHints();
            string use=battle.Controls.Name("Ride")+"    ";
            prompt.text=Overlay?"":battle.NearSpot!=null?use+battle.NearSpot.Label:battle.Near==null?"":
                use+(battle.Near.Person>=0?"Speak with ":"")+battle.Near.Name;
            foreach(var (who,tag) in tags)
            {
                bool here=who.Body.gameObject.activeSelf;
                Vector3 at=camera.WorldToScreenPoint(who.Body.Position+Vector3.up*2.35f);
                bool visible=here && !Overlay && at.z>0 && at.z<30;
                tag.gameObject.SetActive(visible);
                if(visible) tag.rectTransform.anchoredPosition=(new Vector2(at.x,at.y)-safeArea.center)*(safe.rect.width/Mathf.Max(1,safeArea.width));
            }
        }
    }

    public sealed partial class Skirmish
    {
        // A companion who joins leaves their spot in the settlement.
        public void Dismiss(int person)
        {
            foreach(var p in folk) if(p.Person==person) p.Body.gameObject.SetActive(false);
            folk.RemoveAll(p=>p.Person==person);
        }
    }
}
