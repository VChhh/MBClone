using System;
using System.IO;
using UnityEngine;

namespace Briarwatch
{
    public enum SiteType { Town, Village, Keep }
    public enum TradeGood { Grain, Iron, Silk, Timber, Salt, Wine, Fish, Meat, Cheese }
    public enum Operation { Patrol, Claim, Guard, Meet, Bout, Raid, Ambush, Lair, Rescue, Sally, Sortie, Spar, Manhunt, Waylay, Caravan, Service, Final }
    [Serializable]
    public sealed class Settlement
    {
        public string name;
        public SiteType type;
        public House owner;
        public int troops, prosperity=1, stock=5;
        public Settlement(string name,SiteType type,House owner,int troops)
        {this.name=name;this.type=type;this.owner=owner;this.troops=troops;}
    }

    // One travel step or rest advances the same economic clock as a battle.
    [Serializable]
    public sealed partial class Marches
    {
        public bool inspect;
        public int version=1, day=1, here, crowns=240, renown, xp, level=1, talents, drill, captives;
        public int courier=-1, due, tax=1, merchant, morale=85, wins;
        public bool scout, healer, marshal;
        public string message="Serve the Tide. Recover the three keeps and unite the valley.";
        public int[] peaceUntil={0,0,0};
        public int[] cargo={6,0,0,0,0,0,0,0,0};
        public int[] purchased={1,1,1};
        public Art art;
        public Loadout gear=new();
        public Roster troops=new(5,2,0,1);
        public Settlement[] places={
            new("Saltmere",SiteType.Town,House.Tide,10),new("Clover",SiteType.Village,House.Tide,5),
            new("Northwatch",SiteType.Keep,House.Tide,12),new("Reed Ford",SiteType.Village,House.Thorn,6),
            new("Ochre Bay",SiteType.Town,House.Thorn,8),new("Red Arch",SiteType.Keep,House.Thorn,13),
            new("Pinecroft",SiteType.Village,House.Ash,7),new("Brasswell",SiteType.Town,House.Ash,10),
            new("Starfall",SiteType.Keep,House.Ash,16),
            new("Eelbank",SiteType.Village,House.Tide,5),new("Marrowfield",SiteType.Village,House.Tide,6),
            new("Saddlewick",SiteType.Village,House.Thorn,6),new("Coldwell",SiteType.Village,House.Thorn,5),
            new("Lanternby",SiteType.Village,House.Ash,6),new("Hollin",SiteType.Village,House.Ash,5),
            new("Gullhaven",SiteType.Town,House.Tide,12),new("Kelder",SiteType.Keep,House.Tide,14),new("Whelk",SiteType.Village,House.Tide,6),
            new("Harrowgate",SiteType.Town,House.Thorn,12),new("Blackmere",SiteType.Keep,House.Thorn,15),new("Oxley",SiteType.Village,House.Thorn,6),
            new("Vellin",SiteType.Town,House.Ash,12),new("Highmoor",SiteType.Keep,House.Ash,14),new("Candlewick",SiteType.Village,House.Ash,6)
        };
        public Settlement Site=>places[here];
        public Region Country=>afield?Ground:here==3?Region.Ford:(Region)(here%3);
        public string LandHere=>LandAt(Spot) switch {Land.Road=>"On the road",Land.Wood=>"Woods",Land.Hill=>"Hills",Land.Marsh=>"Marsh",Land.Water=>"At the ford",_=>"Open country"};
        public bool Home=>!afield && Site.owner==side;
        // Towns and keeps have walls. Villages do not.
        public bool Fortified=>Site.type!=SiteType.Village;
        public bool Safe=>!Hostile(Site.owner);
        // The three old keeps that the wars are about. Other keeps are only walls.
        public static bool Great(int site)=>site is 2 or 5 or 8;
        public int Holds
        {
            get
            {
                int n=0;
                for(int i=0;i<Sites;i++) if(Great(i) && places[i].owner==side)n++;
                return n;
            }
        }
        bool away;

