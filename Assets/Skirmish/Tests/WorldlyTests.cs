using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        string folder;

        // No test may read or write the player's own saves and settings.
        [SetUp]
        public void IsolateSaves()
        {
            folder=Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid());
            Directory.CreateDirectory(folder);
            Chronicle.Folder=folder;
            // New campaigns draw their luck from here.
            Random.InitState(7);
            Options.Profile=Options.Player+"Test"+System.Diagnostics.Process.GetCurrentProcess().Id+".";
        }

        [TearDown]
        public void RestoreSaves()
        {
            Chronicle.Folder=null;
            Options.Forget();
            Options.Profile=Options.Player;
            Words.Choose(Options.Language);
            if(Directory.Exists(folder)) Directory.Delete(folder,true);
        }

        static void Press(string name)
        {
            var buttons=Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None);
            var target=buttons.FirstOrDefault(b=>b.name==name) ?? buttons.FirstOrDefault(b=>b.name.StartsWith(name));
            Assert.IsNotNull(target,"No button starts with "+name+". There are: "+string.Join(", ",buttons.Take(40).Select(b=>b.name)));
            target.onClick.Invoke();
        }

        IEnumerator Reload()
        {
            game.Restart();
            yield return null;
            yield return null;
            game=Object.FindFirstObjectByType<Skirmish>();
        }

        [UnityTest]
        public IEnumerator CustomSettingsReturnAfterABattle()
        {
            Press("Custom battle");
            game.Plan.goal=Goal.Siege;
            game.Plan.region=Region.Quarry;
            game.Plan.friends=new Roster(9,3,2,1);
            game.Plan.captain.weapon=Weapon.Maul;
            game.Plan.formation[1].rank=Rank.Wedge;
            game.SelectArt(Art.Rime);game.Plan.art=Art.Rime;
            yield return null;
            Press("Deploy");
            Assert.AreEqual(Phase.Fighting,game.State);
            yield return Reload();
            Assert.AreEqual(Goal.Rout,game.Plan.goal,"Quick play keeps the defaults");
            Press("Custom battle");
            Assert.AreEqual(Goal.Siege,game.Plan.goal);
            Assert.AreEqual(Region.Quarry,game.Plan.region);
            Assert.AreEqual(9,game.Plan.friends.foot);
            Assert.AreEqual(Weapon.Maul,game.Plan.captain.weapon);
            Assert.AreEqual(Rank.Wedge,game.Plan.formation[1].rank);
            Assert.AreEqual(Art.Rime,game.Spell);

            // Damaged or outdated files must never stop the game.
            string file=Path.Combine(folder,"Briarwatch-setup.json");
            File.WriteAllText(file,"{\"goal\":99,\"region\":-4,\"formation\":[],\"friends\":{\"foot\":9000}}");
            var plan=BattlePlan.Recall();
            Assert.AreEqual(Goal.Rout,plan.goal);
            Assert.AreEqual(4,plan.formation.Length);
            Assert.LessOrEqual(plan.friends.Total,BattlePlan.Most-1);
            File.WriteAllText(file,"not json");
            Assert.IsNull(BattlePlan.Recall());
        }

        [UnityTest]
        public IEnumerator CampaignCompanyDeploysAsDrilled()
        {
            game.ChooseSlot(1);
            var w=game.World;
            Assert.IsTrue(w.Issued(0,(int)CompanySetup.Standard()[0].weapon,0));
            Assert.IsFalse(w.Issued(0,(int)Weapon.Axe,0),"Unowned gear is not issued");
            w.formation[0].rank=Rank.Wedge;
            w.formation[0].order=Order.Hold;
            w.formation[0].lane=Lane.Left;
            w.drilled=true;
            game.SaveWorld();
            yield return Reload();
            game.ChooseSlot(1);
            Assert.IsTrue(game.World.drilled);
            game.Depart(Operation.Patrol);
            Assert.AreEqual(Rank.Wedge,game.Orders(Group.Foot).Shape);
            Assert.AreEqual(Order.Hold,game.Orders(Group.Foot).Order);
            var foot=game.Units.First(u=>u!=game.Player && u.Team==Company.Guard && u.Job==Role.Infantry);
            Assert.Less(foot.Position.x,game.Field.Center.x-3);
        }

        [UnityTest]
        public IEnumerator SettlementsCanBeWalkedAndLeft()
        {
            game.ChooseSlot(1);
            for(int site=0;site<Marches.Sites;site++)
            {
                game.World.here=site;game.World.places[site].owner=House.Tide;
                int day=game.World.day;
                game.Visit();
                Assert.AreEqual(Phase.Visiting,game.State);
                Assert.IsTrue(game.Folk.Any(p=>p.Person==Notables.Of(site)));
                Assert.IsTrue(game.Folk.Any(p=>p.Desk==Counter.Market));
                Assert.IsTrue(game.Folk.Any(p=>p.Desk==Counter.Recruits));
                var starts=game.Folk.Select(p=>p.Body.Position).ToArray();
                Tick(600);
                Assert.AreEqual(Phase.Visiting,game.State);
                Assert.IsTrue(game.Folk.Where((p,i)=>!p.Notable && Vector3.Distance(p.Body.Position,starts[i])>1).Any(),
                    "Nobody walks in "+game.World.Site.name);
                var indoors=game.World.Site.type==SiteType.Keep?Room.Hall:Room.Tavern;
                foreach(var room in new[]{Room.Street,indoors})
                {
                game.Enter(room);
                var start=game.Player.Position;
                foreach(var s in game.Spots.Where(s=>s.Place==room))
                    Assert.IsTrue(Reach(start,s.At),$"{s.Label} is out of reach in {game.World.Site.name}");
                foreach(var p in game.Folk.Where(p=>p.Notable && p.Place==room))
                {
                    Assert.IsTrue(Reach(start,p.Body.Position),$"{p.Name} is out of reach in {game.World.Site.name}");
                    game.Player.transform.position=p.Body.Position+Vector3.back*1.5f;
                    Physics.SyncTransforms();
                    Tick(1);
                    Assert.IsTrue(game.Near!=null || game.NearSpot!=null,p.Name);
                }
                }
                game.Enter(Room.Street);
                var other=game.Folk[0].Body;
                int health=other.Health;
                game.Controls.Attack=true;Tick(40);
                Assert.AreEqual(health,other.Health);
                Assert.AreEqual(day,game.World.day);
                yield return Reload();
                Assert.AreEqual(Phase.Ready,game.State);
                Assert.AreEqual(site,game.World.here,"Leaving returns to the same place");
            }
        }

        bool Reach(Vector3 at,Vector3 to)
        {
            var route=new UnityEngine.AI.NavMeshPath();
            for(int i=0;i<60;i++)
            {
                if(Vector3.Distance(at,to)<3) return true;
                at=game.Field.NextCorner(at,to,route);
            }
            return Vector3.Distance(at,to)<3;
        }

        [UnityTest]
        public IEnumerator ConversationsOpenFromTheStreet()
        {
            game.ChooseSlot(1);
            game.Visit();
            var ilyse=game.Folk.First(p=>p.Person==0);
            game.Player.transform.position=ilyse.Body.Position+Vector3.back*1.6f;
            Physics.SyncTransforms();
            game.Controls.Mount=true;
            Tick(1);
            yield return null;
            Assert.IsNotNull(GameObject.Find("Conversation"));
            Press("Give me a battle and see.");
            yield return null;
            Assert.AreEqual(1,game.World.chapter);
            Assert.AreEqual(1,Chronicle.Read(game.CampaignPath).chapter,"Choices are saved at once");
            Press("Farewell");
            yield return null;
            Assert.IsNull(GameObject.Find("Conversation"));
            Assert.AreEqual(Phase.Visiting,game.State);
            game.TogglePause();
            Assert.AreEqual(Phase.Paused,game.State);
            var held=game.Player.Position;
            game.Controls.Move=Vector2.down;Tick(30);
            Assert.AreEqual(held,game.Player.Position);
            game.TogglePause();
            Assert.AreEqual(Phase.Visiting,game.State);
            Tick(30);
            Assert.Greater(Vector3.Distance(held,game.Player.Position),.5f);
            game.Controls.Move=Vector2.zero;
        }

        [UnityTest]
        public IEnumerator LaddersCrossTheWall()
        {
            game.Plan.goal=Goal.Siege;
            game.Begin(false);
            var ladder=game.Field.Ladders[0];
            game.Player.transform.position=ladder.foot+Vector3.up*.04f;
            foreach(var u in game.Units)
                if(u!=game.Player && !u.Perched) u.transform.position=game.Field.Ground(game.Field.Point(15,-15));
            Physics.SyncTransforms();
            game.Controls.Mount=true;
            Tick(1);
            Assert.IsTrue(game.Player.Climbing);
            float top=0;
            for(int i=0;i<200;i++)
            {
                Tick(1);game.Player.Heal(200);
                top=Mathf.Max(top,game.Player.Position.y-ladder.foot.y);
            }
            Assert.Greater(top,Battlefield.WallTop-.1f);
            Assert.IsFalse(game.Player.Climbing);
            Assert.IsTrue(game.Field.Inside(game.Player.Position));
            Assert.Greater(game.Field.GateHP,0);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SiegeProbe()
        {
            if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-siegeProbe"))
                Assert.Ignore("Optional balance report. Pass -siegeProbe.");
            bool second=System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-second");
            foreach(var (name,goal,friends,enemies) in second?new[]{
                ("bare-medium",Goal.Siege,new Roster(12,5,2,1),new Roster(10,6,1,1)),
                ("bare-strong",Goal.Siege,new Roster(24,8,3,2),new Roster(10,6,1,1)),
                ("field-even",Goal.Rout,new Roster(12,5,2,1),new Roster(12,5,3,1)),
                ("field-bows",Goal.Rout,new Roster(12,5,2,1),new Roster(9,9,1,2)),
                ("field-riders",Goal.Rout,new Roster(12,5,2,1),new Roster(10,4,6,1)),
                ("field-large",Goal.Rout,new Roster(27,12,6,4),new Roster(28,12,6,4))}:new[]{
                ("small",Goal.Siege,new Roster(4,1),new Roster(4,2)),
                ("medium",Goal.Siege,new Roster(12,5,2,1),new Roster(10,6,1,1)),
                ("large",Goal.Siege,new Roster(24,12,6,4),new Roster(22,14,4,4)),
                ("hold-small",Goal.Hold,new Roster(4,3),new Roster(9,3,0,1)),
                ("hold-medium",Goal.Hold,new Roster(9,7,1,1),new Roster(17,7,2,2)),
                ("hold-even",Goal.Hold,new Roster(9,7,1,1),new Roster(10,6,1,1)),
                ("hold-large",Goal.Hold,new Roster(18,12,3,3),new Roster(30,12,4,4))})
            {
                yield return Reload();
                game.Plan.goal=goal;game.Plan.friends=friends;game.Plan.enemies=enemies;
                if(second) game.Plan.engines=Engines.None;
                game.Begin(false);
                var climbed=new System.Collections.Generic.HashSet<Fighter>();
                float gone=0,arrive=0;int soaked=0;
                string State()=>$"{game.Elapsed:0}s gate {game.Field.GateHP} guards {game.Count(Company.Guard)} raiders {game.Count(Company.Raider)} "+
                    $"perched {game.Units.Count(u=>u.Present && u.Perched)} fleeing {game.Units.Count(u=>u.Present && u.Brain!=null && u.Brain.Fleeing)} fled {game.Units.Count(u=>u.Alive && !u.Present)} climbed {climbed.Count} ram {(game.Ram==null?"none":(game.Field.Door.z-game.Ram.Position.z).ToString("0.0"))} {game.OpponentPlan}";
                for(int i=0;i<240 && game.Playing;i++)
                {
                    for(int k=0;k<60 && game.Playing;k++)
                    {
                        Tick(1);soaked+=game.Player.MaxHealth-game.Player.Health;game.Player.Heal(200);
                        foreach(var u in game.Units) if(u.Climbing) climbed.Add(u);
                    }
                    if(gone==0 && game.Field.GateHP==0) gone=game.Elapsed;
                    if(arrive==0 && game.Ram!=null && game.Ram.Arrived) arrive=game.Elapsed;
                    if(i%15==14) Debug.Log($"## {name} {State()}");
                }
                Debug.Log($"## {name} END {game.State} ram there {arrive:0}s gate down {gone:0}s / {State()} captain took {soaked} fled {game.Units.Count(u=>u.Alive && !u.Present && u.Team==Company.Raider)} hold {game.Units.Count(u=>u.Present && u.Team==Company.Guard && u.Brain!=null && u.Brain.Intent=="Contest")}");
            }
        }
    }

    public sealed class TaleTests
    {
        static bool Offers(Marches w,int who,string start)=>w.Converse(who).Replies.Any(r=>r.text.StartsWith(start));
        static void Say(Marches w,int who,string start)
        {
            var reply=w.Converse(who).Replies.FirstOrDefault(r=>r.text.StartsWith(start));
            Assert.IsNotNull(reply.act,$"{Notables.Name(who)} has no reply '{start}' in chapter {w.chapter}");
            reply.act();
        }

        [TestCase(1,"I will wear")]
        [TestCase(2,"Ring the bell")]
        [TestCase(3,"My work here")]
        public void StoryCanBeFinished(int ending,string choice)
        {
            var w=new Marches();
            Assert.AreEqual(0,w.StorySite);
            Say(w,0,"Give me a battle");
            Assert.IsFalse(Offers(w,0,"Who should I ask?"),"A victory is required");
            w.wins++;
            Say(w,0,"Who should I ask?");
            Say(w,6,"I have the time");
            Assert.IsFalse(Offers(w,6,"I have the time"));
            Say(w,1,"Tell me");
            Assert.AreEqual(3,w.chapter);
            Assert.IsFalse(Offers(w,2,"Here are three"));
            w.cargo[1]=3;
            Say(w,2,"Here are three");
            Assert.AreEqual(0,w.cargo[1]);
            Assert.IsFalse(Offers(w,0,"Then I will go"));
            w.places[5].owner=House.Tide;
            Say(w,0,"Then I will go");
            w.places[8].owner=House.Tide;
            Say(w,0,"What happens now?");
            Say(w,0,choice);
            Assert.AreEqual(ending,w.ending);
            Assert.AreEqual(7,w.chapter);
            Assert.IsTrue(w.finale);
            Assert.AreEqual(2,w.Epilogue.Length);
            Assert.AreEqual(-1,w.StorySite);
            Assert.DoesNotThrow(()=>w.Travel(1),"Play continues after the ending");
        }

        [Test]
        public void ContractsPayExpireAndChangeStanding()
        {
            var w=new Marches();
            for(int site=0;site<Marches.Sites;site++)
                for(w.day=1;w.day<40;w.day++)
                {
                    var c=w.Offer(site);
                    Assert.Greater(c.reward,0);
                    Assert.IsTrue(c.kind is Errand.Supply or Errand.Arms or Errand.Train or Errand.Scout || Marches.Linked(site,c.target));
                }
            w.day=1;
            int supplier=Enumerable.Range(0,9).First(i=>w.Offer(i).kind==Errand.Supply);
            int hunter=Enumerable.Range(0,9).First(i=>w.Offer(i).kind==Errand.Bounty);
            int crowns=w.crowns;
            Say(w,supplier,"Any work?");
            var job=w.contracts[0];
            w.cargo[job.item]=job.amount;
            Say(w,supplier,"Your ");
            Assert.AreEqual(crowns+job.reward,w.crowns);
            Assert.AreEqual(10,w.standing[supplier]);
            Assert.IsEmpty(w.contracts);

            Say(w,hunter,"Any work?");
            var bounty=w.contracts[0];
            Assert.IsFalse(Offers(w,hunter,"The fighting is done"));
            w.here=bounty.target;
            w.Finish(Operation.Patrol,true,3,0,w.troops);
            Say(w,hunter,"The fighting is done");
            Assert.IsEmpty(w.contracts);

            w.day=1;
            Say(w,supplier,"Any work?");
            int before=w.standing[supplier];
            w.cargo[0]=99;w.quietUntil=99;
            for(int i=0;i<10;i++) w.Travel(w.here);
            Assert.IsEmpty(w.contracts);
            Assert.AreEqual(before-6,w.standing[supplier]);
        }

        [Test]
        public void SavesFromBeforeTheStoryStillLoad()
        {
            string file=Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid()+".json");
            try
            {
                Chronicle.Save(file,new Marches{crowns=777});
                string json=File.ReadAllText(file);
                foreach(string field in new[]{"formation","drilled","warden","sage","chapter","mark","heard","ending","standing","contracts"})
                {
                    string cut=Regex.Replace(json,$",\\s*\"{field}\":\\s*(\\[[^\\]]*\\]|[^,}}\\]]+)","");
                    Assert.AreNotEqual(json,cut,field);
                    json=cut;
                }
                File.WriteAllText(file,json);
                var loaded=Chronicle.Read(file);
                Assert.AreEqual(777,loaded.crowns);
                Assert.AreEqual(4,loaded.formation.Length);
                Assert.AreEqual(Marches.Sites,loaded.standing.Length);
                Assert.IsNotEmpty(loaded.Converse(0).Replies);
            }
            finally { File.Delete(file);File.Delete(file+".bak");File.Delete(file+".tmp"); }
        }
    }
}
