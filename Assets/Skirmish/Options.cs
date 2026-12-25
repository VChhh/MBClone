using System;
using UnityEngine;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Player preferences. Saved with PlayerPrefs, apart from any campaign.
    public static class Options
    {
        // Tests use a profile of their own, so they never touch the player's settings.
        public const string Player="Briarwatch.";
        public static string Profile=Player;
        static float Read(string key,float normal)=>PlayerPrefs.GetFloat(Profile+key,normal);
        static void Write(string key,float value)=>PlayerPrefs.SetFloat(Profile+key,value);
        public static void Forget()
        {
            foreach(string key in new[]{"MusicVolume","SoundVolume","Look","Invert","Taught","Text","View","Language","Window","Detail","Sync","Keys","First"})
                PlayerPrefs.DeleteKey(Profile+key);
        }
        // Earlier versions stored only an on or off switch.
        static bool Off(string key)=>PlayerPrefs.GetInt(Profile+key,1)==0;
        public static float Music { get=>Read("MusicVolume",Off("Music")?0:.5f); set=>Write("MusicVolume",Mathf.Clamp01(value)); }
        public static float Sound { get=>Read("SoundVolume",Off("Sound")?0:.8f); set=>Write("SoundVolume",Mathf.Clamp01(value)); }
        public static float Look { get=>Read("Look",1); set=>Write("Look",Mathf.Clamp(value,.2f,3)); }
        public static bool Invert { get=>Read("Invert",0)>0; set=>Write("Invert",value?1:0); }
        // The view from the captain's own eyes. A key switches it in battle.
        public static bool First { get=>Read("First",0)>0; set=>Write("First",value?1:0); }
        public static bool Taught { get=>Read("Taught",0)>0; set=>Write("Taught",value?1:0); }

        // Text size, camera angle and language are read when a page is drawn.
        public static float Text { get=>Read("Text",1); set=>Write("Text",Mathf.Clamp(value,1,1.4f)); }
        public static float View { get=>Read("View",56); set=>Write("View",Mathf.Clamp(value,45,80)); }
        public static int Language { get=>Mathf.Clamp((int)Read("Language",0),0,Words.Languages.Length-1); set=>Write("Language",value); }

        // Screen size, window and vertical sync are kept by Unity or applied at start.
        public static readonly Vector2Int[] Sizes={new(1280,720),new(1600,900),new(1920,1080),new(2560,1440),new(3840,2160)};
        public static void NextSize()
        {
            int most=Screen.currentResolution.width,i=Array.FindIndex(Sizes,s=>s.x>Screen.width);
            if(i<0 || Sizes[i].x>most) i=0;
            Screen.SetResolution(Sizes[i].x,Sizes[i].y,Screen.fullScreenMode);
            Chosen=Sizes[i];
        }
        // The new size only arrives on the next frame, so the page shows the one that was asked for.
        public static Vector2Int Chosen;
        public static bool Window { get=>Read("Window",0)>0; set{Write("Window",value?1:0);Screen.fullScreenMode=value?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;} }
        public static int Detail { get=>Mathf.Clamp((int)Read("Detail",QualitySettings.GetQualityLevel()),0,QualitySettings.names.Length-1); set{Write("Detail",value);Apply();} }
        public static bool Sync { get=>Read("Sync",1)>0; set{Write("Sync",value?1:0);Apply();} }
        public static void Apply()
        {
            if(Detail!=QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(Detail,true);
            QualitySettings.vSyncCount=Sync?1:0;
        }

        // Degrees of camera turn for this step.
        public static Vector2 Turn(Vector2 pointer,Vector2 stick,float dt)
        {
            var turn=(pointer*.105f+stick*(155*dt))*Look;
            if(Invert) turn.y=-turn.y;
            return turn;
        }
    }

    public sealed partial class BattleHud
    {
        // The same page opens from the camp and from the pause screen.
        void OptionsPage(Action back)
        {
            Overlay=true;
            var c=battle.Controls;
            var r=Page("Options",Middle,0,0,1180,672);
            Write(r,-44,"OPTIONS",32);
            Slim(Button(r,keys?"Sound and display":"Controls",Top,434,-44,240,()=>{keys=!keys;OptionsPage(back);}),46);
            Button(r,"Done",Top,388,-628,300,()=>{PlayerPrefs.Save();back();},true);
            if(!keys){Settings(r,back);return;}
            Write(r,-92,"Select a control, then press its new key or mouse button. ESC cancels.",16,Quiet);
            for(int i=0;i<c.Binds.Count;i++)
            {
                var bind=c.Binds[i];
                int column=i/12,row=i%12;
                RectTransform button=null;
                button=Button(r,bind.Label+"    /    "+bind.Name,Top,-388+388*column,-132-row*39,366,()=>
                {
                    button.GetComponentInChildren<Text>().text=bind.Label+"    /    Press a key";
                    c.Rebind(bind,()=>OptionsPage(back));
                });
                Slim(button,36);
            }
            Button(r,"Reset controls",Top,0,-628,300,()=>{c.ResetBinds();OptionsPage(back);});
        }

        bool keys;
        void Settings(RectTransform r,Action back)
        {
            Slide(r,-388,"Music",Options.Music,0,1,v=>{Options.Music=v;battle.Volume();},v=>$"{v:P0}",-132);
            Slide(r,0,"Sound",Options.Sound,0,1,v=>{Options.Sound=v;battle.Volume();},v=>$"{v:P0}",-132);
            Slide(r,388,"Look speed",Options.Look,.2f,3,v=>Options.Look=v,v=>$"{v:0.0}x",-132);
            Slide(r,-388,"View angle",Options.View,45,80,v=>Options.View=v,v=>$"{v:0}",-242);
            void Pick(int column,int row,string text,Action act)=>
                Button(r,text,Top,-388+388*column,-268-row*82,366,()=>{act();OptionsPage(back);});
            Pick(1,0,"Invert look   /   "+(Options.Invert?"On":"Off"),()=>Options.Invert=!Options.Invert);
            Pick(2,0,$"Text size   /   {Options.Text*100:0}%",()=>Options.Text=Options.Text>1.3f?1:Options.Text+.2f);
            Pick(0,1,"Language   /   "+Words.Languages[Options.Language].name,()=>
            {
                Options.Language=(Options.Language+1)%Words.Languages.Length;
                Words.Choose(Options.Language);
                shown=null;
            });
            Pick(1,1,"Screen   /   "+(Options.Window?"Window":"Full screen"),()=>Options.Window=!Options.Window);
            var size=Options.Chosen.x>0?Options.Chosen:new Vector2Int(Screen.width,Screen.height);
            Pick(2,1,$"Resolution   /   {size.x} x {size.y}",Options.NextSize);
            Pick(0,2,"Detail   /   "+(Options.Detail==0?"Low":"High"),()=>Options.Detail=(Options.Detail+1)%QualitySettings.names.Length);
            Pick(2,2,"View   /   "+(Options.First?"First person":"Over the shoulder"),()=>Options.First=!Options.First);
            Pick(1,2,"Vertical sync   /   "+(Options.Sync?"On":"Off"),()=>Options.Sync=!Options.Sync);
            Write(r,-540,"Text on the battle display changes when the next battle starts.",16,Quiet);
        }

        static void Slim(RectTransform button,float height)
        {
            button.sizeDelta=new(button.sizeDelta.x,height);
            ((RectTransform)button.GetChild(0)).sizeDelta=new(button.sizeDelta.x-6,height);
        }

        void Slide(RectTransform parent,float x,string name,float value,float low,float high,Action<float> change,Func<float,string> show,float y)
        {
            var text=Label(parent,Top,x,y+38,350,30,17,Cream);
            text.text=name+"    "+show(value);
            var track=Box(parent,Top,x,y,340,30,"00000000");
            track.name=name;
            track.GetComponent<Image>().raycastTarget=true;
            Box(track,Middle,0,0,340,8,"365661");
            var filled=Stretch(track,"Filled");
            filled.offsetMin=new(0,11);filled.offsetMax=new(0,-11);
            var fill=Stretch(filled,"Fill");
            Image(fill,Accent);
            var zone=Stretch(track,"Zone");
            zone.offsetMin=new(9,0);zone.offsetMax=new(-9,0);
            var knob=Stretch(zone,"Knob");
            knob.sizeDelta=new(18,0);
            var face=Image(knob,Cream);
            face.raycastTarget=true;
            var slider=track.gameObject.AddComponent<Slider>();
            slider.fillRect=fill;slider.handleRect=knob;slider.targetGraphic=face;
            slider.minValue=low;slider.maxValue=high;slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v=>{change(v);text.text=name+"    "+show(v);});
        }
    }

    // A guided practice. Each lesson ends when the player has done what it asks.
    public sealed partial class Skirmish
    {
        int lesson=-1;
        float practised;
        int arrows;
        public bool Learning=>lesson>=0;
        public int LessonNumber=>lesson+1;
        public const int LessonCount=10;
        public string Lesson { get {
            string K(string id)=>"["+Controls.Name(id)+"]";
            return lesson switch {
                0=>Controls.Pad || Controls.Touch?"Walk with the left stick. Look around to steer.":$"Walk with {K("Up")} {K("Left")} {K("Down")} {K("Right")}. Look around to steer.",
                1=>$"Walk up to the target and strike with {K("Attack")}. Hold it to charge.",
                2=>$"Use {K("Heavy")} for a slow heavy blow. It breaks guards.",
                3=>$"Hold {K("Guard")} to raise your guard.",
                4=>$"Press {K("Dodge")} to leap clear of a blow.",
                5=>$"Press {K("Ranged")} for your ranged weapon, then shoot with {K("Attack")}.",
                6=>$"Cast a spell with {K("Spell")}. {K("Art")} picks another one.",
                7=>$"Walk to your horse and mount with {K("Ride")}.",
                8=>$"Ride, then dismount with {K("Ride")}.",
                9=>$"Open your orders with {K("Map")}. In battle they command the company.",
                _=>""
            };
        } }

        public void Learn()
        {
            if(State!=Phase.Ready) return;
            Quick(true);
            lesson=0;practised=0;arrows=Ammo;
        }

        void Teach(float dt)
        {
            bool done=lesson switch {
                0=>(practised+=Player.Speed*dt)>5, 1=>Dummy.Health<Dummy.MaxHealth, 2=>Player.Heavy && Player.Swing>0,
                3=>Player.Blocking && (practised+=dt)>.6f, 4=>Player.DodgeTime>0, 5=>Ammo<arrows,
                6=>SpellDelay>0 || CastTime>0, 7=>Player.Mounted, 8=>!Player.Mounted, 9=>Tactical, _=>false
            };
            Dummy.Heal(Dummy.MaxHealth);
            if(!done) return;
            practised=0;arrows=Ammo;
            cues.Play("Click");
            if(++lesson<LessonCount) return;
            lesson=-1;Options.Taught=true;
            Announce("You are ready. Leave practice whenever you like.");
        }

        public void Volume()=>cues.Volume();
    }
}
