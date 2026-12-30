// The water. The big waves move the mesh, the little ripples are only painted.
// Colour of a point = colour of the water. uv2.x = how rough, uv2.y = foam at the side.
Shader "Yeti Race/Water"
{
    Properties { _Foam ("Foam", Range(0, 2)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile _ YETI_LIGHT // the easy paint for a phone
            #include "World.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Foam;
            CBUFFER_END
            struct Input { float4 position : POSITION; float4 colour : COLOR; float2 extra : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float3 world : TEXCOORD0; float4 colour : COLOR; float4 extra : TEXCOORD1; float3 normal : TEXCOORD2; };

            Output Vertex(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.position.xyz);
                float3 normal;
                float high = WaveHeight(o.world.xz, v.extra.x, normal);
                o.world.y += high;
                o.normal = normal;
                o.position = TransformWorldToHClip(o.world);
                o.colour = v.colour;
                o.extra = float4(v.extra, high, ComputeFogFactor(o.position.z));
                return o;
            }

            half4 Fragment(Output i) : SV_Target
            {
                float3 toEye = GetCameraPositionWS() - i.world;
                float far = length(toEye);
                float3 view = toEye / far;
                #ifdef YETI_LIGHT
                float3 normal = i.normal;
                #else
                float3 normal; WaveHeight(i.world.xz, i.extra.x, normal);
                #endif

                // Three layers of ripples slide over each other. Far away we make them flat, or the water flickers.
                float2 p = i.world.xz; float t = _WaveClock;
                float2 r = (SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, p / 19 + t * float2(0.021, 0.014)).rg - 0.5) * 2.2
                #ifdef YETI_LIGHT
                         + (SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, p.yx / 5.1 - t * float2(0.06, 0.04)).rg - 0.5) * 1.9;
                #else
                         + (SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, p.yx / 7.3 - t * float2(0.05, 0.034)).rg - 0.5) * 1.5
                         + (SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, p / 2.7 + t * float2(-0.11, 0.09)).rg - 0.5) * 0.9;
                #endif
                float calm = 1 / (1 + far * 0.012);
                normal = normalize(normal + float3(r.x, 0, r.y) * (0.34 + 0.1 * i.extra.x) * calm);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half facing = saturate(dot(normal, view));
                half mirrorPart = 0.17 + 0.83 * pow(1 - facing, 3.4); // shiny like a mirror
                float3 mirror = reflect(-view, normal); mirror.y = abs(mirror.y);
                half3 sky = SkyColour(normalize(mirror));

                // Light goes through the top of a wave, so it is brighter there.
                half top = saturate(i.extra.z * 0.55 + 0.42);
                half through = pow(saturate(dot(view, -_SunWay.xyz) * 0.5 + 0.5), 2);
                half3 body = i.colour.rgb * lerp(0.30, 1.05, top) * lerp(0.62, 1, sun.shadowAttenuation) + i.colour.rgb * top * through * 0.28 * _SunTint.rgb;
                half3 colour = lerp(body, sky, mirrorPart);

                // The sun glitters.
                half glitter = pow(saturate(dot(normalize(mirror), _SunWay.xyz)), 260) * 3.5 + pow(saturate(dot(normalize(mirror), _SunWay.xyz)), 40) * 0.25;
                colour += _SunTint.rgb * glitter * sun.shadowAttenuation;

                // Foam: on the tops of the waves and along the sides.
                half cells = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, p / 6.5 + r * 0.03 + t * 0.012).b;
                half cloud = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, p / 34 - t * 0.006).r;
                half want = saturate(i.extra.y * 0.9 + saturate(i.extra.z * 0.55 - 0.32) * i.extra.x + saturate(cloud - 0.62) * 0.9);
                half foam = smoothstep(1 - want, 1.25 - want * 0.6, cells) * _Foam * calm;
                colour = lerp(colour, (sun.color * (0.35 + 0.45 * sun.shadowAttenuation) + SampleSH(float3(0, 1, 0))) * 0.75, saturate(foam) * 0.85);
                return half4(clamp(MixFog(colour, i.extra.w), 0, 40), 1); // never a broken number: the glow would make the whole picture white
            }
            ENDHLSL
        }
    }
}
