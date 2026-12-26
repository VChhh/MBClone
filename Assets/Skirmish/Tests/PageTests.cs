using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    // Opens the pages for perks, parties, prisoners, caravans, loot, copies and the encyclopedia.
    // The same tour checks the translation and takes the optional screenshots.
    public partial class BattleTests
    {
        IEnumerator Tour(System.Action<string> show)
        {
            // One run reports every missing button.
            var lost=new List<string>();
            string stop="start";
            bool readable=true;
            IEnumerator Shot(string name)
            {
                yield return null;
                show(name);
                // Whatever the pages did must also survive a save.
                if(readable && game.World!=null)
                {
                    string file=Path.Combine(Chronicle.Folder,"tour.json");
                    Chronicle.Save(file,game.World);
                    try{Chronicle.Read(file);}
                    catch(System.Exception e){readable=false;lost.Add($"Cannot read the campaign between {stop} and {name}: {e.Message}");}
                    File.Delete(file);
                }
                stop=name;
            }
            void Press(string name)
            {
                var buttons=Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None);
                if(buttons.Any(b=>b.name.StartsWith(name))) BattleTests.Press(name);
                else lost.Add($"{name}, after {stop}: {Said()} | "+string.Join(", ",buttons.Take(24).Select(b=>b.name)));
            }
            string Said()=>game.World==null?"":game.World.message;
            game.ChooseSlot(1);
            var w=game.World;
            Press("Campaign");
            for(int i=0;i<2;i++) Press(w.unsworn?"Independent":"House Tide");
            yield return Shot("origin");
            Press(w.unsworn?"Independent":"House Tide");
            yield return Shot("origin-independent");
            Press("Begin");
            w.quietUntil=99;w.learned=Lesson.All;

            // An independent captain, for hire.
            w.unsworn=true;w.crowns=900;w.renown=20;
            Press("Council");
            yield return Shot("council-independent");
            Hud.Chart();
            w.HireOut(House.Thorn);
            Assert.IsTrue(w.Hired,w.message);
            Press("Council");
            yield return Shot("council-hired");
            Press("Break the contract");
            w.unsworn=false;w.side=House.Tide;w.hiredUntil=0;w.employer=0;
            w.offer=1;w.offerCrowns=120;w.offerEnds=w.day+3;
            Press("Council");
            yield return Shot("council-peace");
            w.offerCrowns=-80;Press("Council");Press("Refuse");
            w.offer=-1;
            // Envoys, votes and an ally's call.
            int[] calm=w.peaceUntil;
            w.peaceUntil=new[]{0,w.day+9,0};w.regard=new[]{0,45,-12};w.crowns=4000;
            foreach(var l in w.lords) l.held=0;
            Press("Envoys");
            yield return Shot("envoys");
            Press("Law   /");Press("Land   /");Press("Gift");
            Press("Trade");
            yield return Shot("envoys-vote");
            Press("Persuade");Press("Call the vote");
            yield return Shot("envoys-pact");
            w.councilDay=0;w.alliedUntil[1]=w.day+30;w.call=1;w.callOn=2;w.callEnds=w.day+3;w.marshal=true;
            w.motion=Motion.War;w.subject=2;w.asker=1;w.voteEnds=w.day+2;w.peaceUntil[2]=w.day+5;
            Press("Back");Press("Envoys");
            yield return Shot("envoys-call");
            Press("Vote against");Press("Stay out");Press("Send them home");
            w.councilDay=0;Press("For   /");Press("Ask to grant");
            yield return Shot("envoys-land");
            Press("Withdraw");Press("Back");
            w.marshal=false;w.alliedUntil=new int[3];w.tradeUntil=new int[3];w.regard=new int[3];w.peaceUntil=calm;w.councilDay=0;w.call=-1;
            Press("Leave House");
            yield return Shot("council-parting");
            w.unsworn=false;w.side=House.Tide;

            int home=w.here;int truce=w.peaceUntil[1];w.peaceUntil[1]=0;
            w.here=5;w.Encamp();Press("Marches");Press("Siege terms");yield return Shot("terms");
            w.Decamp();w.here=home;w.peaceUntil[1]=truce;Press("Back");

            // Companions, garrisons and prisoners.
            w.healer=w.scout=w.warden=w.sage=true;w.renown=90;
            w.troops=new Roster(24,8,3,2);w.troops.veterans[0]=4;w.troops.elites[1]=2;
            for(int i=0;i<4;i++) w.heroes[i].level=2+i;
            Press("Company");
            yield return Shot("company");
            Press("Field book");yield return Shot("records");
            Press("Company affairs");yield return Shot("affairs");
            Press("Bodyguards");yield return Shot("bodyguards");
            Press("Company affairs");Press("Roll of honor");yield return Shot("memorial");
            Press("Company affairs");Press("Companion ties");yield return Shot("ties");
            Press("Company affairs");Press("Prisoner exchange");yield return Shot("exchange-offers");
            Press("Army service");yield return Shot("service");
            Press("One patrol");yield return Shot("term");
            Press("Five battles");
            w.lords[3].Grudge(3);
            Press("Rivalries");yield return Shot("rivals");
            w.lords[3].Grudge(-3);
            Press("Championship");yield return Shot("championship");
            Press("Back");Press("Companions");
            yield return Shot("companions");
            w.Entrust(2);w.crowns=900;
            Press("Back");Press("Companions");Press("Bram");
            yield return Shot("companions-party");
            Press("Exchange");
            yield return Shot("exchange");
            Press("Back");Press("Back");
            w.fief[w.here]=true;
            Press("Holdings");Press("Garrison");
            yield return Shot("garrison");
            Press("Back");
            w.captives=3;w.prisoner=4;w.lords[4].at=w.here;
            Press("Marches");
            yield return Shot("captured-lord");
            Press("Keep as a prisoner");
            Press("Company");Press("Prisoners");
            yield return Shot("prisoners");
            Press("Lock up here");
            Press("Back");
            w.prisoner=-1;

            // Trade.
            for(int i=0;i<Marches.Goods;i++) w.cargo[i]=1+i%3;
            Press("Market");
            yield return Shot("market");
            Press("Caravans");
            yield return Shot("caravans-none");
            foreach(var place in w.places.Where(p=>p.type==SiteType.Town)) place.owner=House.Tide;
            Press("Send a caravan");Press("Leader");
            yield return Shot("caravans");
            Press("Back");
            Press("Price book");Press("Cheese");
            yield return Shot("prices");
            Press("Back");
            w.OpenShop(Shop.Weavery);Press("Market");Press("Warehouse");
            yield return Shot("warehouse");
            Press("Back");Press("Forge");
            for(int i=0;i<2;i++){Press("Blade");Press("Grip");yield return Shot("forge-"+i);}
            w.cargo[1]=w.cargo[3]=6;Press("Make for pack");Press("Back");

            // The captain.
            w.gear.power=w.gear.skill=3;w.gear.riding=6;w.craft[0]=6;w.talents=2;
            Press("Captain");
            yield return Shot("captain");
            Press("Melee weapons");Press("Emberblade");
            yield return Shot("arms");
            Press("Ranged weapons");Press("Firepot");
            yield return Shot("arms-ranged");
            Press("Back");Press("Captain");
            Press("Perks");
            yield return Shot("perks");
            Press("Stout");Press("Lancer");Press("Banneret");
            yield return Shot("perks-taken");
            Press("Back");Press("Armor pieces");Press("Great helm");
            yield return Shot("armor-pieces");
            Press("Helm ");Press("Back");
            w.Finish(Operation.Patrol,true,20,0,new Roster(2,0));
            w.foe=-1;w.sortie=false;w.ambush=0;w.prisoner=-1;w.here=0;w.afield=false;
            Press("Pack");
            yield return Shot("pack");
            Press("Share the spoils");
            yield return Shot("spoils");
            Press(w.haul[0].Name);Press("Sell it all");Press("Back");

            // Copies.
            Press("Slot 1");
            yield return Shot("slots");
            Press("Saved copies");Press("Save here");
            yield return Shot("copies");
            Press("Save here");Press("Load");
            yield return Shot("copies-load");
            Press("Back");Press("Back");
            Press("Marches");

            // Encyclopedia.
            Press("Help");
            Press("In battle");
            yield return Shot("guide");
            Press("Encyclopedia");
            w.lords[3].seen=w.day;w.lords[3].count=22;w.lords[3].sx=100;
            foreach(string chapter in new[]{"Settlements","Lords","Houses","Soldiers","Goods","Weapons","Spells","Armor","Companions"})
            {
                Press(chapter);
                yield return null;
                var names=GameObject.Find("Encyclopedia").GetComponentsInChildren<UnityEngine.UI.Button>().Select(b=>b.name).Skip(9).Where(n=>n!="Back").ToArray();
                Assert.Greater(names.Length,2,chapter);
                foreach(string name in names)
                {
                    GameObject.Find("Encyclopedia").GetComponentsInChildren<UnityEngine.UI.Button>().Skip(9).First(b=>b.name==name).onClick.Invoke();
                    yield return null;
                }
                yield return Shot("book-"+chapter.ToLowerInvariant());
            }
            Press("Back");Press("Back to the map");

            // People on the road.
            w.travelers.Clear();
            foreach(bool trader in new[]{false,true})
                foreach(var house in new[]{House.Tide,House.Ash})
                {
                    var t=new Traveler{id=w.walked++,from=1,to=0,next=0,item=6,load=3,trader=trader,house=house};
                    t.At=w.Spot;w.travelers.Add(t);
                    w.greet=Marches.RoadBase+t.id;Hud.Chart();
                    yield return Shot("road-"+(trader?"trader-":"villager-")+house);
                    Press("Farewell");
                }
            w.burned[1]=w.day+4;
            Press("Marches");Press("Whole map");
            yield return Shot("map");
            Press("Close view");
            var savedSpot=w.Spot;
            bool roaming=w.afield;
            w.afield=true;w.x=-350;w.y=25;Press("Marches");
            yield return Shot("hide");
            w.x=savedSpot.x;w.y=savedSpot.y;w.afield=roaming;
            Press("Camp");

            // A tournament ground for each event, and the smith's second counter.
            w.wounded.Clear();
            game.Visit();
            Tick(1);
            foreach(Lists kind in System.Enum.GetValues(typeof(Lists)))
            {
                w.boutDay=0;w.wager=0;
                do w.day++; while(!w.Tournament || w.Event!=kind);
                Hud.Arena();
                Press("Bet on yourself");
                yield return Shot("lists-"+w.Event);
                Press("Leave");
            }
            Hud.Smith();Press("Helm, gloves");Press("Head");
            yield return Shot("smith-pieces");
            Press("Leave");
            yield return Reload();

            // A battle, its pause page, its report and the loot.
            if(game.World==null) game.ChooseSlot(1);
            Assert.IsNull(game.SaveProblem,string.Join("\n",lost));
            w=game.World;w.here=0;w.afield=false;w.foe=-1;w.sortie=false;w.ambush=0;w.quietUntil=99;w.troops=new Roster(9,3);
            Hud.SetScreen(Phase.Ready);
            game.Depart(Operation.Patrol);
            Assert.AreEqual(Phase.Fighting,game.State,w.message);
            game.Split(Group.All);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) u.Stun(9);
            foreach(var group in new[]{Group.Foot,Group.Bows,Group.Foot,Group.Vanguard,Group.Reserve}){game.Split(group);Words.Say(game.Notice);}
            Tick(30);
            yield return Shot("battle-split");
            game.TogglePause();
            yield return Shot("pause");
            game.TogglePause();
            foreach(var u in game.Units.Where(u=>u!=game.Player && u.Team==Company.Guard && u.Champion<0).Take(5).ToArray()) game.Damage(game.Units.Last(),u,9999);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider).ToArray()) game.Damage(game.Player,u,9999);
            Tick(1);
            yield return Shot("victory");
            Press("Battle report");
            yield return Shot("report");
            Press("Back");Press("Share the spoils");
            yield return Shot("victory-spoils");
            Press("Back");
            Assert.IsEmpty(lost,string.Join("\n",lost));
            yield return Reload();
        }

        [UnityTest]
        public IEnumerator TheNewPagesCanBeShownInAnotherLanguage()
        {
            int language=Options.Language;float size=Options.Text;
            var missing=new SortedSet<string>();
            try
            {
                Options.Language=1;Options.Text=1.2f;
                yield return Reload();
                yield return Tour(_=>missing.UnionWith(Words.Missing));
                foreach(Ambition goal in System.Enum.GetValues(typeof(Ambition)))Words.Say(Marches.GoalName(goal));
                foreach(string text in new[]{
                    "Request aid","Reinforcements requested","The enemy springs an ambush","Prisoner exchange","Returned from captivity",
                    "Released from service","Take the field","Leave service","Safe passage","Evacuation","Siege terms","Held by",
                    "Defense","Watch left ladder","Watch right ladder","Hold the towers","Yard reserve",
                    "Defend the gate","Brace spears","Release spears","Inspect ranks","Battle joined","Place division",
                    "Interact to place   /   Attack to start","Kellan 1","Swear in","Field companion","Returns on day 4","Deserters   /   3 former soldiers",
                    "Field orders","Cover withdrawal","Left ladder","Ram crew","Engine lost","The inner gate has fallen",
                    "Land on battlements","Charge with the line","Your rival demands a rematch!","Season champion","Enter the final",
                    "One pass   /   Bows","Volley fire   /   7","Prepare volley   /   Press again to fire",
                    "F7  One pass      F8  Volley fire","LB + X   One pass     LB + ↓   Volley fire",
                    "Raid engines then defend","Alarm in   14 s   /   Wreck engines and return to the gate",
                    "Push ladder","Raise ladder","Stay by the ladder","Ladder pushed away","Ladder raised",
                    "Raid engines    /    On","Protect the left wagon","Protect the right wagon","D-pad ↓  Volley fire",
                    "Bridge near your line","They hold high ground","Sabotage   /   The ram   /   320",
                    "Defend caravan   /   Loads left   /   2 / 4","Intercept caravan","Raiders nearby",
                    "Loads captured   /   3   /   timber","Loads saved   /   1","Raiders took a load",
                    "Find woods or hills to lay an ambush.","Wait until tomorrow to hide again.","A day passed without a target.",
                    "Their scouts spotted you.","You let them go.","Our cavalry shook their line!   /   Foot","Enemy cavalry shook our line!   /   Reserve",
                    "Secure the courtyard   5 / 10","Hold the town   Gate 55%   Old wall 100%",
                    "The enemy gives up the street","Hold the street   8 left","Clear the street   12 left",
                    "Chance of acceptance   /   42%","Challenge","The lord refused to duel","You refused the challenge.   -3 morale",
                    "Duel won!   +3 renown   +2 honor","Duel lost! Your line is shaken","The battle follows even if the lord refuses.",
                    "The militia cannot answer.","Militia returned home   /   5 men","Heavy militia losses   /   -8 loyalty",
                    "Return here when it is safe to call them up.","No rival pair in a hostile house","No restless conquered settlement",
                    "No truce between other houses","Target lost","The plot lost its target.","The truce is broken.","The rivals came to blows.",
                    "Unrest spreads.","Plot exposed   /   -10 regard   /   -4 honor","Ambition fulfilled   /   +8 renown   +10 morale",
                    "No new ambition is available.","Ambition abandoned   /   -5 morale","Company ambition"
                })Words.Say(text);
                foreach(string notice in new[]{"The ram is destroyed","The mangonel is destroyed","The siege tower is destroyed","The ballista is destroyed","The wall is cracking","The wall is breached","No stones left","Their last men stand in the great hall",
                    "Hold the great hall. There is nowhere left to go","The enemy gives up the hall","Drop a stone   /   7 left","Clear the great hall   7 left","Last stand in the great hall   7 left","Break the gate   50%   or the old wall   40%","They are inside   Breach 3 / 12","Last stand",
                    "A ritual needs two mages near you","A spirit joins you","Company shielded","No room for a wall of ice","No room to land","Nobody there to strike","Not under a roof","The enemy begins a ritual. Strike their mages","The enemy ritual is broken","The mages must rest first","The ritual begins   /   Mages 4","The ritual is broken","Too far away","Your spirits are still here","Ritual",
                    "The old wall has come down. The way in is open.","wall breached","wall 40%","Guard broken","Too few to split","Both detachments are in use","Select a division to split","Vanguard   /   Rejoined","Reserve   /   7 split off","That perk is out of reach."}) Words.Say(notice);
                foreach(Perk p in System.Enum.GetValues(typeof(Perk))){Words.Say(Marches.PerkName(p));Words.Say(Marches.PerkEffect(p));}
                for(int slot=0;slot<2;slot++) for(int i=0;i<Weaponry.Kinds(slot);i++)
                {
                    Words.Say(slot==0?((Weapon)i).ToString():((Launcher)i).ToString());Words.Say(Weaponry.Note(slot,i));
                }
                foreach(string s in Weaponry.Families.Concat(new[]{"Floating","Crouching","You sink to the ground","Out of mana. You sink to the ground","Your horse fell","E    Mount this horse",
                    "Space   Rise       C   Sink       Q   Land","9 MP a second","Foot   /   Face that way","Your sergeants lead the company","Wyla leads the company","You have the command",
                    "Nobody is left to lead","Close ranks","Handed over","Your lieutenant commands","K  Face this way      L  Hand over command","K  Face this way      L  Take command back",
                    "The warbow is too tall for the saddle","Stakes need a load of timber.","Magic weapons are sold in towns.","Riding improved   /   4","Surgery improved","Burning","Freezing"})) Words.Say(s);
                foreach(string s in Parts.BladeUse.Concat(Parts.GripUse)) Words.Say(s);
                missing.UnionWith(Words.Missing);
                File.WriteAllLines(Path.Combine(Application.temporaryCachePath,"briar-missing-pages.txt"),missing);
                Assert.IsEmpty(missing,string.Join("\n",missing.Take(200)));
            }
            finally
            {
                Options.Language=language;Options.Text=size;
                Words.Choose(language);
            }
        }

        [UnityTest]
        public IEnumerator NewPagePreviews()
        {
            yield return Render(PageReview);
        }
        [UnityTest]
        public IEnumerator SiegePreviews()
        {
            yield return Render(SiegeReview);
        }
        IEnumerator SiegeReview()
        {
            foreach(bool town in new[]{true,false})
            {
                string name=town?"siege-town-":"siege-keep-";
                yield return Reload();
                game.Plan.goal=Goal.Siege;game.Plan.engines=Engines.All;game.Plan.town=town;game.Plan.region=town?Region.Hamlet:Region.Pass;
                game.Plan.friends=new Roster(18,6);game.Plan.enemies=new Roster(12,5);
                game.Begin(false);
                void View(string shot,Vector3 from,Vector3 to)
                {
                    var eye=Camera.main.transform;
                    eye.position=from;eye.LookAt(to);
                    Capture(name+shot);
                }
                var gate=game.Field.Point(0,0)+Vector3.up*2;
                yield return null;yield return null;
                View("start",gate+new Vector3(4,9,-34),gate);
                for(int i=0;i<40 && !game.Tower.Docked;i++){Tick(60);game.Player.Heal(200);}
                yield return null;
                var tower=game.Field.Center+new Vector3(-20,3,0);
                View("tower",tower+new Vector3(-13,6,-15),tower);
                View("tower-side",tower+new Vector3(-17,5,5),tower);
                if(game.Scorpion!=null) View("ballista",gate+new Vector3(9,5,9),gate+new Vector3(3,2,0));
                View("inside",gate+new Vector3(2,14,30),gate);
                var weak=game.Field.Weak+Vector3.up*2;
                View("old-wall",weak+new Vector3(-6,3,-14),weak);
                game.HitWall(9999);
                if(game.Ram!=null) game.Wreck(game.Ram.Position,1,9999,Company.Raider);
                yield return null;
                View("breach",weak+new Vector3(-7,4,-13),weak);
                if(town) continue;
                // The last fight in the hall, as the captain sees it.
                TakeTheCourtyard();
                for(int i=0;i<40 && game.Playing && !game.InHall;i++){Tick(30);game.Player.Heal(200);}
                Tick(20);
                yield return null;yield return null;
                Capture(name+"hall");
            }
        }
        // The new spells, one after another.
        [UnityTest]
        public IEnumerator SpellPreviews()
        {
            yield return Render(SpellReview);
        }
        IEnumerator SpellReview()
        {
            foreach(var art in new[]{Art.Ward,Art.Lightning,Art.Icewall,Art.Summon,Art.Comet})
            {
                yield return Reload();
                Study(art,Art.Ember,new Roster(5,0,0,3),new Roster(10,0));
                var me=game.Player;
                int n=0,m=0;
                foreach(var u in game.Units)
                {
                    if(u==me) continue;
                    if(u.Team==Company.Guard) u.Teleport(me.Position+new Vector3((n%2*2-1)*(2.6f+n/2*1.5f),0,1),0);
                    else {u.Teleport(me.Position+new Vector3((m%5-2)*1.8f,0,(art==Art.Icewall?15:11)+m/5*2),180);m++;}
                    n+=u.Team==Company.Guard?1:0;
                    // Mages have to be awake for a ritual.
                    if(u.Team==Company.Raider || u.Job!=Role.Mage) u.Stun(20);
                }
                Physics.SyncTransforms();
                Tick(1);
                Aim(me.Position+new Vector3(0,art==Art.Icewall?0:1,art==Art.Icewall?8:11));Tick(20);
                game.Controls.Fire=true;Tick(1);
                Assert.Less(game.Mana,100,art+": "+game.Notice);
                Tick(art==Art.Lightning?2:art==Art.Comet?100:20);
                yield return null;
                Capture("spell-"+art.ToString().ToLowerInvariant());
                if(art!=Art.Comet) continue;
                for(int i=0;i<700 && game.Ritual(Company.Guard)!=null;i++) Tick(1);
                Tick(20);
                yield return null;
                Capture("spell-comet-falls");
                for(int i=0;i<200 && Foes().All(u=>u.Health==u.MaxHealth);i++) Tick(1);
                Tick(3);
                yield return null;
                Capture("spell-comet-lands");
            }
        }
        IEnumerator PageReview()
        {
            int language=Options.Language;float size=Options.Text;
            try
            {
                foreach(var (name,tongue,text) in new[]{("",0,1f),("large-",0,1.2f),("zh-",1,1.2f)})
                {
                    Options.Language=tongue;Options.Text=text;
                    yield return Reload();
                    if(File.Exists(Chronicle.PathFor(1))) File.Delete(Chronicle.PathFor(1));
                    yield return Tour(shot=>Capture("page-"+name+shot));
                }
            }
            finally
            {
                Options.Language=language;Options.Text=size;
                Words.Choose(language);
            }
        }
    }
}
