using UnityEngine;

namespace Briarwatch
{
    // Kicks and shield bashes. Both open a raised guard, and both leave the attacker open for a moment.
    public sealed partial class Skirmish
    {
        // Seconds until an enemy soldier may kick the captain again, so that a crowd cannot chain them.
        float spared;

        public bool Shove(Fighter unit)
        {
            if(!unit.CanShove) return false;
            unit.StartShove(unit.Blocking && unit.ShieldUp);
            cues.Play("Swing",unit.Position,unit==Player?.45f:.25f);
            return true;
        }

        void LandShove(Fighter unit)
        {
            Fighter target=null;
            float reach=unit.Bashing?1.75f:1.95f,best=reach*reach;
            foreach(var other in units)
            {
                if(Challenging && other!=Player && other!=rival)continue;
                if(other==unit || !other.Present || other.Mounted || other.Climbing || other.Perched || other.Team==unit.Team) continue;
                var d=Vector3.ProjectOnPlane(other.Position-unit.Position,Vector3.up);
                if(d.sqrMagnitude>best || Mathf.Abs(other.Position.y-unit.Position.y)>1 || Vector3.Dot(d.normalized,unit.transform.forward)<.55f) continue;
                if(Field.Blocked(unit.Chest,other.Chest)) continue;
                best=d.sqrMagnitude;target=other;
            }
            if(!target || target.DodgeTime>1.26f) return;
            bool guarded=target.Blocking;
            float reel=unit.Bashing?.75f:guarded?.95f:.35f;
            target.Stun(target==Player?reel*.6f:reel);
            target.Push(target.Position-unit.Position);
            if(guarded && (unit==Player || target==Player)) Announce("Guard broken");
            Damage(unit,target,unit.Bashing?7:5,Wound.Blunt);
            cues.Impact(target.Position,true,false);
        }

        // Soldiers who know their trade kick at a guard they cannot get past.
        bool KickGuard(Fighter unit,Fighter enemy,float distance)
        {
            var ai=unit.Brain;
            if(ai.Kick>0 || !enemy.Blocking || distance>1.8f || unit.Mounted || enemy.Mounted || enemy==Player && spared>0) return false;
            unit.Blocking=unit.ShieldUp && ai.StrikeIndex%2==0;
            if(!Shove(unit)) return false;
            ai.Kick=8;
            if(enemy==Player) spared=6;
            return true;
        }
    }
}
