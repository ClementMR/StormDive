using UnityEngine;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        readonly Texture2D[,] badges=new Texture2D[3,4];

        // Pictogrammes du casier. Les tracés sont définis sur une grille de 128 × 100.
        void MakeBadges()
        {
            const int w=256,h=200;
            var pixels=new Color32[w*h];
            Color black=new(.04f,.11f,.17f);
            void Polygon(Color color,params int[] v) {
                for(int y=0;y<h;y++) {
                    float low=w,high=0;
                    for(int i=0;i<v.Length;i+=2) {
                        int j=(i+2)%v.Length;
                        int y1=2*v[i+1],y2=2*v[j+1];
                        if((y1>y)==(y2>y)) continue;
                        float x=2*v[i]+2f*(v[j]-v[i])*(y-y1)/(y2-y1);
                        low=Mathf.Min(low,x); high=Mathf.Max(high,x);
                    }
                    for(int x=Mathf.Max(0,(int)low);x<Mathf.Min(w,high);x++) pixels[(h-y-1)*w+x]=color;
                }
            }
            void Line(Color color,int x,int y,int u,int v,int r) {
                Vector2 a=new(x,y),dir=new Vector2(u,v)-a;
                float norm=Mathf.Max(1,dir.sqrMagnitude);
                for(int i=2*Mathf.Max(0,Mathf.Min(x,u)-r);i<2*Mathf.Min(128,Mathf.Max(x,u)+r);i++)
                    for(int j=2*Mathf.Max(0,Mathf.Min(y,v)-r);j<2*Mathf.Min(100,Mathf.Max(y,v)+r);j++) {
                        Vector2 d=new Vector2(i*.5f,j*.5f)-a;
                        d-=dir*Mathf.Clamp01(Vector2.Dot(d,dir)/norm);
                        if(d.sqrMagnitude<r*r) pixels[(h-1-j)*w+i]=color;
                    }
            }
            for(int page=0;page<3;page++) for(int id=0;id<4;id++) {
                System.Array.Clear(pixels,0,pixels.Length);
                var c=swatch[id];
                Color dark=Color.Lerp(black,c,.56f);
                if(page==0) {
                    Polygon(dark,11,95,20,76,45,68,83,68,108,76,117,95);
                    Polygon(c,11,95,20,76,36,72,29,95);
                    Polygon(c,117,95,108,76,92,72,99,95);
                    Polygon(black,36,58,92,58,87,81,64,94,41,81);
                    if(id==3) {
                        Polygon(c,12,16,44,37,35,60);
                        Polygon(c,116,16,84,37,93,60);
                    }
                    Polygon(id==1?dark:Paper,28,43,35,25,50,15,78,15,93,25,100,43,95,63,80,74,48,74,33,63);
                    if(id==2) Polygon(c,49,33,60,8,88,3,69,34);
                    else Polygon(c,57,15,71,15,68,40,60,40);
                    Line(black,32,49,32,55,9);Line(black,96,49,96,55,9);
                    Line(c,31,49,31,55,5);Line(c,97,49,97,55,5);
                    Polygon(black,35,39,93,39,93,57,79,67,49,67,35,57);
                    Polygon(id==2?c:Ice,38,43,79,43,48,53,38,53);
                    Polygon(dark,87,44,87,55,67,63);
                    if(id==1) {
                        Line(c,64,65,64,65,14);Line(black,64,65,64,65,9);
                        Line(Ice,64,65,64,65,4);
                    }
                } else if(page==1) {
                    for(int s=-1;s<=1;s+=2) {
                        int X(int delta)=>64+s*delta;
                        Line(Paper,64,82,X(44),50,1);
                        if(id==0) {
                            Polygon(c,64,19,X(25),22,X(52),36,X(62),64,X(42),52,64,49);
                            Polygon(Paper,X(24),22,X(33),26,X(44),53,X(34),51);
                            Polygon(dark,64,39,X(20),48,64,63);
                        } else if(id==1) {
                            Polygon(c,64,27,X(21),34,X(43),29,X(61),15,X(54),47,X(21),65,64,58);
                            Polygon(dark,X(8),41,X(44),40,X(18),63,64,56);
                            Polygon(Paper,X(9),48,X(27),44,X(22),50);
                        } else if(id==2) {
                            Polygon(c,64,12,X(61),65,X(12),57,64,49);
                            Polygon(Paper,X(13),24,X(24),34,X(26),59,X(17),57);
                            Line(black,X(39),45,X(39),60,10);
                            Line(c,X(39),58,X(39),58,7);
                            Line(Paper,X(39),58,X(39),58,4);
                        } else {
                            Polygon(c,64,45,X(46),14,X(60),18,X(53),36,X(31),45,64,51);
                            Polygon(dark,64,50,X(32),49,X(54),63,X(50),73,X(28),68);
                            Line(Paper,X(6),46,X(51),24,1);
                        }
                    }
                    Line(black,64,38,64,76,5);
                    Line(Paper,56,81,72,81,3);
                } else {
                    void Limb(int x,int y,int a,int b,int z,int q) {
                        Line(Paper,x,y,a,b,4);Line(Paper,a,b,z,q,4);
                    }
                    int mid=id==1?73:64;
                    Line(Paper,64,20,64,20,10);
                    Line(Paper,64,38,mid,60,9);
                    Limb(mid-5,58,53,74,47,91);
                    if(id==1) Limb(77,59,96,65,91,79);
                    else Limb(69,58,74,75,78,91);
                    if(id==0) {
                        Limb(57,38,37,35,32,12);Limb(71,38,82,47,85,63);
                        Line(Ice,21,17,17,24,2);Line(Ice,43,13,45,19,2);
                    } else if(id==1) {
                        Limb(58,38,41,46,26,38);Limb(70,38,89,28,96,12);
                    } else if(id==2) {
                        Limb(56,38,33,23,56,13);Limb(71,38,86,48,70,59);
                    } else {
                        Limb(56,38,43,46,32,23);Limb(71,38,61,51,39,21);
                        Line(Ice,28,14,24,10,2);Line(Ice,36,10,36,5,2);
                    }
                }
                var icon=Keep(new Texture2D(w,h,TextureFormat.RGBA32,true){name=Option(page,id)});
                icon.SetPixels32(pixels); icon.Apply(true,true); badges[page,id]=icon;
            }
        }
    }
}
