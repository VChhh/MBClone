using System.Linq;
using NUnit.Framework;

namespace Briarwatch.Tests
{
    // Signed agreements, the council and the walls a siege camp wears down.
    public class EnvoyTests
    {
        static Marches Sworn(House side=House.Tide)
        {
            var w=new Marches{begun=true,side=side,crowns=2000,renown=50,quietUntil=999,day=20};
            w.troops=new Roster(20,6);
            foreach(var l in w.lords) l.men=20;
            w.regard=new[]{40,40,40};
            return w;
        }
        static void Pass(Marches w,Motion m,int on,int to=-1)
        {
            foreach(int i in w.Seats()) w.lords[i].favor=60;
            w.councilDay=0;
            w.Propose(m,on,to);
            Assert.AreEqual(m,w.motion,w.message);
            foreach(int i in w.Seats()) w.Sway(i);
            w.Vote();
            Assert.AreEqual(Motion.None,w.motion,w.message);
        }

        [Test]
        public void PactsNeedPeaceAndTrustAndPayTolls()
        {
            var w=Sworn();
            w.Propose(Motion.Trade,1);
            Assert.AreEqual(Motion.None,w.motion);StringAssert.Contains("Make peace",w.message);
            Pass(w,Motion.Peace,1);
            Assert.IsFalse(w.AtWar(House.Tide,House.Thorn));
            Assert.AreEqual(w.day+Marches.Peace,w.peaceUntil[1]);
            w.regard[1]=-5;
            Assert.IsNotNull(w.Obstacle(Motion.Trade,1));
            w.regard[1]=10;
            int income=w.Income,crowns=w.crowns;
            Pass(w,Motion.Trade,1);
            Assert.IsTrue(w.Trading(House.Thorn));
            Assert.Less(w.crowns,crowns-59);
            Assert.AreEqual(income+2+w.LandsOf(House.Thorn),w.Income);
            Assert.IsFalse(w.AtWar(House.Tide,House.Thorn));
            Assert.IsNotNull(w.Obstacle(Motion.Alliance,1),"An alliance takes more trust than trade");
            // Breaking a pact costs a name.
            int renown=w.renown,ash=w.regard[2];
            w.Diplomacy(House.Thorn);
            Assert.IsTrue(w.AtWar(House.Tide,House.Thorn));
            Assert.IsFalse(w.Trading(House.Thorn));
            Assert.AreEqual(renown-5,w.renown);
            Assert.Less(w.regard[1],0);Assert.Less(w.regard[2],ash);
        }

