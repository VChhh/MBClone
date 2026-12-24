using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator GuildAndForgeUseTheCampaignSlot()
        {
            game.ChooseSlot(2);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.crowns=480;
            w.cargo[1]=w.cargo[3]=5;
            Press("Market");Press("Guild bank");Press("Deposit");
            Assert.AreEqual(100,Chronicle.Read(game.CampaignPath).savings);
            Press("Back");Press("Forge");Press("Make for pack");
            Assert.AreEqual(1,Chronicle.Read(game.CampaignPath).pack.Count);
            Press("Back");Press("Pack");Press("Smelt for one");
            Assert.AreEqual(1,w.pack.Count,"First press only confirms the item");
            Press("Confirm smelting");
            Assert.IsEmpty(Chronicle.Read(game.CampaignPath).pack);
            w.quietUntil=99;
            w.Travel(1);
            Press("Market");Press("Price book");Press("March here");
            Assert.IsTrue(w.Marching);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InfirmaryAndLedgerSurviveReloadAndRejectInvalidData()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.healer=true;
            w.Finish(Operation.Patrol,true,0,0,new Roster(1,0));
            w.Account(JournalEntry.Borrow);
            w.Trade(1,true);
            w.cargo[1]=w.cargo[3]=4;
            w.Forge(w.Commission,true);
            w.crowns=800;
            w.OpenShop(Shop.Smithy);w.Transfer(3,true);w.Production();
            var path=game.CampaignPath;
            Chronicle.Save(path,w);
            w=Chronicle.Read(path);
            Assert.AreEqual(1,w.wounded.Count);
            Assert.AreEqual(Marches.Repayment,w.balanceDue);
            Assert.AreEqual(w.day,w.marketDays[0]);
            Assert.IsTrue(w.Filled);
            Assert.AreEqual(1,w.forged);
            Assert.IsTrue(w.Producing(0));
            Assert.AreEqual(1,w.Stored(0));
            void Reject()
            {
                Chronicle.Save(path,w);
                Assert.Throws<InvalidDataException>(()=>Chronicle.Read(path));
            }
            w.wounded[0].kind=4;Reject();w.wounded[0].kind=0;
            w.supplied[0]=w.OrderPeriod+1;Reject();w.supplied[0]=0;
            w.balanceDue=-1;Reject();w.balanceDue=1;
            w.experience[0]=3001;Reject();w.experience[0]=0;
            w.stores[3]=13;Reject();w.stores[3]=1;
            w.quotes=new int[3];Reject();
            yield return null;
        }
    }

    public sealed class MarketTests
    {
        static Marches Quiet()
        {
            var w=new Marches{quietUntil=999,crowns=1200};
            w.bands.Clear();
            w.cargo[0]=24;
            return w;
        }

        [Test]
        public void CasualtiesRecoverWithTheirRankAndKeepDrawingPay()
        {
            var w=Quiet();
            w.healer=true;
            w.troops=new Roster(0,0,3);
            w.troops.elites[2]=3;
            w.Finish(Operation.Patrol,true,1,0,new Roster(0,0,3));
            Assert.AreEqual(2,w.wounded.Count);
            Assert.AreEqual(3,w.Size);
            Assert.AreEqual(1,w.ReadyCount);
            Assert.AreEqual(3,w.Wages);
            Assert.AreEqual(w.day+2,w.NextReturn);
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreEqual(0,plan.friends.riders);
            w.Rest();
            Assert.AreEqual(0,w.troops.riders);
            w.Rest();
            Assert.AreEqual(2,w.troops.riders);
            Assert.AreEqual(2,w.troops.elites[2]);
            Assert.IsEmpty(w.wounded);
            w.Rest();
            Assert.AreEqual(2,w.troops.riders);
        }

        [Test]
        public void RescueDetachmentOnlyLosesPeopleWhoActuallyWent()
        {
            var w=Quiet();
            w.troops=new Roster(9,0,1);
            w.troops.elites[0]=4;
            w.healer=true;
            w.Finish(Operation.Rescue,true,0,0,new Roster(1,0,1));
            Assert.AreEqual(3,w.troops.elites[0]);
            Assert.AreEqual(5,w.troops.Recruits(0));
            Assert.AreEqual(1,w.troops.riders);
            Assert.AreEqual(2,w.wounded[0].tier);
        }

        [Test]
        public void DepositsEarnOnlyForDaysHeldAndCannotFundAnotherLoan()
        {
            var w=Quiet();
            for(int i=0;i<6;i++)w.Rest();
            w.Account(JournalEntry.Deposit);
            Assert.AreEqual(100,w.savings);
            w.Rest();
            Assert.AreEqual(100,w.savings);
            for(int i=0;i<6;i++)w.Rest();
            Assert.AreEqual(101,w.savings);
            w.Account(JournalEntry.Borrow);
            Assert.Zero(w.balanceDue);
            int purse=w.crowns;
            w.Account(JournalEntry.Withdraw);w.Account(JournalEntry.Withdraw);
            Assert.AreEqual(purse+101,w.crowns);
            Assert.Zero(w.savings);
        }

        [Test]
        public void OverdueInstalmentsStopWhenTheLoanIsClear()
        {
            var w=Quiet();
            w.Account(JournalEntry.Borrow);
            w.Account(JournalEntry.Borrow);
            w.Account(JournalEntry.Deposit);
            Assert.AreEqual(1400,w.crowns);
            Assert.Zero(w.savings);
            for(int i=0;i<Marches.Term;i++) w.Rest();
            Assert.AreEqual(w.day,w.dueDay);
            Assert.AreEqual(220,w.balanceDue);
            w.Rest();
            Assert.AreEqual(210,w.balanceDue);
            w.crowns=201;
            w.Account(JournalEntry.Repay);
            Assert.AreEqual(9,w.balanceDue);
            w.crowns=50;w.Rest();
            Assert.Zero(w.balanceDue);
            Assert.Zero(w.dueDay);
        }

        [Test]
        public void QuotesAreLocalDatedAndCannotSeeUnvisitedMarkets()
        {
            var w=Quiet();
            Assert.AreEqual(0,w.Quote(1,2));
            w.Trade(2,true);
            int ask=w.Price(2),day=w.day;
            w.Travel(1);
            Assert.AreEqual(1,w.here);
            Assert.AreEqual(day,w.marketDays[0]);
            w.glut[2]=16;
            Assert.AreEqual(ask,w.Quote(0,2));
            Assert.AreEqual(w.Price(2),w.Quote(1,2));
            Assert.AreEqual(0,w.Quote(7,2));
        }

        [Test]
        public void CraftOrdersConsumeMaterialsOnceAndUnlockFineGear()
        {
            var w=Quiet();
            w.cargo[1]=w.cargo[3]=12;
            int fee=w.Fee;
            w.Forge(Weapon.Axe,true);
            Assert.Zero(w.forged);
            w.Forge(w.Commission,true);
            Assert.AreEqual(1200+fee,w.crowns);
            Assert.AreEqual(4,w.standing[0]);
            Assert.AreEqual(20,w.xp);
            Assert.AreEqual(10,w.cargo[1]);
            Assert.AreEqual(11,w.cargo[3]);
            Assert.IsEmpty(w.pack);
            w.Forge(Weapon.Sword,false);
            Assert.IsEmpty(w.pack);
            w.Rest();w.Forge(w.Commission,true);
            Assert.AreEqual(1,w.forged);
            for(int i=0;i<4;i++){w.Forge(Weapon.Maul,false);w.Rest();}
            Assert.AreEqual(Grade.Plain,w.pack[2].grade);
            Assert.AreEqual(Grade.Fine,w.pack[3].grade);
            Assert.IsFalse(w.Filled);
            Assert.AreEqual(Weapon.Pike,w.Commission);
            w.Use(3);
            Assert.AreEqual(Grade.Fine,w.gear.weaponGrade);
        }

        [TestCase(Shop.Smithy,TradeGood.Timber,TradeGood.Iron)]
        [TestCase(Shop.Winery,TradeGood.Timber,TradeGood.Wine)]
        [TestCase(Shop.Weavery,TradeGood.Salt,TradeGood.Silk)]
        public void WorkshopMakesGoodsOrMoney(Shop type,TradeGood input,TradeGood output)
        {
            var w=Quiet();
            w.OpenShop(type);
            w.cargo[(int)input]=1;
            w.Transfer((int)input,true);
            Assert.AreEqual(1,w.Stored(0));
            w.Production();
            Assert.IsTrue(w.Producing(0));
            Assert.Zero(w.Takings(0));
            int expected=w.crowns+w.Income-w.Wages;
            w.Rest();
            Assert.AreEqual(expected,w.crowns);
            Assert.AreEqual(1,w.stores[(int)output]);
            Assert.Zero(w.stores[(int)input]);
            Assert.Greater(w.Takings(0),0);
            w.OpenShop(Shop.None);
            Assert.AreEqual((int)type,w.shops[0],"Stock must be removed before selling");
            w.cargo[0]=w.Wagons;
            w.Transfer((int)output,false);
            Assert.Zero(w.cargo[(int)output]);
            w.cargo[0]--;
            w.Transfer((int)output,false);
            Assert.AreEqual(1,w.cargo[(int)output]);
            Assert.Zero(w.Stored(0));
            w.OpenShop(Shop.None);
            Assert.Zero(w.shops[0]);
            Assert.IsFalse(w.processGoods[0]);
        }

        [Test]
        public void WarehousePausesDuringWarAndCannotOverfill()
        {
            var w=Quiet();
            w.OpenShop(Shop.Smithy);
            w.cargo[3]=13;
            for(int i=0;i<13;i++)w.Transfer(3,true);
            Assert.AreEqual(12,w.Stored(0));
            Assert.AreEqual(1,w.cargo[3]);
            w.places[0].owner=House.Thorn;
            w.processGoods[0]=true;
            w.Transfer(3,false);
            w.Rest();
            Assert.AreEqual(12,w.stores[3]);
            Assert.Zero(w.Takings(0));
            w.places[0].owner=House.Tide;
            w.Rest();
            Assert.AreEqual(11,w.stores[3]);
            Assert.AreEqual(1,w.stores[1]);
        }

        [Test]
        public void GuildRefusesUnsafeTransactionsAndFullWagons()
        {
            var w=Quiet();
            w.cargo[1]=w.cargo[3]=3;
            w.pack.Add(new Item(0,0,Grade.Worn));
            w.Smelt(0);
            Assert.AreEqual(1,w.pack.Count);
            w.afield=true;w.Forge(w.Commission,true);w.Account(JournalEntry.Borrow);
            Assert.Zero(w.forged);Assert.Zero(w.balanceDue);
            w.afield=false;w.bounty[0]=100;w.Account(JournalEntry.Deposit);
            Assert.Zero(w.savings);
            w.bounty[0]=0;w.here=1;w.Forge(w.Commission,false);
            Assert.Zero(w.forged);
            w.here=0;w.cargo[0]=4;
            w.Smelt(0);
            Assert.AreEqual(4,w.cargo[1]);
            Assert.IsEmpty(w.pack);
        }
    }
}
