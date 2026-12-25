using Unity.Cinemachine;
using UnityEngine;

namespace Briarwatch
{
    public sealed class ChaseCamera
    {
        readonly CinemachineBrain brain;
        readonly CinemachineCamera rig;
        readonly Camera output;
        readonly Battlefield field;
        float pitch = 11, yaw, zoom, eyes;
        Fighter veiled;
        public Quaternion Heading => Quaternion.Euler(0, yaw, 0);
        public Ray Aim => new(rig.transform.position, rig.transform.forward);

        public ChaseCamera(Camera output, Battlefield field)
        {
            this.output = output;
            this.field = field;
            brain = output.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            rig = new GameObject("Shoulder camera").AddComponent<CinemachineCamera>();
            rig.Lens.NearClipPlane = .08f;
            rig.Lens.FarClipPlane = 220;
        }

        public void Face(float degrees) => yaw = degrees;

        public void Turn(Vector2 delta)
        {
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, Options.First ? -60 : -25, Options.First ? 72 : 56);
        }

        public void Frame(Fighter hero, bool ready, bool aiming, float dt)
        {
            zoom = Mathf.MoveTowards(zoom, aiming ? 1 : 0, dt*6);
            bool own = Options.First && !ready && hero.Job == Role.Captain && hero.Alive && !hero.Climbing;
            if (veiled && (veiled != hero || !own)) { veiled.Veiled = false; veiled = null; }
            if (own) { hero.Veiled = true; veiled = hero; Eyes(hero,dt); return; }
            var angle = ready ? Quaternion.Euler(9, -157, 0) : Quaternion.Euler(pitch,yaw,0);
            float tall = hero.Mounted ? 2.54f : hero.Crouched ? 1.16f : 1.69f;
            float height = eyes = dt <= 0 || Mathf.Abs(eyes-tall) > 1.5f ? tall : Mathf.MoveTowards(eyes,tall,dt*4);
            Vector3 focus = hero.Position + Vector3.up * height;
            if (ready) focus += angle * Vector3.left * 1.25f;
            else focus += angle * Vector3.right * .64f;
            float distance = ready ? 4.8f : Mathf.Lerp(hero.Mounted ? 5.5f : 4.15f, 2.15f, zoom);
            if (!ready) distance = field.Clearance(focus, angle * Vector3.back, distance);
            Vector3 position = focus - (angle * Vector3.forward) * distance;
            position.y = Mathf.Max(position.y, field.Ground(position).y + .28f);
            position.y = Mathf.Min(position.y, field.Ceiling - .35f);
            Place(position, angle, ready ? 42 : Mathf.Lerp(Options.View,39,zoom));
        }

        // First person: the view of the captain's own eyes.
        void Eyes(Fighter hero, float dt)
        {
            float tall = hero.Mounted ? 2.58f : hero.Crouched ? 1.22f : 1.74f;
            eyes = dt <= 0 || Mathf.Abs(eyes-tall) > 1.5f ? tall : Mathf.MoveTowards(eyes,tall,dt*4);
            var angle = Quaternion.Euler(pitch,yaw,0);
            Place(hero.Position + Vector3.up*eyes + Heading*Vector3.forward*.16f, angle, Mathf.Lerp(Options.View+8,42,zoom));
        }

        void Place(Vector3 position, Quaternion angle, float view)
        {
            rig.Lens.FieldOfView = view;
            rig.transform.SetPositionAndRotation(position, angle);
            field.CarrySky(position);
            if (output.isActiveAndEnabled) brain.ManualUpdate();
        }
    }
}
