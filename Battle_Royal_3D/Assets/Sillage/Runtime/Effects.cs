using UnityEngine;
using System.Collections.Generic;
namespace Sillage
{
    public enum Cue { Auto, Pump, Rifle, Step, Box, Build, Wind, Alarm, Load, Crack, Ping }

    public sealed class Effects : MonoBehaviour
    {
        public readonly List<Transform> rotors=new();
        readonly AudioClip[] clips=new AudioClip[11];
        readonly AudioSource[] pool=new AudioSource[32];
        readonly LineRenderer[] streaks=new LineRenderer[48];
        readonly float[] fade=new float[48];
        readonly Transform[] sparks=new Transform[48];
        Material hot,white;
        int sound,flash;
        // Original one-shot effects. Filtered noise, short transients and pitch envelopes.
        void Awake()
        {
            for(int i=0;i<clips.Length;i++) clips[i]=Synthesize((Cue)i);
            for(int i=0;i<pool.Length;i++) {
                var a=new GameObject("Voix").AddComponent<AudioSource>();
                a.transform.SetParent(transform,false);
                a.playOnAwake=false; a.dopplerLevel=0;
                a.rolloffMode=AudioRolloffMode.Linear;
                pool[i]=a;
            }
            hot=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(2,1.3f,.33f)};
            white=new Material(hot){color=new Color(1,1,.86f)};
            for(int i=0;i<streaks.Length;i++) {
                var l=new GameObject("Trace").AddComponent<LineRenderer>();
                l.transform.SetParent(transform,false);
                l.positionCount=2; l.startWidth=.019f; l.endWidth=.035f;
                l.sharedMaterial=hot; l.enabled=false; streaks[i]=l;
                sparks[i]=Palette.Box(transform,Vector3.zero,Vector3.one*.14f,white).transform;
                sparks[i].gameObject.SetActive(false);
            }
        }
        static AudioClip Synthesize(Cue type)
        {
            const int rate=24000;
            float duration=type switch {Cue.Step=>.16f,Cue.Wind=>2.3f,Cue.Alarm=>1.3f,Cue.Rifle=>1.12f,Cue.Pump=>.7f,_=>.39f};
            int n=(int)(duration*rate);
            var data=new float[n];
            float low=0,prev=0;
            var rng=new System.Random(87+(int)type);
            for(int i=0;i<n;i++) {
                float t=(float)i/rate, u=t/duration;
                float noise=(float)rng.NextDouble()*2-1;
                low=Mathf.Lerp(low,noise,.12f);
                float Tone(float hz)=>Mathf.Sin(Mathf.PI*2*hz*t);
                float Decay(float speed)=>Mathf.Exp(-speed*t);
                float sample=type switch {
                    Cue.Auto=> (noise*.55f+Tone(135-115*t)*.95f+low*2)*Decay(19)+low*Decay(6),
                    Cue.Pump=> (noise*.58f+low*3+Tone(88-24*t))*Decay(10)+low*Mathf.Exp(-25*Mathf.Abs(t-.37f)),
                    Cue.Rifle=> noise*Decay(24)+(Tone(190-140*t)+low*3)*Decay(11)+low*.75f*Decay(2),
                    Cue.Step=> (low*2+Tone(94)*.3f)*Decay(27),
                    Cue.Box=> (low*1.1f+Tone(615+220*t)*.25f+Tone(1230)*.15f)*Decay(8),
                    Cue.Build=> (Tone(122)+noise*.3f+low*2)*Decay(17)+low*Mathf.Exp(-55*Mathf.Abs(t-.15f)),
                    Cue.Wind=> (low*1.6f+Tone(135+105*t)*.11f+Tone(234+162*t)*.1f)*Mathf.Sin(u*Mathf.PI),
                    Cue.Alarm=> (Tone(365-55*t)+Tone(369-55*t))*.23f*Mathf.Sin(u*Mathf.PI),
                    Cue.Load=> (noise-prev)*.74f*(Decay(55)+Mathf.Exp(-58*Mathf.Abs(t-.21f))),
                    Cue.Ping=> (Tone(1500)+Tone(2200))*.43f*Decay(23),
                    _=> (noise+low*3)*Decay(12)
                };
                prev=noise;
                data[i]=Mathf.Clamp(sample,-1,1)*Mathf.Clamp01((1-u)*30);
            }
            var clip=AudioClip.Create(type.ToString(),n,1,rate,false);
            clip.SetData(data,0); return clip;
        }
        public void Play(Cue type,Vector3 p)
        {
            bool loud=type<=Cue.Rifle||type==Cue.Wind;
            var a=pool[sound++%pool.Length];
            a.Stop(); a.transform.position=p;
            a.volume=type==Cue.Step?.21f:loud?.68f:.5f;
            a.pitch=1+.025f*(sound%5-2);
            a.maxDistance=loud?93:type==Cue.Step?15:32; a.minDistance=5;
            a.spatialBlend=type==Cue.Alarm||type==Cue.Ping?0:1;
            a.clip=clips[(int)type]; a.Play();
        }
        public void Trace(Vector3 begin, Vector3 end,bool hit)
        {
            int i=flash++%streaks.Length; var l=streaks[i];
            l.enabled=true; l.SetPosition(0,begin); l.SetPosition(1,end);
            sparks[i].position=end; sparks[i].rotation=Quaternion.Euler(25,60,31);
            sparks[i].gameObject.SetActive(hit); fade[i]=Time.time+.074f;
        }
        public void Clear()
        {
            foreach(var a in pool) a.Stop();
            for(int i=0;i<fade.Length;i++) {streaks[i].enabled=false;sparks[i].gameObject.SetActive(false);}
        }
        void Update()
        {
            for(int i=0;i<fade.Length;i++) if(streaks[i].enabled && Time.time>=fade[i]) {
                streaks[i].enabled=false;sparks[i].gameObject.SetActive(false);
            }
            foreach(var t in rotors) t.Rotate(0,100*Time.deltaTime,0);
        }
        void OnDestroy()
        {
            foreach(var clip in clips) Destroy(clip);
            Destroy(hot); Destroy(white);
        }
    }
}