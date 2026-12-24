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
            foreach(var c in World.contracts) Entry(World.Describe(c));
            if(line==0) Entry("No other work. Ask the people you meet.");
            Button(log,World.courier>=0?"Dispatch under way":"Carry a dispatch",Top,0,-366,300,()=>Change(World.Dispatch));

            var side=Box(r,Middle,340,0,436,404,"1C3944");
            Write(side,-28,"IN "+World.Site.name.ToUpperInvariant()+"    /    STANDING "+World.standing[World.here],18,Accent);
            int row=0;
            foreach(int who in World.PeopleHere())
            {
                int person=who;
                Button(side,Notables.Name(who)+"    /    "+Notables.Title(who),Top,0,-86-row++*66,396,()=>Talk(person));
            }
            Button(side,"Walk around "+World.Site.name,Top,0,-366,396,battle.Visit,true);
        }

        void Talk(int who,string answer=null)
        {
            Overlay=true;
            battle.FreePointer(true);
            var card=Page("Conversation",Middle,0,0,860,560);
            var speech=World.Converse(who);
            Write(card,-44,Notables.Name(who).ToUpperInvariant(),30);
            Write(card,-80,Notables.Title(who),16,Quiet);
            Wrap(card,-172,answer??speech.Line,20,Cream,780,130);
            int row=0;
            foreach(var reply in speech.Replies)
            {
                var act=reply.act;
                Button(card,reply.text,Top,0,-276-row++*64,740,()=>
                {
                    act();
                    battle.SaveWorld();
                    if(World.finale){World.finale=false;Ending();}
                    else if(who>=Notables.Companion && World.Has(who-Notables.Companion)) Leave(who);
                    else Talk(who,World.message);
                },row==1);
            }
            Button(card,"Farewell",Top,0,-514,300,()=>Leave(-1));
        }

        void Leave(int joined)
        {
            if(joined>=0) battle.Dismiss(joined);
            if(battle.InTown) Dismiss();
            else {tab=2;WorldPage();}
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
            tab=who.Desk==Counter.Market?3:1;
            battle.FreePointer(true);
            WorldPage();
        }

        // Close a menu opened during a visit and return to the street.
        public void Dismiss()
        {
            if(menu){menu.gameObject.SetActive(false);UnityEngine.Object.Destroy(menu.gameObject);}
            Overlay=false;
            battle.FreePointer(false);
        }

        Text Wrap(Transform r,float y,string caption,int size,string color,float width,float height)
        {
            var t=Label(r,Top,0,y,width,height,size,color);
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Overflow;
            t.text=caption;
            return t;
        }

        void ShowVisit()
        {
            foreach(var part in combatOnly) part.SetActive(!battle.InTown);
            if(battle.InTown && hints) hints.text="WASD   Walk        SHIFT   Run        Mouse   Look        E   Speak or trade        ESC   Pause or leave";
            if(!battle.InTown || tags.Count!=0) return;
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
            prompt.text=Overlay || battle.Near==null?"":battle.Near.Person>=0?"E    Speak with "+battle.Near.Name:"E    "+battle.Near.Name;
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
