using UnityEngine;
using UnityEngine.Rendering;
namespace Sillage
{
    public static class Palette
    {
        public static Material Solid(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c;
            m.SetFloat("_Smoothness", .14f);
            return m;
        }
        public static Material Glass(Color c)
        {
            var template = Resources.Load<Material>("Vitre");
            var m = template ? new Material(template) : Solid(c);
            m.color = c;
            m.SetFloat("_Surface", 1);
            m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite",0);
            m.SetFloat("_Cull",0);
            m.SetShaderPassEnabled("ShadowCaster",false);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }
        public static GameObject Box(Transform root,Vector3 position,Vector3 size,Material mat,bool solid=false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.SetParent(root,false);
            g.transform.localPosition = position;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) { g.GetComponent<Collider>().enabled=false; Object.Destroy(g.GetComponent<Collider>()); }
            return g;
        }
    }
}