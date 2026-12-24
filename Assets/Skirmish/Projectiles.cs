using System.Collections.Generic;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed class Projectiles
    {
        sealed class Shot
        {
            public Fighter Owner;
            public Transform Root;
            public Vector3 Velocity;
            public bool Magic, Stone;
            public Art Art;
            public int Damage, Track;
            public Vector3 Origin;
            public float Life = 3;
        }
        readonly List<Shot> active = new();
        readonly List<(Transform root, float life)> effects = new();
        readonly Models models;
        readonly Skirmish battle;
        readonly RaycastHit[] environmentHits = new RaycastHit[32];
        public Projectiles(Models models, Skirmish battle)
        {
            this.models = models;
            this.battle = battle;
        }

        // Query the same hittable volume for aiming and travel, including newly spawned
        // characters whose physics controllers have not advanced a fixed step yet.
        bool Trace(Fighter owner, Ray ray, float length, float radius, out Fighter victim, out Vector3 point)
        {
            victim = null;
            float nearest = length;
            bool blocked = false;
            int count = Physics.SphereCastNonAlloc(ray, radius, environmentHits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = environmentHits[i];
                if (hit.distance > nearest || hit.collider.TryGetComponent<Fighter>(out _)) continue;
                nearest = hit.distance;
                blocked = true;
            }
            foreach (var unit in battle.Units)
            {
                if (!unit.Present || unit==owner || (unit.Team == owner.Team && !battle.Plan.friendlyFire)) continue;
                float height = unit.Mounted ? 2.78f : 1.95f;
                float width = unit.Mounted ? 1.05f : .78f;
                var bounds = new Bounds(unit.Position + Vector3.up*(height*.5f), new Vector3(width,height,width));
                // A shot moving away from someone never hits them, even if it starts within their bounds.
                if (Vector3.Dot(bounds.center - ray.origin, ray.direction) <= 0) continue;
                bounds.Expand(2*radius);
                if (!bounds.IntersectRay(ray,out float distance) || distance > nearest) continue;
                victim = unit;
                nearest = distance;
            }
            point = ray.GetPoint(nearest);
            return blocked || victim != null;
        }

        // Aim through the crosshair, then solve from the hand to avoid camera parallax.
        // The camera sits behind the shooter, so start level with them to ignore anything in between.
        public Vector3 AimPoint(Fighter unit, Ray ray)
        {
            ray.origin = ray.GetPoint(Mathf.Max(0, Vector3.Dot(unit.Chest - ray.origin, ray.direction)));
            Trace(unit,ray,65,.18f,out var target,out var point);
            if (!target) return point;
            float y=point.y-target.Position.y;
            if (y > (target.Mounted?2.34f:1.58f)) return target.Chest+Vector3.up*.59f;
            if (y < (target.Mounted?1.36f:.66f)) return target.Position+Vector3.up*(target.Mounted?1:.44f);
            return target.Chest;
        }

        public void Launch(Fighter owner, Vector3 target, bool magic, Art art=Art.Ember)
        {
            Vector3 start = owner.Chest + Vector3.up * .26f;
            Vector3 delta = target - start;
            float speed=magic ? art==Art.Starbolt?68:22 : owner.Gear.ranged switch {
                Launcher.Crossbow=>49, Launcher.Javelin=>23, _=>35
            };
            float flight=Mathf.Max(.025f,delta.magnitude/speed);
            var shot = new Shot {
                Root = Node(null, magic ? "Ember" : "Arrow", start),
                Velocity = delta / flight + Vector3.up * (magic ? 0 : 4.9f * flight),
                Magic = magic, Owner = owner, Art=art, Origin=start, Track=Marches.Track(owner.Gear.ranged),
                Damage=Mathf.RoundToInt(Item.Scale(owner.Gear.rangedGrade)*(!magic && owner.Gear.Has(Perk.SteadyAim)?1.1f:1)*(owner==battle.Player ? owner.Gear.ranged switch {Launcher.Crossbow=>70,Launcher.Javelin=>60,_=>48} :
                    owner.Gear.ranged switch {Launcher.Crossbow=>19,Launcher.Javelin=>16,_=>12}))
            };
            // Wet bowstrings lose force. Crossbows and javelins do not mind.
            if (battle.Plan.weather==Weather.Rain && owner.Gear.ranged==Launcher.Bow) shot.Damage=Mathf.RoundToInt(shot.Damage*.8f);
            if (magic)
            {
                models.Part(shot.Root, art==Art.Rime?"+66DFFF":art==Art.Starbolt?"+C473FA":"+FF6B1B", Vector3.zero, Vector3.one*.53f,'g');
                models.Part(shot.Root, "+FFF28C", Vector3.zero, new(.27f,.68f,.27f),'r',90);
            }
            else
            {
                models.Part(shot.Root, Hide, Vector3.zero, new(.048f,.048f,.88f));
                models.Part(shot.Root, Bone, new(0,0,-.34f), new(.08f,.12f,.24f));
            }
            var trail = shot.Root.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = models.Paint(magic ? art==Art.Rime?"+66DFFF":art==Art.Starbolt?"+EAACFF":"+FFB431" : "+FFF1B4");
            trail.startWidth = magic ? .22f : .035f;
            trail.endWidth = 0;
            trail.time = .12f;
            active.Add(shot);
        }

        // A high arc from a siege engine. The stone bursts where it lands.
        public void Lob(Fighter owner, Vector3 from, Vector3 target)
        {
            float flight = Mathf.Clamp((target-from).magnitude/15, .7f, 2.4f);
            var shot = new Shot {
                Root = Node(null, "Stone", from), Stone = true, Owner = owner, Life = 5,
                Velocity = (target-from)/flight - Physics.gravity*(.5f*flight)
            };
            models.Part(shot.Root, "6C7470", Vector3.zero, Vector3.one*.7f, 'g');
            active.Add(shot);
        }

        // A ballista bolt. It strikes one target hard and earns nobody any practice.
        public void Bolt(Fighter owner, Vector3 from, Vector3 target)
        {
            float flight = Mathf.Max(.05f,(target-from).magnitude/46);
            var shot = new Shot {
                Root = Node(null, "Bolt", from), Owner = owner, Origin = from, Track = -1, Damage = 45,
                Velocity = (target-from)/flight - Physics.gravity*(.5f*flight)
            };
            models.Part(shot.Root, Hide, Vector3.zero, new(.1f,.1f,1.5f));
            models.Part(shot.Root, Steel, new(0,0,.8f), new(.16f,.16f,.3f));
            active.Add(shot);
        }

        public void Tick(float dt)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var effect = effects[i];
                effect.life -= dt;
                if (effect.life > 0)
                {
                    effect.root.localScale = Vector3.one * (1 - effect.life/.32f);
                    effects[i] = effect;
                }
                else
                {
                    Object.Destroy(effect.root.gameObject);
                    effects.RemoveAt(i);
                }
            }
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var shot = active[i];
                Vector3 from = shot.Root.position;
                Vector3 step = shot.Velocity * dt;
                if (!shot.Magic) shot.Velocity += Physics.gravity * dt;
                bool collided = Trace(shot.Owner, new Ray(from,step), step.magnitude,
                    shot.Magic || shot.Stone ? .28f : .12f, out var victim, out var impact);
                shot.Root.SetPositionAndRotation(from + step, Quaternion.LookRotation(shot.Velocity));
                shot.Life -= dt;
                if (!collided && shot.Life > 0) continue;
                if (shot.Stone)
                {
                    // A standing wall shields everyone on its far side from the blast.
                    bool walled = battle.Field.GateHP>0, inside = battle.Field.Inside(impact);
                    foreach (var unit in battle.Units)
                        if (unit.Present && (unit.Chest-impact).sqrMagnitude<=6 &&
                            (!walled || unit.Perched || battle.Field.Inside(unit.Position)==inside))
                            battle.Damage(shot.Owner, unit, 60, Wound.Blunt);
                    if ((impact-battle.Field.Door).sqrMagnitude<14) battle.HitGate(60);
                    Burst(impact, 3, "+C9BCA0");
                }
                else if (shot.Magic)
                {
                    float radius=shot.Art==Art.Starbolt ? 1.25f : 3.9f;
                    int force=shot.Art==Art.Rime ? 24 : shot.Art==Art.Starbolt ? 105 : battle.Plan.weather==Weather.Rain ? 44 : 55;
                    foreach(var unit in battle.Units)
                        if(unit.Present && (unit.Chest-impact).sqrMagnitude<=radius*radius &&
                            !battle.Field.Blocked(impact,unit.Chest,.01f))
                            battle.Damage(shot.Owner,unit,(shot.Owner==battle.Player ? force : force/2)+shot.Owner.Gear.focus*3,
                                shot.Art==Art.Rime ? Wound.Frost : Wound.Fire);
                    Burst(impact,radius,shot.Art==Art.Rime?"+72D5E6":shot.Art==Art.Starbolt?"+CA8BFF":"+FF7837");
                }
                else if (victim)
                {
                    float y=impact.y-victim.Position.y;
                    Zone zone=y>(victim.Mounted?2.34f:1.58f)?Zone.Head:
                        victim.Mounted && y<1.36f?Zone.Mount:y<.66f?Zone.Legs:Zone.Torso;
                    battle.Damage(shot.Owner,victim,shot.Damage+shot.Owner.Gear.skill,Wound.Pierce,zone,
                        track:shot.Track,distant:(impact-shot.Origin).sqrMagnitude>=225);
                }
                else if (shot.Owner==battle.Player && collided && shot.Track>=0) battle.Spent(impact);
                Object.Destroy(shot.Root.gameObject);
                active.RemoveAt(i);
            }
        }

        public void Burst(Vector3 origin, float radius,string tint="+FF7837")
        {
            var sparks = Node(null, "Sparks", origin);
            for (int i = 0; i < 12; i++)
            {
                var angle = Quaternion.Euler(i%3*17-17,i*30,0);
                var spark = models.Part(sparks, i%2 == 0 ? tint : "+FFE39D",
                    angle * Vector3.forward * radius, new(.06f,.08f,.32f*radius));
                spark.rotation = angle;
            }
            sparks.localScale = Vector3.zero;
            effects.Add((sparks,.32f));
        }
    }
}
