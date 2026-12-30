// White foam behind a vehicle, splashes, snow and sparks. You can see through it.
Shader "Yeti Race/Foam"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _Cells ("Look like foam on the water", Float) = 0
        _Glow ("Glow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "World.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _Cells, _Glow;
            CBUFFER_END
            struct Input { float4 position : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float fog : TEXCOORD2; };
            Output Vertex(Input v)
            {
                Output o; o.world = TransformObjectToWorld(v.position.xyz); o.position = TransformWorldToHClip(o.world);
                o.colour = v.colour; o.uv = v.uv; o.fog = ComputeFogFactor(o.position.z); return o;
            }
            half4 Fragment(Output i) : SV_Target
            {
                half4 colour = i.colour;
                if (_Cells > 0.5)
                {
                    half a = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 3.1).b, b = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 1.3 + 0.37).b;
                    half c = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 6.0).r;
                    half s = abs(i.uv.x * 2 - 1) + (c - 0.5) * 0.5; // 0 = the middle, 1 = the side, and never a straight line
                    half middle = saturate(1 - s * 2.2) * saturate(1.15 - i.uv.y * 1.3), rim = saturate(1 - abs(s - 0.66) * 4.5) * 0.85;
                    half want = saturate(max(middle, rim)) * colour.a;
                    colour.a = smoothstep(1 - want, 1.3 - want * 0.75, a * 0.6 + b * 0.55) * saturate((1 - s) * 5);
                }
                else colour *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 light = _Glow > 0.01 ? colour.rgb * (1 + _Glow) : colour.rgb * (_MainLightColor.rgb * 0.62 + SampleSH(float3(0, 1, 0)) * 0.95);
                return half4(MixFog(light, i.fog), colour.a);
            }
            ENDHLSL
        }
    }
}
