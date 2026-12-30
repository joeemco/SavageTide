// Flags that wave in the wind.
Shader "Yeti Race/Flags"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "World.hlsl"
            struct Input { float4 position : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float4 made : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float4 colour : COLOR; float2 more : TEXCOORD0; };
            Output Vertex(Input v)
            {
                Output o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                float t = _WaveClock * 7 + v.made.z * 40, wave = sin(t - v.made.x * 7 + v.made.y * 1.2);
                world += v.normal * wave * 0.16 * v.made.x * v.made.w + float3(0, cos(t * 0.7 - v.made.x * 5) * 0.05 - 0.10 * v.made.x, 0) * v.made.x * v.made.w;
                o.position = TransformWorldToHClip(world);
                o.colour = v.colour;
                o.more = float2(0.78 + 0.32 * cos(t - v.made.x * 7 + v.made.y * 1.2), ComputeFogFactor(o.position.z));
                return o;
            }
            half4 Fragment(Output i) : SV_Target
            {
                half3 colour = i.colour.rgb * i.more.x * (_MainLightColor.rgb * 0.5 + SampleSH(float3(0, 0.7, 0)) * 0.9);
                return half4(MixFog(colour, i.more.y), 1);
            }
            ENDHLSL
        }
    }
}
