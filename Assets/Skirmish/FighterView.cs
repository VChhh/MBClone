using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Each joint is in metres relative to its parent. Gameplay never depends on these meshes.
    sealed class FighterView
    {
        readonly Fighter unit;
        readonly Models paint;
        readonly Transform root, torso, swordArm, bow, sword, shield, left, right, head, offArm, leftKnee, rightKnee, cape;
        readonly float lookOut, topple;
        readonly Renderer[] plates;
        readonly Material[] originals;
        readonly Material hit;
        float stride, age, low;
        readonly Transform colors;
        bool flashing;
        readonly TrailRenderer blade;
        static readonly string[] Skins = { "E0B08C", "C99673", "A8744F", "7C5238", "D9A47E" };

        public FighterView(Fighter unit, Models m)
        {
            this.unit = unit;
            paint = m;
            int seed = (unit.GetInstanceID() & 0x7fffffff) / 2;
            lookOut = seed % 97;
            topple = new[] { 0f, 55, -60, 170 }[seed % 4];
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
                int look = unit.Gear.skin;
                string skin = Skins[look >= 0 ? look : seed % Skins.Length];
                string hair = new[] { Hide, "3B2C26", "A8713A", "6B6157" }[unit.Gear.hair >= 0 ? unit.Gear.hair : seed / 5 % 4];
                bool bare = unit.Job == Role.Captain && !unit.Gear.helm, beard = unit.Gear.beard >= 0 ? unit.Gear.beard == 1 : seed % 3 == 0;
                string mantle = unit.Gear.cloak > 0 ? Marches.Banners[unit.Gear.cloak - 1] : cloth;
                bool noble = hero(unit) || unit.Champion >= 0 || unit.Dress != null && !civil;
                static bool hero(Fighter f) => f.Job == Role.Captain;
                head = Node(torso, "Head", Vector3.zero);
                string trim = noble || unit.Tier == 2 ? Gold : civil ? Hide : unit.Job==Role.Mage ? Bone : Steel;
                string steel = unit.Gear.mail switch { Mail.Plate=>"B6CBD1", Mail.Rune=>"8064B7", Mail.Chain=>"657C8D", _=>Steel };
                m.Part(torso, cloth, new(0,.24f,0), new(.66f,.65f,.44f),'r');
                m.Part(torso, Ink, new(0,.02f,0), new(.62f,.11f,.49f),'r');
                m.Part(torso, trim, new(0,.02f,.24f), new(.13f,.09f,.04f));
                m.Part(torso, cloth, new(0,-.13f,0), new(.72f,.23f,.54f),'g');
                m.Part(head, skin, new(0,.74f,0), new(.4f,.39f,.41f),'r');
                foreach (int eye in new[] { -1, 1 }) m.Part(head, Ink, new(.085f*eye,.75f,.2f), new(.05f,.06f,.03f));
                if (civil)
                {
                    m.Part(torso, cloth, new(0,-.42f,0), new(.66f,.62f,.52f),'r');
                    m.Part(head, Ink, new(0,.63f,.195f), new(.11f,.025f,.03f));
                    if (unit.Gear.helm) { m.Part(head, "D0AC52", new(0,.95f,0), new(.78f,.05f,.78f),'r'); m.Part(head, "D0AC52", new(0,1.05f,0), new(.42f,.22f,.42f),'g'); }
                    else m.Part(head, hair, new(0,.93f,-.03f), new(.46f,.2f,.46f),'g');
                }
                else if (bare)
                {
                    m.Part(head, hair, new(0,.92f,-.03f), new(.46f,.24f,.47f),'g');
                    m.Part(head, hair, new(0,.74f,-.17f), new(.42f,.34f,.16f),'g');
                }
                else
                {
                m.Part(head, unit.Gear.helm ? steel : hair, new(0,.86f,0), new(.46f,.2f,.47f),'r');
                m.Part(head, trim, new(0,.79f,0), new(.5f,.055f,.51f),'r');
                m.Part(head, unit.Job==Role.Mage ? cloth : unit.Gear.head==0 ? Hide : steel, new(0,.98f,0), new(.44f,.11f,.44f),'g');
                if (unit.Gear.head==2) m.Part(head, steel, new(0,.68f,.17f), new(.4f,.2f,.16f),'r');
                m.Part(head, trim, new(0,.76f,.21f), new(.05f,.16f,.055f));
                }
                m.Part(torso, cloth, new(0,.57f,0), new(.49f,.12f,.5f),'r');
                if (beard) m.Part(head, hair, new(0,.61f,.13f), new(.27f,.2f,.2f),'g');
                m.Part(head, skin, new(0,.71f,.21f), new(.07f,.1f,.07f));
                if (!civil && unit.Gear.mail != Mail.Leather)
                {
                    // Chain skirts and plate make armor readable at a distance.
                    m.Part(torso, steel, new(0,-.14f,0), new(.75f,.2f,.57f),'r');
                    if (unit.Gear.mail == Mail.Plate) m.Part(torso, steel, new(0,.3f,.05f), new(.6f,.5f,.42f),'g');
                }
                if (unit.Tier > 0)
                    foreach (int s in new[] { -1, 1 })
                        m.Part(torso, unit.Tier == 2 ? Gold : steel, new(.36f*s,.54f,0), new(.36f,.13f,.46f),'g',0,-14*s);
                if (unit.Tier == 2 && unit.Gear.helm)
                    m.Part(head, cloth, new(0,1.16f,-.06f), new(.09f,.34f,.4f),'g',-20);
                if (noble)
                {
                    cape = Node(torso, "Cape", new(0,.52f,-.24f));
                    m.Part(cape, mantle, new(0,-.48f,-.03f), new(.69f,.96f,.07f));
                    m.Part(cape, Gold, new(0,-.94f,-.03f), new(.7f,.04f,.08f));
                }
                if (hero(unit))
                {
                    if (!bare)
                    {
                        m.Part(head, Gold, new(0,1.11f,-.04f), new(.11f,.28f,.32f),'g',-30);
                        m.Part(head, Gold, new(0,1.14f,-.23f), new(.09f,.17f,.34f),'g',32);
                    }
                    if (unit.Gear.crest!=0)
                        for(int k=-1;k<=1;k+=2)
                            m.Part(cape,unit.Gear.crest==1?Bone:Ink,new(.2f*k,-.46f,-.07f),new(.06f,.8f,.04f));
                    m.Part(cape, Gold, new(0,-.36f,-.08f), new(.18f,.18f,.03f),'b',0,45);
                }
                Transform Leg(float x, out Transform knee)
                {
                    var leg = Node(root, "Leg", new(x,.85f,0));
                    m.Part(leg, civil ? Hide : Ink, new(0,-.2f,0), new(.24f,.44f,.26f),'r');
                    knee = Node(leg, "Knee", new(0,-.41f,0));
                    m.Part(knee, !unit.Gear.boots || unit.Gear.legs==0 ? Ink : unit.Gear.legs==2 ? steel : Hide, new(0,-.17f,0), new(.21f,.4f,.23f),'r');
                    m.Part(knee, Ink, new(0,-.36f,.05f), new(.22f,.14f,.37f));
                    if (!civil) m.Part(knee, Steel, new(0,-.02f,.09f), new(.24f,.17f,.15f),'g');
                    return leg;
                }
                left = Leg(-.17f, out leftKnee);
                right = Leg(.17f, out rightKnee);
                offArm = Node(torso, "Off arm", new(-.4f,.17f,.03f));
                m.Part(offArm, civil ? cloth : Hide, new(0,-.15f,0), new(.16f,.32f,.18f),'r');
                string glove = unit.Gear.hands==2 ? steel : unit.Gear.hands==1 ? Hide : skin;
                m.Part(offArm, glove, new(0,-.33f,0), new(.13f,.13f,.14f),'g');
                foreach (int sign in new[] { -1, 1 })
                {
                    m.Part(torso, civil ? cloth : trim, new(.34f*sign,.46f,0), new(.31f,.2f,.44f),'g');
                    m.Part(torso, Ink, new(.36f*sign,.28f,0), new(.17f,.29f,.23f),'r');
                }
                swordArm = Node(torso, "Grip", new(.41f,.27f,.05f));
                m.Part(swordArm, civil ? cloth : Hide, new(0,-.06f,.14f), new(.17f,.18f,.36f),'r',90);
                m.Part(swordArm, glove, new(0,-.1f,.33f), new(.13f,.13f,.14f),'g');
                sword = Node(swordArm, "Blade", new(0,-.12f,.33f));
                float len=Workshop.Melee(m,sword,unit.Gear.weapon,unit.Job==Role.Mage);
                if(unit.Gear.weaponGrade>=Grade.Fine)
                    m.Part(sword,unit.Gear.weaponGrade==Grade.Master?"+BFE9FF":Gold,new(0,len*.29f,len*.5f),new(.03f,len*.86f,.07f),'b',60);
                blade = Node(sword, "Edge", new(0,len*.5f,len*.9f)).gameObject.AddComponent<TrailRenderer>();
                blade.sharedMaterial = m.Paint("+FFF6DC");
                blade.startWidth = .16f; blade.endWidth = 0; blade.time = .1f; blade.emitting = false;
                shield = Node(torso, "Buckler", new(-.44f,.18f,.23f));
                m.Part(shield, trim, Vector3.zero, new(.68f,.1f,.68f),'r',90);
                m.Part(shield, cloth, new(0,0,.065f), new(.59f,.04f,.59f),'r',90);
                m.Part(shield, trim, new(0,0,.1f), new(.23f,.13f,.23f),'g',90);
                bow = Node(torso, "Yew bow", new(-.33f,.28f,.46f));
                Workshop.Ranged(m,bow,unit.Gear.ranged);
            }
            if (unit.Bearer)
            {
                colors = Node(torso, "Colors", new(.1f,.1f,-.3f));
                m.Part(colors, Hide, new(0,1.35f,0), new(.07f,3.3f,.07f),'r');
                m.Part(colors, Gold, new(0,3.08f,0), new(.16f,.3f,.16f),'c');
                m.Part(colors, Gold, new(.42f,2.86f,0), new(.94f,.06f,.06f));
                m.Part(colors, unit.Cloth, new(.45f,2.2f,0), new(.82f,1.28f,.05f));
                m.Part(colors, Gold, new(.45f,1.58f,0), new(.83f,.06f,.06f));
                m.Part(colors, Bone, new(.45f,2.26f,0), new(.34f,.34f,.07f),'b',0,45);
            }
            plates = root.GetComponentsInChildren<Renderer>();
            originals = System.Array.ConvertAll(plates, r => r.sharedMaterial);
            hit = m.Paint("+FFF0AE");
            Animate(0);
        }

        // In first person only the arms and what they hold are drawn. The shadow stays whole.
        bool veiled;
        void Veil(bool on)
        {
            if (on == veiled) return;
            veiled = on;
            foreach (var part in torso.GetComponentsInChildren<Renderer>(true))
            {
                var at = part.transform;
                if (part is TrailRenderer || at.IsChildOf(swordArm) || at.IsChildOf(offArm) || bow && at.IsChildOf(bow) || shield && at.IsChildOf(shield)) continue;
                part.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        // Panes of light turn around somebody under a ward.
        Transform shell;
        void Shell()
        {
            if (!shell)
            {
                shell = Node(root, "Ward", new(0,1,0));
                for (int i = 0; i < 6; i++)
                {
                    var turn = Quaternion.Euler(0,i*60,0);
                    paint.Part(shell, i%2==0 ? "+8FC7FF" : "+CFE6FF", turn*new Vector3(0,(i%3-1)*.34f,.74f), new(.2f,.34f,.03f)).localRotation = turn;
                }
            }
            shell.localRotation = Quaternion.Euler(0,age*95,0);
        }

        // A turning circle of light carries a floating captain.
        Transform glow;
        void Glow()
        {
            if (!glow)
            {
                glow = Node(root, "Circle", new(0,-.06f,0));
                for (int i = 0; i < 10; i++)
                {
                    var turn = Quaternion.Euler(0,i*36,0);
                    paint.Part(glow, i%2==0 ? "+9FE8FF" : "+E4C8FF", turn*new Vector3(0,0,i%2==0 ? .62f : .42f), new(.3f,.03f,.06f)).localRotation = turn;
                }
            }
            glow.localRotation = Quaternion.Euler(0,age*130,0);
        }

        public void Remove()
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        public void Animate(float dt)
        {
            if (unit.Routed) return;
            if (glow) glow.gameObject.SetActive(unit.Floating);
            if (unit.Floating) Glow();
            if (shell) shell.gameObject.SetActive(unit.Sheltered);
            if (unit.Sheltered) Shell();
            if (flashing != (unit.Flash > 0))
            {
                flashing = !flashing;
                for (int i = 0; i < plates.Length; i++)
                    plates[i].sharedMaterial = flashing ? hit : originals[i];
            }
            stride += dt * unit.Speed * 2.6f;
            float pace = Mathf.Clamp01(unit.Speed * .4f), step = Mathf.Sin(stride) * pace, lift2 = Mathf.Cos(stride) * pace;
            float clock = lookOut + stride * .3f + (age += dt), breath = Mathf.Sin(clock * 1.7f);
            bool air = unit.Aloft && !unit.Mounted;
            low = Mathf.MoveTowards(low, unit.Crouched ? 1 : 0, dt*6);
            Veil(unit.Veiled);
            root.localPosition = new(0, (unit.Mounted ? .82f : -.4f*low) + .045f * Mathf.Abs(step), Mathf.Sin(Mathf.PI * Mathf.Clamp01(unit.Swing)) * .13f);
            // Bodies fall forward, backward or to a side.
            var fall = Quaternion.Euler(0, topple, 0);
            root.localRotation = fall * Quaternion.Euler(-88 * Mathf.Max(unit.Fall,Mathf.Min(1,unit.Fallen*3)), 0, 0) * Quaternion.Inverse(fall) *
                Quaternion.Euler(-50 * unit.Flash, 0, 0);
            if (unit.Job == Role.Dummy) return;
            left.localRotation = unit.Mounted ? Quaternion.Euler(-52,0,-28) : Quaternion.Euler(step * 38 - 4,0,0);
            right.localRotation = unit.Mounted ? Quaternion.Euler(-52,0,28) : Quaternion.Euler(-step * 38 - 4,0,0);
            if (low > 0)
            {
                left.localRotation = Quaternion.Euler(-74*low + step*22,0,0);
                right.localRotation = Quaternion.Euler(-30*low - step*22,0,0);
            }
            // Legs trail behind in a spell and tuck in for a jump.
            if (air)
            {
                left.localRotation = Quaternion.Euler(unit.Floating ? 16+5*breath : -46,0,0);
                right.localRotation = Quaternion.Euler(unit.Floating ? 30-5*breath : -14,0,0);
            }
            // A kick lifts the right leg straight ahead.
            if (unit.Lunge>0 && !unit.Bashing) right.localRotation = Quaternion.Euler(-88 * Mathf.Sin(Mathf.PI * unit.LungePart),0,0);
            float buckle = 70 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(unit.Fall));
            leftKnee.localRotation = Quaternion.Euler(unit.Mounted ? 58 : air ? 44 : 96*low + 8 + 58 * Mathf.Max(0,-lift2) + buckle,0,0);
            rightKnee.localRotation = Quaternion.Euler(unit.Mounted ? 58 : air ? 34 : 78*low + 8 + 58 * Mathf.Max(0,lift2) + buckle,0,0);
            float lean = unit.Mounted ? 0 : Mathf.Min(11, unit.Speed * 1.5f) + 13*low;
            torso.localPosition = Vector3.up * (.94f + .008f * breath);
            if (cape) cape.localRotation = Quaternion.Euler(7 + Mathf.Min(44, unit.Speed * 5.5f) + 3 * breath + 4 * Mathf.Abs(step), 0, 3 * step);
            bool unarmed = unit.Sheathed || unit.Job == Role.Villager;
            sword.gameObject.SetActive(!unit.Bow && !unarmed);
            bow.gameObject.SetActive(unit.Bow && !unarmed);
            blade.emitting = unit.Swing > .22f && unit.Swing < .62f && !unarmed;
            shield.gameObject.SetActive(unit.ShieldUp && !unarmed);
            shield.localPosition = unit.Lunge>0 && unit.Bashing ? new(-.05f,.36f,.4f + .5f * Mathf.Sin(Mathf.PI * unit.LungePart)) : unit.Blocking ? new(-.08f,.36f,.46f) : new(-.44f,.18f,.23f);
            float t = unit.Swing;
            float cut = t <= 0 ? 0 : t < .25f ? t * 4 : t < .62f ? Mathf.Lerp(1,-1,(t-.25f)/.37f) : (t-1)/.38f;
            var side=unit.Preparing ? unit.ReadyLine : unit.Cut;
            if (unit.Preparing) cut=.85f;
            if (side==Line.Left) cut*=-1;
            if (side is Line.High or Line.Thrust) cut=0;
            torso.localRotation = Quaternion.Euler(lean + (unit.Heavy ? 14 : 6) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)), cut * 27 + step * 6, 0);
            // Shooting from the saddle, a rider turns toward the enemy and not where the horse goes.
            if (unit.Mounted && unit.Bow && unit.Brain!=null && unit.Target && unit.Job!=Role.Captain)
            {
                var aim = root.InverseTransformPoint(unit.Target.Position);
                torso.localRotation *= Quaternion.Euler(0, Mathf.Clamp(Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,-110,110), 0);
            }
            // The head keeps facing forward, and wanders a little at rest.
            head.localRotation = Quaternion.Euler(-lean * .5f, -cut * 20 - step * 6 + (pace < .1f && t <= 0 ? 14 * Mathf.Sin(clock * .37f) * Mathf.Sin(clock * .23f) : 0), 0);
            offArm.localRotation = unarmed ? Quaternion.Euler(-10 - step * 34, 0, 0) :
                unit.Bow ? Quaternion.Euler(-84, 10, 0) : unit.ShieldUp ? Quaternion.Euler(unit.Blocking ? -96 : -62, unit.Blocking ? 34 : 0, 0) :
                unit.Mounted ? Quaternion.Euler(-58, 20, 0) : Quaternion.Euler(-34 - step * 24, 14, 0);
            float draw = Mathf.Clamp01(unit.Cooldown * 2);
            bow.localRotation = Quaternion.Euler(0,0,unit.Gear.ranged is Launcher.Crossbow or Launcher.Repeater ? 90 : -15 * draw);
            float lift=unit.Preparing ? 1 : t>0 ? 1-Mathf.Clamp01(t*2.4f) : 0;
            if(unarmed)
            {
                swordArm.localPosition=new(.41f,.2f,.03f);
                swordArm.localRotation=Quaternion.Euler(76+step*30,0,0);
            }
            else if(!unit.Bow && (unit.Couched || side==Line.Thrust))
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
            if (unit.Cheer>0 && !unit.Mounted && t<=0 && !unit.Blocking)
            {
                float wave=Mathf.Sin(clock*8);
                if (!unit.Bow) { swordArm.localPosition=new(.41f,.4f,.03f); swordArm.localRotation=Quaternion.Euler(-66+16*wave,0,0); }
                else offArm.localRotation=Quaternion.Euler(-150+14*wave,10,0);
                if (pace<.1f) root.localPosition += Vector3.up*(.09f*Mathf.Abs(wave));
            }
            if (colors) colors.localRotation = Quaternion.Euler(-7 - Mathf.Min(12, unit.Speed*2), 0, 3*breath);
            // In first person a long blade must not stand in the middle of the view.
            if (veiled) swordArm.localPosition += new Vector3(.12f,-.22f,-.02f);
        }
    }
}
