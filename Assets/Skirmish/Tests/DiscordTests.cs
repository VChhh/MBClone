using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        static void RivalHouses(Marches w)
        {
            w.pacts[2]=25;w.peaceUntil[1]=0;
            w.places[1].owner=House.Thorn;w.loyal[1]=35;
            w.begun=true;w.quietUntil=99;
        }
        static void ThreeDays(Marches w){for(int i=0;i<3;i++)w.Rest();}

        [Test]
        public void PlotsWaitChargeOnceAndNeverStartOurOwnWar()
        {
            int wins=0;
            for(int i=0;i<50;i++)
            {
                var w=QuietSeason();w.fate=i;RivalHouses(w);
                var d=w.Targets(Intrigue.War).Single();
                w.crowns=0;w.Sow(d);Assert.False(w.Plotting);
                w.crowns=500;w.Sow(d);w.Sow(d);
                Assert.AreEqual(500-d.Price,w.crowns);Assert.AreEqual(d.odds,w.discord.odds);
                w.Rest();w.Rest();Assert.True(w.Plotting);Assert.False(w.AtWar(House.Ash,House.Thorn));
                w.Rest();Assert.False(w.Plotting);Assert.AreEqual(10,w.intrigueAfter);
                if(w.AtWar(House.Ash,House.Thorn))wins++;
                else
                {
                    Assert.Less(w.regard[1],0);Assert.Less(w.regard[2],0);Assert.AreEqual(-4,w.honor);
                    w.Sow(d);Assert.False(w.Plotting);
                }
            }
            Debug.Log("## plots "+wins+" broken truces in 50 trials");
            Assert.That(wins,Is.InRange(5,39));
        }

        [Test]
        public void ForeignFeudAndUnrestUseRealTargets()
        {
            bool feud=false,revolt=false;
            for(int i=0;i<32 && !(feud && revolt);i++)
            {
                var w=new Marches{fate=i};RivalHouses(w);
                var d=w.Targets(Intrigue.Feud).First();
                w.lords[d.a].gone=true;w.Sow(d);Assert.False(w.Plotting);
                w.lords[d.a].gone=false;
                int before=w.Between(d.a,d.b);
                w.Sow(d);ThreeDays(w);
                feud|=w.Between(d.a,d.b)<before;
                w=QuietSeason();RivalHouses(w);w.fate=i;
                var town=w.Targets(Intrigue.Revolt).Single();
                w.loyal[1]=90;w.Sow(town);Assert.False(w.Plotting);
                w.loyal[1]=35;w.Sow(town);ThreeDays(w);
                revolt|=w.loyal[1]<20;
            }
            Assert.True(feud);Assert.True(revolt);
        }

        [Test]
        public void AHouseOrLordThatDisappearsCannotBeTargeted()
        {
            var w=new Marches();RivalHouses(w);
            var d=w.Targets(Intrigue.Feud).First();
            w.Sow(d);w.lords[d.a].gone=true;
            Assert.AreEqual("Target lost",w.Subject(w.discord));
            ThreeDays(w);Assert.False(w.Plotting);Assert.Zero(w.honor);
            w.landless[1]=-w.day;
            Assert.IsEmpty(w.Targets(Intrigue.War));
            Assert.IsEmpty(w.Targets(Intrigue.Revolt));
        }

        [UnityTest]
        public IEnumerator DiscordScreens()=>Render(DiscordPictures,"-companyPreviews");
        IEnumerator DiscordPictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();game.ChooseSlot(lang+1);
                var w=game.World;RivalHouses(w);
                Hud.Chart();Press("Council");Press("Sow discord");
                yield return null;Capture("discord"+lang);
                Press("Start plot   /   180");
                yield return null;Capture("plot"+lang);
                Assert.True(w.Plotting);
                var saved=Chronicle.Read(game.CampaignPath);
                Assert.AreEqual(Intrigue.War,saved.discord.kind);
                Assert.AreEqual(w.discord.ends,saved.discord.ends);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }
    }
}