        void Upkeep()
        {
            int required=Perked(Perk.Forager) && day%3==0?0:Rations;
            bool fed=Food>=required;
            Hearten(fed);
            if(!fed) Feel(Act.Hunger,4);
            Eat(required);
            if(!fed) message="Short rations. Buy food at the market to restore morale.";
            if(morale<24)
            {
                if(troops.Total>0)LeaveRanks(troops,0,Spot);
                message="Low morale. A soldier left to find food.";
            }
            crowns+=Income-Wages;
            ProcessStock();
            if(crowns<0)
            {
                crowns=0;
                Desert();Feel(Act.Arrears,5);arrears=Mathf.Min(30,arrears+12);
                message="Insufficient wages. A soldier deserted.";
            }
        }

        void Advance()
        {
            day++;NewSeason();vow=null;parting=false;vigor=100;
            Recover();
            if(!away) Upkeep();
            SettleAccounts();
            foreach(var p in places)
            {
                p.stock=Mathf.Min(12,p.stock+1);
            }
            if(day%4==0) for(int i=0;i<Sites;i++) swords[i]=Mathf.Min(Blades(places[i].type),swords[i]+1);
            if(day%4==0) for(int i=0;i<Sites;i++)
                if(i!=camp) places[i].troops=Mathf.Max(places[i].troops,Mathf.Min(Quarters(i),places[i].troops+(governor[i]>=0?2:1)));
            Fellowship();Heralds();Reputation();Society();Post();
            merchant=(merchant+1)%places.Length;
            Watchmen();
            Reign();
            Downfall();
            Unite();
            MarchLords();
            Guards();PayDay();Sue();Embassies();
            Stir();
            Blockade();
            Quarter();
            Set();
            Teaching();
            Expire();
            Study();
            Freebooters();Homecoming();ResolveDiscord();GoalDay();
            Succession();
            if(courier>=0 && day>due){courier=-1; message="The dispatch expired.";}
        }

        public void Dispatch()
        {
            if(Away()) return;
            if(courier>=0){message="Reach "+places[courier].name+" by day "+due+".";return;}
            courier=(here+4)%places.Length;due=day+Mathf.Max(5,Mathf.CeilToInt(DaysTo(Map[courier]))+2);
            message="Carry the sealed dispatch to "+places[courier].name+" by day "+due+".";
        }

        public int Price(int item)
        {
            // Two loads move the price by one crown.
            int basePrice=worth[item]-Mathf.FloorToInt(glut[here*Goods+item]*.5f)-(Stands(Law.Markets) && Home?3:0)-(Stands(Law.Granaries) && Home && Edible(item)?3:0)+Harvest(item);
            if(Exports(here,Site.type,item))basePrice-=Mathf.Max(5,worth[item]/3);
            return Mathf.Max(3,basePrice+(day+here*5+item*3)%7-(merchant==here?3:0)-Mathf.Clamp(standing[here]/10,0,3)-Mathf.Min(3,craft[1]));
        }

        bool Pay(int cost)
        {
            if(crowns<cost){message="You need "+cost+" crowns.";return false;}
            crowns-=cost;return true;
        }

        public void Trade(int item,bool buy)
        {
            if(Away()) return;
            if(Wanted(Site.owner)){message="Nobody sells to a thief. Pay your fine first.";return;}
            int price=Price(item);
            if(buy)
            {
                if(Site.stock<1){message="The market needs a day to restock.";return;}
                if(Load>=Wagons){message="Your wagons are full.";return;}
                if(!Pay(price))return;
                glut[here*Goods+item]=Mathf.Max(-8,glut[here*Goods+item]-1);
                if(Edible(item)) Learn(Lesson.Grain);
                cargo[item]++;Site.stock--;message="Purchased "+(TradeGood)item+".";
            }
            else
            {
                if(cargo[item]<1){message="None in inventory.";return;}
                cargo[item]--;crowns+=Offered(price);Exercise(5,Offered(price)/3);
                glut[here*Goods+item]=Mathf.Min(16,glut[here*Goods+item]+1);
                message="Sold "+(TradeGood)item+".";
            }
            NotePrices();
        }

