using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    // The people of the company and the land it takes: companions, recruits, conquests, mercenaries, claimants, books. No scene needed.
    public class CompanyTests
    {
        static readonly Roster None=new(0,0);
        static void Quiet(Marches w){w.foe=-1;w.ambush=0;w.sortie=false;w.prisoner=-1;w.cargo[0]=20;w.crowns=Mathf.Max(w.crowns,900);w.bands.Clear();w.travelers.Clear();}
        static Marches Still(int day=12)
        {
            var w=new Marches{quietUntil=999,day=day,crowns=3000,renown=80};
            foreach(var l in w.lords){l.men=0;l.held=99;}
            Quiet(w);
            return w;
        }
        static void Rest(Marches w,int days=1){for(int i=0;i<days;i++){Quiet(w);w.Rest();}}
        static void Say(Marches w,int who,string start)
        {
            var reply=w.Converse(who).Replies.FirstOrDefault(r=>r.text.StartsWith(start));
            Assert.IsNotNull(reply.act,"No reply "+start+" from "+w.NameOf(who));
            reply.act();
        }
        static Marches Reload(Marches w)
        {
            string path=System.IO.Path.Combine(Application.temporaryCachePath,"company-test.json");
            Chronicle.Save(path,w);
            try{return Chronicle.Read(path);} finally{System.IO.File.Delete(path);System.IO.File.Delete(path+".bak");}
        }

        [Test]
        public void TwelveCompanionsCanBeFoundAndHired()
        {
            var w=Still();
            Assert.AreEqual(Marches.Friends,Enumerable.Range(0,Marches.Friends).Select(Notables.Pal).Distinct().Count());
            for(int i=0;i<Marches.Friends;i++)
            {
                Assert.AreEqual(i,Notables.Which(Notables.Friend(i)));
                Assert.IsTrue(Notables.Joins(Notables.Friend(i)));
                w.here=w.Lodging(i);w.afield=false;w.crowns=900;
                CollectionAssert.Contains(w.PeopleHere(),Notables.Friend(i));
                Say(w,Notables.Friend(i),"Join us");
                Assert.IsTrue(w.Has(i),Notables.Pal(i)+": "+w.message);
                CollectionAssert.DoesNotContain(w.PeopleHere(),Notables.Friend(i));
            }
            for(int s=0;s<Marches.Sites;s++) Assert.IsFalse(Notables.Joins(Notables.Of(s)),"A settlement has its own speaker");
            Assert.AreEqual(Marches.Sites,Enumerable.Range(0,Marches.Sites).Select(Notables.Of).Distinct().Count());
            var copy=Reload(w);
            Assert.AreEqual(Marches.Friends,copy.Retinue);
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreEqual(Marches.Friends,plan.heroes.Count);
        }

        [Test]
        public void OfficesHelpTheWholeCompany()
        {
            var w=Still();
            w.Companion(4);w.Companion(6);w.Companion(8);w.Companion(5);
            float pace=w.Pace,sight=w.Sight;int wagons=w.Wagons;
            w.Entitle(4);
            Assert.AreEqual(5,w.office[(int)Office.Scout]);
            Assert.Greater(w.Pace,pace);Assert.Greater(w.Sight,sight);
            w.Entitle(6);
            Assert.Greater(w.Wagons,wagons);
            // Whoever knows the craft does it better than somebody who does not.
            int apt=w.Helps(Office.Quartermaster);
            w.office[(int)Office.Quartermaster]=0;w.office[(int)Office.Scout]=0;
            w.office[(int)Office.Quartermaster]=5;w.heroes[4].level=w.heroes[6].level;
            Assert.Less(w.Helps(Office.Quartermaster),apt);
            w.office=new int[4];w.Entitle(8);
            var hurt=new Roster(3,0);
            w.troops=new Roster(20,0);w.Finish(Operation.Patrol,false,0,0,hurt);
            Assert.Greater(w.wounded.Count,1,"The surgeon saves more than one in three");
            w.heroes[8].rest=3;
            Assert.AreEqual(0,w.Helps(Office.Surgeon),"The wounded hold no office");
        }

        [Test]
        public void CompanionsHaveOpinions()
        {
            var w=Still();
            w.Companion(1);w.Companion(9);
            Assert.AreEqual(Act.Raid,Marches.Fellows[1].Hates);Assert.AreEqual(Act.Raid,Marches.Fellows[9].Likes);
            int orin=w.heroes[1].mood,cade=w.heroes[9].mood;
            w.here=11;w.Site.troops=1;
            w.Finish(Operation.Raid,true,3,0,None);
            Assert.Less(w.heroes[1].mood,orin);Assert.Greater(w.heroes[9].mood,cade);
            // A promise helps, once.
            w.heroes[1].mood=20;
            Say(w,Notables.Friend(1),"Stay.");
            Assert.AreEqual(40,w.heroes[1].mood,3);
            w.heroes[1].mood=20;Say(w,Notables.Friend(1),"Stay.");
            Assert.AreEqual(20,w.heroes[1].mood);
            // Too much is too much, but nobody leaves while governing a town.
            w.heroes[1].mood=4;w.heroes[9].mood=4;w.governor[0]=1;w.places[0].owner=w.side;
            Rest(w);
            Assert.IsTrue(w.Has(1));Assert.IsFalse(w.Has(9));
            Assert.IsFalse(w.Around(9),"Nobody comes back the next day");
            w.day=w.heroes[9].away;Assert.IsTrue(w.Around(9));
        }

        [Test]
        public void ACompanionLeadsADivision()
        {
            var w=Still();
            w.Companion(2);w.Companion(7);
            var foot=w.formation[0];var riders=w.formation[2];
            w.Promote(foot);
            Assert.AreEqual((3,Officer.Striker),(foot.leader,foot.captain));
            w.Promote(riders);
            Assert.AreEqual((8,Officer.Rider),(riders.leader,riders.captain),"One division each");
            var copy=Reload(w);
            Assert.AreEqual(3,copy.formation[0].leader);
            Say(w,Notables.Friend(2),"We part ways");
            Assert.AreEqual((0,Officer.None),(foot.leader,foot.captain));
            // Captains from before companions could lead are given a name.
            var old=Still();old.warden=true;old.formation[0].captain=Officer.Protector;
            Assert.AreEqual(3,Reload(old).formation[0].leader);
        }

        [Test]
        public void RecruitsKeepTheirPeople()
        {
            var w=Still();
            w.troops=new Roster(6,0);w.peaceUntil=new[]{0,99,99};
            Assert.AreEqual(House.Tide,w.Kin(0));Assert.AreEqual("",w.Mix(0));
            w.here=12;w.Site.stock=9;w.renown=200;
            for(int i=0;i<4;i++) w.Hire(0);
            Assert.AreEqual(10,w.troops.foot,w.message);
            Assert.AreEqual(4,w.roots[(int)House.Thorn*4]);
            StringAssert.Contains("Thorn 4",w.Mix(0));
            w.here=13;w.Site.stock=9;for(int i=0;i<3;i++) w.Hire(1);
            Assert.AreEqual(House.Ash,w.Kin(1),"Most of the archers come from there");
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreEqual(6*8,plan.mix[0]);Assert.AreEqual(4*8,plan.mix[(int)House.Thorn*4]);
            // Losses and new trades are counted.
            w.troops.foot=5;w.Blend(w.side);
            Assert.AreEqual(5,Enumerable.Range(0,4).Sum(h=>w.roots[h*4]));
            w.drill=5;w.Promote(1);w.Blend(w.side);
            Assert.AreEqual(4,Enumerable.Range(0,4).Sum(h=>w.roots[h*4]));Assert.AreEqual(4,Enumerable.Range(0,4).Sum(h=>w.roots[h*4+1]));
            CollectionAssert.AreEqual(w.roots,Reload(w).roots);
        }

        static Marches Conqueror(int site)
        {
            var w=Still();
            w.troops=new Roster(40,10);w.here=site;w.afield=false;w.peaceUntil=new int[3];
            w.Finish(Operation.Claim,true,5,0,None);
            Quiet(w);
            Assert.AreEqual(w.side,w.Site.owner);
            Assert.IsTrue(w.Deciding);
            return w;
        }
        [Test]
        public void AConquerorChoosesOnce()
        {
            var spared=Conqueror(18);int loyal=spared.loyal[18];
            spared.Spare();
            Assert.Greater(spared.loyal[18],loyal);Assert.IsFalse(spared.Deciding);
            var looted=Conqueror(18);int crowns=looted.crowns;
            looted.Plunder();
            Assert.Greater(looted.crowns,crowns);Assert.Less(looted.loyal[18],loyal);
            crowns=looted.crowns;looted.Plunder();
            Assert.AreEqual(crowns,looted.crowns,"There is nothing left to take");
            var ruined=Conqueror(18);
            ruined.Ruin();
            Assert.IsTrue(ruined.Burned(18));Assert.AreEqual(0,ruined.Yield(18));Assert.AreEqual(1,ruined.Site.prosperity);
            var left=Conqueror(18);
            Rest(left,2);
            Assert.IsFalse(left.Deciding,"The moment passes");
        }

        [Test]
        public void UnhappyTownsRevolt()
        {
            var w=Conqueror(18);
            w.Plunder();
            w.here=0;w.places[18].troops=3;w.loyal[18]=2;w.standing[18]=-30;w.tax=3;
            int days=0;
            while(w.places[18].owner==w.side && days++<40) Rest(w);
            Assert.AreEqual(House.Thorn,w.places[18].owner,"It returns to its own people");
            // Soldiers, bread and a governor prevent it.
            w=Conqueror(18);
            w.marshal=true;w.Plunder();
            int before=w.loyal[18];
            w.Feed();Assert.AreEqual(before+12,w.loyal[18],w.message);
            w.Feed();Assert.AreEqual(before+12,w.loyal[18],"Once a week");
            int heading=w.Devotion(18);
            w.warden=true;w.governor[18]=2;
            Assert.Greater(w.Devotion(18),heading);
            w.places[18].troops=30;w.here=0;
            for(int i=0;i<30;i++){Rest(w);w.places[18].troops=30;}
            Assert.AreEqual(w.side,w.places[18].owner);
            Assert.AreEqual(w.loyal[18],Reload(w).loyal[18]);
        }

        [Test]
        public void MercenariesServeWhoeverPays()
        {
            var w=Still();
            var c=w.companies[1];
            w.here=c.at;w.afield=false;w.peaceUntil=new[]{99,99,99};
            CollectionAssert.Contains(w.PeopleHere(),Marches.CompanyBase+1);
            int crowns=w.crowns,price=w.Hireling(c);
            Say(w,Marches.CompanyBase+1,"Ride with me");
            Assert.AreEqual((1,crowns-price),(c.hired,w.crowns));
            CollectionAssert.Contains(w.Followers(),Marches.CompanyBase+1);
            var plan=new BattlePlan();
            int own=w.troops.Total,men=c.men.Total;
            w.here=0;Assert.IsTrue(w.Plan(Operation.Patrol,plan));
            Assert.AreEqual(own+men,plan.friends.Total);
            w.Finish(Operation.Patrol,true,3,0,new Roster(8,0));
            Assert.Less(c.men.Total,men,"They share the losses");
            var copy=Reload(w);
            Assert.AreEqual((1,c.men.Total),(copy.companies[1].hired,copy.companies[1].men.Total));
            Rest(w,Marches.Enlistment+1);
            Assert.AreEqual(0,c.hired);
            Assert.AreEqual(SiteType.Town,w.places[c.at].type);
            // Lords hire them too, and give back whoever survives.
            var war=new Marches{quietUntil=9999,crowns=5000};
            bool hired=false;
            for(int i=0;i<150 && !hired;i++){Quiet(war);war.Rest();hired=war.companies.Any(x=>x.hired>1);}
            Assert.IsTrue(hired,"No house ever paid for help");
            for(int i=0;i<20;i++){Quiet(war);war.Rest();}
            foreach(var x in war.companies) Assert.Greater(x.men.Total,0);
        }

        [Test]
        public void AClaimantCanBePutOnTheThrone()
        {
            foreach(int h in new[]{0,1,2})
            {
                var w=Still(20);
                foreach(var l in w.lords){l.men=10;l.held=0;}
                int who=Marches.ClaimBase+h;
                int exile=Enumerable.Range(0,Marches.Sites).First(s=>{w.here=s;return w.PeopleHere().Contains(who);});
                w.here=exile;
                w.renown=10;Say(w,who,"I will help");Assert.AreEqual(0,w.cause);
                w.renown=80;Say(w,who,"I will help");Assert.AreEqual(0,w.cause,"Such things are asked twice");
                Say(w,who,"Yes.");
                Assert.AreEqual(h+1,w.cause,w.message);
                Assert.AreEqual((House.Free,false),(w.side,w.unsworn));
                Assert.IsTrue(w.AtWar(House.Free,(House)h));
                Assert.AreEqual(2,w.lords.Count(l=>l.house==House.Free),"Somebody goes first");
                Assert.AreEqual(h+1,Reload(w).cause);
                StringAssert.Contains(w.places[w.Stronghold(h)].name,w.StoryGoal);
                foreach(var l in w.lords){l.men=0;l.held=99;}
                foreach(int s in Enumerable.Range(0,Marches.Sites).Where(s=>(int)Marches.Origin(s)==h && !Marches.Capital(s))) w.places[s].owner=House.Free;
                Rest(w);
                Assert.AreEqual((0,(House)h,true,10),(w.cause,w.side,w.marshal,w.ending));
                Assert.IsTrue(w.finale);
                Assert.IsFalse(w.places.Any(p=>p.owner==House.Free));
                Assert.IsFalse(w.lords.Any(l=>l.house==House.Free));
                Assert.AreEqual(2,w.Epilogue.Length);
                for(int s=0;s<Marches.Sites;s++){w.here=s;CollectionAssert.DoesNotContain(w.PeopleHere(),who);}
                Assert.AreEqual(1<<h,Reload(w).crowned);
            }
        }

        [Test]
        public void BooksTeachOnce()
        {
            var w=Still();
            w.here=0;w.afield=false;
            int book=Enumerable.Range(0,Marches.Books.Length).First(w.OnShelf),elsewhere=Enumerable.Range(0,Marches.Books.Length).First(b=>!w.OnShelf(b));
            w.BuyBook(elsewhere);Assert.IsFalse(w.Owns(elsewhere));
            int skill=w.Skill(book);
            w.BuyBook(book);
            Assert.AreEqual(book,w.reading);
            for(int i=0;i<Marches.BookDays;i++) {Assert.IsFalse(w.Knows(book));Rest(w);}
            Assert.IsTrue(w.Knows(book));Assert.GreaterOrEqual(w.Skill(book),skill+1);
            w.Open(book);Assert.AreEqual(-1,w.reading);
            Assert.IsTrue(Reload(w).Knows(book));
        }

        [Test]
        public void TheRecordCountsEverything()
        {
            var w=Conqueror(18);
            Assert.AreEqual((1,1,5),(w.tally.won,w.tally.conquered,w.tally.downed));
            w.here=0;
            w.Finish(Operation.Patrol,false,2,0,new Roster(6,0));
            Assert.AreEqual((1,7),(w.tally.lost,w.tally.downed));Assert.Greater(w.tally.buried,0);
            Assert.IsTrue(w.Yard);
            w.sparring=2;int crowns=w.crowns,day=w.day;
            var plan=new BattlePlan();
            Assert.IsTrue(w.Plan(Operation.Spar,plan),w.message);
            Assert.AreEqual((Goal.Duel,0,2),(plan.goal,plan.waves,plan.yard));
            w.Finish(Operation.Spar,true,1,0,None);
            Assert.AreEqual((crowns+Marches.SparPay(2),day,1),(w.crowns,w.day,w.tally.bouts));
            Assert.IsFalse(w.Yard,"One bout a day");
            Assert.AreEqual(1,Reload(w).tally.conquered);
        }

        [Test]
        public void TheMapReachesFurther()
        {
            var w=new Marches();
            Assert.AreEqual(24,w.places.Length);Assert.AreEqual(18,w.lords.Length);
            foreach(House h in new[]{House.Tide,House.Thorn,House.Ash})
            {
                Assert.AreEqual(8,w.places.Count(p=>p.owner==h));Assert.AreEqual(6,w.lords.Count(l=>l.house==h));
            }
            for(int i=0;i<Marches.Sites;i++)
            {
                Assert.IsTrue(Marches.LandAt(Marches.Map[i]) is not (Land.Deep or Land.Water),w.places[i].name+" stands in the water");
                Assert.IsTrue(Enumerable.Range(0,Marches.Sites).Any(o=>Marches.Linked(i,o)),w.places[i].name+" has no road");
                Assert.Less(w.DaysTo(Marches.Map[i]),12,w.places[i].name+" cannot be reached");
                for(int o=0;o<i;o++) Assert.Greater(Vector2.Distance(Marches.Map[i],Marches.Map[o]),55,w.places[i].name+" and "+w.places[o].name);
            }
            foreach(var l in w.lords) Assert.AreEqual(l.house,w.places[l.at].owner,l.name);
            Assert.AreEqual(1,w.Holds,"Only the old keeps count for the war");
            // Houses that shrink raise more men.
            Assert.AreEqual(0,w.Desperate(House.Ash));
            foreach(int s in Enumerable.Range(0,Marches.Sites).Where(s=>w.places[s].owner==House.Ash).Skip(2)) w.places[s].owner=House.Tide;
            Assert.AreEqual(3,w.Desperate(House.Ash));Assert.AreEqual(0,w.Desperate(House.Free));
        }

        [Test]
        public void CampaignsFromTheSmallerMapGainTheNewLand()
        {
            var w=new Marches{day=40,crowns=444};
            var small=JsonUtility.FromJson<Marches>(JsonUtility.ToJson(w));
            T[] Cut<T>(T[] a,int n=15)=>a.Take(n).ToArray();
            small.places=Cut(w.places);small.places[1].owner=House.Ash;small.standing=Cut(w.standing);small.fief=Cut(w.fief);
            small.grant=Cut(w.grant);small.governor=Cut(w.governor);small.works=Cut(w.works);small.rising=Cut(w.rising);small.ready=Cut(w.ready);
            small.shops=Cut(w.shops);small.glut=Cut(w.glut,15*Marches.Goods);small.posted=Cut(w.posted);small.burned=Cut(w.burned);small.swords=Cut(w.swords);
            small.stores=Cut(w.stores,15*Marches.Goods);small.quotes=Cut(w.quotes,15*Marches.Goods);small.marketDays=Cut(w.marketDays);small.processGoods=Cut(w.processGoods);
            small.lords=Cut(w.lords,9);small.heroes=Cut(w.heroes,4);small.lords[3].favor=33;
            // A companion with land of their own was the tenth lord.
            Array.Resize(ref small.lords,10);small.lords[9]=JsonUtility.FromJson<Lord>(JsonUtility.ToJson(small.lords[0]));small.lords[9].name="Sela";small.lords[9].hero=1;
            var grown=Reload(small);
            Assert.AreEqual((24,19,12),(grown.places.Length,grown.lords.Length,grown.heroes.Length));
            Assert.AreEqual((444,40,House.Ash,33),(grown.crowns,grown.day,grown.places[1].owner,grown.lords[3].favor));
            Assert.AreEqual("Sela",grown.lords[9].name);
            Assert.AreEqual(19,grown.lords.Select(l=>l.name).Distinct().Count());
            for(int i=0;i<30;i++){Quiet(grown);grown.Rest();}
            Assert.AreEqual(19,Reload(grown).lords.Length);
        }
    }

    // Whatever the new people say, and every message their answers lead to, in every language.
    public class CompanyWordsTests
    {
        static void Hear(Marches w,int who)
        {
            int n=w.Converse(who).Replies.Count;
            Words.Say(w.NameOf(who));Words.Say(w.TitleOf(who));Words.Say(w.Converse(who).Line);
            for(int i=0;i<n;i++)
            {
                var copy=JsonUtility.FromJson<Marches>(JsonUtility.ToJson(w));
                foreach(int again in new[]{0,1})
                {
                    var talk=copy.Converse(who);
                    if(i>=talk.Replies.Count) break;
                    Words.Say(talk.Line);Words.Say(talk.Replies[i].text);
                    talk.Replies[i].act();
                    Words.Say(copy.message);Words.Say(copy.StoryGoal);
                    foreach(string news in copy.news) Words.Say(news);
                }
            }
        }
        static void Do(Func<Marches> make,params Action<Marches>[] acts)
        {
            foreach(var act in acts)
            {
                var w=make();act(w);Words.Say(w.message);
                foreach(string news in w.news) Words.Say(news);
                foreach(var c in w.contracts) Words.Say(w.Describe(c));
            }
        }

        [Test]
        public void EveryNewPhraseIsTranslated()
        {
            try
            {
                for(int language=1;language<Words.Languages.Length;language++)
                {
                    Words.Choose(language);
                    for(int id=0;id<Marches.Friends;id++) foreach(int day in new[]{12,15,18,22}) foreach(int mood in new[]{10,60,90})
                    {
                        var w=new Marches{day=day,crowns=mood==10?20:900};
                        Hear(w,Notables.Friend(id));
                        w.crowns=9000;for(int i=0;i<Marches.Friends;i++) w.Companion(i);
                        Words.Say(w.message);
                        w.heroes[id].mood=mood;w.crowns=mood==10?20:900;
                        Hear(w,Notables.Friend(id));
                        for(int i=0;i<6;i++){w.Entitle(id);Words.Say(w.message);}
                        w.governor[0]=id;Hear(w,Notables.Friend(id));
                    }
                    foreach(int crowns in new[]{10,5000}) for(int c=0;c<3;c++) foreach(int hired in new[]{0,1})
                    {
                        var w=new Marches{day=22,crowns=crowns};w.companies[c].hired=hired;w.companies[c].until=crowns==10?24:31;
                        Hear(w,Marches.CompanyBase+c);
                        w.companies[(c+1)%3].hired=1;Hear(w,Marches.CompanyBase+c);
                    }
                    for(int h=0;h<3;h++) foreach(int renown in new[]{10,90})
                    {
                        var w=new Marches{day=22,renown=renown};
                        Hear(w,Marches.ClaimBase+h);
                        w=new Marches{day=22,renown=renown,side=House.Free,cause=h+1};
                        Hear(w,Marches.ClaimBase+h);
                        w.places[w.Stronghold(h)].owner=House.Free;Words.Say(w.StoryGoal);
                    }
                    Marches Taken()
                    {
                        var w=new Marches{day=12,crowns=900,here=18,marshal=true,quietUntil=99,troops=new Roster(30,5)};
                        w.cargo[0]=20;w.Finish(Operation.Claim,true,5,0,new Roster(0,0));w.foe=-1;w.ambush=0;return w;
                    }
                    Do(Taken,w=>w.Spare(),w=>w.Plunder(),w=>w.Ruin(),w=>w.Feed(),w=>{w.Feed();w.Feed();},w=>{w.cargo[0]=0;w.Feed();},w=>w.Punish(),
                        w=>{w.troops=new Roster(0,0);w.Punish();},w=>{w.loyal[18]=95;w.Feed();},w=>{w.afield=true;w.Feed();},
                        w=>{w.Plunder();w.places[18].troops=2;w.loyal[18]=0;w.here=0;for(int i=0;i<12;i++){w.foe=-1;w.ambush=0;w.cargo[0]=20;w.Rest();}});
                    Marches Town()=>new Marches{day=12,crowns=900,quietUntil=99};
                    for(int b=0;b<Marches.Books.Length;b++)
                    {
                        int book=b;Words.Say(Marches.Books[b]);
                        Do(Town,w=>w.BuyBook(book),w=>{w.library=255;w.Open(book);},w=>{w.library=255;w.reading=(book+1)%8;while(!w.OnShelf(book) && w.day<200) w.day++;w.library=255&~(1<<book);w.BuyBook(book);},
                            w=>{w.library=255;w.Open(book);w.leafed=Marches.BookDays-1;w.cargo[0]=20;w.Rest();});
                    }
                    foreach(int target in new[]{1,2}) foreach(Errand kind in Enum.GetValues(typeof(Errand)))
                        Do(Town,w=>w.contracts.Add(new Contract{kind=kind,giver=0,target=target,amount=1,due=30,reward=60}));
                    foreach(int favor in new[]{-20,60}) for(int lord=0;lord<4;lord++) foreach(int men in new[]{2,70})
                    {
                        var w=Town();w.lords[lord].favor=favor;w.lords[lord].men=men;
                        w.contracts.Add(new Contract{kind=Errand.Debt,giver=Marches.LordBase+(lord+1)%4,target=lord,amount=1,due=30,reward=60});
                        Hear(w,Marches.LordBase+lord);
                    }
                    for(int day=1;day<40;day++) foreach(int who in new[]{0,2,9,Marches.LordBase,Marches.LordBase+4}) Hear(new Marches{day=day},who);
                    Do(Town,w=>{w.contracts.Add(new Contract{kind=Errand.Train,giver=0,target=0,item=2,amount=1,due=30,reward=60});w.Rest();},
                        w=>{w.contracts.Add(new Contract{kind=Errand.Scout,giver=0,target=0,amount=1,due=30,reward=60});w.Travel(1);},
                        w=>{w.sparring=1;w.Finish(Operation.Spar,true,1,0,new Roster(0,0));},w=>w.Finish(Operation.Spar,false,0,0,new Roster(0,0)),
                        w=>{w.sparDay=w.day;w.sparSite=0;w.Plan(Operation.Spar,new BattlePlan());},
                        w=>{w.companies[0].hired=1;w.companies[0].until=12;w.Rest();},w=>{w.companies[0].hired=1;w.companies[0].until=40;w.companies[0].men=new Roster(1,0);w.Rest();},
                        w=>{for(int i=0;i<Marches.Friends;i++) w.Companion(i);w.crowns=900;foreach(var h in w.heroes) h.mood=8;w.Rest();},
                        w=>{w.crowns=9000;for(int i=0;i<Marches.Friends;i++) w.Companion(i);foreach(var h in w.heroes) h.mood=36;for(int i=0;i<8;i++){w.foe=-1;w.ambush=0;w.cargo[0]=20;w.crowns=900;w.Rest();}},
                        w=>{w.Hire(0);},w=>{w.day=20;w.renown=90;w.cause=1;w.side=House.Free;foreach(var p in w.places) if(p.owner==House.Tide) p.owner=House.Free;w.Rest();foreach(string s in w.Epilogue) Words.Say(s);});
                    for(int h=0;h<4;h++) Words.Say(Marches.PeopleName((House)h));
                    foreach(int mood in new[]{10,40,60,90}){Words.Say(Marches.MoodOf(mood));Words.Say(Marches.Humor(mood));}
                    foreach(Act a in Enum.GetValues(typeof(Act))) Words.Say(Marches.ActName(a));
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.temporaryCachePath,"briar-missing-words.txt"),Words.Missing.OrderBy(s=>s));
                    Assert.IsEmpty(Words.Missing,string.Join("\n",Words.Missing.Take(200)));
                }
            }
            finally{Words.Choose(Options.Language);}
        }
    }

    public partial class BattleTests
    {
        [UnityTest]
        public IEnumerator RidersChargeThroughAndTurn()
        {
            game.Plan.goal=Goal.Rout;game.Plan.region=Region.Ford;
            Skirmishers(new Roster(0,0,10,0),new Roster(16,0));
            game.Player.Teleport(game.Field.Point(0,-game.Field.Radius*.8f),0);
            game.Issue(Group.All,Order.Charge,Vector3.zero);
            var riders=game.Units.Where(u=>u.Team==Company.Guard && u.Job==Role.Cavalry).ToArray();
            var passes=new HashSet<(Fighter,Pass)>();
            int close=0,slow=0;
            for(int i=0;i<2400 && game.Playing;i++)
            {
                Tick(1);game.Player.Heal(200);
                foreach(var u in riders) if(u.Present && u.Mounted)
                {
                    passes.Add((u,u.Brain.Pass));
                    if(!game.Units.Any(e=>e.Team==Company.Raider && e.Present && (e.Position-u.Position).sqrMagnitude<36)) continue;
                    close++;if(u.Speed<2) slow++;
                }
            }
            Assert.Greater(close,200,"They never met");
            Assert.GreaterOrEqual(passes.Count(p=>p.Item2==Pass.Through),6,"Most riders go through the ranks");
            Assert.GreaterOrEqual(passes.Count(p=>p.Item2==Pass.Wheel),4,"and turn for another charge");
            Assert.Less((float)slow/close,.45f,"They do not stop to fence");
            yield return null;
        }

        [UnityTest]
        public IEnumerator HorseArchersKeepTheirDistance()
        {
            game.Plan.goal=Goal.Rout;game.Plan.region=Region.Ford;game.Plan.deploy=true;
            var kit=game.Plan.formation[2];
            kit.missile=Launcher.Bow;kit.weapon=Weapon.Sword;
            kit.field=new FieldKit{chosen=true,reserve=Art.Rally,second=Carry.Launcher,third=Carry.Ammunition};
            Skirmishers(new Roster(0,0,6,0),new Roster(10,0));
            game.Player.Teleport(game.Field.Point(0,-game.Field.Radius*.8f),0);
            game.Issue(Group.All,Order.Charge,Vector3.zero);
            var riders=game.Units.Where(u=>u.Team==Company.Guard && u.Job==Role.Cavalry).ToArray();
            Assert.IsTrue(riders.All(Skirmish.Harries),"They carry bows");
            int shots=riders.Sum(u=>u.Shots);
            float nearest=0;int n=0;
            for(int i=0;i<1500 && game.Playing;i++)
            {
                Tick(1);game.Player.Heal(200);
                if(i<600) continue;
                foreach(var u in riders) if(u.Present && Skirmish.Harries(u))
                {
                    var foes=game.Units.Where(e=>e.Team==Company.Raider && e.Present).ToArray();
                    if(foes.Length>0){nearest+=foes.Min(e=>Vector3.Distance(e.Position,u.Position));n++;}
                }
            }
            Assert.Less(riders.Sum(u=>u.Shots),shots-10,"They shoot from the saddle");
            Assert.Greater(nearest/Mathf.Max(1,n),7,"and do not ride into the spears");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShieldsGoUpUnderArrows()
        {
            game.Plan.goal=Goal.Rout;game.Plan.region=Region.Ford;game.Plan.difficulty=Temper.Veteran;
            Skirmishers(new Roster(0,16),new Roster(14,0));
            game.Issue(Group.All,Order.Hold,game.Player.Position);
            bool raised=false,wall=false;
            for(int i=0;i<1500 && game.Playing;i++)
            {
                Tick(1);game.Player.Heal(200);
                raised|=game.Units.Count(u=>u.Team==Company.Raider && u.Present && u.Blocking && u.Brain.Cover>0)>=3;
                wall|=game.OpponentPlan.Contains("Shieldwall");
            }
            Assert.IsTrue(raised,"Nobody raised a shield");
            Assert.IsTrue(wall,"Their commander knows the shieldwall");
            yield return null;
        }

        // A campaign battle in which companions lead divisions.
        Marches Expedition(Action<Marches> change)
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.unguided=true;w.quietUntil=999;w.crowns=3000;w.renown=60;w.morale=70;w.cargo[0]=20;
            w.troops=new Roster(14,8,6,0);
            change(w);
            game.Depart(Operation.Patrol);
            Assert.AreEqual(Phase.Fighting,game.State,w.message);
            return w;
        }

        [UnityTest]
        public IEnumerator CaptainsTrainAndLeadTheirDivisions()
        {
            Expedition(w=>{w.Companion(5);w.Companion(1);w.Promote(w.formation[0]);w.Promote(w.formation[0]);w.formation[0].leader=6;w.formation[0].captain=Officer.Protector;w.formation[1].leader=2;w.formation[1].captain=Officer.Marksman;});
            var chief=game.Chief(Group.Foot);
            Assert.IsNotNull(chief);Assert.AreEqual("Dorrin",chief.Title);
            Assert.AreEqual(Group.Foot,chief.Under);
            Assert.AreEqual("Orin",game.Chief(Group.Bows).Title);
            var men=game.Units.Where(u=>u.Team==Company.Guard && u.Division==Group.Foot && u.Champion<0 && u!=game.Player).ToArray();
            Assert.IsTrue(men.All(u=>u.MaxHealth>=95),"A protector hardens the foot");
            float front=men.Average(u=>u.Position.z);
            Assert.Greater(chief.Position.z,front,"A captain stands in front");
            game.HandOver(Group.Foot);
            Assert.IsTrue(game.Orders(Group.Foot).Led);Assert.IsFalse(game.Orders(Group.Bows).Led);
            float before=men.Average(u=>u.Position.z);
            for(int i=0;i<900 && game.Playing;i++){Tick(1);game.Player.Heal(200);}
            if(game.Playing) Assert.Greater(men.Average(u=>u.Position.z),before+4,"The foot marches without the player");
            game.Issue(Group.Foot,Order.Hold,game.Player.Position);
            Assert.IsFalse(game.Orders(Group.Foot).Led,"An order takes the command back");
            if(chief.Present)
            {
                var near=men.First(u=>u.Present);float courage=near.Courage;
                foreach(var u in game.Units) if(u.Team==Company.Raider && u.Present){for(int i=0;i<40 && chief.Alive;i++) game.Damage(u,chief,60,Wound.Cut,Zone.Torso,Line.High);break;}
                Assert.IsNull(game.Chief(Group.Foot));
                Assert.Less(near.Courage,courage-5,"The division takes it badly");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SoldiersFightAsTheirOwnPeople()
        {
            var w=Expedition(x=>{x.troops=new Roster(18,0);x.Blend(House.Tide);for(int i=0;i<16;i++) x.roots[i]=0;x.roots[(int)House.Ash*4]=9;x.roots[(int)House.Tide*4]=9;});
            var men=game.Units.Where(u=>u.Team==Company.Guard && u.Division==Group.Foot && u!=game.Player).ToArray();
            Assert.AreEqual(9,men.Count(u=>u.Folk==House.Ash),2.1);
            Assert.AreEqual(1,men.Select(u=>u.Cloth).Distinct().Count(),"One company, one color");
            Assert.IsTrue(men.Any(u=>u.Folk==House.Ash && u.Gear.weapon==Weapon.Maul),"Ash arms");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PracticeBoutsAndManhuntsArePlayed()
        {
            game.ChooseSlot(1);
            var w=game.World;
            w.quietUntil=999;w.here=0;w.sparring=2;
            game.Depart(Operation.Spar);
            Assert.AreEqual(Phase.Fighting,game.State,w.message);
            Assert.AreEqual(1,game.Count(Company.Raider));Assert.AreEqual(1,game.Count(Company.Guard));
            var rival=Foe();
            for(int i=0;i<60 && rival.Alive;i++) game.Damage(game.Player,rival,60,Wound.Blunt,Zone.Torso,Line.High);
            Tick(120);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(1,game.World.tally.bouts);
            yield return Reload();
            game.ChooseSlot(1);w=game.World;w.quietUntil=999;w.here=9;w.afield=false;
            w.contracts.Add(new Contract{kind=Errand.Fugitive,giver=0,target=9,amount=1,due=99,reward=90});
            game.Depart(Operation.Manhunt);
            Assert.AreEqual(Phase.Fighting,game.State,w.message);
            Assert.LessOrEqual(game.Count(Company.Guard),4);
        }

        // Every new page and choice in a state that shows as much as possible.
        IEnumerator CompanyTour(Action<string> seen)
        {
            IEnumerator Shot(string name){yield return null;yield return null;seen("company-"+name);}
            game.ChooseSlot(1);
            var w=game.World;
            w.unguided=true;w.day=23;w.quietUntil=999;w.marshal=true;w.renown=120;w.crowns=6000;w.cargo[0]=20;w.troops=new Roster(26,12,8,4);
            void Calm(){w.foe=-1;w.ambush=0;w.bands.Clear();w.travelers.Clear();w.cargo[0]=20;}
            Press("Campaign");Press("Marches");
            yield return Shot("map");
            Press("Whole map");
            yield return Shot("map-whole");
            Press("Close view");
            for(int i=0;i<Marches.Friends;i++) if(i!=9) w.Companion(i);
            w.crowns=6000;w.heroes[1].mood=22;w.heroes[7].mood=85;
            w.roots[(int)House.Thorn*4]=8;w.roots[(int)House.Tide*4]=18;w.roots[(int)House.Ash*4+2]=6;w.roots[(int)House.Thorn*4+2]=2;
            Press("Company");
            yield return Shot("company");
            Press("Formation");
            for(int i=0;i<4;i++) w.Promote(w.formation[i]);
            Press("Apply deployment");Press("Company");Press("Formation");
            yield return Shot("formation");
            Press("Apply deployment");Press("Company");Press("Companions");Press("Ansgar");
            yield return Shot("companion");
            Press("Office");Press("Orin");Press("Talk");
            yield return Shot("unhappy");
            Press("What do you");Press("Farewell");
            Press("Pack");
            yield return Shot("pack");
            Press("Company");Press("Field equipment");
            yield return Shot("kit");
            Press("Back");Press("People");
            yield return Shot("people");
            Press("Captain");
            yield return Shot("captain");
            Press("Books");
            yield return Shot("books");
            Press("Buy");
            yield return Shot("books-reading");
            Press("Back");Press("Record");
            yield return Shot("record");
            Press("Back");
            // A conquest.
            w.here=18;w.afield=false;w.peaceUntil=new int[3];
            w.Finish(Operation.Claim,true,5,0,new Roster(0,0));Calm();
            Press("Marches");
            yield return Shot("conquest");
            Press("Plunder");Calm();
            Press("Holdings");Press("Harrowgate");
            yield return Shot("holdings");
            Press("Give bread");
            for(int i=0;i<Marches.Sites;i++) w.places[i].owner=w.side;
            Press("Holdings");
            yield return Shot("holdings-many");
            Press("More");
            // Mercenaries and claimants.
            var c=w.companies[0];w.here=c.at;Press("People");Press("Captain Hesper");
            yield return Shot("mercenaries");
            Press("Ride with me");Press("Farewell");
            Press("People");
            yield return Shot("people-hired");
            for(int s=0;s<Marches.Sites;s++){w.here=s;if(w.PeopleHere().Contains(Marches.ClaimBase+1)) break;}
            Press("People");Press("Rurik");
            yield return Shot("claimant");
            Press("I will help");Press("Yes");
            yield return Shot("claimant-joined");
            Press("Farewell");Press("Council");
            yield return Shot("council");
            Press("Marches");Press("Help");
            foreach(string topic in new[]{"The company","Companions","Conquest and revolt","In battle","Taking land","Growing stronger","Lords and wars","Money and crime"}) {Press(topic);yield return Shot("help-"+topic.ToLowerInvariant().Replace(' ','-'));}
            Press("Encyclopedia");
            yield return Shot("almanac");
            Press("Back");Press("Back to the map");
        }

        [UnityTest]
        public IEnumerator TheCompanyPagesCanBeShownInAnotherLanguage()
        {
            int language=Options.Language;float size=Options.Text;
            var missing=new SortedSet<string>();
            try
            {
                Options.Language=1;Options.Text=1.2f;
                yield return Reload();
                yield return CompanyTour(_=>missing.UnionWith(Words.Missing));
                foreach(string s in new[]{"Foot   /   Dorrin leads","Foot   /   The sergeants lead","Bows   /   You have the command","Riders   /   Ansgar rallies them","Mystics   /   Fenn has fallen","Practice bout","Shieldwall","Square against horses"}) Words.Say(s);
                missing.UnionWith(Words.Missing);
                System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.temporaryCachePath,"briar-missing-company.txt"),missing);
                Assert.IsEmpty(missing,string.Join("\n",missing.Take(200)));
            }
            finally
            {
                Options.Language=language;Options.Text=size;
                Words.Choose(language);
            }
        }

        [UnityTest]
        public IEnumerator CompanyPreviews()=>Render(CompanyFrames);
        IEnumerator CompanyFrames()
        {
            yield return Reload();
            yield return CompanyTour(Capture);
            yield return Reload();
            Expedition(w=>{w.troops=new Roster(26,12,10,4);w.Companion(5);w.Companion(4);w.Companion(7);for(int i=0;i<3;i++) w.Promote(w.formation[i]);});
            Tick(30);yield return null;Capture("company-captains");
            game.HandOver(Group.Riders);
            for(int i=0;i<420 && game.Playing;i++){Tick(1);game.Player.Heal(200);}
            yield return null;Capture("company-riders");
            yield return Reload();
            game.ChooseSlot(1);game.World.quietUntil=999;game.World.here=0;game.World.sparring=2;
            game.Depart(Operation.Spar);Tick(20);yield return null;Capture("company-yard");
        }
    }
}
