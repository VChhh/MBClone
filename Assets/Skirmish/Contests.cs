using UnityEngine;

namespace Briarwatch
{
    // Single: three rivals, one after another. Teams: four against four, three times. Mounted: three riders with lances.
    public enum Lists { Single, Teams, Mounted }

    public sealed partial class Marches
    {
        // Each town changes its event every second day.
        public Lists Event=>(Lists)((day/2+here)%3);
        static readonly int[] stakes={0,25,50,100};
        public int wager;
        // The better the captain is known, the less a bet pays.
        public int Payout=>renown<30?4:renown<80?3:2;
        public void Bet()
        {
            int next=System.Array.IndexOf(stakes,wager)+1;
            wager=next<stakes.Length && crowns>=stakes[next]?stakes[next]:0;
        }

        void Medal(bool won,int rounds)
        {
            ScoreTown(rounds);
            var event_=Event;
            int stake=Mathf.Min(wager,crowns);
            wager=0;
            boutDay=day+4;
            crowns+=rounds*25+(won?stake*(Payout-1):-stake);
            renown+=rounds*2;Gain(rounds*20);
            string bet=stake==0?"":won?$"   /   Your bet paid {stake*Payout}":$"   /   Your bet of {stake} is lost";
            if(won)
            {
                var prize=event_ switch {
                    Lists.Mounted=>new Item(3,1+day%2,Grade.Master),
                    Lists.Teams=>new Item(4+day%3,2,Grade.Master),
                    _=>new Item((day+here)%3,(day*3+here)%((day+here)%3==2?3:7),Grade.Master)
                };
                message=$"Champion of {Site.name}!   +75 crowns, +6 renown, {Stow(prize)}{bet}";
                tally.champion++;Favor(here,8);Tell("You won the tournament in "+Site.name+".");
            }
            else message=$"Out after {rounds} win{(rounds==1?"":"s")}.   +{rounds*25} crowns{bet}";
            string outcome=message;
            Advance();
            message=outcome;
        }
    }

    public sealed partial class Skirmish
    {
        public const int TeamSize=4;
        // Rounds of a tournament the captain has won so far.
        public int RoundsWon=>State==Phase.Won?Plan.waves+1:Wave-1;

        // Each round brings tougher rivals, with a breather between them.
        void NextRival()
        {
            int round=Wave-1+Plan.yard;
            if(Wave>1) Player.Heal(70);
            if(Plan.lists==Lists.Teams){NextTeam(round);return;}
            bool riders=Plan.lists==Lists.Mounted;
            if(riders) Saddle(round>0);
            var kit=new Loadout();
            kit.Choose(riders?Calling.Lancer:round==1?Calling.Hunter:round==2?Calling.Lancer:Calling.Warden);
            kit.power=round*2;kit.skill=round*3;
            float far=riders?12:7;
            var rival=Spawn(Company.Raider,riders?Role.Cavalry:Role.Infantry,0,Player.Position.z>Field.Center.z?-far:far,kit);
            rival.Train(Plan.arena?20+round*35:65);
            NameContender(rival);
            rival.ManualGuard=true;
            Physics.SyncTransforms();
        }

        // Grooms bring a fresh horse for every round.
        void Saddle(bool again)
        {
            if(again) Horse.Refresh();
            if(Player.Mounted) return;
            Horse.Root.SetPositionAndRotation(Player.Position,Player.transform.rotation);
            Player.Mount(true);
            Player.Ride=Horse;
            rideSpeed=0;
        }

        // Fallen team-mates are replaced before the next round.
        void NextTeam(int round)
        {
            float far=Player.Position.z>Field.Center.z?-1:1;
            foreach(var u in units) if(u!=Player && u.Present && u.Team==Company.Guard) u.Heal(60);
            for(int i=Count(Company.Guard);i<TeamSize;i++) Enter(Company.Guard,i,-far,1);
            for(int i=0;i<TeamSize;i++) Enter(Company.Raider,i,far,round);
            Physics.SyncTransforms();
        }
        void Enter(Company team,int place,float half,int tier)
        {
            var role=place==TeamSize-1?Role.Archer:Role.Infantry;
            float x=(place-1.5f)*2.4f,z=half*(role==Role.Archer?9.5f:7.5f);
            var unit=Spawn(team,role,x,z,null,tier);
            unit.Teleport(ClearSpawn(Field.Point(x,z)),half>0?180:0);
            if(team==Company.Raider && place==0)NameContender(unit);
            unit.Slot=place;
        }
    }

    public sealed partial class BattleHud
    {
        public void Arena()
        {
            var w=World;
            var yard=new System.Collections.Generic.List<(string,System.Action)>();
            if(w.Yard) for(int i=0;i<3;i++)
            {
                int rank=i;
                yard.Add(($"Practice bout   /   {new[]{"A guardsman","A sergeant","The champion of the yard"}[i]}   /   {Marches.SparPay(i)} crowns",()=>{w.sparring=rank;battle.LeaveTown();battle.Depart(Operation.Spar);}));
            }
            if(w.CanEnterFinal)yard.Insert(0,("Enter the final",()=>{battle.LeaveTown();battle.Depart(Operation.Final);}));
            if(!w.Tournament && w.CanEnterFinal)
            {
                Desk("The lists","One final each season. The champion wins 240 crowns and 12 renown.",yard.ToArray());return;
            }
            if(!w.Tournament){Desk("The lists","No tournament today. The town holds one on most days, and you must wait four days after entering one."+(w.Yard?" The practice yard is open.":""),yard.ToArray());return;}
            if(w.wager>w.crowns) w.wager=0;
            string about=w.Event switch {
                Lists.Teams=>"Four against four, three times over. Fallen team-mates are replaced between rounds.",
                Lists.Mounted=>"Three riders with lances, one after another. The town lends you a lance.",
                _=>"Three rivals, one after another, on foot."
            };
            yard.InsertRange(0,new (string,System.Action)[]{
                ("Enter the tournament",()=>{battle.LeaveTown();battle.Depart(Operation.Bout);}),
                (w.wager==0?"Bet on yourself":$"Your bet   /   {w.wager} crowns   /   pays {w.Payout} to 1",()=>{w.Bet();battle.SaveWorld();Arena();})});
            Desk("The lists",about+" Each win pays 25 crowns. The champion takes a master-made prize.",yard.ToArray());
        }
    }
}
