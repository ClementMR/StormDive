using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        const float CurrentSeconds=6;
        sealed class Current
        {
            public int id;
            public Transform root;
            public float until, nextSound;
        }
        readonly List<Current> turbines=new();
        public int ActiveTurbines=>turbines.Count;
        Drop pendingTurbine;
        Material turbineGold,turbineAqua;

        void GenerateChests()
        {
            // Le tirage des caisses laisse intacte la séquence des armes.
            var random=new System.Random(seed);
            var positions=island.chests;
            var clear=new List<int>();
            for(int i=1;i<positions.Count;i++)
                if(!Physics.SphereCast(positions[i]+Vector3.up*1.1f,.45f,Vector3.up,out _,32,513))
                    clear.Add(i);
            while(clear.Count>3)clear.RemoveAt(random.Next(clear.Count));
            for(int i=0;i<positions.Count;i++)
                SpawnDrop(positions[i],new Stack(Items.Crate,clear.Contains(i)?2:1));
        }

        public void OpenTurbine(Drop d)
        {
            if(mode!=ScreenMode.Play || !d || !d.Turbine || !CanTake(human,d))return;
            CancelThrow();
            EndGesture();
            human.aiming=false;
            pendingTurbine=d;
            SetMode(ScreenMode.Turbine);
        }

        Stack TurbineReward(int option)=>option==0?
            new Stack(Items.Smoke,Mathf.Min(2,rules.loot.smoke.limit)):new Stack(Items.Shield,2);

        public bool ClaimTurbine(Pilot p,Drop d,int option)
        {
            if(Replica || Finished || !p || !d || !d.Turbine || (uint)option>1 || !CanTake(p,d))return false;
            Stack reward=TurbineReward(option);
            if(p.bag.Full(reward.item) || !drops.Remove(d))return false;
            Unregister(d);
            p.action=0;
            Stack spare=p.bag.Put(reward);
            if(!spare.Empty)Scatter(d.pos,spare);
            if(nearby==d)nearby=null;
            ActivateTurbine(d.netId,d.pos,elapsed+CurrentSeconds);
            d.gameObject.SetActive(false);
            Destroy(d.gameObject);
            LiftAtTurbine(p);
            return true;
        }

        void TurbinePanel()
        {
            var d=pendingTurbine;
            if(!d)return;
            float left=cx-360;
            Box(left,149,720,422,Night);
            Box(left,149,720,4,Gold);
            Label("CAISSE À TURBINE",left+36,176,655,35,Paper);
            Label("Le bruit révèle cette position. Tous les pilotes peuvent s’envoler pendant 6 s.",
                left+36,231,650,16,Ice);
            for(int i=0;i<2;i++) {
                float x=left+36+330*i;
                var reward=TurbineReward(i);
                bool full=human.bag.Full(reward.item);
                int old=human.bag.Find(reward.item);
                string info=human.bag.SwapRequired(reward.item)?
                    "Remplace la case "+(human.bag.selected+1):
                    i==0 && old>=0 && human.bag.slots[old].count+reward.count>rules.loot.smoke.limit?
                    "Excédent laissé au sol":i==0?"Traverser à couvert":"Recharger son bouclier";
                Box(x,281,318,193,Slate);
                ItemIcon(reward.item,x+159,316,i==0?Paper:Ice);
                Center(info,x+4,348,310,16,Paper);
                if(full)Center("Pile complète",x,407,318,17,Dim);
                else if(Button(reward.count+" × "+Items.Name(reward.item,rules.weapons),x+18,395,282,true,56)){
                    if(Replica)Send(Order.Turbine,d.netId,i);
                    else ClaimTurbine(human,d,i);
                    SetMode(ScreenMode.Play);
                    return;
                }
            }
            if(Button(Mobile?"Laisser fermée":"Laisser fermée    /    Échap",cx-159,498,318))SetMode(ScreenMode.Play);
        }

        void TurbineColors()
        {
            if(turbineGold)return;
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            turbineGold=Keep(new Material(shader){color=Gold});
            turbineAqua=Keep(new Material(shader){color=Ice});
        }

        // Les anneaux et le dessin hélicoïdal partagent deux matériaux pour toute la partie.
        static void Coil(Transform root,Material color,float y,float radius,float height,float width)
        {
            int steps=height>0?72:24;
            var line=Node("Spirale",root).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.sharedMaterial=color;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.startWidth=width;line.endWidth=height>0?.006f:width;
            line.positionCount=steps+1;
            for(int i=0;i<=steps;i++){
                float t=i/(float)steps,angle=t*Mathf.PI*(height>0?6:2);
                float r=radius+(height>0?t*2:0);
                line.SetPosition(i,new Vector3(Mathf.Cos(angle)*r,y+t*height,Mathf.Sin(angle)*r));
            }
        }

        void MarkTurbine(Drop d)
        {
            TurbineColors();
            d.name="Caisse à turbine";
            Coil(d.transform,turbineGold,.16f,.86f,0,.065f);
            Coil(d.transform,turbineAqua,.26f,.86f,0,.026f);
            for(int i=0;i<2;i++){
                var vane=Node("Ascendance",d.transform);
                vane.localRotation=Quaternion.Euler(0,90*i,0);
                foreach(int sign in new[]{-1,1})
                    Palette.Box(vane,new Vector3(.13f*sign,1.21f,0),new Vector3(.38f,.085f,.06f),turbineGold)
                        .transform.localRotation=Quaternion.Euler(0,0,-38*sign);
            }
        }

        void ActivateTurbine(int id,Vector3 point,float until)
        {
            TurbineColors();
            var root=Node("Turbine",round);
            root.position=point;
            Coil(root,turbineGold,.09f,3.8f,0,.095f);
            Coil(root,turbineAqua,.12f,1.15f,18,.14f);
            Coil(root,turbineGold,.12f,.7f,12,.08f);
            fx.Play(Cue.Box,point);
            fx.Play(Cue.Wind,point);
            turbines.Add(new Current{id=id,root=root,until=until,nextSound=elapsed+2});
        }

        void TickTurbines()
        {
            for(int i=turbines.Count-1;i>=0;i--){
                var v=turbines[i];
                if(elapsed>=v.until){
                    Destroy(v.root.gameObject);
                    turbines.RemoveAt(i);
                    continue;
                }
                if(elapsed>=v.nextSound){fx.Play(Cue.Wind,v.root.position);v.nextSound=elapsed+2;}
                v.root.localRotation=Quaternion.Euler(0,210*(elapsed-v.until),0);
            }
        }

        void LiftAtTurbine(Pilot p)
        {
            foreach(var v in turbines) {
                var point=v.root.position;
                if(elapsed<v.until && p.pos.y>point.y-.75f && p.pos.y<point.y+18 && Storm.Distance(p.pos,point)<3.8f &&
                    !Physics.Linecast(point+Vector3.up*.35f,p.Eye,513)) {
                    p.Lift();
                    return;
                }
            }
        }

        void WriteTurbines(BinaryWriter w)
        {
            w.Write(turbines.Count);
            foreach(var v in turbines){w.Write(v.id); Wire.Put(w,v.root.position);w.Write(v.until);}
        }
        void ReadTurbines(BinaryReader reader)
        {
            int count=reader.ReadInt32();
            if(count<0 || count>island.chests.Count+1)throw new InvalidDataException();
            for(int i=0;i<count;i++){
                int id=reader.ReadInt32();
                var point=Wire.Point(reader);
                float until=reader.ReadSingle();
                if(until>elapsed && !turbines.Exists(v=>v.id==id))ActivateTurbine(id,point,until);
            }
        }
    }
}