        public int Offered(int price)=>Mathf.Max(1,price-(Perked(Perk.Haggler)?1:2));

        public void Hire(int kind)
        {
            if(Away()) return;
            if(!Welcome){message="Negotiate a truce or recruit in friendly territory.";return;}
            if(Size>=Limit){message=Full;return;}
            if(Site.stock==0){message="No volunteers are left today.";return;}
            if(!Pay(HiringFee(kind)))return;
            Learn(Lesson.Hire);
            Blend(side);
            troops[kind]++;Site.stock--;Blend(Origin(here));RollCall();
            message="A volunteer joined your company.   /   "+RankName(Origin(here),kind,0);
        }
        public int HiringFee(int kind)=>Perked(Perk.Recruiter)?HireCost(kind)*3/4:HireCost(kind);
        public static int HireCost(int kind)=>kind switch {0=>12,1=>22,2=>45,_=>38};

        public void Promote(int kind)
        {
            if(kind is <1 or >3)return;
            int from=kind==3?1:0;
            if(drill<1 || troops.Recruits(from)==0){message="Requires one training point and a lower-tier soldier.";return;}
            if(!Pay(10))return;
            PromoteRecord(from,0,kind,false);
            drill--;troops[from]--;troops[kind]++;message="Promotion complete.";
        }

        public void Diplomacy(House house)
        {
            int i=(int)house;
            if(house==side || house==House.Free) return;
            if(Gone(house)){message=$"House {house} is no more.";return;}
            if(unsworn)
            {
                message=bounty[i]>0?$"House {house} wants {bounty[i]} crowns from you. Pay the fine in one of its settlements.":
                    Hostile(house)?"House "+house+" is at war with the house that pays you.":"You have no quarrel with House "+house+".";
                return;
            }
            if(Allied(house) || Trading(house)){Declare(house);return;}
            if(peaceUntil[i]>day){peaceUntil[i]=0;tribute[i]=0;Regard(house,-10);Honor(-3);Recognize(-3);message="Hostilities resumed. You had given your word.";return;}
            if(!Pay(TruceCost(house)))return;
            Learn(Lesson.Truce);
            if(offer==i) offer=-1;
            pleas[i]++;peaceUntil[i]=day+8;message="Truce with "+house+" for eight days.";
        }

        // Each truce bought recently makes the next one dearer.
        public int TruceCost(House house)=>(70+45*pleas[(int)house])*(league?2:1)*(Crowned && right<20?3:2)/2;

        public void Govern()
        {
            if(!marshal)
            {
                if(unsworn){message="Only a sworn captain can become marshal.";return;}
                if(renown<MarshalAt){message=$"Earn {MarshalAt} renown in battle to become marshal.";return;}
                marshal=true;Recognize(5);message="You now govern your house's holdings.";return;
            }
            tax=tax%3+1;
            if(tax>1) for(int i=0;i<Sites;i++) if(places[i].owner==side) Favor(i,-2);
            message="Tax rate "+tax+". Higher taxes raise income but cost 2 standing everywhere.";
        }

        public void Fortify()
        {
            if(!Home){message="Only settlements of your own side can be improved.";return;}
            if(Site.troops>=Quarters(here)+8){message="There is no room for more defenders here.";return;}
            if(!Pay(45))return;
            Site.troops+=4;message="Added four defenders.";
        }

        public void Equip(int slot,int index)
        {
            if((uint)slot>2 || (uint)index>=Item.Kinds(slot))return;
            if(pack.Count>=PackSize && ReturnsToPack(gear,slot,true)){message="Make room in your pack first.";return;}
            int flag=1<<index;
            if((purchased[slot]&flag)==0)
            {
                if(slot<2 && Weaponry.Magic(slot,index) && (afield || Site.type!=SiteType.Town)){message="Magic weapons are sold in towns.";return;}
                if(!Pay(slot<2?Weaponry.Price(slot,index):25+index*15))return;
            }
            purchased[slot]|=flag;
            ReturnGear(gear,slot,true);
            Wear(gear,new Item(slot,index,Grade.Plain));
            message="Equipment changed.";
        }

