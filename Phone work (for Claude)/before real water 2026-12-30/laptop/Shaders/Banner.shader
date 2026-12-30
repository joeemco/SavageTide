// A cloth with a picture on it, that two fans hold. It moves a little in the wind.
Shader "Yeti Race/Banner"
{
    Properties { _Picture ("Picture", 2D) = "white" {} }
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
            TEXTURE2D(_Picture); SAMPLER(sampler_Picture);
            struct Input { float4 position : POSITION; float3 normal : NORMAL; float4 made : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 more : TEXCOORD1; };
            Output Vertex(Input v)
            {
                Output o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                float t = _WaveClock * 4 + v.made.z * 40, middle = sin(v.made.x * 3.14159), wave = sin(t - v.made.x * 8 + v.made.y * 1.5);
                world += v.normal * wave * 0.14 * middle + float3(0, abs(sin(_WaveClock * 2.6 + v.made.z * 30)) * 0.16 - middle * 0.10, 0);
                o.position = TransformWorldToHClip(world);
                o.uv = v.made.xy;
                o.more = float2(0.86 + 0.2 * cos(t - v.made.x * 8 + v.made.y * 1.5) * middle, ComputeFogFactor(o.position.z));
                return o;
            }
            half4 Fragment(Output i) : SV_Target
            {
                half3 colour = SAMPLE_TEXTURE2D(_Picture, sampler_Picture, i.uv).rgb * i.more.x * (_MainLightColor.rgb * 0.45 + SampleSH(float3(0, 0.7, 0)) * 0.9);
                return half4(MixFog(colour, i.more.y), 1);
            }
            ENDHLSL
        }
    }
}
