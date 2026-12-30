using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        // The aim guide and the authoritative simulation integrate the same swept sphere.
        const float StepTime=.025f, BallRadius=.105f;
        const int BlastWalls=(1<<9)|1;
        sealed class Canister
        {
            public int id,item,owner;
            public Pilot thrower;
            public Vector3 point,velocity;
            public float remaining,radius,duration,accumulator,beep;
            public bool burst,received;
            public Transform root,model,cloud;
            public LineRenderer wave;
            public AudioSource audio;
        }
        readonly List<Canister> canisters=new();
        readonly AudioClip[] signals=new AudioClip[4];
        readonly Material[] ordnance=new Material[5];
        readonly Vector3[] trajectory=new Vector3[164];
        int nextCanister;
        LineRenderer guide;
        Transform rebound;
        public int ActiveGrenades => canisters.Count;

        static Color GrenadeColor(int item) => item switch {
            Items.Frag=>new Color(1,.38f,.34f),
            Items.Smoke=>new Color(.75f,.91f,.92f),
            _=>new Color(.26f,.89f,1)
        };

        static void GrenadeIcon(int id,float x,float y,Color color,float scale=1)
        {
            void Bar(float dx,float dy,float w,float h) {
                GUI.color=color;
                GUI.DrawTexture(new Rect(x+dx*scale,y+dy*scale,w*scale,h*scale),Texture2D.whiteTexture);
            }
            Bar(-5,-16,11,3); Bar(-3,-13,6,3);
            if(id==Items.Frag) {
                for(int j=0;j<4;j++) {
                    float w=j==0||j==3?7:10;
                    Bar(-w,-9+j*6,w-1,4); Bar(1,-9+j*6,w-1,4);
                }
            } else if(id==Items.Smoke) {
                Bar(-8,-9,16,5); Bar(-8,-2,16,10); Bar(-8,10,16,5);
            } else {
                Bar(-4,-9,8,4); Bar(-9,-5,18,5); Bar(-12,2,24,3); Bar(-9,7,18,4); Bar(-4,11,8,4);
            }
            GUI.color=Color.white;
        }

        void PrepareOrdnance()
        {
            if(ordnance[0]) return;
            for(int i=0;i<4;i++) {
                ordnance[i]=Keep(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
                ordnance[i].color=i==3?new Color(1,.74f,.17f):GrenadeColor(Items.Frag-i);
                signals[i]=Keep(BlastSound(i));
            }
            ordnance[4]=Keep(Palette.Solid(new Color(.54f,.64f,.69f)));
            ordnance[4].SetFloat("_Cull",0);
        }

        static AudioClip BlastSound(int type)
        {
            // Fragmentation, pressurised gas, turbine pulse and the fuse tick.
            const int rate=24000;
            float duration=type==0?1.1f:type==1?1.9f:type==2?.87f:.078f;
            var signal=new float[(int)(rate*duration)];
            var rng=new System.Random(412+type);
            float low=0;
            for(int i=0;i<signal.Length;i++) {
                float t=(float)i/rate, u=t/duration;
                float noise=(float)rng.NextDouble()*2-1;
                low=Mathf.Lerp(low,noise,.06f);
                float sample=type switch {
                    0=>(low*3+Mathf.Sin(t*(460-190*t))*.64f+noise*Mathf.Exp(-16*t))*Mathf.Exp(-4*u),
                    1=>(noise-low)*.38f*Mathf.Sin(Mathf.PI*Mathf.Pow(u,.48f)),
                    2=>(Mathf.Sin(1700*t/(1+5*t))+.48f*low)*Mathf.Exp(-3*u),
                    _=>Mathf.Sin(7590*t)*.46f
                };
                signal[i]=Mathf.Clamp(sample,-1,1)*Mathf.Min(1,12*(1-u));
            }
            var clip=AudioClip.Create("Détonation "+type,signal.Length,1,rate,false);
            clip.SetData(signal,0);
            return clip;
        }

        static Transform Orb(Transform parent,Material material,float diameter)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var c=go.GetComponent<Collider>();
            c.enabled=false;
            Destroy(c);
            go.transform.SetParent(parent,false);
            go.transform.localScale=Vector3.one*diameter;
            var r=go.GetComponent<Renderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            return go.transform;
        }

        static bool Launch(Pilot p,Ray ray,LootTable.Projectile spec,out Vector3 start,out Vector3 velocity)
        {
            Vector3 direction=ray.direction.normalized;
            velocity=(direction+Vector3.up*.21f).normalized*spec.speed;
            Vector3 offset=p.transform.right*.24f+Vector3.down*.17f+direction*.29f;
            start=p.Eye+offset;
            return direction.sqrMagnitude>.9f && !Physics.CheckSphere(p.Eye,BallRadius,BlastWalls) &&
                !Physics.SphereCast(p.Eye,BallRadius,offset.normalized,out _,offset.magnitude,
                    BlastWalls,QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(start,BallRadius,BlastWalls);
        }

        public static bool AdvanceGrenade(ref Vector3 point,ref Vector3 velocity,float dt)
        {
            velocity+=Vector3.down*(19*dt);
            Vector3 delta=velocity*dt;
            if(!Physics.SphereCast(point,BallRadius,delta.normalized,out var hit,delta.magnitude,
                BlastWalls,QueryTriggerInteraction.Ignore)) {
                point+=delta;
                return false;
            }
            point+=delta.normalized*Mathf.Max(0,hit.distance-.004f);
            Vector3 tangent=Vector3.ProjectOnPlane(velocity,hit.normal);
            velocity=tangent*.61f-(velocity-tangent)*.39f;
            if(hit.normal.y>.65f && velocity.sqrMagnitude<.9f) velocity=Vector3.zero;
            return true;
        }

        public void AimGrenade(bool show,Ray ray)
        {
            if(guide) {guide.enabled=false; rebound.gameObject.SetActive(false);}
            if(!show || !human || !human.alive || !Items.Grenade(human.bag.Hand)) return;
            var spec=rules.loot.Grenade(human.bag.Hand);
            if(!Launch(human,ray,spec,out var position,out var velocity)) return;
            PrepareOrdnance();
            if(!guide) {
                guide=Node("Trajectoire",round).gameObject.AddComponent<LineRenderer>();
                guide.sharedMaterial=ordnance[3];
                guide.startWidth=.025f; guide.endWidth=.063f;
                guide.shadowCastingMode=ShadowCastingMode.Off;
                rebound=Orb(round,ordnance[3],.24f);
                rebound.gameObject.SetActive(false);
            }
            int n=0;
            trajectory[n++]=position;
            for(float left=spec.fuse;left>0 && n<trajectory.Length;left-=StepTime) {
                bool hit=AdvanceGrenade(ref position,ref velocity,Mathf.Min(left,StepTime));
                trajectory[n++]=position;
                if(hit && !rebound.gameObject.activeSelf) {
                    rebound.position=position;
                    rebound.gameObject.SetActive(true);
                }
                if(velocity==Vector3.zero) break;
            }
            guide.enabled=true;
            guide.positionCount=n;
            guide.SetPositions(trajectory);
        }

        Canister CreateCanister(int id,int item,int owner,Vector3 position)
        {
            PrepareOrdnance();
            var c=new Canister {id=id,item=item,owner=owner,point=position,root=Node("Grenade "+id,round)};
            c.root.position=position;
            c.model=PilotVisual.Prop(Items.Model(item,rules.weapons)).transform;
            c.model.SetParent(c.root,false);
            c.model.localPosition=Vector3.down*.1f;
            c.audio=c.root.gameObject.AddComponent<AudioSource>();
            c.audio.spatialBlend=1; c.audio.dopplerLevel=0; c.audio.maxDistance=65;
            c.audio.rolloffMode=AudioRolloffMode.Linear;
            canisters.Add(c);
            return c;
        }

        public bool Throw(Pilot p,Ray ray)
        {
            if(Replica || !p || !p.alive || !p.Ground || p.action>0 || p.fireAt>Time.time ||
                !Items.Grenade(p.bag.Hand) || p.rounds<=0) return false;
            int item=p.bag.Hand;
            var spec=rules.loot.Grenade(item);
            if(!Launch(p,ray,spec,out var start,out var velocity)) return false;
            var c=CreateCanister(++nextCanister,item,p.index,start);
            c.thrower=p; c.velocity=velocity; c.remaining=spec.fuse;
            c.radius=spec.radius; c.duration=spec.duration;
            int slot=p.bag.selected;
            if(--p.bag.slots[slot].count==0) p.bag.Remove(slot);
            p.recoil=1; p.fireAt=Time.time+.72f;
            p.noiseUntil=Time.time+1;
            return true;
        }

        public static bool CrossesSmoke(Vector3 a,Vector3 b,Vector3 center,float radius)
        {
            Vector3 line=b-a;
            float t=Mathf.Clamp01(Vector3.Dot(center-a,line)/Mathf.Max(.000001f,line.sqrMagnitude));
            return (a+line*t-center).sqrMagnitude<radius*radius;
        }

        public bool SmokeBetween(Vector3 a,Vector3 b)
        {
            foreach(var c in canisters)
                if(c.burst && c.item==Items.Smoke && CrossesSmoke(a,b,c.point,c.radius)) return true;
            return false;
        }

        public static float Exposure(Vector3 center,Vector3 point,float radius)
        {
            if(Physics.Linecast(center,point,BlastWalls,QueryTriggerInteraction.Ignore)) return 0;
            return Mathf.Clamp01(1-Vector3.Distance(center,point)/Mathf.Max(.1f,radius));
        }

        void ApplyBlast(Canister c)
        {
            if(c.item==Items.Smoke) return;
            float power=rules.loot.Grenade(c.item).power;
            foreach(Pilot victim in roster) {
                if(!victim.alive || victim.onboard) continue;
                Vector3 chest=victim.pos+Vector3.up*(victim.body.height*.5f);
                float fraction=Exposure(c.point,chest,c.radius);
                if(fraction<=0) continue;
                if(c.item==Items.Frag) victim.Hurt(power*fraction,c.thrower,false,Cause.Frag,origin:c.point);
                else {
                    Vector3 horizontal=Vector3.ProjectOnPlane(chest-c.point,Vector3.up).normalized;
                    victim.Impulse(c.thrower,(Vector3.up+horizontal*1.14f)*power*Mathf.Sqrt(fraction),c.point);
                }
            }
            // Players are resolved before structures, so a collapsing wall still shields this blast.
            if(c.item!=Items.Frag) return;
            foreach(var hit in Physics.OverlapSphere(c.point,c.radius,1<<9,QueryTriggerInteraction.Ignore)) {
                if(!hit || !hit.gameObject.activeInHierarchy || !hit.TryGetComponent<Piece>(out var piece)) continue;
                var nearest=hit.ClosestPoint(c.point);
                var outside=Vector3.MoveTowards(nearest,c.point,.025f);
                float exposure=Exposure(c.point,outside,c.radius);
                if(exposure>0) builds.Hit(piece,power*1.75f*exposure);
            }
        }

        void Detonate(Canister c)
        {
            c.burst=true;
            c.model.gameObject.SetActive(false);
            c.root.position=c.point;
            c.audio.PlayOneShot(signals[Items.Frag-c.item]);
            if(c.item==Items.Smoke) {
                c.cloud=Orb(c.root,ordnance[4],2*c.radius);
                for(int i=0;i<11;i++) {
                    var puff=Orb(c.cloud,ordnance[4],.46f);
                    puff.localPosition=Quaternion.Euler(0,i*137.5f,0)*new Vector3(.26f,.078f*(i%4-1),0);
                }
            } else {
                c.wave=c.root.gameObject.AddComponent<LineRenderer>();
                c.wave.sharedMaterial=ordnance[Items.Frag-c.item];
                c.wave.loop=true; c.wave.useWorldSpace=false; c.wave.positionCount=48;
                c.wave.shadowCastingMode=ShadowCastingMode.Off;
                for(int i=0;i<48;i++) {
                    float a=i*Mathf.PI/24;
                    c.wave.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
                }
                c.cloud=Orb(c.root,ordnance[Items.Frag-c.item],.32f);
            }
        }

        void ShowCanister(Canister c)
        {
            if(!c.burst) {
                c.root.position=c.point;
                c.model.localRotation=Quaternion.Euler(c.remaining*410,0,c.remaining*117);
                c.model.localPosition=c.model.localRotation*Vector3.down*.1f;
                if(c.item==Items.Frag && Time.time>=c.beep) {
                    c.audio.PlayOneShot(signals[3]);
                    c.beep=Time.time+Mathf.Clamp(c.remaining*.28f,.09f,.48f);
                }
            } else if(c.item==Items.Smoke) {
                c.cloud.localRotation=Quaternion.Euler(0,c.remaining*13,0);
            } else {
                float t=1-Mathf.Clamp01(c.remaining/c.duration);
                c.root.localScale=Vector3.one*(c.radius*Mathf.Max(.04f,1-(1-t)*(1-t)));
                c.wave.startWidth=c.wave.endWidth=.24f*(1-t);
                c.cloud.localScale=Vector3.one*(1-t)*.77f;
            }
        }

        public void TickGrenades()
        {
            if(Replica) return;
            for(int i=canisters.Count-1;i>=0;i--) {
                var c=canisters[i];
                if(c.burst) {
                    c.remaining-=Time.deltaTime;
                    if(c.remaining<=0) {
                        Destroy(c.root.gameObject);
                        canisters.RemoveAt(i);
                        continue;
                    }
                } else {
                    c.accumulator+=Time.deltaTime;
                    while(c.accumulator>=StepTime && c.remaining>0) {
                        AdvanceGrenade(ref c.point,ref c.velocity,Mathf.Min(StepTime,c.remaining));
                        c.remaining-=StepTime;
                        c.accumulator-=StepTime;
                    }
                    if(c.remaining<=0) {
                        c.remaining=c.duration;
                        Detonate(c);
                        ApplyBlast(c);
                    }
                }
                ShowCanister(c);
            }
        }

        void ResetGrenades()
        {
            canisters.Clear();
            nextCanister=0;
            // Models, effects, guide and rebound all belong to the outgoing round.
            guide=null;
            rebound=null;
        }

        void WriteGrenades(BinaryWriter w)
        {
            w.Write((ushort)canisters.Count);
            foreach(var c in canisters) {
                w.Write(c.id); w.Write((sbyte)c.item); w.Write((byte)c.owner);
                w.Write(c.point.x); w.Write(c.point.y); w.Write(c.point.z);
                w.Write(c.remaining); w.Write(c.radius); w.Write(c.duration); w.Write(c.burst);
            }
        }

        void ReadGrenades(BinaryReader r)
        {
            foreach(var c in canisters) c.received=false;
            int count=r.ReadUInt16();
            for(int i=0;i<count;i++) {
                int id=r.ReadInt32(), item=r.ReadSByte(), owner=r.ReadByte();
                var point=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                if(!Items.Grenade(item)) throw new InvalidDataException("Grenade inconnue");
                var c=canisters.Find(g=>g.id==id)??CreateCanister(id,item,owner,point);
                c.received=true;
                c.point=point;
                c.remaining=r.ReadSingle(); c.radius=r.ReadSingle(); c.duration=r.ReadSingle();
                bool burst=r.ReadBoolean();
                if(burst && !c.burst) Detonate(c);
                ShowCanister(c);
            }
            for(int i=canisters.Count-1;i>=0;i--)
                if(!canisters[i].received) {
                    Destroy(canisters[i].root.gameObject);
                    canisters.RemoveAt(i);
                }
        }
    }
}
