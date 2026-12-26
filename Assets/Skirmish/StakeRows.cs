using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Battlefield
    {
        bool standingRows;
        public Vector3 RowCenter(int i)=>stakes[i].center;
        void SetRows(Lane[] rows)
        {
            standingRows=true;
            for(int i=0;i<3;i++)
            {
                float lane=rows[i]==Lane.Left?-11:rows[i]==Lane.Right?11:0;
                float x=lane;
                float z=2.5f+i*3.4f-South;
                // Try the nearest clear ground on either side. A house to the
                // right of the bows need not push a right-hand row into the centre.
                for(int j=0;j<=2*Radius;j++)
                {
                    float offset=((j+1)/2)*(j%2==0?1:-1);
                    float candidate=lane+(lane<0?-offset:offset);
                    if(Mathf.Abs(candidate)>Radius-5)continue;
                    var at=Point(candidate,z);
                    if(walls.Exists(b=>Mathf.Abs(b.center.x-at.x)<b.extents.x+4.2f && Mathf.Abs(b.center.z-at.z)<b.extents.z+.7f))continue;
                    x=candidate;
                    break;
                }
                Barricade(x,z,7,.8f,false);
            }
        }

        // The path leaves clearance. Rein in a horse whose momentum would cut the corner.
        public void SteerPastStakes(Vector3 at,ref Vector3 velocity,ref Vector3 desired)
        {
            if(!standingRows)return;
            foreach(var row in stakes)
            {
                var d=at-row.center;d.y=0;
                var nearest=new Vector3(Mathf.Clamp(d.x,-row.extents.x,row.extents.x),0,Mathf.Clamp(d.z,-row.extents.z,row.extents.z));
                var away=d-nearest;
                if(away.sqrMagnitude>16 || away.sqrMagnitude<.0001f)continue;
                var n=away.normalized;
                float room=Mathf.Max(0,away.magnitude-1.4f);
                float close=Vector3.Dot(velocity,n);
                if(close<0)velocity-=n*Mathf.Min(0,close+room*2);
                if(Vector3.Dot(desired,n)>=-room*2)continue;
                var along=Vector3.Cross(Vector3.up,n);
                if(Vector3.Dot(along,desired)<0)along=-along;
                desired=along*desired.magnitude-n*room;
            }
        }
    }

    public sealed partial class BattleHud
    {
        void StakePage(Operation op,Lane[] rows=null)
        {
            var w=World;
            Lane lane=w.drilled?w.formation[1].lane:Lane.Centre;
            rows??=new[]{lane,lane,lane};
            Overlay=true;
            var p=Page("Stake placement",Middle,0,0,960,570);
            Write(p,-46,"SET STAKES",30);
            Write(p,-91,"They hurt horses on both sides and give no cover.",18,Quiet);
            Write(p,-137,"Choose a sector for each row. The bow mark shows your archers.",17);
            for(int col=0;col<3;col++)
            {
                var sector=new[]{Lane.Left,Lane.Centre,Lane.Right}[col];
                float x=-170+col*238;
                Label(p,Top,x,-190,218,34,17,sector==lane?Accent:Quiet).text=sector.ToString()+(sector==lane?"   /   Bows":"");
                for(int i=0;i<3;i++)
                {
                    int row=i;
                    float y=-382+i*70;
                    if(col==0)Label(p,Top,-366,y,140,48,16,Cream).text="Row "+(i+1);
                    Button(p,rows[row]==sector?"Stakes":"Move here",Top,x,y,216,()=>{rows[row]=sector;StakePage(op,rows);},rows[row]==sector);
                }
            }
            Write(p,-438,"You have to lead this one yourself.",16,Quiet);
            Button(p,"Back",Top,-205,-502,275,WorldPage);
            Button(p,"Fight   /   1 timber",Top,149,-502,360,()=>
            {
                w.stakeRows=rows;battle.Depart(op);w.stakeRows=null;
                if(!battle.Playing)WorldPage();
            },true);
        }
    }
}
