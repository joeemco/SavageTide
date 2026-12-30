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
            struct Input { float4 position : POSITION; float4 colour : COLOR; float4 uv : TEXCOORD0; }; // uv.z = how old is the drop (0 to 1), uv.w = its own lucky number
            struct Output { float4 position : SV_POSITION; float4 colour : COLOR; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; float fog : TEXCOORD2; };
            Output Vertex(Input v)
            {
                Output o; o.world = TransformObjectToWorld(v.position.xyz); o.position = TransformWorldToHClip(o.world);
                o.colour = v.colour; o.uv = v.uv; o.fog = ComputeFogFactor(o.position.z); return o;
            }
            half4 Fragment(Output i) : SV_Target
            {
                float4 colour = i.colour;
                float3 view = normalize(GetCameraPositionWS() - i.world);
                float through = 0, thick = 1;
                if (_Cells > 0.5)
                {
                    float a = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 3.1).b, b = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 1.3 + 0.37).b;
                    float c = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 6.0).r;
                    float s = abs(i.uv.x * 2 - 1) + (c - 0.5) * 0.5; // 0 = the middle, 1 = the side, and never a straight line
                    float middle = saturate(1 - s * 2.2) * saturate(1.15 - i.uv.y * 1.3), rim = saturate(1 - abs(s - 0.66) * 4.5) * 0.85;
                    float want = saturate(max(middle, rim)) * colour.a;
                    colour.a = smoothstep(1 - want, 1.3 - want * 0.75, a * 0.6 + b * 0.55) * saturate((1 - s) * 5);
                }
                else
                {
                    float4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                    if (_Glow < 0.01 && i.uv.w < 0.9998)
                    {
                        // A cloud of spray is not a round ball. It is torn: thick in the middle, and at the sides you see single drops.
                        float2 own = float2(i.uv.w * 7.31, i.uv.w * 3.77);
                        float a = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.uv.xy * 0.34 + own).r, b = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.uv.xy * 0.95 + own.yx - float2(0, i.uv.z * 0.10)).b;
                        float2 m = (i.uv.xy * 2 - 1) * (0.86 + 0.9 * abs(a - 0.45)) + (float2(b, a) - 0.45) * 0.75; float ball = saturate(1 - dot(m, m));
                        float want = ball * (1.25 - i.uv.z * 0.75);
                        float c = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.uv.xy * 2.3 + own * 1.7).g;
                        thick = smoothstep(0.56, 1.30, want * 0.52 + a * 0.38 + b * 0.36 + c * 0.16);
                        picture = float4(1, 1, 1, thick * (1 - 0.55 * i.uv.z) * smoothstep(0, 0.55, ball) * saturate(5 - 5 * max(abs(i.uv.x * 2 - 1), abs(i.uv.y * 2 - 1))));
                        through = pow(saturate(dot(-view, _SunWay.xyz)), 4); // the sun behind it makes it shine
                    }
                    colour *= picture;
                }
                float3 sun = _MainLightColor.rgb, sky = SampleSH(float3(0, 1, 0));
                float3 light = _Glow > 0.01 ? colour.rgb * (1 + _Glow) : colour.rgb * (sun * lerp(0.60, 0.44, thick) + sky * 0.80 + sun * through * (1.15 - thick * 0.7));
                return float4(Haze(light, i.fog, i.world), colour.a);
            }
            ENDHLSL
        }
    }
}
