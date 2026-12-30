Shader "Sillage/Mistral"
{
    Properties
    {
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("Depth", Float) = 1
        [HideInInspector] _BaseMap("White", 2D) = "white" {}
        [HideInInspector] _BaseColor("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Mistral"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.clip.z);
                o.color = v.color;
                return o;
            }

            // Low-frequency facets on the water, with bright whitecaps near shore.
            half3 Sea(float2 p, float2 uv, half3 baseColor)
            {
                float t = _Time.y;
                float2 r = p * float2(.51,1.42);
                float ripple = sin(r.x + sin(r.y*.7 + t*.58) - t*.43)
                             + sin(r.y - r.x*.37 + sin(r.x*.51) + t*1.25)
                             + .46*sin(r.y*2.85 - t*.96 + r.x*.91);
                half glint = smoothstep(2.04,2.24,ripple);
                float dist = abs(uv.x - sin(t * .81 + p.x*.38 + p.y*.51)*.65 + ripple*.37);
                half foam = 1.0 - smoothstep(.51,1.2,dist);
                half3 c = baseColor * (.98 + .064*ripple);
                return lerp(c, half3(.80,.98,1), saturate(foam*.79 + glint*.64));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float4 shadowCoord = TransformWorldToShadowCoord(i.world);
                Light sun = GetMainLight(shadowCoord);
                half3 n = normalize(i.normal);
                half3 tint = i.color.rgb;
                if(i.color.a < .05)
                    tint = Sea(i.world.xz, i.uv, tint);
                half3 skylight = lerp(half3(.24,.18,.16), half3(.53,.63,.78), n.y*.5+.5);
                half3 direct = half3(.94,.83,.66) * saturate(dot(n,sun.direction)) * sun.shadowAttenuation;
                half3 c = tint * (skylight + direct);
                return half4(MixFog(c, i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
