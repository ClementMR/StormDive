using UnityEngine;

namespace Sillage
{
    // The diorama uses the main camera. Its objects have no physics or pilot logic.
    public sealed partial class SillageGame
    {
        static readonly string[] suits={"Safran","Abysses","Braise","Boréale"};
        static readonly string[] wings={"Alizé","Manta","Fulgur","Aurore"};
        static readonly string[] gestures={"Salut","Pas du Levant","Capitaine","Ovation"};
        static readonly string[] categories={"TENUES","PLANEURS","EMOTES"};
        static readonly string[] saveKeys={"sillage.skin","sillage.glider","sillage.emote"};
        static readonly Color[] swatch={
            new(1,.66f,.15f),new(.12f,.8f,.71f),new(1,.32f,.35f),new(.72f,.55f,1)
        };
        int skin,glider,emote,category,preview,weaponIndex;
        Transform showcase,podium,fill;
        PilotVisual mannequin;
        Transform[] samples;
        float turn;
        bool dragging;
        int Equipped(int page)=>page==0?skin:page==1?glider:emote;
        static string Option(int page,int id)=>(page==0?suits:page==1?wings:gestures)[id];

        void CreateShowcase()
        {
            int Read(int i)=>Mathf.Clamp(ProfileMigration.Int(saveKeys[i],0),0,3);
            skin=Read(0);glider=Read(1);emote=Read(2);
            showcase=Node("Salon",transform);
            mannequin=Node("Mannequin",showcase).gameObject.AddComponent<PilotVisual>();
            mannequin.Setup(0);
            mannequin.Dress(skin,glider);
            samples=new Transform[rules.weapons.Length];
            for(int i=0;i<samples.Length;i++) {
                var item=PilotVisual.Prop(rules.weapons[i].model);
                var part=item.GetComponentInChildren<MeshFilter>();
                samples[i]=item.transform;
                samples[i].SetParent(showcase,false);
                part.transform.localPosition=-part.sharedMesh.bounds.center;
                samples[i].localScale=Vector3.one*(2.22f/part.sharedMesh.bounds.size.z);
            }
            podium=Node("Plateforme d'envol",showcase);
            var unlit=Resources.Load<Material>("Unlit");
            var strip=Keep(new Material(unlit){ color=new Color(.27f,.92f,1) });
            var accent=Keep(new Material(unlit){ color=new Color(1,.68f,.09f) });
            var enamel=Keep(Palette.Solid(new Color(.19f,.32f,.4f)));
            void Disc(float radius,float top,float bottom,Material material) {
                var mesh=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                var collider=mesh.GetComponent<Collider>();
                collider.enabled=false; Destroy(collider);
                mesh.transform.SetParent(podium,false);
                mesh.transform.localPosition=Vector3.up*((top+bottom)*.5f);
                mesh.transform.localScale=new Vector3(radius*2,(top-bottom)*.5f,radius*2);
                mesh.GetComponent<Renderer>().sharedMaterial=material;
            }
            Disc(.72f,-.11f,-.14f,navy);
            Disc(.745f,-.09f,-.11f,strip);
            Disc(.76f,-.035f,-.09f,navy);
            Disc(.744f,-.031f,-.035f,accent);
            Disc(.71f,-.024f,-.031f,navy);
            Disc(.62f,-.018f,-.024f,strip);
            Disc(.603f,-.013f,-.018f,enamel);
            Disc(.51f,-.009f,-.013f,navy);
            for(int i=0;i<24;i++) {
                var angle=Quaternion.Euler(0,15*i,0);
                var mark=Palette.Box(podium,angle*Vector3.forward*.665f-Vector3.up*.02f,
                    new Vector3(i%6==0?.096f:.016f,.01f,.048f),i%6==0?accent:bone);
                mark.transform.localRotation=angle;
            }
            fill=Node("Éclairage de présentation",showcase);
            var light=fill.gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=new Color(.92f,.97f,1);
            light.range=5;
            light.intensity=4.2f;
            PrepareHorizon();
            MakeBadges();
        }

        internal void EnterSalon(ScreenMode page)
        {
            SetMode(page);
            turn=0; dragging=false;
            mannequin.Gesture(-1);
            if(page==ScreenMode.Locker) Inspect(category,Equipped(category));
            else mannequin.Dress(skin,glider);
        }

        internal void Inspect(int page,int id)
        {
            if(category!=page) turn=0;
            category=page;
            preview=id;
            mannequin.Dress(page==0?id:skin,page==1?id:glider);
            mannequin.Gesture(page==2?id:-1);
        }

        void Equip()
        {
            if(category==0) skin=preview;
            else if(category==1) glider=preview;
            else emote=preview;
            PlayerPrefs.SetInt(saveKeys[category],preview);
            PlayerPrefs.Save();
            fx.Play(Cue.Ping,lens.transform.position);
        }

        void UpdateShowcase()
        {
            bool guns=mode==ScreenMode.Arsenal;
            bool wing=mode==ScreenMode.Locker && category==1;
            bool dancing=mode==ScreenMode.Locker && category==2;
            bool cliff=mode!=ScreenMode.Locker && !guns;
            if(dancing && !mannequin.Performing) mannequin.Gesture(preview);
            mannequin.gameObject.SetActive(!guns);
            podium.gameObject.SetActive(!guns && !wing && !cliff);
            cape.gameObject.SetActive(cliff);
            for(int i=0;i<samples.Length;i++) samples[i].gameObject.SetActive(guns && i==weaponIndex);
            float t=reducedMotion?0:Time.unscaledTime;
            // Keep the staging inside the safe area of both 16:9 and taller windows.
            float aspect=Mathf.Min(1,lens.aspect*9/16);
            float depth=(wing?8.65f:guns?4.7f:cliff?4.28f:3.96f)/aspect;
            float x=wing?.661f:cliff?.695f:.697f;
            var center=lens.ViewportToWorldPoint(new Vector3(x,.511f,depth));
            var face=Quaternion.LookRotation(Vector3.ProjectOnPlane(lens.transform.position-center,Vector3.up));
            fill.position=center+face*new Vector3(1.05f,1.34f,1.78f);
            if(guns) {
                samples[weaponIndex].SetPositionAndRotation(center+Vector3.up*(.03f*Mathf.Sin(2*t)),
                    face*Quaternion.Euler(-9,turn-77+Mathf.Sin(t*.6f)*12,-6));
                return;
            }
            var basePos=center-Vector3.up*(wing?1.39f:.91f);
            podium.SetPositionAndRotation(basePos,face*Quaternion.Euler(0,t*3,0));
            if(cliff) {
                cape.SetPositionAndRotation(basePos,face);
                Billow(t);
            }
            mannequin.transform.SetPositionAndRotation(basePos,face*Quaternion.Euler(
                wing?15:0,turn+(wing?9:-15)+Mathf.Sin(t*.84f)*4,0));
            mannequin.Pose(0,!wing,false,false,false,wing,false,0,-1,0,0,0);
        }

        void EndGesture()
        {
            if(Replica && human.visual.Performing)Send(Order.Gesture,-1);
            if(human.visual.Performing) human.visual.Gesture(-1);
        }
        void PlayGesture(int id)
        {
            if(!human.alive || !human.Ground || human.sliding) return;
            Choose(-1);
            if(Replica)Send(Order.Gesture,id);
            human.visual.Gesture(id);
        }
    }
}
