using UnityEngine;
using UnityEngine.AI;

namespace Sillage
{
    // Navigation runs at a lower frequency than the shared character motor.
    public sealed class Brain
    {
        readonly Pilot self;
        readonly SillageGame game;
        readonly NavMeshPath path=new();
        readonly Vector3[] corners=new Vector3[64];
        Pilot target;
        Drop goal;
        Vector3 lastSeen,waypoint,previous,wander,cover;
        float think,ready,lastSight,nextPath,stuckAt,bypass,coverUntil,coverAgain,roamAt;
        int side;
        public int shots, pickups, retreats, detours;
        public Brain(Pilot pilot,SillageGame match)
        {
            game=match; self=pilot; side=pilot.index%2==0?1:-1;
        }
        float throwAgain;
        public bool See(Pilot p) => !game.SmokeBetween(self.Eye,p.Eye) && !Physics.Linecast(self.Eye,p.Eye,513);

        void ConsiderGrenade(float now,int armed)
        {
            if(!target || !self.Ground || now<throwAgain || now<ready || now<self.fireAt ||
                self.action>0 || armed<0 || now-lastSight>.35f) return;
            Vector3 delta=lastSeen-self.Eye;
            float distance=delta.magnitude;
            int kind=self.hp<54 && self.bag.Find(Items.Smoke)>=0 ? Items.Smoke :
                distance<6 && self.bag.Find(Items.Impulse)>=0 ? Items.Impulse : Items.Frag;
            int slot=self.bag.Find(kind);
            if(slot<0 || (kind==Items.Frag && (distance<10 || distance>27))) return;
            throwAgain=now+3.8f;
            Vector3 aim=delta.normalized;
            if(kind==Items.Smoke) aim=aim*.25f+Vector3.down;
            else if(kind==Items.Impulse) aim=aim*.58f+Vector3.down;
            else aim.y+=Mathf.Clamp((distance-20)*.024f,-.2f,.2f);
            self.Select(slot);
            if(game.Throw(self,new Ray(self.Eye,aim))) ready=now+1;
            self.Select(armed);
        }
        int WeaponSlot()
        {
            for(int i=0;i<5;i++) {
                var v=self.bag.slots[i];
                if(v.item>=0 && (v.count>0 || self.bag.ammo>0)) return i;
            }
            return -1;
        }
        void Decide(float now)
        {
            think=now+Random.Range(.16f,.31f);
            if(target && (!target.alive || now-lastSight>1.45f)) target=null;
            float best=target?Storm.Distance(self.pos,target.pos)*.76f:999;
            foreach(var p in game.roster) {
                if(!p.alive || p==self || p.onboard) continue;
                float d=Vector3.Distance(self.pos,p.pos);
                if(d>best || d>(now<p.noiseUntil?102:62) || !See(p)) continue;
                if(target!=p) { target=p; ready=now+Random.Range(.46f,1.05f)/game.rules.difficulty; }
                best=d;
            }
            if(target && See(target)) { lastSeen=target.Eye; lastSight=now; }
            int armed=WeaponSlot();
            ConsiderGrenade(now,armed);
            if(self.action<=0) {
                int medicine=self.hp<64?self.bag.Find(Items.Heal):self.shield<45?self.bag.Find(Items.Shield):-1;
                if (medicine>=0 && (!target||now-lastSight>.6f||now<coverUntil)) {
                    self.Select(medicine); self.Use();
                } else if(armed>=0) {
                    if(!self.gun || (self.rounds==0 && self.bag.ammo==0)) self.Select(armed);
                    if(self.rounds==0 || (!target && self.rounds<self.gun.capacity*.45f)) self.Use();
                }
            }
            goal=null;
            float bestScore=armed<0?300:29;
            foreach(var drop in game.drops) {
                int id=drop.stack.item;
                if (id==Items.Wood || (id>=0 && armed>=0) || self.bag.SwapRequired(id) || self.bag.Full(id)) continue;
                if(armed<0 && id<0 && id!=Items.Crate && !(id==Items.Ammo && self.bag.ammo==0)) continue;
                float d=Vector3.Distance(drop.pos,self.pos);
                if(d>=bestScore || (d>38 && game.zone.Outside(drop.pos))) continue;
                if(d<2.8f && game.CanTake(self,drop)) {goal=drop;break;}
                if(d<4 && Mathf.Abs(drop.pos.y-self.pos.y)>2) continue;
                goal=drop; bestScore=d;
            }
            if (goal && game.CanTake(self,goal)) { game.Take(self,goal); goal=null; pickups++; }
            if(target && now>coverAgain && self.gun && (self.hp<85||self.rounds<3||Random.value<.09f)) {
                coverAgain=now+4;
                for(int i=0;i<10;i++) {
                    Vector3 p=game.Reachable(self.pos+new Vector3(Random.Range(-9,9),0,Random.Range(-9,9)),3);
                    if(float.IsNaN(p.x) || !Physics.Linecast(p+Vector3.up*1.25f,lastSeen,513)) continue;
                    cover=p; coverUntil=now+2.6f; retreats++; break;
                }
            }
        }
        Vector3 Course(Vector3 dest,float now)
        {
            if (now>nextPath) {
                nextPath=now+.57f;
                Vector3 a=game.Reachable(self.pos,4), b=game.Reachable(dest,8);
                waypoint=dest;
                if(!float.IsNaN(a.x) && !float.IsNaN(b.x) && NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path)) {
                    int n=path.GetCornersNonAlloc(corners);
                    for(int i=1;i<n;i++) if(Storm.Distance(self.pos,corners[i])>.5f) { waypoint=corners[i]; break; }
                }
            }
            Vector3 delta=waypoint-self.pos; delta.y=0;
            if(now>stuckAt) {
                if(Storm.Distance(self.pos,previous)<.8f && Storm.Distance(dest,self.pos)>2) {
                    bypass=now+1; side=-side; nextPath=now; detours++;
                }
                previous=self.pos; stuckAt=now+1.35f;
            }
            if(now<bypass) delta=Vector3.Cross(Vector3.up,delta)*side+delta*.25f;
            if (Physics.Raycast(self.Eye-Vector3.up*.42f,delta,out var obstacle,2.4f,512)) {
                if(self.gun && self.action<=0) {
                    self.transform.rotation=Quaternion.LookRotation(delta);
                    self.Fire(new Ray(self.Eye,obstacle.point-self.Eye));
                }
                delta=Vector3.Cross(Vector3.up,delta)*side;
            }
            return delta.normalized;
        }
        public void Tick(float now)
        {
            if(self.Air) {
                Vector3 delta=self.destination-self.pos; delta.y=0;
                if(delta.sqrMagnitude>.8f) self.transform.rotation=Quaternion.LookRotation(delta);
                self.pitch=18;
                self.Fly(Vector3.ClampMagnitude(delta/4,1)); return;
            }
            self.TickAction();
            if(now>=think) Decide(now);
            var z=game.zone;
            bool danger=z.Outside(self.pos)||((z.moving||z.remaining<17) && Storm.Distance(self.pos,z.target)>z.next*.84f);
            bool sees=target && target.alive && now-lastSight<.31f;
            if(now>roamAt || Storm.Distance(wander,self.pos)<3) {
                Vector2 v=Random.insideUnitCircle*Mathf.Min(92,z.next*.86f);
                wander=z.target+new Vector3(v.x,0,v.y); roamAt=now+Random.Range(7,14);
            }
            Vector3 dest=danger?z.target:now<coverUntil?cover:goal&&(!self.gun||!target)?goal.pos:target?lastSeen:wander;
            bool fight=sees && self.gun && Vector3.Distance(lastSeen,self.Eye)<self.gun.range*.92f;
            Vector3 move=Course(dest,now);
            if(fight && !danger && now>=coverUntil && Vector3.Distance(lastSeen,self.Eye)<(self.gun.model==1?10:21))
                move=Vector3.Cross(Vector3.up,(lastSeen-self.Eye).normalized)*Mathf.Sin(now*1.9f);
            Vector3 look=fight?lastSeen-self.Eye:move;
            self.pitch=fight?-Mathf.Asin(look.normalized.y)*Mathf.Rad2Deg:2;
            look.y=0;
            if(look.sqrMagnitude>.001f) self.transform.rotation=Quaternion.LookRotation(look);
            self.aiming=fight;
            self.Walk(move*(danger?7.2f:fight?3.5f:5),now<bypass && self.Ground);
            if(fight && now>=ready && self.action<=0 && self.rounds>0 && now>=self.fireAt && See(target)) {
                float dist=Vector3.Distance(lastSeen,self.Eye);
                var error=Random.insideUnitSphere*(.46f+dist*.033f)/game.rules.difficulty;
                if (self.Fire(new Ray(self.Eye,lastSeen-self.Eye-Vector3.up*.33f+error))) {
                    shots++;
                    ready=now+Random.Range(.19f,.42f)/game.rules.difficulty;
                }
            }
        }
    }
}
