using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Where the captain buys weapons. A type that was bought once can be taken up again for nothing.
    public sealed partial class BattleHud
    {
        void ArmsPage(int slot=0,int pick=-1)
        {
            var w=World;
            var g=w.gear;
            int held=slot==0?(int)g.weapon:(int)g.ranged;
            bool plain=slot==0?g.weaponGrade==Grade.Plain && g.blade==0 && g.grip==0:g.rangedGrade==Grade.Plain;
            if(pick<0) pick=held;
            var r=MarketPanel("Arms","ARMS",WorldPage);
            Slim(Button(r,"Melee weapons",Top,-416,-142,254,()=>ArmsPage(0),slot==0),46);
            Slim(Button(r,"Ranged weapons",Top,-148,-142,254,()=>ArmsPage(1),slot==1),46);
            int columns=slot==0?4:3,count=Weaponry.Kinds(slot);
            float wide=668f/columns;
            string Name(int i)=>slot==0?((Weapon)i).ToString():((Launcher)i).ToString();
            for(int i=0;i<count;i++)
            {
                int n=i;
                bool own=(w.purchased[slot]&(1<<i))!=0;
                string state=plain && held==i?"In use":own?"Owned":Weaponry.Price(slot,i)+" crowns";
                var b=Button(r,Name(i),Top,-548+wide*(i%columns+.5f),-226-i/columns*94,wide-10,()=>ArmsPage(slot,n),pick==i);
                b.sizeDelta=new(wide-10,84);
                var title=(RectTransform)b.GetChild(0);
                title.sizeDelta=new(wide-18,40);title.anchoredPosition=new(0,14);
                Label(b,Middle,0,-20,wide-18,30,15,pick==i?Ink:own?Accent:Weaponry.Magic(slot,i)?"9FE8FF":Quiet).text=state;
            }
            var box=Box(r,Top,358,-370,424,460,"1A3540");
            Write(box,-34,Name(pick),25,Accent);
            float y=-84;
            Describe(slot,pick,(label,text)=>
            {
                bool note=label=="Note";
                if(!note) Label(box,Top,-118,y,164,34,15,Quiet).text=label;
                var t=Wrap(box,y,text,note?16:15,note?Cream:Accent,note?396:222,note?60:34);
                t.rectTransform.anchoredPosition=new(note?0:86,y-(note?10:0));
                y-=36;
            });
            bool owned=(w.purchased[slot]&(1<<pick))!=0;
            if(plain && held==pick) Label(box,Top,0,-418,380,44,17,Quiet).text="In use";
            else Button(box,owned?"Take it up":$"Buy for {Weaponry.Price(slot,pick)} crowns",Top,0,-418,380,()=>AtCounter(()=>w.Equip(slot,pick),()=>ArmsPage(slot,pick)),true);
            Write(r,-618,battle.SaveProblem??w.message,17,Accent,60);
        }
    }
}
