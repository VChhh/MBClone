using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    // Plays the clips in Resources/Sounds and Resources/Music. Tools/make_audio.py generates most of them.
    public sealed class CombatAudio
    {
        readonly AudioSource[] voices=new AudioSource[4];
        readonly AudioSource cast,music;
        readonly Dictionary<string,AudioClip> clips=new();
        readonly Dictionary<string,double> last=new();
        int voice;

        public static bool MusicOn { get=>PlayerPrefs.GetInt("Briarwatch.Music",1)==1; set=>PlayerPrefs.SetInt("Briarwatch.Music",value?1:0); }
        public static bool SoundOn { get=>PlayerPrefs.GetInt("Briarwatch.Sound",1)==1; set=>PlayerPrefs.SetInt("Briarwatch.Sound",value?1:0); }

        public CombatAudio(GameObject owner)
        {
            AudioSource Source()
            {
                var s=owner.AddComponent<AudioSource>();
                s.playOnAwake=false;s.spatialBlend=0;
                return s;
            }
            for(int i=0;i<voices.Length;i++) voices[i]=Source();
            cast=Source();cast.clip=Clip("Sounds/Focus");cast.volume=.32f;
            music=Source();music.loop=true;music.volume=.2f;
        }

        AudioClip Clip(string path)
        {
            if(!clips.TryGetValue(path,out var clip)) clips[path]=clip=Resources.Load<AudioClip>(path);
            return clip;
        }

        // Large battles repeat the same cue many times a second, so each cue has a short gap.
        public void Play(string cue,float distance=0,float volume=.5f)
        {
            if(!SoundOn || distance>28) return;
            var clip=Clip("Sounds/"+cue);
            double now=AudioSettings.dspTime;
            if(!clip || last.TryGetValue(cue,out double then) && now-then<.07) return;
            last[cue]=now;
            var source=voices[voice++%voices.Length];
            source.pitch=.94f+voice*7%13*.01f;
            source.PlayOneShot(clip,volume*Mathf.Clamp01(1-distance/30));
        }

        public void Charge() { if(SoundOn && cast.clip) cast.Play(); }
        public void Stop() => cast.Stop();
        public void Report() => Play("Snap");
        public void Impact(float distance,bool blocked,bool fatal)
        {
            Play(blocked?"Shield":"Hit",distance,blocked?.6f:.5f);
            if(fatal) Play("Fall",distance,.5f);
        }

        public void Score(string tune)
        {
            var clip=tune==null || !MusicOn?null:Clip("Music/"+tune);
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
