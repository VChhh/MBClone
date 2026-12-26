using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Land { Plain, Road, Wood, Hill, Marsh, Water, Deep }

    // Raiders who roam the open country, hunt small companies and run from large ones.
    [Serializable]
    public sealed class Band
    {
        public float x, y, tx, ty;
        public int men, calm;
        public List<Soldier> deserters=new();
        public bool Deserters=>deserters is {Count:>0};
        public void Reduce(int left)
        {
            if(Deserters)
            {
                left=Mathf.Clamp(left,1,deserters.Count);
                while(deserters.Count>left)
                {
                    var s=deserters.Find(v=>v.fell) ?? deserters[^1];
                    deserters.Remove(s);
                }
                foreach(var s in deserters)s.fell=false;
            }
            men=left;
        }
        public Vector2 At { get=>new(x,y); set{x=value.x;y=value.y;} }
    }

    // The open map: country, marching, sight and the parties that move while the player does.
    // Wars and economies still advance once a day. See Marches.Advance.
    public sealed partial class Marches
    {
        public const int Sites=24;
        // The edges of the map, and how close two parties have to come to meet.
        public const float West=-620, East=960, South=-700, North=700, Touch=17;
        public static readonly Vector2[] Map={
            new(-496,265),new(-458,-92),new(-449,-400),new(-50,-315),new(97,38),new(374,-400),
            new(-84,370),new(487,296),new(540,-61),new(-262,130),new(-262,-236),new(196,-196),
            new(-108,-62),new(292,176),new(190,362),
            // The outer country: three settlements for each house.
            new(-330,590),new(-330,-620),new(-110,-590),new(150,-620),new(800,-380),new(540,-620),new(470,600),new(850,200),new(70,590)
        };
        public static readonly int[,] Roads={{0,1},{0,9},{0,6},{1,9},{1,10},{1,2},{2,10},{2,3},{10,3},{10,12},{9,12},{9,6},{12,3},{12,4},
            {3,11},{4,11},{11,5},{3,5},{5,8},{4,8},{11,8},{4,13},{13,8},{13,7},{13,14},{14,6},{14,7},{6,4},{7,8},
            {0,15},{15,6},{15,23},{23,6},{23,14},{23,21},{21,14},{21,7},{7,22},{22,8},{8,19},{22,19},{19,5},{19,20},{20,5},{20,18},{18,5},{18,3},{18,17},{17,3},{17,16},{16,2},{16,10}};

        // Position in open country. In a settlement the company stands where the settlement is, and
        // afield it uses the nearest one for weather, news and work.
        public bool afield;
        public float x, y, hour=Morning;
        public float marchX,marchY;
        const float Morning=8;
        public List<Band> bands=new();
        // The band behind an ambush, or -1 for raiders who came out of nowhere.
        public int raid=-1;
        public bool hunted;
        [NonSerialized] readonly List<Vector2> route=new();
        [NonSerialized] int toSite=-1, toLord=-1, toBand=-1, toMark=-1;
        // Someone the company has just met on the road, for the interface to open a conversation with.
        [NonSerialized] public int greet=-1;

        public Vector2 Spot=>afield?new Vector2(x,y):Map[here];
        public bool Marching=>route.Count>0;
        public Vector2 Heading=>route.Count>0?route[^1]:Spot;
        public Region Ground=>LandAt(Spot) switch {Land.Wood=>Region.Orchard,Land.Hill=>Region.Quarry,Land.Marsh or Land.Water=>Region.Ford,_=>Region.Pass};

        // Woods, hills and marshes as ellipses with ragged edges.
        static readonly (Land land,float x,float y,float w,float h)[] country={
            (Land.Wood,-200,425,130,60),(Land.Wood,-350,25,90,66),(Land.Wood,262,-92,96,58),(Land.Wood,352,392,80,60),(Land.Wood,-330,-345,84,54),(Land.Wood,60,205,60,60),
            (Land.Hill,585,20,92,170),(Land.Hill,330,-315,140,66),(Land.Hill,70,-232,66,52),(Land.Hill,-505,-300,80,110),(Land.Hill,395,82,66,54),(Land.Hill,-320,320,72,52),
            (Land.Wood,-130,520,96,44),(Land.Wood,320,505,110,52),(Land.Wood,690,430,96,72),(Land.Wood,690,-220,110,74),(Land.Wood,-215,-545,76,52),(Land.Wood,390,-540,84,46),
            (Land.Hill,880,20,86,120),(Land.Hill,670,-505,96,58),(Land.Hill,-440,470,66,58),(Land.Hill,720,90,74,66),(Land.Hill,640,650,110,46),(Land.Hill,-470,-560,64,60),
            (Land.Marsh,20,-520,74,46),(Land.Marsh,860,-560,100,70),(Land.Marsh,660,-60,62,46),(Land.Marsh,-200,650,84,40),
            (Land.Marsh,-140,-400,100,56),(Land.Marsh,-392,200,66,44),(Land.Marsh,-20,-120,50,54)
        };
        static readonly Vector2[] river={new(-64,710),new(-30,590),new(-6,470),new(-16,330),new(22,215),new(26,96),new(6,-20),new(-34,-150),new(-44,-300),new(-76,-470),new(-20,-600),new(30,-710)};

        static float Off(Vector2 p,Vector2 a,Vector2 b)
        {
            var ab=b-a;
            return Vector2.Distance(p,a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude));
        }
        public static float FromRoad(Vector2 p)
        {
            float best=999;
            for(int i=0;i<Roads.GetLength(0);i++) best=Mathf.Min(best,Off(p,Map[Roads[i,0]],Map[Roads[i,1]]));
            return best;
        }
        public static Land LandAt(Vector2 p)=>FromRoad(p)<9?Land.Road:UnderlyingLand(p);
        static Land UnderlyingLand(Vector2 p)
        {
            float rough=Mathf.PerlinNoise(p.x*.018f+40,p.y*.018f+40);
            if(p.x<-586+rough*42 || p.y<South || p.y>North || p.x>East) return Land.Deep;
            if(new Vector2((p.x-30)/56,(p.y-88)/34).magnitude<.8f+rough*.4f) return Land.Deep;
            for(int i=1;i<river.Length;i++) if(Off(p,river[i-1],river[i])<5+rough*6) return Land.Water;
            foreach(var c in country) if(new Vector2((p.x-c.x)/c.w,(p.y-c.y)/c.h).magnitude<.72f+rough*.56f) return c.land;
            return Land.Plain;
        }
        // Share of road speed that each kind of country allows.
        public static float Ease(Land l)=>l switch {Land.Road=>1,Land.Plain=>.78f,Land.Wood=>.55f,Land.Hill=>.5f,Land.Marsh=>.42f,Land.Water=>.3f,_=>.12f};

        // Map units an hour on a road. Large and heavy companies are slow; riders and scouts help.
        public float Pace
        {
            get
            {
                // Prisoners in chains slow everybody down.
                float men=Size+captives*.5f;
                return 18*(1-Mathf.Min(.28f,men*.0055f))*(1+.18f*troops.riders/men+.03f*craft[3]+(FreeCompanion(1)?.05f:0)+.15f*Remounted+.015f*Helps(Office.Scout))*(Load>Wagons*3/4?.88f:1)*(Perked(Perk.Pathfinder)?1.06f:1)*Going;
            }
        }
        public float Sight=>(120+(FreeCompanion(1)?30:0)+8*Helps(Office.Scout)+craft[3]*14+(Perked(Perk.FarSight)?30:0))*Haze;
        public bool Sees(Vector2 p)=>(p-Spot).sqrMagnitude<=Sight*Sight;

        // Days that a march along a straight line takes.
        float Toil(Vector2 a,Vector2 b)
        {
            int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/14));
            float sum=0,step=Vector2.Distance(a,b)/n;
            for(int i=0;i<n;i++) sum+=step/Ease(LandAt(Vector2.Lerp(a,b,(i+.5f)/n)));
            return sum/(Pace*24);
        }
        // The quickest way: straight there, or along the roads for part of it.
        float Chart(Vector2 goal,List<Vector2> way)
        {
            var from=Spot;
            var cost=new float[Sites];var last=new int[Sites];var done=new bool[Sites];
            for(int i=0;i<Sites;i++){cost[i]=Vector2.Distance(from,Map[i])>700?999:Toil(from,Map[i]);last[i]=-1;}
            float rate=1/(Pace*24);
            for(int k=0;k<Sites;k++)
            {
                int a=-1;
                for(int i=0;i<Sites;i++) if(!done[i] && (a<0 || cost[i]<cost[a])) a=i;
                done[a]=true;
                for(int b=0;b<Sites;b++)
                {
                    if(!Linked(a,b)) continue;
                    float d=cost[a]+Vector2.Distance(Map[a],Map[b])*rate;
                    if(d<cost[b]){cost[b]=d;last[b]=a;}
                }
            }
            float best=Toil(from,goal);int via=-1;
            for(int i=0;i<Sites;i++)
            {
                if(cost[i]>=best) continue;
                float d=cost[i]+Toil(Map[i],goal);
                if(d<best-.001f){best=d;via=i;}
            }
            way?.Clear();
            if(way!=null)
            {
                for(int i=via;i>=0;i=last[i]) if((Map[i]-from).sqrMagnitude>1) way.Insert(0,Map[i]);
                if(way.Count==0 || (way[^1]-goal).sqrMagnitude>1) way.Add(goal);
            }
            return best;
        }
        public float DaysTo(Vector2 goal)=>Chart(goal,null);
        public static bool Linked(int a,int b)
        {
            for(int i=0;i<Roads.GetLength(0);i++)
                if(Roads[i,0]==a && Roads[i,1]==b || Roads[i,1]==a && Roads[i,0]==b)return true;
            return false;
        }

        // Orders to march. They only set the goal: March moves the company.
        bool Halted()
        {
            if(OnCampaign && !Barred){message="Leave service to travel independently.";return true;}
            if(foe>=0){message=lords[foe].name+" blocks your way. Fight, pay or slip past.";return true;}
            if(ambush>0 || sortie){message="Deal with the attackers first.";return true;}
            if(prisoner>=0){message="First decide what to do with "+lords[prisoner].name+".";return true;}
            return false;
        }
        public void Stop(){route.Clear();toSite=toLord=toBand=toMark=toFolk=-1;toStrife=false;}
        bool Leave(Vector2 goal)
        {
            if(Halted()) return false;
            NotePrices();
            Stop();
            Chart(goal,route);
            return true;
        }
        public void MarchTo(int site)
        {
            if(site==here && !afield){message="You are already in "+Site.name+".";return;}
            if(Leave(Map[site])){toSite=site;message="Marching to "+places[site].name+".";}
        }
        public void MarchTo(Vector2 point)
        {
            point=new(Mathf.Clamp(point.x,West+50,East-10),Mathf.Clamp(point.y,South+10,North-10));
            if(LandAt(point)==Land.Deep){message="Only boats go there.";return;}
            if(Leave(point)) message="Marching across country.";
        }
        public void Pursue(int lord)
        {
            if((uint)lord>=lords.Length || lords[lord].held>0 || !Sees(lords[lord].At)){message="You have lost sight of them.";return;}
            if(!afield && Beside(lord)){if(Enemy(lord)){Confront(lord,false);cornered=false;message="You caught up with "+lords[lord].name+".";} else greet=LordBase+lord;return;}
            if(Leave(lords[lord].At)){toLord=lord;message=(Enemy(lord)?"Hunting ":"Riding to meet ")+lords[lord].name+".";}
        }
        public void Hunt(int band)
        {
            if((uint)band>=bands.Count || !Sees(bands[band].At)){message="You have lost sight of them.";return;}
            if(Leave(bands[band].At)){toBand=band;message=$"Hunting {bands[band].men} raiders.";}
        }
        public void Seek(int mark)
        {
            if((uint)mark>=Marks.Length) return;
            if(Leave(Marks[mark].at)){toMark=mark;message="Marching to "+Marks[mark].name+".";}
        }

        // March all the way to a settlement, or until something stops the company. Here: rest for a day.
        public void Travel(int to)
        {
            if(Halted()) return;
            if(to==here && !afield){Rest();return;}
            MarchTo(to);
            for(int i=0;i<900 && Marching;i++) March(1);
        }
        public void Rest()
        {
            if(Halted()) return;
            Stop();
            message="Rested for a day.";
            for(int i=0;i<24 && !Barred;i++) Pass(1);
        }

        public void March(float hours)
        {
            while(hours>0 && Marching && !Barred)
            {
                float step=Mathf.Min(hours,.5f);
                hours-=step;
                Step(step);
            }
            if(Barred) Stop();
        }

        [NonSerialized] float paced;
        void Step(float hours)
        {
            Learn(Lesson.March);
            var at=Spot;
            if(!afield){afield=true;x=at.x;y=at.y;camp=-1;engines=0;making=0;}
            if(toLord>=0)
            {
                if(!Sees(lords[toLord].At) || lords[toLord].held>0 || lords[toLord].men<=0){message="You lost sight of "+lords[toLord].name+".";Stop();}
                else {route.Clear();route.Add(lords[toLord].At);}
            }
            if(toBand>=0)
            {
                if(toBand>=bands.Count || !Sees(bands[toBand].At)){message="The raiders got away.";Stop();}
                else {route.Clear();route.Add(bands[toBand].At);}
            }
            if(toFolk>=0)
            {
                var folk=Folk(toFolk);
                if(folk==null || !Sees(folk.At)){message="You have lost sight of them.";Stop();}
                else {route.Clear();route.Add(folk.At);}
            }
            float left=Pace*hours;
            // Every road teaches a scout something.
            paced+=left;
            if(paced>=12){Exercise(7,(int)(paced/12));paced%=12;}
            for(int guard=0;guard<20 && left>.001f && route.Count>0;guard++)
            {
                float ease=Ease(LandAt(at)),far=Vector2.Distance(at,route[0]);
                float go=Mathf.Min(far,Mathf.Min(left*ease,6));
                if(go>.001f)
                {
                    var heading=(route[0]-at).normalized;
                    marchX=heading.x;marchY=heading.y;
                }
                at=Vector2.MoveTowards(at,route[0],go);
                left-=go/ease;
                if(far-go<.5f) route.RemoveAt(0);
            }
            x=at.x;y=at.y;
            here=Closest(at);
            int site=toSite,mark=toMark;
            bool there=route.Count==0;
            // Arriving comes before the night, so that a day that ends at the gate ends inside it.
            if(there && site>=0) Enter(site);
            Spy();
            Pass(hours);
            if(!there || Barred) return;
            if(mark>=0 && afield){greet=MarkBase+mark;message=Marks[mark].name+".";}
            else if(toStrife) message=Nearby!=null?"You reached the battle.":SiegeOf(here)!=null?"The besiegers' camp lies before you.":"The fighting here is over.";
            else if(site<0 && toLord<0 && toBand<0 && toFolk<0) message="You halted in open country.";
            Stop();
        }

        public int Near(Party p)=>Closest(p.At);
        static int Closest(Vector2 p)
        {
            int best=0;
            for(int i=1;i<Sites;i++) if((Map[i]-p).sqrMagnitude<(Map[best]-p).sqrMagnitude) best=i;
            return best;
        }
        void Enter(int site)
        {
            here=site;afield=false;raid=-1;
            message="Arrived at "+Site.name+".";
            Arrive();
        }
        // The nearest friendly walls, after a defeat.
        void Regroup(){Stop();here=Haven();afield=false;raid=-1;}
        // Raiders who were paid or left behind look elsewhere for a while.
        void Lull()
        {
            if(raid>=0 && raid<bands.Count) bands[raid].calm=day+3;
            raid=-1;hunted=false;duty=-1;
            quietUntil=Mathf.Max(quietUntil,day+1);
        }
        public void LetGo()
        {
            if(ambush<=0 || !hunted) return;
            ambush=0;Lull();message="You let them go.";
        }

        // Time passes for everyone on the map.
        void Pass(float hours,bool hidden=false)
        {
            Roam(hours,hidden);
            Watch();
            hour+=hours;
            Rage();
            if(hour>=24)
            {
                hour-=24;
                Advance();
                if(afield && !Barred && ambush==0) Road();
            }
            if(afield && !Barred && !hidden) Meet();
        }

        // Interruptions by contact. A band or lord only attacks a company it can hope to beat.
        void Meet()
        {
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.held>0 || l.men<=0 || (l.At-Spot).sqrMagnitude>Touch*Touch || FightOf(i)!=null) continue;
                if(i==toLord)
                {
                    Stop();
                    if(Enemy(i)){Confront(i,false);cornered=false;message="You caught up with "+l.name+".";}
                    else {greet=LordBase+i;message="You met "+l.name+" on the road.";}
                    return;
                }
                if(day<quietUntil || !Enemy(i) || !Dares(i,Host(i))) continue;
                Confront(i,true);cornered=false;message=l.name+" of House "+l.house+" has found you.";
                return;
            }
            var folk=toFolk>=0?Folk(toFolk):null;
            if(folk!=null && (folk.At-Spot).sqrMagnitude<=Touch*Touch)
            {
                greet=RoadBase+toFolk;Stop();message="You met "+(folk.trader?"traders":"villagers")+" on the road.";
                return;
            }
            for(int i=0;i<bands.Count;i++)
            {
                var b=bands[i];
                if((b.At-Spot).sqrMagnitude>Touch*Touch) continue;
                bool chased=i==toBand;
                if(!chased && !Bold(b)) continue;
                raid=i;ambush=b.men;hunted=chased;Stop();
                message=chased?$"You caught {b.men} raiders in the open.":$"{b.men} raiders cut off your road.";
                return;
            }
        }
        // Raiders dare more in the dark.
        bool Bold(Band b)=>day>=quietUntil && b.calm<=day && b.men*(Dark?5:4)>=Size*3*(Warded(b.At)?2:1);

        void Roam(float hours,bool hidden=false)
        {
            float rest=Mathf.Max(1,(24-hour)*.7f);
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.held>0) continue;
                if(l.follow>0){l.At=Spot+new Vector2(14+i*3,-12);continue;}
                float gap=(l.At-Spot).magnitude;
                bool hunts=afield && !hidden && FightOf(i)==null && day>=quietUntil && gap<(l.Rivalry?145:85) && Enemy(i) && Dares(i,Force(i));
                var goal=hunts?Spot:Post(i);
                float speed=hunts?15*Ease(LandAt(l.At)):Vector2.Distance(l.At,goal)/rest;
                l.At=Vector2.MoveTowards(l.At,goal,speed*hours);
            }
            Ride(hours);Walk(hours);
            for(int i=bands.Count-1;i>=0;i--)
            {
                var b=bands[i];
                var gap=b.At-Spot;
                float speed=14.5f-b.men*.08f;
                var goal=new Vector2(b.tx,b.ty);
                if(afield && !hidden && gap.sqrMagnitude<80*80)
                {
                    if(Bold(b)) goal=Spot;
                    // Loot makes bad running gear, so a determined company catches up.
                    else if(Size*2>b.men*3){goal=b.At+gap.normalized*60;speed*=.75f;}
                }
                var next=Vector2.MoveTowards(b.At,goal,speed*Ease(LandAt(b.At))*hours);
                if(LandAt(next)==Land.Deep || (next-new Vector2(b.tx,b.ty)).sqrMagnitude<100) Wander(b,i);
                if(LandAt(next)!=Land.Deep) b.At=next;
            }
        }
        void Wander(Band b,int salt)
        {
            var den=dens[Chance(500+salt*3+(int)hour)%dens.Length];
            var town=Map[Chance(600+salt*5+(int)hour)%Sites];
            var goal=Vector2.Lerp(den,town,.75f);
            b.tx=goal.x;b.ty=goal.y;
        }

        // What the player knows about armies elsewhere: what was seen, and what allies report.
        void Watch()
        {
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.held==0 && l.men>0 && (l.house==side || i==spouse || Sees(l.At))) Note(l);
            }
            for(int i=0;i<Marks.Length;i++) if(explored[i]==0 && Sees(Marks[i].at)) {explored[i]=1;Tell("You found "+Marks[i].name+".");}
        }
        void Note(Lord l){l.seen=day;l.sx=l.x;l.sy=l.y;l.count=l.men;}
        // Known positions fade after ten days.
        public bool Known(int lord)=>lords[lord].held==0 && lords[lord].seen>0 && day-lords[lord].seen<=10;

        static readonly Vector2[] dens={new(-350,25),new(262,-92),new(70,-232),new(352,392),new(-200,425),new(-505,-300),new(395,82),
            new(-130,520),new(320,505),new(690,-220),new(880,20),new(-440,470),new(670,-505)};
        // Once a day: new bands leave the woods and hills, and marching armies clear others away.
        void Stir()
        {
            for(int i=bands.Count-1;i>=0;i--)
            {
                if(i==raid || bands[i].Deserters && day<bands[i].calm) continue;
                if(!bands[i].Deserters && day%4==0 && bands[i].men<60) bands[i].men++;
                foreach(var l in lords)
                    if(l.held==0 && l.men>bands[i].men && (l.At-bands[i].At).sqrMagnitude<30*30)
                    {
                        bands.RemoveAt(i);if(raid>i) raid--;if(toBand==i) toBand=-1;else if(toBand>i) toBand--;
                        break;
                    }
            }
            for(int k=0;k<2 && bands.Count<Mathf.Min(18,9+day/20);k++) Gather(k);
        }
        void Gather(int salt)
        {
            var den=dens[Chance(700+salt*11+bands.Count)%dens.Length];
            if((den-Spot).magnitude<Sight+20) return;
            var b=new Band{At=den,men=Mathf.Clamp(4+level+day/6+Chance(800+salt)%9-4,4,60)};
            Wander(b,salt+bands.Count);
            bands.Add(b);
        }

        bool Away()
        {
            if(!afield) return false;
            message="You are in open country. March to a settlement first.";
            return true;
        }

        // Campaigns saved on an older, smaller map gain the new settlements and their lords, and everyone gets a place on the map.
        public bool Grow()
        {
            var fresh=new Marches();
            Widen(ref glut);Widen(ref quotes);Widen(ref stores);
            void Extend<T>(ref T[] a,T[] start){if(a==null || a.Length is not (9 or 15) && a.Length!=9*Goods && a.Length!=15*Goods) return;int n=a.Length;Array.Resize(ref a,start.Length);Array.Copy(start,n,a,n,start.Length-n);}
            Extend(ref places,fresh.places);Extend(ref standing,fresh.standing);Extend(ref fief,fresh.fief);Extend(ref grant,fresh.grant);
            Extend(ref governor,fresh.governor);Extend(ref works,fresh.works);Extend(ref rising,fresh.rising);Extend(ref ready,fresh.ready);
            Extend(ref shops,fresh.shops);Extend(ref glut,fresh.glut);
            Extend(ref marketDays,fresh.marketDays);Extend(ref quotes,fresh.quotes);Extend(ref supplied,fresh.supplied);
            Extend(ref stores,fresh.stores);Extend(ref posted,fresh.posted);Extend(ref burned,fresh.burned);Extend(ref processGoods,fresh.processGoods);
            Extend(ref swords,fresh.swords);
            QuoteNew();
            if(lords!=null && lords.Length<fresh.lords.Length+4 && Array.TrueForAll(lords,l=>l!=null))
                for(int i=9;i<fresh.lords.Length;i++)
                {
                    var l=fresh.lords[i];
                    if(Array.Exists(lords,o=>o.name==l.name)) continue;
                    l.At=Map[l.at];l.men=Mathf.Min(Banner(day),l.men+day/10);
                    Array.Resize(ref lords,lords.Length+1);lords[^1]=l;
                }
            return places.Length==Sites;
        }
        bool Charted()
        {
            bands??=new();
            foreach(var b in bands)
                if(b!=null && b.Deserters)
                {
                    if(b.deserters.Count>BattlePlan.Most || b.deserters.Exists(s=>s==null || (uint)s.kind>=4 || (uint)s.tier>2 || s.arms==null))return false;
                    b.men=b.deserters.Count;
                }
            bands.RemoveAll(b=>b==null || b.men<1 || float.IsNaN(b.x+b.y+b.tx+b.ty));
            if(float.IsNaN(x+y+hour)) return false;
            hour=Mathf.Clamp(hour,0,23.9f);
            if(raid>=bands.Count) raid=-1;
            // Saves from before the open map hold no positions.
            if(Array.TrueForAll(lords,l=>l.x==0 && l.y==0)) Settle();
            if(foe<0)attacked=answered=false;
            RestoreWatch();RestoreMilitia();RestoreDiscord();
            return true;
        }
        public Marches(){Settle();Acquaint();}
        // Give every army the position of its settlement.
        void Settle()
        {
            foreach(var l in lords) l.At=Map[l.at];
            bands.Clear();
            for(int k=0;k<9;k++) Gather(k);
        }
    }
}
