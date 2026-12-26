using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        // Project the nearest landmark onto the last leg of the march. A party
        // standing still in an older save can use the opposing party's bearing.
        (Region region,int side) Approach()
        {
            var forward=new Vector2(marchX,marchY);
            if(!float.IsFinite(forward.sqrMagnitude) || forward.sqrMagnitude<.01f)
                forward=foe>=0?Foe.At-Spot:raid>=0 && raid<bands.Count?bands[raid].At-Spot:Vector2.zero;
            var region=UnderlyingLand(Spot) switch {
                Land.Wood=>Region.Orchard,Land.Hill=>Region.Quarry,Land.Water or Land.Marsh=>Region.Ford,_=>Ground
            };
            if(forward.sqrMagnitude<.01f)return (region,0);
            var here=Spot;
            float best=float.MaxValue;
            Vector2 landmark=Vector2.zero;
            for(int i=1;i<river.Length;i++)
            {
                var line=river[i]-river[i-1];
                var near=river[i-1]+line*Mathf.Clamp01(Vector2.Dot(here-river[i-1],line)/line.sqrMagnitude);
                float distance=(near-here).sqrMagnitude;
                if(distance>=best)continue;
                best=distance;landmark=near-here;
            }
            // Roads mask water in LandAt. A road crossing still has a bridge.
            if(best<18*18)region=Region.Ford;
            else
            {
                best=float.MaxValue;
                var kind=region==Region.Orchard?Land.Wood:region==Region.Ford?Land.Marsh:Land.Hill;
                foreach(var c in country)
                {
                    if(c.land!=kind)continue;
                    var toward=new Vector2(c.x,c.y)-here;
                    if(toward.sqrMagnitude>=best)continue;
                    best=toward.sqrMagnitude;landmark=toward;
                }
            }
            float ahead=Vector2.Dot(landmark,forward);
            if(Mathf.Abs(ahead)<.01f)ahead=Mathf.Abs(forward.x)>Mathf.Abs(forward.y)?forward.x:forward.y;
            return (region,ahead>0?1:-1);
        }

        public void Orient(BattlePlan plan)
        {
            (plan.region,plan.vantage)=Approach();
        }

        public string ApproachHint
        {
            get
            {
                var (region,side)=Approach();
                if(side==0)return null;
                return region switch {
                    Region.Ford=>side<0?"Bridge near your line":"Bridge near their line",
                    Region.Orchard=>side<0?"Woods near your line":"Woods near their line",
                    _=>side<0?"You hold high ground":"They hold high ground"
                };
            }
        }
    }
}
