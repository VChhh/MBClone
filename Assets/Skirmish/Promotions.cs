using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        // Foot and bows share recruiting grounds, as do riders and mystics.
        // At elite rank the alternative is heavy training or ranged training.
        static readonly int[,] alternatives={{1,0,3,2},{2,3,0,1}};
        public static int Branch(int kind,int tier)=>alternatives[tier,kind];
        public static int Tuition(int tier)=>tier==0?14:30;
        public bool AdvanceRank(int from,int tier,int to)
        {
            if((uint)from>=4 || (uint)to>=4 || (uint)tier>=2 ||
                (from!=to && Branch(from,tier)!=to)) return false;
            int ready=tier==0?troops.Recruits(from):troops.veterans[from];
            if(ready<=0){message="Nobody here is ready for a higher rank.";return false;}
            int points=tier+1;
            if(drill<points){message=$"Requires {points} training point{(points>1?"s":"")}. Win battles to earn them.";return false;}
            if(!Pay(Tuition(tier)))return false;
            PromoteRecord(from,tier,to);
            drill-=points;
            // The roster indexer clamps higher ranks on removal, so explicitly
            // consume the chosen veteran first. Patients are outside this roster.
            if(tier==1)troops.veterans[from]--;
            troops[from]--;
            troops.Add(to,1,tier==0?1:0,tier==1?1:0);
            Learn(Lesson.Train);
            if(tier==1)tally.trained++;
            message="A soldier rose to "+RankName(Kin(to),to,tier+1)+".";
            CheckGoal();
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        static string DivisionName(int kind)=>kind switch {0=>"Infantry",1=>"Archers",2=>"Cavalry",_=>"Mages"};

        void PromotionTree(int root)
        {
            var w=World;
            var t=w.troops;
            var r=Page("Promotions",Middle,0,0,1150,656);
            Button(r,"Back",Top,-466,-49,150,WorldPage);
            Write(r,-48,"PROMOTION TREE",28,Accent);
            Label(r,Top,392,-49,342,48,16,Cream).text=$"{w.drill} training points   /   {w.crowns} crowns";
            string Name(int kind,int tier)=>Marches.RankName(w.Kin(kind),kind,tier);
            for(int i=0;i<4;i++)
            {
                int k=i;
                Slim(Button(r,DivisionName(k)+"   /   "+Name(k,0),Top,-402+i*268,-117,252,()=>PromotionTree(k),root==k),48);
            }
            void Link(float x,float y,float width,float height)=>Box(r,Top,x,y,width,height,"799694");
            void Node(float x,float y,int from,int to,int tier)
            {
                int count=tier==0?t.Recruits(to):tier==1?t.veterans[to]:t.elites[to];
                int available=tier==0?0:tier==1?t.Recruits(from):t.veterans[from];
                var card=Box(r,Top,x,y,245,tier==0?68:118,"1C3944");
                Write(card,-20,Name(to,tier)+"    × "+count,19,Accent);
                Write(card,-47,DivisionName(to),15,Quiet,24);
                if(tier==0)return;
                bool ready=available>0 && w.drill>=tier && w.crowns>=Marches.Tuition(tier-1);
                Slim(Button(card,"Train   /   "+Name(to,tier),Top,0,-86,220,()=>
                {
                    if(w.AdvanceRank(from,tier-1,to))battle.SaveWorld();
                    PromotionTree(root);
                },ready),43);
            }
            Node(0,-196,root,root,0);
            Link(0,-239,2,18);Link(0,-248,550,2);
            for(int i=0;i<2;i++)
            {
                float x=i==0?-275:275;
                int v=i==0?root:Marches.Branch(root,0);
                Link(x,-258,2,20);
                Node(x,-327,root,v,1);
                Link(x,-395,2,18);Link(x,-404,270,2);
                for(int j=0;j<2;j++)
                {
                    float leaf=x+(j==0?-135:135);
                    Link(leaf,-414,2,20);
                    Node(leaf,-483,v,j==0?v:Marches.Branch(v,1),2);
                }
            }
            Write(r,-571,"Veteran   /   1 training point + 14 crowns       Elite   /   2 training points + 30 crowns",16);
            Write(r,-612,battle.SaveProblem??w.message,17,Accent,54);
        }
    }
}
