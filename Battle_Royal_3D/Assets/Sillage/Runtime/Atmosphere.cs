using UnityEngine;
using UnityEngine.Rendering;
namespace Sillage
{
    public sealed partial class SillageGame
    {
        Material cloud, golden, bone, navy;
        Mesh tube;
        T Keep<T>(T resource) where T:UnityEngine.Object {owned.Add(resource);return resource;}
        void PrepareSky()
        {
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.73f,.86f,.96f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.00222f;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.79f,.86f,.98f);
            RenderSettings.ambientEquatorColor=new Color(.63f,.73f,.86f);
            RenderSettings.ambientGroundColor=new Color(.6f,.49f,.41f);
            RenderSettings.skybox=Keep(new Material(Resources.Load<Shader>("Azur")));
            cloud=Keep(new Material(Resources.Load<Shader>("Front")));
            golden=Keep(Palette.Solid(new Color(1,.54f,.055f)));
            bone=Keep(Palette.Solid(new Color(.96f,.9f,.73f)));
            navy=Keep(Palette.Solid(new Color(.065f,.16f,.22f)));
            var ribbon=Keep(Palette.Glass(new Color(.72f,1,1,.62f)));
            foreach(var pos in island.vents) {
                var spiral=Node("Courant ascendant",transform);
                spiral.position=pos;
                fx.rotors.Add(spiral);
                for(int k=0;k<4;k++) {
                    var line=Node("Sillage",spiral).gameObject.AddComponent<LineRenderer>();
                    line.sharedMaterial=ribbon;
                    line.useWorldSpace=false;
                    line.startWidth=.31f; line.endWidth=.028f; line.shadowCastingMode=ShadowCastingMode.Off;
                    line.positionCount=80;
                    for(int i=0;i<80;i++) {
                        float a=i*.19f+k*1.57f;
                        line.SetPosition(i,new Vector3(Mathf.Sin(a)*3.2f,.21f+i*.41f,Mathf.Cos(a)*3.2f));
                    }
                }
            }
        }
        Transform CreateFront(Transform parent)
        {
            if(!tube) {
                const int sides=192;
                var points=new Vector3[(sides+1)*2];
                var triangles=new int[sides*6];
                for(int i=0;i<=sides;i++) {
                    float a=2*i*Mathf.PI/sides;
                    var edge=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    points[2*i]=edge-Vector3.up*15;
                    points[2*i+1]=edge+Vector3.up*180;
                    if(i==sides) break;
                    int j=i*6;
                    triangles[j]=i*2;triangles[j+1]=i*2+1;triangles[j+2]=i*2+2;
                    triangles[j+3]=i*2+2;triangles[j+4]=i*2+1;triangles[j+5]=i*2+3;
                }
                tube=Keep(new Mesh {name="Front électrique",vertices=points,triangles=triangles});
            }
            var boundary=Node("Brume",parent);
            boundary.gameObject.AddComponent<MeshFilter>().sharedMesh=tube;
            var renderer=boundary.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=cloud; renderer.shadowCastingMode=ShadowCastingMode.Off;
            boundary.localScale=new Vector3(zone.radius,1,zone.radius);
            return boundary;
        }
        Transform Platform(Transform parent)
        {
            var deck=Node("Le Pétrel",parent);
            Palette.Box(deck,Vector3.down*.24f,new Vector3(9,.45f,3.8f),navy);
            Palette.Box(deck,Vector3.zero,new Vector3(8.7f,.08f,3.65f),bone);
            for(int i=-1;i<=1;i++) Palette.Box(deck,new Vector3(i*1.3f,.05f,0),new Vector3(.71f,.06f,3.61f),golden);
            for(int i=-1;i<=1;i+=2) {
                var wing=Palette.Box(deck,new Vector3(-1,-.38f,3*i),new Vector3(3,.19f,5.4f),golden);
                wing.transform.localRotation=Quaternion.Euler(0,-18*i,-6);
                Palette.Box(deck,new Vector3(-2,-.4f,i*4.85f),new Vector3(4,.3f,.44f),navy);
                for(int j=-1;j<=1;j+=2) {
                    var motor=Node("Turbine",deck);
                    motors.Add(motor);
                    motor.localPosition=new Vector3(j*1.62f,-.5f,i*4);
                    var pod=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pod.GetComponent<Collider>().enabled=false;
                    pod.GetComponent<Renderer>().sharedMaterial=navy;
                    pod.transform.SetParent(motor,false);
                    pod.transform.localScale=new Vector3(2,.42f,2);
                    for(int k=0;k<4;k++) {
                        var blade=Palette.Box(motor,Vector3.up*.51f,new Vector3(.18f,.09f,2.52f),bone);
                        blade.transform.localRotation=Quaternion.Euler(0,k*45,0);
                    }
                }
            }
            return deck;
        }
    }
}
