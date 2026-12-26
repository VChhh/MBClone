using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        // Campaign hours for each second of marching. A day takes six seconds.
        public const float HoursPerSecond=4;
        public bool Marched {get;private set;}

        // The campaign clock only runs while the company marches with the map open.
        public void Journey(float dt)
        {
            Marched=false;
            if(State!=Phase.Ready || World==null || !World.Marching || !hud.Charting) return;
            int day=World.day;
            string said=World.message;
            World.March(dt*HoursPerSecond*(Controls.Sprint?3:1));
            Marched=true;
            // Pages are rebuilt when something happened, and saved like any other decision.
            if(World.Marching && World.day==day && World.message==said) return;
            SaveWorld();
            hud.Chart();
        }
    }

    // The open map of the campaign: a window onto the country that follows the company.
    public sealed partial class BattleHud
    {
        const float ViewWide=730, ViewHigh=420;
        Texture2D country;
        RectTransform land;
        readonly Dictionary<string,RectTransform> pins=new();
        bool wholeMap;
        public bool Charting=>Overlay && tab==0 && land;
        // From afar the whole country fits between the bar and the edge, with smaller signs.
        float Zoom=>wholeMap?(ViewHigh-60)/(Marches.North-Marches.South):1.25f;

        // Colors of the country: spring, summer, autumn, winter.
        static readonly Dictionary<Land,Color32[]> ink=new(){
            {Land.Plain,new Color32[]{new(106,128,82,255),new(120,124,80,255),new(138,120,76,255),new(176,186,190,255)}},
            {Land.Road,new Color32[]{new(176,146,98,255),new(184,154,102,255),new(176,142,96,255),new(150,140,128,255)}},
            {Land.Wood,new Color32[]{new(62,92,60,255),new(58,86,58,255),new(128,84,52,255),new(98,116,118,255)}},
            {Land.Hill,new Color32[]{new(128,114,90,255),new(134,116,88,255),new(130,106,82,255),new(156,162,168,255)}},
            {Land.Marsh,new Color32[]{new(86,106,88,255),new(92,106,82,255),new(104,98,76,255),new(140,156,160,255)}},
            {Land.Water,new Color32[]{new(74,122,136,255),new(76,126,140,255),new(74,116,130,255),new(108,142,156,255)}},
            {Land.Deep,new Color32[]{new(48,88,108,255),new(48,90,112,255),new(48,84,102,255),new(52,82,102,255)}}};

        // The country itself never changes, so each season is painted once for each scene.
        Season painted;
        static Land[] lie;
        Texture2D Paint()
        {
            painted=World.Time;
            const int w=(int)(Marches.East-Marches.West)/2,h=(int)(Marches.North-Marches.South)/2;
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            bool known=lie!=null;
            lie??=new Land[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                var p=new Vector2(x*2+Marches.West,y*2+Marches.South);
                var kind=known?lie[y*w+x]:lie[y*w+x]=Marches.LandAt(p);
                float shade=.92f+.16f*Mathf.PerlinNoise(p.x*.05f+9,p.y*.05f+9);
                // Trees and ridges, drawn as marks on a small grid.
                int gx=x%9,gy=(y+(x/9)%2*4)%8;
                if(kind==Land.Wood && gx is 3 or 4 or 5 && gy>=2 && gy<=2+3-Mathf.Abs(gx-4)*2) shade*=.74f;
                if(kind==Land.Hill && gy==Mathf.Abs(gx-4)/2+2) shade*=.76f;
                if(kind==Land.Marsh && gy==3 && gx>2 && gx<7) shade*=.82f;
                if(kind==Land.Deep && gy==3 && gx is >1 and <5) shade*=1.12f;
                var c=(Color)ink[kind][(int)painted]*shade;c.a=1;
                pixels[y*w+x]=c;
            }
            t.SetPixels32(pixels);t.Apply();
            return t;
        }
        public void Dispose(){if(country) UnityEngine.Object.Destroy(country);country=null;}
        // The map darkens at night.
        RawImage ground;
        void Dim()=>ground.color=World.Clock switch {Hour.Night=>new Color(.56f,.63f,.82f),Hour.Dawn=>new Color(.95f,.9f,.9f),Hour.Dusk=>new Color(.96f,.86f,.8f),_=>Color.white};

        void MapPage(RectTransform r)
        {
            pins.Clear();
            var chart=Box(r,Middle,-196,0,ViewWide,ViewHigh,wholeMap?"16303B":"30586C");
            chart.name="Chart";
            chart.gameObject.AddComponent<RectMask2D>();
            if(country && painted!=World.Time) Dispose();
            if(!country) country=Paint();
            land=At(chart,"Land",Middle,0,0,0,0);
            var picture=At(land,"Country",Middle,(Marches.West+Marches.East)*.5f*Zoom,(Marches.South+Marches.North)*.5f*Zoom,
                (Marches.East-Marches.West)*Zoom,(Marches.North-Marches.South)*Zoom).gameObject.AddComponent<RawImage>();
            picture.texture=country;ground=picture;Dim();
            // A click on open ground sends the company there.
            var click=picture.gameObject.AddComponent<EventTrigger>();
            var entry=new EventTrigger.Entry{eventID=EventTriggerType.PointerClick};
            entry.callback.AddListener(e=>
            {
                var at=(PointerEventData)e;
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(land,at.position,at.pressEventCamera,out var p)) Direct(()=>World.MarchTo(p/Zoom));
            });
            click.triggers.Add(entry);
            Refer();
            Frame(chart);

            var side=Box(r,Middle,370,0,380,416,"1A3540");
            SidePage(side);
        }

        void Direct(Action act){act();battle.SaveWorld();Chart();}
        // Rebuild the map, or open the conversation that the march led to.
        public void Chart()
        {
            int who=World.greet;
            World.greet=-1;
            if(who>=0) Talk(who,who>=Marches.MarkBase?null:World.message);
            else WorldPage();
        }

        RectTransform Pin(string id,Vector2 at,float size,string color,Action act,string name)
        {
            RectTransform pin;
            if(wholeMap) size*=.75f;
            if(act==null) pin=Box(land,Middle,at.x*Zoom,at.y*Zoom,size,size,color);
            else
            {
                pin=Button(land,"",Middle,at.x*Zoom,at.y*Zoom,size,act);
                pin.sizeDelta=new(size,size);
                pin.GetComponent<Image>().color=Tint(color);
            }
            pin.name=name;
            pins[id]=pin;
            return pin;
        }
        void Tag(RectTransform pin,string text,int size,string color,float below,float width=130)
        {
            var t=Label(pin,Middle,0,below,width,20,size,color);
            t.gameObject.AddComponent<Outline>().effectColor=Tint("0B1C27E0");
            t.text=text;
        }

        void Refer()
        {
            var w=World;
            // The way ahead.
            if(w.Marching) Pin("goal",w.Heading,12,Accent,null,"Goal").localRotation=Quaternion.Euler(0,0,45);
            for(int i=0;i<Marches.Marks.Length;i++)
            {
                if(w.explored[i]==0) continue;
                int mark=i;
                var pin=Pin("mark"+i,Marches.Marks[i].at,18,w.explored[i]==2?"57656A":w.Calls(i)?Accent:"C9BE9A",()=>Direct(()=>World.Seek(mark)),Marches.Marks[i].name);
                pin.localRotation=Quaternion.Euler(0,0,45);
                if(!wholeMap || w.Calls(i)){var tag=At(pin,"Upright",Middle,0,0,0,0);tag.localRotation=Quaternion.Euler(0,0,-45);Tag(tag,"T"+Marches.Marks[i].name.Substring(1)+(w.Calls(i)?" *":""),12,w.Calls(i)?Accent:Cream,-20);}
            }
            for(int i=0;i<Marches.Sites;i++)
            {
                int to=i;var place=w.places[i];
                float size=place.type switch {SiteType.Town=>34,SiteType.Keep=>30,_=>22};
                bool quest=w.courier==i || w.StorySite==i || w.contracts.Exists(c=>w.Lead(c)==i);
                if(wholeMap) size*=.75f;
                var pin=Pin("site"+i,Marches.Map[i],wholeMap?(size+4)/.75f:size+6,!w.afield && i==w.here?Accent:"10222B",()=>Direct(()=>World.MarchTo(to)),place.name);
                var heart=Box(pin,Middle,0,0,size,size,w.Shade(place.owner));
                if(w.Burned(i)) Box(heart,Middle,0,0,size*.6f,size*.6f,"2A2320");
                if(place.type==SiteType.Keep) foreach(int k in new[]{-1,0,1}) Box(heart,Top,k*(size*.36f),3,size*.24f,7,w.Shade(place.owner));
                if(place.type==SiteType.Town) Box(heart,Middle,0,0,size*.36f,size*.36f,Cream);
                Tag(pin,place.name+(quest?" *":w.merchant==i?" +":""),wholeMap?11:15,quest?Accent:Cream,-size*.5f-(wholeMap?9:13),150);
            }
            foreach(var s in w.strifes)
            {
                if(!w.Heard(s)) continue;
                var fight=s;
                var pin=Pin("strife"+w.strifes.IndexOf(s),s.At,s.siege?20:24,s.siege?"8A6A3A":"B8402E",()=>Direct(()=>World.Approach(fight)),s.siege?"Siege":"Battle");
                pin.localRotation=Quaternion.Euler(0,0,45);
                var sign=At(pin,"Upright",Middle,0,0,0,0);sign.localRotation=Quaternion.Euler(0,0,-45);
                foreach(int k in new[]{-1,1}) Box(sign,Middle,0,0,s.siege?14:18,3,Cream).localRotation=Quaternion.Euler(0,0,45*k);
                Tag(sign,s.siege?"Siege":"Battle",12,Cream,-23);
            }
            foreach(var c in w.convoys) Tag(Pin("convoy"+w.convoys.IndexOf(c),Marches.Map[c.at]+new Vector2(26,16),12,"D6BF72",null,"Caravan"),"",11,Cream,-12);
            foreach(var t in w.travelers)
            {
                if(!w.Sees(t.At)) continue;
                int id=t.id;
                bool risk=t.trader && t.load>0 && w.Ally(t.house) && w.Threat(t)!=null;
                var cart=Pin("folk"+id,t.At,t.trader?16:13,risk?"F18847":t.trader?"D6BF72":"C9BE9A",()=>Direct(()=>World.Hail(id)),t.trader?"Traders":"Villagers");
                if(risk)Tag(cart,"Raiders nearby",12,Accent,-23);
            }
            foreach(var p in w.parties)
            {
                var pin=Pin("party"+p.hero,p.At,22,w.Shade(w.side),RetinuePage,"Party");
                Tag(pin,p.men.Total.ToString(),13,Cream,0,30);
                Tag(pin,Notables.Pal(p.hero),11,Cream,17,90);
            }
            for(int i=0;i<w.bands.Count;i++)
            {
                int band=i;
                if(!w.Sees(w.bands[i].At)) continue;
                var pin=Pin("band"+i,w.bands[i].At,24,"A63A2E",()=>Direct(()=>World.Hunt(band)),w.bands[i].Deserters?"Deserters":"Raiders");
                Tag(pin,w.bands[i].Deserters?"Deserters   "+w.bands[i].men:w.bands[i].men.ToString(),13,Cream,0,w.bands[i].Deserters?148:30);
            }
            for(int i=0;i<w.lords.Length;i++)
            {
                if(!w.Known(i)) continue;
                int id=i;var l=w.lords[i];
                bool now=Live(i);
                var pin=Pin("lord"+i,now?l.At:new Vector2(l.sx,l.sy),26,w.Shade(l.house)+(now?"":"80"),()=>Direct(()=>World.Pursue(id)),l.name);
                Tag(pin,now?l.men.ToString():(l.count+2)/5*5+"?",wholeMap?11:13,now?Cream:Quiet,0,34);
                if(!wholeMap) Tag(pin,l.name,11,now?Cream:Quiet,19,90);
            }
            var hero=Pin("hero",w.Spot,18,Cream,null,"Company");
            Box(hero,Middle,0,0,11,11,"D8483A");
            Follow();
        }
        // Allies report where they are. Everyone else has to be seen.
        bool Live(int lord)=>World.lords[lord].house==World.side || lord==World.spouse || World.Sees(World.lords[lord].At);

        void Follow()=>Look(World.Spot*Zoom);
        // A place chosen with a gamepad may lie outside the window.
        void Reveal(Transform pin)
        {
            if(pin.parent!=land) return;
            var off=(Vector2)pin.localPosition+land.anchoredPosition;
            if(Mathf.Abs(off.x)>ViewWide*.5f-40 || Mathf.Abs(off.y)>ViewHigh*.5f-60) Look(pin.localPosition);
        }
        void Look(Vector2 at)
        {
            var c=-at;
            float left=Marches.West*Zoom+ViewWide*.5f,right=Marches.East*Zoom-ViewWide*.5f,low=Marches.South*Zoom+ViewHigh*.5f,high=Marches.North*Zoom-ViewHigh*.5f;
            // The bar above and the guide below cover parts of the window.
            float foot=World.Guide!=null?58:0;
            land.anchoredPosition=new(left<right?Mathf.Clamp(c.x,-right,-left):-(left+right)*.5f,Mathf.Max(-high-34,Mathf.Min(c.y+(foot-34)*.5f,-low+foot)));
        }

        // Between rebuilds only the positions change.
        long drawn;
        void Glide()
        {
            if(!Charting || !battle.Marched) return;
            void Put(string id,Vector2 at){if(pins.TryGetValue(id,out var pin) && pin) pin.anchoredPosition=at*Zoom;}
            var w=World;
            // Changes whenever the list of everybody in sight does.
            long seen=17;
            void Saw(int who)=>seen=unchecked(seen*1000003+who+1);
            for(int i=0;i<w.lords.Length;i++) if(w.Known(i)){if(Live(i)){Saw(i);Put("lord"+i,w.lords[i].At);}}
            for(int i=0;i<w.bands.Count;i++) if(w.Sees(w.bands[i].At)){Saw(100+i);Put("band"+i,w.bands[i].At);}
            foreach(var t in w.travelers) if(w.Sees(t.At)){Saw(1000+t.id);Put("folk"+t.id,t.At);}
            foreach(var p in w.parties) Put("party"+p.hero,p.At);
            // Battles begin and end between rebuilds.
            foreach(var s in w.strifes) if(w.Heard(s)) Saw(200+s.site);
            Put("hero",w.Spot);
            Follow();
            if(clock) clock.text=Clock;
            if(ground) Dim();
            if(seen==drawn) return;
            // Somebody came into view or left it.
            drawn=seen;
            WorldPage();
        }
        Text clock;
        string Clock=>$"Day {World.day}, {(int)World.hour}:00   /   {World.Time}";

        void Frame(RectTransform chart)
        {
            var bar=Box(chart,Top,0,-17,ViewWide,34,"0B202AD0");
            clock=Label(bar,Middle,-240,0,230,30,15,Cream);
            clock.text=Clock;
            Slim(Button(bar,wholeMap?"Close view":"Whole map",Middle,190,0,130,()=>{wholeMap=!wholeMap;WorldPage();}),28);
            Slim(Button(bar,"Help",Middle,310,0,90,()=>HelpPage(0)),28);
            if(World.Marching) Slim(Button(bar,"Halt",Middle,60,0,110,()=>{World.Stop();World.message="You halted.";battle.SaveWorld();WorldPage();},true),28);
            var guide=World.Guide;
            if(guide==null) return;
            var card=Box(chart,Bottom,0,29,ViewWide,58,"0B202AFF");
            Label(card,Middle,-318,0,80,50,14,Accent).text=$"Step {World.GuideStep} of {Marches.GuideSteps}";
            var t=Label(card,Middle,4,0,540,50,15,Cream,TextAnchor.MiddleLeft);
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            if(Words.On) ((Caption)t).Fold(guide,540,50); else t.text=guide;
            Slim(Button(card,"Hide",Middle,320,0,76,()=>Change(()=>World.unguided=true)),32);
        }

        // What the company can do where it stands.
        void SidePage(RectTransform side)
        {
            var w=World;
            void Row(float y,params (string text,Action act,bool on)[] cells)
            {
                float width=(338f-(cells.Length-1)*6)/cells.Length;
                for(int i=0;i<cells.Length;i++)
                    Slim(Button(side,cells[i].text,Top,-169+width*.5f+i*(width+6),y,width,cells[i].act,cells[i].on),48);
            }
            Action Do(Action act)=>()=>Change(act);
            Action Go(Operation op)=>()=>Fight(op);
            string Until=w.Dark?"Until morning":"Until night";
            // Wagons in a ring and stakes between them, before the enemy is here.
            Action Fortify(Operation op)=>()=>{w.entrench=true;Fight(op);w.entrench=false;};
            // Leave the fight to the company. The outlook compares both sides without the captain.
            (string,Action,bool) Send(Operation op,int foes)=>("Send the company   /   "+w.Outlook(foes),Do(()=>w.Send(op)),false);
            string country=w.LandHere;
            Write(side,-30,w.afield?country:w.Site.name,28);
            Write(side,-64,w.afield && !w.concealed && w.ApproachHint!=null?w.ApproachHint:w.afield?$"Near {w.Site.name}   /   {w.Site.owner} {w.Site.type}":$"{w.Site.owner} {w.Site.type}   /   {w.Defenders(w.here)} men"+(w.fief[w.here]?"   /   Your fief":"")+(!w.afield && w.Burned(w.here)?"   /   Burned":"")+(!w.afield && w.SiegeOf(w.here)!=null?"   /   Besieged":""),16,Quiet);
            if(w.vigor<100 && (w.ambush>0 || w.sortie || w.foe>=0)) Write(side,-404,$"You fight at {w.vigor}% health until tomorrow.",15,Accent);
            if(w.OnCampaign && !w.Barred)
            {
                Write(side,-137,w.ServiceSummary,18,Accent);
                Write(side,-180,w.SoldierRank+"   /   "+w.SoldierPay+" crowns",18);
                if(w.CanEnlist(w.serviceLord-1))
                    Row(-240,("Take the field",()=>battle.Depart(Operation.Service,false,w.serviceLord-1),true));
                Row(-314,("Leave service",Do(w.LeaveHost),false));
                return;
            }
            if(w.concealed)
            {
                if(w.Opportunity)
                {
                    Write(side,-122,w.foe>=0?w.Foe.name+"   /   "+w.Host(w.foe)+" men":w.ambush+" raiders",18,Accent);
                    Write(side,-164,"They have not seen you.",16);
                    Row(-222,("Spring the ambush",Go(Operation.Waylay),true));
                    Write(side,-276,"You have to lead this one yourself.",15,Quiet);
                }
                Row(-334,("Let them go",Do(w.PassBy),false));
                return;
            }
            if(w.ambush>0)
            {
                Wrap(side,-124,w.Runaways!=null?$"Deserters   /   {w.ambush} former soldiers":w.duty>=0?$"{w.ambush} of them hold {Marches.Marks[w.duty].name}.":w.hunted?$"{w.ambush} raiders stand at bay.":$"{w.ambush} raiders attack your wagons on the road.",18,Cream,340,56);
                Row(-190,("Fight",Go(Operation.Ambush),true),("Fight from a camp   /   1 timber",Fortify(Operation.Ambush),false));
                if(w.CanPlace(Operation.Ambush))Row(-246,Send(Operation.Ambush,w.ambush),("Set stakes",()=>StakePage(Operation.Ambush),false));
                else Row(-246,Send(Operation.Ambush,w.ambush));
                if(w.hunted) Row(-302,("Let them go",Do(w.LetGo),false));
                else
                {
                    Row(-302,("Pay "+w.Bribe+" crowns",Do(w.Pacify),false));
                    Row(-358,("Leave the wagons",Do(w.Abandon),false));
                }
                return;
            }
            if(w.sortie)
            {
                Wrap(side,-134,"The garrison has left its gates to burn your camp. Fight them here, or strike the camp and go.",18,Cream,340,80);
                Row(-210,("Fight",Go(Operation.Sortie),true));
                Row(-266,Send(Operation.Sortie,w.Site.troops/2+1));
                Row(-322,("Strike the camp",Do(w.Decamp),false));
                return;
            }
            if(w.foe>=0)
            {
                var foe=w.Foe;
                int men=w.Host(w.foe);
                bool walls=w.Shielded && w.Fortified && w.Fray==null;
                string who=$"{foe.name} of House {foe.house} ";
                int others=0;
                foreach(int _ in w.HostOf(w.foe)) others++;
                Wrap(side,-124,who+(walls?$"is before the walls with {men} men.":w.Fray!=null?$"leads the other side with {men} men.":$"bars the road with {men} men.")+(others>1?$" {others-1} more banners ride with them.":""),18,Cream,340,70);
                if(w.CalledOut)
                {
                    Write(side,-188,w.Rematch?"Your rival demands a rematch!":"The lord challenges you!",18,Accent);
                    Row(-246,("Accept the duel",()=>ChallengePage(true),true));
                    Row(-302,("Refuse   /   -3 morale",Do(w.Decline),false));
                    return;
                }
                if(walls)
                {
                    Row(-190,("Hold the walls",Go(Operation.Meet),true),("Sally out",Go(Operation.Sally),false));
                    Row(-246,("Raid engines then defend",()=>battle.Depart(Operation.Meet,true),false));
                }
                else {Row(-190,("Fight",Go(Operation.Meet),true),("Fight from a camp   /   1 timber",Fortify(Operation.Meet),false));
                    if(w.CanPlace(Operation.Meet))Row(-246,Send(Operation.Meet,men),("Set stakes",()=>StakePage(Operation.Meet),false));
                    else Row(-246,Send(Operation.Meet,men));}
                if(w.MayChallenge)Row(-302,("Pay "+w.Toll+" crowns",Do(w.PayToll),false),("Challenge",()=>ChallengePage(false),false));
                else Row(-302,("Pay "+w.Toll+" crowns",Do(w.PayToll),false));
                if(!w.cornered) Row(-358,($"Slip away   /   {w.SlipChance}%",Do(w.Slip),false));
                return;
            }
            if(w.prisoner>=0)
            {
                Wrap(side,-124,w.lords[w.prisoner].name+" is your prisoner.",18,Cream,340,56);
                Row(-190,("Ransom for 140 crowns",Do(w.Ransomed),true));
                Row(-246,("Release with honor",Do(w.Released),false));
                Row(-302,("Keep as a prisoner",Do(w.Keep),false));
                return;
            }
            if(w.Deciding)
            {
                Wrap(side,-124,w.Site.name+" is in your hands. What shall become of it?",18,Cream,340,56);
                Row(-190,("Spare the people",Do(w.Spare),true));
                Row(-246,($"Plunder   /   {w.Loot} crowns",Do(w.Plunder),false));
                Row(-302,($"Burn it down   /   {w.Loot*3/2} crowns",Do(w.Ruin),false));
                Wrap(side,-368,"Plundered people hate their new ruler, and may revolt. Burned land feeds nobody.",15,Quiet,340,50);
                return;
            }
            int enemy=w.EnemyHere();
            if(w.Besieging && !w.afield)
            {
                string built=(w.Siegeworks&Engines.Ram)!=0?"Ram ready":"No ram";
                built+="   /   "+((w.Siegeworks&Engines.Mangonel)!=0?"Mangonel ready":"No mangonel");
                Write(side,-96,$"Siege, day {w.campDays}   /   {w.cargo[3]} timber   /   "+(w.WallWear>=100?"wall breached":$"wall {100-w.WallWear}%"),16,Accent);
                built+="   /   "+((w.Siegeworks&Engines.Tower)!=0?"Tower ready":"No tower");
                Write(side,-122,w.making!=0?$"Building the {Marches.EngineName((Engines)w.making)}: {w.makingLeft} days left":built,15,Quiet);
                Row(-162,("Ram   2",Do(()=>w.Make(Engines.Ram)),false),("Mangonel   3",Do(()=>w.Make(Engines.Mangonel)),false),("Tower   4",Do(()=>w.Make(Engines.Tower)),false));
                Row(-216,("Storm the walls",Go(Operation.Claim),true),("Siege terms",SiegeTermsPage,w.WouldYield));
                Row(-270,("Wait a day",Do(w.Rest),false),(Until,Do(w.Linger),false),("Strike the camp",Do(w.Decamp),false));
                if(enemy>=0) Row(-324,("Other ways in",SchemePage,w.DoorOpen),("Attack "+w.lords[enemy].name,Go(Operation.Meet),true));
                else Row(-324,("Other ways in",SchemePage,w.DoorOpen));
                Wrap(side,-378,w.DoorOpen?"The small gate is open tonight. Storm the walls.":w.tunnel>0?$"The miners need {w.tunnel} more days.":"Hunger wears the garrison down. It may also strike first.",15,Quiet,350,50);
                return;
            }
            var strife=w.Nearby;
            if(strife!=null)
            {
                int a=w.Strength(strife,true),b=w.Strength(strife,false);
                Wrap(side,-124,$"House {strife.attacker} with {a} men fights House {strife.defender} with {b} men. It will be decided in about {w.HoursLeft(strife)} hours.",18,Cream,340,72);
                float y=-190;
                foreach(bool first in new[]{true,false})
                {
                    bool attackers=first;
                    if(!w.CanSide(strife,attackers)) continue;
                    var house=attackers?strife.attacker:strife.defender;
                    Row(y,($"Fight for House {house}",()=>{if(w.TakeSide(strife,attackers)) Fight(Operation.Meet);else WorldPage();},true));
                    y-=54;
                }
                if(y>-191) Wrap(side,-190,"Neither side is an enemy of yours. You can only watch.",16,Quiet,340,48);
                Row(-306,("Wait for the outcome",Do(w.Rest),false));
                if(!w.afield) Row(-360,("Visit",()=>{battle.Visit();if(!battle.Playing)WorldPage();},false));
                else Row(-360,("March to "+w.Site.name,Do(()=>w.MarchTo(w.here)),false));
                return;
            }
            var siege=w.SiegeOf(w.here);
            string present="";
            for(int id=0;id<w.lords.Length;id++) if(w.Beside(id)) present+="   "+w.lords[id].name;
            if(w.afield)
            {
                Write(side,-92,present==""?$"Sight {w.Sight:0}   /   Pace {w.Pace*Marches.Ease(Marches.LandAt(w.Spot)):0}":"Here:"+present,15);
                Row(-140,("March to "+w.Site.name,Do(()=>w.MarchTo(w.here)),true));
                if(w.CoverForAmbush)Row(enemy>=0 || w.freed.Total>0 || siege!=null?-358:-248,("Lie in wait   /   "+w.Exposure+"% risk",Do(w.LieInWait),false));
                Row(-194,("Camp for a day",Do(w.Rest),false),(Until,Do(w.Linger),false));
                if(enemy>=0) Row(-248,(siege!=null && siege.attacker==w.lords[enemy].house && w.Ally(w.Site.owner)?"Break the siege of "+w.Site.name:"Attack "+w.lords[enemy].name,Go(Operation.Meet),true));
                if(w.freed.Total>0) Row(enemy>=0?-302:-248,($"Take in the freed   /   {w.freed.Total}",Do(w.TakeIn),true));
                else if(siege!=null) Wrap(side,-300,$"House {siege.attacker} besieges {w.Site.name} with {w.Strength(siege,true)} men. {w.Strength(siege,false)} defend it.",15,Quiet,340,44);
            }
            else
            {
                Write(side,-92,present==""?"Click the map to march somewhere.":"Here:"+present,15);
                if(enemy>=0) Row(-134,("Hunt raiders",Go(Operation.Patrol),false),("Attack "+w.lords[enemy].name,Go(Operation.Meet),true));
                else Row(-134,("Hunt raiders",Go(Operation.Patrol),true));
                if(w.Home && (w.Rules(w.here) || w.posted[w.here].Total>0)) Row(-188,("Defend settlement",Go(Operation.Guard),false),("Garrison",()=>ExchangePage(-1),false));
                else if(w.Shielded) Row(-188,("Defend settlement",Go(Operation.Guard),false));
                else if(w.Fortified) Row(-188,(w.Site.type==SiteType.Keep?"Storm the keep":"Storm the town",Go(Operation.Claim),false),("Lay siege",Do(w.Encamp),false));
                else Row(-188,("Claim territory",Go(Operation.Claim),false),("Raid village",Go(Operation.Raid),false),("Make demands",DemandPage,false));
                var work=new List<(string,Action,bool)>();
                if(w.CanPlace(Operation.Guard))work.Add(("Set stakes",()=>StakePage(Operation.Guard),false));
                if(w.Job(Errand.Lair)!=null) work.Add(("Clear the camp",Go(Operation.Lair),true));
                if(w.Job(Errand.Rescue)!=null) work.Add(("Free the prisoner",Go(Operation.Rescue),true));
                if(w.Job(Errand.Fugitive)!=null) work.Add(("Arrest the fugitive",Go(Operation.Manhunt),true));
                if(w.Feasting) work.Add(("Attend the feast",Do(w.Attend),true));
                if(w.freed.Total>0 && work.Count<3) work.Add(($"Take in the freed   /   {w.freed.Total}",Do(w.TakeIn),true));
                if(work.Count>0) Row(-242,work.ToArray());
                Row(work.Count>0?-296:-242,("Rest",Do(w.Rest),false),(Until,Do(w.Linger),false),("Visit",()=>{battle.Visit();if(!battle.Playing)WorldPage();},false));
            }
            if(w.afield && w.CoverForAmbush)return;
            Write(side,-336,"*  Quest    +  Merchant    12  Men    ?  Old news",13,Quiet);
            Wrap(side,-378,w.Rallying ?? w.StoryGoal,15,Accent,360,60);
            void Fight(Operation op)
            {
                int local=op==Operation.Meet && w.foe<0?w.EnemyHere():-1;
                if(local>=0)
                {
                    w.Confront(local,false);w.cornered=false;
                    if(w.MayChallenge){battle.SaveWorld();WorldPage();return;}
                }
                battle.Depart(op);
                if(!battle.Playing) WorldPage();
            }
        }

        // Short explanations of the campaign, one topic at a time.
        static readonly (string title,string text)[] topics={
            ("The map","Click a settlement, a banner or open ground to march there. Roads are quick; woods, hills, marshes and rivers are slow. Large companies and full wagons are slower still.\n\nYou only see what is near, and less at night or in fog. Faded banners are old news. Ask in a tavern to learn more, or send a messenger.\n\nYour last approach decides who starts near a bridge, woods or high ground. Check the map before contact."),
            ("Time and seasons","A battle happens at the hour on the map. Wait until night to storm in the dark, or until morning to see whom you fight.\n\nA season lasts fourteen days. Spring brings rain, and autumn brings fog and cheap food. In winter the roads are slow, food is dear, and nights in the open wear the company down."),
            ("The company","Soldiers cost wages and food every day. The page about morale and money shows what lifts their spirits, what wears them down, and how long your crowns last.\n\nVictories, a varied table, leadership and a good name help. Hunger, late pay and long sieges do harm. When morale is very low, soldiers leave.\n\nWounded soldiers keep their rank and draw pay. Check the Company page for their return day.\n\nRenown, Leadership, fiefs and rank let you hire more soldiers. Open Ambitions on the Company page to choose a goal. Only new deeds count."),
            ("Prisoners","Blunt weapons take enemies alive. A broker in a friendly town pays more for trained soldiers. Some prisoners join you for a few crowns, but the company does not like it.\n\nPrisoners eat, slow you down and slip away at night. A large company can guard more of them.\n\nWhen you beat an enemy who holds prisoners, some of them may want to join you."),
            ("Companions","Twelve people can travel with you. Four wait in their homes; the others move from town to town. Give each an office on the Companions page: a surgeon, a scout, a quartermaster and an engineer help the whole company.\n\nOn the Formation page a companion can lead a division and train it. In battle, select the division and hand over command.\n\nThey have opinions of your deeds and of each other. Talk to whoever is unhappy before they leave."),
            ("In battle","A kick or a shield bash opens a raised guard, and leaves you open for a moment. Raise your shield first to bash.\n\nSplit a division to give half of it its own orders. Split the detachment to send it back.\n\nChoose equipment groups in Formation. Aim One pass at a division to charge and regroup. Order Volley fire twice to prepare and release.\n\nFour riders charging a flank together can shake a division already fighting. Brace pikes to stop them.\n\nChallenge a lord once before an open battle. Winning earns honor and renown. Refusing a challenge costs morale.\n\nYou can break off a losing battle and keep your survivors, unless an enemy is close."),
            ("On the field","You can jump, and crouch to be a smaller target. Crouching behind stakes protects you best. Any horse that has lost its rider will carry you.\n\nFloat lifts the captain over walls and enemies while the mana lasts. Arrows still reach you up there.\n\nWith a load of timber you can fight from a camp. Soldiers behind the stakes take a third of the damage, and galloping horses are hurt.\n\nHand over command when you want to fight without giving orders. When attacked, spend one timber to set three rows of stakes. Move them before you fight. They hurt horses on both sides and give no cover."),
            ("Raiders","Bands roam the country. A strong band attacks a small company, and a weak one runs from a large one.\n\nIn woods or hills, lie in wait for up to a day. Scouting, fog and darkness hide you. Soldiers and spare horses make you easier to spot. Lead the ambush yourself or let them pass.\n\nHail hostile traders to intercept them or help friendly traders marked Raiders nearby. Stay within five paces of wagons to protect their loads."),
            ("Growing stronger","Battles give experience, training points and loot. Levels give talents for the Captain page, and skills open perks there. Training points turn recruits into veterans and elites on the Company page.\n\nFour companions wait in the settlements. Talk to them on the People page once they travel with you."),
            ("Lords and wars","Lords gather men, take land and capture each other without you. Sometimes a house gathers all its lords for one campaign.\n\nHelp lords, bring gifts and carry their letters. Friends will march with you, and may one day follow you.\n\nA house that trusts you may sign a trade pact or an alliance. Breaking either costs you renown and the trust of everyone.\n\nPeace has a price. A ruler can offer or demand a sum, a daily tribute, land and captured lords."),
            ("Battles on the map","Lords who meet fight for half a day or longer. Click the crossed swords to ride there, and join a side before it is decided. You can help one side against your enemies.\n\nTowns and keeps hold out for days. Attack the besiegers from outside and the garrison comes out to help you. When friends besiege a place, they have built engines already.\n\nAll friendly lords nearby fight beside you. Up to a hundred stand on each side, and the rest follow later."),
            ("Leading lords","A marshal or a ruler can call the lords on the Council page. They come for a friend or a famous name, ride with you, march on a settlement or hold one. After twelve days they go home.\n\nAnother marshal of your house may call you. Come, and you are paid for it.\n\nLords have friends and rivals. When two of them quarrel over land, take a side or make peace between them, or they will fight.\n\nUnder your own banner you can give land to a companion on the Holdings page. A lord raises an army, but no longer serves in your company."),
            ("Taking land","Villages fall to a battle in the streets. Towns and keeps have walls: bring timber for a ram or a siege tower, or starve the garrison first.\n\nA mangonel in your camp wears down the old stretch of wall every day, until it falls. You can also bribe a guard, poison the well or undermine the wall. Fire, stones and blades destroy engines. The last defenders of a keep fight in its great hall. In a town, a large garrison falls back to the street.\n\nWith enough renown, land you take becomes your fief and pays you.\n\nRaid engines before defending. Use beside an engine to sabotage it and at the gate to return. Use at the top of a ladder to push or at its foot to raise."),
            ("Conquest and revolt","After taking a settlement you can spare, plunder or burn it. People who hate their ruler revolt when the garrison is small. Soldiers, bread, a governor and low taxes keep them quiet.\n\nRecruits belong to the people of their home, and fight as those people do.\n\nCall militia at your fief from Holdings. Marshals and rulers can do this anywhere on their side. Mercenary captains wait in towns. From day 15 you may also meet somebody with a claim to a throne."),
            ("Honor and the crown","Mercy, kept promises and finished errands bring honor. Raids, poison and broken truces cost it. Kind and proud lords care about it.\n\nWhoever rules under their own banner needs a right to rule. Take great keeps, win lords, hold feasts, and send companions to speak for you. Until then lords stay away and peace costs more.\n\nA house without land has fifteen days to win some back. Then it ends, and its lords go elsewhere."),
            ("Ranks and oaths","A marshal sets laws and taxes for the whole house. Several laws can stand at once, and each has a price. You can also swear to another house, or raise your own banner. Both cost you everything the old oath gave you.\n\nThe council votes on war, pacts, laws and land. Open Envoys and votes on the Council page. Lords vote by nature, and friends lean your way.\n\nOn the Council page, sow discord between rivals, stir up a conquered settlement or break a truce between two other houses. Scouting and trade help.\n\nEvery house has its own story. Ask its people."),
            ("Money and crime","Buy goods where they are local and sell them elsewhere. The price book keeps your last quotes. Towns offer banking and smithing orders.\n\nThieves are caught sooner or later. Once a house wants a hundred crowns from you, its gates stay shut until you pay.\n\nA strong company can demand food or soldiers from a foreign village without burning it. Spare horses make foot soldiers faster.")
        };
        void ChallengePage(bool invited)
        {
            var w=World;
            Overlay=true;
            var p=Page("Challenge",Middle,0,0,846,492);
            Write(p,-50,w.Foe.name+"   /   "+Marches.NatureOf(w.foe),30);
            Write(p,-111,invited?"The lord challenges you!":"Chance of acceptance   /   "+w.Acceptance+"%",20,Accent);
            Wrap(p,-218,"Fight on foot with melee weapons. Stay between the lines. After 45 seconds the healthier leader wins. The loser is hurt and the losing side starts with less courage.",20,Cream,728,148);
            Write(p,-317,invited?"The battle follows the duel.":"The battle follows even if the lord refuses.",18,Quiet);
            Button(p,"Back",Top,-182,-408,292,WorldPage);
            Button(p,"Lead the duel",Top,167,-408,334,()=>
            {
                w.challenge=true;battle.Depart(Operation.Meet);w.challenge=false;
                if(!battle.Playing)WorldPage();
            },true);
        }

        void HelpPage(int topic)
        {
            var r=Page("Guide",Middle,0,0,1000,600);
            Overlay=true;land=null;
            Write(r,-44,"HOW THE CAMPAIGN WORKS",30);
            for(int i=0;i<topics.Length;i++)
            {
                int n=i;
                Slim(Button(r,topics[i].title,Top,-350,-86-i*26,250,()=>HelpPage(n),i==topic),25);
            }
            var box=Box(r,Top,130,-290,660,400,"1A3540");
            Write(box,-36,topics[topic].title,24,Accent);
            var copy=Wrap(box,-223,topics[topic].text,19,Cream,612,310);
            if(!Words.On)
            {
                copy.resizeTextMaxSize=copy.resizeTextForBestFit?copy.resizeTextMaxSize:copy.fontSize;
                copy.resizeTextMinSize=14;
                copy.resizeTextForBestFit=true;
                copy.verticalOverflow=VerticalWrapMode.Truncate;
            }
            if(World.unguided || World.Guide!=null)
                Slim(Button(r,World.unguided?"Show the first steps":"Hide the first steps",Top,-130,-548,300,()=>{World.unguided=!World.unguided;battle.SaveWorld();HelpPage(topic);}),48);
            Slim(Button(r,"Encyclopedia",Top,-385,-548,190,()=>Almanac()),48);
            Slim(Button(r,"Back to the map",Top,220,-548,300,()=>{tab=0;WorldPage();},true),48);
        }
    }
}
