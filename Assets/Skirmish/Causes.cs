using System;
using UnityEngine;

namespace Briarwatch
{
    // Three people who should be ruling a house, or say so. A famous captain can take up one of their causes.
    public sealed partial class Marches
    {
        public const int ClaimBase=270, CauseAt=60, ExileFrom=15;
        public static readonly (string name,string title,string plea,string road)[] Claimants={
            ("Aldith","Claims the chair of House Tide","My aunt took the chair while the flood was still in the hall. I was nine. I have the seal, and nobody to press it for me.",
                "The ferrymen still salute me. They think I do not notice."),
            ("Rurik","Claims the saddle of House Thorn","They say I fell from the saddle. I was pushed. I would like to ride back in and ask who did it.",
                "My father counted horses before he counted people. I mean to do it the other way round."),
            ("Serane","Claims the lamp of House Ash","The lamp passes to the eldest. My brother was quicker with the key, and quicker with the story.",
                "When this is done I will light it myself. You may hold the ladder.")
        };
        // The house whose claimant rides with the player, plus one, and those who have won, one bit each.
        public int cause, crowned, throne;
        bool wavering;
        public bool Claims(House h)=>cause>0 && (int)h==cause-1;
        // Exiles live in another house's capital and move on when it falls.
        int Exile(int h)=>capitals[(h+1+(day/40+fate)%2)%3];
        bool Waiting(int h)=>day>=ExileFrom && cause!=h+1 && (crowned>>h&1)==0;

        // What still stands between the claimant and the chair.
        public int Stronghold(int h)=>h*3+2;
        public (int ours,int theirs) Realm(int h)
        {
            int ours=0,theirs=0;
            for(int i=0;i<Sites;i++) if((int)Origin(i)==h){if(places[i].owner==side) ours++; else if((int)places[i].owner==h) theirs++;}
            return (ours,theirs);
        }
        public string CauseGoal
        {
            get
            {
                int h=cause-1;
                var (ours,theirs)=Realm(h);
                return places[Stronghold(h)].owner!=side?$"Take {places[Stronghold(h)].name} for {Claimants[h].name}.":
                    $"Win more of the land of House {(House)h} than its ruler holds.   {ours} against {theirs}";
            }
        }

        Speech Plead(int h)
        {
            var s=new Speech();
            var c=Claimants[h];
            if(Claims((House)h))
            {
                s.Line=c.road;
                s.Add("What do we need?",()=>message=CauseGoal);
                s.Add(wavering?"Yes. It is over.":"I cannot do this any longer.",()=>
                {
                    if(!wavering){wavering=true;message="Say that again, and look at me this time.";return;}
                    Forsake();
                    message=c.name+" left without a word.   -10 renown";
                });
                return s;
            }
            s.Line=c.plea;
            s.Add(wavering?"Yes. I will put you there.":"I will help you take it back.",()=>
            {
                if(renown<CauseAt){message=$"You mean well. I need a captain whose name opens doors.   Needs {CauseAt} renown";return;}
                if(cause>0){message="You already carry somebody else's banner.";return;}
                if(Hired){message="You ride for pay now. Come back when you are free.";return;}
                if(!wavering){wavering=true;message=$"House {(House)h} will hunt us both, and you will leave whatever you serve now. Are you sure?";return;}
                wavering=false;Rebel(h);
            });
            s.Add("What would I get?",()=>message="A marshal's staff, and the land you take. I will not promise more. The last one who did is sitting in my chair.");
            return s;
        }

        public string Claimant=>cause>0?Claimants[cause-1].name:"";
        // Leaving a claimant costs a good name, however it happens.
        void Forsake()
        {
            if(cause==0) return;
            Tell("You gave up the cause of "+Claimant+".");
            wavering=false;cause=0;renown=Mathf.Max(0,renown-10);
        }

        void Rebel(int h)
        {
            var old=side;
            bool rover=unsworn;
            if(old!=House.Free || rover)
            {
                unsworn=false;employer=0;hirePay=0;
                for(int i=0;i<Sites;i++) if(fief[i]) places[i].owner=House.Free; else if(places[i].owner==old && old!=House.Free) Release(i);
                Turn(old,House.Free,rover);
            }
            cause=h+1;
            for(int o=0;o<3;o++) if(o==h){peaceUntil[o]=0;tradeUntil[o]=0;alliedUntil[o]=0;} else peaceUntil[o]=Mathf.Max(peaceUntil[o],day+15);
            // The two who like the player best were only waiting for somebody to go first.
            int came=0;
            for(int k=0;k<2;k++)
            {
                int best=-1;
                for(int i=0;i<lords.Length;i++)
                    if((int)lords[i].house==h && lords[i].held==0 && lords[i].men>0 && FightOf(i)==null && (best<0 || lords[i].favor>lords[best].favor)) best=i;
                if(best<0) break;
                lords[best].house=House.Free;lords[best].under=0;lords[best].favor=Mathf.Max(lords[best].favor,10);came++;
                Tell(lords[best].name+" declared for "+Claimants[h].name+".");
            }
            Tell("You took up the cause of "+Claimants[h].name+".");
            message=$"{Claimants[h].name} rides with you. {came} lords have declared for you.";
        }

        // Every day: whoever holds the great keep and most of the land has won.
        void Succession()
        {
            wavering=false;
            if(cause==0) return;
            if(side!=House.Free || unsworn){Forsake();return;}
            int h=cause-1;
            var (ours,theirs)=Realm(h);
            if(places[Stronghold(h)].owner!=side || ours<=theirs) return;
            var house=(House)h;
            for(int i=0;i<Sites;i++) if(places[i].owner==House.Free) places[i].owner=house;
            foreach(var l in lords)
            {
                if(l.house==House.Free) l.house=house;
                else if(l.house==house)
                {
                    // Those who fought for the old ruler to the end are not forgiven, and do not ask.
                    if(l.favor<=-15 && l!=(spouse>=0?lords[spouse]:null)) l.house=(House)((h+1+Array.IndexOf(lords,l)%2)%3);
                    else l.favor+=8;
                }
                l.follow=l.called=l.under=0;
            }
            Turn(House.Free,house,true);
            strifes.RemoveAll(s=>s.attacker==house && places[s.site].owner==house);
            for(int i=0;i<Sites;i++) if(places[i].owner==house){loyal[i]=Mathf.Min(100,loyal[i]+15);Favor(i,10);}
            crowned|=1<<h;throne=h;cause=0;marshal=true;renown+=20;
            ending=10;finale=true;told|=1<<h;
            message=Claimants[h].name+" rules House "+house+". You are marshal.   +20 renown";
            Tell(message);
        }
        string[] ClaimEnd()=>throne switch {
            0=>new[]{"THE SEAL","Aldith sat down in the chair and found it too high. She had the legs cut that same evening. Ilyse kept the accounts, as before, and was seen to smile twice. The ferrymen no longer salute. They wave."},
            1=>new[]{"BACK IN THE SADDLE","Rurik rode into Ochre Bay and asked his question in the square. Nobody answered, and somebody left by the north gate before noon. The people were counted that autumn, and then the horses, and there were more of both than anyone had said."},
            _=>new[]{"THE ELDEST","Serane climbed the ladder herself. You held it. From the top she could see every road that had led there, and she said that it looked shorter from above. Her brother keeps the key now. She asked him to."}
        };
        bool Rightful()
        {
            if(cause<0 || cause>3 || side!=House.Free || unsworn) cause=0;
            crowned&=7;throne=Mathf.Clamp(throne,0,2);
            return true;
        }
    }
}
