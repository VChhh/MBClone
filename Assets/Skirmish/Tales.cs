using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Errand { Supply, Bounty, Escort, Lair, Rescue, Letter, Rival, Arms, Train, Scout, Fugitive, Debt }

    [Serializable]
    public sealed class Contract
    {
        public Errand kind;
        public int giver, target, item, amount, due, reward;
        public bool done;
    }

    public sealed class Speech
    {
        public string Line;
        public readonly List<(string text,Action act)> Replies=new();
        public void Add(string text,Action act)=>Replies.Add((text,act));
    }

    // One notable per settlement. The first four companions sit between the first nine and the rest, and the others come last.
    public static class Notables
    {
        public const int Companion=9;
        static readonly (string name,string title,int home)[] people={
            ("Ilyse","Marshal of the Tide",0),("Tam","Reeve of Clover",1),("Hob","Castellan of Northwatch",2),
            ("Nell","Ferrywoman",3),("Quill","Harbourmaster",4),("Casimir","Steward of Red Arch",5),
            ("Rowena","Elder of Pinecroft",6),("Adeo","Guildmaster",7),("Ysolde","Keeper of the Star",8),
            ("Sela","Surgeon",1),("Orin","Scout",6),("Bram","Drillmaster",4),("Vey","Seer",7),
            ("Osk","Netmaster",9),("Merrit","Beekeeper",10),("Dunstan","Saddler",11),("Greet","Wellkeeper",12),
            ("Halla","Lampwright",13),("Edda","Miller",14),
            ("Perrin","Shipwright",15),("Agda","Warden of the south",16),("Jory","Saltmaker",17),("Damaris","Cloth merchant",18),
            ("Volk","Master of hounds",19),("Binna","Cattle drover",20),("Lucan","Glassblower",21),("Thera","Keeper of the pass",22),
            ("Elsbet","Chandler",23),
            ("Kestrel","Falconer",0),("Dorrin","Sapper",4),("Maud","Quartermaster",7),("Ansgar","Landless knight",0),
            ("Linnet","Bonesetter",4),("Cade","Horse thief",7),("Ottoline","Disowned heir",0),("Fenn","Hedge mage",4)
        };
        public static int Of(int site)=>site<Companion?site:site+4;
        // Between a companion's number and a place in the list of people.
        public static int Friend(int companion)=>companion<4?Companion+companion:Marches.Sites+companion;
        public static int Which(int who)=>who<Marches.Sites+4?who-Companion:who-Marches.Sites;
        public static bool Joins(int who)=>who is >=Companion and <Companion+4 || who>=Marches.Sites+4 && who<people.Length;
        public static string Pal(int companion)=>people[Friend(companion)].name;
        public static int Count=>people.Length;
        public static string Name(int i)=>people[i].name;
        public static string Title(int i)=>people[i].title;
        public static int Home(int i)=>people[i].home;
    }

    public sealed partial class Marches
    {
        public CompanySetup[] formation=CompanySetup.Standard();
        public bool drilled, warden, sage;
        public int chapter, mark, heard, ending;
        public int[] standing=new int[Sites];
        public List<Contract> contracts=new();
        [NonSerialized] public bool finale;


        // Troops can use their standard kit and any type of equipment the captain has bought.
        public bool Issued(int slot,int index,int group)
        {
            var kit=CompanySetup.Standard()[group];
            int standard=slot==0?(int)kit.weapon:slot==1?(int)kit.missile:(int)kit.armor;
            return index==standard || (purchased[slot]&(1<<index))!=0;
        }

        void Favor(int site,int amount)=>standing[site]=Mathf.Clamp(standing[site]+amount,-30,60);

        public string StoryGoal=>cause>0?CauseGoal:side!=House.Tide?SagaGoal ?? "Hold all three keeps for "+(side==House.Free?"your own banner.":"House "+side+"."):chapter switch {
            0=>"Speak with Marshal Ilyse in Saltmere.",
            1=>wins>mark?"Report your victory to Ilyse in Saltmere.":"Win a battle to prove the company.",
            2=>"Hear the elders:"+((heard&1)==0?"  Tam in Clover.":"")+((heard&2)==0?"  Rowena in Pinecroft.":""),
            3=>$"Bring three loads of iron to Hob in Northwatch. You hold {cargo[1]}.",
            4=>places[5].owner==House.Tide?"Tell Ilyse that Red Arch is yours.":"Take the keep at Red Arch.",
            5=>places[8].owner==House.Tide?"Return to Ilyse in Saltmere.":"Take the keep at Starfall.",
            6=>"Decide the valley's future with Ilyse in Saltmere.",
            _=>"The story is told. The marches are still yours to roam."
        };
        public int StorySite=>side!=House.Tide?SagaSite:chapter switch {
            1=>wins>mark?0:-1, 2=>(heard&1)==0?1:6, 3=>2,
            4=>places[5].owner==House.Tide?0:5, 5=>places[8].owner==House.Tide?0:8, 0 or 6=>0, _=>-1
        };

        public IEnumerable<int> PeopleHere()
        {
            if(!afield)
            {
                yield return Notables.Of(here);
                for(int i=0;i<Friends;i++)
                    if(Lodging(i)==here && Around(i)) yield return Notables.Friend(i);
                for(int i=0;i<companies.Length;i++) if(companies[i].hired==0 && companies[i].at==here) yield return CompanyBase+i;
                for(int h=0;h<3;h++) if(Waiting(h) && Exile(h)==here) yield return ClaimBase+h;
            }
            for(int i=0;i<lords.Length;i++) if(Beside(i) && !Enemy(i)) yield return LordBase+i;
        }

        // The same work stays on offer for three days, so leaving and returning cannot reroll it.
        public Contract Offer(int site)
        {
            int turn=day/3+site*7;
            int neighbour=site;
            for(int i=0,skip=turn%3;i<places.Length*2;i++)
            {
                int to=(site+1+i)%places.Length;
                if(Linked(site,to) && skip--<=0){neighbour=to;break;}
            }
            var kind=(turn%9) switch {0 or 4=>Errand.Supply,1=>Errand.Bounty,2=>Errand.Escort,3=>Errand.Lair,5=>Errand.Rescue,7=>Errand.Fugitive,_=>places[site].type==SiteType.Village?Errand.Train:Errand.Scout};
            if(kind==Errand.Train) return new Contract{kind=kind,giver=site,target=site,item=0,amount=1,due=day+10,reward=80+level*8};
            if(kind==Errand.Scout)
            {
                int walls=Nearest(site,s=>places[s].type!=SiteType.Village && AtWar(places[site].owner,places[s].owner));
                if(walls>=0) return new Contract{kind=kind,giver=site,target=walls,item=0,amount=1,due=day+12,reward=75+level*8};
                kind=Errand.Bounty;
            }
            // Keeps and towns need weapons as well as goods.
            if(turn%9==4 && places[site].type!=SiteType.Village)
            {
                int arm=turn%4,pieces=2+level/6;
                return new Contract{kind=Errand.Arms,giver=site,target=site,item=arm,amount=Mathf.Min(4,pieces),due=day+14,reward=Mathf.Min(4,pieces)*(48+arm*8)+level*10};
            }
            bool supply=kind==Errand.Supply;
            int item=(site+turn)%Goods, amount=2+level/3;
            return new Contract{
                kind=kind,giver=site,target=supply?site:neighbour,item=item,amount=amount,due=day+(supply?7:8),
                reward=supply?amount*(worth[item]+10):kind switch {Errand.Escort=>60,Errand.Lair=>95,Errand.Rescue=>120,Errand.Fugitive=>100,_=>85}+level*10
            };
        }

        public Speech Converse(int who)
        {
            if(who>=RoadBase) return Chat(Folk(who-RoadBase));
            if(who>=ClaimBase) return Plead(who-ClaimBase);
            if(who>=CompanyBase) return Bargain(companies[who-CompanyBase]);
            if(who>=MarkBase) return Explore(who-MarkBase);
            if(who>=LordBase) return Parley(who-LordBase);
            var s=new Speech();
            if(Notables.Joins(who)){if(Has(Notables.Which(who))) Confide(Notables.Which(who),s);else Hire(Notables.Which(who),s);}
            else
            {
                int home=Notables.Home(who);
                s.Line=standing[home]>=20?"Always good to see a friend. What do you need?":
                    standing[home]<=-10?"You again. Speak quickly.":
                    Safe?"Welcome, captain. The roads have been unkind.":"You come under a white flag, so I will hear you.";
                Story(who,s);
                Work(home,s);
            }
            return s;
        }

        void Hire(int id,Speech s)
        {
            bool friend=Asks(id)==0;
            s.Line=id switch {
                0=>"I patch up whoever is bleeding. One soldier per battle walks home because of me.",
                1=>"I know every track in the valley. Ride and shoot the way I show you and you will feel it.",
                2=>"Your recruits hold spears like brooms. Give me a month and they will hold a line.",
                >3=>Fellows[id].Hello,
                _=>"The star over the keep is waking. I would rather study it beside someone who listens."
            }+(friend?" You did right by my neighbours. I will come for nothing.":"");
            s.Add(friend?"Join us.":$"Join us.   {Asks(id)} crowns",()=>Companion(id));
        }

        void Story(int who,Speech s)
        {
            void Next(string text,int crownsWon,int xpWon)
            {
                chapter++;crowns+=crownsWon;Gain(xpWon);
                message=text+(crownsWon>0?$"  (+{crownsWon} crowns, +{xpWon} XP)":"");
            }
            if(side!=House.Tide)
            {
                if(Saga(who,s)) return;
                if(who==0) s.Line=unsworn && chapter==0?"A captain without a banner. There is a place under mine, if you bring a name with you.":"You wore our colors once. Bring renown and a truce, and I may let you wear them again.";
                return;
            }
            switch(chapter)
            {
                case 0 when who==0:
                    s.Line="Thorn holds Red Arch. Ash sits in Starfall and calls it scholarship. I have one keep left and no captain I trust. Are you worth trusting?";
                    s.Add("Give me a battle and see.",()=>{mark=wins;Next("Then win one. Any field will do. Come back alive.",0,0);});
                    break;
                case 1 when who==0:
                    if(wins<=mark){s.Line="Win a battle first. Then we will talk about keeps.";break;}
                    s.Line="They tell me you held your ground. Good. Now I need to know why the valley will not rise with us.";
                    s.Add("Who should I ask?",()=>{heard=0;Next("Tam in Clover and Rowena in Pinecroft. They remember more than they say.",60,40);});
                    break;
                case 2 when who==1 && (heard&1)==0:
                    s.Line="You want to know why we keep our heads down?";
                    s.Add("Tell me.",()=>Hear(1,"Each house took our grain and promised a wall. We have paid for three walls and own none."));
                    break;
                case 2 when who==6 && (heard&2)==0:
                    s.Line="I was young when the three keeps shared one bell. Sit, if you have the time.";
                    s.Add("I have the time.",()=>Hear(2,"The keeps were built to guard the valley together. A single hand on all three was never the plan."));
                    break;
                case 3 when who==2:
                    s.Line="Red Arch has a gate as thick as my arm is long. I can build you a ram. I cannot build it out of hope.";
                    if(cargo[1]>=3) s.Add("Here are three loads of iron.",()=>{cargo[1]-=3;Favor(2,10);Next("That will do. The ram and ladders travel with you now. Go and knock.",90,60);});
                    break;
                case 4 when who==0 && places[5].owner==House.Tide:
                    s.Line="Red Arch! I heard the bell from here. One keep remains, and it is the one that frightens me.";
                    s.Add("Then I will go to Starfall.",()=>Next("Ash will not beg and will not run. Take more soldiers than you think you need.",150,90));
                    break;
                case 5 when who==0 && places[8].owner==House.Tide:
                    s.Line="Three keeps. My grandmother told me about this as if it were a fairy tale.";
                    s.Add("What happens now?",()=>Next("That is up to you. The army is yours, not mine. Tell me when you have decided.",200,120));
                    break;
                case 6 when who==0:
                    s.Line="You could be crowned by nightfall. Or we ring the bell and let the valley choose. Or you could simply go. What will it be?";
                    s.Add("I will wear the crown.",()=>End(1));
                    s.Add("Ring the bell. Let them choose.",()=>End(2));
                    s.Add("My work here is done.",()=>End(3));
                    break;
            }
        }

        void Hear(int bit,string line)
        {
            heard|=bit;Favor(bit==1?1:6,5);message=line;
            if(heard==3){chapter=3;Gain(50);message+=" Hob in Northwatch should hear this.";}
        }

        void End(int choice)
        {
            ending=choice;chapter=7;finale=true;marshal=true;
            if(choice==1) crowns+=300;
            if(choice==2) {for(int i=1;i<3;i++)peaceUntil[i]=day+60;for(int i=0;i<Sites;i++)Favor(i,15);}
            if(choice==3) for(int i=0;i<Sites;i++)Favor(i,5);
            message=Epilogue[0];
        }

        public string[] Epilogue=>ending switch {
            1=>new[]{"THE CROWN OF THE VALLEY","You were crowned at Saltmere while the paint on the banners was still wet. The roads grew safe and the taxes grew regular. In Pinecroft, Rowena kept a small bell wrapped in cloth, in case it was needed."},
            2=>new[]{"THE THREE BELLS","The bells rang together for the first time in sixty years. The council argued for nine days and agreed on a wall. Tam says it is the first one Clover has ever owned."},
            4=>new[]{"A NEW BANNER","Nobody had a name for the green banner, so the children of Clover gave it one. Three houses sent envoys in the same week. You kept them waiting, politely, until the harvest was in."},
            5=>new[]{"THE OTHER SIDE OF THE VALLEY","The three keeps answer to House "+side+" now. In Saltmere they still argue about the day you rode out of the gate, and whether anyone should have stopped you."},
            10=>ClaimEnd(),
            >=6=>SagaEnd(ending),
            _=>new[]{"THE OPEN ROAD","You left before the feast. Ilyse kept your place at the table for a year. Travellers still say that when raiders gather in the pass, a teal banner is seen first."}
        };

        void Work(int who,Speech s)
        {
            var held=contracts.Find(c=>c.giver==who);
            if(held!=null)
            {
                if(held.kind==Errand.Supply && cargo[held.item]>=held.amount)
                    s.Add($"Your {((TradeGood)held.item).ToString().ToLowerInvariant()}, as agreed.   +{held.reward}",()=>{cargo[held.item]-=held.amount;Settle(held);});
                else if(held.kind==Errand.Arms && Fitting(held)>=held.amount) s.Add($"Your {Arm(held.item)}, as agreed.   +{held.reward}",()=>HandOver(held));
                else if(held.done) s.Add($"The fighting is done.   +{held.reward}",()=>Settle(held));
                return;
            }
            if(contracts.Count>=3) return;
            var offer=who>=LordBase?Task(who-LordBase):Offer(who);
            s.Add(Pitch(offer),()=>
            {
                contracts.Add(offer);Learn(Lesson.Work);
                message="Agreed. "+Describe(offer)+".";
            });
        }

        void Settle(Contract c)
        {
            contracts.Remove(c);crowns+=c.reward;Gain(35);tally.work++;
            if(c.giver>=LordBase){lords[c.giver-LordBase].favor+=10;lords[c.giver-LordBase].deeds++;}
            else {Favor(c.giver,10);if(honor<40) Honor(1);}
            message=$"A pleasure doing business. (+{c.reward} crowns, +35 XP)";
            CheckGoal();
        }

        void Fought()
        {
            foreach(var c in contracts) if(c.kind==Errand.Bounty && c.target==here) c.done=true;
        }

        void Expire()
        {
            for(int i=contracts.Count-1;i>=0;i--)
            {
                if(contracts[i].due>=day) continue;
                Slight(contracts[i].giver,6);
                message="A contract from "+NameOrPlace(contracts[i].giver)+" expired.";
                Tell(message);
                contracts.RemoveAt(i);
            }
        }

        internal bool Sound()
        {
            if(formation?.Length!=4 || Array.Exists(formation,f=>f==null || !f.field.Valid || !f.veteran.Valid || !f.elite.Valid) || standing?.Length!=Sites) return false;
            for(int i=0;i<4;i++) formation[i].Check((Group)(i+1));
            vigor=Mathf.Clamp(vigor,20,100);PerksValid();Minded();Acquainted();Outlived();Bounded();
            if(!Independent() || !Courtly() || !Peopled() || !Befriended() || !Rooted() || !Governable() || !Enlisted() || !Rightful() || !Recorded()) return false;
            Embassy();Lettered();Herded();
            return chapter is >=0 and <=7 && ending is >=0 and <=10 && Stocked() && SkillsValid() && EffortValid() && InfirmaryValid() && ExchangeValid() && ForgeValid() && Governed() && Accounted() && WarehousesValid() && Bound() && Contested() && Marshaled() && Known() && Charted() && Wild();
        }
    }
}
