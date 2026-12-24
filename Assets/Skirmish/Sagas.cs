using System;
using UnityEngine;

namespace Briarwatch
{
    public enum Deed { Talk, Win, Goods, Take, Search, Lords, Land }

    // One step of a house's story: something to do, then somebody to tell.
    public sealed class Beat
    {
        public int Who, Target, Amount;
        public Deed Deed;
        public string Goal, Line, Reply, After;
    }

    // The stories of House Thorn, House Ash and the player's own banner. House Tide's is in Tales.cs.
    public sealed partial class Marches
    {
        public int saga, sagaMark;
        // Houses whose story has been finished, one bit each.
        public int told;
        bool Told(House h)=>(told>>(int)h&1)!=0;
        const int Casimir=5, Quill=4, Nell=3, Ysolde=8, Rowena=6, Adeo=7, Tam=1;

        static readonly Beat[] thorn={
            new(){Who=Casimir,Line="You left your old colors at my gate. Good. House Thorn does not pay for speeches. We count horses.",Reply="What do you need?",After="Two victories under our colors. Then I will believe the rest."},
            new(){Who=Casimir,Deed=Deed.Win,Amount=2,Goal="Win two battles for House Thorn.",Line="Two fields, two flags. Now the thing that keeps me awake. Sixty years ago the Tide took three hundred of our horses and called it a river toll. Nobody can prove it.",Reply="Who could?",After="Nell at Reed Ford. Her family kept the ferry, and the ferry kept a ledger."},
            new(){Who=Nell,Deed=Deed.Goods,Target=(int)TradeGood.Timber,Amount=3,Goal="Bring three loads of timber to Nell in Reed Ford.",Line="The ledger is in the old ferry, and the old ferry is under the river. Timber first, history second.",Reply="Here is your timber.",After="Page forty. Three hundred horses, stabled at Northwatch, and somebody signed for them. Take the keep and look at the doors."},
            new(){Who=Quill,Deed=Deed.Take,Target=2,Goal="Take the keep at Northwatch.",Line="So the brands are still on the stable doors, and the ledger is true. I am only a harbourmaster, but I know what a cargo like that is worth.",Reply="What is it worth?",After="A house that owes you is worth more than one that fears you. Ash will ask what you want for it. Ask them at Starfall, with an army."},
            new(){Who=Casimir,Deed=Deed.Take,Target=8,Goal="Take the keep at Starfall.",Line="Three keeps and a ledger. Tonight the valley will believe whatever we tell it. So, captain, what do we tell it?"}
        };
        static readonly Beat[] ash={
            new(){Who=Ysolde,Line="The star over this keep was a lamp once. The builders used it to call the valley together. Then somebody put it out.",Reply="You want to light it again.",After="I want to know who was afraid of it. Rowena in Pinecroft was a child that year. Ask her what she saw."},
            new(){Who=Rowena,Line="The night the lamp died, three riders left Starfall with something under their cloaks. One went to Red Arch, one into the southern marsh, and one got no farther than Brasswell.",Reply="What were they carrying?",After="Glass, child. Three pieces of it. Start with the guild in Brasswell. They have never thrown anything away."},
            new(){Who=Adeo,Deed=Deed.Goods,Target=(int)TradeGood.Silk,Amount=3,Goal="Bring three loads of silk to Adeo in Brasswell.",Line="The glass? It has been collateral for sixty years, and the interest is remarkable. Three loads of silk, since we are friends.",Reply="Here is your silk.",After="And here is your glass. The second piece hangs in the bell tower at Red Arch. They will not sell."},
            new(){Who=Ysolde,Deed=Deed.Take,Target=5,Goal="Take the keep at Red Arch.",Line="Two pieces. I can see the star through them, very faintly, as if it were embarrassed.",Reply="The third is in the marsh.",After="There is a chapel there that drowned, west of Reed Ford. Go when the water is low, and do not pray too loudly."},
            new(){Who=Ysolde,Deed=Deed.Search,Target=5,Goal="Search the Drowned Chapel, in the marsh west of Reed Ford.",Line="All three. One keep more, and the light would reach every door in the valley.",Reply="Then I will take Northwatch.",After="The Tide will call it conquest, and they may be right. Go."},
            new(){Who=Ysolde,Deed=Deed.Take,Target=2,Goal="Take the keep at Northwatch.",Line="The lamp is ready. Once it burns, every house will see every other. Some of them will never thank us. Say the word."}
        };
        static readonly Beat[] own={
            new(){Who=Rowena,Deed=Deed.Win,Amount=2,Goal="Win two battles under your own banner.",Line="A banner with no house behind it. The last people to carry one of those were the ones who built the keeps.",Reply="What happened to them?",After="They ruled well and alone, and when they died nobody knew how to go on. Find people before you find walls."},
            new(){Who=Rowena,Deed=Deed.Lords,Amount=2,Goal="Persuade two lords to join your banner.",Line="Two lords who could have stayed comfortable. What did you promise them?",Reply="A seat at a table.",After="Then build the table. Tam in Clover knows what people want from a roof."},
            new(){Who=Tam,Deed=Deed.Land,Amount=5,Goal="Hold five settlements under your own banner.",Line="My cousin says your tax collector said thank you. Nobody has said thank you in this valley since the flood.",Reply="Will Clover stand with me?",After="Clover will stand near you. Take the three keeps, and we will come closer."}
        };
        Beat[] Beats=>side switch {House.Thorn=>thorn,House.Ash=>ash,House.Free=>unsworn?Array.Empty<Beat>():own,_=>Array.Empty<Beat>()};
        Beat Now=>saga<Beats.Length && !Told(side)?Beats[saga]:null;

