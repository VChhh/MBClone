using System;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public bool answered;
        [NonSerialized] public bool challenge;
        public void Confront(int lord,bool incoming)
        {
            foe=lord;attacked=incoming;answered=challenge=false;
        }
        public bool MayChallenge=>!answered && !concealed && (uint)foe<lords.Length && !Foe.gone &&
            !Gone(Foe.house) && Enemy(foe) && Beside(foe) && Fray==null && !(Shielded && Fortified);
        public bool Rematch=>MayChallenge && Foe.Rivalry && day>=Foe.rematchDay;
        public bool CalledOut=>Rematch || MayChallenge && NatureOf(foe)==Nature.Bold && Chance(4721+foe)<35;
        public int Acceptance=>!MayChallenge?0:Rematch?100:Mathf.Max(4,(NatureOf(foe) switch
        {
            Nature.Bold=>94,Nature.Proud=>88,Nature.Kind=>50,_=>18
        })-Mathf.Clamp((Foe.men*2-renown)/2,0,35));

        public void Decline()
        {
            if(!CalledOut)return;
            if(Rematch)Foe.rematchDay=day+4;
            answered=true;morale=Mathf.Max(0,morale-3);
            message="You refused the challenge.   -3 morale";
        }
        void Answer(BattlePlan plan,Operation op)
        {
            plan.singleCombat=false;plan.refused=false;
            if(op==Operation.Meet && !plan.waylay && MayChallenge)
            {
                if(challenge)
                {
                    plan.singleCombat=CalledOut || Chance(4811+foe)<Acceptance;
                    plan.refused=!plan.singleCombat;
                    answered=true;
                }
                else if(CalledOut)Decline();
            }
            challenge=false;
        }

        public void DuelResult(bool won)
        {
            if((uint)foe<lords.Length)
            {
                if(won){Foe.humiliated++;Foe.Grudge(3);}
                else Foe.Grudge(-3);
                Foe.rematchDay=day+4;
            }
            if(won){renown+=3;Honor(2);}
            else vigor=Mathf.Max(20,vigor-35);
        }
    }

    public sealed partial class Skirmish
    {
        Fighter rival;
        Vector3 homeLine,enemyLine;
        float duelTime;
        int openingHealth;
        bool wasRiding;
        public bool Challenging=>rival!=null;
        public Fighter Challenger=>rival;

        void StartChallenge()
        {
            if(Plan.refused){Announce("The lord refused to duel");return;}
            if(!Plan.singleCombat || !OnExpedition)return;
            rival=units.Find(u=>u.Team==Company.Raider && u.Lord==World.foe);
            if(!rival)return;
            homeLine=Player.Position;enemyLine=rival.Position;
            wasRiding=rival.Mounted;
            if(wasRiding){rival.Mount(false);rival.Ride.Root.gameObject.SetActive(false);}
            openingHealth=Player.Health;
            Player.Sparing=rival.Sparing=true;
            Player.Teleport(Field.Point(0,-3.6f),0);
            rival.Teleport(Field.Point(0,3.6f),180);
            rival.Bow=false;
            chase.Face(0);
            Announce("Duel on foot");
        }

        // Keep the armies visible. Only the two leaders advance, swing and take damage.
        void ChallengeStep(float dt)
        {
            duelTime+=dt;NoticeLeft-=dt;
            DrivePlayer(dt);
            Vector3 delta=Vector3.ProjectOnPlane(Player.Position-rival.Position,Vector3.up);
            rival.Blocking=Player.WindingUp && rival.Cooldown<=0 && rival.Stagger<=0 && rival.Brain.StrikeIndex%3==1;
            if(rival.Blocking)rival.GuardLine=Player.Cut;
            rival.Move(delta.magnitude>1.4f?delta.normalized*4:Vector3.zero,delta,dt,Field);
            if(delta.magnitude<rival.Reach && rival.CanAttack)
                rival.StartSwing(false,rival.Brain.StrikeIndex++%2==0?Line.Left:Line.Right);
            void Step(Fighter u)
            {
                if(u.Lunged(dt))LandShove(u);
                if(u.Advance(dt))Strike(u);
                u.Pose(dt);
            }
            Step(Player);Step(rival);
            projectiles.Tick(dt);
            float left=(float)Player.Health/Player.MaxHealth,right=(float)rival.Health/rival.MaxHealth;
            bool withdrew=Vector3.ProjectOnPlane(Player.Position-Field.Center,Vector3.up).sqrMagnitude>64;
            if(!withdrew && Player.Health>openingHealth*.2f && right>.2f && duelTime<45)return;
            bool won=!withdrew && left>right;
            World.DuelResult(won);
            Player.FinishDuel(World.vigor);
            rival.FinishDuel(won?65:100);
            Player.Teleport(homeLine,0);
            rival.Teleport(enemyLine,180);
            if(wasRiding){rival.Ride.Root.gameObject.SetActive(true);rival.Ride.Root.position=rival.Position;rival.Mount(true);}
            rival=null;
            foreach(var u in units)
                if(u.Present && u.Team==(won?Company.Raider:Company.Guard))u.Courage-=20;
            chase.Face(0);ReadyPower=0;
            Physics.SyncTransforms();
            SaveWorld();
            Announce(won?"Duel won!   +3 renown   +2 honor":"Duel lost! Your line is shaken");
            cues.Play("Horn");
        }
    }
}
