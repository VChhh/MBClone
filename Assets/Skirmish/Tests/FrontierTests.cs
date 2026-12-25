using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Briarwatch.Tests
{
    // The open map, leaders in battle, and menus without a mouse.
    public partial class BattleTests
    {
        // Batch-mode Editors have no focused Game view, so test devices are routed like a player's.
        sealed class Routed : IDisposable
        {
#if UNITY_EDITOR
            readonly InputSettings.EditorInputBehaviorInPlayMode routing=InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
            readonly InputSettings.BackgroundBehavior background=InputSystem.settings.backgroundBehavior;
            public readonly Gamepad Pad;
            public Routed()
            {
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                Pad=InputSystem.AddDevice<Gamepad>();
            }
            public IEnumerator Tap(GamepadButton button)
            {
                InputSystem.QueueStateEvent(Pad,new GamepadState().WithButton(button));
                yield return null;yield return null;
                InputSystem.QueueStateEvent(Pad,new GamepadState());
                yield return null;yield return null;
            }
            public void Dispose()
            {
                InputSystem.RemoveDevice(Pad);
                InputSystem.settings.backgroundBehavior=background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
#endif
            }
        }
        // Pictures of the map and of everything that came with it. Run together with Preview.
        [UnityTest]
        public IEnumerator PreviewFrontier()=>Render(FrontierFrames);
        IEnumerator FrontierFrames()
        {
            yield return null;
            game.ChooseSlot(3);
            Press("Campaign");Press("Begin");
            var w=game.World;
            IEnumerator Shot(string name){yield return null;yield return null;Capture(name);}
            yield return Shot("map-first");
            w.wounded.Add(new Patient{kind=1,tier=0,returns=w.day+2});
            Press("Company");yield return Shot("wounded");
            Press("Promotion tree   /   Infantry");yield return Shot("promotion-tree");Press("Back");
            Press("Field equipment");yield return Shot("equipment");
            Press("Infantry");Press("Rank   /   ");Press("Spell 2");yield return Shot("veteran-arts");
            Press("Back");Press("Captain");Press("Weapon practice");
            yield return Shot("practice-ranks");
            Press("Back");Press("Market");
            yield return Shot("market-counters");
            Press("Guild bank");
            yield return Shot("guild");
            Press("Back");Press("Forge");
            yield return Shot("forge");
            Press("Back");Press("Price book");
            yield return Shot("price-book");
            Press("Back");
            w.crowns=360;w.cargo[4]=2;
            Press("Weavery");Press("Warehouse");
            yield return Shot("warehouse");
            Press("Back");Press("Marches");
            w.quietUntil=99;w.learned=Lesson.All;
            for(int i=0;i<6;i++){w.cargo[0]=9;w.crowns=400;w.Rest();}
            w.scout=true;w.healer=true;w.bond[0]=1;w.explored[0]=w.explored[4]=w.explored[7]=1;w.explored[6]=2;
            w.contracts.Add(new Contract{kind=Errand.Supply,giver=9,target=9,item=2,amount=3,due=30,reward=90});
            w.lords[4].At=new Vector2(-360,150);w.lords[7].seen=w.day-4;w.lords[7].count=23;w.lords[7].sx=-420;w.lords[7].sy=330;
            w.bands.Clear();w.bands.Add(new Band{At=new Vector2(-430,215),tx=-300,ty=0,men=11});
            w.MarchTo(new Vector2(-330,40));w.March(3);Press("Marches");
            yield return Shot("map-road");
            Press("Whole map");
            yield return Shot("map-whole");
            Press("Close view");w.Stop();w.foe=4;Press("Marches");
            yield return Shot("map-lord");
            w.foe=-1;w.ambush=11;w.hunted=true;Press("Marches");
            yield return Shot("map-band");
            w.ambush=0;w.hunted=false;
            w.greet=Marches.MarkBase;Hud.Chart();
            yield return Shot("map-place");
            Press("Farewell");Press("People");
            yield return Shot("people-road");
            Press("Sela");
            yield return Shot("companion");
            Press("Farewell");Press("Marches");Press("Help");
            yield return Shot("help");
            Press("Back to the map");w.afield=false;w.here=3;w.renown=140;w.peaceUntil=new[]{0,99,0};
            Press("Council");Press("Raise your");
            yield return Shot("oath");
            for(int i=0;i<Marches.Sites;i++) w.places[i].owner=House.Tide;
            Press("Holdings");
            yield return Shot("holdings-all");
            using(var devices=new Routed())
            {
                Press("Camp");
                yield return devices.Tap(GamepadButton.South);yield return devices.Tap(GamepadButton.DpadDown);
                yield return Shot("gamepad");
            }
            yield return Reload();
            game.Plan.friends=new Roster(10,4,2);game.Plan.enemies=new Roster(9,4,1);
            game.Plan.lords.Add((3,"Garran",true));game.Plan.lords.Add((1,"Osric",false));game.Plan.prowess=30;
            game.Begin(false);Tick(150);
            game.Player.transform.position=game.Units.First(u=>u.Lord==1).Position-game.Player.transform.forward*3;Physics.SyncTransforms();Tick(5);
            yield return Shot("lord-field");
            game.Issue(Group.All,Order.Charge,game.Player.Position,Group.Bows);
            game.Controls.Tactics=true;Tick(1);
            yield return Shot("priority");
            game.Controls.Tactics=true;Tick(1);
            game.Damage(game.Units.First(u=>u.Team==Company.Raider),game.Player,9999);Tick(240);
            yield return Shot("leaderless");
            int language=Options.Language;
            Options.Language=1;Options.Text=1.4f;
            yield return Reload();
            game.ChooseSlot(3);game.World.begun=true;Press("Campaign");
            yield return Shot("zh-map-large");
            Press("Market");yield return Shot("zh-village-market");
            // The oath scene saves the company in Reed Ford. Use a fresh slot at
            // Saltmere for town services so the village cannot expose them.
            Assert.IsNull(GameObject.Find("Guild bank"));
            game.ChooseSlot(2);game.World.begun=true;
            Press("Market");Press("Guild bank");yield return Shot("zh-bank-large");
            Press("Back");Press("Forge");yield return Shot("zh-forge-large");
            Press("Back");Press("Captain");Press("Weapon practice");yield return Shot("zh-practice-large");
            Press("Back");Press("Company");Press("Promotion tree   /   Archers");
            yield return Shot("zh-promotions-large");Press("Back");Press("Field equipment");
            yield return Shot("zh-equipment-large");Press("Mages");Press("Spell 1");
            yield return Shot("zh-arts-large");Press("Back");Press("Marches");
            Press("Help");
            yield return Shot("zh-help-large");
            Options.Language=language;Options.Text=1;Words.Choose(language);
        }

        BattleHud Hud=>(BattleHud)typeof(Skirmish).GetField("hud",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(game);

        [UnityTest]
        public IEnumerator MenusWorkWithAGamepad()
        {
            using var devices=new Routed();
            Assert.IsNull(Hud.Selected,"Nothing is framed until a pad is used");
            yield return devices.Tap(GamepadButton.South);
            Assert.AreEqual(Phase.Ready,game.State,"The first press only shows the selection");
            Assert.AreEqual("Campaign",Hud.Selected.name);
            Assert.IsTrue(Hud.Selected.transform.Find("Focus").gameObject.activeInHierarchy);
            yield return devices.Tap(GamepadButton.DpadDown);
            Assert.AreEqual("Custom battle",Hud.Selected.name);
            yield return devices.Tap(GamepadButton.DpadUp);
            yield return devices.Tap(GamepadButton.South);
            Assert.IsTrue(Hud.Overlay,"Confirm opens the campaign");
            Assert.IsNotNull(Hud.Selected,"The new page has a selection too");
            yield return devices.Tap(GamepadButton.East);
            Assert.IsFalse(Hud.Overlay,"East goes back to the camp");
            Assert.AreEqual(Phase.Ready,game.State);
        }

        [UnityTest]
        public IEnumerator OptionsDuringAPauseDoNotResumeTheBattle()
        {
            game.Begin(false);
            Tick(5);
            game.TogglePause();
            Press("Options");
            yield return null;
            Assert.IsTrue(Hud.Overlay);
            game.Controls.Start=true;
            yield return null;
            Assert.AreEqual(Phase.Paused,game.State,"Confirm belongs to the page");
            game.Controls.Pause=true;
            yield return null;
            Assert.AreEqual(Phase.Paused,game.State);
            Assert.IsNotNull(GameObject.Find("Resume"),"Escape returns to the pause screen");
            game.Controls.Pause=true;
            yield return null;
            Assert.AreEqual(Phase.Fighting,game.State);
        }

        [UnityTest]
        public IEnumerator TheMapMarchesWhileItIsOpen()
        {
            game.ChooseSlot(1);
            Press("Campaign");Press("Begin");
            yield return null;
            var w=game.World;
            w.quietUntil=99;w.bands.Clear();
            Assert.IsTrue(Hud.Charting);
            Press("Eelbank");
            Assert.IsTrue(w.Marching);
            int day=w.day;float hour=w.hour;
            game.Journey(.5f);
            Assert.AreEqual(hour+2,w.hour,.01f);
            Assert.IsTrue(w.afield);
            yield return null;
            Press("Halt");
            Assert.IsFalse(w.Marching);
            hour=w.hour;
            game.Journey(1);
            Assert.AreEqual(hour,w.hour,"Time stands still when the company does");
            Press("Market");
            Assert.IsNotNull(GameObject.Find("Back to the map"),"No market in open country");
            w.MarchTo(9);
            game.Journey(1);
            Assert.AreEqual(hour,w.hour,"The company only marches with the map open");
            Press("Back to the map");
            for(int i=0;i<400 && w.Marching;i++) game.Journey(.1f);
            Assert.AreEqual(9,w.here);
            Assert.IsFalse(w.afield);
            Assert.LessOrEqual(w.day-day,2);
            Press("Help");
            Assert.IsNotNull(GameObject.Find("The company"));
            Press("Back to the map");
            Assert.IsTrue(Hud.Charting);
        }

        [UnityTest]
        public IEnumerator TheCompanyFightsOnWithoutTheCaptain()
        {
            game.Plan.friends=new Roster(10,4);game.Plan.enemies=new Roster(8,3);
            game.Begin(false);
            Tick(30);
            var enemy=game.Units.First(u=>u.Team==Company.Raider);
            game.Damage(enemy,game.Player,5000);
            Tick(1);
            Assert.IsTrue(game.Leaderless);
            Assert.AreEqual(Phase.Fighting,game.State);
            Assert.AreEqual(Company.Guard,game.Watched.Team);
            Assert.AreNotSame(game.Player,game.Watched);
            var first=game.Watched;
            game.Controls.Attack=true;Tick(1);
            Assert.AreNotSame(first,game.Watched,"Strike shows the next soldier");
            Tick(600);
            Assert.Less(game.Units.Where(u=>u.Team==Company.Raider).Sum(u=>u.Health),11*100,"Both sides keep fighting");
            game.Decide();
            Assert.IsTrue(game.Finished);
            yield return null;

            yield return Reload();
            game.Plan.goal=Goal.Duel;
            game.Begin(false);
            Tick(5);
            game.Damage(game.Units.First(u=>u.Team==Company.Raider),game.Player,5000);
            Tick(1);
            Assert.AreEqual(Phase.Lost,game.State,"A duel is over at once");
        }

        [UnityTest]
        public IEnumerator LordsTakeTheField()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.begun=true;w.troops=new Roster(14,6);w.peaceUntil=new[]{0,0,0};
            w.here=3;w.foe=3;w.lords[3].at=3;w.lords[3].men=12;w.lords[4].at=4;w.lords[5].at=5;
            game.Depart(Operation.Meet);
            Assert.AreEqual(Phase.Fighting,game.State);
            var lord=game.Units.Single(u=>u.Lord==3);
            Assert.AreEqual(Company.Raider,lord.Team);
            Assert.AreEqual(w.lords[3].name,lord.Title);
            Assert.IsTrue(lord.Mounted);
            Assert.IsTrue(game.Commanded);
            Tick(20);
            yield return null;
            game.Damage(game.Player,lord,5000);
            Assert.IsFalse(lord.Alive);
            Assert.IsFalse(game.Commanded,"An army without its lord has no plan");
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray()) game.Damage(game.Player,u,5000);
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(3,w.prisoner,"A lord who fell is taken");
        }

        [UnityTest]
        public IEnumerator TheEnemyCommanderWorksAroundWalls()
        {
            game.Plan.goal=Goal.Siege;game.Plan.friends=new Roster(14,6);game.Plan.enemies=new Roster(12,6);
            game.Begin(false);
            Tick(30);
            Assert.IsTrue(game.Commanded);
            game.Field.Batter(game.Field.GateHP);
            Tick(60);
            Assert.AreEqual(Stance.Line,game.Stance,"The garrison closes ranks behind the gate");
            yield return Reload();
            game.Plan.goal=Goal.Hold;game.Plan.friends=new Roster(10,6);game.Plan.enemies=new Roster(12,6);
            game.Begin(false);
            Tick(60);
            Assert.AreEqual(Stance.Press,game.Stance,"A storm does not wait");
            // A new crew takes over the ram.
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider && u.Job==Role.Infantry && u.Slot<5).ToArray()) game.Damage(game.Player,u,5000);
            Tick(90);
            Assert.AreEqual(2,game.Units.Count(u=>u.Present && u.Team==Company.Raider && u.Job==Role.Infantry && u.Slot<5));
            foreach(var u in game.Units.Where(u=>u.Present && u.Team==Company.Raider).Skip(4).ToArray()) game.Damage(game.Player,u,5000);
            Tick(40);
            Assert.AreEqual(Stance.Withdraw,game.Stance,"Too few are left to break the gate");
            yield return Reload();
            game.Plan.goal=Goal.Control;game.Plan.friends=new Roster(10,4);game.Plan.enemies=new Roster(10,4);
            game.Begin(false);
            Tick(60);
            Assert.AreEqual(Stance.Hold,game.Stance,"They hold the ring");
        }
    }

    public sealed class FrontierTests
    {
        static Marches Quiet(int here=0)
        {
            var w=new Marches{here=here,quietUntil=999,crowns=9999,renown=0};
            w.cargo[0]=12;w.bands.Clear();
            return w;
        }

        [Test]
        public void MarchingTakesTimeAndRoadsAreQuicker()
        {
            Assert.AreEqual(Marches.Sites,Marches.Map.Length);
            for(int i=0;i<Marches.Sites;i++) Assert.AreEqual(Land.Road,Marches.LandAt(Marches.Map[i]),"Every settlement can be reached: "+i);
            for(int i=0;i<Marches.Marks.Length;i++) Assert.AreNotEqual(Land.Deep,Marches.LandAt(Marches.Marks[i].at),Marches.Marks[i].name);
            var w=Quiet();
            float expected=w.DaysTo(Marches.Map[8]);
            Assert.Greater(expected,1.5f);
            Assert.Less(expected,7);
            Assert.Less(w.DaysTo(Marches.Map[9]),expected);
            int stock=w.cargo[0];
            w.Travel(8);
            Assert.AreEqual(8,w.here);
            Assert.AreEqual(expected,w.day-1+(w.hour-8)/24,.35f,"The estimate matches the march");
            Assert.Less(w.cargo[0],stock,"The company eats on the way");

            w=Quiet();
            w.MarchTo(new Vector2(-300,-30));
            for(int i=0;i<300 && w.Marching;i++) w.March(1);
            Assert.IsTrue(w.afield);
            Assert.Less((w.Spot-new Vector2(-300,-30)).magnitude,2);
            int crowns=w.crowns;
            w.Trade(0,true);w.Hire(0);w.Fortify();w.Mercenary();w.Steal();
            Assert.AreEqual(crowns,w.crowns,"Nobody trades in open country");
            Assert.IsFalse(w.Plan(Operation.Patrol,new BattlePlan()));
            w.MarchTo(new Vector2(30,88));
            Assert.IsFalse(w.Marching,"The lake stays dry of soldiers");
            int day=w.day;float hour=w.hour;
            w.Rest();
            Assert.AreEqual(day+1,w.day);
            Assert.AreEqual(hour,w.hour,.01f);
        }

        [Test]
        public void BandsHuntTheWeakAndRunFromTheStrong()
        {
            var at=new Vector2(-300,-30);
            Marches Open(int soldiers,int men)
            {
                var w=Quiet();
                w.quietUntil=0;w.troops=new Roster(soldiers,0);w.afield=true;w.x=at.x;w.y=at.y;
                foreach(var l in w.lords) l.held=99;
                w.bands.Add(new Band{At=at+new Vector2(45,0),tx=500,ty=0,men=men});
                return w;
            }
            var weak=Open(5,20);
            weak.MarchTo(at+new Vector2(60,30));
            for(int i=0;i<12 && weak.ambush==0;i++) weak.March(1);
            Assert.AreEqual(20,weak.ambush);
            Assert.IsFalse(weak.hunted);
            weak.LetGo();
            Assert.AreEqual(20,weak.ambush,"The strong decide who may leave");
            weak.Pacify();
            Assert.AreEqual(0,weak.ambush);
            Assert.IsTrue(weak.afield,"Paying them does not move the company");

            var strong=Open(40,6);
            float gap=(strong.bands[0].At-at).magnitude;
            strong.MarchTo(at+new Vector2(-4,0));strong.March(2);
            Assert.Greater((strong.bands[0].At-strong.Spot).magnitude,gap,"Small bands run");
            strong.bands[0].At=strong.Spot+new Vector2(20,0);
            strong.Hunt(0);strong.March(40);
            Assert.AreEqual(6,strong.ambush);
            Assert.IsTrue(strong.hunted);
            var plan=new BattlePlan();
            Assert.IsTrue(strong.Plan(Operation.Ambush,plan));
            Assert.AreEqual(strong.Ground,plan.region,"The country decides the battlefield");
            strong.Finish(Operation.Ambush,true,6,0,new Roster(0,0));
            Assert.IsFalse(strong.bands.Any(b=>b.men==6 && (b.At-strong.Spot).magnitude<30),"A beaten band is gone");

            strong=Open(40,6);
            strong.bands[0].At=strong.Spot+new Vector2(20,0);
            strong.Hunt(0);strong.March(40);strong.LetGo();
            Assert.AreEqual(0,strong.ambush);
            Assert.AreEqual(1,strong.bands.Count);
        }

        [Test]
        public void EnemyLordsMustBeSeenOrAskedAbout()
        {
            var w=Quiet();
            w.March(0);w.Rest();
            for(int i=0;i<9;i++) if(w.lords[i].house==w.side && w.lords[i].held==0 && w.lords[i].men>0) Assert.IsTrue(w.Known(i),"Allies report");
            int far=Enumerable.Range(0,9).First(i=>w.lords[i].house!=w.side && !w.Known(i));
            for(int i=0;i<60 && !w.Known(far);i++){w.Rumor();w.thefts++;w.day++;foreach(var l in w.lords) if(l.house==w.side) l.seen=w.day;}
            Assert.IsTrue(w.Known(far),"Taverns know more");
            w.lords[far].At=new Vector2(600,400);w.day+=11;
            Assert.IsFalse(w.Known(far),"Old news fades");
        }

        [Test]
        public void OathsAreAskedForTwice()
        {
            var w=Quiet(3);
            w.renown=Marches.SwearAt;w.peaceUntil=new[]{0,99,99};
            w.Vow(House.Thorn);
            Assert.AreEqual(House.Tide,w.side);
            Assert.IsTrue(w.Vowed(House.Thorn));
            w.Rest();
            Assert.IsFalse(w.Vowed(House.Thorn),"The offer is forgotten overnight");
            w.Vow(House.Thorn);w.Vow(House.Thorn);
            Assert.AreEqual(House.Thorn,w.side);
            w.Vow(House.Free);
            Assert.AreEqual(House.Thorn,w.side,"Too little renown");
            w.renown=Marches.BannerAt;w.spouse=3;w.lords[3].house=House.Thorn;
            w.Vow(House.Free);
            Assert.AreEqual(House.Thorn,w.side);
            w.Vow(House.Free);
            Assert.AreEqual(House.Free,w.side);
            Assert.IsFalse(w.Enemy(3),"A spouse never becomes an enemy");
            Assert.AreEqual(House.Free,w.lords[3].house);
        }

        [Test]
        public void CrimeAndMercenariesHaveLimits()
        {
            var w=Quiet();
            w.renown=50;w.places[0].stock=200;
            for(int i=0;i<200 && !w.Wanted(House.Tide);i++) w.Steal();
            Assert.IsTrue(w.Wanted(House.Tide));
            Assert.Less(w.renown,50);
            Assert.IsTrue(w.lords.Any(l=>l.house==House.Tide && l.favor<0));
            Assert.IsFalse(w.Welcome);
            int crowns=w.crowns,load=w.Load;
            w.Steal();w.Trade(1,true);w.Hire(0);
            Assert.AreEqual(crowns,w.crowns);
            Assert.AreEqual(load,w.Load,"Nobody steals or trades while wanted");
            w.PayFine();
            Assert.IsTrue(w.Welcome);

            w=Quiet();
            w.renown=400;
            int size=w.Size;
            for(int i=0;i<10;i++) w.Mercenary();
            Assert.AreEqual(size+3,w.Size,"Three are for hire in a town");
            for(int i=0;i<8;i++) w.Rest();
            Assert.Greater(w.swords[0],0,"Others arrive later");
        }

        [Test]
        public void SoldiersFollowAName()
        {
            var w=Quiet();
            w.places[0].stock=200;
            for(int i=0;i<60;i++) w.Hire(0);
            Assert.AreEqual(w.Limit,w.Size);
            Assert.Less(w.Limit,25);
            int before=w.Limit;
            w.craft[0]=2;
            Assert.Greater(w.Limit,before);
            w.renown=500;
            Assert.AreEqual(Marches.MostMen,w.Limit);
        }

        [Test]
        public void TheCompanyCanFightWithoutTheCaptain()
        {
            int won=0;
            for(int seed=0;seed<20;seed++)
            {
                var w=Quiet();
                w.wins=seed;w.troops=new Roster(24,8,3,1);
                int size=w.Size,wins=w.wins;
                Assert.AreEqual("good odds",w.Outlook(8));
                Assert.IsTrue(w.Send(Operation.Patrol));
                if(w.wins>wins) won++;
                Assert.LessOrEqual(w.Size,size);
                Assert.LessOrEqual(w.renown,4,"Less renown than a captain earns");
            }
            Assert.AreEqual(20,won);
            var few=Quiet();
            few.troops=new Roster(3,0);few.ambush=40;
            Assert.AreEqual("poor odds",few.Outlook(40));
            few.Send(Operation.Ambush);
            Assert.AreEqual(0,few.wins);
            Assert.AreEqual(0,few.ambush);
            var keep=Quiet(5);
            keep.peaceUntil=new[]{0,0,0};
            Assert.IsFalse(keep.Send(Operation.Claim),"Nobody storms a keep alone");
        }

        [Test]
        public void HousesUniteAgainstAStrongRuler()
        {
            var w=Quiet();
            foreach(int i in new[]{2,5,8}) w.places[i].owner=House.Tide;
            int cost=w.TruceCost(House.Ash);
            w.Rest();
            Assert.IsTrue(w.league);
            Assert.AreEqual(cost*2,w.TruceCost(House.Ash));
            Assert.IsFalse(w.AtWar(House.Thorn,House.Ash));
            foreach(int i in new[]{5,8}) w.places[i].owner=House.Ash;
            w.Rest();
            Assert.IsFalse(w.league);
            Assert.Greater(Marches.Banner(200),Marches.Banner(1));
        }

        [Test]
        public void EveryHouseHasAStory()
        {
            foreach(var (house,choice,ending) in new[]{(House.Thorn,0,6),(House.Thorn,1,7),(House.Ash,0,8),(House.Ash,1,9),(House.Free,0,4)})
            {
                var w=Quiet();
                w.side=house;w.saga=0;
                for(int step=0;step<10 && w.ending==0;step++)
                {
                    w.wins+=3;for(int i=0;i<6;i++) w.cargo[i]=9;
                    if(house==House.Free) for(int i=0;i<3;i++) w.lords[i].house=House.Free;
                    for(int i=0;i<Marches.Sites;i++) if(house!=House.Free || step<3 && i>8) w.places[i].owner=house;
                    // The chapel has to be searched in person.
                    if(w.Calls(5)) Assert.IsTrue(Reply(w,Marches.MarkBase+5,0),"The glass is on the altar");
                    int site=w.StorySite;
                    if(site<0) break;
                    int before=w.saga;
                    StringAssert.Contains(w.places[site].name,w.StoryGoal);
                    Assert.IsTrue(Reply(w,Notables.Of(site),w.saga==(house==House.Thorn?4:house==House.Ash?5:9)?choice:0));
                    if(w.ending==0) Assert.AreEqual(before+1,w.saga);
                }
                if(house==House.Free)
                {
                    foreach(int i in new[]{2,5,8}) w.places[i].owner=House.Free;
                    w.Finish(Operation.Patrol,true,1,0,new Roster(0,0));
                }
                Assert.AreEqual(ending,w.ending,house+" "+choice);
                Assert.IsTrue(w.finale);
                Assert.AreEqual(2,w.Epilogue.Length);
            }
        }
        // Choose a reply. Work offers come after the story, so the story is first.
        static bool Reply(Marches w,int who,int choice)
        {
            var speech=w.Converse(who);
            if(speech.Replies.Count<=choice) return false;
            speech.Replies[choice].act();
            return true;
        }

        [Test]
        public void CompanionsHaveStoriesAndCanRide()
        {
            for(int id=0;id<4;id++)
            {
                var w=Quiet();
                w.healer=w.scout=w.warden=w.sage=true;w.renown=40;
                w.cargo[4]=2;w.cargo[5]=1;w.cargo[0]=9;
                int who=Notables.Companion+id,level=w.heroes[id].level;
                Reply(w,who,0);
                Assert.AreEqual(1,w.bond[id]);
                Assert.IsTrue(w.Calls(id));
                Assert.AreEqual(1,w.explored[id],"The place is marked on the map");
                w.Seek(id);
                for(int i=0;i<400 && w.Marching;i++) w.March(1);
                Assert.AreEqual(Marches.MarkBase+id,w.greet);
                Assert.IsTrue(Reply(w,w.greet,0));
                Assert.AreEqual(2,w.bond[id]);
                Assert.IsFalse(w.Calls(id));
                Reply(w,who,0);
                Assert.AreEqual(3,w.bond[id]);
                Assert.AreEqual(level+1,w.heroes[id].level);
                Assert.IsNotEmpty(w.Converse(who).Line);
                w.pack.Clear();w.pack.Add(new Item(3,1,Grade.Fine));
                w.Use(0,id);
                Assert.IsTrue(w.heroes[id].rides);
                Assert.AreEqual(Breed.Courser,w.heroes[id].gear.breed);
                Assert.IsEmpty(w.pack,"A first horse hands nothing back");
            }
        }

        [Test]
        public void PlacesOnTheMapCanBeCleared()
        {
            var w=Quiet();
            w.troops=new Roster(30,10);
            w.Seek(1);
            for(int i=0;i<400 && w.Marching;i++) w.March(1);
            Assert.AreEqual(Marches.MarkBase+1,w.greet);
            Assert.IsTrue(Reply(w,w.greet,0));
            Assert.Greater(w.ambush,3);
            Assert.AreEqual(1,w.duty);
            Assert.IsTrue(w.Plan(Operation.Ambush,new BattlePlan()));
            w.Finish(Operation.Ambush,true,8,0,new Roster(0,0));
            Assert.AreEqual(2,w.explored[1]);
            Assert.AreEqual(-1,w.duty);
            Assert.IsEmpty(w.Converse(Marches.MarkBase+1).Replies);
        }

        [Test]
        public void TheGuideFollowsTheFirstSteps()
        {
            var w=Quiet();
            w.cargo[0]=4;
            Assert.AreEqual(1,w.GuideStep);
            w.Trade(0,true);
            Assert.AreEqual(2,w.GuideStep);
            // Later steps count whenever they are taken.
            w.Travel(9);
            w.places[9].stock=5;w.Hire(0);
            Assert.AreEqual(4,w.GuideStep);
            Assert.IsNotNull(w.Guide);
            w.unguided=true;
            Assert.IsNull(w.Guide);
            w.unguided=false;w.learned=Lesson.All;
            Assert.IsNull(w.Guide);
        }

        [Test]
        public void SavesFromTheOldMapGainTheNewVillages()
        {
            string file=Path.Combine(Application.temporaryCachePath,"briar-"+Guid.NewGuid()+".json");
            try
            {
                var w=new Marches{day=40,crowns=777};
                w.places[5].owner=House.Tide;w.fief[5]=true;w.standing[3]=7;w.shops[1]=w.shops[1];
                void Cut<T>(ref T[] a,int n)=>Array.Resize(ref a,n);
                Cut(ref w.places,9);Cut(ref w.standing,9);Cut(ref w.fief,9);Cut(ref w.grant,9);Cut(ref w.governor,9);
                Cut(ref w.works,9);Cut(ref w.rising,9);Cut(ref w.ready,9);Cut(ref w.shops,9);Cut(ref w.glut,54);
                Cut(ref w.marketDays,9);Cut(ref w.quotes,54);Cut(ref w.supplied,9);Cut(ref w.stores,54);Cut(ref w.processGoods,9);
                foreach(var l in w.lords) l.At=Vector2.zero;
                w.bands.Clear();
                Chronicle.Save(file,w);
                var loaded=Chronicle.Read(file);
                Assert.AreEqual(777,loaded.crowns);
                Assert.AreEqual(Marches.Sites,loaded.places.Length);
                Assert.AreEqual(Marches.Sites*Marches.Goods,loaded.stores.Length);
                Assert.AreEqual(Marches.Sites*Marches.Goods,loaded.quotes.Length);
                Assert.AreEqual("Hollin",loaded.places[14].name);
                Assert.AreEqual(House.Tide,loaded.places[5].owner);
                Assert.IsTrue(loaded.fief[5]);
                Assert.AreEqual(7,loaded.standing[3]);
                Assert.IsTrue(loaded.lords.All(l=>l.At==Marches.Map[l.at]),"Every army stands somewhere");
                Assert.IsNotEmpty(loaded.bands);
                Assert.IsNull(loaded.Guide,"Old campaigns need no guide");
                Assert.DoesNotThrow(()=>{for(int i=0;i<30;i++){loaded.foe=loaded.prisoner=-1;loaded.ambush=0;loaded.sortie=false;loaded.Travel(i%Marches.Sites);}});
            }
            finally{File.Delete(file);File.Delete(file+".bak");File.Delete(file+".tmp");}
        }

        [Test]
        public void MarchesSurviveSavingOnTheRoad()
        {
            string file=Path.Combine(Application.temporaryCachePath,"briar-"+Guid.NewGuid()+".json");
            try
            {
                var w=Quiet();
                w.MarchTo(new Vector2(-300,-30));w.March(9);
                w.bands.Add(new Band{At=new Vector2(10,10),men=12});
                Chronicle.Save(file,w);
                var loaded=Chronicle.Read(file);
                Assert.IsTrue(loaded.afield);
                Assert.AreEqual(w.Spot,loaded.Spot);
                Assert.AreEqual(1,loaded.bands.Count);
                Assert.IsFalse(loaded.Marching,"The company waits for new orders");
            }
            finally{File.Delete(file);File.Delete(file+".bak");File.Delete(file+".tmp");}
        }
    }
}
