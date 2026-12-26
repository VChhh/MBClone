using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        (Fighter[] riders,Fighter[] line) StageCharge(bool ours,bool captain=false,int variation=0)
        {
            var horse=new Roster(6+variation%3,variation/4,captain?3:4);
            var line=variation<12?new Roster(10+variation/3,2+variation%2):new Roster(15+(variation-12)/2,4+variation%3,1,1);
            Skirmishers(ours?horse:line,ours?line:horse);
            var side=ours?Company.Guard:Company.Raider;
            var front=game.Units.Where(u=>u.Team!=side && u.Job==Role.Infantry).ToArray();
            var press=game.Units.Where(u=>u.Team==side && u.Job==Role.Infantry).ToArray();
            if(captain)game.Player.Mount(true);
            var riders=game.Units.Where(u=>u.Mounted && u.Team==side).ToArray();
            Assert.AreEqual(4,riders.Length);
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*2.8f;
                front[i].Teleport(game.Field.Point(x,0),0);
                press[i].Teleport(game.Field.Point(x,2.4f),180);
                front[i].Target=press[i];press[i].Target=front[i];
                riders[i].Teleport(game.Field.Point(x,-6),0);
            }
            Physics.SyncTransforms();
            return (riders,front);
        }

        void RunIn(Fighter rider,Fighter target,bool headOn=false)
        {
            var v=headOn?Vector3.back:Vector3.forward;
            rider.Teleport(game.Field.Ground(target.Position-v*6),headOn?180:0);
            rider.CollisionDelay=rider.LanceDelay=0;
            for(int i=0;i<65 && rider.CollisionDelay==0;i++)
            {
                rider.Move(v*9,v,Dt,game.Field);
                game.RideContact(rider,Dt);
            }
            Assert.Positive(rider.CollisionDelay,"No mounted contact");
        }

        [UnityTest]
        public IEnumerator CaptainCompletesAChargeAndCannotRepeatIt()
        {
            var (r,line)=StageCharge(true,true);
            for(int i=0;i<3;i++)RunIn(r[i],line[i]);
            Assert.Zero(game.DivisionsShaken);
            float before=line[0].Courage;
            RunIn(r[3],line[3]);
            Assert.AreEqual(1,game.DivisionsShaken);
            StringAssert.Contains("Our cavalry shook their line!   /   Foot",game.Notice);
            Assert.That(before-line[0].Courage,Is.InRange(8f,15.01f));
            foreach(var u in line)u.Train(500);
            for(int i=0;i<4;i++)RunIn(r[i],line[i]);
            Assert.AreEqual(1,game.DivisionsShaken);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlowsFromTheRearAndASingleRiderNeverShakeAnyone()
        {
            var (r,line)=StageCharge(false);
            for(int i=0;i<4;i++)
            {
                game.Damage(r[i],line[i],2,Wound.Blunt);
                Assert.AreEqual(100,line[i].Courage);
                RunIn(r[0],line[i]);
            }
            Assert.Zero(game.DivisionsShaken);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshDivisionsAndBracedLinesResistTheCharge()
        {
            var (r,line)=StageCharge(false);
            foreach(var u in line)u.Target=null;
            for(int i=0;i<4;i++)RunIn(r[i],line[i]);
            Assert.Zero(game.DivisionsShaken);
            yield return Reload();
            (r,line)=StageCharge(false);
            var kit=line[3].Gear.Copy();kit.weapon=Weapon.Pike;
            line[3].Equip(kit,game.Arsenal,game.Plan.allied);
            line[3].transform.rotation=Quaternion.Euler(0,180,0);
            line[3].Blocking=true;
            Assert.True(line[3].Braced);
            for(int i=0;i<4;i++)RunIn(r[i],line[i]);
            Assert.Zero(game.DivisionsShaken);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AChargeAcrossTheLineOnlyShakesTheNearbyDivision()
        {
            var (r,line)=StageCharge(false);
            for(int i=0;i<4;i++)
                line[i].Target.Teleport(game.Field.Ground(line[i].Position+Vector3.right*2.2f),270);
            var distant=line[5];
            distant.Teleport(game.Field.Point(0,21),180);
            var bow=game.Units.First(u=>u.Team==Company.Guard && u.Job==Role.Archer);
            bow.Teleport(game.Field.Point(6,1),180);
            for(int i=0;i<4;i++)RunIn(r[i],line[i]);
            Assert.AreEqual(1,game.DivisionsShaken);
            StringAssert.Contains("Enemy cavalry shook our line!   /   Foot",game.Notice);
            Assert.AreEqual(100,bow.Courage);
            Assert.AreEqual(100,distant.Courage);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TurningOnTheFirstRiderDoesNotEraseAnOngoingMelee()
        {
            foreach(bool withdrew in new[]{false,true})
            {
                if(withdrew)yield return Reload();
                var (r,line)=StageCharge(false);
                RunIn(r[0],line[0]);
                for(int i=0;i<4;i++)
                {
                    if(withdrew)line[i].Target.Teleport(game.Field.Point(i*3,12),180);
                    line[i].Target=r[0];
                }
                for(int i=1;i<4;i++)RunIn(r[i],line[i]);
                Assert.AreEqual(withdrew?0:1,game.DivisionsShaken);
            }
        }

        [UnityTest]
        public IEnumerator FrontOnAndLateRidersDoNotCount()
        {
            var (r,line)=StageCharge(false);
            // Keep their opponents slightly off the horses' direct path.
            for(int i=0;i<4;i++)
                line[i].Target.Teleport(line[i].Position+Vector3.forward*3+Vector3.right*1.35f,180);
            for(int i=0;i<4;i++)RunIn(r[i],line[i],true);
            Assert.Zero(game.DivisionsShaken);
            yield return Reload();
            (r,line)=StageCharge(false);
            for(int i=0;i<3;i++)RunIn(r[i],line[i]);
            Freeze(u=>!u.Mounted);
            foreach(var u in r)u.Stun(2.01f);
            Tick(123);
            for(int i=0;i<4;i++)
            {
                line[i].Teleport(game.Field.Point((i-1.5f)*2.8f,0),0);
                var other=game.Units.Where(u=>u.Team==Company.Raider && u.Job==Role.Infantry).ElementAt(i);
                other.Teleport(line[i].Position+Vector3.forward*2.4f,180);
                line[i].Target=other;
            }
            RunIn(r[3],line[3]);
            Assert.Zero(game.DivisionsShaken);
        }

        [UnityTest]
        public IEnumerator ChargeScreens()=>Render(ChargePictures,"-companyPreviews");
        IEnumerator ChargePictures()
        {
            for(int lang=0;lang<2;lang++)
            {
                Options.Language=lang;yield return Reload();
                var (r,line)=StageCharge(lang==0);
                game.Player.Teleport(game.Field.Point(-1,-8),0);
                for(int i=0;i<4;i++)RunIn(r[i],line[i]);
                Assert.AreEqual(1,game.DivisionsShaken);
                Tick(3);yield return null;Capture("charge"+lang);
                Assert.IsEmpty(Words.Missing,string.Join(", ",Words.Missing));
                Options.Language=0;Words.Choose(0);
            }
        }

        [UnityTest]
        public IEnumerator ChargeProbe()
        {
            if(!Probe("-chargePairs"))
                Assert.Ignore("Optional matched cavalry trials.");
            if(Probe("-fieldTrials")){yield return OpenCharges();yield break;}
            bool strong=Probe("-strongLine");
            foreach(bool ours in new[]{false,true})
            {
                int triggers=0,flips=0;int[] wins={0,0},alone={0,0},expired={0,0},losses={0,0};
                for(int n=0;n<12;n++)
                {
                    int previous=-1;
                    for(int version=0;version<2;version++)
                    {
                        yield return Reload();game.Plan.flankShock=version==1;
                        var (r,line)=StageCharge(ours,false,n+(strong?12:0));
                        for(int k=0;k<4;k++)RunIn(r[k],line[k]);
                        triggers+=game.DivisionsShaken;
                        int result=0;
                        for(int j=0;j<150*60 && game.Playing;j++)
                        {
                            Tick(1);game.Player.Heal(200);
                            if(j%60==59 && game.Count(Company.Guard)==1){result=2;break;}
                        }
                        if(result==2)alone[version]++;
                        else if(game.State==Phase.Won){wins[version]++;result=1;}
                        else if(game.Playing){expired[version]++;result=3;}
                        losses[version]+=game.Units.Count(u=>!u.Alive && u.Team==Company.Guard);
                        if(version==1 && result!=previous)flips++;
                        previous=result;
                    }
                }
                Debug.Log($"## paired charge strong={strong} allies={ours} 12 pairs wins {wins[0]}/{wins[1]} alone {alone[0]}/{alone[1]} expired {expired[0]}/{expired[1]} losses {losses[0]}/{losses[1]} triggered {triggers} different {flips}");
            }
        }
    }
}
