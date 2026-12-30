using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        enum Order:byte { Move,Jump,Slide,Use,Fire,Throw,Select,Take,Swap,Drop,Build,Gesture,Cancel,Turbine }
        const int Running=1,Low=2,Aim=4,Held=8;
        sealed class Remote
        {
            public float seen;
            public int sequence,flags;
            public Vector3 move;
            public bool jump,slide,fire,block;
            public Queue<(Order action,int a,int b)> queue=new();
        }
        readonly Remote[] remote=new Remote[8];
        float nextCommand;
        int commandSerial;
        bool preparingThrow;
        void CancelThrow(){preparingThrow=false;AimGrenade(false,default);}
        void HandleGrenade()
        {
            var trigger=combat["Feu"];
            if(combat["Viser"].IsPressed() || !human.Ground){CancelThrow();return;}
            if(trigger.WasPressedThisFrame())preparingThrow=true;
            if(!preparingThrow)return;
            var ray=lens.ViewportPointToRay(new Vector2(.5f,.5f));
            AimGrenade(true,ray);
            if(trigger.WasReleasedThisFrame() || !trigger.IsPressed()){
                CancelThrow();
                if(Replica)Send(Order.Throw);
                else if(!Throw(human,ray))Notify("LANCER IMPOSSIBLE");
            }
        }
        void Send(Order order,int a=0,int b=0)
        {
            if(!Replica || !round || !human.alive || Finished)return;
            var p=human;
            float x=0,z=0;
            int bits=0;
            if(mode==ScreenMode.Play && !automation){
                float Read(string id)=>motion[id].ReadValue<float>();
                x=Read("Droite")-Read("Gauche");z=Read("Avant")-Read("Arriere");
                if(motion["Sprint"].IsPressed())bits|=Running;
                if(motion["Bas"].IsPressed())bits|=Low;
                if(choice<0 && Time.unscaledTime>=ignoreInput){
                    if(combat["Viser"].IsPressed())bits|=Aim;
                    if(combat["Feu"].IsPressed() && !Items.Grenade(p.bag.Hand))bits|=Held;
                }
            }
            server.Send(Wire.Frame(Message.Input,w=>{
                w.Write(serial);w.Write(++commandSerial);w.Write(yaw);w.Write(p.pitch);
                w.Write(x);w.Write(z);w.Write(bits);w.Write((byte)order);w.Write(a);w.Write(b);
            }));
        }
        void ReceiveControls(Peer peer,BinaryReader reader)
        {
            int id=Array.FindIndex(players,a=>a.key==peer.key);
            if(id<=0 || !roster[id].alive)return;
            var p=roster[id];var state=remote[id]??=new Remote();
            int seq=reader.ReadInt32();
            float heading=reader.ReadSingle(),elevation=reader.ReadSingle(),x=reader.ReadSingle(),z=reader.ReadSingle();
            if(seq<=state.sequence || !(Mathf.Abs(heading)<10000000 && Mathf.Abs(elevation)<=81 &&
                Mathf.Abs(x)<=1 && Mathf.Abs(z)<=1))return;
            state.sequence=seq;state.seen=Now;
            p.pitch=Mathf.Clamp(elevation,-68,81);p.transform.rotation=Quaternion.Euler(0,heading,0);
            state.move=p.transform.rotation*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
            state.flags=reader.ReadInt32();
            Order action=(Order)reader.ReadByte();
            int a=reader.ReadInt32(),b=reader.ReadInt32();
            if(action!=Order.Move && state.queue.Count<24)state.queue.Enqueue((action,a,b));
        }
        void ReadLocalInput()
        {
            if(Now>=nextCommand){nextCommand=Now+.025f;Send(Order.Move);}
            if(mode!=ScreenMode.Play)return;
            var p=human;
            if(Time.unscaledTime<ignoreInput)return;
            Vector2 look=motion["Vue"].ReadValue<Vector2>()*sensitivity*(p.aiming?.56f:1);
            yaw+=look.x;
            p.pitch=Mathf.Clamp(p.pitch-look.y,-68,81);
            p.transform.rotation=Quaternion.Euler(0,yaw,0);
            if(motion["Saut"].WasPressedThisFrame())Send(Order.Jump);
            if(p.Air) {if(choice>=0)Choose(-1);nearby=null;return;}
            if(motion["Bas"].WasPressedThisFrame())Send(Order.Slide);
            SelectLoadout(motion["Molette"].ReadValue<float>());
            if(rules.construction) {
                if(motion["Mur"].WasPressedThisFrame())Choose(0);
                if(motion["Sol"].WasPressedThisFrame())Choose(1);
                if(motion["Rampe"].WasPressedThisFrame())Choose(2);
            }
            if(choice>=0) {
                nearby=null;
                if(work["Sortir"].WasPressedThisFrame()){Choose(-1);return;}
                if(work["Pivoter"].WasPressedThisFrame())builds.Rotate();
                builds.Preview(choice,lens,p.transform,p.bag.materials);
                if(work["Poser"].WasPressedThisFrame())Send(Order.Build,choice,builds.RotationSteps);
                return;
            }
            FindNearby(p);
            if(nearby && combat["Prendre"].WasPressedThisFrame()){CollectNearby();return;}
            if(Items.Grenade(p.bag.Hand)) {HandleGrenade();return;}
            if(preparingThrow)CancelThrow();
            if(combat["Recharger"].WasPressedThisFrame() && p.gun)Send(Order.Use);
            if(combat["Feu"].WasPressedThisFrame())Send(Order.Fire);
        }
        // Recreate the shoulder view from the authoritative body, never accept a
        // client-provided muzzle position, hit, item quantity or elapsed time.
        Ray Shoulder(Pilot p)
        {
            var rot=Quaternion.Euler(p.pitch,p.transform.eulerAngles.y,0);
            Vector3 eye=p.pos+Vector3.up*(p.crouch?.98f:1.55f);
            var boom=rot*new Vector3(p.aiming?.61f:.72f,.18f,p.aiming?-1.66f:-3.34f);
            if(Physics.SphereCast(eye,.18f,boom.normalized,out var wall,boom.magnitude,513))
                boom=boom.normalized*Mathf.Max(.08f,wall.distance-.06f);
            return new Ray(eye+boom,rot*Vector3.forward);
        }
        void SimulateInput(Pilot p)
        {
            var s=remote[p.index]??=new Remote();
            if(Now-s.seen>.35f){s.move=Vector3.zero;s.flags=0;}
            bool Flag(int bit)=>(s.flags&bit)!=0;
            if(!Flag(Held))s.block=false;
            var bag=p.bag;
            s.jump=s.slide=s.fire=false;
            if(!p.Air)p.TickAction();
            while(s.queue.Count>0) {
                var (op,a,b)=s.queue.Dequeue();
                if(op==Order.Jump) {
                    if(p.onboard)p.JumpShip();
                    else if(p.Air || !p.Ground)p.ToggleGlider();
                    else s.jump=true;
                    continue;
                }
                if(p.Air)continue;
                if(p.visual.Performing)p.visual.Gesture(-1);
                switch(op) {
                    case Order.Cancel:p.action=0;break;
                    case Order.Slide:s.slide=true;break;
                    case Order.Select:if(a>=-1 && a<5)p.Select(a);break;
                    case Order.Turbine:
                        if(lootIds.TryGetValue(a,out var crate))ClaimTurbine(p,crate,b);
                        break;
                    case Order.Take:
                        if(lootIds.TryGetValue(a,out var drop) && CanTake(p,drop)){
                            if(bag.SwapRequired(drop.stack.item)){
                                if(b<0 || b>=5)break;
                                p.Select(b);
                            }
                            Take(p,drop);
                        }
                        break;
                    case Order.Swap:if((uint)a<5 && (uint)b<5)bag.Swap(a,b);break;
                    case Order.Drop:if((uint)a<5)DropAtFeet(p,a);break;
                    case Order.Use:p.Use();break;
                    case Order.Fire:s.fire=true;break;
                    case Order.Throw:Throw(p,Shoulder(p));break;
                    case Order.Build:
                        if(rules.construction && builds.PlaceRemote(p,a,b))fx.Play(Cue.Build,p.pos);
                        break;
                    case Order.Gesture:if((uint)a<4 && p.Ground && !p.sliding){p.action=0;p.visual.Gesture(a);}break;
                }
            }
            if(p.onboard)return;
            if(p.Air){p.aiming=false;p.Fly(s.move);return;}
            p.aiming=p.gun && Flag(Aim);
            bool sprint=Flag(Running)&&!p.aiming;
            p.Walk(s.move*(sprint?8.7f:p.aiming?3.5f:5.7f),s.jump,Flag(Low),s.slide&&sprint);
            if(!p.alive)return;
            if(p.visual.Performing && (s.move.sqrMagnitude>0||p.aiming||s.jump||Flag(Low)))p.visual.Gesture(-1);
            bool repeat=Flag(Held)&&(bag.tool||p.gun&&p.gun.automatic);
            if(s.block || !s.fire && (!repeat || p.action>0))return;
            if(!p.gun && !bag.tool){p.Use();return;}
            if(p.gun && p.rounds==0){
                if(bag.ammo>0)p.Use();
                else {s.block=true;int next=bag.NextSlot(1,true);if(next>=0)p.Select(next);}
                return;
            }
            p.Fire(Shoulder(p));
        }
    }
}
