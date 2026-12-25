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
            public bool Magic, Stone, Returning;
            // Casters behind a comet.
            public int Casters;
            // Thrown down by hand from a wall.
            public bool Small;
            public Launcher? Kind;
            // Enemies a chakram has already passed through.
            public List<Fighter> Cut;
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
        bool Trace(Fighter owner, Ray ray, float length, float radius, out Fighter victim, out Vector3 point, List<Fighter> skip=null)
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
                if (skip!=null && skip.Contains(unit)) continue;
                float height = unit.Stature;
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
            Trace(unit,ray,battle.Field.Open?120:65,.18f,out var target,out var point);
            if (!target) return point;
            float y=point.y-target.Position.y;
            var zone=Struck(target,y);
            if (zone==Zone.Head) return target.Chest+Vector3.up*(target.Crouched?.42f:.59f);
            if (zone is Zone.Legs or Zone.Mount) return target.Position+Vector3.up*(target.Mounted?1:target.Crouched?.3f:.44f);
            return target.Chest;
        }

        // Which part of the body a shot meets, by its height above the feet.
        static Zone Struck(Fighter target,float y)=>target.Mounted?y>2.34f?Zone.Head:y<1.36f?Zone.Mount:Zone.Torso:
            target.Crouched?y>1.02f?Zone.Head:y<.42f?Zone.Legs:Zone.Torso:y>1.58f?Zone.Head:y<.66f?Zone.Legs:Zone.Torso;

        public void Launch(Fighter owner, Vector3 target, bool magic, Art art=Art.Ember)
        {
            Vector3 start = owner.Chest + Vector3.up * .26f;
            Vector3 delta = target - start;
            var kind=owner.Gear.ranged;
            var missile=Weaponry.Of(kind);
            // Sparks and a spinning chakram do not drop on their way.
            bool level=magic || kind is Launcher.Wand or Launcher.Chakram;
            float speed=magic ? art==Art.Starbolt?68:22 : missile.speed;
            float flight=Mathf.Max(.025f,delta.magnitude/speed);
            var shot = new Shot {
                Root = Node(null, magic ? "Ember" : "Arrow", start),
                Velocity = delta / flight + Vector3.up * (level ? 0 : 4.9f * flight),
                Magic = magic, Owner = owner, Art=art, Origin=start, Track=missile.track, Kind=magic?null:kind,
                Damage=Mathf.RoundToInt(Item.Scale(owner.Gear.rangedGrade)*(!magic && owner.Gear.Has(Perk.SteadyAim)?1.1f:1)*(owner==battle.Player ? missile.damage : missile.troop))
            };
            if (shot.Kind==Launcher.Chakram) shot.Cut=new();
            // Wet bowstrings lose force. Crossbows and javelins do not mind.
            if (battle.Plan.weather==Weather.Rain && kind is Launcher.Bow or Launcher.Warbow) shot.Damage=Mathf.RoundToInt(shot.Damage*.8f);
            if (magic)
            {
                models.Part(shot.Root, art==Art.Rime?"+66DFFF":art==Art.Starbolt?"+C473FA":"+FF6B1B", Vector3.zero, Vector3.one*.53f,'g');
                models.Part(shot.Root, "+FFF28C", Vector3.zero, new(.27f,.68f,.27f),'r',90);
            }
            else Workshop.Flying(models,shot.Root,kind);
            var trail = shot.Root.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = models.Paint(magic ? art==Art.Rime?"+66DFFF":art==Art.Starbolt?"+EAACFF":"+FFB431" : kind==Launcher.Frostbow?"+8FE3FF":kind==Launcher.Wand?"+C59BFF":kind==Launcher.Firepot?"+FFB431":"+FFF1B4");
            trail.startWidth = magic ? .22f : kind>=Launcher.Firepot ? .09f : .035f;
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

        // A stone thrown down from a wall by hand.
        public void Drop(Fighter owner, Vector3 from, Vector3 target)
        {
            float flight = .3f + (target-from).magnitude*.045f;
            var shot = new Shot {
                Root = Node(null, "Stone", from), Stone = true, Small = true, Owner = owner, Life = 3,
                Velocity = (target-from)/flight - Physics.gravity*(.5f*flight)
            };
            models.Part(shot.Root, "6C7470", Vector3.zero, Vector3.one*.42f, 'g');
            active.Add(shot);
        }

        // What a ritual calls down. It lands where the sign on the ground was.
        public void Comet(Fighter owner, Vector3 target, int casters)
        {
            var from = target + new Vector3(6,30,-9);
            var shot = new Shot { Root = Node(null, "Comet", from), Magic = true, Casters = casters, Owner = owner, Origin = from, Art = Art.Comet, Life = 4, Velocity = (target-from)/.8f };
            models.Part(shot.Root, "+FFB347", Vector3.zero, Vector3.one*2.2f, 'g');
            models.Part(shot.Root, "+E07BFF", new(0,0,-1.1f), new(1.3f,3.2f,1.3f), 'c', -90);
            var trail = shot.Root.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = models.Paint("+FFD98A");
            trail.startWidth = 1.6f; trail.endWidth = 0; trail.time = .4f;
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

        // Lightning between two fighters, shown for a moment.
        public void Arc(Vector3 from, Vector3 to)
        {
            var bolt = Node(null, "Lightning", from);
            var last = from;
            for (int i = 1; i <= 5; i++)
            {
                var next = Vector3.Lerp(from,to,i/5f) + (i<5 ? new Vector3(i%2-.5f,i%3*.3f-.3f,.5f-i%2)*.5f : Vector3.zero);
                var piece = models.Part(bolt, "+D9CCFF", (last+next)*.5f-from, new(.06f,.06f,(next-last).magnitude));
                piece.rotation = Quaternion.LookRotation(next-last);
                last = next;
            }
            effects.Add((bolt,.31f));
        }

        // A chakram flies home and can be thrown again.
        bool Home(Shot shot,float dt)
        {
            var way = shot.Owner.Chest-shot.Root.position;
            float step = 30*dt;
            shot.Life -= dt;
            shot.Root.Rotate(0,900*dt,0,Space.World);
            if (shot.Owner.Present && way.magnitude>step+.4f && shot.Life>0) { shot.Root.position += way.normalized*step; return false; }
            if (shot.Owner.Present) shot.Owner.Shots++;
            return true;
        }

        void Shatter(Shot shot,Vector3 impact)
        {
            const float radius=2.7f;
            bool walled = battle.Field.Closed, inside = battle.Field.Inside(impact);
            foreach (var unit in battle.Units)
                if (unit.Present && (unit.Chest-impact).sqrMagnitude<=radius*radius && !battle.Field.Blocked(impact,unit.Chest,.01f) &&
                    (!walled || unit.Perched || battle.Field.Inside(unit.Position)==inside))
                {
                    battle.Damage(shot.Owner,unit,battle.Worn(shot.Owner,unit,shot.Damage+shot.Owner.Gear.skill),Wound.Fire,track:shot.Track,distant:(impact-shot.Origin).sqrMagnitude>=225);
                    if (unit.Present && (unit.Team!=shot.Owner.Team || battle.Plan.friendlyFire)) unit.Ignite(shot.Owner,shot.Owner==battle.Player?6:3);
                }
            battle.Wreck(impact,radius,shot.Damage*3/2,shot.Owner.Team);
            Burst(impact,radius);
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
                if (shot.Returning)
                {
                    if (!Home(shot,dt)) continue;
                    Object.Destroy(shot.Root.gameObject);
                    active.RemoveAt(i);
                    continue;
                }
                Vector3 from = shot.Root.position;
                Vector3 step = shot.Velocity * dt;
                if (!shot.Magic && shot.Kind is not (Launcher.Wand or Launcher.Chakram)) shot.Velocity += Physics.gravity * dt;
                bool collided = Trace(shot.Owner, new Ray(from,step), step.magnitude,
                    shot.Magic || shot.Stone ? .28f : .12f, out var victim, out var impact, shot.Cut);
                shot.Root.SetPositionAndRotation(from + step, Quaternion.LookRotation(shot.Velocity));
                if (shot.Cut!=null) shot.Root.rotation = Quaternion.Euler(0,shot.Life*900,0);
                shot.Life -= dt;
                if (shot.Cut!=null && !collided && (shot.Root.position-shot.Origin).sqrMagnitude>676) shot.Life = 0;
                if (!collided && shot.Life > 0) continue;
                if (shot.Stone && shot.Small)
                {
                    foreach (var unit in battle.Units)
                        if (unit.Present && (unit.Chest-impact).sqrMagnitude<=2.4f)
                            battle.Damage(shot.Owner, unit, shot.Owner==battle.Player?50:32, Wound.Blunt);
                    battle.Wreck(impact, .6f, 25, shot.Owner.Team);
                    Burst(impact, 1.2f, "+C9BCA0");
                }
                else if (shot.Stone)
                {
                    // A standing wall shields everyone on its far side from the blast.
                    bool walled = battle.Field.Closed, inside = battle.Field.Inside(impact);
                    foreach (var unit in battle.Units)
                        if (unit.Present && (unit.Chest-impact).sqrMagnitude<=6 &&
                            (!walled || unit.Perched || battle.Field.Inside(unit.Position)==inside))
                            battle.Damage(shot.Owner, unit, 60, Wound.Blunt);
                    battle.Wreck(impact, 1.4f, Skirmish.StoneForce, shot.Owner.Team);
                    if ((impact-battle.Field.Door).sqrMagnitude<14) battle.HitGate(60);
                    else if (battle.OnWall(impact)) battle.HitWall(Skirmish.StoneForce);
                    Burst(impact, 3, "+C9BCA0");
                }
                else if (shot.Casters>0) battle.Crash(shot.Owner,impact,shot.Casters);
                else if (shot.Magic)
                {
                    float radius=shot.Art==Art.Starbolt ? 1.25f : 3.9f;
                    int force=shot.Art==Art.Rime ? 24 : shot.Art==Art.Starbolt ? 105 : battle.Plan.weather==Weather.Rain ? 44 : 55;
                    // A runestaff in the hand strengthens the spell.
                    if (shot.Owner.Gear.weapon.Has(Trait.Channels)) force=force*6/5;
                    foreach(var unit in battle.Units)
                        if(unit.Present && (unit.Chest-impact).sqrMagnitude<=radius*radius &&
                            !battle.Field.Blocked(impact,unit.Chest,.01f))
                            battle.Damage(shot.Owner,unit,battle.Worn(shot.Owner,unit,(shot.Owner==battle.Player ? force : force/2)+shot.Owner.Gear.focus*3),
                                shot.Art==Art.Rime ? Wound.Frost : Wound.Fire);
                    if (shot.Art!=Art.Rime) battle.Wreck(impact,radius*.7f,shot.Owner==battle.Player ? force : force/2,shot.Owner.Team);
                    Burst(impact,radius,shot.Art==Art.Rime?"+72D5E6":shot.Art==Art.Starbolt?"+CA8BFF":"+FF7837");
                }
                else if (shot.Kind==Launcher.Firepot) Shatter(shot,impact);
                else if (victim)
                {
                    battle.Damage(shot.Owner,victim,battle.Worn(shot.Owner,victim,shot.Damage+shot.Owner.Gear.skill),shot.Kind.HasValue?Weaponry.Of(shot.Kind.Value).wound:Wound.Pierce,
                        Struck(victim,impact.y-victim.Position.y),track:shot.Track,distant:(impact-shot.Origin).sqrMagnitude>=225,
                        trait:shot.Kind==Launcher.Hatchet?Trait.Splits:Trait.None);
                    if (shot.Track<0 && !shot.Kind.HasValue) battle.Wreck(impact,1,60,shot.Owner.Team);
                    if (shot.Cut!=null)
                    {
                        shot.Cut.Add(victim);
                        if (shot.Cut.Count<3 && shot.Life>0) continue;
                    }
                }
                else if (shot.Track<0) battle.Wreck(impact,1,60,shot.Owner.Team);
                else if (shot.Owner==battle.Player && collided && shot.Track>=0 && shot.Kind is not (Launcher.Sling or Launcher.Chakram or Launcher.Wand)) battle.Spent(impact);
                if (shot.Cut!=null)
                {
                    shot.Returning=true;shot.Life=3;
                    if (collided) shot.Root.position=impact;
                    continue;
                }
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
