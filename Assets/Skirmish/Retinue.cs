using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // Offices in the company. Whoever holds one helps everybody, and best at what they know.
    public enum Office { Surgeon, Scout, Quartermaster, Engineer }
    // What companions have opinions about.
    public enum Act { Raid, Flight, Hunger, Arrears, Crime, Defeat, Mourning, Mercy, Glory, Feast }

    // Everything about a companion that never changes.
    public sealed class Fellow
    {
        public Office Craft;
        public Officer Style;
        public Act Likes, Hates;
        public int Friend, Rival, Level;
        public Calling Calling;
        public bool Rides;
        public string Hello;
        public string[] Talk;
        public Fellow(Office craft,Officer style,Act likes,Act hates,int friend,int rival,Calling calling,int level=1,bool rides=false,string hello=null,params string[] talk)
        {
            Craft=craft;Style=style;Likes=likes;Hates=hates;Friend=friend;Rival=rival;Calling=calling;Level=level;Rides=rides;Hello=hello;Talk=talk;
        }
    }

    // Twelve companions: who travels along, what they think of it, and what they do for the company.
    public sealed partial class Marches
    {
        public const int Friends=12;
        public static readonly Fellow[] Fellows={
            new(Office.Surgeon,Officer.Protector,Act.Mercy,Act.Mourning,8,7,Calling.Seer),
            new(Office.Scout,Officer.Marksman,Act.Feast,Act.Raid,4,10,Calling.Hunter),
            new(Office.Quartermaster,Officer.Striker,Act.Glory,Act.Flight,7,9,Calling.Warden),
            new(Office.Engineer,Officer.Adept,Act.Mercy,Act.Hunger,11,6,Calling.Seer),
            new(Office.Scout,Officer.Marksman,Act.Glory,Act.Arrears,1,8,Calling.Hunter,2,false,
                "My hawk sees farther than your scouts, and she eats less. I shoot what she finds.",
                "She came back with a vole. It is a compliment.","Two armies were on that ridge this morning. One of them was crows."),
            new(Office.Engineer,Officer.Protector,Act.Feast,Act.Hunger,6,11,Calling.Warden,2,false,
                "Walls are only stones that have been told to stand still. I tell them otherwise.",
                "That bridge will hold us once. I would not ask it twice.","A good ditch wins more fights than a good speech."),
            new(Office.Quartermaster,Officer.Protector,Act.Feast,Act.Crime,5,3,Calling.Warden,1,false,
                "Show me your ledgers. No? Then show me your mules. I can tell the rest from those.",
                "Someone has been feeding the mules twice. It is cheaper than the other way round.","We have flour for nine days and stories for thirty."),
            new(Office.Engineer,Officer.Rider,Act.Glory,Act.Raid,2,0,Calling.Lancer,4,true,
                "I had land, a horse and a lord. I still have the horse.",
                "A charge is simple. It is turning round afterwards that takes twenty years.","My old lord's banner looks smaller from this side."),
            new(Office.Surgeon,Officer.Protector,Act.Mercy,Act.Raid,0,4,Calling.Hunter,2,false,
                "Bones want to heal. Most surgeons only get in their way.",
                "He asked if it would hurt. I said yes. People stay so still when you are honest.","Clean water, clean hands, and no heroes. That is the whole craft."),
            new(Office.Scout,Officer.Rider,Act.Raid,Act.Arrears,10,2,Calling.Lancer,2,true,
                "I never stole a horse that was happy where it was. Do you pay on time?",
                "Nice town. Badly built stables.","I know three ways out of here. You should always know three."),
            new(Office.Quartermaster,Officer.Striker,Act.Glory,Act.Defeat,9,1,Calling.Warden,3,true,
                "My father signed me out of the family in good ink. I would like him to read about me.",
                "You hold your cup like a farmer. Do not change it. They trust you for it.","I wrote to my father again. I described the weather, and then the victories."),
            new(Office.Surgeon,Officer.Adept,Act.Mercy,Act.Mourning,3,5,Calling.Seer,3,false,
                "They call it hedge magic because it grows without permission. It keeps people alive all the same.",
                "The nettles are early. So is the war.","I asked the river about tomorrow. It was very vague.")
        };
        // Everyone after the first four, one bit each. The first four have their own fields in old campaigns.
        public int joined;
        public bool Has(int companion)=>companion switch {0=>healer,1=>scout,2=>warden,3=>sage,_=>(uint)companion<Friends && (joined>>companion&1)!=0};
        void Enroll(int companion,bool on)
        {
            switch(companion)
            {
                case 0:healer=on;break;case 1:scout=on;break;case 2:warden=on;break;case 3:sage=on;break;
                default:joined=on?joined|1<<companion:joined&~(1<<companion);break;
            }
            if(on) return;
            foreach(var f in formation) if(f.leader==companion+1){f.leader=0;f.captain=Officer.None;}
            for(int i=0;i<office.Length;i++) if(office[i]==companion+1) office[i]=0;
        }
        public int Retinue { get { int n=0; for(int i=0;i<Friends;i++) if(Has(i)) n++; return n; } }

        // The first four stay at home until somebody asks them. The others move from town to town.
        public int Lodging(int companion)
        {
            if(companion<4) return Notables.Home(Notables.Friend(companion));
            int k=companion*5+fate%7+(day+companion*3)/14;
            return towns[k%towns.Length];
        }
        public bool Around(int companion)=>!Has(companion) && VassalOf(companion)<0 && day>=heroes[companion].away;
        public int Asks(int companion)=>companion<4?standing[Lodging(companion)]>=20?0:85:55+30*heroes[companion].level;
        public void Companion(int id)
        {
            if(Has(id)){message="Already travelling with you.";return;}
            if(VassalOf(id)>=0){message="A lord has land to look after.";return;}
            if(Asks(id)>0 && !Pay(Asks(id)))return;
            Enroll(id,true);
            heroes[id].mood=Mathf.Max(heroes[id].mood,Content);
            message=id switch {
                0=>"Sela will rescue one casualty per battle.",1=>"Orin improves mounted control and marksmanship.",
                2=>"Bram adds a training point after each victory.",3=>"Vey strengthens your spells.",
                _=>Notables.Pal(id)+" rides with you now. Give everyone an office on the Companions page."
            };
        }

        // Offices.
        public int[] office={0,0,0,0};
        // How much the holder of an office does for the company: 0 when nobody fit holds it, 5 at most.
        public int Helps(Office o)
        {
            int who=office[(int)o]-1;
            return who<0 || !Fit(who)?0:(Fellows[who].Craft==o?2:1)+heroes[who].level/4;
        }
        public static string OfficeUse(Office o)=>o switch {
            Office.Surgeon=>"saves wounded soldiers",Office.Scout=>"faster marches, longer sight",Office.Quartermaster=>"fuller wagons, lower pay",_=>"siege engines sooner"};
        public void Entitle(int companion)
        {
            if(!Has(companion)) return;
            int now=Array.IndexOf(office,companion+1);
            if(now>=0) office[now]=0;
            // The next office after the one just given up, starting with the companion's own craft.
            int next=now<0?(int)Fellows[companion].Craft:(now+1)%4;
            if(now>=0 && next==(int)Fellows[companion].Craft){message=Notables.Pal(companion)+" holds no office now.";return;}
            office[next]=companion+1;
            message=Notables.Pal(companion)+" is your "+((Office)next).ToString().ToLowerInvariant()+" now.";
        }

        // Command of a division. Everyone teaches it in their own way, as far as that suits its soldiers.
        public static Officer Suits(Officer style,Group group)=>style switch {
            Officer.Rider when group!=Group.Riders=>Officer.Striker,Officer.Marksman when group is not (Group.Bows or Group.Riders)=>Officer.Protector,
            Officer.Adept when group!=Group.Mystics=>Officer.Protector,Officer.Striker when group is Group.Bows=>Officer.Marksman,Officer.Striker when group is Group.Mystics=>Officer.Protector,_=>style};
        public void Promote(CompanySetup division)
        {
            int next=division.leader;
            do next=(next+1)%(Friends+1);
            while(next>0 && (!Has(next-1) || Array.Exists(formation,f=>f!=division && f.leader==next)));
            division.leader=next;
            division.captain=next==0?Officer.None:Suits(Fellows[next-1].Style,division.group);
        }

        // Opinions.
        const int Content=60, Uneasy=35, Leaving=15;
        public static string ActName(Act a)=>a switch {
            Act.Raid=>"burning villages",Act.Flight=>"running from a fight",Act.Hunger=>"empty pots",Act.Arrears=>"late pay",Act.Crime=>"theft",
            Act.Defeat=>"defeat",Act.Mourning=>"heavy losses",Act.Mercy=>"mercy",Act.Glory=>"beating a stronger enemy",_=>"feasts and full cups"};
        public static string Humor(int mood)=>mood>=80?"Devoted":mood>=Content-10?"Content":mood>=Uneasy?"Doubtful":"Wants to leave";
        void Feel(Act act,int weight)
        {
            for(int i=0;i<Friends;i++)
            {
                if(!Has(i)) continue;
                var f=Fellows[i];
                if(f.Likes==act) Sway(i,weight);
                else if(f.Hates==act) Sway(i,-weight-weight/2);
            }
        }
        void Sway(int companion,int by)
        {
            var h=heroes[companion];
            int before=h.mood;
            h.mood=Mathf.Clamp(h.mood+by,0,100);
            if(before>=Uneasy && h.mood<Uneasy) Tell(Notables.Pal(companion)+" is thinking of leaving. A talk might help.");
        }
        // Once a day: moods settle, friends and rivals make themselves felt, and the unhappiest ride away.
        void Fellowship()
        {
            for(int i=0;i<Friends;i++)
            {
                var h=heroes[i];
                if(h.rest>0) h.rest--;
                CheckCaptivity(i);
                if(h.heldBy>0)continue;
                if(!Has(i)) continue;
                var f=Fellows[i];
                if(day%3==0) h.mood+=Math.Sign(Content-h.mood);
                if((day+i)%7==0)
                {
                    if(Has(f.Friend)) Sway(i,3);
                    if(Has(f.Rival))
                    {
                        Sway(i,-5);
                        if(i<f.Rival) Tell($"{Notables.Pal(i)} and {Notables.Pal(f.Rival)} are quarrelling again.");
                    }
                }
                // Nobody leaves in the middle of a task.
                if(h.mood>=Leaving || Abroad(i) || Array.IndexOf(governor,i)>=0) continue;
                Enroll(i,false);
                h.mood=Content-10;h.away=day+20;
                message=Notables.Pal(i)+" has had enough and rode away.";Tell(message);
            }
        }
        string Grievance(int companion)=>Fellows[companion].Hates switch {
            Act.Raid=>"I did not join you to burn villages.",Act.Flight=>"We ran again. I still hear them laughing.",Act.Hunger=>"The pots have been empty too often.",
            Act.Arrears=>"The pay is late. That is the one thing that should never be late.",Act.Crime=>"We take what is not ours, and I have to write it down.",
            Act.Defeat=>"I am tired of losing.",_=>"Too many graves, and you do not count them."};
        // What anybody in the company has to say about the others, and how to keep them.
        void Opine(int companion,Speech s)
        {
            var h=heroes[companion];
            var f=Fellows[companion];
            if(h.mood<Uneasy+10)
            {
                s.Line=Has(f.Rival) && day%2==0?$"One of us will leave if {Notables.Pal(f.Rival)} stays much longer.":Grievance(companion);
                s.Add("Stay. I will make it up to you.   40 crowns",()=>
                {
                    if(day<h.asked){message="You said that last week. Show me instead.";return;}
                    if(!Pay(40)) return;
                    h.asked=day+10;h.mood=Mathf.Min(100,h.mood+20+craft[0]*2);message="All right. I will stay and see.";
                });
            }
            s.Add("What do you make of the company?",()=>message=Has(f.Friend) && (day+companion)%2==0?$"{Notables.Pal(f.Friend)} is the best of them. I would not say so.":
                Has(f.Rival)?$"I would trust {Notables.Pal(f.Rival)} with the latrines, and check them afterwards.":h.mood>=80?"I have ridden with worse. I have never ridden with better.":"They are learning. So are you.");
            if(h.herald==0 && renown>=HeraldAt) s.Add($"Tell people why I should rule.   {Herald} days",()=>SendHerald(companion));
            s.Add("We part ways here.",()=>
            {
                if(Abroad(companion) || Array.IndexOf(governor,companion)>=0){message="Finish what you gave me to do first.";return;}
                Enroll(companion,false);h.away=0;
                message=companion<4?"Then I am going home. You know where that is.":"Then look for me in the towns, if you change your mind.";
            });
        }

        bool Befriended()
        {
            if(heroes?.Length is not (4 or Friends)) return false;
            if(heroes.Length<Friends)
            {
                int had=heroes.Length;
                Array.Resize(ref heroes,Friends);
                for(int i=had;i<Friends;i++) heroes[i]=Hero.New(i);
            }
            joined&=(1<<Friends)-16;
            if(office?.Length!=4) office=new int[4];
            for(int i=0;i<4;i++) if(office[i]<0 || office[i]>Friends || office[i]>0 && (!Has(office[i]-1) || Array.IndexOf(office,office[i])<i)) office[i]=0;
            foreach(var h in heroes) if(h!=null) h.mood=Mathf.Clamp(h.mood,0,100);
            Honored();
            for(int g=0;g<4;g++)
            {
                var f=formation[g];
                if(f.leader<0 || f.leader>Friends || f.leader>0 && (!Has(f.leader-1) || Array.FindIndex(formation,o=>o.leader==f.leader)<g)) f.leader=0;
                // Before divisions had captains of flesh and blood, only the kind of training was chosen.
                if(f.leader==0 && f.captain!=Officer.None) for(int i=0;i<4 && f.leader==0;i++) if(Has(i) && !Array.Exists(formation,o=>o.leader==i+1)) f.leader=i+1;
                f.captain=f.leader==0?Officer.None:Suits(Fellows[f.leader-1].Style,(Group)(g+1));
            }
            return true;
        }
    }
}
