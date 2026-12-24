using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Errand { Supply, Bounty }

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

    // Nine notables, one per settlement, then the four companions.
    public static class Notables
    {
        public const int Companion=9;
        static readonly (string name,string title,int home)[] people={
            ("Ilyse","Marshal of the Tide",0),("Tam","Reeve of Clover",1),("Hob","Castellan of Northwatch",2),
            ("Nell","Ferrywoman",3),("Quill","Harbourmaster",4),("Casimir","Steward of Red Arch",5),
            ("Rowena","Elder of Pinecroft",6),("Adeo","Guildmaster",7),("Ysolde","Keeper of the Star",8),
            ("Sela","Surgeon",1),("Orin","Scout",6),("Bram","Drillmaster",4),("Vey","Seer",7)
        };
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
        public int[] standing=new int[9];
        public List<Contract> contracts=new();
        [NonSerialized] public bool finale;

        public bool Has(int companion)=>companion switch {0=>healer,1=>scout,2=>warden,_=>sage};
        public int Officers=>(healer?1:0)+(scout?1:0)+(warden?1:0)+(sage?1:0);

        // Troops can use their standard kit and any type of equipment the captain has bought.
        public bool Issued(int slot,int index,int group)
        {
            var kit=CompanySetup.Standard()[group];
            int standard=slot==0?(int)kit.weapon:slot==1?(int)kit.missile:(int)kit.armor;
            return index==standard || (purchased[slot]&(1<<index))!=0;
        }

        void Favor(int site,int amount)=>standing[site]=Mathf.Clamp(standing[site]+amount,-30,60);

        public string StoryGoal=>chapter switch {
            0=>"Speak with Marshal Ilyse in Saltmere.",
            1=>wins>mark?"Report your victory to Ilyse in Saltmere.":"Win a battle to prove the company.",
            2=>"Hear the elders:"+((heard&1)==0?"  Tam in Clover.":"")+((heard&2)==0?"  Rowena in Pinecroft.":""),
            3=>$"Bring three loads of iron to Hob in Northwatch. You hold {cargo[1]}.",
            4=>places[5].owner==House.Tide?"Tell Ilyse that Red Arch is yours.":"Take the keep at Red Arch.",
            5=>places[8].owner==House.Tide?"Return to Ilyse in Saltmere.":"Take the keep at Starfall.",
            6=>"Decide the valley's future with Ilyse in Saltmere.",
            _=>"The story is told. The marches are still yours to roam."
        };
        public int StorySite=>chapter switch {
            1=>wins>mark?0:-1, 2=>(heard&1)==0?1:6, 3=>2,
            4=>places[5].owner==House.Tide?0:5, 5=>places[8].owner==House.Tide?0:8, 0 or 6=>0, _=>-1
        };

        public IEnumerable<int> PeopleHere()
        {
            yield return here;
            for(int i=Notables.Companion;i<Notables.Count;i++)
                if(Notables.Home(i)==here && !Has(i-Notables.Companion)) yield return i;
        }

        public string Describe(Contract c)=>c.kind==Errand.Supply
            ? $"{places[c.giver].name}: bring {c.amount} {((TradeGood)c.item).ToString().ToLowerInvariant()} by day {c.due}   ({cargo[c.item]} held)"
            : c.done ? $"{places[c.giver].name}: collect your bounty by day {c.due}"
            : $"{places[c.giver].name}: win a battle at {places[c.target].name} by day {c.due}";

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
            bool supply=turn%2==0;
            int item=(site+turn)%3, amount=2+level/3;
            return new Contract{
                kind=supply?Errand.Supply:Errand.Bounty,giver=site,target=supply?site:neighbour,item=item,amount=amount,
                due=day+(supply?7:8),reward=supply?amount*(22+item*11):85+level*10
            };
        }

        public Speech Converse(int who)
        {
            var s=new Speech();
            if(who>=Notables.Companion) Hire(who-Notables.Companion,s);
            else
            {
                s.Line=standing[who]>=20?"Always good to see a friend. What do you need?":
                    standing[who]<=-10?"You again. Speak quickly.":
                    Safe?"Welcome, captain. The roads have been unkind.":"You come under a white flag, so I will hear you.";
                Story(who,s);
                Work(who,s);
            }
            return s;
        }

        void Hire(int id,Speech s)
        {
            bool friend=standing[Notables.Home(id+Notables.Companion)]>=20;
            s.Line=id switch {
                0=>"I patch up whoever is bleeding. One soldier per battle walks home because of me.",
                1=>"I know every track in the valley. Ride and shoot the way I show you and you will feel it.",
                2=>"Your recruits hold spears like brooms. Give me a month and they will hold a line.",
                _=>"The star over the keep is waking. I would rather study it beside someone who listens."
            }+(friend?" You did right by my neighbours. I will come for nothing.":"");
            s.Add(friend?"Join us.":"Join us.   85 crowns",()=>Companion(id));
        }

        void Story(int who,Speech s)
        {
            void Next(string text,int crownsWon,int xpWon)
            {
                chapter++;crowns+=crownsWon;Gain(xpWon);
                message=text+(crownsWon>0?$"  (+{crownsWon} crowns, +{xpWon} XP)":"");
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
            if(choice==2) {for(int i=1;i<3;i++)peaceUntil[i]=day+60;for(int i=0;i<9;i++)Favor(i,15);}
            if(choice==3) for(int i=0;i<9;i++)Favor(i,5);
            message=Epilogue[0];
        }

        public string[] Epilogue=>ending switch {
            1=>new[]{"THE CROWN OF THE VALLEY","You were crowned at Saltmere while the paint on the banners was still wet. The roads grew safe and the taxes grew regular. In Pinecroft, Rowena kept a small bell wrapped in cloth, in case it was needed."},
            2=>new[]{"THE THREE BELLS","The bells rang together for the first time in sixty years. The council argued for nine days and agreed on a wall. Tam says it is the first one Clover has ever owned."},
            _=>new[]{"THE OPEN ROAD","You left before the feast. Ilyse kept your place at the table for a year. Travellers still say that when raiders gather in the pass, a teal banner is seen first."}
        };

        void Work(int who,Speech s)
        {
            var held=contracts.Find(c=>c.giver==who);
            if(held!=null)
            {
                if(held.kind==Errand.Supply && cargo[held.item]>=held.amount)
                    s.Add($"Your {((TradeGood)held.item).ToString().ToLowerInvariant()}, as agreed.   +{held.reward}",()=>{cargo[held.item]-=held.amount;Settle(held);});
                else if(held.done) s.Add($"The fighting is done.   +{held.reward}",()=>Settle(held));
                return;
            }
            if(contracts.Count>=3) return;
            var offer=Offer(who);
            s.Add(offer.kind==Errand.Supply
                ? $"Any work?   {offer.amount} {((TradeGood)offer.item).ToString().ToLowerInvariant()} for {offer.reward}"
                : $"Any work?   Battle at {places[offer.target].name} for {offer.reward}",()=>
            {
                contracts.Add(offer);
                message="Agreed. "+Describe(offer)+".";
            });
        }

        void Settle(Contract c)
        {
            contracts.Remove(c);crowns+=c.reward;Gain(35);Favor(c.giver,10);
            message=$"A pleasure doing business. (+{c.reward} crowns, +35 XP)";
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
                Favor(contracts[i].giver,-6);
                message="A contract from "+places[contracts[i].giver].name+" expired.";
                contracts.RemoveAt(i);
            }
        }

        internal bool Sound()
        {
            if(formation?.Length!=4 || Array.Exists(formation,f=>f==null) || standing?.Length!=9) return false;
            contracts??=new();
            contracts.RemoveAll(c=>c==null || (uint)c.giver>8 || (uint)c.target>8 || (uint)c.item>2 || c.amount<1);
            for(int i=0;i<4;i++) formation[i].Check((Group)(i+1));
            return chapter is >=0 and <=7 && ending is >=0 and <=3;
        }
    }
}
