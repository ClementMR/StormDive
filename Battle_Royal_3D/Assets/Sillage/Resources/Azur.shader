Shader "Sillage/Azur"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
            V vert(float4 p:POSITION)
            {
                V v; v.position=TransformObjectToHClip(p.xyz); v.ray=p.xyz; return v;
            }
            half4 frag(V i):SV_Target
            {
                float3 d=normalize(i.ray);
                float y=saturate(d.y*1.8);
                half3 sky=lerp(half3(.52,.75,.93),half3(.038,.37,.79),sqrt(y));
                float2 p=d.xz/max(.01,d.y);
                p.x+=_Time.y*.045;
                float strand=sin(p.x*1.8+p.y*.8)+sin(p.y*4+sin(p.x*1.6))+.41*sin(9*p.y+sin(5*p.x));
                float cloud=smoothstep(.94,1.85,strand)*smoothstep(.05,.4,d.y);
                sky=lerp(sky,half3(1,.98,.89),cloud*.66);
                float s=saturate(dot(d,normalize(float3(-.42,.51,-.72))));
                return half4(sky+half3(1,.86,.54)*(pow(s,35)*.52+smoothstep(.997,.998,s)),1);
            }
            ENDHLSL
        }
    }
}