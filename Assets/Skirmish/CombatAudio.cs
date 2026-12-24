using UnityEngine;

namespace Briarwatch
{
    public sealed class CombatAudio
    {
        readonly AudioSource hits,cast;
        readonly AudioClip shield=Resources.Load<AudioClip>("Sounds/Shield");
        readonly AudioClip focus=Resources.Load<AudioClip>("Sounds/Focus");
        readonly AudioClip snap=Resources.Load<AudioClip>("Sounds/Snap");
        float last=-1;
        public CombatAudio(GameObject owner)
        {
            hits=owner.AddComponent<AudioSource>();
            cast=owner.AddComponent<AudioSource>();
            hits.playOnAwake=cast.playOnAwake=false;
            cast.clip=focus;
            cast.volume=.32f;
        }
        public void Charge() { if(focus) cast.Play(); }
        public void Stop() => cast.Stop();
        public void Report() { if(snap) hits.PlayOneShot(snap,.5f); }
        public void Impact(float elapsed,float distance,bool guard)
        {
            if(elapsed-last<.12f || distance>22 || !shield)return;
            last=elapsed;
            hits.PlayOneShot(shield,(guard?.72f:.38f)*Mathf.Clamp01(1-distance/24));
        }
        public void Pause(bool value)
        {
            if(value){ hits.Pause();cast.Pause(); }
            else { hits.UnPause();cast.UnPause(); }
        }
    }
}
