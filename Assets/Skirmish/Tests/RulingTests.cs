using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    // Seasons, morale, prisoners, the end of a house, honor, siege schemes, laws, terms, quarrels and demands.
    public class RulingTests
    {
        static Marches Start(House side=House.Tide)
        {
            var w=new Marches{begun=true,side=side,crowns=3000,renown=50,quietUntil=999,day=2};
            w.troops=new Roster(20,6);
            for(int i=0;i<Marches.Goods;i++) w.cargo[i]=4;
            foreach(var l in w.lords) l.men=20;
            return w;
        }
        // A day without anybody who interferes.
        static void Rest(Marches w)
        {
            w.foe=-1;w.ambush=0;w.sortie=false;w.prisoner=-1;w.cargo[0]=20;w.crowns=Mathf.Max(w.crowns,900);
            w.Rest();
            w.foe=-1;w.ambush=0;w.sortie=false;
        }
        static int Find(Marches w,System.Func<Settlement,bool> fits)=>System.Array.FindIndex(w.places,p=>fits(p));
        // Until a chance roll goes the way the test needs. Every day rolls differently.
        static void Until(Marches w,System.Func<bool> done,System.Action act)
        {
            for(int i=0;i<200 && !done();i++){w.day++;act();}
            Assert.IsTrue(done(),w.message);
        }

        [Test]
        public void BattlesHappenAtTheHourAndInTheSeasonOfTheMap()
        {
            var w=Start();
            var plan=new BattlePlan();
            w.hour=12;Assert.IsTrue(w.Plan(Operation.Guard,plan),w.message);
            Assert.AreEqual(Hour.Noon,plan.hour);
            w.hour=23;Assert.IsTrue(w.Dark);
            w.Plan(Operation.Guard,plan);Assert.AreEqual(Hour.Night,plan.hour);
            Assert.AreEqual(Season.Spring,w.Time);
            w.day=1+3*Marches.SeasonDays;
            Assert.AreEqual(Season.Winter,w.Time);
            w.hour=12;w.Plan(Operation.Guard,plan);
            Assert.AreEqual(Season.Winter,plan.season);
            Assert.AreNotEqual(Weather.Rain,plan.weather);
            // Snow slows the road, and darkness hides what is far away.
            float cold=w.Pace,far=w.Sight;
            w.hour=0;Assert.Less(w.Sight,far);
            w.day=20;Assert.Greater(w.Pace,cold);
        }

        [Test]
        public void WaitingEndsAtDuskOrDawn()
        {
            var w=Start();
            w.hour=10;int day=w.day;
            w.Linger();
            Assert.IsTrue(w.Dark);Assert.AreEqual(day,w.day);
            w.Linger();
            Assert.IsFalse(w.Dark);Assert.AreEqual(day+1,w.day);
        }

        [Test]
        public void MoraleSettlesWhereItsReasonsPutIt()
        {
            var w=Start();
            w.here=0;w.morale=20;
            for(int i=0;i<30;i++) Rest(w);
            Assert.AreEqual(w.Spirit,w.morale,6);
            Assert.AreEqual(Mathf.Clamp(w.Reasons().Sum(r=>r.value),0,100),w.Spirit);
            // More people are harder to please, and a lost battle stays in their minds.
            int calm=w.Spirit;
            w.troops=new Roster(60,20);Assert.Less(w.Spirit,calm);
            w.troops=new Roster(20,6);
            w.Finish(Operation.Patrol,false,0,0,new Roster(1,0));
            Assert.Less(w.Spirit,calm);
            Assert.IsTrue(w.Reasons().Any(r=>r.text=="Recent defeats"));
            Assert.AreEqual(w.Income-w.Wages,w.Accounts().Sum(a=>a.value),"The report adds up to what a day costs");
        }

        [Test]
        public void PrisonersAreGuardedSoldRecruitedAndSlipAway()
        {
            var w=Start();
            w.subdued=new Roster(30,0);w.subdued.elites[0]=2;w.subdued.veterans[0]=3;
            w.here=Find(w,p=>p.owner==House.Thorn && p.type==SiteType.Village);
            int room=w.Guarded;
            w.hour=9;
            w.Finish(Operation.Patrol,true,40,30,new Roster(0,0));
            Assert.That(w.captives,Is.InRange(room-3,room),"Nobody can guard more than that, and one or two run in the first night");
            Assert.AreEqual(2,w.Chained.elites[0],"The best are kept");
            float slow=w.Pace;int held=w.captives;
            w.troops=new Roster(14,4);
            int foot=w.troops.foot;
            w.Enlist(0);
            Assert.AreEqual(foot+1,w.troops.foot,w.message);Assert.AreEqual(held-1,w.captives);
            Assert.AreEqual(1,w.troops.elites[0]);
            w.Ransom();Assert.AreEqual(held-1,w.captives,"No broker in a hostile village");
            for(int i=0;i<12;i++) Rest(w);
            Assert.Less(w.captives,held-1,"Some slip away");
            w.here=0;
            int worth=w.ChainsWorth,crowns=w.crowns;
            Assert.Greater(worth,w.captives*11);
            w.Ransom();
            Assert.AreEqual(crowns+worth,w.crowns);Assert.AreEqual(0,w.captives);
            Assert.Greater(w.Pace,slow);
        }

        [Test]
        public void PeopleFreedFromAnEnemyMayJoin()
        {
            var w=Start();
            int thorn=System.Array.FindIndex(w.lords,l=>l.house==House.Thorn);
            foreach(var l in w.lords) l.at=9;
            w.lords[thorn].at=w.here;w.lords[thorn].bound=8;w.foe=thorn;
            Assert.IsTrue(w.Plan(Operation.Meet,new BattlePlan()),w.message);
            w.Finish(Operation.Meet,true,10,0,new Roster(0,0));
            Assert.AreEqual(8,w.freed.Total,w.message);
            int size=w.Size;
            w.TakeIn();
            Assert.AreEqual(size+Mathf.Min(8,w.Limit-size),w.Size,w.message);
            Assert.AreEqual(0,w.freed.Total);
        }

        [Test]
        public void AHouseWithoutLandEnds()
        {
            var w=Start();
            foreach(var p in w.places) if(p.owner==House.Thorn) p.owner=House.Tide;
            foreach(var l in w.lords) if(l.house==House.Thorn){l.men=0;l.held=60;}
            for(int i=0;i<Marches.Reprieve;i++)
            {
                Rest(w);
                foreach(var p in w.places) if(p.owner==House.Thorn) p.owner=House.Tide;
            }
            Assert.IsFalse(w.Gone(House.Thorn),"It gets time to come back");
            Rest(w);
            Assert.IsTrue(w.Gone(House.Thorn),w.message);
            Assert.IsFalse(w.lords.Any(l=>l.house==House.Thorn && !l.gone));
            Assert.IsFalse(w.AtWar(House.Tide,House.Thorn));
            for(int i=0;i<25;i++) Rest(w);
            Assert.IsFalse(w.places.Any(p=>p.owner==House.Thorn),"A revolt does not bring it back");
            var copy=JsonUtility.FromJson<Marches>(JsonUtility.ToJson(w));
            Assert.IsTrue(copy.Gone(House.Thorn));
        }

        [Test]
        public void LosingYourOwnHouseLeavesYouFree()
        {
            var w=Start(House.Ash);
            for(int i=0;i<=Marches.Reprieve;i++){foreach(var p in w.places) if(p.owner==House.Ash) p.owner=House.Thorn;Rest(w);}
            Assert.IsTrue(w.Gone(House.Ash));Assert.IsTrue(w.unsworn,w.message);
        }

        [Test]
        public void HonorAndTheRightToRuleDecideWhoFollows()
        {
            var w=Start();
            w.captives=8;w.FreeCaptives();
            Assert.Greater(w.honor,0);
            w.here=Find(w,p=>p.owner==House.Thorn && p.type==SiteType.Village);
            int honor=w.honor;
            w.Finish(Operation.Raid,true,4,0,new Roster(0,0));
            Assert.Less(w.honor,honor);
            // An unknown ruler pays more for peace and asks more of the lords.
            w=Start();w.side=House.Free;w.right=0;
            int price=w.TruceCost(House.Thorn);
            int kind=Enumerable.Range(0,w.lords.Length).First(i=>w.lords[i].house==House.Ash);
            int favor=w.JoinFavor(kind);
            w.right=60;
            Assert.Less(w.TruceCost(House.Thorn),price);
            Assert.Less(w.JoinFavor(kind),favor);
            // A companion spreads the word once.
            w.healer=true;w.right=0;
            w.SendHerald(0);
            Assert.IsFalse(w.Fit(0),w.message);
            for(int i=0;i<Marches.Herald;i++) Rest(w);
            Assert.GreaterOrEqual(w.right,5);Assert.IsTrue(w.Fit(0));
            w.SendHerald(0);
            Assert.IsTrue(w.Fit(0),"Nobody listens to the same story twice");
        }

        static Marches Siege()
        {
            var w=Start();
            w.here=Find(w,p=>p.owner!=House.Tide && p.type==SiteType.Town);
            w.peaceUntil=new int[3];w.Site.troops=24;
            foreach(var l in w.lords) l.at=0;
            w.Encamp();
            Assert.IsTrue(w.Besieging,w.message);
            return w;
        }

        [Test]
        public void ABribeOpensTheSmallGateAtNight()
        {
            var w=Siege();
            var plan=new BattlePlan();
            w.hour=12;Assert.IsTrue(w.Plan(Operation.Claim,plan),w.message);
            int all=plan.enemies.Total;Assert.IsFalse(plan.door);
            Until(w,()=>w.DoorOpen,()=>{w.crowns=900;w.Plot(Scheme.Bribe);});
            Assert.IsTrue(w.Plan(Operation.Claim,plan),w.message);
            Assert.IsTrue(plan.door);Assert.AreEqual(Hour.Night,plan.hour);
            Assert.Less(plan.enemies.Total,all);
            w.day+=2;
            Assert.IsFalse(w.DoorOpen,"Only for two nights");
        }

        [Test]
        public void AFailedSchemeWarnsTheGarrison()
        {
            var w=Siege();
            Until(w,()=>w.wary>w.day,()=>{w.crowns=900;w.door=0;w.Site.troops=24;w.honor=0;w.Plot(Scheme.Poison);});
            Assert.AreEqual(24,w.Site.troops);Assert.AreEqual(-4,w.honor);
            int crowns=w.crowns;
            w.Plot(Scheme.Bribe);
            Assert.AreEqual(crowns,w.crowns,w.message);
        }

        [Test]
        public void PoisonAndMinersWeakenATown()
        {
            var w=Siege();
            Until(w,()=>w.Site.troops<24,()=>{w.crowns=900;w.honor=0;w.Plot(Scheme.Poison);});
            Assert.AreEqual(16,w.Site.troops);Assert.AreEqual(-8,w.honor);
            w=Siege();
            for(int tries=0;tries<20 && w.WallWear<100;tries++)
            {
                w.cargo[3]=8;w.wary=0;
                if(w.tunnel==0) w.Plot(Scheme.Undermine);
                Rest(w);
                if(!w.Besieging){w.here=w.camp>=0?w.camp:w.here;w.Site.troops=24;w.Encamp();}
            }
            Assert.AreEqual(100,w.WallWear,w.message);
            var plan=new BattlePlan();w.foe=-1;w.sortie=false;
            Assert.IsTrue(w.Plan(Operation.Claim,plan),w.message);
            Assert.AreEqual(0,plan.wall,.001f);
            w.Decamp();Assert.AreEqual(0,w.tunnel);Assert.AreEqual(0,w.WallWear);
        }

        [Test]
        public void LawsStandTogetherAndAddUp()
        {
            var w=Start();
            w.marshal=true;
            int town=Find(w,p=>p.owner==House.Tide && p.type==SiteType.Town),income=w.Income,room=w.Quarters(town);
            void Pass(Law l){w.lawDay=0;w.Decree(l);Assert.IsTrue(w.Stands(l),w.message);}
            Pass(Law.Tithe);
            int taxed=w.Income;Assert.Greater(taxed,income);
            Pass(Law.Levy);Assert.AreEqual(room+4,w.Quarters(town));
            Pass(Law.Justice);Assert.Less(w.Income,taxed);
            Pass(Law.Wardens);
            Assert.AreEqual(4,w.LawsInForce);
            w.lawDay=0;w.Decree(Law.Levy);
            Assert.IsFalse(w.Stands(Law.Levy));Assert.AreEqual(room,w.Quarters(town));
            Assert.AreEqual(3,w.LawsInForce);
            // A campaign from before knew one law.
            var old=JsonUtility.FromJson<Marches>("{\"day\":9,\"law\":2}");
            string file=System.IO.Path.Combine(Application.temporaryCachePath,"old-law.json");
            Chronicle.Save(file,old);
            try{old=Chronicle.Read(file);}finally{System.IO.File.Delete(file);}
            Assert.IsTrue(old.Stands(Law.Markets));Assert.AreEqual(1,old.LawsInForce);
        }

        [Test]
        public void PeaceCanBePaidInTributeOrLand()
        {
            var w=Start();
            w.marshal=true;w.peaceUntil=new int[3];
            foreach(var l in w.lords) if(l.house==House.Thorn) l.men=80;
            int ask=w.Asks(House.Thorn);
            Assert.Greater(ask,0,"They are winning");
            w.Treat(House.Thorn,0,0,-1,true);
            Assert.IsTrue(w.AtWar(House.Tide,House.Thorn),w.message);
            int daily=-(ask*4/(3*Marches.Peace)+1),income=w.Income;
            Assert.GreaterOrEqual(w.Bid(House.Thorn,0,daily,-1,false),ask);
            w.Treat(House.Thorn,0,daily,-1,false);
            Assert.IsFalse(w.AtWar(House.Tide,House.Thorn),w.message);
            Assert.AreEqual(income+daily,w.Income,"A tribute is paid every day");
            w.peaceUntil[1]=0;Assert.AreEqual(0,w.Tribute,"and ends with the peace");
            // Land is worth something to them, and changes hands.
            w=Start();w.marshal=true;w.peaceUntil=new int[3];
            foreach(var l in w.lords) if(l.house==House.Thorn) l.men=30;
            int village=Find(w,p=>p.owner==House.Tide && p.type==SiteType.Village);
            Assert.Greater(w.Bid(House.Thorn,0,0,village,true),w.Bid(House.Thorn,-100,0,-1,true));
            w.Treat(House.Thorn,-600,0,village,true);
            Assert.AreEqual(House.Thorn,w.places[village].owner,w.message);
            Assert.AreEqual(2400,w.crowns);
            Assert.IsNotNull(w.Unfit(House.Ash,0,0,Marches.Great3.Length-3),"A capital is not for sale");
        }

        [Test]
        public void LordsQuarrelAndTheCaptainDecides()
        {
            Marches Row()
            {
                var w=Start();
                var own=Enumerable.Range(0,w.lords.Length).Where(i=>w.lords[i].house==House.Tide).ToArray();
                w.quarrelA=own[0]+1;w.quarrelB=own[1]+1;w.quarrelOver=1;w.quarrelEnds=w.day+4;
                w.bonds.Clear();w.bonds.Add(new Bond(own[0],own[1],-30));
                w.lords[own[0]].at=w.here;
                return w;
            }
            var w=Row();int a=w.quarrelA-1,b=w.quarrelB-1,fa=w.lords[a].favor,fb=w.lords[b].favor;
            w.Converse(Marches.LordBase+a).Replies[0].act();
            Assert.IsFalse(w.Quarreling,w.message);
            Assert.AreEqual(fa+10,w.lords[a].favor);Assert.AreEqual(fb-10,w.lords[b].favor);
            // Without a word they fight.
            w=Row();
            for(int i=0;i<6 && w.Quarreling;i++) Rest(w);
            Assert.IsFalse(w.Quarreling);Assert.Less(w.Between(a,b),-30);
            // A favor to one is noticed by friends and rivals.
            w=Row();w.bonds.Add(new Bond(a,5,40));
            int friend=w.lords[5].favor,rival=w.lords[b].favor;
            w.places[4].owner=House.Tide;w.marshal=true;w.renown=300;w.Grant(4,a);
            if(w.grant[4]==a){Assert.Greater(w.lords[5].favor,friend);Assert.Less(w.lords[b].favor,rival);}
        }

        [Test]
        public void VillagesPayWithoutAFire()
        {
            var w=Start();
            w.here=Find(w,p=>p.owner==House.Thorn && p.type==SiteType.Village);
            w.Site.troops=30;int grain=w.cargo[0];
            w.Exact(false);Assert.AreEqual(grain,w.cargo[0],"They fear nobody: "+w.message);
            w.Site.troops=6;
            w.Exact(false);
            Assert.Greater(w.cargo[0],grain,w.message);Assert.IsFalse(w.Burned(w.here));Assert.Less(w.honor,0);
            int size=w.Size;
            w.Exact(true);Assert.AreEqual(size,w.Size,"Once in ten days");
            w.day+=Marches.ExactRest;w.troops=new Roster(12,3);size=w.Size;w.Exact(true);
            Assert.Greater(w.Size,size,w.message);
            w.here=1;Assert.IsFalse(w.Exactable && w.Home);
        }

        [Test]
        public void MessengersFindLordsAndBringThem()
        {
            var w=Start();
            int own=Enumerable.Range(0,w.lords.Length).First(i=>w.lords[i].house==House.Tide),foe=Enumerable.Range(0,w.lords.Length).First(i=>w.lords[i].house==House.Ash);
            w.lords[own].favor=40;w.lords[foe].seen=0;w.here=0;
            w.SendMessenger(foe,Word.Come);Assert.IsEmpty(w.messengers,"An enemy does not come");
            w.SendMessenger(foe,Word.News);w.SendMessenger(own,Word.Come);
            Assert.AreEqual(2,w.messengers.Count,w.message);
            bool met=false,known=false;
            for(int i=0;i<14;i++){Rest(w);met|=w.lords[own].follow>0;known|=w.Known(foe);}
            Assert.IsTrue(known,"News came back");Assert.IsTrue(met,"The lord came");
            Assert.IsEmpty(w.messengers);
        }

        [Test]
        public void SpareHorsesCarryFootSoldiers()
        {
            var w=Start();
            float walk=w.Pace;
            for(int i=0;i<5;i++) w.BuySpare();
            float some=w.Pace;Assert.Greater(some,walk);
            for(int i=0;i<25;i++){w.crowns=900;w.BuySpare();}
            Assert.Greater(w.Pace,some);
            Assert.AreEqual(1,w.Remounted);Assert.LessOrEqual(w.Pace,walk*1.16f);
            int food=w.Rations;w.herd=0;Assert.Less(w.Rations,food,"Horses eat");
        }
    }

    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator BluntWeaponsTakePrisonersAndABribedGateIsOpen()
        {
            game.Plan.goal=Goal.Siege;game.Plan.door=true;game.Plan.hour=Hour.Night;
            game.Plan.friends=new Roster(4,0);game.Plan.enemies=new Roster(4,0);
            game.Begin(false);
            Tick(2);
            Assert.AreEqual(0,game.Field.GateHP);Assert.IsFalse(game.Field.Closed);
            var foes=game.Units.Where(u=>u.Team==Company.Raider && u.Lord<0).ToArray();
            game.Damage(game.Player,foes[0],9999,Wound.Blunt);
            Assert.AreEqual(1,game.Subdued.Total,"The captain takes everybody alive");
            game.Damage(game.Player,foes[1],9999,Wound.Cut);
            Assert.AreEqual(1,game.Subdued.Total,"A sword does not");
            yield return null;
        }

        // Every page that came with laws, terms, schemes, prisoners, morale and messengers.
        IEnumerator RulerTour(System.Action<string> show)
        {
            game.ChooseSlot(1);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.quietUntil=999;w.learned=Lesson.All;w.crowns=4000;w.renown=200;w.marshal=true;w.troops=new Roster(24,8,2,2);w.healer=w.scout=true;
            int count=0;
            IEnumerator Shot(){yield return null;show((count++).ToString("00"));}
            w.captives=9;w.Chained.veterans[0]=3;w.freed=new Roster(4,2);w.freedUntil=w.day+3;
            w.glow=8;w.arrears=6;w.honor=22;w.marshal=true;
            w.day=1+3*Marches.SeasonDays;w.hour=23;
            Hud.Chart();
            yield return Shot();
            w.day=1+2*Marches.SeasonDays;w.hour=10;
            Hud.Chart();
            yield return Shot();
            w.day=2;w.hour=8;
            Hud.Chart();
            yield return Shot();
            Press("Company");Press("Morale and money");
            yield return Shot();
            Press("Back");Press("Company");Press("Prisoners");
            yield return Shot();
            Press("Take in the freed");Press("Set them all free");
            Press("Back");Press("Company");Press("Companions");Press("Sela");Press("Speak for me");
            yield return Shot();
            Press("Back");Press("Council");
            yield return Shot();
            Press("Laws");
            yield return Shot();
            Press("Make it law");
            yield return Shot();
            Press("End this law");
            Press("Back");
            w.peaceUntil=new int[3];
            Press("Council");Press("Make terms");
            foreach(string b in new[]{"- 50","+ 50","- 2","+ 2","Theirs","Yours","Change","None","Propose these terms"})
            {
                if(GameObject.Find(b)) Press(b);
                yield return Shot();
            }
            if(GameObject.Find("Propose these terms")) Press("Back");
            Press("People");Press("Send a messenger");
            yield return Shot();
            Press("Ask for news");
            yield return Shot();
            Press("Back");Press("Market");Press("Spare horse");
            yield return Shot();
            Press("Sell a spare horse");
            w.here=System.Array.FindIndex(w.places,p=>p.owner!=w.side && p.type==SiteType.Village);w.Site.troops=5;
            w.foe=-1;Press("Marches");Press("Make demands");
            yield return Shot();
            Press("Food for the company");
            yield return Shot();
            Press("Back");
            w.here=System.Array.FindIndex(w.places,p=>p.owner!=w.side && p.type==SiteType.Town);
            foreach(var l in w.lords) l.at=0;
            w.peaceUntil=new int[3];w.foe=-1;w.Encamp();Assert.IsTrue(w.Besieging,w.message);
            w.foe=-1;w.sortie=false;w.ambush=0;
            Press("Marches");
            yield return Shot();
            Press("Other ways in");
            yield return Shot();
            w.cargo[3]=5;Press("Start to dig");
            yield return Shot();
            Press("Back");
            foreach(var topic in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Where(b=>b.name=="?" || b.name.StartsWith("Guide") || b.name.StartsWith("Help")).Take(1).ToArray()) topic.onClick.Invoke();
            foreach(string t in new[]{"Time and seasons","Prisoners","Honor and the crown"}) if(GameObject.Find(t)){Press(t);yield return Shot();}
        }

        [UnityTest]
        public IEnumerator PagesForRulersOpenAndCanBeShownInAnotherLanguage()
        {
            int language=Options.Language;
            var missing=new System.Collections.Generic.SortedSet<string>();
            try
            {
                Options.Language=1;
                yield return Reload();
                yield return RulerTour(_=>missing.UnionWith(Words.Missing));
                foreach(int n in new[]{-50,-20,0,20,50}) Words.Say(Marches.HonorOf(n));
                foreach(int n in new[]{0,25,50,80}) Words.Say(Marches.RightOf(n));
                foreach(Season s in System.Enum.GetValues(typeof(Season))){Words.Say(s.ToString());Words.Say(Marches.SeasonUse(s));}
                for(int l=1;l<=Marches.LawCount;l++){Words.Say(Marches.LawName((Law)l));Words.Say(Marches.LawUse((Law)l));}
                missing.UnionWith(Words.Missing);
                Assert.IsEmpty(missing,string.Join("\n",missing));
            }
            finally{Options.Language=language;Words.Choose(language);}
            yield return Reload();
        }

        [UnityTest]
        public IEnumerator RulerPreviews()=>Render(RulerReview);
        IEnumerator RulerReview()
        {
            int language=Options.Language;
            try
            {
                foreach(int l in new[]{0,1})
                {
                    Options.Language=l;
                    yield return Reload();
                    if(File.Exists(Chronicle.PathFor(1))) File.Delete(Chronicle.PathFor(1));
                    yield return RulerTour(shot=>Capture($"ruler-{Words.Languages[l].code}-{shot}"));
                }
            }
            finally{Options.Language=language;Words.Choose(language);}
            foreach(var (name,season,region,goal,hour) in new[]{("spring",Season.Spring,Region.Orchard,Goal.Rout,Hour.Noon),("autumn",Season.Autumn,Region.Orchard,Goal.Rout,Hour.Noon),
                ("winter",Season.Winter,Region.Hamlet,Goal.Rout,Hour.Noon),("winter-dusk",Season.Winter,Region.Pass,Goal.Rout,Hour.Dusk),("gate",Season.Spring,Region.Quarry,Goal.Siege,Hour.Night)})
            {
                yield return Reload();
                var plan=game.Plan;
                plan.season=season;plan.region=region;plan.goal=goal;plan.hour=hour;plan.door=goal==Goal.Siege;plan.weather=Weather.Clear;
                plan.friends=new Roster(12,5,3,1);plan.enemies=new Roster(12,5,3,1);
                game.Begin(false);
                Tick(240);
                yield return null;
                Capture("ruler-battle-"+name);
            }
        }
    }
}
