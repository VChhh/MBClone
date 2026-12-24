using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Each joint is in metres relative to its parent. Gameplay never depends on these meshes.
    sealed class FighterView
    {
        readonly Fighter unit;
        readonly Transform root, torso, swordArm, bow, sword, shield, left, right;
        readonly Renderer[] plates;
        readonly Material[] originals;
        readonly Material hit;
        float stride;
        bool flashing;
        readonly TrailRenderer blade;
        static readonly string[] Skins = { "E0B08C", "C99673", "A8744F", "7C5238", "D9A47E" };

        public FighterView(Fighter unit, Models m)
        {
            this.unit = unit;
            root = Node(unit.transform, "Figure", Vector3.zero);
            torso = Node(root, "Chest", Vector3.up * .94f);
            if (unit.Job == Role.Dummy)
            {
                m.Part(torso, Wood, new(0,-.1f,0), new(.14f,1.65f,.14f));
                m.Part(torso, Hide, new(0,.32f,0), new(1.55f,.14f,.17f));
                m.Part(torso, Gold, new(0,.72f,0), new(.45f,.42f,.43f),'r');
                m.Part(torso, Hide, new(0,.82f,0), new(.62f,.08f,.62f),'r');
                for (int i = 0; i < 4; i++)
                {
                    float d = .94f - .24f * i;
                    m.Part(torso, i % 2 == 0 ? Bone : Raider, new(0,.22f,.12f + .025f*i), new(d,.03f,d),'r',90);
                }
            }
            else
            {
                string cloth = unit.Cloth;
                bool civil = unit.Job == Role.Villager;
                string skin = Skins[(unit.GetInstanceID() & 0x7fffffff) % Skins.Length];
                bool hero = unit.Job == Role.Captain;
                string trim = hero ? Gold : civil ? Hide : unit.Job==Role.Mage ? Bone : Steel;
                string steel = unit.Gear.mail switch { Mail.Plate=>"B6CBD1", Mail.Rune=>"8064B7", Mail.Chain=>"657C8D", _=>Steel };
                m.Part(torso, cloth, new(0,.24f,0), new(.66f,.65f,.44f),'r');
                m.Part(torso, Ink, new(0,.02f,0), new(.62f,.11f,.49f),'r');
                m.Part(torso, trim, new(0,.02f,.24f), new(.13f,.09f,.04f));
                m.Part(torso, cloth, new(0,-.13f,0), new(.72f,.23f,.54f),'g');
                m.Part(torso, skin, new(0,.74f,0), new(.4f,.39f,.41f),'r');
                foreach (int eye in new[] { -1, 1 }) m.Part(torso, Ink, new(.085f*eye,.75f,.2f), new(.05f,.06f,.03f));
                if (civil)
                {
                    m.Part(torso, cloth, new(0,-.42f,0), new(.66f,.62f,.52f),'r');
                    m.Part(torso, Ink, new(0,.63f,.195f), new(.11f,.025f,.03f));
                    if (unit.Gear.helm) { m.Part(torso, "D0AC52", new(0,.95f,0), new(.78f,.05f,.78f),'r'); m.Part(torso, "D0AC52", new(0,1.05f,0), new(.42f,.22f,.42f),'g'); }
                    else m.Part(torso, Hide, new(0,.93f,-.03f), new(.46f,.2f,.46f),'g');
                }
                else
                {
                m.Part(torso, unit.Gear.helm ? steel : Hide, new(0,.86f,0), new(.46f,.2f,.47f),'r');
                m.Part(torso, trim, new(0,.79f,0), new(.5f,.055f,.51f),'r');
                m.Part(torso, unit.Job==Role.Mage ? cloth : steel, new(0,.98f,0), new(.44f,.11f,.44f),'g');
                m.Part(torso, trim, new(0,.76f,.21f), new(.05f,.16f,.055f));
                }
                m.Part(torso, cloth, new(0,.57f,0), new(.49f,.12f,.5f),'r');
                if (hero)
                {
                    m.Part(torso, Gold, new(0,1.11f,-.04f), new(.11f,.28f,.32f),'g',-30);
                    m.Part(torso, Gold, new(0,1.14f,-.23f), new(.09f,.17f,.34f),'g',32);
                    m.Part(torso, cloth, new(0,.07f,-.32f), new(.69f,.99f,.09f),'b',12);
                    m.Part(torso, Gold, new(0,-.38f,-.426f), new(.7f,.038f,.1f),'b',12);
                    if (unit.Gear.crest!=0)
                        for(int k=-1;k<=1;k+=2)
                            m.Part(torso,unit.Gear.crest==1?Bone:Ink,new(.2f*k,.06f,-.39f),new(.06f,.8f,.04f),'b',12);
                    m.Part(torso, Gold, new(0,.18f,-.365f), new(.18f,.18f,.03f),'b',12,45);
                }
                Transform Leg(float x)
                {
                    var leg = Node(root, "Leg", new(x,.85f,0));
                    m.Part(leg, Ink, new(0,-.26f,0), new(.23f,.52f,.25f),'r');
                    m.Part(leg, unit.Gear.boots ? Hide : Ink, new(0,-.6f,0), new(.24f,.39f,.26f),'r');
                    m.Part(leg, Ink, new(0,-.77f,.05f), new(.25f,.16f,.37f));
                    m.Part(leg, Steel, new(0,-.44f,.085f), new(.25f,.16f,.15f),'g');
                    return leg;
                }
                left = Leg(-.17f);
                right = Leg(.17f);
                foreach (int sign in new[] { -1, 1 })
                {
                    m.Part(torso, civil ? cloth : trim, new(.34f*sign,.46f,0), new(.31f,.2f,.44f),'g');
                    m.Part(torso, Ink, new(.36f*sign,.28f,0), new(.17f,.29f,.23f),'r');
                }
                swordArm = Node(torso, "Grip", new(.41f,.27f,.05f));
                m.Part(swordArm, Hide, new(0,-.06f,.16f), new(.16f,.19f,.38f),'b',15);
                sword = Node(swordArm, "Blade", new(0,-.12f,.33f));
                bool pike=unit.Gear.weapon==Weapon.Pike;
                float len=pike?2.28f:1.16f;
                m.Part(sword, Gold, new(0,.04f,.09f), new(.32f,.06f,.09f),'b',-30);
                m.Part(sword, unit.Gear.weapon==Weapon.Sword?Bone:Hide, new(0,len*.26f,len*.48f),
                    new(.089f,len,.062f),'b',60);
                if(unit.Gear.weapon is Weapon.Maul or Weapon.Axe)
                    m.Part(sword,unit.Job==Role.Mage?"+BD8FFF":Steel,new(0,.56f,.92f),
                        new(.24f,.32f,.34f),unit.Gear.weapon==Weapon.Maul?'b':'g',60);
                else m.Part(sword, Steel, new(0,len*.55f,len*.95f), new(.11f,.26f,.09f),'c',60);
                blade = Node(sword, "Edge", new(0,len*.5f,len*.9f)).gameObject.AddComponent<TrailRenderer>();
                blade.sharedMaterial = m.Paint("+FFF6DC");
                blade.startWidth = .16f; blade.endWidth = 0; blade.time = .1f; blade.emitting = false;
                shield = Node(torso, "Buckler", new(-.44f,.18f,.23f));
                m.Part(shield, trim, Vector3.zero, new(.68f,.1f,.68f),'r',90);
                m.Part(shield, cloth, new(0,0,.065f), new(.59f,.04f,.59f),'r',90);
                m.Part(shield, trim, new(0,0,.1f), new(.23f,.13f,.23f),'g',90);
                bow = Node(torso, "Yew bow", new(-.33f,.28f,.46f));
                if(unit.Gear.ranged==Launcher.Javelin)
                    m.Part(bow,Wood,new(0,0,0),new(.058f,1.9f,.058f),'r',65);
                else
                {
                bool cross=unit.Gear.ranged==Launcher.Crossbow;
                if(cross) m.Part(bow,Hide,Vector3.zero,new(.1f,.13f,1.13f));
                for (int i = -2; i <= 2; i++)
                {
                    m.Part(bow, i == 0 ? Gold : Wood, new(0,.29f*i,-.045f*i*i),
                        new(.055f,.33f,.055f),'b',-16*i);
                }
                m.Part(bow, Bone, new(0,0,-.27f), new(.012f,1.43f,.012f));
                m.Part(bow, Hide, new(0,-.05f,-.19f), new(.17f,.18f,.45f));
                }
            }
            plates = root.GetComponentsInChildren<Renderer>();
            originals = System.Array.ConvertAll(plates, r => r.sharedMaterial);
            hit = m.Paint("+FFF0AE");
            Animate(0);
        }

        public void Remove()
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        public void Animate(float dt)
        {
            if (unit.Routed) return;
            if (flashing != (unit.Flash > 0))
            {
                flashing = !flashing;
                for (int i = 0; i < plates.Length; i++)
                    plates[i].sharedMaterial = flashing ? hit : originals[i];
            }
            stride += dt * unit.Speed * 2.6f;
            float step = Mathf.Sin(stride) * Mathf.Clamp01(unit.Speed * .4f);
            root.localPosition = Vector3.up * ((unit.Mounted ? .82f : 0) + .045f * Mathf.Abs(step));
            root.localRotation = Quaternion.Euler(-88 * Mathf.Max(unit.Fall,Mathf.Min(1,unit.Fallen*3)) - 50 * unit.Flash, 0, 0);
            if (unit.Job == Role.Dummy) return;
            left.localRotation = unit.Mounted ? Quaternion.Euler(-32,0,-28) : Quaternion.Euler(step * 36,0,0);
            right.localRotation = unit.Mounted ? Quaternion.Euler(-32,0,28) : Quaternion.Euler(-step * 36,0,0);
            bool unarmed = unit.Sheathed || unit.Job == Role.Villager;
            sword.gameObject.SetActive(!unit.Bow && !unarmed);
            bow.gameObject.SetActive(unit.Bow && !unarmed);
            blade.emitting = unit.Swing > .22f && unit.Swing < .62f && !unarmed;
            shield.gameObject.SetActive(unit.ShieldUp && !unarmed);
            shield.localPosition = unit.Blocking ? new(-.08f,.36f,.46f) : new(-.44f,.18f,.23f);
            float t = unit.Swing;
            float cut = t <= 0 ? 0 : t < .25f ? t * 4 : t < .62f ? Mathf.Lerp(1,-1,(t-.25f)/.37f) : (t-1)/.38f;
            var side=unit.Preparing ? unit.ReadyLine : unit.Cut;
            if (unit.Preparing) cut=.85f;
            if (side==Line.Left) cut*=-1;
            if (side is Line.High or Line.Thrust) cut=0;
            torso.localRotation = Quaternion.Euler(0, cut * 27, 0);
            float draw = Mathf.Clamp01(unit.Cooldown * 2);
            bow.localRotation = Quaternion.Euler(0,0,unit.Gear.ranged==Launcher.Crossbow ? 90 : -15 * draw);
            float lift=unit.Preparing ? 1 : t>0 ? 1-Mathf.Clamp01(t*2.4f) : 0;
            if(!unit.Bow && (unit.Couched || side==Line.Thrust))
            {
                swordArm.localRotation=Quaternion.Euler(30,0,0);
                swordArm.localPosition=new(.3f,.27f,.05f-lift*.36f+Mathf.Sin(Mathf.PI*t)*.46f);
            }
            else
            {
            swordArm.localPosition=new(.41f,.27f,.05f);
            swordArm.localRotation = Quaternion.Euler(unit.Bow ? -24 : side==Line.High ? -72*lift+20*Mathf.Sin(t*Mathf.PI) : (unit.Heavy ? -54 : -24) * cut,
                unit.Bow ? -36 - 45 * draw : 68 * cut, 0);
            }
        }
    }
}
