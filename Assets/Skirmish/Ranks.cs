using UnityEngine;

namespace Briarwatch
{
    // What an army looks and sounds like: banners in the ranks, war cries and cheering.
    public sealed partial class Skirmish
    {
        // A company of twelve has one banner, and every further twenty-five soldiers bring another.
        public const int FlagFrom=12, FlagEvery=25;
        public const float FlagReach=12;
        public static int Banners(int soldiers)=>soldiers<FlagFrom?0:1+(soldiers-FlagFrom)/FlagEvery;

        // Hands the banners to foot soldiers in the middle of the ranks.
        void RaiseColors(Company team,int from)
        {
            int soldiers=units.Count-from,wanted=Banners(soldiers);
            if(wanted==0) return;
            var foot=new System.Collections.Generic.List<Fighter>();
            for(int i=from;i<units.Count;i++)
                if(units[i].Team==team && units[i].Job==Role.Infantry && !units[i].Perched && units[i].Champion<0 && units[i].Lord<0) foot.Add(units[i]);
            wanted=Mathf.Min(wanted,foot.Count);
            for(int k=0;k<wanted;k++) foot[Mathf.Min(foot.Count-1,(2*k+1)*foot.Count/(2*wanted))].TakeColors();
        }

        // A soldier close to a banner loses less heart when somebody falls.
        float Firmness(Fighter u)
        {
            float trust=Trust(u);
            foreach(var b in units)
                if(b.Bearer && b.Present && b.Team==u.Team && b!=u && (b.Position-u.Position).sqrMagnitude<FlagReach*FlagReach) return .6f*trust;
            return trust;
        }

        void ColorsLost(Fighter bearer)
        {
            DropStandard(bearer);
            foreach(var u in units)
                if(u.Present && u.Team==bearer.Team && (u.Position-bearer.Position).sqrMagnitude<FlagReach*FlagReach) u.Courage-=8;
            Announce(bearer.Team==Company.Guard?"One of your banners has fallen":"An enemy banner has fallen");
            cues.Play("Horn",bearer.Position,.35f);
        }

        // Everybody shouts at once, at most every fourteen seconds a side.
        const float Breath=14;
        const int Chorus=5;
        readonly float[] quietUntil=new float[3];
        public int Cries {get;private set;}
        void Shout(Company team)
        {
            if(Elapsed<quietUntil[(int)team] || Count(team)<Chorus) return;
            Vector3 middle=Vector3.zero;int n=0;
            foreach(var u in units)
                if(u.Present && u.Team==team && u!=Player && !u.Summoned)
                {
                    middle+=u.Position;n++;
                    u.Cheer=1.2f+u.Slot%5*.12f;
                }
            if(n==0) return;
            quietUntil[(int)team]=Elapsed+Breath;
            Cries++;
            cues.Play("WarCry",middle/n,Mathf.Clamp(.3f+n*.008f,.3f,.8f));
        }

        // The first time the lines meet, both sides shout.
        bool met;
        float listen;
        void Meet(float dt)
        {
            if(met || State!=Phase.Fighting || (listen-=dt)>0) return;
            listen=.4f;
            if(Gap(Company.Guard)>(Field.Open?15:8)) return;
            met=true;
            Shout(Company.Guard);Shout(Company.Raider);
        }

        // Whoever is left standing on the winning side cheers behind the result.
        void Rejoice(Company winner)
        {
            int n=0;
            foreach(var u in units) if(u.Present && u.Team==winner && u!=Player && !u.Summoned){u.Cheer=60;n++;}
            if(n>0) cues.Play("Cheer",Mathf.Clamp(.35f+n*.01f,.35f,.85f));
        }
        void Aftermath(float dt)
        {
            foreach(var u in units)
            {
                if(u.Routed || u.Away) continue;
                if(u.Alive){u.Blocking=false;u.Halt();}
                u.Advance(dt);u.Pose(u.Alive?dt:0);
            }
        }
    }
}
