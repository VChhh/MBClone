using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    // Rules that need no scene.
    public class GapTests
    {
        static Loadout Dress(Role role,House house,int tier,int index)
        {
            var gear=new Loadout();
            if(role==Role.Cavalry) gear.Choose(Calling.Lancer);
            if(role==Role.Mage) gear.Choose(Calling.Seer);
            gear.focus+=Loadout.RankFocus(house,tier);
            HouseArms.Issue(gear,role,house,tier,index);
            return gear;
        }

        [Test]
        public void EveryHouseArmsItsSoldiersLegally()
        {
            foreach(House house in System.Enum.GetValues(typeof(House)))
                foreach(var role in new[]{Role.Infantry,Role.Archer,Role.Cavalry,Role.Mage})
                    for(int tier=0;tier<3;tier++)
                        for(int i=0;i<12;i++)
                        {
                            var gear=Dress(role,house,tier,i);
                            string who=$"{house} {role} {tier} {i}";
                            Assert.IsTrue(gear.field.Valid,who);
                            int power=gear.MagicPower(role);
                            var worn=gear.field.Resolve(role,gear.weapon,power);
                            if(gear.field.casting)
                            {
                                Assert.AreEqual(gear.field.opening,worn.opening,who+" knows the first spell");
                                Assert.AreEqual(gear.field.reserve,worn.reserve,who+" knows the second spell");
                            }
                            if(role==Role.Archer) Assert.Greater(worn.Capacity(gear.ranged,gear.calling),0,who);
                            // A foot soldier who throws would stop short of the gate he has to storm.
                            if(role==Role.Infantry) Assert.AreEqual(0,worn.Capacity(gear.ranged,gear.calling),who);
                        }
        }

        [Test]
        public void HousesDifferInWhatTheyCarry()
        {
            int Count(House house,Role role,int tier,System.Func<Loadout,bool> has)=>Enumerable.Range(0,12).Count(i=>has(Dress(role,house,tier,i)));
            Assert.AreEqual(6,Count(House.Tide,Role.Archer,1,g=>g.ranged==Launcher.Crossbow));
            Assert.AreEqual(4,Count(House.Thorn,Role.Archer,0,g=>g.ranged==Launcher.Javelin));
            Assert.AreEqual(9,Count(House.Thorn,Role.Cavalry,1,g=>g.field.Count(Carry.Launcher)>0));
            Assert.AreEqual(0,Count(House.Tide,Role.Cavalry,2,g=>g.field.Count(Carry.Launcher)>0));
            Assert.AreEqual(4,Count(House.Ash,Role.Infantry,0,g=>g.weapon==Weapon.Maul));
            Assert.AreEqual(12,Count(House.Ash,Role.Mage,1,g=>g.field.opening==Art.Starbolt));
            Assert.AreEqual(12,Count(House.Ash,Role.Infantry,2,g=>g.field.casting));
            Assert.AreEqual(0,Count(House.Tide,Role.Infantry,2,g=>g.field.casting));
        }
    }

    public class TownSiegeTests
    {
        [Test]
        public void TownsAreBesiegedAndVillagesAreNot()
        {
            var w=new Marches{here=4};
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Claim,plan));
            Assert.AreEqual(Goal.Siege,plan.goal);
            Assert.IsTrue(plan.town);
            Assert.IsFalse(plan.ballista,"A town without strong walls has no engine");
            Assert.AreEqual(Engines.None,plan.engines);
            Assert.IsFalse(w.CanSend(Operation.Claim));
            w.Encamp();
            Assert.IsTrue(w.Besieging);
            w.cargo[3]=3;w.Make(Engines.Tower);
            Assert.AreEqual(0,w.making,"A tower takes four loads");
            w.cargo[3]=4;w.cargo[0]=20;w.Make(Engines.Tower);
            Assert.AreEqual((int)Engines.Tower,w.making);
            Assert.AreEqual(0,w.cargo[3]);
            for(int i=0;i<4;i++){w.quietUntil=99;w.sortie=false;w.foe=-1;w.Rest();}
            Assert.AreEqual(Engines.Tower,w.engines);
            w.sortie=false;w.foe=-1;
            Assert.IsTrue(w.Plan(Operation.Claim,plan));
            Assert.AreEqual(Engines.Tower,plan.engines);

            var village=new Marches{here=3};
            Assert.IsTrue(village.Plan(Operation.Claim,plan));
            Assert.AreEqual(Goal.Control,plan.goal);
            Assert.IsFalse(plan.town);
            village.Encamp();
            Assert.IsFalse(village.Besieging);
            Assert.IsTrue(new Marches{here=5}.Plan(Operation.Claim,plan));
            Assert.IsTrue(plan.ballista,"Keeps have an engine of their own");
        }
    }

    public sealed class RetinueTests
    {
        static Marches Rich()=>new Marches{crowns=5000,renown=200,healer=true,scout=true,warden=true,sage=true,quietUntil=999,marshal=true};
        static void Quiet(Marches w){w.foe=-1;w.ambush=0;w.sortie=false;w.prisoner=-1;w.cargo[0]=20;w.crowns=Mathf.Max(w.crowns,900);}

        [Test]
        public void SoldiersCanBeStationedAndTakenBack()
        {
            var w=Rich();
            foreach(var l in w.lords) l.held=99;
            w.troops=new Roster(12,4);w.troops.veterans[0]=3;
            int wages=w.Wages,defenders=w.Defenders(0);
            w.Station(0,1,2);
            Assert.AreEqual(10,w.troops.foot);Assert.AreEqual(1,w.troops.veterans[0]);
            Assert.AreEqual(2,w.posted[0].veterans[0]);
            Assert.AreEqual(defenders+2,w.Defenders(0));
            w.Station(0,0,6);
            Assert.Less(w.Wages,wages,"Garrisons draw half pay");
            w.Station(0,1,-5);
            Assert.AreEqual(3,w.troops.veterans[0],"Only what is there comes back");
            Assert.AreEqual(6,w.posted[0].Total);

            // They fight for the place, and their losses are theirs.
            var plan=new BattlePlan();
            w.places[0].troops=2;
            Assert.IsTrue(w.Plan(Operation.Guard,plan));
            Assert.AreEqual(w.troops.Total+6+1,plan.friends.Total);
            int mine=w.troops.Total;
            w.Finish(Operation.Guard,true,0,0,new Roster(plan.friends.foot,0));
            Assert.AreEqual(0,w.posted[0].foot,"Everyone on foot fell");
            Assert.AreEqual(mine-6,w.troops.Total);

            // A vassal without a fief has no say over garrisons.
            var vassal=new Marches();
            vassal.Station(0,0,2);
            Assert.AreEqual(0,vassal.posted[0].Total);

            // Land that changes hands takes its garrison with it.
            w=Rich();w.troops=new Roster(12,4);w.here=1;w.Station(0,0,4);w.here=0;
            w.places[1].owner=House.Thorn;Quiet(w);w.Rest();
            Assert.AreEqual(0,w.posted[1].Total);
        }

        [Test]
        public void CompanionsLeadPartiesOfTheirOwn()
        {
            var w=Rich();
            w.troops=new Roster(16,6);
            w.Entrust(2);
            var p=w.Leads(2);
            Assert.AreEqual(4,p.men.Total);
            Assert.AreEqual(18,w.troops.Total);
            Assert.IsFalse(w.Fit(2));
            w.Appoint(0);Assert.AreNotEqual(2,w.governor[0],"One job at a time");
            w.Assign(2,0,0,8);
            Assert.AreEqual(12,p.men.Total);

            // It hunts raiders by itself and sends what it finds.
            w.bands.Clear();w.bands.Add(new Band{At=Marches.Map[0]+new Vector2(60,-30),tx=Marches.Map[0].x+60,ty=Marches.Map[0].y-30,men=5,calm=99});
            foreach(var l in w.lords) if(l.house!=House.Tide) l.held=99;
            w.Direct(2,Duty.Hunt,0);
            for(int i=0;i<6 && !w.news.Any(n=>n.Contains("Bram beat"));i++){Quiet(w);w.Rest();}
            Assert.IsTrue(w.news.Any(n=>n.Contains("Bram beat")),string.Join("\n",w.news));

            // Nearby it joins the captain's battles.
            w.Direct(2,Duty.Escort,0);
            for(int i=0;i<4 && !w.Beside(p);i++){Quiet(w);w.Rest();}
            Assert.IsTrue(w.Beside(p));
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreEqual(w.troops.Total+p.men.Total,plan.friends.Total);
            Assert.IsTrue(plan.heroes.Any(h=>h.id==2));

            // An army it cannot beat scatters it.
            string file=System.IO.Path.Combine(Application.temporaryCachePath,"briar-"+System.Guid.NewGuid()+".json");
            try{Chronicle.Save(file,w);w=Chronicle.Read(file);} finally{System.IO.File.Delete(file);}
            p=w.Leads(2);
            Assert.AreEqual(Duty.Escort,p.duty);
            int men=w.troops.Total;
            w.Direct(2,Duty.Guard,8);p.At=Marches.Map[8];
            w.lords[6].held=0;w.lords[6].men=45;w.lords[6].at=8;w.lords[6].At=Marches.Map[8];
            Quiet(w);w.Rest();
            Assert.IsNull(w.Leads(2));
            Assert.Greater(w.heroes[2].rest,0);
            Assert.GreaterOrEqual(w.troops.Total,men);

            w=Rich();w.troops=new Roster(16,6);
            w.Entrust(0);w.Recall(0);
            Assert.IsEmpty(w.parties);
            Assert.AreEqual(22,w.troops.Total);
            Assert.IsTrue(w.Fit(0));
        }

        [Test]
        public void CaravansFollowTheRouteThePlayerChose()
        {
            var w=Rich();
            w.peaceUntil=new[]{0,99,99};
            w.Outfit();
            var c=w.convoys[0];
            Assert.AreEqual(0,c.from);Assert.AreEqual(4,c.goal);
            for(int i=0;i<Marches.Sites && c.goal!=9;i++) w.Route(0,true);
            Assert.AreEqual(9,c.goal);
            w.Escort(0);
            Assert.AreEqual(1,c.lead);
            Assert.IsFalse(w.Fit(0));
            var seen=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<8;i++){Quiet(w);w.Rest();if(w.convoys.Count>0) seen.Add(w.convoys[0].at);}
            CollectionAssert.AreEquivalent(new[]{0,9},seen);
            Assert.IsTrue(w.news.Any(n=>n.Contains("caravan reached Eelbank")));
            w.Disband(0);
            Assert.IsTrue(w.Fit(0));
        }
    }

    public sealed class NobleTests
    {
        static Marches Rover(){var w=new Marches{unsworn=true,quietUntil=999};w.Begin(3);return w;}
        static void Quiet(Marches w){w.foe=-1;w.ambush=0;w.sortie=false;w.prisoner=-1;w.cargo[0]=20;w.crowns=Mathf.Max(w.crowns,900);}
        static void Say(Marches w,int who,string start)
        {
            var reply=w.Converse(who).Replies.FirstOrDefault(r=>r.text.StartsWith(start));
            Assert.IsNotNull(reply.act,"No reply "+start);
            reply.act();
        }

        [Test]
        public void IndependentCaptainsHaveNoWarsOfTheirOwn()
        {
            var w=Rover();
            Assert.AreEqual(House.Free,w.side);
            Assert.IsFalse(w.Ruler);
            foreach(var h in new[]{House.Tide,House.Thorn,House.Ash}) Assert.IsFalse(w.Hostile(h),h+" has no quarrel yet");
            StringAssert.Contains("name for yourself",w.StoryGoal);
            var plan=new BattlePlan();
            w.here=5;
            Assert.IsFalse(w.Plan(Operation.Claim,plan),"Nobody to take land for");
            w.Encamp();Assert.IsFalse(w.Besieging);
            Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreNotEqual(House.Thorn,plan.opposing,"Raiders do not wear the colors of the place they rob");
            w.renown=70;w.Govern();Assert.IsFalse(w.marshal);
            // Robbing someone makes an enemy of one house.
            w.lords[3].at=5;w.lords[3].At=w.Spot;
            Say(w,Marches.LordBase+3,"Your purse");
            Assert.AreEqual(3,w.foe);
            Assert.IsTrue(w.Hostile(House.Thorn));Assert.IsFalse(w.Hostile(House.Ash));
        }

        [Test]
        public void ContractsPayAndMakeEnemies()
        {
            var w=Rover();
            w.here=0;w.lords[0].at=0;w.lords[0].At=w.Spot;
            int crowns=w.crowns;
            Say(w,Marches.LordBase,"Does your house");
            Assert.IsTrue(w.Hired);Assert.AreEqual(House.Tide,w.Employer);
            Assert.AreEqual(crowns+40,w.crowns);
            Assert.IsTrue(w.Hostile(House.Thorn));Assert.IsFalse(w.Hostile(House.Tide));
            Assert.Greater(w.Income,0);
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Guard,plan),"The employer's land can be defended");
            Assert.AreNotEqual(House.Tide,plan.opposing);
            foreach(var l in w.lords) l.held=99;
            w.here=5;w.Encamp();Assert.IsTrue(w.Besieging);
            Assert.IsTrue(w.Plan(Operation.Claim,plan));
            w.Finish(Operation.Claim,true,4,0,new Roster(0,0));
            Assert.AreEqual(House.Tide,w.places[5].owner,"Land goes to the house that pays");
            Assert.AreEqual(0,w.Fiefs);
            for(int i=0;i<Marches.Tenure+2 && w.Hired;i++){Quiet(w);w.Rest();}
            Assert.IsFalse(w.Hired);
            Assert.IsFalse(w.Hostile(House.Thorn),"The war ends with the contract");

            // Fighting for a house against its enemies pays by the head.
            var plain=new Marches{foe=3,quietUntil=999};var paid=Rover();
            paid.HireOut(House.Tide);paid.foe=3;plain.crowns=paid.crowns=500;
            foreach(var x in new[]{plain,paid}){x.lords[3].at=x.here;x.lords[3].men=9;x.lords[3].At=x.Spot;Assert.IsTrue(x.Plan(Operation.Sally,plan),x.message);}
            StringAssert.Contains("house",House.Tide+" house");
            int before=paid.crowns;
            paid.Finish(Operation.Meet,true,6,0,new Roster(0,0));
            Assert.GreaterOrEqual(paid.crowns-before,55+60+6*Marches.PerHead-paid.Wages);
        }

        [Test]
        public void RoversCanSwearOrRaiseABanner()
        {
            var w=Rover();
            w.here=0;w.renown=Marches.EnlistAt-1;
            Assert.IsFalse(w.CanSwear(House.Tide));
            w.renown=Marches.EnlistAt;
            w.Vow(House.Tide);Assert.IsTrue(w.unsworn,"Asked twice");
            w.Vow(House.Tide);
            Assert.AreEqual(House.Tide,w.side);Assert.IsFalse(w.unsworn);
            Assert.AreEqual(0,w.chapter);
            StringAssert.Contains("Ilyse",w.StoryGoal);
            Assert.IsTrue(w.Hostile(House.Thorn));

            w=Rover();w.renown=Marches.BannerAt;
            w.Vow(House.Free);w.Vow(House.Free);
            Assert.IsFalse(w.unsworn);Assert.IsTrue(w.Ruler);
            for(int i=0;i<8;i++){Quiet(w);w.Rest();}
            Assert.IsTrue(w.Hostile(House.Ash),"A banner of one's own is a claim");

            // And a sworn captain can leave.
            w=new Marches();w.fief[1]=true;
            w.Part();Assert.IsFalse(w.unsworn);w.Part();
            Assert.IsTrue(w.unsworn);Assert.AreEqual(0,w.Fiefs);
            Assert.AreEqual(House.Tide,w.places[1].owner);
            Assert.IsFalse(w.Hostile(House.Tide));
        }

        [Test]
        public void LordsHaveTempers()
        {
            Assert.AreEqual(4,Enumerable.Range(0,9).Select(Marches.NatureOf).Distinct().Count());
            var w=new Marches();
            w.cargo[2]=5;
            int kind=2,proud=0;
            foreach(int id in new[]{kind,proud}){w.lords[id].at=0;w.lords[id].At=w.Spot;Say(w,Marches.LordBase+id,"A gift of silk");}
            Assert.AreEqual(8,w.lords[kind].favor);Assert.AreEqual(4,w.lords[proud].favor);
            // Freeing a prisoner pleases the kind.
            w.prisoner=5;w.Released();
            Assert.AreEqual(10,w.lords[kind].favor);Assert.AreEqual(4,w.lords[proud].favor);
            // A bold lord attacks where others hold back.
            foreach(var (lord,attacks) in new[]{(5,true),(3,false)})
            {
                w=new Marches{troops=new Roster(19,0),quietUntil=0};
                foreach(var l in w.lords) l.held=99;
                var foe=w.lords[lord];
                foe.held=0;foe.men=12;foe.at=0;foe.At=w.Spot;
                w.MarchTo(new Vector2(-440,230));w.March(.5f);
                Assert.AreEqual(attacks,w.foe==lord,Marches.NatureOf(lord)+" lord");
            }
        }

        [Test]
        public void CapturedLordsCanBeKept()
        {
            var w=new Marches{marshal=true,prisoner=3,quietUntil=999};
            w.lords[3].held=7;w.lords[3].men=0;
            w.Keep();
            Assert.AreEqual(-1,w.prisoner);
            Assert.AreEqual(1,w.lords[3].cell);
            w.Jail(3);Assert.AreEqual(2,w.lords[3].cell,"Locked up in Saltmere");
            int value=w.KeptValue(3);
            int days=0;
            for(;days<12 && w.lords[3].cell>0;days++){Quiet(w);w.Rest();}
            Assert.Greater(days,7,"Longer than any lord is held otherwise");
            Assert.AreEqual(days,w.lords[3].kept);
            Assert.Greater(w.KeptValue(3),value);
            int crowns=w.crowns;value=w.KeptValue(3);
            w.SellLord(3);
            Assert.AreEqual(crowns+value,w.crowns);Assert.AreEqual(0,w.lords[3].cell);
            // Once home, the war may catch the same lord again.
            int home=0;
            for(;home<8 && w.lords[3].held>0;home++){Quiet(w);w.Rest();}
            Assert.Less(home,8);

            // A town that falls lets its prisoners out.
            w.prisoner=4;w.lords[4].held=7;w.Keep();w.here=2;w.Jail(4);w.here=0;
            Assert.AreEqual(4,w.lords[4].cell);
            w.places[2].owner=House.Ash;Quiet(w);w.Rest();
            Assert.AreEqual(0,w.lords[4].cell);
        }

        [Test]
        public void HousesAskForPeace()
        {
            var w=new Marches{quietUntil=999,day=12,crowns=2000};
            foreach(var l in w.lords) if(l.house==House.Thorn){l.men=0;l.held=60;}
            for(int i=0;i<60 && w.offer!=(int)House.Thorn;i++){Quiet(w);if(w.offer>=0) w.Refuse();w.Rest();}
            Assert.AreEqual((int)House.Thorn,w.offer,"A beaten house wants peace");
            Assert.IsTrue(w.offerCrowns>0 || w.offerDaily>0 || w.offerSite>=0 && w.places[w.offerSite].owner==House.Thorn,"and pays for it: "+w.OfferTitle);
            int crowns=w.crowns,paid=w.offerCrowns;
            w.prisoner=3;w.Keep();
            w.Accept();
            Assert.AreEqual(crowns+paid,w.crowns);
            Assert.IsFalse(w.Hostile(House.Thorn));
            Assert.AreEqual(0,w.lords[3].cell,"Prisoners go home");
            Assert.AreEqual(w.day+Marches.Peace,w.peaceUntil[(int)House.Thorn]);

            // A house that is winning asks for tribute.
            w=new Marches{quietUntil=999,day=12};
            foreach(var l in w.lords){if(l.house==House.Ash) l.men=48;else {l.men=0;l.held=60;}}
            for(int i=0;i<80 && w.offer!=(int)House.Ash;i++){Quiet(w);if(w.offer>=0) w.Refuse();foreach(var l in w.lords) if(l.house==House.Ash){l.men=48;l.held=0;}w.Rest();}
            Assert.AreEqual((int)House.Ash,w.offer);
            Assert.LessOrEqual(w.offerCrowns,0);
        }
    }

    public sealed class RoadTests
    {
        static void Quiet(Marches w){w.foe=-1;w.ambush=0;w.sortie=false;w.prisoner=-1;w.cargo[0]=20;w.crowns=Mathf.Max(w.crowns,900);}

        [Test]
        public void VillagersAndTradersUseTheRoads()
        {
            var w=new Marches{quietUntil=999};
            var kinds=new System.Collections.Generic.HashSet<bool>();
            int arrived=0;
            for(int i=0;i<40;i++)
            {
                Quiet(w);w.bands.Clear();
                foreach(var l in w.lords) l.held=99;
                w.pacts=new[]{w.day+9,w.day+9,w.day+9};w.peaceUntil=new[]{w.day+9,w.day+9,w.day+9};
                var before=w.travelers.Select(t=>t.id).ToArray();
                w.Rest();
                foreach(var t in w.travelers) kinds.Add(t.trader);
                arrived+=before.Count(id=>w.Folk(id)==null);
                Assert.LessOrEqual(w.travelers.Count,Marches.MostTravelers);
            }
            Assert.AreEqual(2,kinds.Count,"Both villagers and traders travel");
            Assert.Greater(arrived,10);
            Assert.IsFalse(w.news.Any(n=>n.Contains("robbed")),"Nobody robs them without raiders");

            // Meet some, buy from them and rob them.
            w=new Marches{quietUntil=999,crowns=900};w.bands.Clear();
            w.travelers.Add(new Traveler{id=7,from=1,to=0,next=0,house=House.Tide,item=1,load=2,At=Marches.Map[0]+new Vector2(20,-60)});
            w.travelers.Add(new Traveler{id=8,from=3,to=4,next=4,house=House.Thorn,item=2,load=4,trader=true,At=Marches.Map[0]+new Vector2(60,-30)});
            w.Hail(7);
            for(int i=0;i<40 && w.greet<0;i++) w.March(.5f);
            Assert.AreEqual(Marches.RoadBase+7,w.greet);
            int iron=w.cargo[1];
            w.Converse(w.greet).Replies.First(r=>r.text.StartsWith("Sell me")).act();
            Assert.AreEqual(iron+1,w.cargo[1]);
            Assert.IsFalse(w.Converse(w.greet).Replies.Any(r=>r.text.StartsWith("Leave the cart")),"Not one's own people");
            int crowns=w.crowns;
            w.Converse(Marches.RoadBase+8).Replies.First(r=>r.text.StartsWith("Leave the cart")).act();
            Assert.AreEqual(crowns+80,w.crowns);
            Assert.AreEqual(0,w.bounty[(int)House.Thorn],"War is war");
            Assert.IsNull(w.Folk(8));

            // Raiders do it too.
            w.travelers.Clear();
            w.travelers.Add(new Traveler{id=9,from=1,to=0,next=0,house=House.Tide,item=1,load=2,At=Vector2.Lerp(Marches.Map[1],Marches.Map[0],.5f)});
            w.bands.Clear();w.bands.Add(new Band{At=Vector2.Lerp(Marches.Map[1],Marches.Map[0],.5f)+new Vector2(3,0),tx=-470,ty=80,men=6});
            w.afield=false;w.here=0;Quiet(w);w.Rest();
            Assert.IsTrue(w.news.Any(n=>n.Contains("robbed villagers from Clover")));
        }

        [Test]
        public void ChasesCanStartFromASettlement()
        {
            var w=new Marches{quietUntil=999};
            w.bands.Clear();w.bands.Add(new Band{At=Marches.Map[0]+new Vector2(70,-20),tx=Marches.Map[0].x+70,ty=Marches.Map[0].y-20,men=4,calm=99});
            w.Hunt(0);
            for(int i=0;i<40 && w.ambush==0;i++) w.March(.5f);
            Assert.AreEqual(4,w.ambush,w.message);
            Assert.IsTrue(w.hunted);
        }

        [Test]
        public void LordsBurnVillages()
        {
            int burned=0,taken=0;
            for(int seed=0;seed<12;seed++)
            {
                var w=new Marches{fate=seed*31,quietUntil=999};
                w.bands.Clear();
                foreach(var l in w.lords) if(l.house!=House.Thorn) l.held=99;
                for(int i=0;i<25;i++)
                {
                    Quiet(w);w.Rest();
                    for(int s=0;s<Marches.Sites;s++) if(w.burned[s]==w.day+Marches.BurnDays)
                    {
                        burned++;
                        Assert.AreEqual(SiteType.Village,w.places[s].type);
                        Assert.AreEqual(0,w.Yield(s),"Nothing to tax");
                        Assert.IsTrue(w.news.Any(n=>n.Contains("burned "+w.places[s].name)));
                    }
                    taken+=w.news.Count(n=>n.StartsWith($"Day {w.day} ") && n.Contains("took"));
                }
            }
            Assert.Greater(burned,4);
            Assert.Greater(taken,4,"They still take land as well");

            // The player's own raids leave the same mark, and it fades.
            var p=new Marches{here=3,quietUntil=999};
            p.places[3].troops=2;foreach(var l in p.lords) l.held=99;
            Assert.IsTrue(p.Plan(Operation.Raid,new BattlePlan()));
            p.Finish(Operation.Raid,true,3,0,new Roster(0,0));
            Assert.IsTrue(p.Burned(3));
            for(int i=0;i<Marches.BurnDays;i++){Quiet(p);p.Rest();}
            Assert.IsFalse(p.Burned(3));
        }
    }

    // Food, weapon parts and orders for arms.
    public class WorkshopTests
    {
        [Test]
        public void AVariedTableLiftsMorale()
        {
            var w=new Marches{morale=40,quietUntil=999};
            Assert.AreEqual(0,w.Variety);
            w.cargo[(int)TradeGood.Fish]=3;w.cargo[(int)TradeGood.Cheese]=1;w.cargo[(int)TradeGood.Wine]=5;
            Assert.AreEqual(2,w.Variety);
            Assert.AreEqual(10,w.Food,"Wine is not food");
            w.Rest();
            Assert.AreEqual(46,w.morale);
            Assert.AreEqual(5,w.cargo[0],"The largest store goes first");
            w.cargo=new int[Marches.Goods];w.cargo[(int)TradeGood.Meat]=1;
            w.Rest();
            Assert.AreEqual(0,w.Food);
            w.Rest();
            Assert.Less(w.morale,46);
            foreach(int item in new[]{6,7,8})
                Assert.AreEqual(3,Enumerable.Range(0,Marches.Sites).Count(i=>Marches.Exports(i,w.places[i].type,item)));
        }

        [Test]
        public void OldSavesKeepTheirPricesUnderNewGoods()
        {
            string file=System.IO.Path.Combine(Application.temporaryCachePath,"briar-goods.json");
            try
            {
                var w=new Marches{day=9};
                w.marketDays[4]=3;
                w.glut=new int[Marches.Sites*6];w.quotes=new int[Marches.Sites*6];w.stores=new int[Marches.Sites*6];
                for(int i=0;i<6;i++) w.quotes[4*6+i]=20+i;
                w.glut[4*6+5]=7;w.cargo=new[]{6,0,0,0,0,2};
                Chronicle.Save(file,w);w=Chronicle.Read(file);
                Assert.AreEqual(25,w.Quote(4,5));
                Assert.AreEqual(Marches.Worth(7),w.Quote(4,7));
                Assert.AreEqual(7,w.glut[4*Marches.Goods+5]);
                Assert.AreEqual(Marches.Goods,w.cargo.Length);
                Assert.AreEqual(2,w.cargo[5]);
            }
            finally{System.IO.File.Delete(file);}
        }

        [Test]
        public void SmithsFitSpecialParts()
        {
            var w=new Marches{crowns=500};
            w.cargo[1]=3;w.cargo[3]=3;
            w.Forge(Weapon.Axe,false,1,2);
            var made=w.pack.Single();
            Assert.AreEqual("Plain Long Weighted Axe",made.Name);
            Assert.AreEqual(1,w.cargo[1]);Assert.AreEqual(0,w.cargo[3]);
            w.Use(0);
            Assert.AreEqual(1,w.gear.blade);Assert.AreEqual(2,w.gear.grip);
            w.Equip(0,(int)Weapon.Sword);
            Assert.AreEqual(0,w.gear.blade);
            Assert.AreEqual("Plain Long Weighted Axe",w.pack.Single().Name,"Special work is never lost");

            var tool=ScriptableObject.CreateInstance<Armory>().weapons[(int)Weapon.Axe];
            var plain=tool;
            Parts.Fit(ref tool,1,0);
            Assert.Greater(tool.length,plain.length);Assert.Less(tool.light,plain.light);Assert.Greater(tool.recovery,plain.recovery);
            tool=plain;Parts.Fit(ref tool,2,1);
            Assert.Greater(tool.light,plain.light);
            tool=plain;Parts.Fit(ref tool,0,0);
            Assert.AreEqual(plain,tool);
            Assert.IsFalse(new Item(2,0,Grade.Plain,1).Valid);
        }

        [Test]
        public void GarrisonsOrderArms()
        {
            var w=new Marches();
            int site=-1;
            for(w.day=1;w.day<60 && site<0;w.day++)
                for(int i=0;i<Marches.Sites && site<0;i++) if(w.Offer(i).kind==Errand.Arms){site=i;w.day--;}
            Assert.GreaterOrEqual(site,0);
            Assert.AreNotEqual(SiteType.Village,w.places[site].type);
            var order=w.Offer(site);
            w.contracts.Add(order);w.here=site;w.places[site].owner=House.Tide;
            StringAssert.Contains("(0 held)",w.Describe(order));
            w.pack.Add(new Item(0,order.item,Grade.Worn));
            w.pack.Add(new Item(0,order.item,Grade.Master));
            for(int i=0;i<order.amount;i++) w.pack.Add(new Item(0,order.item,Grade.Plain));
            Assert.AreEqual(order.amount+1,w.Fitting(order));
            int crowns=w.crowns;
            w.Converse(Notables.Of(site)).Replies.First(r=>r.text.Contains("as agreed")).act();
            Assert.AreEqual(crowns+order.reward,w.crowns);
            Assert.AreEqual(2,w.pack.Count);
            Assert.IsTrue(w.pack.Any(i=>i.grade==Grade.Master),"They take the cheapest");
            Assert.IsEmpty(w.contracts);
        }
    }

    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator DivisionsSplitAndRejoin()
        {
            game.Plan.friends=new Roster(9,4);game.Plan.enemies=new Roster(6,0);
            game.Begin(false);
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            game.Split(Group.Foot);
            Assert.AreEqual(Group.Vanguard,game.Selected);
            Assert.AreEqual(5,game.Strength(Group.Foot));
            Assert.AreEqual(4,game.Strength(Group.Vanguard));
            Assert.AreEqual(Order.Hold,game.Orders(Group.Vanguard).Order);
            game.Split(Group.Bows);
            Assert.AreEqual(Group.Reserve,game.Selected);
            game.Split(Group.Foot);
            Assert.AreEqual(5,game.Strength(Group.Foot),"Only two detachments");
            var far=game.Field.Point(18,-10);
            game.Issue(Group.Vanguard,Order.Hold,far);
            foreach(var u in game.Units) if(u.Team==Company.Raider) u.Stun(60);
            for(int i=0;i<10;i++) Tick(60);
            float Away(Group g)=>game.Units.Where(u=>u!=game.Player && u.Present && u.Team==Company.Guard && u.Under==g).Average(u=>Vector3.Distance(u.Position,far));
            Assert.Less(Away(Group.Vanguard)+6,Away(Group.Foot),"Each part follows its own orders");
            game.Split(Group.Vanguard);
            Assert.AreEqual(9,game.Strength(Group.Foot));
            Assert.AreEqual(Group.All,game.Selected);
            game.Controls.GroupNext=true;Tick(1);game.Controls.ClearPresses();
            Assert.AreEqual(Group.Foot,game.Selected);
            yield return null;
        }

    }

    // Tournaments, loot and what a battle leaves behind.
    public class AftermathTests
    {
        [Test]
        public void BetsPayByFame()
        {
            var w=new Marches{day=1,crowns=60};
            Assert.IsTrue(w.Tournament);
            w.Bet();w.Bet();
            Assert.AreEqual(50,w.wager);
            w.Bet();
            Assert.AreEqual(0,w.wager,"A bet must be covered");
            w.Bet();
            Assert.AreEqual(4,w.Payout);
            int due=w.Income-w.Wages;
            w.Finish(Operation.Bout,true,3,0,new Roster(0,0));
            Assert.AreEqual(60+75+75+due,w.crowns);
            Assert.AreEqual(0,w.wager);
            StringAssert.Contains("Your bet paid 100",w.message);
            Assert.AreEqual(Grade.Master,w.pack.Single().grade);

            var loser=new Marches{day=1,crowns=60};
            loser.Bet();
            due=loser.Income-loser.Wages;
            loser.Finish(Operation.Bout,false,1,0,new Roster(0,0));
            Assert.AreEqual(60+due,loser.crowns);
            StringAssert.Contains("is lost",loser.message);
            Assert.AreEqual(4,new Marches{renown=29}.Payout);
            Assert.AreEqual(2,new Marches{renown=80}.Payout);
        }

        [Test]
        public void EventsChangeAndTheRiderIsLentALance()
        {
            var seen=new System.Collections.Generic.HashSet<Lists>();
            for(int day=1;day<12;day++)
            {
                var w=new Marches{day=day};
                if(!w.Tournament) continue;
                seen.Add(w.Event);
                var plan=new BattlePlan();
                Assert.IsTrue(w.Plan(Operation.Bout,plan));
                Assert.AreEqual(w.Event,plan.lists);
                if(w.Event!=Lists.Mounted) continue;
                Assert.AreEqual(Weapon.Pike,plan.captain.weapon);
                Assert.AreEqual(Weapon.Sword,w.gear.weapon,"Only lent");
            }
            Assert.AreEqual(3,seen.Count);
        }

        [Test]
        public void TheCaptainChoosesAShareOfTheLoot()
        {
            var w=new Marches{quietUntil=999};
            w.Finish(Operation.Patrol,true,8,0,new Roster(0,0));
            Assert.AreEqual(5,w.haul.Count);
            Assert.AreEqual(2,w.shares);
            StringAssert.Contains("Choose 2 of 5",w.message);
            var best=w.haul.OrderByDescending(i=>i.Value).First();
            w.Claim(w.haul.IndexOf(best));
            Assert.AreSame(best,w.pack.Single());
            Assert.AreEqual(4,w.haul.Count);
            int crowns=w.crowns,left=w.haul.Skip(1).Sum(i=>i.Value)/5;
            w.Claim(0);
            Assert.AreEqual(2,w.pack.Count);
            Assert.IsEmpty(w.haul);
            Assert.AreEqual(crowns+left,w.crowns);
            w.Claim(0);
            Assert.AreEqual(2,w.pack.Count);

            // Whatever is left when the next battle is won goes to the company.
            w.Finish(Operation.Patrol,true,0,0,new Roster(0,0));
            var old=w.haul[0];
            for(int i=w.pack.Count;i<Marches.PackSize;i++) w.pack.Add(new Item(0,0,Grade.Worn));
            w.Claim(0);
            Assert.AreEqual(1,w.shares,"A full pack takes nothing");
            w.Finish(Operation.Patrol,true,0,0,new Roster(0,0));
            CollectionAssert.DoesNotContain(w.haul,old);
        }

        [Test]
        public void TheReportSplitsDeadAndWounded()
        {
            var w=new Marches{quietUntil=999,healer=false};
            w.troops=new Roster(6,3);w.troops.veterans[0]=2;
            w.Finish(Operation.Patrol,true,3,0,new Roster(5,1));
            Assert.AreEqual(6,w.buried.Sum()+w.patched.Sum());
            Assert.AreEqual(w.wounded.Count,w.patched.Sum());
            Assert.AreEqual(1,w.buried[1]+w.patched[1],"One veteran fell after four recruits");
        }
    }

    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator TeamsAndRidersFightInTheLists()
        {
            game.Plan.goal=Goal.Duel;game.Plan.arena=true;game.Plan.lists=Lists.Teams;game.Plan.waves=2;
            game.Begin(false);
            for(int round=1;round<=3;round++)
            {
                Assert.AreEqual(round,game.Wave);
                Assert.AreEqual(Skirmish.TeamSize,game.Count(Company.Guard));
                Assert.AreEqual(Skirmish.TeamSize,game.Count(Company.Raider));
                Tick(120);game.Player.Heal(500);
                Assert.IsTrue(game.Units.Where(u=>u.Present).All(u=>(u.Position-game.Field.Center).magnitude<14),"Everyone stays inside the rail");
                if(round==1) game.Damage(game.Units.First(u=>u.Team==Company.Raider),game.Units.First(u=>u!=game.Player && u.Present && u.Team==Company.Guard),9999);
                foreach(var u in game.Units.Where(u=>u.Present && u.Team==Company.Raider).ToArray()) game.Damage(game.Player,u,9999);
                Tick(1);
            }
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(3,game.RoundsWon);
            yield return null;
            yield return Reload();

            game.Plan.goal=Goal.Duel;game.Plan.arena=true;game.Plan.lists=Lists.Mounted;game.Plan.waves=2;
            game.Begin(false);
            Assert.IsTrue(game.Player.Mounted);
            Assert.IsTrue(game.Units.Single(u=>u.Team==Company.Raider).Mounted);
            Tick(60);
            game.Damage(game.Units.Last(),game.Player,999,Wound.Pierce,Zone.Mount);
            Assert.IsFalse(game.Player.Mounted);
            game.Player.Heal(500);
            game.Damage(game.Player,game.Units.Last(),9999);
            Tick(1);
            Assert.AreEqual(2,game.Wave);
            Assert.IsTrue(game.Player.Mounted,"A fresh horse for every round");
            Assert.IsTrue(game.Horse.Alive);
        }

        [UnityTest]
        public IEnumerator ReportsLootAndCopiesCanBeOpened()
        {
            game.ChooseSlot(1);
            var w=game.World;w.quietUntil=99;w.begun=true;
            Assert.IsTrue(game.Archive(3));
            int day=w.day;
            game.Depart(Operation.Patrol);
            StringAssert.Contains("day "+day,game.PreviewCopy(0));
            var friend=game.Units.First(u=>u!=game.Player && u.Team==Company.Guard);
            game.Damage(game.Units.Last(),friend,9999);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray()) game.Damage(game.Player,u,9999);
            Tick(1);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(game.Kills,game.Felled[0]);
            Assert.AreEqual(1,game.Tally(Company.Guard,friend.Division).fell);
            yield return null;
            Press("Battle report");
            yield return null;
            Assert.IsNotNull(GameObject.Find("Battle report"));
            Press("Back");
            yield return null;
            int pieces=w.haul.Count;
            Press("Share the spoils");
            yield return null;
            Press(w.haul[0].Name);
            Assert.Less(w.haul.Count,pieces);
            Assert.AreEqual(w.pack.Count,Chronicle.Read(game.CampaignPath).pack.Count,"Saved at once");
            yield return Reload();

            Assert.Greater(game.World.day,day);
            Press("Slot 1");
            yield return null;
            Press("Saved copies");
            yield return null;
            Assert.IsFalse(game.Revert(7),"Nothing was saved there");
            Assert.IsTrue(game.Revert(3));
            Assert.AreEqual(day,game.World.day);
            Assert.AreEqual(day,Chronicle.Read(game.CampaignPath).day);
        }
    }

    // Perks and separate pieces of armor.
    public class SkillTests
    {
        static Marches Reopened(Marches w)
        {
            string file=System.IO.Path.Combine(Application.temporaryCachePath,"briar-skills.json");
            try{Chronicle.Save(file,w);return Chronicle.Read(file);} finally{System.IO.File.Delete(file);}
        }

        [Test]
        public void PerksOpenWithSkillAndExcludeEachOther()
        {
            var w=new Marches();
            w.gear.power=2;
            Assert.IsFalse(w.CanTake(Perk.Stout));
            w.Take(Perk.Stout);
            Assert.AreEqual(0,w.gear.perks);
            w.gear.power=3;
            int waiting=w.PerksWaiting;
            w.Take(Perk.Stout);
            Assert.IsTrue(w.Perked(Perk.Stout));
            Assert.AreEqual(waiting-1,w.PerksWaiting);
            Assert.IsFalse(w.CanTake(Perk.HeavyHands),"One of each pair");
            Assert.IsFalse(w.CanTake(Perk.Bulwark),"The second pair needs six");
            w.gear.power=6;w.Take(Perk.Bulwark);
            Assert.IsTrue(w.Perked(Perk.Bulwark));

            // A save cannot hold more than the skills allow.
            w.gear.perks=-1;w.heroes[0].gear.perks=5;w.fitted=new int[1];
            w=Reopened(w);
            Assert.IsTrue(w.Perked(Perk.HeavyHands));
            Assert.IsFalse(w.Perked(Perk.Stout));
            Assert.IsFalse(w.Perked(Perk.Banneret));
            Assert.AreEqual(0,w.heroes[0].gear.perks);
            Assert.AreEqual(3,w.fitted.Length);
        }

        [Test]
        public void PerksChangeTheCampaign()
        {
            var w=new Marches();
            var plain=new Marches();
            for(int i=0;i<4;i++) w.craft[i]=plain.craft[i]=6;
            foreach(var p in new[]{Perk.Recruiter,Perk.Banneret,Perk.Haggler,Perk.PackTrain,Perk.Bonesetter,Perk.Pathfinder,Perk.NightOwl}) w.Take(p);
            Assert.AreEqual(plain.Limit+4,w.Limit);
            Assert.AreEqual(9,w.HiringFee(0));
            Assert.AreEqual(plain.Offered(20)+1,w.Offered(20));
            Assert.AreEqual(plain.Wagons+12,w.Wagons);
            Assert.AreEqual(plain.Pace*1.06f,w.Pace,.001f);
            Assert.GreaterOrEqual(w.SlipChance,plain.SlipChance);
            w.Injured(0);
            Assert.AreEqual(2,w.heroes[0].rest);

            var saver=new Marches();
            saver.craft[0]=saver.craft[1]=saver.craft[2]=saver.craft[3]=6;
            foreach(var p in new[]{Perk.Paymaster,Perk.Assessor,Perk.Splints,Perk.IronWill,Perk.FarSight,Perk.Forager}) saver.Take(p);
            saver.troops=new Roster(20,10);plain.troops=new Roster(20,10);
            Assert.Less(saver.Wages,plain.Wages);
            Assert.AreEqual(plain.Sight+30,saver.Sight);
            Assert.Greater(saver.Resale(new Item(0,0,Grade.Fine)),plain.Resale(new Item(0,0,Grade.Fine)));
            saver.BreakOff(Operation.Patrol,0,0,new Roster(3,0),5);
            Assert.AreEqual(60,saver.vigor);
            Assert.IsTrue(saver.wounded.All(p=>p.returns==saver.day+2));
        }

        [Test]
        public void PiecesOfArmorAreBoughtWornAndPacked()
        {
            var w=new Marches{crowns=500};
            Assert.AreEqual(6,Armory.Protection(w.gear,Zone.Head,Wound.Cut));
            Assert.AreEqual(4,Armory.Protection(w.gear,Zone.Legs,Wound.Cut));
            w.Fasten(4,2);
            Assert.AreEqual(10,Armory.Protection(w.gear,Zone.Head,Wound.Cut));
            Assert.AreEqual(500-Marches.PiecePrice(2),w.crowns);
            w.Fasten(4,1);w.Fasten(4,2);
            Assert.AreEqual(500-Marches.PiecePrice(2),w.crowns,"Bought once");
            Assert.IsEmpty(w.pack);
            int body=Armory.Protection(w.gear,Zone.Torso,Wound.Cut);
            w.pack.Add(new Item(5,2,Grade.Fine));w.Use(0);
            Assert.AreEqual(body+4,Armory.Protection(w.gear,Zone.Torso,Wound.Cut));
            w.Fasten(5,0);
            Assert.AreEqual("Fine Steel gauntlets",w.pack.Single().Name);
            w.gear.helm=false;
            Assert.AreEqual(0,Armory.Protection(w.gear,Zone.Head,Wound.Cut));
            w.Fasten(3,0);w.Fasten(7,0);w.Fasten(6,3);
            Assert.AreEqual(1,w.gear.legs);
            var copy=Reopened(w);
            Assert.AreEqual(2,copy.gear.head);
            Assert.AreEqual(w.fitted,copy.fitted);
        }
    }

    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator KicksAndBashesOpenAGuard()
        {
            game.Plan.friends=new Roster(0,0);game.Plan.enemies=new Roster(1,0);
            game.Begin(false);
            var foe=game.Units.First(u=>u.Team==Company.Raider);
            foe.Train(500);
            var me=game.Player;
            void Face()
            {
                foe.Teleport(me.Position+me.transform.forward*1.4f,me.transform.eulerAngles.y+180);
                Physics.SyncTransforms();
            }
            for(int i=0;i<40;i++) me.Advance(.1f);
            Face();
            foe.Blocking=true;
            int health=foe.Health;
            Assert.IsTrue(game.Shove(me));
            Assert.IsFalse(me.Bashing);
            Assert.IsFalse(game.Shove(me),"Not twice at once");
            foe.Stun(0);foe.Blocking=true;
            for(int i=0;i<20 && foe.Stagger<=0;i++){foe.Blocking=true;Tick(1);}
            Assert.Greater(foe.Stagger,.6f,"The guard is broken");
            Assert.IsFalse(foe.Blocking);
            Assert.Less(foe.Health,health);
            Assert.IsFalse(me.CanAttack,"The kicker is open for a moment");

            me.Lunged(9);for(int i=0;i<30;i++) me.Advance(.1f);
            Face();
            me.Blocking=true;
            Assert.IsTrue(me.ShieldUp);
            Assert.IsTrue(game.Shove(me));
            Assert.IsTrue(me.Bashing);
            yield return null;

            // The key works, and riders keep their feet in the stirrups.
            me.Lunged(9);for(int i=0;i<30;i++) me.Advance(.1f);
            Face();
            game.Controls.Kick=true;
            Tick(1);
            game.Controls.ClearPresses();
            Assert.Greater(me.Lunge,0);
            Assert.IsFalse(game.Controls.Kick);
            me.Mount(true);
            Assert.IsFalse(me.CanShove);
        }

        [UnityTest]
        public IEnumerator BattlePerksChangeTheCaptain()
        {
            game.Plan.captain.perks=1<<(int)Perk.Stout|1<<(int)Perk.DeepQuiver|1<<(int)Perk.Thrift;
            game.Begin(false);
            Assert.AreEqual(195,game.Player.MaxHealth);
            Assert.AreEqual(Mathf.RoundToInt(game.Player.Gear.field.Capacity(game.Player.Gear.ranged,game.Player.Gear.calling)*1.4f),game.Ammo);
            Assert.AreEqual(Arts.Cost(Art.Ember)*4/5,game.SpellCost(Art.Ember));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSiegeTowerCarriesSoldiersOverTheWall()
        {
            game.Plan.goal=Goal.Siege;game.Plan.engines=Engines.Tower;game.Plan.town=true;game.Plan.region=Region.Hamlet;
            game.Plan.friends=new Roster(16,4);game.Plan.enemies=new Roster(10,0);
            game.Begin(false);
            foreach(var u in game.Units) if(u.Team==Company.Raider) u.Train(3000);
            Assert.IsNull(game.Ram);
            Assert.AreEqual(2,game.Field.Ladders.Count);
            for(int i=0;i<60 && !game.Tower.Docked;i++) Tick(60);
            Assert.IsTrue(game.Tower.Docked,"Its crew brings it to the wall");
            Assert.AreEqual(3,game.Field.Ladders.Count);
            var over=new System.Collections.Generic.HashSet<Fighter>();
            for(int i=0;i<60;i++)
            {
                Tick(20);
                foreach(var u in game.Units) if(u.Team==Company.Guard && u.Climbing && u.Position.x-game.Field.Center.x<-19) over.Add(u);
            }
            Assert.IsTrue(over.Any(u=>u.Job==Role.Infantry),"Foot soldiers cross by the tower");
            Assert.AreEqual(3,game.Units.Count(u=>u.Perched && u.Team==Company.Guard && u.Job==Role.Archer),"Archers shoot from its top");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheBallistaDefendsTheGate()
        {
            game.Plan.goal=Goal.Siege;game.Plan.friends=new Roster(12,0);game.Plan.enemies=new Roster(4,4);
            game.Begin(false);
            bool shot=false;
            for(int i=0;i<30 && !shot;i++){Tick(30);game.Player.Heal(200);shot=game.Scorpion.Reload>6;}
            Assert.IsTrue(shot,"The garrison works it");

            // A captain who holds the wall can aim it.
            yield return null;
            yield return Reload();
            game.Plan.goal=Goal.Hold;game.Plan.friends=new Roster(4,2);game.Plan.enemies=new Roster(6,0);
            game.Begin(false);
            game.Player.Station(game.Field.Point(6.5f,2.65f),Battlefield.WallTop);
            foreach(var u in game.Units) if(u.Team==Company.Raider) u.Stun(20);
            for(int i=0;i<20 && game.Scorpion.Reload>0;i++) Tick(20);
            Tick(1);
            StringAssert.Contains("ballista",game.Handy?.ToLowerInvariant());
            float before=game.Scorpion.Reload;
            if(before>0){Tick((int)(before*60)+2);}
            Assert.IsTrue(game.Player.Perched);
        }

        [UnityTest]
        public IEnumerator TownsWithoutStrongWallsHaveNoBallista()
        {
            game.Plan.goal=Goal.Siege;game.Plan.ballista=false;
            game.Begin(false);
            Assert.IsNull(game.Scorpion);
            Tick(30);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnemiesCarryTheArmsOfTheirHouse()
        {
            game.Plan.friends=new Roster(3,0);
            game.Plan.enemies=new Roster(4,4,4,2);
            for(int i=0;i<4;i++) game.Plan.enemies.veterans[i]=game.Plan.enemies[i];
            game.Plan.opposing=House.Thorn;game.Plan.difficulty=Temper.Veteran;
            game.Begin(false);
            var foes=game.Units.Where(u=>u.Team==Company.Raider).ToArray();
            Assert.AreEqual(2,foes.Count(u=>u.Job==Role.Cavalry && u.HasLauncher && u.Shots==8));
            Assert.AreEqual(1,foes.Count(u=>u.Job==Role.Archer && u.Gear.ranged==Launcher.Javelin));
            Assert.IsTrue(foes.Where(u=>u.Job==Role.Mage).All(u=>u.Gear.field.opening==Art.Lightning),"Trained mages of House Thorn throw lightning");
            Assert.IsFalse(game.Units.Any(u=>u.Team==Company.Guard && u!=game.Player && u.HasLauncher),"Your own soldiers keep what you gave them");
            Tick(400);
            Assert.IsTrue(foes.Any(u=>u.Job==Role.Cavalry && u.HasLauncher && u.Shots<8),"Riders throw");
            yield return null;
        }

        // A lord stands in the way at Reed Ford, with nobody else near.
        Marches Confront(int men,int friends=20)
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.begun=true;w.troops=new Roster(friends-6,6);w.peaceUntil=new[]{0,0,0};
            w.here=3;w.foe=3;w.lords[3].at=3;w.lords[3].men=men;w.lords[4].at=4;w.lords[5].at=5;
            return w;
        }

        [UnityTest]
        public IEnumerator BreakingOffKeepsSurvivorsAndEnemyLosses()
        {
            var w=Confront(20);
            w.cornered=true;
            int day=w.day,crowns=w.crowns;
            game.Depart(Operation.Meet);
            Assert.IsTrue(game.CanBreakOff);
            var foes=game.Units.Where(u=>u.Team==Company.Raider && u.Lord<0).ToArray();
            foreach(var u in foes.Take(5)) game.Damage(game.Player,u,9999);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Guard && u!=game.Player && u.Lord<0 && u.Champion<0 && u.Job==Role.Infantry).Take(3).ToArray()) game.Damage(foes[9],u,9999);
            game.Damage(foes[9],game.Player,80);
            int left=100*game.Player.Health/game.Player.MaxHealth;
            Assert.Less(left,90);
            foes[9].Teleport(game.Player.Position+Vector3.forward*4,180);
            Assert.IsTrue(game.Pressed);
            game.BreakOff();
            Assert.AreEqual(20,w.lords[3].men,"Nobody leaves with an enemy at their back");
            foes[9].Teleport(game.Field.Point(0,12),180);
            Assert.IsFalse(game.Pressed);
            game.TogglePause();
            Press("Break off");
            yield return null;
            yield return null;
            game=Object.FindFirstObjectByType<Skirmish>();
            w=game.World;
            Assert.AreEqual(day,w.day,"No day passes");
            Assert.AreEqual(crowns,w.crowns);
            Assert.AreEqual(3,w.foe);
            Assert.IsFalse(w.cornered);
            Assert.AreEqual(15,w.lords[3].men);
            Assert.AreEqual(17,w.troops.Total);
            Assert.AreEqual(1,w.wounded.Count);
            Assert.AreEqual(left,w.vigor);
            game.Depart(Operation.Meet);
            Assert.AreEqual(Phase.Fighting,game.State);
            Assert.AreEqual(15,game.Units.Count(u=>u.Team==Company.Raider && u.Lord<0));
            Assert.AreEqual(left,100*game.Player.Health/game.Player.MaxHealth,1);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray()) game.Damage(game.Player,u,9999);
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(100,w.vigor,"A night's rest");
        }

        [UnityTest]
        public IEnumerator LargeHostsSendTheRestLater()
        {
            var w=Confront(48,40);
            w.lords[4].at=3;w.lords[4].men=75;
            game.Depart(Operation.Meet);
            int Foes()=>game.Units.Count(u=>u.Team==Company.Raider && u.Present && u.Lord<0);
            Assert.AreEqual(BattlePlan.Most,Foes());
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider && u.Lord<0).Take(70).ToArray()) game.Damage(game.Player,u,9999);
            Tick(1);
            Assert.AreEqual(30+23,Foes(),"The rest of the host arrives");
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider && u.Present).ToArray()) game.Damage(game.Player,u,9999);
            Tick(2);
            Assert.AreEqual(Phase.Won,game.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NobodyBreaksOffFromTheWalls()
        {
            var w=Confront(20);
            w.here=2;w.foe=3;w.lords[3].at=2;
            game.Depart(Operation.Meet);
            Assert.AreEqual(Goal.Hold,game.Plan.goal);
            Assert.IsFalse(game.CanBreakOff);
            yield return null;
        }

        [UnityTest]
        public IEnumerator GentleEnemiesKeepBasicArms()
        {
            game.Plan.enemies=new Roster(0,4,4);
            game.Plan.opposing=House.Thorn;game.Plan.difficulty=Temper.Recruit;
            game.Begin(false);
            Assert.IsTrue(game.Units.Where(u=>u.Team==Company.Raider && u.Job==Role.Archer).All(u=>u.Gear.ranged==Launcher.Bow));
            Assert.IsFalse(game.Units.Any(u=>u.Team==Company.Raider && u.Job==Role.Cavalry && u.HasLauncher));
            yield return null;
        }
    }
}