        public void Gain(int value)
        {
            xp+=value;
            while(xp>=level*70){xp-=level*70;level++;talents++;}
        }

        public void Train(int stat)
        {
            if(talents<=0){message="Gain a level to earn a talent.";return;}
            talents--;Learn(Lesson.Talent);
            Raise(stat);
            message="Talent learned.";
        }

        public bool Plan(Operation op,BattlePlan plan,int traveler=-1)
        {
            NewSeason();
            if(OnCampaign && !Barred && op!=Operation.Service){message="Leave service to travel independently.";return false;}
            inFinal=op==Operation.Final;
            if(inFinal)
            {
                if(!CanEnterFinal){inFinal=false;return false;}
                op=Operation.Bout;
            }
            if(op==Operation.Service && !CanEnlist(traveler))return false;
            plan.caravan=null;plan.robbers=null;plan.relievingLord=-1;
            if(op==Operation.Caravan)
            {
                var t=Folk(traveler);
                if(!CanFightForCart(t)){message="The caravan is out of reach.";return false;}
                plan.caravan=t;
                if(Ally(t.house))plan.robbers=Threat(t);
            }
            plan.waylay=op==Operation.Waylay;
            if(plan.waylay)
            {
                if(!Opportunity)return false;
                op=foe>=0?Operation.Meet:Operation.Ambush;
                entrench=false;
            }
            else if(concealed)return false;
            if(prisoner>=0){message="First decide what to do with "+lords[prisoner].name+".";return false;}
            if(op is not (Operation.Ambush or Operation.Meet or Operation.Caravan or Operation.Service) && Away()) return false;
            if(ambush>0 && op!=Operation.Ambush || sortie && op!=Operation.Sortie){message="Deal with the attackers first.";return false;}
            if(op==Operation.Ambush && ambush<=0 || op==Operation.Sortie && !sortie){message="Nobody is attacking you.";return false;}
            if(op==Operation.Lair && Job(Errand.Lair)==null || op==Operation.Rescue && Job(Errand.Rescue)==null || op==Operation.Manhunt && Job(Errand.Fugitive)==null){message="You have no such work here.";return false;}
            if(op==Operation.Sally && (foe<0 || !Shielded || !Fortified)){message="Nobody is before your walls.";return false;}
            if(foe>=0 && op is not (Operation.Meet or Operation.Sally)){message=lords[foe].name+" blocks your way.";return false;}
            if(op==Operation.Meet && foe<0)Confront(EnemyHere(),false);
            if(op==Operation.Meet && foe<0){message="No hostile lord is here.";return false;}
            if(op==Operation.Claim && unsworn && !Hired){message="Land is taken for a banner. Find a house to pay you, swear to one or raise your own.";return false;}
            if(op==Operation.Claim && Safe){message="Choose hostile territory without a truce.";return false;}
            if(op==Operation.Guard && !Shielded){message="Defend a settlement of your own side.";return false;}
            if(op==Operation.Raid && (Shielded || Site.type!=SiteType.Village)){message="Only another house's village can be raided.";return false;}
            if(op==Operation.Bout && !inFinal && !Tournament){message="No tournament is being held here today.";return false;}
            if(op==Operation.Spar && !Yard){message="Nobody wants another bout today.";return false;}
            if(!Stake(plan,op)) return false;
            Answer(plan,op);
            bool meeting=op is Operation.Meet or Operation.Sally, small=op is Operation.Lair or Operation.Rescue or Operation.Manhunt, ring=op is Operation.Bout or Operation.Spar;
            // A lord who attacks a friendly keep or town has to storm its walls.
            bool fray=meeting && Fray!=null;
            // The besiegers stand before the walls, and the garrison comes out to help.
            bool relief=meeting && afield && SiegeOf(here) is {} siege && siege.attacker==lords[foe].house && lords[foe].at==here && Ally(Site.owner);
            plan.goal=ring?Goal.Duel:op==Operation.Guard || op==Operation.Meet && Shielded && !fray?
                Fortified?Goal.Hold:meeting?Goal.Rout:Goal.Defend:
                op==Operation.Claim?Fortified?Goal.Siege:Goal.Control:Goal.Rout;
            plan.inspect=inspect && !small && !ring;
            plan.deploy=drilled && !ring;plan.formation=formation;plan.friendlyFire=false;plan.manualBlock=false;
            plan.arena=ring;plan.yard=op==Operation.Spar?sparring:0;
            plan.lists=op==Operation.Bout && !inFinal?Event:Lists.Single;
            plan.captain=gear.Copy();
            if(plan.lists==Lists.Mounted)
            {
                plan.captain.weapon=Weapon.Pike;plan.captain.weaponGrade=Grade.Plain;
                if(plan.captain.field.chosen) plan.captain.field.ClearDuplicate(Weapon.Pike);
            }
            plan.art=art;
            if(FreeCompanion(1)){plan.captain.skill+=2;plan.captain.riding+=2;}
            if(FreeCompanion(3))plan.captain.focus+=3;
            plan.friends=op==Operation.Lair?Detachment(8,false):op==Operation.Rescue?Detachment(4,false):op==Operation.Manhunt?Detachment(3,false):troops.Copy();
            plan.town=plan.Walled && Site.type==SiteType.Town;
            bool streets=op is Operation.Rescue or Operation.Manhunt || plan.town || !Fortified && op is Operation.Claim or Operation.Guard or Operation.Raid;
            plan.region=plan.waylay?Ground:streets?Region.Hamlet:Country;
            plan.vantage=0;
            if(afield && plan.goal==Goal.Rout && !small && !plan.waylay)
                Orient(plan);
            plan.hour=small || op==Operation.Sortie?Hour.Night:ring?Hour.Noon:Clock;
            plan.season=Time;
            plan.weather=Sky;
            plan.harm=Harm;
            plan.engines=op==Operation.Claim?Siegeworks:Engines.All;
            plan.ballista=Site.type==SiteType.Keep || Built(here,Works.Walls);
            plan.gate=Built(here,Works.Walls)?1.3f:1;
            plan.wall=op==Operation.Claim?1-WallWear*.01f:1;
            plan.hall=Site.type==SiteType.Keep;
            plan.livery=Shade(House.Free);
            plan.captain.cloak=banner+1;
            plan.allied=side;
            plan.opposing=meeting?lords[foe].house:Rival(here);
            int n=op==Operation.Sally?Host(foe)*6/7:meeting?Host(foe):op==Operation.Ambush?ambush:op==Operation.Sortie?Site.troops/2+1:
                op==Operation.Lair?Mathf.Clamp(6+level,7,16):op==Operation.Rescue?Mathf.Clamp(4+level/2,5,9):op==Operation.Manhunt?Mathf.Clamp(3+level/3,3,7):op==Operation.Claim?Site.troops:op==Operation.Raid?Mathf.Max(4,Site.troops):Mathf.Clamp(4+level+day/5,5,45);
            if(plan.caravan!=null)
            {
                if(plan.robbers==null)plan.opposing=plan.caravan.house;
                n=plan.robbers?.men??(5+plan.caravan.load*2);
            }
            // Storming walls takes numbers.
            if(op==Operation.Guard && plan.goal==Goal.Hold) n+=n/4;
            // Lords of the owner's side help to hold a settlement.
            if(op==Operation.Claim) foreach(int i in LordsAt(here)) if(lords[i].house==Site.owner && i!=spouse) n+=lords[i].men/2;
            // Some of them never wake up when the small gate is open.
            if(op==Operation.Claim && DoorOpen){n-=n/5;plan.door=true;plan.hour=Hour.Night;} else plan.door=false;
            faced=n;n=Odds(n);
            plan.enemies=Army(plan.opposing,Mathf.Clamp(n,3,BattlePlan.Most));
            plan.relief=plan.goal==Goal.Rout && n>BattlePlan.Most+4?Army(plan.opposing,Mathf.Min(BattlePlan.Most,n-BattlePlan.Most)):null;
            plan.support=null;
            plan.ground=afield?1+Mathf.FloorToInt((x+620)/60)*31+Mathf.FloorToInt((y+1060)/60)*17:1000+here;
            plan.waves=op==Operation.Bout?2:op==Operation.Guard && plan.goal==Goal.Defend?1:0;
            plan.difficulty=trial==Temper.Recruit?Temper.Recruit:trial==Temper.Elite || level>=6?Temper.Elite:Temper.Veteran;
            against=plan.enemies.Total+(plan.relief?.Total??0);
            FaceDeserters(plan,op==Operation.Ambush?Runaways:plan.robbers is {Deserters:true}?plan.robbers:null);
            plan.heroes.Clear();plan.lords.Clear();
            plan.prowess=Mathf.Min(60,20+day/3);
            if(meeting) foreach(int i in HostOf(foe)) plan.lords.Add((i,lords[i].name,true));
            aid=null;helpers.Clear();garrison=0;kin.Clear();plan.mix=null;plan.volunteers.Clear();
            if(op==Operation.Service)Enlist(plan,traveler);
            else if(!ring)
            {
                // Only a few go along where a whole company would be seen.
                for(int i=0;i<Friends;i++) if(Fit(i) && (!small || plan.heroes.Count<4)) plan.heroes.Add((i,heroes[i]));
                if(!small) Muster(plan,op is Operation.Patrol or Operation.Raid or Operation.Ambush,op==Operation.Guard || meeting && Shielded && !fray,relief);
                Marshal(plan);
            }
            if(plan.goal==Goal.Hold)plan.relievingLord=ReliefLord(plan);
            outnumbered=against+plan.lords.FindAll(l=>l.foe).Count>
                plan.friends.Total+1+plan.heroes.Count+plan.lords.FindAll(l=>!l.foe).Count+(plan.support?.Total??0);
            return true;
        }

