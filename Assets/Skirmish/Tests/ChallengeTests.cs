using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        static void FaceLord(Marches w,int id=5)
        {
            w.begun=true;w.afield=true;w.peaceUntil[1]=0;w.lords[id].At=w.Spot;
            w.Confront(id,true);w.renown=70;
            if(id==5)for(w.fate=0;w.fate<300 && !w.CalledOut;w.fate++){}
        }

        [Test]
        public void ChallengeDependsOnNatureAndCanBeDeclinedOnlyOnce()
        {
            var w=new Marches();FaceLord(w);
            Assert.True(w.CalledOut);
            int m=w.morale;
            w.Decline();w.Decline();Assert.AreEqual(m-3,w.morale);Assert.False(w.MayChallenge);
            w.challenge=true;var p=new BattlePlan();
            Assert.False(w.Send(Operation.Meet));
            Assert.True(w.Plan(Operation.Meet,p));Assert.False(p.singleCombat);
            FaceLord(w,4);
            int proud=w.Acceptance;w.renown=0;
            Assert.Less(w.Acceptance,proud);
            FaceLord(w,3);Assert.Less(w.Acceptance,proud);
            w.Foe.gone=true;Assert.False(w.MayChallenge);w.Foe.gone=false;
            w.concealed=true;Assert.False(w.MayChallenge);
            w.concealed=false;w.here=0;w.afield=false;Assert.False(w.MayChallenge);
        }

        [Test]
        public void LordsAcceptAccordingToTemperAndStanding()
        {
            var w=new Marches();var p=new BattlePlan();
            foreach(int id in new[]{5,4,6,3})
            {
                int took=0,offered=0;
                for(int n=0;n<100;n++)
                {
                    FaceLord(w,id);w.fate=n;w.challenge=true;
                    w.lords[id].house=House.Thorn;
                    if(w.CalledOut)offered++;
                    Assert.True(w.Plan(Operation.Meet,p));
                    if(p.singleCombat)took++;else Assert.True(p.refused);
                    Assert.False(w.MayChallenge);
                }
                Debug.Log($"## duel {Marches.NatureOf(id)} {took} of 100, offered {offered}");
                Assert.That(took,id switch {5 or 4=>Is.InRange(70,100),6=>Is.InRange(30,70),_=>Is.InRange(1,35)});
            }
        }

        [UnityTest]
        public IEnumerator OnlyTheLeadersFightAndTheLoserRejoins()
        {
            game.ChooseSlot(1);var w=game.World;FaceLord(w);w.challenge=true;
            int honor=w.honor;
            game.Depart(Operation.Meet);
            Assert.True(game.Challenging);Assert.False(game.CanBreakOff);
            var lord=game.Challenger;
            var other=game.Units.First(u=>u.Team==Company.Raider && u!=lord);
            float heart=other.Courage;
            var start=other.Position;
            game.Damage(game.Player,other,9999);game.Damage(other,game.Player,9999);
            Tick(60);Assert.AreEqual(start,other.Position);Assert.True(other.Alive);
            Assert.AreEqual(game.Player.MaxHealth,game.Player.Health);
            game.Damage(game.Player,lord,9999);
            Tick(1);
            Assert.True(game.Playing && !game.Challenging && lord.Alive && lord.Mounted);
            Assert.AreEqual(heart-20,other.Courage);Assert.Less(lord.Health,lord.MaxHealth);
            Assert.AreEqual(73,w.renown);Assert.AreEqual(honor+2,w.honor);
            Assert.Zero(game.Kills);
            w.BreakOff(Operation.Meet,0,0,new Roster(0,0),100);
            Assert.False(w.MayChallenge);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LosingADuelIsNonlethal()
        {
            game.ChooseSlot(1);var w=game.World;FaceLord(w);w.challenge=true;
            game.Depart(Operation.Meet);
            var ally=game.Units.First(u=>u.Team==Company.Guard && u!=game.Player);
            float heart=ally.Courage;
            game.Damage(game.Challenger,game.Player,9999);
            Tick(1);
            Assert.False(game.Challenging);Assert.True(game.Playing && game.Player.Alive);
            Assert.AreEqual(65,w.vigor);Assert.AreEqual(heart-20,ally.Courage);
            Assert.True(game.SaveWorld());
            var restored=Chronicle.Read(game.CampaignPath);
            Assert.True(restored.answered);
            Assert.False(restored.MayChallenge);
            Assert.AreEqual(65,restored.vigor);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheRivalFightsWhileTheArmiesWait()
        {
            game.ChooseSlot(1);FaceLord(game.World);game.World.challenge=true;
            game.Depart(Operation.Meet);
            var rival=game.Challenger;
            Assert.NotNull(rival);
            int frames=0;
            while(game.Challenging && frames++<45*60)Tick(1);
            Assert.Less(frames,45*60,"An undefended captain should yield before the limit");
            Assert.True(rival.Alive && game.Player.Alive && game.Playing);
            Assert.AreEqual(65,game.World.vigor);
            Assert.Zero(game.Kills);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DuelScreens()=>Render(DuelPictures,"-companyPreviews");
        IEnumerator DuelPictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();game.ChooseSlot(lang+1);
                FaceLord(game.World);Hud.Chart();Press("Accept the duel");
                yield return null;Capture("challenge"+lang);
                Press("Lead the duel");Tick(40);yield return null;Capture("duel"+lang);
                Assert.True(game.Challenging);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }
    }
}
