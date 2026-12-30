// Water that falls down a rock, or hot lava. The picture slides down all the time. uv2.z = how much it glows.
Shader "Yeti Race/Flow"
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
            struct Input { float4 position : POSITION; float4 colour : COLOR; float4 made : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float3 world : TEXCOORD0; float4 colour : COLOR; float2 more : TEXCOORD1; };
            Output Vertex(Input v) { Output o; o.world = TransformObjectToWorld(v.position.xyz); o.position = TransformWorldToHClip(o.world); o.colour = v.colour; o.more = float2(v.made.z, ComputeFogFactor(o.position.z)); return o; }
            half4 Fragment(Output i) : SV_Target
            {
                float fast = i.more.x > 0.1 ? 0.05 : 0.55;
                float2 p = float2(i.world.x + i.world.z, i.world.y);
                half a = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, float2(p.x / 5, p.y / 17 + _WaveClock * fast)).r, b = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, float2(p.x / 2.1, p.y / 9 + _WaveClock * fast * 1.7)).g;
                half n = saturate((a * 0.6 + b * 0.4 - 0.3) * 2.2);
                half3 colour;
                if (i.more.x > 0.1) colour = lerp(half3(0.10, 0.02, 0.01), lerp(i.colour.rgb, half3(1, 0.85, 0.3), saturate(n * 2 - 1)) * i.more.x * 1.4, smoothstep(0.18, 0.6, n));
                else colour = lerp(i.colour.rgb * half3(0.45, 0.65, 0.75), half3(1, 1, 1), n) * (_MainLightColor.rgb * 0.45 + SampleSH(float3(0, 1, 0)) * 0.8);
                return half4(MixFog(colour, i.more.y), 1);
            }
            ENDHLSL
        }
    }
}