        // fell: the captain was struck down, rather than leaving the field.
        // sent: the company fought without the captain. caught: the enemy lord did not get away.
        public void Finish(Operation op,bool won,int kills,int prisoners,Roster losses,bool fell=false,bool sent=false,bool caught=true,System.Collections.Generic.List<Item> recovered=null)
        {
            op=AfterContact(op);
            if(op==Operation.Final){FinalResult(won);return;}
            if(op==Operation.Service){PaySoldier(won,kills,losses,fell);return;}
            if(op==Operation.Bout){Medal(won,Mathf.Min(3,kills));return;}
            if(op==Operation.Spar){Sparred(won);return;}
            if(!sent) tally.downed+=kills;
            else if(won) prisoners=against/12;
            if(op==Operation.Claim) door=0;
            morale=Mathf.Clamp(morale+(won?Perked(Perk.Inspiring)?17:12:-15),0,100);Remember(won);
            int patients=Casualties(losses,op);
            int mended=Skill(6),led=Skill(4);
            Exercise(6,patients*12);
            if(!sent) Exercise(4,(won?20:8)+Size);
            foreach(int n in buried) tally.buried+=n;
            int beaten=foe,fame=0;
            var battle=op==Operation.Meet?Fray:null;
            if(op is Operation.Meet or Operation.Sally && beaten>=0)
            {
                var lord=lords[beaten];
                if(won)
                {
                    lord.beatenByYou++;lord.Grudge(2);
                    if(caught){lord.chains++;lord.Grudge(1);}
                }
                else
                {
                    lord.beatYou++;lord.Grudge(-2);
                    if(fell)lord.capturedYou++;
                }
            }
            if(won)
            {
                Learn(Lesson.Win);
                // Glory follows the size of the enemy, and whoever stood on the field to the end.
                fame=4+against/5+(op is Operation.Meet or Operation.Sally?4:0);
                if(fell || sent) fame=(fame+1)/2;
                // Nobody sings about a hundred who beat ten.
                if(against*2<Size) fame=(fame+1)/2;
                if(against*5>Size*6) Feel(Act.Glory,8);
                int purse=55+10*kills+Headmoney(op,beaten,kills);
                if(op is Operation.Meet or Operation.Sally) Opinion(Nature.Bold,1);
                crowns+=purse;prisoners=Bind(prisoners,beaten>=0?lords[beaten].house:Rival(here));wins++;tally.won++;if(outnumbered)tally.outnumbered++;renown+=fame;
                Gain(sent?25:45+12*kills);drill+=FreeCompanion(2)?3:2;Fought();Schooling(kills);
                if(op is Operation.Patrol or Operation.Guard or Operation.Lair) Favor(here,3);
                // Shared among many, the thanks of each lord are smaller.
                foreach(var (i,_) in helpers){lords[i].favor+=Mathf.Max(2,8-2*helpers.Count);lords[i].deeds++;}
                foreach(var c in contracts)
                    if(c.target==here && (c.kind==Errand.Lair && op==Operation.Lair || c.kind==Errand.Rescue && op==Operation.Rescue || c.kind==Errand.Fugitive && op==Operation.Manhunt)) c.done=true;
                string found=Spoils(kills+4,op==Operation.Meet,recovered);
                message=$"Victory   /   +{purse} crowns   +{fame} renown   +{(FreeCompanion(2)?3:2)} training   /   {found}"+(prisoners>0?$"   /   Prisoners {prisoners}":"");
                Unshackle(op,op is Operation.Meet or Operation.Sally?beaten:-1);
                if(op==Operation.Claim)
                {
                    Conquer();
                    if(fief[here]) message+="   /   Granted to you as a fief";
                }
                if(op==Operation.Guard) Site.troops+=2;
                if(op==Operation.Raid){Slight(Site.owner,5);Pillage();}
                if(op==Operation.Sortie){Site.troops=Mathf.Max(2,Site.troops-Site.troops/2);sortie=false;}
                if(op==Operation.Rescue) bounty[(int)Site.owner]+=30;
                if(op is Operation.Meet or Operation.Sally && beaten>=0)
                {
                    foreach(var c in contracts) if(c.kind==Errand.Rival && c.target==beaten) c.done=true;
                    foreach(int i in new System.Collections.Generic.List<int>(HostOf(beaten))) if(i!=beaten || !caught) Scatter(lords[i]);
                    if(caught){tally.captured++;Take(lords[beaten]);lords[beaten].at=here;prisoner=beaten;}
                    else message+="   /   "+lords[beaten].name+" got away";
                    foe=-1;quietUntil=day+3;
                    Slight(lords[beaten].house,2);
                    if(battle==null) Relieved(here,lords[beaten].house);
                    Tell("You defeated "+lords[beaten].name+" near "+Site.name+".");
                }
            }
            else
            {
                crowns=Mathf.Max(0,crowns-40);
                tally.lost++;raid=-1;duty=-1;Feel(Act.Defeat,8);
                if(op==Operation.Guard && !Capital(here) && !Gone(Rival(here))) Change(here,Rival(here),6);
                // In the confusion half the prisoners run.
                captives/=2;
                if(beaten>=0) lords[beaten].bound=Mathf.Min(40,lords[beaten].bound+losses.Total/4);
                if(op==Operation.Ambush) LoseWagon();
                ambush=0;sortie=false;camp=-1;engines=0;making=0;
                foe=-1;quietUntil=day+4;
                if(fell && op!=Operation.Patrol) Captured(beaten);
                else {Regroup();message="Defeated. The survivors regrouped in "+Site.name+".";}
            }
            if(battle!=null) Conclude(battle,won);
            bool arrived=won && op==Operation.Ambush;
            if(arrived)
            {
                ambush=0;
                if(raid>=0 && raid<bands.Count) bands.RemoveAt(raid);
                raid=-1;
                if(duty>=0) Cleared();
            }
            if(fell && won) message+="   /   You were carried from the field";
            if(Skill(4)>led) message+="   /   Leadership improved";
            if(Skill(6)>mended) message+="   /   Surgery improved";
            if(patients>0 && wounded.Count>0) message+=$"   /   Wounded {patients}";
            string outcome=message;
            // The company rests after a battle and sets out again in the morning.
            Advance();hour=Morning;
            if(foe<0 && !sortie) message=outcome;
            if(arrived && !afield) Arrive();
            Triumph();
            if(cause>0) Succession();
            if(won && Holds==3 && marshal && op==Operation.Claim)message="The three keeps are united. Your reign continues.";
        }

