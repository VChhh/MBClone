using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed class Steed
    {
        readonly Transform body;
        readonly Transform[] legs = new Transform[4];
        float phase;
        public bool Strode { get; private set; }
        public int Health { get; private set; }=110;
        public bool Alive => Health>0;

        public void Hit(int amount)
        {
            Health=Mathf.Max(0,Health-amount);
            if (!Alive) body.localRotation=Quaternion.Euler(0,0,-88);
            if (!Alive) body.localPosition=Vector3.up*.38f;
        }

        public Transform Root { get; }

        public Steed(Models m, Vector3 position)
        {
            Root = Node(null, "Rowan", position);
            body = Node(Root, "Saddle", new(0,1.14f,0));
            m.Part(body, Wood, Vector3.zero, new(.84f,.85f,1.98f),'r');
            m.Part(body, Guard, new(0,.14f,-.17f), new(.92f,.55f,1.03f),'r');
            m.Part(body, Hide, new(0,.4f,-.17f), new(.78f,.23f,.91f),'r');
            m.Part(body, Wood, new(0,.36f,.87f), new(.55f,1.23f,.61f),'r',26);
            m.Part(body, Ink, new(0,.53f,.66f), new(.32f,1.15f,.21f),'b',26);
            m.Part(body, Wood, new(0,.83f,1.28f), new(.47f,.5f,.93f),'b',19);
            m.Part(body, Hide, new(0,.73f,1.49f), new(.52f,.54f,.09f),'b',19);
            m.Part(body, Ink, new(0,-.18f,-1.14f), new(.26f,1.05f,.29f),'g',25);
            for (int i = 0; i < 4; i++)
            {
                int sign = i % 2 == 0 ? -1 : 1;
                if (i < 2)
                {
                    m.Part(body, Wood, new(.16f*sign,1.18f,1.05f), new(.15f,.35f,.15f),'c');
                    m.Part(body, Ink, new(.235f*sign,.9f,1.29f), new(.04f,.085f,.085f));
                }
                legs[i] = Node(body, "Leg", new(sign*.26f,-.14f,i<2 ? .62f : -.63f));
                m.Part(legs[i], Wood, new(0,-.33f,0), new(.23f,.74f,.24f),'r');
                m.Part(legs[i], Bone, new(0,-.77f,0), new(.18f,.29f,.18f),'r');
                m.Part(legs[i], Ink, new(0,-.925f,.02f), new(.2f,.15f,.25f));
            }
        }

        public void Follow(Fighter rider, float dt)
        {
            Root.SetPositionAndRotation(rider.Position, rider.transform.rotation);
            float before=Mathf.Sin(phase);
            phase += dt * rider.Speed * 1.32f;
            Strode=before>0!=Mathf.Sin(phase)>0;
            float step = Mathf.Sin(phase) * Mathf.Clamp01(rider.Speed / 3);
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(step * (i == 0 || i == 3 ? 32 : -32),0,0);
            body.localPosition = Vector3.up * (1.14f + Mathf.Abs(step) * .08f);
        }
    }
}
