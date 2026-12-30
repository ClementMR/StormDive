Shader "Sillage/Front"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
            V vert(float4 p:POSITION) {
                V o;o.world=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.world);return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 p=i.world;
                float t=_Time.y;
                float veil=sin(p.y*.82+t*2+sin(p.z*.27+t)+cos(p.x*.2));
                float pulse=pow(saturate(veil),24);
                float wind=sin(p.x*.6-p.z*.44+sin(p.y*.3-t)*.81+t)*.06;
                half3 c=lerp(half3(.23,.095,.85),half3(.42,.91,1),pulse);
                return half4(c,(.26+wind+pulse*.41)*(1-smoothstep(20,85,p.y)));
            }
            ENDHLSL
        }
    }
}