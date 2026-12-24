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
        float pitch = 11, yaw, zoom;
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
            pitch = Mathf.Clamp(pitch - delta.y, -25, 56);
        }

        public void Frame(Fighter hero, bool ready, bool aiming, float dt)
        {
            zoom = Mathf.MoveTowards(zoom, aiming ? 1 : 0, dt*6);
            var angle = ready ? Quaternion.Euler(9, -157, 0) : Quaternion.Euler(pitch,yaw,0);
            float height = hero.Mounted ? 2.54f : 1.69f;
            Vector3 focus = hero.Position + Vector3.up * height;
            if (ready) focus += angle * Vector3.left * 1.25f;
            else focus += angle * Vector3.right * .64f;
            float distance = ready ? 4.8f : Mathf.Lerp(hero.Mounted ? 5.5f : 4.15f, 2.15f, zoom);
            if (!ready) distance = field.Clearance(focus, angle * Vector3.back, distance);
            Vector3 position = focus - (angle * Vector3.forward) * distance;
            position.y = Mathf.Max(position.y, field.Ground(position).y + .28f);
            position.y = Mathf.Min(position.y, field.Ceiling - .35f);
            rig.Lens.FieldOfView = ready ? 42 : Mathf.Lerp(Options.View,39,zoom);
            rig.transform.SetPositionAndRotation(position, angle);
            field.CarrySky(position);
            if (output.isActiveAndEnabled) brain.ManualUpdate();
        }
    }
}
