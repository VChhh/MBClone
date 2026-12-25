using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Shapes of every weapon, in the hand and in flight. Gameplay never depends on these meshes.
    static class Workshop
    {
        const string Frost="+8FE3FF", Flame="+FF8A3C", Storm="+C9B6FF", Soul="+8DFFC0", Rune="+C59BFF";

        // Returns the length, which places the glint at the tip.
        public static float Melee(Models m,Transform hand,Weapon kind,bool mage)
        {
            if(kind<=Weapon.Axe) return Plain(m,hand,kind,mage);
            // Along this node, up is the direction of the weapon.
            var haft=Node(hand,"Haft",Vector3.zero);
            haft.localRotation=Quaternion.Euler(60,0,0);
            void Bar(string color,float x,float y,float wide,float tall,float deep=.05f,char shape='b',float roll=0)=>m.Part(haft,color,new(x,y,0),new(wide,tall,deep),shape,0,roll);
            void Point(string color,float y,float wide,float tall)=>m.Part(haft,color,new(0,y,0),new(wide,tall,.06f),'c');
            void Hilt(string color,float wide){Bar(Hide,0,.02f,.055f,.3f,.055f);Bar(color,0,.18f,wide,.06f,.09f);Bar(color,0,-.15f,.1f,.1f,.1f,'g');}
            switch(kind)
            {
                case Weapon.Spear:
                    Bar(Hide,0,.52f,.06f,1.95f,.06f);Point(Steel,1.62f,.13f,.38f);Bar(Gold,0,1.42f,.09f,.08f,.09f);
                    return 1.8f;
                case Weapon.Greatsword:
                    Hilt(Gold,.52f);Bar(Steel,0,.96f,.14f,1.5f,.045f);Bar(Bone,0,.9f,.05f,1.36f,.055f);Point(Steel,1.79f,.14f,.2f);
                    return 1.85f;
                case Weapon.Halberd:
                    Bar(Wood,0,.55f,.06f,2.1f,.06f);Bar(Steel,.17f,1.42f,.3f,.38f,.05f,'g');Bar(Steel,-.14f,1.42f,.24f,.08f,.05f,'b',14);Point(Steel,1.78f,.09f,.42f);
                    return 1.95f;
                case Weapon.Dagger:
                    Hilt(Gold,.2f);Bar(Steel,0,.38f,.075f,.36f,.035f);Point(Steel,.62f,.075f,.14f);
                    return .7f;
                case Weapon.Rapier:
                    Hilt(Gold,.16f);m.Part(haft,Gold,new(0,.14f,0),new(.24f,.09f,.24f),'g');Bar(Steel,0,.78f,.04f,1.15f,.03f);Point(Steel,1.4f,.04f,.12f);
                    return 1.45f;
                case Weapon.Mace:
                    Bar(Hide,0,.36f,.07f,.92f,.07f);Bar(Steel,0,.88f,.2f,.26f,.2f,'g');
                    for(int i=0;i<4;i++) m.Part(haft,Steel,new(Mathf.Cos(i*Mathf.PI/2)*.11f,.88f,Mathf.Sin(i*Mathf.PI/2)*.11f),new(i%2==0?.12f:.04f,.24f,i%2==0?.04f:.12f));
                    return 1;
                case Weapon.Flail:
                    Bar(Hide,0,.28f,.07f,.72f,.07f);
                    for(int i=0;i<4;i++) Bar(Ink,i%2*.03f,.68f+i*.085f,.045f,.07f,.045f,'g');
                    Bar(Steel,0,1.1f,.25f,.25f,.25f,'g');Bar(Steel,0,1.1f,.36f,.05f,.05f);Bar(Steel,0,1.1f,.05f,.36f,.05f);
                    return 1.15f;
                case Weapon.Soulscythe:
                    Bar(Ink,0,.45f,.06f,1.95f,.06f);
                    for(int i=0;i<4;i++) Bar(i==0?Steel:Soul,.14f+i*.2f,1.42f-i*i*.045f,.24f,.17f-i*.035f,.03f,'b',-i*13);
                    return 1.5f;
                case Weapon.Runestaff:
                    Bar(Wood,0,.45f,.065f,1.85f,.065f);m.Part(haft,Gold,new(0,1.42f,0),new(.32f,.05f,.32f),'r');Bar(Rune,0,1.56f,.2f,.3f,.2f,'g');
                    return 1.6f;
                case Weapon.Emberblade:
                    Hilt(Ink,.34f);Bar(Flame,0,.74f,.11f,1.05f,.04f);Bar("+FFE39D",0,.7f,.04f,.98f,.05f);Point(Flame,1.36f,.11f,.22f);
                    return 1.42f;
                case Weapon.Frostaxe:
                    Bar(Hide,0,.42f,.07f,1.05f,.07f);Bar(Frost,.15f,.86f,.34f,.42f,.06f,'g');Bar(Frost,-.09f,.86f,.18f,.1f,.05f);Point(Frost,1.06f,.07f,.2f);
                    return 1.1f;
                default:
                    Bar(Hide,0,.42f,.08f,1.1f,.08f);Bar(Steel,0,1.04f,.48f,.27f,.27f);
                    foreach(int i in new[]{-1,1}) Bar(Storm,.17f*i,1.04f,.05f,.285f,.285f);
                    return 1.2f;
            }
        }

        static float Plain(Models m,Transform hand,Weapon kind,bool mage)
        {
            float len=kind==Weapon.Pike?2.28f:1.16f;
            m.Part(hand,Gold,new(0,.04f,.09f),new(.32f,.06f,.09f),'b',-30);
            m.Part(hand,kind==Weapon.Sword?Bone:Hide,new(0,len*.26f,len*.48f),new(.089f,len,.062f),'b',60);
            if(kind is Weapon.Maul or Weapon.Axe)
                m.Part(hand,mage?"+BD8FFF":Steel,new(0,.56f,.92f),new(.24f,.32f,.34f),kind==Weapon.Maul?'b':'g',60);
            else m.Part(hand,Steel,new(0,len*.55f,len*.95f),new(.11f,.26f,.09f),'c',60);
            return len;
        }

        public static void Ranged(Models m,Transform hand,Launcher kind)
        {
            switch(kind)
            {
                case Launcher.Javelin: m.Part(hand,Wood,Vector3.zero,new(.058f,1.9f,.058f),'r',65); return;
                case Launcher.Hatchet: case Launcher.Knife: case Launcher.Firepot: case Launcher.Chakram:
                    var held=Node(hand,"Held",new(0,.05f,.05f));
                    held.localRotation=Quaternion.Euler(kind==Launcher.Chakram?70:-50,0,0);
                    Flying(m,held,kind);
                    return;
                case Launcher.Sling:
                    for(int i=0;i<4;i++) m.Part(hand,Hide,new(0,.02f-i*.12f,.03f*i),new(.03f,.13f,.03f),'b',14);
                    m.Part(hand,Hide,new(0,-.44f,.14f),new(.16f,.07f,.16f),'g');m.Part(hand,"6C7470",new(0,-.41f,.14f),Vector3.one*.12f,'g');
                    return;
                case Launcher.Wand:
                    m.Part(hand,Wood,new(0,.08f,.1f),new(.05f,.62f,.05f),'b',50);m.Part(hand,Gold,new(0,.27f,.33f),new(.09f,.07f,.09f),'b',50);
                    m.Part(hand,Rune,new(0,.35f,.42f),new(.14f,.22f,.14f),'g',50);
                    return;
            }
            bool cross=kind is Launcher.Crossbow or Launcher.Repeater;
            float size=kind==Launcher.Warbow?1.32f:1;
            string limb=kind==Launcher.Frostbow?Frost:Wood;
            if(cross) m.Part(hand,Hide,Vector3.zero,new(.1f,.13f,1.13f));
            // The stock lies on its side, so the magazine sits across it.
            if(kind==Launcher.Repeater) m.Part(hand,Wood,new(.17f,0,.02f),new(.24f,.13f,.42f));
            for(int i=-2;i<=2;i++)
                m.Part(hand,i==0?Gold:limb,new(0,.29f*size*i,-.045f*i*i),new(.055f,.33f*size,.055f),'b',-16*i);
            m.Part(hand,kind==Launcher.Frostbow?"+E4FAFF":Bone,new(0,0,-.27f),new(.012f,1.43f*size,.012f));
            m.Part(hand,Hide,new(0,-.05f,-.19f),new(.17f,.18f,.45f));
        }

        // A shot points along its own forward axis.
        public static void Flying(Models m,Transform root,Launcher kind)
        {
            switch(kind)
            {
                case Launcher.Sling: m.Part(root,"6C7470",Vector3.zero,Vector3.one*.15f,'g'); return;
                case Launcher.Hatchet:
                    m.Part(root,Hide,Vector3.zero,new(.05f,.05f,.56f));m.Part(root,Steel,new(0,.08f,.22f),new(.05f,.28f,.2f),'g');
                    return;
                case Launcher.Knife:
                    m.Part(root,Hide,new(0,0,-.12f),new(.045f,.045f,.17f));m.Part(root,Steel,new(0,0,.1f),new(.025f,.06f,.3f));
                    return;
                case Launcher.Firepot:
                    m.Part(root,"9A5B3C",Vector3.zero,new(.24f,.26f,.24f),'g');m.Part(root,Hide,new(0,.12f,0),new(.1f,.08f,.1f),'r');m.Part(root,Flame,new(0,.21f,0),new(.09f,.17f,.09f),'c');
                    return;
                case Launcher.Chakram:
                    for(int i=0;i<8;i++)
                    {
                        var turn=Quaternion.Euler(0,i*45,0);
                        m.Part(root,i%2==0?Steel:Soul,turn*new Vector3(0,0,.24f),new(.21f,.03f,.07f)).localRotation=turn;
                    }
                    return;
                case Launcher.Wand:
                    m.Part(root,Rune,Vector3.zero,Vector3.one*.2f,'g');m.Part(root,"+F3E6FF",Vector3.zero,new(.08f,.08f,.42f));
                    return;
            }
            float length=kind switch {Launcher.Javelin=>1.5f,Launcher.Repeater=>.55f,_=>.88f};
            m.Part(root,kind==Launcher.Frostbow?Frost:Hide,Vector3.zero,new(.048f,.048f,length));
            m.Part(root,Bone,new(0,0,-length*.386f),new(.08f,.12f,.24f));
        }
    }
}
