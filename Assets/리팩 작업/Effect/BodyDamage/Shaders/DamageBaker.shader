// SkinGore UV-space mask principle, MIT (zulubo / Super Whimsy); see ThirdPartyNotices.
Shader "SkySeoul/Effects/Damage Baker"
{
    SubShader { Pass {
        ZTest Always ZWrite Off Cull Off Blend One One BlendOp Max
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float3 _DamagePosition; float _DamageRadius, _DamageAmount, _UseUv2;
        struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 uv2:TEXCOORD1; };
        struct V { float4 position:SV_POSITION; float3 world:TEXCOORD0; };
        V Vert(A v) {
            V o; float2 uv=lerp(v.uv,v.uv2,_UseUv2); o.position=float4(uv*2-1,0,1);
            #if UNITY_UV_STARTS_AT_TOP
            o.position.y=-o.position.y;
            #endif
            o.world=TransformObjectToWorld(v.vertex.xyz); return o;
        }
        half4 Frag(V i):SV_Target { float d=distance(i.world,_DamagePosition)/max(.001,_DamageRadius); return _DamageAmount*(1-smoothstep(.55,1,d)); }
        ENDHLSL
    } }
}
