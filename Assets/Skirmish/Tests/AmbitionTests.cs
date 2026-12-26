using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        [Test]
        public void AmbitionsOfferThreeAndOnlyCountNewPromotions()
        {
            var w=QuietSeason();w.drill=30;w.tally.trained=19;
            w.troops=new Roster(11,0);w.troops.veterans[0]=11;
            var options=w.Offers();
            Assert.AreEqual(3,options.Distinct().Count());
            Assert.Contains(Ambition.Elites,options);
            w.Pursue(Ambition.Elites);
            int fame=w.renown,spirit=w.morale;
            for(int i=0;i<10;i++)
            {
                Assert.AreEqual(i,w.GoalProgress);
                Assert.True(w.AdvanceRank(0,1,i%2==0?0:2));
            }
            Assert.True(w.Achieved(Ambition.Elites));
            Assert.AreEqual(fame+8,w.renown);
            Assert.AreEqual(Mathf.Min(100,spirit+10),w.morale);
            Assert.True(w.AdvanceRank(0,1,0));Assert.AreEqual(fame+8,w.renown);
            w.Pursue(Ambition.Elites);Assert.AreEqual(Ambition.None,w.ambition);
            Assert.False(w.Offers().Contains(Ambition.Elites));
        }

        [Test]
        public void ACompanyCanWinOutnumberedButCannotCountAWithdrawal()
        {
            var w=QuietSeason();
            w.Pursue(Ambition.Outnumbered);
            Assert.AreEqual(Ambition.Outnumbered,w.ambition);
            w.ambush=28;
            Assert.True(w.Plan(Operation.Ambush,new BattlePlan()));
            w.BreakOff(Operation.Ambush,1,1,new Roster(0,0),100);
            Assert.Zero(w.GoalProgress);Assert.False(w.Achieved(Ambition.Outnumbered));
            Assert.True(w.Plan(Operation.Ambush,new BattlePlan()));
            w.Finish(Operation.Ambush,true,2,0,new Roster(0,0));
            Assert.True(w.Achieved(Ambition.Outnumbered));
        }

        [Test]
        public void HoldingLandRequiresAFullWeekSinceChoosing()
        {
            var w=QuietSeason();w.fief[0]=true;w.tally.tenure=25;
            w.Pursue(Ambition.Estate);
            w.Rest();Assert.AreEqual(1,w.GoalProgress);
            w.fief[0]=false;w.Rest();Assert.Zero(w.GoalProgress);
            w.fief[0]=true;
            for(int i=0;i<7;i++)w.Rest();
            Assert.True(w.Achieved(Ambition.Estate));
        }

        [UnityTest]
        public IEnumerator AnAmbitionSurvivesAndCanBeGivenUpOnce()
        {
            game.ChooseSlot(1);var w=game.World;w.begun=true;
            w.tally.champion=5;w.Pursue(Ambition.Champion);
            Assert.AreEqual(Ambition.Champion,w.ambition);
            Assert.True(game.SaveWorld());
            game.ChooseSlot(1);w=game.World;
            Assert.Zero(w.GoalProgress);Assert.AreEqual(5,w.goalStart);
            int morale=w.morale;
            w.Relinquish();w.Relinquish();
            Assert.AreEqual(morale-5,w.morale);
            Assert.IsEmpty(w.Offers());w.day+=4;
            Assert.AreEqual(3,w.Offers().Count);
            w.Pursue(Ambition.Champion);
            w.Finish(Operation.Bout,true,3,0,new Roster(0,0));
            Assert.True(game.SaveWorld());game.ChooseSlot(1);w=game.World;
            Assert.True(w.Achieved(Ambition.Champion));
            Assert.False(w.Offers().Contains(Ambition.Champion));
            yield return null;
        }

        [Test]
        public void DelegatedWinsUseActualArmySizes()
        {
            var w=QuietSeason();w.troops=new Roster(8,0);
            w.troops.elites[0]=8;
            w.Pursue(Ambition.Outnumbered);
            w.ambush=3;
            Assert.True(w.Send(Operation.Ambush));
            Assert.False(w.Achieved(Ambition.Outnumbered));
            w.troops=new Roster(8,0);w.troops.elites[0]=8;
            w.trial=Temper.Veteran;w.ambush=11;
            Assert.True(w.Send(Operation.Ambush));
            Assert.True(w.Achieved(Ambition.Outnumbered),w.message);
        }

        [UnityTest]
        public IEnumerator AmbitionScreens()=>Render(AmbitionPictures,"-companyPreviews");
        IEnumerator AmbitionPictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();game.ChooseSlot(lang+1);
                var w=game.World;w.begun=true;w.drill=8;w.fief[0]=true;
                Hud.Chart();Press("Company");yield return null;Capture("companyGoals"+lang);
                Press("Ambitions");yield return null;Capture("goals"+lang);
                Press("Choose");yield return null;Capture("goal"+lang);
                Assert.AreNotEqual(Ambition.None,w.ambition);
                Press("Abandon ambition");yield return null;Capture("defer"+lang);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }
    }
}
