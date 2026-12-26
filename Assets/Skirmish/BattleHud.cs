using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class BattleHud
    {
        readonly Skirmish battle;
        readonly Camera camera;
        readonly RectTransform safe, play, markerLayer, noticePlate;
        readonly Font font;
        readonly Image health, mana, hurt;
        readonly Text counts, status, prompt, hp, crosshair, goal;
        readonly Dictionary<Fighter,(RectTransform rect,Image fill)> markers = new();
        readonly List<Vector2> occupied = new();
        RectTransform menu;
        Rect safeArea;
        static readonly Vector2 Top = new(.5f,1), Bottom = new(.5f,0), Middle = new(.5f,.5f);
        const string Panel = "11252EF0", Cream = "FFF1CC", Accent = "FFC65D";

        public BattleHud(Skirmish battle, Camera camera)
        {
            this.battle = battle;
            this.camera = camera;
            Words.Choose(Options.Language);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = new GameObject("Briarwatch HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var view = canvas.GetComponent<Canvas>();
            view.renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280,720);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (!EventSystem.current)
                new GameObject("Battle UI input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            safe = Stretch(canvas.transform,"Safe area");
            play = Stretch(safe,"In battle");
            hurt = Image(Stretch(play,"Incoming hit"),"C8482800");
            markerLayer=Stretch(play,"Unit markers");
            var banner = Box(play,Top,0,-46,438,68,Panel);
            counts = Label(banner,Middle,0,12,424,26,18,Cream);
            goal = Label(banner,Middle,0,-14,426,24,15,Accent);
            var stats = Box(play,new(0,0),187,97,326,104,Panel);
            hp = Label(stats,Middle,0,25,286,24,16,Cream,TextAnchor.MiddleLeft);
            health = Bar(stats,0,-2,286,14,"38D0BA");
            mana = Bar(stats,0,-25,286,8,"75C4FF");
            var belt = Box(play,new(1,0),-183,97,318,104,Panel);
            status = Label(belt,Middle,0,0,288,94,16,Cream,TextAnchor.MiddleLeft);
            status.lineSpacing=1.2f;
            crosshair = Label(play,Middle,0,0,70,70,28,Cream);
            crosshair.gameObject.AddComponent<Shadow>().effectDistance = new(1,-1);
            noticePlate=Box(play,Bottom,0,67,548,54,"11252ED9");
            noticePlate.gameObject.SetActive(false);
            prompt = Label(play,Bottom,0,67,640,58,18,Cream);
            prompt.gameObject.AddComponent<Outline>().effectColor = Tint("11252EE6");
            BuildTacticalMap();
            combatOnly = new[] { stats.gameObject, belt.gameObject, crosshair.gameObject };
            if (battle.Controls.Touch) TouchButtons();
            else
            {
                var row = Box(play,Bottom,0,15,1160,30,Panel);
                hints = Label(row,Middle,0,0,1150,29,14,Cream);
            }
        }

        static RectTransform Stretch(Transform parent, string name)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        static RectTransform At(Transform parent, string name, Vector2 anchor, float x,float y,float width,float height)
        {
            var r = Stretch(parent,name);
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = new(width,height);
            r.anchoredPosition = new(x,y);
            return r;
        }

        static Image Image(RectTransform node,string color)
        {
            var image = node.gameObject.AddComponent<Image>();
            image.color = Tint(color);
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Box(Transform parent,Vector2 a,float x,float y,float w,float h,string color)
        {
            var r = At(parent,"Panel",a,x,y,w,h);
            Image(r,color);
            return r;
        }

        static Image Bar(Transform parent,float x,float y,float w,float h,string color)
        {
            var r = Box(parent,Middle,x,y,w,h,"283C47");
            var fill = Image(Stretch(r,"Fill"),color);
            fill.rectTransform.pivot = new(0,.5f);
            return fill;
        }

        Text Label(Transform p,Vector2 a,float x,float y,float w,float h,int size,string color,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = At(p,"Label",a,x,y,w,h).gameObject.AddComponent<Caption>();
            t.font = font;
            t.fontSize = size;
            // Larger text and translations grow only as far as their box allows.
            if (Options.Text > 1 || Words.On)
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Min(size,9);
                t.resizeTextMaxSize = Mathf.RoundToInt(size*Options.Text);
            }
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = Tint(color);
            t.raycastTarget = false;
            return t;
        }

        RectTransform Button(Transform parent,string caption,Vector2 a,float x,float y,float w,Action action,bool primary=false)
        {
            var r = Box(parent,a,x,y,w,56,primary ? Accent : "2A4855");
            r.name = caption;
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = r.GetComponent<Image>();
            b.targetGraphic.raycastTarget = true;
            var colors = b.colors;
            colors.highlightedColor = new Color(.85f,.93f,1);
            colors.pressedColor = new Color(.63f,.75f,.84f);
            b.colors = colors;
            b.onClick.AddListener(() => { battle.Click(); action(); });
            Label(r,Middle,0,0,w-6,52,17,primary ? Ink : Cream).text = caption;
            return r;
        }

        public void SetScreen(Phase phase)
        {
            Overlay=false;
            play.gameObject.SetActive(battle.Playing);
            shown=null;
            if (menu)
            {
                menu.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(menu.gameObject);
            }
            if(phase==Phase.Ready) { Camp(); return; }
            if (battle.Playing)
            {
                ShowVisit();
                foreach (var unit in battle.Units)
                {
                    if (unit == battle.Player || markers.ContainsKey(unit)) continue;
                    var rect = Box(markerLayer,Middle,0,0,57,7,Panel);
                    markers[unit] = (rect,Bar(rect,0,0,53,4,unit.Team==Company.Guard ? "47DDCE" : "FF694B"));
                    if (unit.Title == null) continue;
                    var name = Label(rect,Middle,0,14,150,20,13,unit.Lord>=0 ? Accent : Cream);
                    name.gameObject.AddComponent<Outline>().effectColor = Tint("11252EE6");
                    name.text = unit.Title;
                }
                return;
            }
            Results(phase);
        }

        void TouchButtons()
        {
            var c = battle.Controls;
            var bottomLeft = Vector2.zero;
            var bottomRight = new Vector2(1,0);
            var stick = Box(play,bottomLeft,135,237,160,160,"16344090");
            stick.GetComponent<Image>().raycastTarget = true;
            var pad = Box(stick,Middle,0,0,76,76,"FFCF76D0");
            pad.GetComponent<Image>().raycastTarget = true;
            var joystick = pad.gameObject.AddComponent<UnityEngine.InputSystem.OnScreen.OnScreenStick>();
            joystick.controlPath = "<Gamepad>/leftStick";
            joystick.movementRange = 68;
            var look = Box(play,new(1,.5f),-370,40,630,310,"00000000");
            look.GetComponent<Image>().raycastTarget = true;
            var drag = look.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            entry.callback.AddListener(e => c.Pointer += ((PointerEventData)e).delta);
            drag.triggers.Add(entry);
            Button(play,"Strike",bottomRight,-92,178,126,()=>c.Attack=true,true);
            Button(play,"Heavy",bottomRight,-231,178,126,()=>c.Heavy=true);
            Button(play,"Fire",bottomRight,-92,244,126,()=>c.Fire=true);
            Button(play,"Guard / Aim",bottomRight,-231,244,126,()=>c.Aim=!c.Aim);
            Button(play,"Weapon",bottomRight,-92,310,126,()=>c.CycleWeapon=true);
            Button(play,"Art",bottomRight,-231,310,126,()=>c.CycleArt=true);
            Button(play,"Dodge",bottomRight,-92,376,126,()=>c.Dodge=true);
            Button(play,"Kick",bottomRight,-231,376,126,()=>c.Kick=true);
            Button(play,"Ride",bottomLeft,96,368,128,()=>c.Mount=true);
            // These two act on touch and as long as the finger stays down.
            void Hold(string name,float y,Action down,Action up)
            {
                var button=Button(play,name,bottomRight,-370,y,126,()=>{});
                var touch=button.gameObject.AddComponent<EventTrigger>();
                void On(EventTriggerType kind,Action act){var e=new EventTrigger.Entry{eventID=kind};e.callback.AddListener(_=>act());touch.triggers.Add(e);}
                On(EventTriggerType.PointerDown,down);On(EventTriggerType.PointerUp,up);
            }
            Hold("Jump",178,()=>c.Jump=c.Rising=true,()=>c.Rising=false);
            Hold("Crouch",244,()=>c.Crouch=c.Sinking=true,()=>c.Sinking=false);
            var orders=Box(play,new(0,.5f),350,40,356,514,Panel);
            string[] names={"Charge","Follow","Hold","Advance","Back","Retreat","Division","Shape","Spacing","Fire control","Mounts","Split","Face","Hand over","One pass","Volley fire","Map"};
            Action[] acts={()=>c.Command=0,()=>c.Command=1,()=>c.Command=2,()=>c.Command=3,()=>c.Command=4,()=>c.Command=5,
                ()=>c.GroupNext=true,()=>c.Formation=true,()=>c.Spacing=true,()=>c.FireOrder=true,()=>c.RideOrder=true,()=>c.Split=true,()=>c.Face=true,()=>c.Lead=true,()=>c.PassOrder=true,()=>c.Salvo=true,()=>c.Tactics=true};
            for(int i=0;i<names.Length;i++) Slim(Button(orders,names[i],Top,i==names.Length-1?0:i%2==0?-87:87,-34-i/2*56,166,acts[i],i<6),50);
            orders.gameObject.SetActive(false);
            Button(play,"Orders",bottomLeft,96,434,128,()=>orders.gameObject.SetActive(!orders.gameObject.activeSelf));
            Button(play,"Sprint",bottomLeft,96,500,128,()=>c.Sprint=!c.Sprint);
            Button(play,"Pause",Vector2.one,-90,-48,128,battle.TogglePause);
            Button(play,"View",Vector2.one,-224,-48,128,()=>c.View=true);
        }

        // The control strip names the keys in use, or the pad's orders while its shoulder is held.
        string shown;
        void RefreshHints()
        {
            if(!hints) return;
            var c=battle.Controls;
            string key=(c.Pad?"p":"k")+c.Commanding+battle.InTown+battle.Tactical;
            if(key==shown) return;
            shown=key;
            string K(string id,string text)=>c.Name(id)+"   "+text+"        ";
            hints.text=battle.InTown?(c.Pad?"Left stick   Walk        ":"")+K("Sprint","Run")+K("Ride","Speak, trade or enter")+(c.Pad?"START":"ESC")+"   Pause or leave":
                c.Commanding && battle.Tactical?"X  One pass     D-pad ↓  Volley fire     A  Follow     B  Hold     Y  Advance     RB  Back     RT  Retreat":
                c.Commanding?"X  Charge     A  Follow     B  Hold     Y  Advance     RB  Back     RT  Retreat     D-pad  Division, shape, spacing, fire     L3  Mounts     R3  Hold there     SELECT  Split     LT  Face     START  Hand over":
                (K("Jump","Jump")+K("Crouch","Crouch")+K("Dodge","Dodge")+K("Attack","Strike")+K("Guard","Guard")+K("Heavy","Heavy")+K("Ranged","Ranged")+K("Art","Spell")+K("Spell","Cast")+K("Ride","Ride")+
                    (c.Pad?"LB   Orders        ":K("Map","Orders"))+(c.Pad?"START":"ESC")+"   Pause").Replace("        ","     ");
        }

        public void Refresh()
        {
            Glide();
            Steer();
            if (safeArea != Screen.safeArea)
            {
                safeArea = Screen.safeArea;
                Vector2 size = new(Screen.width,Screen.height);
                safe.anchorMin = safeArea.min / size;
                safe.anchorMax = safeArea.max / size;
            }
            if (!battle.Playing) return;
            bool notice=!battle.InTown && !battle.Learning && battle.NoticeLeft>0;
            if(noticePlate.gameObject.activeSelf!=notice)
            {
                noticePlate.gameObject.SetActive(notice);
                prompt.rectTransform.sizeDelta=notice?new Vector2(528,52):new Vector2(640,58);
            }
            if (battle.InTown) { RefreshVisit(); return; }
            var player = battle.Player;
            hurt.color = new Color(.92f,.17f,.05f,player.Flash*1.8f);
            hp.text = $"{(battle.OnExpedition?World.captain:"CAPTAIN")}    {player.Health} / {player.MaxHealth} HP       {battle.Mana:0} MP";
            health.rectTransform.localScale = new((float)player.Health/player.MaxHealth,1,1);
            mana.rectTransform.localScale = new(battle.Mana/100,1,1);
            int Headcount(Company team)=>battle.Count(team)+(battle.Raiding?0:battle.Waiting(team));
            counts.text = battle.Dummy ? $"PRACTICE    /    TARGET   {battle.Dummy.Health} HP" :
                $"{battle.Plan.allied.ToString().ToUpperInvariant()}    {Headcount(Company.Guard)}        /        {Headcount(Company.Raider)}    {battle.Plan.opposing.ToString().ToUpperInvariant()}";
            goal.text=battle.Learning?$"Lesson {battle.LessonNumber} of {Skirmish.LessonCount}":battle.Mission;
            RefreshHints();
            string stance=player.Blocking ? "Guard  "+player.GuardLine : player.Preparing ? "Ready  "+player.ReadyLine :
                player.Bow ? player.Gear.ranged.ToString() : player.Tool.name;
            string spell=battle.CastTime>0 ? $"Focus {battle.CastTime:0.0}s" : battle.SpellDelay>0 ?
                $"{battle.SpellDelay:0.0}s" : player.Floating && battle.Spell==Art.Float ? $"{battle.Drain:0} MP a second" : $"{battle.SpellCost(battle.Spell)} MP";
            status.text=$"{stance}   /   {(player.Bow?battle.Ammo+" left":player.ShieldUp?"Shield  "+player.Shield:player.Tool.shield?"No shield":"Two hands")}\n"+
                $"{battle.Spell}    /    {spell}    /    {player.Gear.field.Other(battle.Spell)}\n"+ (player.Mounted ? $"Horse  {player.Ride.Health}" : player.Floating ? "Floating" : player.Crouched ? "Crouching" : "On foot") +
                (battle.Dummy?"":"   /   "+(battle.Delegated || battle.Orders(battle.Selected).Led?"Handed over":battle.Orders(battle.Selected).Order.ToString()));
            RefreshMap();
            crosshair.text = battle.Leaderless ? "" : battle.HitMarker > 0 ? "X" : "+";
            crosshair.color = Tint(battle.HitMarker > 0 ? Accent : Cream);
            string use=battle.Controls.Name("Ride");
            prompt.text = battle.Learning ? battle.Lesson : notice ? battle.Notice : battle.Leaderless ?
                $"{battle.Controls.Name("Attack")}   Watch another soldier       {battle.Controls.Name("Sprint")}   Faster" : player.Preparing ?
                $"Release   /   {battle.ReadyPower:P0}       {battle.Controls.Name("Guard")}   Cancel" : battle.Raiding && battle.Handy!=null ? use+"    "+battle.Handy : player.Mounted ? use+"    Dismount" :
                player.Floating ? $"{battle.Controls.Name("Jump")}   Rise       {battle.Controls.Name("Crouch")}   Sink"+(battle.Spell==Art.Float?$"       {battle.Controls.Name("Spell")}   Land":"") :
                battle.Handy != null ? use+"    " + battle.Handy+(battle.CanDrop?$"       {battle.Controls.Name("Attack")}   Drop a stone   /   {battle.Stones} left":"") : battle.Nearest != null ? use+(battle.Nearest==battle.Horse?"    Mount Rowan":"    Mount this horse") :
                battle.Dummy ? "Approach and strike, or aim with the bow" : "";
            occupied.Clear();
            foreach (var pair in markers)
            {
                var unit = pair.Key;
                var marker = pair.Value;
                Vector3 screen = camera.WorldToScreenPoint(unit.Chest + Vector3.up*1.27f);
                bool visible = unit.Present && screen.z > 0 && screen.z < 43 &&
                    (unit.Health < unit.MaxHealth || unit.Team != Company.Guard || unit.Title != null);
                marker.rect.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector2 position = (new Vector2(screen.x,screen.y) - safeArea.center)
                    * (safe.rect.width / Mathf.Max(1,safeArea.width));
                foreach (var taken in occupied)
                    if (Mathf.Abs(position.x-taken.x) < 60 && Mathf.Abs(position.y-taken.y) < 10)
                        position.y = taken.y + 11;
                // Names stay below the panel at the top.
                if (unit.Title != null) position.y = Mathf.Min(position.y,safe.rect.height*.5f-104);
                occupied.Add(position);
                marker.rect.anchoredPosition = position;
                marker.fill.rectTransform.localScale = new((float)unit.Health/unit.MaxHealth,1,1);
            }
        }
    }
}
