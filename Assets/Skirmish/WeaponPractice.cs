using System;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        // Keep these indices stable in old campaigns. Melee 0..3, launchers 4..6.
        public const int WeaponCount=7, MaxPractice=5;
        public int[] experience=new int[WeaponCount];
        public static int Track(Launcher kind)=>4+(int)kind;
        public static string WeaponName(int track)=>track<4?((Weapon)track).ToString():((Launcher)(track-4)).ToString();
        public static int Threshold(int rank)=>100*rank*(rank+1);
        public int Proficiency(int track)
        {
            int level=0;
            while(level<MaxPractice && experience[track]>=Threshold(level+1))level++;
            return level;
        }

        public bool Practise(int track,int harm,bool distant)
        {
            if((uint)track>=WeaponCount || harm<=0)return false;
            int before=Proficiency(track);
            int credit=distant?harm+harm/2:harm;
            experience[track]=Mathf.Min(Threshold(MaxPractice),experience[track]+credit);
            return Proficiency(track)>before;
        }

        bool SkillsValid()=>experience?.Length==WeaponCount &&
            Array.TrueForAll(experience,x=>x>=0 && x<=Threshold(MaxPractice));
    }

    public sealed partial class BattleHud
    {
        void PracticePage()
        {
            var r=Page("Proficiency",Middle,0,0,1024,652);
            Button(r,"Back",Top,-403,-55,142,WorldPage);
            Write(r,-54,"WEAPON PRACTICE",29,Accent);
            Write(r,-106,"Damage enemies in campaign battles. Shots from 15 metres or more earn 50% extra.",17,Quiet);
            for(int i=0;i<Marches.WeaponCount;i++)
            {
                int rank=World.Proficiency(i),points=World.experience[i];
                int floor=Marches.Threshold(rank),next=Marches.Threshold(rank+1);
                float fraction=rank==Marches.MaxPractice?1:(float)(points-floor)/(next-floor);
                var row=Box(r,Top,0,-171-i*60,944,53,i%2==0?"1B3944":"15323D");
                Label(row,Middle,-350,0,192,48,18,Cream).text=Marches.WeaponName(i);
                Label(row,Middle,-170,0,122,48,16,Accent).text="Rank "+rank;
                var bar=Bar(row,61,0,302,11,"52C8B2");
                bar.rectTransform.localScale=new(fraction,1,1);
                Label(row,Middle,342,0,196,48,16,Cream).text=rank==Marches.MaxPractice?"Mastered":$"{points} / {next}";
            }
            Write(r,-602,"Each rank adds one damage with that weapon. Training targets and spells give no practice.",16,Quiet);
        }
    }
}
