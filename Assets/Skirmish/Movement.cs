using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // How the captain gets around: on any free horse, or through the air.
    public sealed partial class Skirmish
    {
        // Horses whose riders are dead. Anyone's will do.
        readonly List<Steed> strays=new();
        public IReadOnlyList<Steed> Strays=>strays;

        // The closest horse within reach that nobody rides.
        public Steed Nearest
        {
            get
            {
                Steed best=null;
                float near=9;
                void Look(Steed s)
                {
                    if(s==null || !s.Alive || !s.Root.gameObject.activeSelf || Player.Mounted && s==Player.Ride) return;
                    float d=Vector3.ProjectOnPlane(s.Root.position-Player.Position,Vector3.up).sqrMagnitude;
                    if(d>near) return;
                    near=d;best=s;
                }
                Look(Horse);
                foreach(var s in strays) Look(s);
                return best;
            }
        }

        // The horse of a fallen rider stays where it is and waits for another one.
        void Unhorse(Fighter fallen)
        {
            var steed=fallen.Ride;
            if(steed==null) return;
            if(fallen.Mounted) fallen.Mount(false);
            if(!steed.Alive || steed==Horse || strays.Contains(steed)) return;
            strays.Add(steed);
        }

        // Float. The spell takes a little mana to begin and more for every second in the air.
        public const float FloatDrain=9;
        public float Drain=>FloatDrain*(Controls.Sprint?1.5f:1)*(Player.Gear.Has(Perk.Thrift)?.8f:1);

        void TakeOff()
        {
            if(Player.Mounted) ToggleMount();
            if(Player.Perched) Player.Descend(Player.Position);
            Mana-=SpellCost(Art.Float);
            Exert(2,SpellCost(Art.Float)/2f);
            Player.Float(true);
            SpellDelay=.6f;
            cues.Play("Heal",Player.Position);
            projectiles.Burst(Player.Position+Vector3.up*.2f,1.6f,"+9FE8FF");
            Announce("Floating");
        }

        // The spell ends gently, whatever the height.
        void Alight(string why)
        {
            Player.Float(false);
            SpellDelay=1;
            Announce(why);
        }

        bool hovering;
        void Hover(float dt)
        {
            if(!Player.Floating)
            {
                // The ground or a heavy blow ended it.
                if(hovering){hovering=false;SpellDelay=Mathf.Max(SpellDelay,1);}
                return;
            }
            hovering=true;
            float cost=Drain*dt;
            Mana=Mathf.Max(0,Mana-cost);
            Exert(2,cost/2);
            Player.Climb=((Controls.Rising?1:0)-(Controls.Sinking?1:0))*4.6f;
            if(Mana<=0) Alight("Out of mana. You sink to the ground");
        }
    }
}
