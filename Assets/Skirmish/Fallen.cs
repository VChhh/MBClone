using UnityEngine;

namespace Briarwatch
{
    // What happens around the leaders of a battle: lords who take the field, and a company whose captain is down.
    public sealed partial class Skirmish
    {
        // The captain has fallen and the company fights on without orders.
        public bool Leaderless {get;private set;}
        public Fighter Watched {get;private set;}
        // An enemy army without its lord has no commander.
        bool beheaded;
        float fellAt;
        const float Patience=240;

        void DeployLords()
        {
            int k=0;
            foreach(var (id,name,foe) in Plan.lords)
            {
                var house=foe?Plan.opposing:Plan.allied;
                var kit=new Loadout{mail=Mail.Plate,weaponGrade=Grade.Fine,mailGrade=Grade.Fine,breed=Breed.Destrier,
                    power=3+Plan.prowess/12,skill=4+Plan.prowess/12,riding=3};
                // Every lord has a favorite weapon, and later in a war an enchanted one.
                // A companion who became a lord keeps the old arms and habits.
                int hero=OnExpedition?World.lords[id].hero-1:-1;
                if(hero>=0) kit=World.heroes[hero].gear.Copy();
                else kit.weapon=Plan.prowess>=45?new[]{Weapon.Stormhammer,Weapon.Soulscythe,Weapon.Emberblade,Weapon.Frostaxe}[id%4]:
                    new[]{Weapon.Sword,Weapon.Mace,Weapon.Greatsword,Weapon.Axe,Weapon.Halberd}[id%5];
                bool south=Plan.goal==Goal.Hold?foe:!foe;
                float side=(k%2==0?-1:1)*(4.5f+k/2*3);k++;
                var at=ClearSpawn(Field.Point(side,south?-6-Field.South:6+Field.North));
                var u=Spawn(foe?Company.Raider:Company.Guard,Plan.Walled?Role.Infantry:Role.Cavalry,at.x-Field.Center.x,at.z-Field.Center.z,kit,2,
                    Livery(house) ?? BattlePlan.Color(house));
                u.transform.rotation=Quaternion.Euler(0,south?0:180,0);
                u.Train(hero>=0?40+10*World.heroes[hero].level:40+Plan.prowess);
                u.Lord=id;u.Title=name;
                u.Slot=(foe?foeGroups:groups)[(int)u.Division]++;
            }
        }

        // A named leader's fall shakes everyone on that side.
        void Mourn(Fighter leader)
        {
            Announce(leader.Heads!=Group.All?leader.Heads+"   /   "+leader.Title+" has fallen":leader.Title+" has fallen");
            if(leader.Heads!=Group.All) ChiefDown(leader);
            foreach(var u in units) if(u.Present && u.Team==leader.Team) u.Courage-=leader.Lord>=0?20:6;
            if(leader.Lord>=0 && leader.Team==Company.Raider && !units.Exists(u=>u.Present && u.Lord>=0 && u.Team==Company.Raider)) beheaded=true;
        }

        // Whether the battle goes on after the captain is struck down.
        bool CarryOn()
        {
            if(State==Phase.Practice || Plan.goal==Goal.Duel || Count(Company.Guard)+Waiting(Company.Guard)==0) return false;
            if(Leaderless) return true;
            Leaderless=true;fellAt=Elapsed;
            CastTime=0;cues.Stop();
            foreach(var o in troopOrders){o.CancelSpecial();o.Order=Order.Charge;o.Priority=Group.All;o.HoldFire=false;}
            Tactical=false;
            Announce("You are down. The company fights on");
            NextWatched();
            hud.SetScreen(State);
            return true;
        }

        void NextWatched()
        {
            int from=Watched?units.IndexOf(Watched):0;
            for(int i=1;i<=units.Count;i++)
            {
                var u=units[(from+i)%units.Count];
                if(!u.Present || u.Team!=Company.Guard) continue;
                Watched=u;return;
            }
        }

        // The camera follows another soldier. Strike picks the next one.
        void Watch(float dt)
        {
            var c=Controls;
            NoticeLeft-=dt;
            if(c.Attack || !Watched || !Watched.Present) NextWatched();
            chase.Turn(Options.Turn(c.Pointer,c.Stick,dt));
            if(Watched) chase.Frame(Watched,false,false,dt);
            if(Elapsed-fellAt>Patience) Decide();
        }

        float Weigh(Company team)
        {
            float sum=0;
            foreach(var u in units) if((u.Present || u.Away && u.Alive) && u.Team==team && !u.Summoned) sum+=(.35f+.65f*u.Health/u.MaxHealth)*(1+.4f*u.Tier)*(u.Mounted?1.5f:1);
            return sum;
        }

        // Settle what is left of a battle without playing it.
        public void Decide()
        {
            if(!Leaderless || Finished) return;
            float ours=Weigh(Company.Guard),theirs=Weigh(Company.Raider)+reserves*Marches.Might(Plan.enemies)+(Plan.relief==null?0:Marches.Might(Plan.relief));
            if(Plan.Walled && Field.Closed) if(Stormers==Company.Guard) theirs*=1.7f; else ours*=1.7f;
            ours*=.85f+.3f*(float)new System.Random(Kills*31+units.Count+(int)Elapsed).NextDouble();
            bool won=ours>=theirs;
            float ratio=Mathf.Min(1,won?theirs/Mathf.Max(.1f,ours):ours/Mathf.Max(.1f,theirs));
            Thin(won?Company.Guard:Company.Raider,(1-Mathf.Sqrt(1-ratio*ratio))*.8f);
            Thin(won?Company.Raider:Company.Guard,.7f);
            End(won);
        }
        void Thin(Company team,float share)
        {
            int fall=Mathf.RoundToInt(Count(team)*share);
            foreach(var u in units)
            {
                if(fall<=0) return;
                if(!u.Present || u.Team!=team || u==Player || u.Summoned) continue;
                u.Stun(0);
                if(u.Hit(9999,u.Position)<=0) continue;
                fall--;
                if(team==Company.Guard) LostGuard++; else RaiderLoss++;
            }
        }
    }
}
