using UnityEngine;
namespace Sillage
{
    public sealed partial class Pilot : MonoBehaviour
    {
        public CharacterController body;
        public float hp=100, shield, pitch, fireAt, vertical, recoil, land, noiseUntil;
        public int kills, index;
        public bool alive => hp>0;
        public Vector3 Eye => transform.position+Vector3.up*(body.height-.22f);
        public Vector3 Muzzle => visual.Muzzle;
        public readonly Bag bag=new();
        public Weapon gun => bag.Hand<0 ? null : weapons[bag.Hand];
        public int rounds => bag.slots[bag.selected].count;
        public Vector3 pos => transform.position;
        public bool onboard, gliding, diving, crouch, aiming;
        public bool Air => onboard||gliding||diving;
        public bool Ground => !Air && (body.isGrounded||onFloor);
        public bool sliding => slide>0;
        public float action, total;
        public PilotVisual visual;
        public float progress => action>0?1-action/total:0;
        public SillageGame game;
        public Brain brain;
        public Vector3 destination;
        public float leaveAt;
        Weapon[] weapons;
        bool onFloor;
        float slide, footstep, ventLock, boost;
        Vector3 coast, velocity;
        Vector3 launch, impulseOrigin;
        Pilot pusher;
        float impulseAge, peak;
        bool falling;
        public Pilot lastAttacker;
        public void Setup(Vector3 point, Weapon weapon, bool human)
        {
            weapons=new[]{weapon};
            bag.Put(new Stack(0,weapon.capacity));
            Spawn(point,human?0:1);
        }

        public void Join(SillageGame match,int number,Vector3 point)
        {
            game=match; weapons=game.rules.weapons;
            bag.Configure(match.rules.loot);
            onboard=true;
            Spawn(point,number);
            if (index>=match.humans && !match.Replica) brain=new Brain(this,match);
            body.enabled=false;
            visual.gameObject.SetActive(false);
        }

        void Spawn(Vector3 point,int number)
        {
            index=number;
            transform.position=point;
            gameObject.layer=8;
            body=GetComponent<CharacterController>();
            if(!body) body=gameObject.AddComponent<CharacterController>();
            body.height=1.8f; body.radius=.34f; body.center=Vector3.up*.9f;
            body.skinWidth=.035f; body.stepOffset=.35f; body.slopeLimit=50; body.minMoveDistance=0;
            visual=new GameObject("Combinaison").AddComponent<PilotVisual>();
            visual.transform.SetParent(transform,false);
            visual.Setup(number);
            Pose();
        }
        public void Pose()
        {
            if(!alive || !visual) return;
            float dt=Time.deltaTime;
            land=Mathf.MoveTowards(land,0,dt*4);
            recoil=Mathf.MoveTowards(recoil,0,dt*7);
            visual.Pose(velocity.magnitude,Ground,crouch,sliding,aiming,gliding,diving,pitch,
                Items.Model(bag.Hand,weapons),recoil,progress,land);
        }
        public void JumpShip()
        {
            if(!onboard) return;
            onboard=false; diving=true;
            visual.gameObject.SetActive(true);
            transform.position+=Vector3.down*2;
            body.enabled=true;
            vertical=-8;
        }
        // Le même seuil protège les toits, le relief, les constructions et la mer.
        public const float SafeHeight = 24;
        public bool NearGround => pos.y<=SafeHeight ||
            Physics.Raycast(pos+Vector3.up*.1f,Vector3.down,SafeHeight+.1f,513);
        public bool CanFold => gliding && boost<=0 && !NearGround;

        void StandForFlight()
        {
            if(!crouch || Physics.CheckCapsule(pos+Vector3.up*.8f,pos+Vector3.up*1.46f,.335f,513)) return;
            crouch=false;
            body.height=1.8f;
            body.center=Vector3.up*.9f;
        }

