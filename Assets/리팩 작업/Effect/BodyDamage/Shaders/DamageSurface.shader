Shader "SkySeoul/Effects/Body Damage Surface"
{
    Properties {
        _GoreDamage("Damage",2D)="black"{}
        _Bruise("Bruise",Color)=(.22,.08,.09,1)
        _Wound("Wound",Color)=(.2,.015,.018,1)
        _Destroyed("Destroyed tissue",Color)=(.055,.025,.018,1)
        _UseUv2("UV2",Float)=1
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-1" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_GoreDamage); SAMPLER(sampler_GoreDamage);
            CBUFFER_START(UnityPerMaterial)
            float4 _Bruise,_Wound,_Destroyed; float _UseUv2;
            CBUFFER_END
            struct A { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 uv2:TEXCOORD1; };
            struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; };
            V Vert(A v) { V o; o.position=TransformObjectToHClip(v.vertex.xyz+v.normal*.0015); o.uv=lerp(v.uv,v.uv2,_UseUv2); o.normal=TransformObjectToWorldNormal(v.normal); return o; }
            half4 Frag(V i):SV_Target {
                float damage=SAMPLE_TEXTURE2D(_GoreDamage,sampler_GoreDamage,i.uv).r;
                float noise=frac(sin(dot(floor(i.uv*900),float2(12.9898,78.233)))*43758.5453);
                float3 tint=lerp(_Bruise.rgb,_Wound.rgb,smoothstep(.32,.65,damage));
                tint=lerp(tint,_Destroyed.rgb,smoothstep(.7,.95,damage));
                Light light=GetMainLight(); float lighting=.45+.55*saturate(dot(normalize(i.normal),light.direction));
                return half4(tint*lighting*(.7+noise*.6),smoothstep(.04,.3,damage)*lerp(.55,.94,damage));
            }
            ENDHLSL
        }
    }
}