        [NonSerialized] int against;
        [NonSerialized] bool outnumbered;
        // A beaten lord who escapes keeps a third of the men and rides for the nearest friendly walls.
        void Scatter(Lord l)
        {
            l.men=Mathf.Max(3,l.men/3);l.under=0;
            int refuge=Nearest(here,s=>places[s].owner==l.house && s!=here);
            if(refuge>=0){l.at=refuge;l.At=Vector2.Lerp(l.At,Map[refuge],.3f);}
        }

        // Prison costs three days, a third of the purse and one good piece of gear.
        void Captured(int by)
        {
            int ransom=crowns/3;
            crowns-=ransom;
            string taken="";
            var prize=pack.FindIndex(i=>i.grade>=Grade.Fine);
            if(prize>=0){taken=pack[prize].Name;pack.RemoveAt(prize);}
            else for(int slot=0;slot<Item.Slots;slot++)
            {
                var item=Worn(gear,slot);
                if(item.grade<Grade.Fine) continue;
                taken=item.Name;
                Wear(gear,new Item(slot,slot==3?0:item.index,Grade.Plain));
                break;
            }
            string captor=by>=0?lords[by].name:"Your enemies";
            away=true;captives=0;
            try{for(int i=0;i<3;i++) Advance();} finally{away=false;}
            Regroup();foe=-1;quietUntil=day+4;hour=Morning;
            message=$"{captor} held you for three days and took {ransom} crowns{(taken==""?"":" and your "+taken)}.";
            Tell(captor+" captured you.");
        }
    }