        public bool ToggleGlider()
        {
            if (!alive || onboard) return false;
            if (diving || (!gliding && !Ground && body.enabled)) {
                if(visual.Performing) visual.Gesture(-1);
                aiming=false;
                StandForFlight();
                action=slide=0;
                EndFall();
                gliding=true;
                diving=false;
                game.fx.Play(Cue.Wind,pos);
                return true;
            }
            if (!CanFold) return false;
            gliding=false;
            diving=true;
            return true;
        }
        public void Fly(Vector3 direction)
        {
            if(!alive) return;
            EndFall();
            float dt=Time.deltaTime;
            if (diving && NearGround) ToggleGlider();
            boost-=dt;
            vertical=Mathf.MoveTowards(vertical,boost>0?20:gliding?-4.3f:-29,dt*(boost>0?82:36));
            velocity=Vector3.MoveTowards(velocity,direction*(gliding?14:22),dt*44);
            var flags=body.Move((velocity+Vector3.up*vertical)*dt);
            if ((flags&CollisionFlags.Below)!=0 && vertical<=0) {
                land=1; diving=gliding=false; vertical=-2; onFloor=true;
                game.fx.Play(Cue.Step,pos);
            }
        }
        public void Lift()
        {
            if(Time.time<ventLock || onboard) return;
            ventLock=Time.time+5; noiseUntil=Time.time+4;
            EndFall();
            visual.Gesture(-1);
            gliding=true; diving=aiming=false;
            boost=1.85f; vertical=15; action=slide=0;
            StandForFlight();
            game.fx.Play(Cue.Wind,pos);
        }
        // Une seule impulsion peut provoquer la première réception qui suit.
        // Le déploiement d'une voile et les ascendants annulent ce lien.
        public const float ImpulseCreditSeconds = 6;
        public static float FallDamage(float distance) => Mathf.Max(0, distance - 6) * 10;

        internal void EndFall()
        {
            launch=Vector3.zero;
            pusher=null;
            falling=false;
            impulseAge=0;
        }
        public void Impulse(Pilot source,Vector3 velocity,Vector3 origin)
        {
            if(!alive || onboard || (game && game.Replica) || velocity.sqrMagnitude < .01f) return;
            if(visual && visual.Performing) visual.Gesture(-1);
            aiming=gliding=diving=onFloor=false;
            slide=action=boost=0;
            impulseOrigin=origin;
            pusher=source;
            impulseAge=0;
            launch=Vector3.ProjectOnPlane(velocity,Vector3.up);
            vertical=Mathf.Max(vertical,velocity.y);
            peak=falling?Mathf.Max(peak,pos.y):pos.y;
            falling=true;
        }

        public void Walk(Vector3 motion,bool jump,bool low=false,bool startSlide=false)
        {
            if (!alive || !body.enabled) return;
            float dt=Time.deltaTime;
            if(!falling) peak=pos.y;
            if(pusher && (impulseAge+=dt)>ImpulseCreditSeconds) pusher=null;
            if (Ground && vertical<=0) {
                if (startSlide && motion.sqrMagnitude>20 && !sliding) {
                    slide=.62f; coast=motion.normalized;
                }
                vertical=jump?7.2f:-3;
                if(jump) slide=0;
            }
            slide-=dt;
            crouch=low||sliding||(crouch&&Physics.CheckCapsule(pos+Vector3.up*.8f,pos+Vector3.up*1.46f,.335f,513));
            body.height=crouch?1.12f:1.8f; body.center=Vector3.up*body.height*.5f;
            if(sliding) motion=coast*(7+slide*9);
            else if(crouch) motion=Vector3.ClampMagnitude(motion,3);
            velocity=Vector3.MoveTowards(velocity,motion,dt*(Ground?58:21));
            vertical-=20*dt;
            var flags=body.Move((velocity+launch+Vector3.up*vertical)*dt);
            onFloor=(flags&CollisionFlags.Below)!=0;
            if((flags&CollisionFlags.Above)!=0) vertical=Mathf.Min(vertical,0);
            if((flags&CollisionFlags.Sides)!=0) launch=Vector3.zero;
            else launch=Vector3.MoveTowards(launch,Vector3.zero,dt*4);
            if(!onFloor) {
                peak=Mathf.Max(peak,pos.y);
                falling=true;
            } else if(falling) {
                float drop=peak-pos.y;
                var source=pusher;
                EndFall();
                if(drop>6 && pos.y>.15f)
                    Hurt(FallDamage(drop),source,true,source?Cause.Impulse:Cause.Fall,
                         origin:source?impulseOrigin:pos,fallHeight:drop);
                if(!alive) return;
            }
            if (onFloor && vertical<-6) {land=1;vertical=-3;}
            if (game && onFloor && velocity.sqrMagnitude>3 && Time.time>footstep) {
                footstep=Time.time+Mathf.Clamp(2.2f/velocity.magnitude,.24f,.5f);
                game.fx.Play(Cue.Step,pos);
            }
        }
        public void Select(int slot)
        {
            if (visual && visual.Performing) visual.Gesture(-1);
            action=0; bag.tool=slot<0;
            if (slot>=0) bag.selected=(slot+5)%5;
        }
        public void Use()
        {
            if (!alive || !Ground || action>0) return;
            if (gun) {
                if(bag.ammo>0 && rounds<gun.capacity) action=total=gun.reload;
            }
            else if(bag.Hand==Items.Heal && hp<100) action=total=game.rules.loot.bandageSeconds;
            else if(bag.Hand==Items.Shield && shield<100) action=total=game.rules.loot.shieldSeconds;
            if(action>0 && game) game.fx.Play(Cue.Load,pos);
        }

