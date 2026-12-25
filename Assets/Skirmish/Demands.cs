using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // What a strong company can get from a foreign village without setting fire to it, and spare horses for the road.
    public sealed partial class Marches
    {
        public const int ExactRest=10, HorsePrice=35, HorseSale=20, MostHorses=30;
        // The day until which a village has nothing left to give.
        public int[] squeezed=new int[Sites];

        public bool Exactable=>!afield && Site.type==SiteType.Village && !Ally(Site.owner);
        // Villagers count spears before they answer.
        public bool Cowed=>ReadyCount>=Site.troops*2;
        public int Dues=>Mathf.Min(3+2*Site.prosperity,Mathf.Max(0,Wagons-Load));

        public void Exact(bool men)
        {
            if(Away()) return;
            if(!Exactable){message="Only another house's village can be asked like that.";return;}
            if(foe>=0){message="Deal with the enemy first.";return;}
            if(Burned(here)){message="There is nothing left here.";return;}
            if(day<squeezed[here]){message=$"They gave what they had. Come back on day {squeezed[here]}.";return;}
            if(!Cowed){message=$"{Site.troops} of them stood in the street and waited. You need twice as many soldiers.";return;}
            if(men && Size>=Limit){message=Full;return;}
            if(!men && Dues==0){message="Your wagons are full.";return;}
            int got;
            if(men)
            {
                got=Mathf.Min(2+Site.prosperity/2,Limit-Size);
                Blend(side);troops.foot+=got;Blend(Origin(here));
                morale=Mathf.Max(0,morale-4);
                message=$"{got} young people from {Site.name} march with you. They did not volunteer.   -4 morale";
            }
            else
            {
                got=Dues;cargo[(int)TradeGood.Grain]+=got;
                message=$"{Site.name} loaded {got} sacks of grain on your wagons, and nobody said a word.";
            }
            squeezed[here]=day+ExactRest;
            Favor(here,-12);Regard(Site.owner,-4);Honor(-2);Opinion(Nature.Kind,-2);Feel(Act.Crime,4);
            if(!AtWar(side,Site.owner)) bounty[(int)Site.owner]+=40;
        }

        // Spare horses. Foot soldiers take turns in the saddle.
        public int herd;
        public float Remounted { get { int foot=Size-troops.riders; return foot<=0?0:Mathf.Min(1,herd*2f/foot); } }
        public void BuySpare()
        {
            if(Away()) return;
            if(herd>=MostHorses){message="Nobody could lead more horses than that.";return;}
            if(!Pay(HorsePrice)) return;
            herd++;message=$"A spare horse. The company marches {Remounted*15:0}% faster than on foot.";
        }
        public void SellSpare()
        {
            if(Away()) return;
            if(herd==0){message="You lead no spare horses.";return;}
            herd--;crowns+=HorseSale;message=$"You sold a horse for {HorseSale} crowns.";
        }
        bool Herded()
        {
            herd=Mathf.Clamp(herd,0,MostHorses);
            if(squeezed?.Length!=Sites) squeezed=new int[Sites];
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        void DemandPage()
        {
            var w=World;
            Overlay=true;land=null;
            var r=Page("Demands",Middle,0,0,760,480);
            Button(r,"Back",Top,-291,-49,130,WorldPage);
            Write(r,-48,"DEMANDS",28,Accent);
            void Do(Action act){act();battle.SaveWorld();DemandPage();}
            Write(r,-92,$"{w.Site.name}   /   House {w.Site.owner}   /   {w.Site.troops} defenders   /   {w.ReadyCount} fit soldiers",16,Quiet);
            Wrap(r,-150,w.day<w.squeezed[w.here]?$"They gave what they had. Come back on day {w.squeezed[w.here]}.":w.Cowed?"They have counted your spears. They will not fight over this.":"They will not give anything to so few. You need twice as many soldiers.",19,Cream,640,56);
            bool ready=w.Exactable && w.Cowed && w.day>=w.squeezed[w.here];
            Button(r,$"Food for the company   /   {w.Dues} grain",Top,0,-222,560,()=>Do(()=>w.Exact(false)),ready);
            Button(r,$"Young people for the ranks   /   {2+w.Site.prosperity/2}",Top,0,-284,560,()=>Do(()=>w.Exact(true)),ready);
            Wrap(r,-356,"Nobody gets hurt and nothing burns. The village and its house will remember it, and it costs a little honor.",15,Quiet,640,44);
            Report(r,-430);
        }
    }
}
