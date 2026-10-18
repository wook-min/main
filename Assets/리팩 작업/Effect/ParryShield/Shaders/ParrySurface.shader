Shader "SkySeoul/Effects/Parry Surface"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (.22,.78,1,1)
        _CenterAlpha("Center opacity", Range(0,.2)) = .015
        _Emission("Edge emission", Range(0,5)) = 1.6
        _Intersection("Depth intersection (requires depth texture)", Range(0,1)) = 0
        _Visibility("Visibility", Float) = 1
        _Cracks("Cracks", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _CenterAlpha, _Emission, _Intersection, _Visibility, _Cracks, _Clock;
            float4 _Impacts[5], _ImpactTimes[5];
            CBUFFER_END
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 position:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; };
            V Vert(A v) { V o; o.local=v.vertex.xyz; o.world=TransformObjectToWorld(v.vertex.xyz); o.position=TransformWorldToHClip(o.world); return o; }
            half4 Frag(V i):SV_Target
            {
                float radius=length(i.local.xy);
                float edge=smoothstep(.94,1,radius), wave=0;
                float3 sphereCenter=float3(0,0,-sqrt(1.25));
                for(int n=0;n<5;n++)
                {
                    float age=(_Clock-_ImpactTimes[n].x)/max(.05,_ImpactTimes[n].y);
                    float arc=acos(clamp(dot(normalize(i.local-sphereCenter),normalize(_Impacts[n].xyz-sphereCenter)),-1,1))*1.5;
                    float ring=exp(-pow((arc-age*2.4)*24,2));
                    float flash=exp(-arc*22)*saturate(1-age*5);
                    wave+=(ring+flash)*saturate(1-age)*_ImpactTimes[n].z*_ImpactTimes[n].w;
                }
                float angle=atan2(i.local.y,i.local.x);
                float crack=pow(saturate(1-abs(sin(angle*7+sin(radius*26)*.35))*18),3)*smoothstep(.25,.8,radius)*_Cracks*_Cracks;
                float intersection=0;
                if(_Intersection>.001)
                {
                    float scene=LinearEyeDepth(SampleSceneDepth(i.position.xy/_ScaledScreenParams.xy),_ZBufferParams);
                    float eye=-TransformWorldToView(i.world).z;
                    intersection=(1-saturate(abs(scene-eye)/.08))*_Intersection;
                }
                float strength=saturate(edge*.6+wave*.7+crack*.45+intersection*.4);
                return half4(_Tint.rgb*_Emission, saturate(_CenterAlpha+strength)*_Visibility*_Tint.a);
            }
            ENDHLSL
        }
    }
}
