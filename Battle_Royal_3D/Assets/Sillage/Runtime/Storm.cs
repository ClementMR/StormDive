using UnityEngine;
namespace Sillage
{
    public sealed class Storm
    {
        public Vector3 center, target;
        public float radius=253, next, remaining, damage;
        public int phase;
        public bool moving;
        Vector3 from;
        float start;
        readonly MatchRules rules;
        readonly System.Random rng;
        readonly System.Func<Vector3,Vector3> accessible;
        public Storm(MatchRules rules,int seed,System.Func<Vector3,Vector3> accessible)
        {
            this.rules=rules; rng=new System.Random(seed); this.accessible=accessible;
            Advance();
        }
        public static float Distance(Vector3 a,Vector3 b)
        {
            a.y=b.y=0; return (a-b).magnitude;
        }
        public bool Outside(Vector3 p) => radius<=0 || Distance(p,center)>radius;
        public void Restrict(Vector3 point)
        {
            center=target=from=point;
            start=radius=43;next=0;
            moving=false;phase=0;remaining=55;damage=12;
        }
        void Advance()
        {
            start=radius; from=center;
            if(phase==rules.phases.Length) {
                next=0; target=center; moving=true; remaining=rules.closure;
                damage=15; return;
            }
            var s=rules.phases[phase];
            remaining=s.wait; damage=s.damage; moving=false;
            next=Mathf.Clamp(s.radius,1,start);
            // Select a reachable spot within the previous disc, away from the coast.
            for(int i=0;i<80;i++) {
                float angle=(float)rng.NextDouble()*Mathf.PI*2;
                float r=(float)rng.NextDouble()*(start-next);
                Vector3 p=accessible(from+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*r);
                if (float.IsNaN(p.x)||Distance(p,from)>start-next||Distance(p,Vector3.zero)>145) continue;
                target=p; return;
            }
            target=from;
        }
        public bool Tick(float dt)
        {
            remaining=Mathf.Max(0,remaining-dt);
            bool final=phase>=rules.phases.Length;
            if(moving) {
                float t=1-remaining/Mathf.Max(.01f,final?rules.closure:rules.phases[phase].duration);
                center=Vector3.Lerp(from,target,t);
                radius=Mathf.Lerp(start,next,t);
            }
            if(remaining>0 || final) return false;
            if(!moving) { moving=true; remaining=rules.phases[phase].duration; }
            else { phase++; Advance(); }
            return true;
        }
    }
}
