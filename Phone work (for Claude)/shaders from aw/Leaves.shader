// Leaves of palms and bushes. They move in the wind. uv2: x,y = place in the picture, z = how yellow.
Shader "Yeti Race/Leaves"
{
    Properties { _Leaf ("Picture of a leaf", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "World.hlsl"
            TEXTURE2D(_Leaf); SAMPLER(sampler_Leaf);
            CBUFFER_START(UnityPerMaterial)
                float4 _Leaf_ST;
            CBUFFER_END
            struct Input { float4 position : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float4 leaf : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float3 leaf : TEXCOORD0; float3 normal : TEXCOORD1; float4 colour : COLOR; float fog : TEXCOORD2; };
            Output Vertex(Input v)
            {
                Output o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                world += float3(sin(_WaveClock * 1.7 + world.x * 0.4), sin(_WaveClock * 2.3 + world.z * 0.5) * 0.6, cos(_WaveClock * 1.9 + world.z * 0.3)) * v.leaf.y * v.leaf.w * 0.03;
                o.position = TransformWorldToHClip(world);
                o.leaf = v.leaf.xyz; o.colour = v.colour; o.normal = v.normal;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half4 Fragment(Output i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 picture = SAMPLE_TEXTURE2D(_Leaf, sampler_Leaf, i.leaf.xy);
                clip(picture.a - 0.45);
                float3 normal = normalize(i.normal) * (front ? 1 : -1);
                half3 colour = picture.rgb * i.colour.rgb * lerp(half3(1, 1, 1), half3(1.6, 1.25, 0.6), i.leaf.z * 3);
                half light = saturate(dot(normal, _MainLightPosition.xyz)) + saturate(-dot(normal, _MainLightPosition.xyz)) * 0.55; // the sun also shines through a leaf
                return half4(MixFog(colour * (_MainLightColor.rgb * light + SampleSH(float3(0, 0.8, 0)) * lerp(0.45, 1, i.leaf.y)), i.fog), 1);
            }
            ENDHLSL
        }
    }
}