        public void TickAction()
        {
            if(action<=0 || (action-=Time.deltaTime)>0) return;
            action=0;
            ref var item=ref bag.slots[bag.selected];
            if(gun) {
                int n=Mathf.Min(gun.capacity-item.count,bag.ammo);
                item.count+=n; bag.ammo-=n;
            } else {
                if(item.item==Items.Heal) hp=Mathf.Min(100,hp+game.rules.loot.heal);
                if(item.item==Items.Shield) shield=Mathf.Min(100,shield+game.rules.loot.charge);
                if(--item.count<=0) item=new Stack(Items.Empty,0);
            }
        }

        public void Hurt(float amount,Pilot source,bool direct=false,Cause cause=Cause.Shot,
            int weapon=-1,bool head=false,Vector3? origin=null,float fallHeight=0)
        {
            if (!alive || !(amount>0) || (game && game.Replica)) return;
            if (visual && visual.Performing) visual.Gesture(-1);
            if (cause==Cause.Storm || cause==Cause.Sea || cause==Cause.Fall || cause==Cause.Disconnect)
                source=null;
            if(cause==Cause.Shot && !source) cause=Cause.Unknown;
            if(cause==Cause.Shot && weapon<0 && source) weapon=source.bag.Hand;
            float absorbed=direct?0:Mathf.Min(shield,amount);
            float loss=Mathf.Min(hp,amount-absorbed);
            shield-=absorbed; hp-=loss;
            Vector3 from=origin??(source?source.pos:pos);
            if(source && source!=this) {
                lastAttacker=source;
                if (game && game.human==this) game.Warn(from);
            }
            if(game) game.RecordImpact(this,source,loss+absorbed,absorbed>0 && shield<=0,
                cause,weapon,head,from,fallHeight);
            if (!alive) {
                if (source && source!=this) source.kills++;
                if (game) game.Eliminated(this,source);
                else gameObject.SetActive(false);
            }
        }

        // First acquire what the lens sees, then trace from the shoulder to the barrel and beyond.
        public bool Fire(Ray view)
        {
            if (!alive || (game && !Ground) || Time.time<fireAt) return false;
            if(bag.tool) {
                fireAt=Time.time+.47f; recoil=1;
                if(Physics.Raycast(view,out var swing,9,769) && Vector3.Distance(swing.point,Eye)<3.15f)
                    game.Impact(this,swing,36,true);
                return true;
            }
            var w=gun;
            if(!w || rounds<=0) return false;
            action=0;
            fireAt=Time.time+w.interval;
            confirmedShots++;
            lastWeapon=bag.Hand;
            accumulatedKick+=w.kick*(aiming?.65f:1);
            bag.slots[bag.selected].count--;
            recoil=1; noiseUntil=Time.time+1.6f;
            Vector3 end=view.GetPoint(w.range);
            if (Physics.Raycast(view,out var aim,w.range,769) && aim.collider!=body) end=aim.point;
            var muzzle=Muzzle;
            if(game) game.fx.Play((Cue)w.model,muzzle);
            bool blocked=Physics.Linecast(Eye,muzzle,out var near,513);
            for (int i=0;i<w.pellets;i++) {
                Vector3 dir=(end-muzzle).normalized;
                var drift=Random.insideUnitCircle*w.spread*(aiming?.45f:1)*Mathf.Deg2Rad;
                if (game) dir=(dir+transform.right*drift.x+Vector3.up*drift.y).normalized;
                RaycastHit hit=near;
                bool contact=blocked || Physics.Raycast(muzzle,dir,out hit,w.range,769);
                if (game && i<3) game.fx.Trace(blocked?Eye:muzzle,contact?hit.point:muzzle+dir*w.range,contact);
                if(!contact) continue;
                var other=hit.collider.GetComponent<Pilot>();
                if (other && other!=this) {
                    bool head=hit.point.y>other.pos.y+other.body.height-.34f;
                    other.Hurt(w.damage*(head?1.75f:1),this,false,Cause.Shot,bag.Hand,head,muzzle);
                    if (game && game.human==this) game.Confirm(head);
                } else if(game) game.Impact(this,hit,w.damage,false);
            }
            return true;
        }
    }
}
