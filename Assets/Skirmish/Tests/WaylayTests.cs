using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        static void HideParty(Marches w,int seed)
        {
            w.begun=true;w.afield=true;w.fate=seed;w.bands.Clear();
            w.x=-350;w.y=25;
            for(int i=0;i<15 && !w.CoverForAmbush;i++)w.x-=2;
            Assert.True(w.CoverForAmbush);
            foreach(var lord in w.lords)lord.held=2;
            w.bands.Add(new Band{men=18,At=w.Spot+Vector2.left*12,tx=w.x+80,ty=w.y});
        }

        [Test]
        public void HideOnlyUnderCoverAndResolveARealContact()
        {
            var w=new Marches();
            w.LieInWait();Assert.False(w.concealed);Assert.AreEqual(8,w.hour);
            int seen=0;
            for(int n=0;n<80;n++)
            {
                w=new Marches();HideParty(w,n);w.LieInWait();
                Assert.AreEqual(9,w.hour);
                if(!w.concealed)
                {
                    seen++;Assert.False(w.Plan(Operation.Waylay,new BattlePlan()));
                    Assert.True(w.Plan(Operation.Ambush,new BattlePlan()));continue;
                }
                Assert.True(w.Opportunity);
                Assert.False(w.Send(Operation.Waylay));
                Assert.False(w.Plan(Operation.Ambush,new BattlePlan()));
                if(n%2==0)
                {
                    w.PassBy();Assert.False(w.Barred);Assert.AreEqual(18,w.bands[0].men);
                }
                else
                {
                    var p=new BattlePlan();
                    Assert.True(w.Plan(Operation.Waylay,p));
                    Assert.True(p.waylay);Assert.AreEqual(Goal.Rout,p.goal);
                    w.BreakOff(Operation.Waylay,4,1,new Roster(0,0),87);
                    Assert.False(w.concealed);Assert.AreEqual(14,w.bands[0].men);
                    Assert.True(w.Plan(Operation.Ambush,p));Assert.False(p.waylay);
                }
            }
            Debug.Log("## exposure "+seen+" of 80");
            Assert.That(seen,Is.InRange(5,50));
        }

        [Test]
        public void WatchExpiresAndOnlyHostileFreeLordsQualify()
        {
            var w=new Marches();HideParty(w,7);
            int odds=w.Exposure;w.herd++;Assert.Greater(w.Exposure,odds);
            w.craft[3]+=2;Assert.Less(w.Exposure,odds);
            w.bands.Clear();w.LieInWait();
            Assert.False(w.Barred);Assert.AreEqual(2,w.day);Assert.AreEqual(8,w.hour);
            int id=System.Array.FindIndex(w.lords,l=>l.house==House.Thorn);
            w.foe=id;w.lords[id].held=0;w.lords[id].At=w.Spot;
            w.concealed=true;w.spouse=id;
            Assert.False(w.Opportunity);
            w.spouse=-1;w.peaceUntil[1]=0;
            Assert.True(w.Opportunity);
            Assert.True(w.Plan(Operation.Waylay,new BattlePlan()));
            w.Finish(Operation.Waylay,true,3,0,new Roster(0,0));
            Assert.AreEqual(id,w.prisoner);Assert.False(w.concealed);
        }

        [UnityTest]
        public IEnumerator ColumnStartsAcrossTheRoadAndCommandReturns()
        {
            game.ChooseSlot(2);var w=game.World;
            HideParty(w,0);
            w.raid=0;w.ambush=18;w.concealed=true;
            Assert.True(game.SaveWorld());
            game.ChooseSlot(2);
            Assert.True(game.World.Opportunity);
            game.Depart(Operation.Waylay);
            Assert.True(game.Plan.waylay);Assert.False(game.Commanded);
            var foes=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            Assert.Greater(foes.Max(u=>u.Position.x)-foes.Min(u=>u.Position.x),foes.Max(u=>u.Position.z)-foes.Min(u=>u.Position.z));
            Tick(580);Assert.False(game.Commanded);
            Tick(30);Assert.True(game.Commanded);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AmbushScreens()=>Render(AmbushPictures,"-companyPreviews");

        IEnumerator AmbushPictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();
                game.ChooseSlot(lang+1);
                var w=game.World;HideParty(w,0);
                Hud.Chart();
                yield return null;Capture("hide"+lang);
                w.raid=0;w.ambush=18;w.concealed=true;
                Press("Marches");yield return null;Capture("chance"+lang);
                Press("Spring the ambush");Tick(3);yield return null;Capture("column"+lang);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }
    }
}