    public static class Chronicle
    {
        [Serializable] sealed class Record
        {
            public string format;
            public Marches world;
        }

        static string folder;
        // Tests point this at a temporary folder so they never touch a player's saves.
        public static string Folder { get=>folder??Application.persistentDataPath; set=>folder=value; }
        public static string PathFor(int slot)=>Path.Combine(Folder,"Briarwatch-"+slot+".json");
        public static string CopyFor(int slot,int copy)=>Path.Combine(Folder,$"Briarwatch-{slot}-{copy}.json");
        public static void Save(string path,Marches world)
        {
            string temp=path+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(new Record{format="Briarwatch.1",world=world},true));
            if(File.Exists(path)) File.Replace(temp,path,path+".bak");
            else File.Move(temp,path);
        }
        public static Marches Read(string path)
        {
            var record=JsonUtility.FromJson<Record>(File.ReadAllText(path));
            if (record==null || record.format!="Briarwatch.1" || record.world==null)
                throw new InvalidDataException("Unrecognized campaign format.");
            var state=record.world;
            if(state==null || state.version!=1 || state.places==null || !state.Grow() || state.troops==null ||
               state.gear==null || state.here<0 || state.here>=Marches.Sites || !(state.cargo?.Length>=3) ||
               state.purchased?.Length!=3 || state.peaceUntil?.Length!=3 || state.troops.Total>=Marches.MostMen || state.level<1 || state.day<1 || (uint)state.gear.weapon>=Weaponry.Melee ||
               (uint)state.gear.mail>3 || (uint)state.gear.ranged>=Weaponry.Ranged || (uint)state.art>=Arts.Count ||
               Array.Exists(state.places,p=>p==null || (uint)p.owner>3) || state.courier>=Marches.Sites || !state.Sound())
                throw new InvalidDataException("Invalid campaign file.");
            return state;
        }
    }
}
