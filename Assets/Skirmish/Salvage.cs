using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Something left on the field: ammunition, or a weapon the captain can use for the rest of the battle.
    public sealed class Drop
    {
        public Vector3 At;
        public int Arrows;
        public Weapon Arm;
        public Grade Grade;
        public Transform Root;
    }

    public sealed partial class Skirmish
    {
        readonly List<Drop> drops=new();
        public IReadOnlyList<Drop> Drops=>drops;
        const int MostDrops=40;
        int quiver;
        Drop weaponNear;

        void Leave(Drop drop,Vector3 at)
        {
            if(drops.Count>=MostDrops){Destroy(drops[0].Root.gameObject);drops.RemoveAt(0);}
            drop.At=Field.Ground(at);
            drop.Root=Node(null,"Dropped",drop.At+Vector3.up*.08f);
            drop.Root.rotation=Quaternion.Euler(0,drops.Count*67%360,0);
            if(drop.Arrows>0)
                for(int i=0;i<Mathf.Min(3,drop.Arrows);i++)
                {
                    models.Part(drop.Root,Hide,new(i*.1f,0,0),new(.04f,.04f,.8f));
                    models.Part(drop.Root,Bone,new(i*.1f,0,-.32f),new(.09f,.05f,.2f));
                }
            else
            {
                models.Part(drop.Root,Hide,Vector3.zero,new(.07f,.07f,Weaponry.Of(drop.Arm).track==1?1.9f:.9f));
                models.Part(drop.Root,drop.Grade>=Grade.Fine?Gold:Steel,new(0,0,.6f),Weaponry.Of(drop.Arm).track==0?new(.1f,.04f,.8f):new(.34f,.1f,.3f));
            }
            drops.Add(drop);
        }

        // Offer a mix before repeating a category. Only actual field casualties leave gear.
        public List<Item> RecoverField()
        {
            var result=new List<Item>();
            if(!OnExpedition || InService || Plan.arena || Plan.goal==Goal.Duel)return result;
            var horses=new List<Item>();var arms=new List<Item>();var coats=new List<Item>();
            var seen=new HashSet<Steed>();
            foreach(var u in units)
            {
                if(u.Team!=Company.Raider || u.Summoned || u.Alive || u.Routed)continue;
                var g=u.Gear;
                if(u.Ride is {Alive:true} horse && horse!=Horse && strays.Contains(horse) &&
                   (!Player.Mounted || Player.Ride!=horse) && seen.Add(horse))
                    horses.Add(new Item(3,(int)g.breed,g.breedGrade));
                arms.Add(new Item(0,(int)g.weapon,g.weaponGrade,g.blade,g.grip));
                coats.Add(new Item(2,(int)g.mail,g.mailGrade));
                if(u.HasLauncher)arms.Add(new Item(1,(int)g.ranged,g.rangedGrade));
            }
            for(int i=0;result.Count<9 && i<arms.Count;i++)
            {
                if(i<horses.Count)result.Add(horses[i]);
                if(result.Count<9)result.Add(arms[i]);
                if(result.Count<9 && i<coats.Count)result.Add(coats[i]);
            }
            return result;
        }

        void LeaveBehind(Fighter fallen)
        {
            if(Plan.goal==Goal.Duel || fallen.Perched || fallen.Job is not (Role.Infantry or Role.Archer or Role.Cavalry)) return;
            Leave(fallen.Shots>0?new Drop{Arrows=Mathf.Min(5,fallen.Shots)}:
                new Drop{Arm=fallen.Gear.weapon,Grade=fallen.Gear.weaponGrade},fallen.Position);
        }

        // An arrow of the captain's that hit nobody can be used again.
        public void Spent(Vector3 at)
        {
            if(Plan.goal!=Goal.Duel && (at-Field.Clamp(at)).sqrMagnitude<4) Leave(new Drop{Arrows=1},at);
        }

        void Gather()
        {
            weaponNear=null;
            if(Player.Mounted || Player.Perched || Player.Climbing) return;
            float best=2.4f;
            for(int i=drops.Count-1;i>=0;i--)
            {
                var d=drops[i];
                float away=Vector3.ProjectOnPlane(d.At-Player.Position,Vector3.up).sqrMagnitude;
                if(away>best) continue;
                if(d.Arrows==0){weaponNear=d;best=away;continue;}
                if(Ammo>=quiver) continue;
                int taken=Mathf.Min(d.Arrows,quiver-Ammo);
                Ammo+=taken;
                Announce("Recovered ammunition   /   +"+taken);
                Destroy(d.Root.gameObject);
                drops.RemoveAt(i);
            }
        }

        bool NearestIsWeapon=>weaponNear!=null &&
            (Nearest==null || (weaponNear.At-Player.Position).sqrMagnitude<(Nearest.Root.position-Player.Position).sqrMagnitude);

        // The use key prefers siege works, then a weapon on the ground, then the horse.
        string Reachable()=>StandardNear(Player)>=0?"Recover banner":SiegeReach() ?? (NearestIsWeapon?"Take the "+Arsenal.weapons[(int)weaponNear.Arm].name.ToLowerInvariant():null);

        bool UseNearby()
        {
            if(PickUpStandard(Player) || SiegeUse())return true;
            if(!NearestIsWeapon || !Player.CanAttack) return false;
            var found=weaponNear;
            var kit=Player.Gear.Copy();
            var old=new Drop{Arm=Player.Primary,Grade=Player.PrimaryGrade};
            kit.weapon=found.Arm;kit.weaponGrade=found.Grade;
            Destroy(found.Root.gameObject);
            drops.Remove(found);
            weaponNear=null;
            Player.Equip(kit,Arsenal,Plan.allied,Livery(Plan.allied));
            Player.Bow=false;
            Leave(old,Player.Position-Player.transform.forward);
            Announce("Took the "+Player.Tool.name.ToLowerInvariant());
            return true;
        }

        string Livery(House house)=>house==House.Free?Plan.livery:null;
    }
}
