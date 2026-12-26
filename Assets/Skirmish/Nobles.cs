using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public enum Nature { Kind, Bold, Proud, Greedy }

    // What lords are like, what becomes of the captured ones, and houses that have had enough of a war.
    public sealed partial class Marches
    {
        static readonly Nature[] natures={Nature.Proud,Nature.Bold,Nature.Kind,Nature.Greedy,Nature.Proud,Nature.Bold,Nature.Kind,Nature.Greedy,Nature.Bold};
        public static Nature NatureOf(int lord)=>natures[lord%natures.Length];
        // How the lords of one nature take something the player did.
        void Opinion(Nature n,int favor)
        {
            for(int i=0;i<lords.Length;i++) if(NatureOf(i)==n) lords[i].favor+=favor;
        }
        public int GiftWorth(int lord)=>NatureOf(lord) switch {Nature.Greedy=>12,Nature.Proud=>4,_=>8};
        public int FriendAt(int lord)=>NatureOf(lord) switch {Nature.Kind=>6,Nature.Proud=>16,_=>10};
        // Lords change sides more easily for somebody with a claim to their own house.
        public int JoinPrice(int lord)=>(NatureOf(lord) switch {Nature.Greedy=>260,Nature.Proud=>200,_=>150})/(Claims(lords[lord].house)?2:1);
        public int JoinFavor(int lord)=>(NatureOf(lord) switch {Nature.Greedy=>18,Nature.Proud=>40,_=>30})-(Claims(lords[lord].house)?16:0)-Esteem(lord)-Kinship(lord)+(Crowned?Mathf.Clamp((50-right)/5,-8,8):0);
        // A bold lord attacks at odds that others would wait out.
        bool Dares(int lord,int men)=>lords[lord].Rivalry?3*men>Size:NatureOf(lord)==Nature.Bold?men*2>Size:men*3>Size*2;
        static string Greeting(int lord,bool ally)=>NatureOf(lord) switch {
            Nature.Kind=>ally?"You look tired. Sit down before you tell me the news.":"We are not enemies today. I would like it to stay that way.",
            Nature.Bold=>ally?"Tell me you have found us a fight.":"Pity about the truce. I would have liked to see you ride.",
            Nature.Proud=>ally?"You may speak. Briefly, and standing.":"I know who I am. Who are you?",
            _=>ally?"Friendship is a fine thing. What does yours pay?":"No quarrel between us, and no charge for saying so. Not yet."};

        // 0: free, or somebody else's prisoner. 1: rides in chains with the company. Otherwise a cell in settlement cell-2.
        public int KeptValue(int lord)=>120+Mathf.Min(120,lords[lord].kept*6);
        public IEnumerable<int> Kept()
        {
            for(int i=0;i<lords.Length;i++) if(lords[i].cell>0) yield return i;
        }
        // Keeping a lord is worth more each day, weakens the house and offends the kind.
        public void Keep()
        {
            if(prisoner<0) return;
            var l=lords[prisoner];
            l.humiliated++;l.Grudge(3);
            l.cell=1;l.kept=0;l.held=9;l.favor-=10;Regard(l.house,-4);Echo(prisoner,-8);
            Opinion(Nature.Kind,-3);
            message=l.name+" rides with you in chains.   -10 favor, and kind lords think less of you";
            prisoner=-1;
        }
        public bool Dungeon(int site)=>Rules(site) && places[site].type!=SiteType.Village;
        public void Jail(int lord)
        {
            var l=lords[lord];
            if(l.cell<=0 || Away()) return;
            if(l.cell==1)
            {
                if(!Dungeon(here)){message="You need a town or keep of your own with a cell.";return;}
                l.cell=here+2;message=l.name+" was locked up in "+Site.name+".";
                return;
            }
            if(l.cell-2!=here){message=l.name+" sits in "+places[l.cell-2].name+". Go there first.";return;}
            l.cell=1;message=l.name+" rides with you in chains.";
        }
        public void SellLord(int lord)
        {
            var l=lords[lord];
            if(l.cell<=0) return;
            int paid=KeptValue(lord);
            crowns+=paid;l.Grudge(1);l.favor-=5;Unchain(l,5);message=$"{l.name}'s family paid {paid} crowns.";
        }
        public void FreeLord(int lord)
        {
            var l=lords[lord];
            if(l.cell<=0) return;
            l.Freed();l.favor+=12;renown+=2;Opinion(Nature.Kind,2);Feel(Act.Mercy,6);Regard(l.house,3);Honor(2);Echo(lord,8);
            Unchain(l,2);message=l.name+" is free to go.   +12 favor, +2 renown";
        }
        static void Unchain(Lord l,int rest){l.cell=0;l.kept=0;l.held=Mathf.Max(1,rest);}

        void Guards()
        {
            foreach(int i in new List<int>(Kept()))
            {
                var l=lords[i];
                l.kept++;l.held=9;l.at=l.cell>1?l.cell-2:here;
                // A cell is lost with the walls around it.
                if(l.cell>1 && !Dungeon(l.cell-2) || l.house==side){Unchain(l,1);Tell(l.name+" is free again.");continue;}
                if(Fortune(700+i,100)<(l.cell==1?4:1)){Unchain(l,2);Tell(l.name+" escaped in the night.");}
            }
        }

        // Peace offers. Weak houses pay for quiet, and strong ones ask to be paid.
        public int offer=-1, offerCrowns, offerEnds;
        public const int Peace=20;
        int Arms(House h)
        {
            int n=0;
            foreach(var l in lords) if(l.house==h && l.held==0) n+=l.men;
            foreach(var p in places) if(p.owner==h) n+=p.troops/2;
            return h==side?n+Size:n;
        }
        void Sue()
        {
            if(offer>=0 && (day>offerEnds || unsworn || !AtWar(side,(House)offer))) offer=-1;
            if(offer>=0 || unsworn || day<12 || day%4!=2) return;
            int start=day/4%3;
            for(int k=0;k<3;k++)
            {
                var h=(House)((start+k)%3);
                if(h==side || !AtWar(side,h)) continue;
                int theirs=Arms(h),ours=Arms(side),held=0;
                foreach(int i in Kept()) if(lords[i].house==h) held++;
                int luck=Fortune(800+(int)h,100)-held*15;
                if(theirs*10<ours*9 && luck<45) Shape(h,Mathf.Clamp((ours-theirs)*3,40,400));
                else if(theirs*10>ours*16 && luck<30) Shape(h,-Mathf.Clamp((theirs-ours)*3,60,400));
                else if(luck<12) Shape(h,0);
                else continue;
                offer=(int)h;offerEnds=day+5;
                message=Terms;Tell(message);
                return;
            }
        }
        public string Terms=>offer<0?null:$"House {(House)offer} offers peace   /   {OfferTitle}";
        public void Accept()
        {
            if(offer<0) return;
            var h=(House)offer;
            if(crowns<-offerCrowns){message="You need "+-offerCrowns+" crowns.";return;}
            Opinion(Nature.Kind,3);Opinion(Nature.Bold,-2);
            Sign(h,offerCrowns,offerDaily,offerSite,true);
            offer=-1;
        }
        public void Refuse()
        {
            if(offer<0) return;
            Opinion(Nature.Bold,1);
            message="You sent the envoy of House "+(House)offer+" home.";offer=-1;
        }

        bool Courtly()
        {
            foreach(var l in lords)
            {
                if(l.cell<0 || l.cell>Sites+1) l.cell=0;
                if(l.cell>0) l.held=Mathf.Max(1,l.held);
            }
            if(offer>2 || offer==(int)side) offer=-1;
            return true;
        }
    }
}
