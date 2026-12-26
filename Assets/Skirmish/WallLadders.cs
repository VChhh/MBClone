using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Skirmish
    {
        readonly float[] tilt={1,1}, braceTime=new float[2], shoveTime=new float[2], pushAfter=new float[2];
        readonly bool[] down=new bool[2];
        int lifting=-1;
        public bool LadderDown(int side)=>(uint)side<2 && down[side];

        int PushSide()
        {
            if(!Field.Closed || !Player.Perched || Plan.goal!=Goal.Hold || Player.Stagger>0)return -1;
            for(int side=0;side<2;side++)
            {
                if(down[side])continue;
                var foot=Field.Ladders[side].foot;
                float gap=Mathf.Abs(foot.x-Player.Position.x);
                // A deliberate push can clear an empty ladder. Near the stairs
                // prefer the usual way down unless someone is actually climbing.
                if(gap<.45f || gap<1.1f && units.Exists(u=>u.Present && u.OnLadder(foot)))return side;
            }
            return -1;
        }

        int FallenLadder()
        {
            if(!Field.Closed || Plan.goal!=Goal.Siege || Player.Mounted || Player.Climbing || Player.Stagger>0)return -1;
            for(int side=0;side<2;side++)
                if(down[side] && (Field.Ladders[side].foot-Player.Position).sqrMagnitude<4)return side;
            return -1;
        }

        void PushLadder(int side,Fighter defender)
        {
            var foot=Field.Ladders[side].foot;
            down[side]=true;
            shoveTime[side]=braceTime[side]=0;
            ladderFree[side]=1;
            int n=0;
            foreach(var u in units)
            {
                if(!u.Present || !u.OnLadder(foot))continue;
                u.Tumble(Field.Ground(foot-Vector3.forward*(1.7f+n++*1.55f)));
                u.Stun(1.4f,true);
                Damage(defender,u,45,Wound.Blunt);
            }
            cues.Play("Gate",foot,.6f);
            Announce("Ladder pushed away");
        }

        void UpdateLadders(float dt)
        {
            if(!Field.Closed)return;
            if(lifting>=0 && FallenLadder()!=lifting)lifting=-1;
            for(int i=0;i<2;i++)
            {
                var foot=Field.Ladders[i].foot;
                if(!down[i])
                {
                    // A wall archer needs uninterrupted time and a clear stretch of parapet.
                    if(Plan.goal!=Goal.Siege || Elapsed<pushAfter[i])continue;
                    Fighter sentry=null;
                    bool threat=false;
                    foreach(var u in units)
                    {
                        if(!u.Present)continue;
                        if(u.OnLadder(foot))threat=true;
                        if(u.Team!=Stormers && u.Perched && u.Stagger<=0 && u.Flash<=0 &&
                            Mathf.Abs(u.Position.x-foot.x)<3.1f)sentry=u;
                    }
                    shoveTime[i]=threat && sentry?shoveTime[i]+dt:0;
                    if(shoveTime[i]>=1.5f)PushLadder(i,sentry);
                    continue;
                }
                bool hands=lifting==i;
                if(ladderFree[i]<=0 && !hands)
                    foreach(var u in units)
                        if(u!=Player && u.Present && u.Team==Stormers && !u.Mounted && !u.Climbing &&
                            u.Stagger<=0 && !u.Brain.Fleeing && (u.Position-foot).sqrMagnitude<4){hands=true;break;}
                braceTime[i]=hands && ladderFree[i]<=0?braceTime[i]+dt:0;
                tilt[i]=Mathf.MoveTowards(tilt[i],braceTime[i]>0?1:0,dt*(braceTime[i]>0?.4f:2.5f));
                Field.TiltLadder(i,tilt[i]);
                if(tilt[i]<1 || braceTime[i]<=0)continue;
                down[i]=false;
                pushAfter[i]=Elapsed+14;
                if(lifting==i)lifting=-1;
                Announce("Ladder raised");
            }
        }
    }
}