        int Sworn { get { int n=0; foreach(var l in lords) if(l.house==side) n++; return n; } }
        int Lands { get { int n=0; foreach(var p in places) if(p.owner==side) n++; return n; } }
        bool Met(Beat b)=>b.Deed switch {
            Deed.Win=>wins-sagaMark>=b.Amount,Deed.Goods=>cargo[b.Target]>=b.Amount,Deed.Take=>places[b.Target].owner==side,
            Deed.Search=>explored[b.Target]==2,Deed.Lords=>Sworn>=b.Amount,Deed.Land=>Lands>=b.Amount,_=>true};

        string SagaGoal { get {
            var b=Now;
            if(unsworn) return Hired?$"Ride for House {Employer} until day {hiredUntil}. Hunt its enemies.":renown<EnlistAt?$"Make a name for yourself. With {EnlistAt} renown a house will take your oath.":"Swear to a house, sell your sword to one, or save your name for a banner of your own.";
            if(b==null) return Told(side)?side==House.Free?"Your banner flies over three keeps. Roam as you please.":"The story is told. The marches are still yours to roam.":null;
            if(Met(b)) return $"Speak with {Notables.Name(b.Who)} in {places[b.Who].name}.";
            return b.Goal+(b.Deed switch {
                Deed.Win=>$"  {wins-sagaMark} so far.",Deed.Goods=>$"  You hold {cargo[b.Target]}.",Deed.Lords=>$"  {Sworn} so far.",Deed.Land=>$"  {Lands} so far.",_=>""});
        } }
        int SagaSite { get { var b=Now; return b==null?-1:Met(b) || b.Deed==Deed.Goods?b.Who:b.Deed==Deed.Take?b.Target:-1; } }
        // The place on the open map that a story or a companion is waiting for.
        public bool Calls(int mark)=>mark<4 && bond[mark]==1 && Has(mark) || Now is {Deed:Deed.Search} b && b.Target==mark && explored[mark]!=2;

        // Whether this person has something to say about the story now.
        bool Saga(int who,Speech s)
        {
            var b=Now;
            if(b==null || b.Who!=who) return false;
            if(b.Deed==Deed.Search && explored[b.Target]==0) explored[b.Target]=1;
            if(!Met(b))
            {
                if(b.Deed==Deed.Goods) s.Line=b.Line;
                return b.Deed==Deed.Goods;
            }
            s.Line=b.Line;
            if(b.Reply==null){Verdict(s);return true;}
            s.Add(b.Reply,()=>
            {
                if(b.Deed==Deed.Goods) cargo[b.Target]-=b.Amount;
                saga++;sagaMark=wins;
                int paid=60+40*saga;
                crowns+=paid;renown+=4;Gain(60);
                if(Now is {Deed:Deed.Search} next) Reveal(next.Target);
                message=b.After+$"  (+{paid} crowns, +4 renown)";
            });
            return true;
        }

        void Verdict(Speech s)
        {
            void Close(int choice)
            {
                ending=choice;told|=1<<(int)side;finale=true;marshal=true;renown+=20;
                if(choice==6){peaceUntil[(int)House.Tide]=day+60;for(int i=0;i<3;i++) Favor(i,20);}
                if(choice==7) crowns+=600;
                if(choice==8){for(int h=0;h<3;h++) if((House)h!=side) peaceUntil[h]=day+40;for(int i=0;i<Sites;i++) Favor(i,10);}
                if(choice==9) gear.focus+=3;
                message=Epilogue[0];
            }
            if(side==House.Thorn)
            {
                s.Add("The truth. And then we forgive the debt.",()=>Close(6));
                s.Add("The truth. And then we collect the debt.",()=>Close(7));
                return;
            }
            s.Add("Light it.",()=>Close(8));
            s.Add("Leave it dark. We have the glass, and that is enough.",()=>Close(9));
        }
        static string[] SagaEnd(int ending)=>ending switch {
            6=>new[]{"THREE HUNDRED HORSES","Casimir read the ledger aloud in Saltmere market, all of it, and then he tore out page forty and gave it to Ilyse. She kept it. The first foal of that spring was sent up the river with a ribbon on it, and nobody called it a toll."},
            7=>new[]{"PAID IN FULL","The Tide paid, in horses and silver and a very long silence. Red Arch had the finest stables in the valley that winter. Nell closed the ledger, thought about it, and started a new one."},
            8=>new[]{"THE LAMP OVER STARFALL","It burned for three nights before anybody slept. From Clover you could see who was awake in Ochre Bay. There were quarrels, and two weddings, and in the autumn all three houses mended the same road without being asked."},
            _=>new[]{"THE DARK GLASS","Ysolde wrapped the three pieces in silk and locked them away. The valley never learned how close it had come to being seen. On clear nights she still goes up to the tower, and she does not look at the star."}
        };
    }
}
