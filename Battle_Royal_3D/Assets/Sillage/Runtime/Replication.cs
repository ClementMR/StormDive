using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Sillage
{
    public sealed partial class Pilot
    {
        internal Vector3 goal;
        float heading;
        int confirmedShots,lastWeapon;
        float accumulatedKick;
        internal void WritePilot(BinaryWriter w)
        {
            Wire.Put(w,pos);w.Write(transform.eulerAngles.y);w.Write(pitch);
            w.Write(hp);w.Write(shield);w.Write(kills);
            w.Write((byte)((onboard?1:0)|(diving?2:0)|(gliding?4:0)|(Ground?8:0)|(crouch?16:0)|
                (sliding?32:0)|(aiming?64:0)|(bag.tool?128:0)));
            w.Write((sbyte)(alive && visual?visual.CurrentGesture:-1));
            w.Write(velocity.magnitude);w.Write(vertical);w.Write(boost);
            w.Write(action);w.Write(total);w.Write(confirmedShots);w.Write(lastWeapon);w.Write(accumulatedKick);
            w.Write(recoil);w.Write(land);
            w.Write((byte)bag.selected);w.Write(bag.materials);w.Write(bag.ammo);
            foreach(var item in bag.slots){w.Write(item.item);w.Write(item.count);}
        }
        internal void ReadPilot(BinaryReader r,bool first)
        {
            goal=Wire.Point(r);heading=r.ReadSingle();float look=r.ReadSingle();
            hp=r.ReadSingle();shield=r.ReadSingle();kills=r.ReadInt32();
            byte state=r.ReadByte();int expression=r.ReadSByte();
            onboard=(state&1)!=0;diving=(state&2)!=0;gliding=(state&4)!=0;
            onFloor=(state&8)!=0;crouch=(state&16)!=0;slide=(state&32)!=0?1:0;
            aiming=(state&64)!=0;bag.tool=(state&128)!=0;
            velocity=Vector3.forward*r.ReadSingle();vertical=r.ReadSingle();boost=r.ReadSingle();
            action=r.ReadSingle();total=r.ReadSingle();int shot=r.ReadInt32(),weapon=r.ReadInt32();float kick=r.ReadSingle();
            recoil=r.ReadSingle();land=r.ReadSingle();
            bag.selected=r.ReadByte();bag.materials=r.ReadInt32();bag.ammo=r.ReadInt32();
            if(bag.selected>=5)throw new InvalidDataException();
            for(int i=0;i<5;i++){
                var stack=new Stack(r.ReadInt32(),r.ReadInt32());
                if(stack.item>=weapons.Length || stack.item<Items.Impulse || stack.count<0)throw new InvalidDataException();
                bag.slots[i]=stack;
            }
            if(first || !alive || Vector3.SqrMagnitude(pos-goal)>25) transform.position=goal;
            if(!alive)return;
            body.enabled=!onboard;
            if(game.human!=this || first) {
                pitch=look;
                if(first)transform.rotation=Quaternion.Euler(0,heading,0);
            }
            body.height=crouch?1.12f:1.8f;body.center=Vector3.up*body.height*.5f;
            if(visual.CurrentGesture!=expression)visual.Gesture(expression);
            if(!first && shot!=confirmedShots && (uint)weapon<weapons.Length) {
                game.fx.Play((Cue)weapons[weapon].model,pos);
                if(this==game.human)pitch=Mathf.Max(-68,pitch-Mathf.Clamp(kick-accumulatedKick,0,45));
            }
            confirmedShots=shot;accumulatedKick=kick;
        }
        internal void Interpolate()
        {
            if(!alive)return;
            float k=1-Mathf.Exp(-Time.unscaledDeltaTime*(game.human==this?55:23));
            transform.position=Vector3.Lerp(pos,goal,k);
            if(game.human!=this) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.Euler(0,heading,0),k);
            visual.gameObject.SetActive(!onboard);
            if(!onboard) Pose();
        }
    }

    public sealed partial class Construction
    {
        int lastPanel;
        bool replicated;
        public int RotationSteps=>turns;
        readonly HashSet<int> visible=new();
        internal bool PlaceRemote(Pilot p,int type,int rotation)
        {
            if(type<0 || type>2 || rotation<0 || rotation>3 || !p.Ground)return false;
            if(!ghost)Prepare();
            var old=pilot;var previous=pending;int saved=turns;bool showing=ghost.activeSelf;
            turns=rotation;pilot=p.transform;
            pending=Aim(type,Quaternion.Euler(p.pitch,p.transform.eulerAngles.y,0));
            Check(p.bag.materials);
            bool result=Place(ref p.bag.materials);
            pilot=old;pending=previous;turns=saved;
            ghost.SetActive(showing);
            if(showing && old)Check(old.GetComponent<Pilot>().bag.materials);
            else Valid=false;
            return result;
        }
        internal void WritePanels(BinaryWriter w)
        {
            w.Write(pieces.Count);
            foreach(var item in pieces){
                w.Write(item.netId);w.Write((byte)item.Type);Wire.Put(w,item.Shape.Center);
                w.Write(Vector3.SignedAngle(Vector3.right,item.Shape.Right,Vector3.up));w.Write(item.Health);
            }
        }
        internal void ReadPanels(BinaryReader r)
        {
            replicated=true;
            visible.Clear();
            int count=r.ReadInt32();
            if(count<0 || count>1024)throw new InvalidDataException();
            for(int i=0;i<count;i++){
                int id=r.ReadInt32(),type=r.ReadByte();
                Vector3 center=Wire.Point(r);float yaw=r.ReadSingle(),hp=r.ReadSingle();
                if(type>2)throw new InvalidDataException();
                visible.Add(id);
                var part=pieces.Find(p=>p.netId==id);
                if(!part) {
                    if(!ghost){Prepare();ghost.SetActive(false);}
                    if(!panels[type])panels[type]=Piece.MakeMesh(type,false);
                    part=new GameObject(Names[type]).AddComponent<Piece>();
                    part.transform.SetParent(transform,false);
                    part.Install(new Panel(type,center,Quaternion.Euler(0,yaw,0)),panels[type],solid);
                    part.netId=id;pieces.Add(part);
                }
                part.Damage(Mathf.Max(0,part.Health-hp));
            }
            for(int i=pieces.Count-1;i>=0;i--)if(!visible.Contains(pieces[i].netId))Remove(pieces[i]);
        }
    }

    public sealed partial class SillageGame
    {
        readonly Dictionary<int,Drop> lootIds=new();
        int lastItem;
        bool hasWorld;
        readonly HashSet<int> present=new();
        void Register(Drop d) { if(Replica)return;d.netId=++lastItem;lootIds[d.netId]=d; }
        void Unregister(Drop d)=>lootIds.Remove(d.netId);

        void ResetWorld()
        {
            lastItem=0;lootIds.Clear();hasWorld=sentFinish=false;
            Array.Clear(remote,0,remote.Length);
            nextCommand=0;commandSerial=0;
            preparingThrow=false;
        }

        void Publish()
        {
            if(Now<nextSync && (!Finished || sentFinish))return;
            sentFinish=Finished;
            nextSync=Now+(Finished?.75f:.05f);
            var data=Wire.Frame(Message.World,w=>{
                w.Write(serial);w.Write(elapsed);w.Write(survivors);w.Write(Finished);
                w.Write(wins[0]);w.Write(wins[1]);
                Wire.Put(w,zone.center);Wire.Put(w,zone.target);w.Write(zone.radius);w.Write(zone.next);
                w.Write(zone.phase);w.Write(zone.remaining);w.Write(zone.damage);w.Write(zone.moving);
                foreach(var p in roster)p.WritePilot(w);
                WriteDeaths(w);WriteGrenades(w);WriteTurbines(w);
                builds.WritePanels(w);
                foreach(var tree in island.harvestables)w.Write(tree.activeSelf);
                w.Write(drops.Count);
                foreach(var d in drops) {
                    w.Write(d.netId);w.Write(d.stack.item);w.Write(d.stack.count);Wire.Put(w,d.pos);
                }
            });
            Broadcast(data,!Finished);
        }
        bool sentFinish;
        void ReadWorld(BinaryReader r)
        {
            elapsed=r.ReadSingle();survivors=r.ReadInt32();Finished=r.ReadBoolean();
            wins[0]=r.ReadInt32();wins[1]=r.ReadInt32();
            zone.center=Wire.Point(r);zone.target=Wire.Point(r);zone.radius=r.ReadSingle();zone.next=r.ReadSingle();
            int previous=zone.phase;bool wasMoving=zone.moving;
            zone.phase=r.ReadInt32();zone.remaining=r.ReadSingle();zone.damage=r.ReadSingle();zone.moving=r.ReadBoolean();
            if(hasWorld && (previous!=zone.phase || wasMoving!=zone.moving)){
                fx.Play(Cue.Alarm,human.pos);Notify(zone.moving?"LA BRUME AVANCE":"NOUVEAU REFUGE");
            }
            foreach(var p in roster)p.ReadPilot(r,!hasWorld);
            ReadDeaths(r);ReadGrenades(r);ReadTurbines(r);builds.ReadPanels(r);
            foreach(var tree in island.harvestables){
                bool visible=r.ReadBoolean();if(tree.activeSelf!=visible)tree.SetActive(visible);
            }
            present.Clear();
            int count=r.ReadInt32();
            if(count<0 || count>6000)throw new InvalidDataException();
            for(int i=0;i<count;i++){
                int id=r.ReadInt32(),item=r.ReadInt32(),n=r.ReadInt32();
                var point=Wire.Point(r);present.Add(id);
                if(lootIds.ContainsKey(id))continue;
                if(item>=rules.weapons.Length || item<Items.Impulse)throw new InvalidDataException();
                var d=SpawnDrop(point,new Stack(item,n));d.netId=id;lootIds.Add(id,d);d.transform.position=point;
            }
            for(int i=drops.Count-1;i>=0;i--){
                var d=drops[i];if(present.Contains(d.netId))continue;
                if(nearby==d)nearby=null;
                if(exchange==d)exchange=null;
                Unregister(d);drops.RemoveAt(i);d.gameObject.SetActive(false);Destroy(d.gameObject);
            }
            if(!hasWorld && DuelMode)yaw=human.transform.eulerAngles.y;
            hasWorld=true;UpdateOutcome();
        }
        void AnimateReplica()
        {
            if(!hasWorld)return;
            haze.position=zone.center;haze.localScale=new Vector3(zone.radius,1,zone.radius);
            ship.position=Route(elapsed);ship.gameObject.SetActive(!DuelMode && elapsed<=FlightTime);
            if(ship.gameObject.activeSelf)foreach(var motor in motors)motor.Rotate(0,Time.deltaTime*710,0);
            foreach(var p in roster)p.Interpolate();
            if(!automation && !Finished && human.alive) ReadLocalInput();
        }
    }
}
