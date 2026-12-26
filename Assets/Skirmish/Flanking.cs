using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        const float ChargeSeconds=2;
        sealed class ChargeWindow
        {
            public readonly List<(Fighter rider,float time,Vector3 at,Vector3 way)> contacts=new();
            public readonly Dictionary<Fighter,(Fighter foe,float time)> melee=new();
            public float steadyAt;

            public bool Incoming(Fighter foe,Fighter rider)
            {
                if(foe==rider || foe.Mounted && foe.Speed>4.5f)return true;
                foreach(var hit in contacts)if(hit.rider==foe)return true;
                return false;
            }
        }
        readonly Dictionary<(Company,Group),ChargeWindow> charges=new();
        public int LargestFlank {get;private set;}
        public int DivisionsShaken {get;private set;}

        // Read the direction of the ongoing fight from the division's opponents.
        // A lone target turning its back, or four riders starting the fight, cannot qualify.
        void FlankContact(Fighter rider,Fighter victim)
        {
            if(victim==Player || victim.Summoned || victim.Brain.Fleeing)return;
            var key=(victim.Team,victim.Under);
            if(!charges.TryGetValue(key,out var window))charges[key]=window=new ChargeWindow();
            if(Elapsed<window.steadyAt)return;
            var hits=window.contacts;
            for(int i=hits.Count-1;i>=0;i--)
                if(Elapsed-hits[i].time>ChargeSeconds)hits.RemoveAt(i);
            if(hits.Count==0)window.melee.Clear();
            Vector3 way=Vector3.ProjectOnPlane(rider.Motion,Vector3.up).normalized;
            Vector3 front=Vector3.zero;
            int fighting=0;
            foreach(var u in units)
            {
                if(!u.Present || u.Team!=victim.Team || u.Under!=victim.Under || u==Player || u.Summoned || u.Brain.Fleeing)continue;
                if(u.Braced && (u.Position-victim.Position).sqrMagnitude<16 && Vector3.Dot(u.transform.forward,-way)>.35f)return;
                var enemy=u.Target;
                // A soldier may turn on a rider between impacts. Keep reading the original
                // melee only while the same opponent is alive, close and unobstructed.
                if(!enemy)continue;
                bool turned=window.Incoming(enemy,rider);
                if(turned)
                {
                    if(!window.melee.TryGetValue(u,out var pair) || Elapsed-pair.time>ChargeSeconds)continue;
                    enemy=pair.foe;
                    if(window.Incoming(enemy,rider))continue;
                }
                if(!enemy.Present || enemy.Team==victim.Team)continue;
                var d=enemy.Position-u.Position;d.y=0;
                if(d.sqrMagnitude>25 || d.sqrMagnitude<.01f || Field.Blocked(u.Chest,enemy.Chest))continue;
                if(!turned)window.melee[u]=(enemy,Elapsed);
                front+=d.normalized;fighting++;
            }
            if(fighting<2 || front.magnitude<fighting*.45f || Vector3.Dot(front.normalized,way)<-.45f)return;
            int together=1;
            for(int i=hits.Count-1;i>=0;i--)
            {
                var old=hits[i];
                if(old.rider==rider){hits.RemoveAt(i);continue;}
                if((old.at-victim.Position).sqrMagnitude<=225 && Vector3.Dot(way,old.way)>.45f)together++;
            }
            LargestFlank=Mathf.Max(LargestFlank,together);
            if(together<4){hits.Add((rider,Elapsed,victim.Position,way));return;}
            hits.Clear();window.melee.Clear();window.steadyAt=Elapsed+20;
            DivisionsShaken++;
            foreach(var u in units)
                if(u.Present && u.Team==victim.Team && u.Under==victim.Under && u!=Player && !u.Summoned &&
                    (u.Position-victim.Position).sqrMagnitude<=225)u.Courage-=15*Firmness(u);
            string notice=victim.Team==Company.Guard?"Enemy cavalry shook our line!":"Our cavalry shook their line!";
            Announce(notice+"   /   "+victim.Under);
            cues.Play("Horn",victim.Position,.7f);
        }
    }
}
