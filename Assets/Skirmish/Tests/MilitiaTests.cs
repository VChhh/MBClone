using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        static Marches QuietSeason(int day=1)
        {
            var w=new Marches{day=day,quietUntil=999,crowns=5000};
            foreach(var l in w.lords){l.men=0;l.held=99;}
            w.cargo[0]=45;w.bands.Clear();w.travelers.Clear();
            return w;
        }
        [Test]
        public void MilitiaEatDrawNoPayAndReturnOnDayEight()
        {
            var w=QuietSeason();w.fief[0]=false;
            Assert.False(w.MayCall(0));
            w.fief[0]=true;w.Site.prosperity=3;
            Assert.False(w.MayCall(1));
            int pay=w.Wages,size=w.Size,food=w.Rations,loyal=w.loyal[0];
            Assert.Positive(w.Yield(0));
            w.CallMilitia(0);w.CallMilitia(0);
            Assert.AreEqual(9,w.MilitiaCount);Assert.AreEqual(pay,w.Wages);
            Assert.AreEqual(size,w.Size);Assert.Greater(w.Rations,food);
            Assert.Zero(w.Yield(0));Assert.AreEqual(loyal-4,w.loyal[0]);
            for(int i=0;i<7;i++)w.Rest();
            Assert.AreEqual(9,w.MilitiaCount);
            w.Rest();Assert.Zero(w.MilitiaCount);Assert.Positive(w.Yield(0));
            Assert.False(w.MayCall(0));
            w.day=21;Assert.True(w.MayCall(0));
            w.fief[0]=false;w.marshal=true;Assert.True(w.MayCall(0));
            w.here=3;Assert.False(w.MayCall(3));
        }
        [Test]
        public void HarvestAndHeavyLossesCostLoyaltyIncludingOnWithdrawal()
        {
            var w=QuietSeason(29);w.fief[0]=true;
            int loyalty=w.loyal[0];w.CallMilitia(0);
            Assert.AreEqual(loyalty-9,w.loyal[0]);
            var p=new BattlePlan();
            Assert.True(w.Plan(Operation.Patrol,p));
            Assert.AreEqual(5,p.volunteers.Count);
            w.BreakOff(Operation.Patrol,0,0,new Roster(p.friends.foot-1,0),100);
            Assert.Less(w.MilitiaCount,3);Assert.AreEqual(loyalty-17,w.loyal[0]);
        }
        [Test]
        public void MilitiaAlsoJoinWhenSentWithoutTheCaptain()
        {
            var w=QuietSeason();w.fief[0]=true;w.Site.prosperity=3;
            w.CallMilitia(0);w.ambush=45;
            int before=w.MilitiaCount;
            Assert.True(w.Send(Operation.Ambush));
            Assert.Less(w.MilitiaCount,before);
            Assert.AreEqual(21,w.musterAgain[0]);
        }

        [UnityTest]
        public IEnumerator LocalMilitiaRemainRecruitsAndSurviveReload()
        {
            game.ChooseSlot(1);var w=game.World;
            w.begun=true;w.here=3;w.Site.owner=w.side;w.fief[3]=true;w.CallMilitia(3);
            Assert.True(game.SaveWorld());game.ChooseSlot(1);w=game.World;
            Assert.AreEqual(5,w.MilitiaCount);
            game.Depart(Operation.Patrol);
            Assert.AreEqual(5,game.Units.Count(u=>u.Team==Company.Guard && u.Folk==House.Thorn && u.MaxHealth==62 && u.Tier==0));
            yield return null;
        }
        [UnityTest]
        public IEnumerator MilitiaScreens()=>Render(MilitiaPictures,"-companyPreviews");
        IEnumerator MilitiaPictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();game.ChooseSlot(lang+1);
                var w=game.World;w.begun=true;w.fief[0]=true;
                Hud.Chart();Press("Holdings");Press("Militia");
                yield return null;Capture("militia"+lang);
                Press("Call up the militia");Assert.Positive(w.MilitiaCount);
                Press("Militia");yield return null;Capture("service"+lang);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }
    }
}
