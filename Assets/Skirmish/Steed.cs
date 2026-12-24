using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed class Steed
    {
        readonly Transform body;
        readonly Transform[] legs = new Transform[4], hocks = new Transform[4];
        readonly Transform neck, tail;
        float phase;
        public bool Strode { get; private set; }
        public int Health { get; private set; }=110;
        public int MaxHealth { get; }=110;
        public float Pace { get; }=1;
        public bool Alive => Health>0;

        // Back on its feet for another round.
        public void Refresh()
        {
            Health=MaxHealth;
            body.localRotation=Quaternion.identity;
            body.localPosition=new(0,1.14f,0);
        }

        public void Hit(int amount)
        {
            Health=Mathf.Max(0,Health-amount);
            if (!Alive) body.localRotation=Quaternion.Euler(0,0,-88);
            if (!Alive) body.localPosition=Vector3.up*.38f;
        }

        public Transform Root { get; }

        public Steed(Models m, Vector3 position, Breed breed=Breed.Cob, Grade grade=Grade.Plain)
        {
            // Coursers are fast and light. Destriers are slow and hard to bring down.
            MaxHealth=Mathf.RoundToInt((breed switch {Breed.Courser=>85,Breed.Destrier=>170,_=>110})*Item.Scale(grade));
            Health=MaxHealth;
            Pace=breed switch {Breed.Courser=>1.2f,Breed.Destrier=>.93f,_=>1};
            string Wood=breed switch {Breed.Courser=>"B9A48C",Breed.Destrier=>"4A3A36",_=>Models.Wood};
            float bulk=breed switch {Breed.Courser=>.92f,Breed.Destrier=>1.12f,_=>1};
            Root = Node(null, "Rowan", position);
            body = Node(Root, "Saddle", new(0,1.14f,0));
            body.localScale=new Vector3(bulk,1,1);
            m.Part(body, Wood, Vector3.zero, new(.84f,.85f,1.98f),'r');
            m.Part(body, Guard, new(0,.14f,-.17f), new(.92f,.55f,1.03f),'r');
            m.Part(body, Hide, new(0,.4f,-.17f), new(.78f,.23f,.91f),'r');
            neck = Node(body, "Neck", new(0,.1f,.7f));
            m.Part(neck, Wood, new(0,.26f,.17f), new(.55f,1.23f,.61f),'r',26);
            m.Part(neck, Ink, new(0,.43f,-.04f), new(.32f,1.15f,.21f),'b',26);
            m.Part(neck, Wood, new(0,.73f,.58f), new(.47f,.5f,.93f),'b',19);
            m.Part(neck, Hide, new(0,.63f,.79f), new(.52f,.54f,.09f),'b',19);
            m.Part(neck, Bone, new(0,.93f,.66f), new(.13f,.06f,.5f),'b',19);
            tail = Node(body, "Tail", new(0,.22f,-.95f));
            m.Part(tail, Ink, new(0,-.4f,-.14f), new(.24f,1.05f,.27f),'g',18);
            if (breed==Breed.Destrier || grade>=Grade.Fine)
            {
                // Barding for warhorses.
                m.Part(body, Steel, new(0,.02f,.62f), new(.94f,.72f,.5f),'r');
                m.Part(neck, Steel, new(0,.82f,.78f), new(.3f,.36f,.56f),'b',19);
            }
            for (int i = 0; i < 4; i++)
            {
                int sign = i % 2 == 0 ? -1 : 1;
                if (i < 2)
                {
                    m.Part(neck, Wood, new(.16f*sign,1.08f,.35f), new(.15f,.35f,.15f),'c');
                    m.Part(neck, Ink, new(.235f*sign,.8f,.59f), new(.04f,.085f,.085f));
                }
                legs[i] = Node(body, "Leg", new(sign*.26f,-.14f,i<2 ? .62f : -.63f));
                m.Part(legs[i], Wood, new(0,-.2f,0), new(.26f,.5f,.3f),'r');
                hocks[i] = Node(legs[i], "Hock", new(0,-.42f,0));
                m.Part(hocks[i], Wood, new(0,-.14f,0), new(.18f,.34f,.2f),'r');
                m.Part(hocks[i], Bone, new(0,-.35f,0), new(.16f,.24f,.17f),'r');
                m.Part(hocks[i], Ink, new(0,-.505f,.02f), new(.2f,.15f,.25f));
            }
        }

        public void Follow(Fighter rider, float dt)
        {
            Root.SetPositionAndRotation(rider.Position, rider.transform.rotation);
            float before=Mathf.Sin(phase);
            phase += dt * rider.Speed * 1.32f;
            Strode=before>0!=Mathf.Sin(phase)>0;
            // Diagonal pairs trot. At speed the pairs drift apart into a gallop.
            float pace = Mathf.Clamp01(rider.Speed / 3), rush = Mathf.Clamp01((rider.Speed - 8) / 4);
            for (int i = 0; i < legs.Length; i++)
            {
                float beat = phase + (i == 0 || i == 3 ? 0 : Mathf.PI) + rush * (i < 2 ? .5f : -.5f);
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(beat) * pace * (32 + 10 * rush),0,0);
                hocks[i].localRotation = Quaternion.Euler(Mathf.Max(0,-Mathf.Cos(beat)) * pace * 52,0,0);
            }
            float bob = Mathf.Sin(phase * 2) * pace;
            neck.localRotation = Quaternion.Euler(3 + 5 * bob + 8 * rush,0,0);
            tail.localRotation = Quaternion.Euler(4 + 34 * pace * Mathf.Max(.3f,rush),0,6 * Mathf.Sin(phase));
            body.localPosition = Vector3.up * (1.14f + Mathf.Abs(Mathf.Sin(phase)) * pace * .08f);
            body.localRotation = Quaternion.Euler(bob * 2.4f * rush,0,0);
        }
    }
}