        [Test]
        public void AlliesShareWarsAndRideAlong()
        {
            var w=Sworn();
            w.peaceUntil=new[]{0,0,w.day+9};w.pacts=new[]{0,0,w.day+50};
            Assert.IsFalse(w.AtWar(House.Thorn,House.Ash));
            Pass(w,Motion.Alliance,(int)House.Ash);
            Assert.IsTrue(w.Allied(House.Ash) && w.Ally(House.Ash));
            Assert.IsTrue(w.AtWar(House.Thorn,House.Ash),"Your enemy is theirs");
            Assert.IsNotNull(w.Obstacle(Motion.Alliance,1));
            int ash=System.Array.FindIndex(w.lords,l=>l.house==House.Ash);
            foreach(var l in w.lords) l.at=9;
            w.here=0;w.lords[ash].at=0;
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Guard,plan),w.message);
            Assert.IsTrue(plan.lords.Any(l=>l.id==ash && !l.foe),"An allied lord helps");
            // Defending an ally's land is allowed, against somebody else.
            w.here=System.Array.FindIndex(w.places,p=>p.owner==House.Ash);
            Assert.IsTrue(w.Plan(Operation.Guard,plan),w.message);
            Assert.AreNotEqual(House.Ash,plan.opposing);
            Assert.IsFalse(w.Plan(Operation.Claim,plan));
        }

        [Test]
        public void AlliesCallForHelpAndRememberTheAnswer()
        {
            for(int join=0;join<2;join++)
            {
                var w=Sworn();
                w.alliedUntil[2]=w.day+40;w.peaceUntil=new[]{0,w.day+40,w.day+40};
                w.call=2;w.callOn=1;w.callEnds=w.day+4;
                StringAssert.Contains("House Ash calls you to war against House Thorn",w.Call);
                int before=w.regard[2];
                w.Answer(join==1);
                Assert.AreEqual(-1,w.call);
                Assert.AreEqual(join==1,w.AtWar(House.Tide,House.Thorn));
                Assert.AreEqual(join==1,w.Allied(House.Ash));
                if(join==1) Assert.Greater(w.regard[2],before); else Assert.Less(w.regard[2],before);
            }
        }

        [Test]
        public void LordsVoteByNatureAndCanBePersuaded()
        {
            var w=Sworn();
            w.peaceUntil=new[]{0,w.day+9,w.day+9};
            w.renown=0;
            foreach(var l in w.lords) l.favor=0;
            w.Propose(Motion.War,1);
            Assert.AreEqual(Motion.War,w.motion,w.message);
            var seats=w.Seats();
            Assert.AreEqual(6,seats.Count);
            int bold=seats.First(i=>Marches.NatureOf(i)==Nature.Bold),kind=seats.First(i=>Marches.NatureOf(i)==Nature.Kind);
            Assert.IsTrue(w.Favors(bold));Assert.IsFalse(w.Favors(kind));
            var (yes,no)=w.Tally();
            Assert.AreEqual(w.MyVotes+seats.Sum(i=>w.Votes(i)),yes+no);
            int crowns=w.crowns;
            w.Sway(kind);
            Assert.AreEqual(crowns-w.SwayPrice(kind),w.crowns);
            Assert.IsTrue(w.Favors(kind));
            w.Sway(kind);
            Assert.AreEqual(crowns-w.SwayPrice(kind),w.crowns,"Nobody is paid twice");
            w.Vote();
            Assert.IsTrue(w.AtWar(House.Tide,House.Thorn),w.message);
            w.Propose(Motion.Peace,1);
            Assert.AreEqual(Motion.None,w.motion,"The council needs a rest");
        }

        [Test]
        public void ARulerMayOverruleTheCouncil()
        {
            var w=Sworn();
            w.marshal=true;w.renown=60;
            foreach(var l in w.lords) l.favor=-30;
            foreach(int i in w.Seats()) w.grant[System.Array.FindIndex(w.places,p=>p.owner==House.Tide && !Marches.Capital(System.Array.IndexOf(w.places,p)) && w.grant[System.Array.IndexOf(w.places,p)]<0)]=i;
            w.Propose(Motion.Law,(int)Law.Levy);
            Assert.AreEqual(Motion.Law,w.motion,w.message);
            var angry=w.Seats().Where(i=>!w.Favors(i)).ToArray();
            Assert.IsNotEmpty(angry);
            if(w.Tally().yes<=w.Tally().no)
            {
                int favor=w.lords[angry[0]].favor;
                w.Vote(true);
                Assert.IsTrue(w.Stands(Law.Levy),w.message);
                Assert.AreEqual(favor-6,w.lords[angry[0]].favor);
                Assert.AreEqual(57,w.renown);
            }
            else Assert.Fail("The lords should win this vote: "+w.Tally());
        }

        [Test]
        public void AVassalCanAskForLandAndARulerGrantsIt()
        {
            var w=Sworn();
            w.renown=160;
            int site=w.Vacant(1);
            Assert.GreaterOrEqual(site,0);
            Pass(w,Motion.Land,site);
            Assert.IsTrue(w.fief[site],w.message);
            w.marshal=true;
            int next=w.Vacant(1),lord=w.Seats()[0];
            Assert.AreNotEqual(site,next);
            Pass(w,Motion.Land,next,lord);
            Assert.AreEqual(lord,w.grant[next]);
        }

        [Test]
        public void LordsAskQuestionsAndDecideWithoutYou()
        {
            int asked=0,decided=0;
            for(int f=0;f<12;f++)
            {
                var w=Sworn();
                w.fate=f;w.peaceUntil=new[]{0,60,60};
                for(int d=0;d<30;d++)
                {
                    var before=w.motion;
                    w.crowns=2000;w.foe=-1;w.sortie=false;w.ambush=0;
                    w.Rest();
                    if(before==Motion.None && w.motion!=Motion.None) asked++;
                    if(before!=Motion.None && w.motion==Motion.None) decided++;
                }
            }
            Assert.Greater(asked,3);Assert.Greater(decided,3);
        }

        [Test]
        public void AMangonelWearsTheWallDown()
        {
            var w=Sworn();
            w.here=System.Array.FindIndex(w.places,p=>p.owner!=House.Tide && p.type==SiteType.Keep);
            w.peaceUntil=new[]{0,0,0};
            w.Site.troops=22;
            foreach(var l in w.lords) l.at=0;
            w.Encamp();
            Assert.IsTrue(w.Besieging,w.message);
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Claim,plan),w.message);
            Assert.AreEqual(1,plan.wall);Assert.IsTrue(plan.hall);
            w.engines|=Engines.Mangonel;
            w.Rest();
            Assert.AreEqual(28,w.WallWear);
            w.sortie=false;w.foe=-1;
            Assert.IsTrue(w.Plan(Operation.Claim,plan),w.message);
            Assert.AreEqual(.72f,plan.wall,.001f);
            w.battered=100;w.campDays=3;w.Site.troops=7;
            Assert.IsTrue(w.WouldYield,"A breach breaks their nerve");
            w.battered=0;
            Assert.IsFalse(w.WouldYield);
            w.Decamp();Assert.AreEqual(0,w.WallWear);
        }

        [Test]
        public void OldSavesAndNewOathsStartClean()
        {
            var w=UnityEngine.JsonUtility.FromJson<Marches>("{\"day\":9}");
            Assert.AreEqual(3,w.regard.Length);Assert.AreEqual(-1,w.asker);Assert.AreEqual(-1,w.call);
            w=Sworn();
            w.alliedUntil[2]=w.day+40;w.tradeUntil[1]=w.day+20;w.renown=140;
            w.Renounce();
            Assert.AreEqual(House.Free,w.side,w.message);
            Assert.IsFalse(w.Allied(House.Ash) || w.Trading(House.Thorn));
            Assert.Less(w.regard[(int)House.Tide],20);
            // A ruler without lords decides alone.
            w.councilDay=0;
            Assert.IsEmpty(w.Seats());
            w.Propose(Motion.Law,(int)Law.Markets);
            Assert.IsTrue(w.Stands(Law.Markets),w.message);
        }
    }
}
