using System;
using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // What a battle leaves behind: the captain's share of the loot, and who paid for it.
    public sealed partial class Marches
    {
        // Loot the captain has not chosen from yet, and how many pieces are the captain's by right.
        public List<Item> haul=new();
        public int shares;
        public int Leavings { get{int sum=0;foreach(var i in haul) sum+=i.Value;return sum/5;} }

        public bool fieldLoot;
        string Spoils(int enemies,bool rich,List<Item> recovered)
        {
            Divide();
            var rng=new System.Random(day*977+wins*131+here);
            int n=Mathf.Clamp(1+enemies/9,1,4);
            if(recovered!=null)
            {
                fieldLoot=true;
                int take=Mathf.Min(n*2+1,recovered.Count);
                haul.AddRange(recovered.GetRange(0,take));
                shares=Mathf.Min(n,take);
                return take>0?$"Choose {shares} of {take} pieces of loot":"Nothing is left to share out.";
            }
            // Battles resolved on the map have no equipment instances.
            for(int i=0;i<n*2+1;i++)
            {
                int slot=rng.Next(13) switch {<4=>0,<6=>1,<9=>2,9=>3,var k=>k-6};
                int luck=rng.Next(100)+(rich?18:0)+level*2;
                var grade=luck>=104?Grade.Master:luck>=70?Grade.Fine:luck>=32?Grade.Plain:Grade.Worn;
                bool special=slot==0 && rng.Next(3)==0;
                haul.Add(new Item(slot,slot<2?Weaponry.Find(rng,slot):rng.Next(Item.Kinds(slot)),grade,special?rng.Next(3):0,special?rng.Next(3):0));
            }
            shares=n;
            return $"Choose {shares} of {haul.Count} pieces of loot";
        }

        public void Claim(int index)
        {
            if((uint)index>=haul.Count || shares<=0) return;
            if(pack.Count>=PackSize){message="Make room in your pack first.";return;}
            var item=haul[index];
            haul.RemoveAt(index);pack.Add(item);shares--;
            message="You took: "+item.Name+".";
            if(shares>0) return;
            int rest=Divide();
            if(rest>0) message+=$"   The rest was sold for {rest} crowns.";
        }
        // The company sells what the captain leaves.
        public int Divide()
        {
            int worth=Leavings;
            crowns+=worth;haul.Clear();shares=0;fieldLoot=false;
            return worth;
        }
        void HaulValid()
        {
            haul??=new();
            haul.RemoveAll(i=>i==null || !i.Valid);
            if(haul.Count>9) haul.RemoveRange(9,haul.Count-9);
            shares=haul.Count==0?0:Mathf.Clamp(shares,1,4);
            if(Array.IndexOf(stakes,wager)<0) wager=0;
        }

        // The last battle's dead and wounded, by troop type and rank.
        [NonSerialized] public int[] buried=new int[12], patched=new int[12];
    }

    public sealed partial class Skirmish
    {
        // Enemies struck down by the captain (0) and by each division.
        public readonly int[] Felled=new int[5];
        void Credit(Fighter attacker)
        {
            if(attacker.Service is {} veteran)
            {
                veteran.kills++;
                if(veteran.Known)attacker.Title=veteran.Name;
            }
            if(attacker.Team==Company.Guard) Felled[attacker==Player?0:(int)attacker.Division]++;
        }

        public (int fought,int fell) Tally(Company team,Group group)
        {
            int fought=0,fell=0;
            foreach(var u in units)
            {
                if(u==Player || u.Team!=team || u.Division!=group || u.Summoned) continue;
                fought++;if(!u.Alive) fell++;
            }
            return (fought,fell);
        }
        public string Named(bool fallen)
        {
            var names=new List<string>();
            foreach(var u in units) if(u.Team==Company.Guard && u!=Player && u.Title!=null && u.Alive!=fallen) names.Add(u.Title);
            return string.Join("   /   ",names);
        }
    }

    public sealed partial class BattleHud
    {
        static readonly string[] divisions={"Infantry","Archers","Cavalry","Mages"};
        void ReportPage()
        {
            var r=Page("Battle report",Middle,0,0,980,640);
            Box(r,Top,0,-2,980,4,Accent);
            Write(r,-46,"BATTLE REPORT",30);
            void Row(float y,string a,string b,string c,string d,string e,string f,string color,int size=17)
            {
                string[] cells={a,b,c,d,e,f};
                for(int i=0;i<6;i++) Label(r,Top,-370+i*150,y,170,40,size,color).text=cells[i];
            }
            Row(-104,"","Fought","Fell","Struck down","Enemies","Fell",Quiet,16);
            Row(-142,"Captain","1",battle.Player.Alive?"-":"1",battle.Felled[0].ToString(),"","",Cream);
            for(int i=0;i<4;i++)
            {
                var ours=battle.Tally(Company.Guard,(Group)(i+1));
                var theirs=battle.Tally(Company.Raider,(Group)(i+1));
                Row(-180-i*38,divisions[i],ours.fought.ToString(),ours.fell.ToString(),battle.Felled[i+1].ToString(),theirs.fought.ToString(),theirs.fell.ToString(),Cream);
            }
            float y=-352;
            void Line(string title,string text)
            {
                if(text=="") return;
                Label(r,Top,-370,y,170,40,17,Accent).text=title;
                Wrap(r,y,text,16,Cream,690,44).rectTransform.anchoredPosition=new(95,y);
                y-=48;
            }
            if(battle.OnExpedition && World!=null)
            {
                string Ranks(int[] count)
                {
                    var parts=new List<string>();
                    for(int i=0;i<12;i++) if(count[i]>0) parts.Add(Marches.RankName(World.Kin(i/3),i/3,i%3)+"   "+count[i]);
                    return string.Join("   /   ",parts);
                }
                Line("Dead",Ranks(World.buried));
                Line("Wounded",Ranks(World.patched));
            }
            Line("Struck down",battle.Named(true));
            Line("Unharmed",battle.Named(false));
            Button(r,"Back",Top,0,-590,300,()=>SetScreen(battle.State),true);
        }

        void SpoilsPage(Action back)
        {
            var w=World;
            Overlay=true;
            var r=MarketPanel("Loot","SPOILS OF BATTLE",back);
            Write(r,-140,w.haul.Count==0?"Nothing is left to share out.":$"You may still take {w.shares}    /    Pack {w.pack.Count} of {Marches.PackSize}",19);
            Write(r,-178,w.fieldLoot?"Recovered from the field. The company sells whatever you leave.":"The company sells whatever you leave.",16,Quiet);
            for(int i=0;i<w.haul.Count;i++)
            {
                int n=i;
                Button(r,w.haul[i].Name+"\n"+w.haul[i].Value+" crowns",Top,-352+i%3*352,-246-i/3*82,336,()=>AtCounter(()=>w.Claim(n),()=>SpoilsPage(back)),w.haul[i].grade>=Grade.Fine);
            }
            if(w.haul.Count>0) Button(r,$"Sell it all   /   +{w.Leavings} crowns",Top,0,-520,420,()=>AtCounter(()=>
            {
                w.message=$"The rest was sold for {w.Divide()} crowns.";
            },()=>SpoilsPage(back)));
            Write(r,-606,battle.SaveProblem??w.message,17,Accent,60);
        }
    }
}
