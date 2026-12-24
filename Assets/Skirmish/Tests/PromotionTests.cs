using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator TrainAlongTheTreeThenDeploy()
        {
            game.ChooseSlot(2);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.drill=3;
            Press("Company");Press("Promotion tree   /   Infantry");
            Press("Train   /   Longbow");
            Assert.AreEqual(1,w.troops.veterans[1]);
            Press("Train   /   Tidecaller");
            Assert.AreEqual(0,w.troops.veterans[1]);
            Assert.AreEqual(1,Chronicle.Read(game.CampaignPath).troops.elites[3]);
            Assert.AreEqual(0,w.drill);
            Press("Back");
            game.Depart(Operation.Patrol);
            Assert.IsTrue(game.Units.Any(u=>u.Team==Company.Guard && u.Job==Role.Mage && u.Tier==2));
            yield return null;
        }
    }

    public sealed class PromotionTests
    {
        [Test]
        public void AllBranchesConservePeopleAndChargeOnlyForSuccessfulTraining()
        {
            for(int house=0;house<4;house++)
            for(int from=0;from<4;from++)
            for(int path=0;path<4;path++)
            {
                var w=new Marches{side=(House)house,drill=3,crowns=44,troops=new Roster(0,0)};
                var t=w.troops;
                for(int k=0;k<4;k++) t.Add(k,2,0,1);
                int veteran=(path&1)==0?from:Marches.Branch(from,0);
                int elite=(path&2)==0?veteran:Marches.Branch(veteran,1);
                Assert.IsTrue(w.AdvanceRank(from,0,veteran));
                Assert.AreEqual(1,t.veterans[veteran]);
                Assert.AreEqual(0,t.Recruits(from));
                Assert.AreEqual(30,w.crowns);
                Assert.IsTrue(w.AdvanceRank(veteran,1,elite));
                Assert.AreEqual(2,t.elites[elite]);
                Assert.AreEqual(8,t.Total);
                Assert.AreEqual(0,t.veterans.Sum());
                Assert.AreEqual(5,t.elites.Sum());
                Assert.AreEqual(0,w.crowns);
                Assert.AreEqual(0,w.drill);
            }
        }

        [Test]
        public void TrainingRejectsBadBranchesMissingRanksAndInsufficientFunds()
        {
            var w=new Marches{drill=3,crowns=13};
            w.wounded.Add(new Patient{kind=0,tier=1,returns=w.day+2});
            Assert.IsFalse(w.AdvanceRank(0,0,1));
            w.crowns=100;
            Assert.IsFalse(w.AdvanceRank(0,1,0));
            Assert.IsFalse(w.AdvanceRank(0,0,2));
            Assert.IsFalse(w.AdvanceRank(0,2,0));
            Assert.IsFalse(w.AdvanceRank(-1,0,1));
            Assert.AreEqual(100,w.crowns);
            Assert.AreEqual(3,w.drill);
            w.troops=new Roster(1,0);
            w.troops.elites[0]=1;
            w.Promote(2);
            Assert.AreEqual(1,w.troops.elites[0],"A conversion cannot consume an elite.");
            Assert.AreEqual(0,w.troops.riders);
            w.drill=0;
            Assert.IsFalse(w.AdvanceRank(0,0,1));
            Assert.AreEqual(100,w.crowns);
        }
    }
}
