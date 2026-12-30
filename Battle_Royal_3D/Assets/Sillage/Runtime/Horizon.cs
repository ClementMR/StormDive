using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sillage
{
    // Éléments du menu uniquement. Ils ne participent ni aux collisions ni au NavMesh.
    public sealed partial class SillageGame
    {
        Transform cape;
        Mesh windSail;
        Vector3[] fabricPoints;
        const int Panels=18;

        void OrbitV2()
        {
            float t=reducedMotion?0:Time.unscaledTime;
            lens.transform.position=new Vector3(-172+3.2f*Mathf.Sin(t*.081f),54+1.6f*Mathf.Sin(t*.13f),156);
            lens.transform.LookAt(new Vector3(-129,38,86));
            lens.fieldOfView=46;
        }

        void PrepareHorizon()
        {
            var rock=Keep(new Material(Resources.Load<Shader>("Scenery/Mistral")));
            cape=Node("Cap du Levant",showcase);
            void Show(Transform parent,Mesh mesh,Material mat,bool shade=true)
            {
                var obj=Node(mesh.name,parent).gameObject;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var visual=obj.AddComponent<MeshRenderer>();
                visual.sharedMaterial=mat;
                if(!shade) visual.shadowCastingMode=ShadowCastingMode.Off;
            }

            // Falaise calcaire, arêtes franches sur les strates et petites touffes de graminées.
            var geo=new List<Vector3>();
            var paint=new List<Color32>();
            var indices=new List<int>();
            Color Sand(byte r,byte g,byte b)=>((Color)new Color32(r,g,b,255)).linear;
            void Face(Vector3 a,Vector3 b,Vector3 c,Color color)
            {
                int i=geo.Count;
                geo.Add(a);geo.Add(b);geo.Add(c);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                paint.Add(color);paint.Add(color);paint.Add(color);
            }
            const int count=17;
            Vector3 Ledge(int index,int layer)
            {
                float a=2*Mathf.PI*index/count;
                float r=(1+.09f*Mathf.Cos(5*a)+.05f*Mathf.Sin(3*a))*
                         (layer==0?1:layer==1?1.12f:1.55f);
                float y=layer==0?-.014f:layer==1?-.22f-.13f*Mathf.Cos(4*a):-2.2f;
                return new Vector3(1.46f*r*Mathf.Sin(a)-.39f,y,r*Mathf.Cos(a)+.21f);
            }
            for(int j=0;j<count;j++) {
                Face(Vector3.down*.014f,Ledge(j,0),Ledge(j+1,0),Sand(232,208,161));
                for(int layer=0;layer<2;layer++) {
                    var a=Ledge(j,layer);var b=Ledge(j+1,layer);
                    var c=Ledge(j,layer+1);var d=Ledge(j+1,layer+1);
                    Color tone=layer==0?Sand(222,185,134):Sand(172,134,105);
                    Face(a,c,b,tone);
                    Face(c,d,b,tone*.94f);
                }
            }
            for(int j=0;j<96;j++)
            {
                float x=(j%3==0?.73f:-1.17f)+.161f*Mathf.Cos(1.06f*j);
                float z=.056f+.39f*Mathf.Sin(2.27f*j);
                var a=new Vector3(x,-.018f,z);
                var b=a+new Vector3(.018f,0,.026f);
                var c=a+new Vector3(.09f,.17f+.078f*Mathf.Cos(j*5),.09f*Mathf.Sin(j));
                var green=j%2==0?Sand(108,158,78):Sand(195,182,91);
                Face(a,b,c,green);Face(b,a,c,green);
            }
            var cliff=Keep(new Mesh { name="Calcaire",vertices=geo.ToArray(),colors32=paint.ToArray(),triangles=indices.ToArray() });
            cliff.RecalculateNormals();
            Show(cape,cliff,rock);

            // La voile de balisage est tendue entre le mât et le bord du cap.
            Palette.Box(cape,new Vector3(-1.27f,.953f,-.21f),new Vector3(.029f,1.951f,.029f),navy);
            Palette.Box(cape,new Vector3(-1.27f,1.91f,-.21f),new Vector3(.055f,.11f,.055f),golden);
            windSail=Keep(new Mesh { name="Voile du cap" });
            windSail.MarkDynamic();
            fabricPoints=new Vector3[2*(Panels+1)];
            var dye=new Color32[fabricPoints.Length];
            indices.Clear();
            for(int i=0;i<=Panels;i++) {
                int k=i*2;
                dye[k]=dye[k+1]=i==6 || i==7?Sand(255,244,218):
                    i>=14?Sand(48,190,195):Sand(255,176,39);
                if(i==Panels) continue;
                indices.AddRange(new[]{k,k+1,k+3,k,k+3,k+2,k+3,k+1,k,k+2,k+3,k});
            }
            windSail.vertices=fabricPoints;
            windSail.colors32=dye;
            windSail.triangles=indices.ToArray();
            var normals=new Vector3[fabricPoints.Length];
            for(int i=0;i<normals.Length;i++) normals[i]=new Vector3(0,.66f,.75f);
            windSail.normals=normals;
            Billow(0);
            Show(cape,windSail,rock,false);

            // L'arc de brume utilise le même matériau animé que le front de la manche.
            geo.Clear();indices.Clear();
            for(int i=0;i<=72;i++) {
                float a=-Mathf.PI+i*Mathf.PI/36;
                var p=new Vector3(226*Mathf.Sin(a),-3,226*Mathf.Cos(a));
                geo.Add(p); geo.Add(p+Vector3.up*125);
                int k=i*2;
                if(i!=72) indices.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
            }
            var horizon=Keep(new Mesh { name="Front au large",vertices=geo.ToArray(),triangles=indices.ToArray() });
            Show(showcase,horizon,cloud,false);
        }

        void Billow(float time)
        {
            for(int i=0;i<=Panels;i++) {
                float u=i/(float)Panels;
                var corner=new Vector3(-1.27f+.548f*u,1.837f-.18f*u+.04f*u*Mathf.Sin(time*1.6f-u*6),
                    -.21f-.224f*u+.058f*u*Mathf.Sin(time*2.7f-u*7));
                fabricPoints[i*2]=corner;
                fabricPoints[i*2+1]=corner-Vector3.up*Mathf.Lerp(.571f,.008f,u);
            }
            windSail.vertices=fabricPoints;
            windSail.RecalculateBounds();
        }
    }
}
