using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Motion { None, War, Peace, Trade, Alliance, Law, Land }

    // What the great houses think of the player's side, what was signed with them, and the council that decides about it.
    public sealed partial class Marches
    {
        public const int TradeDays=30, AllianceDays=40, FriendlyAt=30;
        public int[] regard={0,0,0}, tradeUntil={0,0,0}, alliedUntil={0,0,0};
        // An ally at war who asks the player's side to join in.
        public int call=-1, callOn, callEnds, giftDay;
        // The question before the council. `subject` is a house, a law or a settlement, and `asker` a lord or -1 for the player.
        public Motion motion;
        public int subject, asker=-1, heir=-1, voteEnds, councilDay, swayed;
        public bool opposed;

        public bool Allied(House h)=>!unsworn && h!=House.Free && h!=side && alliedUntil[(int)h]>day;
        public bool Trading(House h)=>!unsworn && h!=House.Free && h!=side && tradeUntil[(int)h]>day;
        string Us=>side==House.Free?"You":"House "+side;
        void Regard(House h,int change)
        {
            if(h!=House.Free) regard[(int)h]=Mathf.Clamp(regard[(int)h]+change,-100,100);
        }
        // Harm done to one house pleases those who fight it.
        void Slight(House h,int harm)
        {
            if(h==side) return;
            Regard(h,-harm);
            for(int o=0;o<3;o++) if((House)o!=h && (House)o!=side && !AtWar(side,(House)o) && AtWar((House)o,h)) Regard((House)o,(harm+1)/2);
        }
        // Tolls from open roads.
        public int Tolls
        {
            get
            {
                int n=0;
                for(int h=0;h<3;h++) if(Trading((House)h)) n+=2+LandsOf((House)h);
                return n;
            }
        }
        int Wars(House except=House.Free)
        {
            int n=0;
            for(int h=0;h<3;h++) if((House)h!=side && (House)h!=except && AtWar(side,(House)h)) n++;
            return n;
        }

        public const int GiftCost=60;
        public void SendGift(House h)
        {
            if(unsworn || h==side || h==House.Free) return;
            if(day<giftDay){message=$"Your envoy is still on the road. Wait until day {giftDay}.";return;}
            if(!Pay(GiftCost)) return;
            giftDay=day+5;Regard(h,10);
            message=$"House {h} received your gift.   +10 regard";
        }

        public int EnvoyFee(Motion m,int on)=>m switch {Motion.Peace=>TruceCost((House)on),Motion.Trade=>60,Motion.Alliance=>120,_=>0};
        public string Title(Motion m,int on,int to)=>m switch {
            Motion.War=>"War with House "+(House)on,Motion.Peace=>"Peace with House "+(House)on,
            Motion.Trade=>"A trade pact with House "+(House)on,Motion.Alliance=>"An alliance with House "+(House)on,
            Motion.Law=>(Stands((Law)on)?"An end to the law: ":"A new law: ")+LawName((Law)on),Motion.Land=>places[on].name+" for "+(to<0?"you":lords[to].name),_=>""};

        // Why a question cannot be put to the council, or null.
        public string Obstacle(Motion m,int on,int to=-1)
        {
            if(unsworn) return "Only a house has a council.";
            if(m is Motion.War or Motion.Peace or Motion.Trade or Motion.Alliance)
            {
                var h=(House)on;
                if((uint)on>2 || h==side) return "That house is your own.";
                if(Gone(h)) return $"House {h} is no more.";
                bool war=AtWar(side,h);
                if(m==Motion.War) return war?$"You are already at war with House {h}.":null;
                if(m==Motion.Peace)
                    return !war?$"You are already at peace with House {h}.":
                        regard[on]<0 && Arms(h)*2>Arms(side)*3?$"House {h} expects to win and does not want peace.":null;
                if(war) return $"Make peace with House {h} first.";
                if(m==Motion.Trade) return Trading(h)?$"You already have a pact with House {h}.":regard[on]<0?$"House {h} does not trust you yet.":null;
                if(Allied(h)) return $"House {h} is already your ally.";
                if(league) return $"House {h} is afraid of you.";
                for(int o=0;o<3;o++) if(Allied((House)o)) return "One alliance is as much as you can honor.";
                return regard[on]<FriendlyAt?$"House {h} does not trust you yet.":null;
            }
            if(m==Motion.Law)
                return on<1 || on>LawCount?"The council does not decide that.":day<lawDay?$"The council will not change the law again before day {lawDay}.":null;
            if(m!=Motion.Land || (uint)on>=Sites) return "The council does not decide that.";
            bool free=places[on].owner==side && !Capital(on) && grant[on]<0 && !fief[on];
            bool heirs=to<0?!Ruler:to<lords.Length && Ruler && lords[to].house==side;
            return free && heirs?null:"That land cannot be granted.";
        }

        public List<int> Seats()
        {
            var seats=new List<int>();
            if(!unsworn) for(int i=0;i<lords.Length;i++) if(lords[i].house==side && lords[i].held==0) seats.Add(i);
            return seats;
        }
        public int Votes(int lord)=>2+(Array.IndexOf(grant,lord)>=0?1:0);
        public int MyVotes=>(Stands(Law.Council)?0:2)+Mathf.Min(4,renown/40)+Mathf.Min(3,Fiefs)+(Ruler?3:0);

        // What a lord would say without being asked for a favor.
        int Taste(int lord,Motion m,int on,int to)
        {
            var n=NatureOf(lord);
            int By(int kind,int bold,int proud,int greedy)=>n switch {Nature.Kind=>kind,Nature.Bold=>bold,Nature.Proud=>proud,_=>greedy};
            if(m is Motion.War or Motion.Peace)
            {
                var h=(House)on;
                bool strong=Arms(side)*10>Arms(h)*11,weak=Arms(side)*11<Arms(h)*10;
                if(m==Motion.War) return By(-4,3,1,-1)+(strong?1:weak?-2:0)-3*Wars()-(Trading(h)?By(2,1,2,4):0)-(Allied(h)?6:0)-regard[on]/25;
                return By(3,-3,-1,1)+(weak?2:strong?-1:0)+2*Wars(h);
            }
            if(m==Motion.Trade) return By(2,-2,-1,4)+regard[on]/20;
            if(m==Motion.Alliance) return By(1,1,-2,0)+regard[on]/20-1+Wars();
            if(m==Motion.Law)
                return Leaning((Law)on,By);
            if(to==lord) return 9;
            return to>=0?By(1,-1,-3,-2)+(Chums(lord,to)?6:Foes(lord,to)?-6:0):renown/40-Fiefs*2+By(1,0,-2,-1);
        }
        public bool Swayed(int lord)=>(swayed>>lord&1)!=0;
        // True when the lord will vote yes. A friend leans the player's way.
        public bool Favors(int lord,bool present=true)
        {
            if(lord==asker) return true;
            int pull=present?Mathf.Clamp(lords[lord].favor/8,-3,3)+(Swayed(lord)?6:0)+(lord==spouse?3:0):0;
            int bond=asker<0?0:Chums(lord,asker)?2:Foes(lord,asker)?-2:0;
            return Taste(lord,motion,subject,heir)+bond+(opposed?-pull:pull)>0;
        }
        public (int yes,int no) Tally(bool present=true)
        {
            int yes=0,no=0;
            if(present) {if(opposed) no+=MyVotes; else yes+=MyVotes;}
            foreach(int i in Seats()) if(Favors(i,present)) yes+=Votes(i); else no+=Votes(i);
            return (yes,no);
        }

        public void Propose(Motion m,int on,int to=-1)
        {
            if(motion!=Motion.None){message="The council already has a question before it.";return;}
            var why=Obstacle(m,on,to);
            if(why!=null){message=why;return;}
            if(day<councilDay){message=$"The council meets again on day {councilDay}.";return;}
            if(crowns<EnvoyFee(m,on)){message="You need "+EnvoyFee(m,on)+" crowns.";return;}
            motion=m;subject=on;heir=to;asker=-1;swayed=0;opposed=false;voteEnds=day+5;
            // A ruler without lords has nobody to ask.
            if(Seats().Count==0){Carry();councilDay=day+5;return;}
            message="The council has gathered: "+Title(m,on,to)+".";
        }
        public int SwayPrice(int lord)=>NatureOf(lord) switch {Nature.Greedy=>20,Nature.Proud=>50,_=>35};
        public void Sway(int lord)
        {
            if(motion==Motion.None || (uint)lord>=lords.Length || lords[lord].house!=side || lords[lord].held>0 || Swayed(lord)) return;
            if(lord==asker){message=lords[lord].name+" will not change sides on this.";return;}
            if(!Pay(SwayPrice(lord))) return;
            swayed|=1<<lord;
            message=lords[lord].name+" will think about it again.";
        }
        public void Side(bool against)
        {
            if(motion==Motion.None) return;
            if(asker<0 && against){message="You asked for this yourself.";return;}
            opposed=against;
        }
        // Counts the votes. A ruler who overrules the council gets the other answer, and resentment.
        public void Vote(bool overrule=false)
        {
            if(motion==Motion.None || overrule && !Ruler) return;
            var (yes,no)=Tally();
            bool passed=yes>no || yes==no && Ruler && !opposed;
            bool lost=passed==opposed;
            if(overrule && !lost){message="The council already agrees with you.";return;}
            bool done=overrule?!passed:passed;
            // Things may have changed since the question was asked.
            var why=done?Obstacle(motion,subject,heir):null;
            if(why!=null){Close();message=why;return;}
            if(done && asker<0 && crowns<EnvoyFee(motion,subject)){message="You need "+EnvoyFee(motion,subject)+" crowns.";return;}
            foreach(int i in Seats())
            {
                bool with=Favors(i)!=opposed;
                lords[i].favor+=with?1:overrule?-6:-1;
            }
            if(overrule) renown=Mathf.Max(0,renown-3); else if(!lost) renown++;
            string title=Title(motion,subject,heir),count=$"{Mathf.Max(yes,no)} votes to {Mathf.Min(yes,no)}";
            if(done){Carry();message+="   /   "+(overrule?"Against the council":count);}
            else {message="The council said no: "+title+".   /   "+(overrule?"Against the council":count);Close();}
            councilDay=day+5;
        }
        public void Withdraw()
        {
            if(motion==Motion.None) return;
            if(asker>=0 && !Ruler){message="That is for the council to decide.";return;}
            if(asker>=0) lords[asker].favor-=3;
            Close();councilDay=day+2;message="The question was dropped.";
        }
        void Close(){motion=Motion.None;asker=heir=-1;swayed=0;opposed=false;}

        // Does what the council decided.
        void Carry()
        {
            var m=motion;
            int on=subject,to=heir;
            if(asker<0) crowns-=EnvoyFee(m,on);
            Close();
            var h=(House)on;
            switch(m)
            {
                case Motion.War: Declare(h); break;
                case Motion.Peace:
                    Settle(h);
                    message=$"Peace with House {h} for {Peace} days.";Tell(message);
                    break;
                case Motion.Trade:
                    tradeUntil[on]=day+TradeDays;peaceUntil[on]=Mathf.Max(peaceUntil[on],tradeUntil[on]);Regard(h,5);
                    message=$"{Us} signed a trade pact with House {h}.";Tell(message);
                    break;
                case Motion.Alliance:
                    alliedUntil[on]=day+AllianceDays;peaceUntil[on]=Mathf.Max(peaceUntil[on],alliedUntil[on]);Regard(h,10);
                    Share();
                    message=$"{Us} made an alliance with House {h}.";Tell(message);
                    break;
                case Motion.Law:
                    Enact((Law)on);
                    break;
                case Motion.Land:
                    if(to<0){fief[on]=true;message=places[on].name+" is yours to hold.";Tell(message);}
                    else
                    {
                        grant[on]=to;lords[to].favor+=25;Echo(to,16);
                        message=$"{places[on].name} now belongs to {lords[to].name}.   +25 favor";
                        Tell(lords[to].name+" was granted "+places[on].name+".");
                    }
                    break;
            }
        }
        void Settle(House h,bool home=true)
        {
            peaceUntil[(int)h]=day+Peace;if(Crowned) Recognize(3);
            // Prisoners go home when the war ends.
            if(home) foreach(int i in new List<int>(Kept())) if(lords[i].house==h) Unchain(lords[i],1);
            if(foe>=0 && lords[foe].house==h) foe=-1;
            if(offer==(int)h) offer=-1;
            Regard(h,5);
            foreach(int i in Seats()) lords[i].favor+=NatureOf(i) switch {Nature.Kind=>2,Nature.Bold=>-1,_=>0};
        }
        // Breaking one's word is remembered by everybody.
        void Declare(House h)
        {
            int i=(int)h;
            bool ally=Allied(h),trade=Trading(h);
            alliedUntil[i]=tradeUntil[i]=peaceUntil[i]=0;tribute[i]=0;
            Regard(h,ally?-50:trade?-30:-15);
            if(ally || trade)
            {
                renown=Mathf.Max(0,renown-(ally?10:5));Honor(-6);Recognize(-4);
                for(int o=0;o<3;o++) if(o!=i) Regard((House)o,-10);
            }
            if(call==i || call>=0 && callOn==i) call=-1;
            foreach(int l in Seats()) lords[l].favor+=NatureOf(l) switch {Nature.Kind=>-2,Nature.Bold=>1,_=>0};
            Share();
            message=$"{Us} declared war on House {h}.";Tell(message);
        }
        // Allies fight the same enemies.
        void Share()
        {
            for(int h=0;h<3;h++)
            {
                if(!Allied((House)h)) continue;
                peaceUntil[h]=Mathf.Max(peaceUntil[h],alliedUntil[h]);
                for(int o=0;o<3;o++) if(o!=h && (House)o!=side && AtWar(side,(House)o)) pacts[h+o-1]=Mathf.Min(pacts[h+o-1],day);
            }
        }

        public string Call=>call<0?null:$"House {(House)call} calls you to war against House {(House)callOn}. Answer by day {callEnds}.";
        public void Answer(bool join)
        {
            if(call<0) return;
            var friend=(House)call;var enemy=(House)callOn;
            call=-1;
            if(!Allied(friend)) return;
            if(join){Declare(enemy);Regard(friend,10);message=$"You ride with House {friend} against House {enemy}.   +10 regard";return;}
            alliedUntil[(int)friend]=0;Regard(friend,-15);renown=Mathf.Max(0,renown-2);Honor(-2);
            message=$"House {friend} waited for you. The alliance is over.";Tell(message);
        }

        void Embassies()
        {
            if(unsworn){Close();call=-1;return;}
            for(int h=0;h<3;h++)
            {
                if((House)h==side) continue;
                if(tradeUntil[h]==day) Tell($"The trade pact with House {(House)h} has run out.");
                if(alliedUntil[h]==day) Tell($"The alliance with House {(House)h} has run out.");
                if(day%4==0 && (Trading((House)h) || Allied((House)h))) Regard((House)h,1);
                else if(day%6==0) regard[h]-=Math.Sign(regard[h]);
            }
            Share();
            if(call>=0 && (day>callEnds || !Allied((House)call))) Answer(false);
            if(call<0) for(int h=0;h<3;h++) for(int o=0;o<3;o++)
            {
                if(o==h || (House)o==side || !Allied((House)h) || AtWar(side,(House)o) || Trading((House)o) || !AtWar((House)h,(House)o) || Fortune(950+h,100)>=12) continue;
                call=h;callOn=o;callEnds=day+4;
                message=Call;Tell(message);
            }
            Sit();
        }
        // Lords bring questions of their own.
        void Sit()
        {
            if(motion!=Motion.None)
            {
                if(day<=voteEnds) return;
                string title=Title(motion,subject,heir);
                if(asker<0 || Ruler)
                {
                    if(asker>=0) lords[asker].favor-=2;
                    Close();councilDay=day+3;Tell("The council went home without an answer.");
                    return;
                }
                var (yes,no)=Tally(false);
                councilDay=day+6;
                if(yes>no && Obstacle(motion,subject,heir)==null) Carry();
                else {Close();Tell("The council said no: "+title+".");}
                return;
            }
            var seats=Seats();
            if(day<15 || day<councilDay || day%6!=3 || seats.Count<2 || Fortune(900,100)>=60) return;
            int who=seats[Fortune(901,seats.Count)],best=2;
            var pick=Motion.None;int on=0;
            foreach(var m in new[]{Motion.War,Motion.Peace,Motion.Trade,Motion.Alliance,Motion.Law})
                for(int k=0;k<(m==Motion.Law?LawCount+1:3);k++)
                {
                    if(Obstacle(m,k)!=null) continue;
                    int want=Taste(who,m,k,-1);
                    if(want>best){best=want;pick=m;on=k;}
                }
            if(pick==Motion.None) return;
            motion=pick;subject=on;heir=-1;asker=who;swayed=0;opposed=false;voteEnds=day+4;
            Tell($"{lords[who].name} asks the council: {Title(pick,on,-1)}. It votes on day {voteEnds}.");
        }
        // Nothing that was signed outlives the oath it was signed under.
        void Forsake(House old,House to)
        {
            tradeUntil=new[]{0,0,0};alliedUntil=new[]{0,0,0};call=-1;Close();councilDay=day+3;
            if(old!=House.Free) Regard(old,-30);
            if(to!=House.Free) regard[(int)to]=0;
        }
        // The next piece of land the council could give away, starting from a settlement.
        public int Vacant(int from)
        {
            for(int k=0;k<Sites;k++)
            {
                int s=(from+k)%Sites;
                if(places[s].owner==side && !Capital(s) && grant[s]<0 && !fief[s]) return s;
            }
            return -1;
        }

        bool Embassy()
        {
            if(regard?.Length!=3) regard=new int[3];
            if(tradeUntil?.Length!=3) tradeUntil=new int[3];
            if(alliedUntil?.Length!=3) alliedUntil=new int[3];
            for(int h=0;h<3;h++) regard[h]=Mathf.Clamp(regard[h],-100,100);
            if(call>2 || callOn<0 || callOn>2 || call==callOn) call=-1;
            if(asker>=lords.Length || heir>=lords.Length || asker>=0 && lords[asker].house!=side || !Enum.IsDefined(typeof(Motion),motion) ||
                motion!=Motion.None && Obstacle(motion,subject,heir)!=null) Close();
            battered=Mathf.Clamp(battered,0,100);
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        const string Danger="FF9A7C";
        int lawPick, landPick, heirPick;
        // The other houses on the left, and the council on the right.
        void EnvoyPage()
        {
            Overlay=true;
            var w=World;
            var r=Page("Envoys",Middle,0,0,1150,656);
            Button(r,"Back",Top,-486,-49,130,WorldPage);
            Write(r,-48,"ENVOYS AND VOTES",28,Accent);
            void Do(Action act){act();battle.SaveWorld();EnvoyPage();}
            void Put(RectTransform box,float x,float y,float width,string text,Action act,bool on=false)=>Slim(Button(box,text,Top,x,y,width,()=>Do(act),on),44);
            int row=0;
            for(int i=0;i<3;i++)
            {
                int on=i;var h=(House)i;
                if(h==w.side) continue;
                var card=Box(r,Top,-286,-176-row++*158,540,146,"1C3944");
                if(w.Gone(h)){Write(card,-24,$"HOUSE {h.ToString().ToUpperInvariant()}",18,Quiet);Write(card,-73,$"House {h} ended on day {w.FellOn(h)}.",16,Quiet);continue;}
                bool war=w.AtWar(w.side,h);
                Write(card,-24,$"HOUSE {h.ToString().ToUpperInvariant()}   /   "+(war?"At war":w.Allied(h)?$"Allied until day {w.alliedUntil[i]}":w.Trading(h)?$"Trade pact until day {w.tradeUntil[i]}":$"Truce until day {w.peaceUntil[i]}"),18,war?Danger:Accent);
                Write(card,-54,$"Regard {w.regard[i]}   /   {w.LandsOf(h)} settlements"+(w.Allied(h) && w.Trading(h)?$"   /   Trade pact until day {w.tradeUntil[i]}":""),15,Quiet);
                Put(card,-196,-102,130,"Gift   "+Marches.GiftCost,()=>w.SendGift(h));
                if(war) Put(card,-20,-102,206,"Peace   "+w.EnvoyFee(Motion.Peace,i),()=>w.Propose(Motion.Peace,on));
                else
                {
                    Put(card,-68,-102,110,"War",()=>w.Propose(Motion.War,on));
                    Put(card,62,-102,134,"Trade   "+w.EnvoyFee(Motion.Trade,i),()=>w.Propose(Motion.Trade,on));
                    Put(card,198,-102,126,"Ally   "+w.EnvoyFee(Motion.Alliance,i),()=>w.Propose(Motion.Alliance,on));
                }
            }
            if(row<3) Wrap(Box(r,Top,-286,-176-row*158,540,146,"16303A"),-73,"A trade pact opens the roads: tolls every day and richer caravans. Allies fight your enemies, and expect you to fight theirs.",16,Quiet,500,110);

            var right=Box(r,Top,286,-334,540,462,"1A3540");
            float y=-24;
            if(w.call>=0)
            {
                Wrap(right,y-6,w.Call,16,Cream,500,46);
                Put(right,-130,y-56,250,"Join the war",()=>w.Answer(true),true);
                Put(right,130,y-56,250,"Stay out",()=>w.Answer(false));
                y-=104;
            }
            if(w.motion!=Motion.None)
            {
                Write(right,y,w.Title(w.motion,w.subject,w.heir),20,Accent);
                Write(right,y-28,w.asker<0?"You asked the council.":$"{w.lords[w.asker].name} asks the council. It votes on day {w.voteEnds}.",15,Quiet);
                var seats=w.Seats();
                float step=seats.Count>6?28:38,top=y-60;
                for(int k=0;k<seats.Count;k++)
                {
                    int lord=seats[k];
                    bool yes=w.Favors(lord);
                    float at=top-k*step;
                    Label(right,Top,-120,at,280,step,15,yes?Accent:Danger).text=$"{w.lords[lord].name}   /   {Marches.NatureOf(lord)}   /   "+(yes?"For":"Against")+$" {w.Votes(lord)}";
                    if(w.Swayed(lord) || lord==w.asker) continue;
                    Slim(Button(right,$"Persuade {w.lords[lord].name}   {w.SwayPrice(lord)}",Top,160,at,196,()=>Do(()=>w.Sway(lord))),step-4);
                }
                var (ayes,noes)=w.Tally();
                Write(right,-356,$"Your {w.MyVotes} votes count.   For {ayes}   /   Against {noes}",17,Cream);
                if(w.asker>=0){Put(right,-176,-394,160,"Vote for",()=>w.Side(false),!w.opposed);Put(right,-6,-394,160,"Vote against",()=>w.Side(true),w.opposed);}
                else Put(right,-91,-394,330,"Withdraw the question",w.Withdraw);
                Put(right,172,-394,176,"Call the vote",()=>w.Vote(),true);
                if(w.Ruler) Put(right,-91,-438,330,"Overrule the council",()=>w.Vote(true));
                if(w.Ruler && w.asker>=0) Put(right,172,-438,176,"Send them home",w.Withdraw);
            }
            else
            {
                Write(right,y,"THE COUNCIL",20,Accent);
                Wrap(right,y-46,w.day<w.councilDay?$"The council meets again on day {w.councilDay}.":"Ask the lords for war, peace, a law or land. Each votes by nature, and friends lean your way.",16,Quiet,500,48);
                var law=(Law)(lawPick%Marches.LawCount+1);
                Put(right,-130,y-104,250,"Law   /   "+Marches.LawName(law),()=>lawPick++,w.Stands(law));
                Put(right,130,y-104,250,w.Stands(law)?"Ask to end this law":"Ask for this law",()=>w.Propose(Motion.Law,(int)law));
                Write(right,y-140,Marches.LawUse(law),15,Quiet);
                int land=w.Vacant(landPick%Marches.Sites);
                if(land<0) Write(right,y-184,"There is no free land to give.",16,Quiet);
                else
                {
                    var seats=w.Seats();
                    int heir=w.Ruler && seats.Count>0?seats[heirPick%seats.Count]:-1;
                    Put(right,-130,y-184,250,"Land   /   "+w.places[land].name,()=>landPick=land+1);
                    if(!w.Ruler) Put(right,130,y-184,250,"Ask for this land",()=>w.Propose(Motion.Land,land));
                    else if(heir>=0)
                    {
                        Put(right,130,y-184,250,"For   /   "+w.lords[heir].name,()=>heirPick++);
                        Put(right,0,y-234,510,"Ask to grant this land",()=>w.Propose(Motion.Land,land,heir));
                    }
                }
            }
            Report(r,-620);
        }
    }
}
