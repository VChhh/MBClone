using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // Plays the clips in Resources/Sounds and Resources/Music. Tools/make_audio.py generates most of them.
    public sealed class CombatAudio
    {
        readonly AudioSource[] voices=new AudioSource[8];
        readonly AudioSource cast,music;
        readonly Dictionary<string,AudioClip> clips=new();
        readonly Dictionary<string,double> last=new();
        readonly Transform view;
        int voice;
        // Loudness depends on the distance from the captain, direction on where the camera looks.
        public Transform Ear;
        // How far a sound carries, in metres. An open field lets the noise of a battle through.
        public float Carry=30;

        public CombatAudio(GameObject owner,Transform view)
        {
            this.view=view;
            AudioSource Source()
            {
                var s=owner.AddComponent<AudioSource>();
                s.playOnAwake=false;s.spatialBlend=0;
                return s;
            }
            for(int i=0;i<voices.Length;i++) voices[i]=Source();
            cast=Source();cast.clip=Clip("Sounds/Focus");
            music=Source();music.loop=true;
            Volume();
        }

        public void Volume(){music.volume=.4f*Options.Music;cast.volume=.4f*Options.Sound;}

        AudioClip Clip(string path)
        {
            if(!clips.TryGetValue(path,out var clip)) clips[path]=clip=Resources.Load<AudioClip>(path);
            return clip;
        }

        // From -1, fully left, to 1, fully right. Sounds closer than two metres stay in the middle.
        public static float Pan(Vector3 from,Quaternion facing,Vector3 at)
        {
            var way=Vector3.ProjectOnPlane(at-from,Vector3.up);
            return Vector3.Dot(way.normalized,facing*Vector3.right)*.85f*Mathf.Clamp01(way.magnitude/2-.5f);
        }

        // Large battles repeat the same cue many times a second, so each cue has a short gap.
        public void Play(string cue,float volume=.5f)=>Sound(cue,0,0,volume);
        public void Play(string cue,Vector3 at,float volume=.5f)
        {
            if(!Ear){Play(cue,volume);return;}
            float pan=Pan(Ear.position,view.rotation,at);
            // Something behind the camera sounds slightly duller than something in front of it.
            if(Vector3.Dot(at-Ear.position,view.forward)<-2) volume*=.8f;
            Sound(cue,Vector3.Distance(at,Ear.position),pan,volume);
        }
        void Sound(string cue,float distance,float pan,float volume)
        {
            if(distance>Carry-2) return;
            var clip=Clip("Sounds/"+cue);
            double now=AudioSettings.dspTime;
            if(!clip || last.TryGetValue(cue,out double then) && now-then<.07) return;
            last[cue]=now;
            var source=voices[voice++%voices.Length];
            source.panStereo=pan;
            source.pitch=.94f+voice*7%13*.01f;
            source.PlayOneShot(clip,volume*1.25f*Options.Sound*Mathf.Clamp01(1-distance/Carry));
        }

        public void Charge() { if(cast.clip) cast.Play(); }
        public void Stop() => cast.Stop();
        public void Report() => Play("Snap");
        public void Impact(Vector3 at,bool blocked,bool fatal)
        {
            Play(blocked?"Shield":"Hit",at,blocked?.6f:.5f);
            if(fatal) Play("Fall",at,.5f);
        }

        public void Score(string tune)
        {
            var clip=tune==null?null:Clip("Music/"+tune);
            if(!clip){music.Stop();music.clip=null;return;}
            if(music.clip==clip && music.isPlaying) return;
            music.clip=clip;
            music.Play();
        }

        public void Pause(bool value)
        {
            foreach(var v in voices) if(value) v.Pause(); else v.UnPause();
            if(value) cast.Pause(); else cast.UnPause();
        }
    }
}
