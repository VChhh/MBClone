using System;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public int tours,merit,wagesEarned;
        [NonSerialized] int officer=-1;
        [NonSerialized] Band quarry;
        public bool HasCommand=>merit>=3;
        public int SoldierPay=>HasCommand?42:merit>0?28:18;
        public string SoldierRank=>HasCommand?"Field officer":merit>0?"Veteran soldier":"Foot soldier";

        public bool CanEnlist(int i)
        {
            if((uint)i>=lords.Length || Barred || concealed || Marching || camp>=0 || !Beside(i))return false;
            var l=lords[i];
            return !l.gone && l.under==0 && l.men>=4 && (Ally(l.house) || unsworn && !Hired && !Hostile(l.house) && !Wanted(l.house)) && FightOf(i)==null;
        }

        // Sign on for one day's sortie. The captain's company stays in camp.
        void Enlist(BattlePlan plan,int i)
        {
            officer=i;
            var l=lords[i];
            plan.allied=l.house;
            plan.friends=Army(l.house,Mathf.Min(l.men,BattlePlan.Most-2));
            plan.lords.Add((i,l.name,false));
            plan.deploy=false;plan.formation=CompanySetup.Standard();plan.camp=false;
            plan.captain=new Loadout{skin=gear.skin,hair=gear.hair,beard=gear.beard,mail=merit>0?Mail.Chain:Mail.Leather,
                weapon=HasCommand?Weapon.Greatsword:Weapon.Sword,skill=gear.skill,power=gear.power,focus=gear.focus};
            HouseArms.Issue(plan.captain,Role.Infantry,l.house,HasCommand?2:merit>0?1:0,1);
            quarry=null;
            float limit=120;
            foreach(var b in bands)
            {
                float gap=Vector2.Distance(b.At,Spot);
                if(gap>=limit || b.calm>day)continue;
                limit=gap;quarry=b;
            }
            // With no visible band, take the same local patrol as an independent company.
            if(quarry==null)return;
            faced=against=quarry.men;
            plan.enemies=Army(plan.opposing,Mathf.Min(against,BattlePlan.Most));
            plan.relief=null;
            if(quarry.Deserters)FaceDeserters(plan,quarry);
        }

        void PaySoldier(bool won,int kills,Roster lost,bool fell)
        {
            if((uint)officer>=lords.Length)return;
            var l=lords[officer];officer=-1;
            l.men=Mathf.Max(0,l.men-lost.Total);
            int pay=won?SoldierPay:SoldierPay/2;
            if(won && quarry!=null && bands.Contains(quarry))Forget(bands.IndexOf(quarry));
            quarry=null;
            tours++;
            if(won){l.favor+=2;if(!fell)merit++;}
            wagesEarned+=pay;crowns+=pay;
            tally.downed+=kills;Gain(10+kills*6);
            Advance();hour=Morning;
            if(!Barred)message=l.name+"   /   "+SoldierRank+"   /   +"+pay+" crowns";
        }
    }

    public sealed partial class Skirmish
    {
        public bool InService=>OnExpedition && operation==Operation.Service;
        public bool UnderOrders=>InService && !World.HasCommand;
        bool sentForward;
        string ServiceOrder=>Plan.lords[0].name+"   /   "+(sentForward?"Charge with the line":"Hold with the line");

        void ReceiveOrders()
        {
            if(!UnderOrders)return;
            Issue(Group.All,Order.Hold,Player.Position+Vector3.forward*4);
            Announce(ServiceOrder);
        }
        void FollowOrders()
        {
            if(sentForward || Elapsed<6)return;
            sentForward=true;
            Issue(Group.All,Order.Charge,Player.Position);
            Announce(ServiceOrder);
        }
    }

    public sealed partial class BattleHud
    {
        void ServicePage()
        {
            var w=World;
            var r=Book("Army service");
            Write(r,-181,$"{w.SoldierRank}   /   Patrols {w.tours}   /   Earnings {w.wagesEarned}",21,Accent);
            Wrap(r,-262,"Sign on for one day with a nearby allied lord. Your company stays behind. Return the issued kit after the fight. Survive three victories to earn command.",18,Cream,930,92);
            Write(r,-340,$"Victories {w.merit}   /   {w.SoldierPay} crowns for victory, half for defeat",18,Quiet);
            int n=0;
            for(int i=0;i<w.lords.Length && n<6;i++)
            {
                if(!w.CanEnlist(i))continue;
                int id=i;
                var lord=w.lords[i];
                Button(r,"Serve   /   "+lord.name+"   /   "+lord.men+" men",Top,n%2==0?-242:242,-414-n/2*72,450,()=>battle.Depart(Operation.Service,false,id),true);
                n++;
            }
            if(n==0)Write(r,-458,"Meet a free allied lord with at least four soldiers.",19,Quiet);
        }
    }
}
