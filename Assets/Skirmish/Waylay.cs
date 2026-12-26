using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        // A pending opportunity uses the normal meeting's lord or band, so it
        // blocks travel and survives a reload like any other contact.
        public bool concealed;
        public int hidOn;
        public bool CoverForAmbush=>afield && LandAt(Spot) is Land.Wood or Land.Hill;
        public int Exposure=>Mathf.Clamp(24+Size/2+herd*2-4*Skill(7)-Helps(Office.Scout)-
            (FreeCompanion(1)?6:0)-(Dark?12:0)-(Sky==Weather.Fog?9:0),5,95);

        bool PassingLord(int i)=>i>=0 && i<lords.Length && !lords[i].gone && !Gone(lords[i].house) &&
            Enemy(i) && Beside(i) && FightOf(i)==null && lords[i].follow<=0;
        public bool Opportunity=>concealed && CoverForAmbush && (foe>=0?PassingLord(foe):
            ambush>0 && raid>=0 && raid<bands.Count && bands[raid].men==ambush && (bands[raid].At-Spot).sqrMagnitude<=Touch*Touch);

        public void LieInWait()
        {
            if(Halted())return;
            if(!CoverForAmbush){message="Find woods or hills to lay an ambush.";return;}
            if(hidOn==day){message="Wait until tomorrow to hide again.";return;}
            Stop();
            for(int h=0;h<24;h++)
            {
                Pass(1,true);
                if(Barred)return;
                for(int i=0;i<lords.Length;i++)
                {
                    if(!PassingLord(i) || (lords[i].At-Spot).sqrMagnitude>Touch*Touch)continue;
                    Confront(i,false);cornered=false;
                    Discover(3000+i);attacked=!concealed;return;
                }
                for(int i=0;i<bands.Count;i++)
                {
                    var b=bands[i];
                    if(b.calm>day || b.men<1 || (b.At-Spot).sqrMagnitude>Touch*Touch)continue;
                    raid=i;ambush=b.men;hunted=false;duty=-1;
                    Discover(3100+i);return;
                }
            }
            message="A day passed without a target.";
        }

        void Discover(int salt)
        {
            hidOn=day;
            concealed=Chance(salt+(int)hour*51)>=Exposure;
            message=concealed?"They have not seen you.":"Their scouts spotted you.";
        }
        public void PassBy()
        {
            if(!concealed)return;
            concealed=false;
            if(foe>=0){foe=-1;quietUntil=Mathf.Max(day+1,quietUntil);}
            else {ambush=0;Lull();}
            message="You let them go.";
        }
        void RestoreWatch()
        {
            if(hidOn<0 || hidOn>day)hidOn=0;
            if(concealed && !Opportunity)concealed=false;
        }
        Operation AfterContact(Operation op)
        {
            if(op!=Operation.Waylay)return op;
            concealed=false;
            return foe>=0?Operation.Meet:Operation.Ambush;
        }
    }

    public sealed partial class Skirmish
    {
        public bool Surprised=>Plan.waylay && Elapsed<10;
        void SpringTrap()
        {
            // The road crosses the view. A few files keep even large hosts in bounds.
            int n=Count(Company.Raider);
            int files=Mathf.Max(Mathf.CeilToInt(n/36f),n<16?1:2);
            int rows=Mathf.CeilToInt(n/(float)files),i=0,j=0;
            Player.Teleport(Field.Point(0,-12),0);
            Horse.Root.position=Field.Point(2.45f,-12);
            foreach(var u in units)
            {
                if(!u.Present || u==Player)continue;
                bool foe=u.Team==Company.Raider;
                var p=foe?Field.Point((i/files-(rows-1)*.5f)*2.35f,5+i%files*2.1f):
                    Field.Point(((j%16)-(Mathf.Min(16,Count(Company.Guard)-1)-1)*.5f)*2,-15-j/16*2.2f);
                if(foe)i++;else j++;
                u.Teleport(ClearSpawn(p),foe?90:0);
                if(u.Mounted)u.Ride.Root.position=u.Position;
            }
            Announce("Ambush! Their column is exposed.");
        }
    }
}
