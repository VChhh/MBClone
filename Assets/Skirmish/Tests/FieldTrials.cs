using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        static bool Probe(string flag)=>System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a==flag);
        static (string name,Goal goal,Roster friends,Roster enemies)[] ProbeArmies(bool second)=>second?new[]{
                ("bare-medium",Goal.Siege,new Roster(12,5,2,1),new Roster(10,6,1,1)),
                ("bare-strong",Goal.Siege,new Roster(24,8,3,2),new Roster(10,6,1,1)),
                ("field-even",Goal.Rout,new Roster(12,5,2,1),new Roster(12,5,3,1)),
                ("field-bows",Goal.Rout,new Roster(12,5,2,1),new Roster(9,9,1,2)),
                ("field-riders",Goal.Rout,new Roster(12,5,2,1),new Roster(10,4,6,1)),
                ("field-large",Goal.Rout,new Roster(27,12,6,4),new Roster(28,12,6,4))}:new[]{
                ("small",Goal.Siege,new Roster(4,1),new Roster(4,2)),
                ("medium",Goal.Siege,new Roster(12,5,2,1),new Roster(10,6,1,1)),
                ("large",Goal.Siege,new Roster(24,12,6,4),new Roster(22,14,4,4)),
                ("hold-small",Goal.Hold,new Roster(4,3),new Roster(9,3,0,1)),
                ("hold-medium",Goal.Hold,new Roster(9,7,1,1),new Roster(17,7,2,2)),
                ("hold-even",Goal.Hold,new Roster(9,7,1,1),new Roster(10,6,1,1)),
                ("hold-large",Goal.Hold,new Roster(18,12,3,3),new Roster(30,12,4,4))};

        // All input goes through DrivePlayer. The captain approaches the gate or the flag,
        // follows paths round obstacles and swings at the nearest enemy. No extra health.
        sealed class FootCaptain
        {
            readonly NavMeshPath route=new();
            Vector3 waypoint;
            Fighter target;
            int turns,blows;
            public void Play(Skirmish match)
            {
                var c=match.Controls;
                var me=match.Player;
                c.Move=Vector2.zero;c.Sprint=false;c.Aim=false;
                if(!me.Alive)return;
                var field=match.Field;
                bool siege=match.Plan.Walled && !match.InLastStand;
                bool assault=siege && match.Plan.goal==Goal.Siege;
                bool outside=assault && !field.Inside(me.Position);
                if(turns++%8==0 || !target || !target.Present)
                {
                    target=null;float best=float.MaxValue;
                    foreach(var u in match.Units)
                    {
                        if(!u.Present || u.Team!=Company.Raider || u.Perched || u.Climbing)continue;
                        if(match.Challenging && u!=match.Challenger)continue;
                        var d=(u.Position-me.Position).sqrMagnitude;
                        if(d>=best || siege && field.Closed && field.Inside(me.Position)!=field.Inside(u.Position))continue;
                        target=u;best=d;
                    }
                    Vector3 goal=field.Objective;
                    if(outside)goal=field.Door+Vector3.forward*(field.Closed?-1.6f:2.5f);
                    if(target && (!siege || best<36))goal=target.Position;
                    waypoint=field.NextCorner(me.Position,goal,route);
                }
                bool near=target && (target.Position-me.Position).sqrMagnitude<me.Reach*me.Reach &&
                    !field.Blocked(me.Chest,target.Chest);
                bool gate=outside && field.Closed && (me.Position-field.Door).sqrMagnitude<8;
                var way=Vector3.ProjectOnPlane((near?target.Position:gate?field.Door:waypoint)-me.Position,Vector3.up);
                var turn=Vector3.SignedAngle(Camera.main.transform.forward,way,Vector3.up);
                c.Pointer=new Vector2(Mathf.Clamp(turn,-6,6)/(.105f*Options.Look),0);
                if(!near && !gate && way.sqrMagnitude>1 && Mathf.Abs(turn)<50)
                {
                    c.Move=Vector2.up;c.Sprint=way.sqrMagnitude>36;
                }
                if((near || gate) && Mathf.Abs(turn)<40 && me.CanAttack)
                {
                    if(gate || ++blows%3==0)c.Heavy=true;
                    else c.Attack=true;
                }
            }
        }

        sealed class TrialResults
        {
            readonly int[] won=new int[2],timed=new int[2],lost=new int[2],fallen=new int[2],duration=new int[2];
            readonly int[] contacts=new int[5];
            int entered,skipped,changed,previous,total,streetSeconds,shocks;
            public void Fight(Skirmish match,string title,int index,int version)
            {
                var captain=new FootCaptain();
                int start=0;
                for(int step=1;step<=60*360 && match.Playing;step++)
                {
                    captain.Play(match);
                    match.Simulate(Dt);match.Controls.ClearPresses();
                    if(start==0 && match.InStreet)start=step;
                    if(match.Playing && step>=60*240 && step%3600==0)
                    {
                        var left=match.Units.Where(u=>u.Present).Select(u=>$"{u.Team} {u.Health} at {u.Position-match.Field.Center} {u.Brain?.Intent}");
                        Debug.Log($"## long {title} {index} v{version} {step/60}s {match.Mission} {string.Join(", ",left)}");
                    }
                }
                int result=match.Playing?2:match.State==Phase.Won?1:0;
                if(result==1)won[version]++;
                if(match.Playing)timed[version]++;
                if(!match.Player.Alive)fallen[version]++;
                if(match.InStreet)entered++;
                if(match.Plan.town && match.Plan.street && !match.InStreet &&
                    match.Waiting(match.Stormers==Company.Guard?Company.Raider:Company.Guard)>0 &&
                    match.Progress>=(match.Plan.goal==Goal.Siege?10:12))skipped++;
                duration[version]+=Mathf.RoundToInt(match.Elapsed);
                int deaths=match.Units.Count(u=>u.Team==Company.Guard && !u.Alive && !u.Summoned);
                lost[version]+=deaths;
                if(version==1)
                {
                    total++;
                    if(result!=previous)changed++;
                    contacts[Mathf.Min(4,match.LargestFlank)]++;
                    shocks+=match.DivisionsShaken;
                    if(start>0)streetSeconds+=Mathf.RoundToInt(match.Elapsed-start*Dt);
                }
                previous=result;
                Debug.Log($"## play {title} {index} v{version} {match.State} time={match.Elapsed:0.0} hp={match.Player.Health} fell={deaths} at={start*Dt:0.0} wait={match.Waiting(Company.Guard)}/{match.Waiting(Company.Raider)} progress={match.Progress:0.0} peak={match.LargestFlank} shocks={match.DivisionsShaken}");
            }
            public void Report(string title)
            {
                Debug.Log($"## survey {title} {total} pairs wins {won[0]}/{won[1]} expired {timed[0]}/{timed[1]} downs {fallen[0]}/{fallen[1]} lost {lost[0]}/{lost[1]} duration {duration[0]}/{duration[1]} street {entered} skipped {skipped} streetSeconds {streetSeconds} changes {changed} peak {string.Join(",",contacts)} shocks {shocks}");
                Assert.Zero(skipped,title+" bypassed a street reserve");
                Assert.Zero(timed.Sum(),title+" unresolved at 360 seconds");
            }
        }

        // Riders and infantry start on opposing lines. No scripted contacts or teleports.
        IEnumerator OpenCharges()
        {
            bool rear=Probe("-rearRanks");
            foreach(bool ally in new[]{false,true})
            {
                var trial=new TrialResults();
                string title=(rear?"rear ":"")+(ally?"allied riders":"enemy riders");
                for(int i=0;i<12;i++)
                    for(int version=0;version<2;version++)
                    {
                        yield return Reload();
                        var p=game.Plan;
                        p.flankShock=version==1;p.ground=41+i;
                        var horse=new Roster(12+i%3,4,6+i%4*2,1);
                        var line=new Roster(16+i%4,6+i%3,1,1);
                        if(rear)
                        {
                            horse=new Roster(8+i%3,0,5+i%4);
                            line=new Roster(15+i/2,0);
                        }
                        p.friends=ally?horse:line;p.enemies=ally?line:horse;
                        game.Begin(false);
                        if(rear)RearRanks();
                        trial.Fight(game,title,i,version);
                    }
                trial.Report(title);
            }
        }

        // Offer a clean run behind a fighting line. Only the starting positions and
        // order are arranged. Target choice, steering, bracing and contacts are live.
        void RearRanks()
        {
            game.Issue(Group.All,Order.Charge,game.Field.Center);
            foreach(var team in new[]{Company.Guard,Company.Raider})
            {
                bool south=team==Company.Guard;
                int foot=0,horse=0;
                foreach(var u in game.Units.Where(u=>u.Team==team))
                {
                    float x,z;
                    if(u.Mounted){x=(horse++-3)*2.1f;z=-14;}
                    else if(u==game.Player){x=-9;z=4;}
                    else{x=(foot%10-4.5f)*1.7f;z=1.55f+1.65f*(foot++/10);}
                    u.Teleport(game.Field.Point(x,south?-z:z),south!=u.Mounted?0:180);
                }
            }
            Physics.SyncTransforms();
        }

        IEnumerator ReplayTimeouts()
        {
            foreach(bool second in new[]{false,true})
            foreach(var (name,goal,friends,enemies) in ProbeArmies(second))
            {
                if(name is not ("small" or "hold-medium" or "hold-large" or "field-riders"))continue;
                foreach(string mode in new[]{"healed","idle","active"})
                {
                    yield return Reload();
                    var p=game.Plan;
                    p.goal=goal;p.friends=friends.Copy();p.enemies=enemies.Copy();
                    if(second)p.engines=Engines.None;
                    game.Begin(false);
                    var captain=new FootCaptain();
                    int lastDamage=0,alone=0,damage=0;
                    for(int frame=0;game.Playing && frame<300*60;frame++)
                    {
                        if(mode=="active")captain.Play(game);
                        Tick(1);
                        if(mode!="healed" || frame>=240*60)continue;
                        int hit=game.Player.MaxHealth-game.Player.Health;
                        damage+=hit;
                        if(frame>=225*60)lastDamage+=hit;
                        game.Player.Heal(200);
                        if(alone==0 && game.Count(Company.Guard)==1 && game.Waiting(Company.Guard)==0)alone=frame+1;
                        if(frame==240*60-1)
                            Debug.Log($"## timeout {name} at 240s alone {alone/60f:0.0}s hall={game.InHall} active={game.Count(Company.Raider)} waiting={game.Waiting(Company.Raider)} total={damage} last15={lastDamage}");
                    }
                    Debug.Log($"## timeout {name} {mode} {game.State} {game.Elapsed:0.00}s kills={game.Kills} hp={game.Player.Health}");
                    Assert.IsFalse(game.Playing,name+" "+mode+" still fighting after 300s");
                }
            }
        }
    }
}
