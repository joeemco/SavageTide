// The water. The big waves move the mesh. The small waves, the ripples and the wakes are painted for every dot of your screen.
// Colour of a point = colour of the water. uv2.x = how rough, uv2.y = foam at the side, uv2.z = how shallow it is.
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ YETI_LIGHT // the easy paint for a phone
            #include "World.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Foam;
            CBUFFER_END
            struct Input { float4 position : POSITION; float4 colour : COLOR; float4 extra : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float3 world : TEXCOORD0; float4 colour : COLOR; float4 extra : TEXCOORD1; float3 normal : TEXCOORD2; float4 base : TEXCOORD3; float4 screen : TEXCOORD4; };

            Output Vertex(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.base.xy = o.world.xz;
                float3 normal; float2 slide;
                float high = WaveHeight(o.world.xz, v.extra.x, normal, slide);
                o.world.y += high;
                o.world.xz += slide;
                o.normal = normal;
                o.position = TransformWorldToHClip(o.world);
                o.screen = ComputeScreenPos(o.position);
                o.colour = v.colour;
                o.extra = float4(v.extra.xyz, high);
                o.base.zw = float2(ComputeFogFactor(o.position.z), 0);
                return o;
            }

            float2 Ripple(float2 uv) { return SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, uv).rg - 0.5; }

            half4 Fragment(Output i) : SV_Target
            {
                float3 toEye = GetCameraPositionWS() - i.world;
                float far = length(toEye), t = _WaveClock, rough = i.extra.x, high = i.extra.w;
                float3 view = toEye / far;
                float2 p = i.base.xy;

                // ---- The shape of the water
                float4 cloud = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, p / 34 - t * 0.006);
                float2 wakeSlope; float inWake;
                float4 wake = Wake(i.world.xz, wakeSlope, inWake);
                float calm = 1 / (1 + far * 0.010);
                #ifdef YETI_LIGHT
                float3 big = i.normal;
                float2 slope = SmallSlope(p, cloud.r * 3, far, 2) * (0.5 + 0.5 * rough);
                float2 r = Ripple(p / 19 + t * float2(0.021, 0.014)) * 2.2 + Ripple(p.yx / 5.1 - t * float2(0.06, 0.04)) * 1.9;
                #else
                float3 big; WaveHeight(p, rough, big);
                float2 slope = SmallSlope(p, cloud.r * 3, far, 5) * (0.5 + 0.5 * rough);
                // Four bump pictures slide over each other, all with another speed and another way.
                float2 r = Ripple(p / 23 + t * float2(0.018, 0.012)) * 2.0 + Ripple(p.yx / 8.7 - t * float2(0.046, 0.031)) * 1.5
                         + Ripple((p + p.yx * float2(0.6, -0.6)) / 3.4 + t * float2(-0.10, 0.08)) * 1.0 + Ripple(p / 1.3 + t * float2(0.21, -0.17)) * 0.55 * saturate(1.3 - far / 30);
                #endif
                float2 all = -big.xz / big.y + slope * calm * 1.25 - r * (0.20 + 0.09 * rough) * calm + wakeSlope * 0.80 / (1 + length(wakeSlope) * 1.6);
                float3 normal = normalize(float3(-all.x, 1, -all.y));
                // Do we look at the back of a small wave? Then we see its side.
                float away = dot(normal, view);
                if (away < 0.02) normal = normalize(normal + view * (0.02 - away));
                float facing = saturate(dot(normal, view));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float lit = sun.shadowAttenuation;
                float3 sunWay = _SunWay.xyz;

                // ---- The colour inside the water: deep water is dark, shallow water is bright and green-blue
                float3 deep = i.colour.rgb;
                float grey = dot(deep, float3(0.3, 0.6, 0.1));
                float3 clearWater = saturate(lerp(grey.xxx, deep, 1.35)) * 1.9 + float3(0.000, 0.045, 0.040) * saturate(deep.g * 6); // the light that comes back out of the water
                float shallow = saturate(i.extra.z);
                float day = saturate(dot(_SkyMid.rgb, float3(0.3, 0.6, 0.1)) * 1.6 + 0.12);
                float top = saturate(high * 0.5 + 0.45 + dot(slope, slope) * 2);
                float3 body = deep * lerp(0.34, 0.80, top) * (0.35 + 0.65 * facing);
                body = lerp(body, clearWater * 0.85, shallow * 0.55);
                // Sunlight goes through the thin top of a wave and lights it up from the inside.
                float behind = pow(saturate(dot(view, -normalize(sunWay + normal * 0.35)) * 0.5 + 0.5), 3);
                float thin = saturate(high * 0.55 / max(0.4, rough) + 0.35) + saturate(length(all) - 0.18) * 1.2 + saturate(wake.r * 3) * 0.8;
                body += clearWater * _SunTint.rgb * (behind * thin * 0.55 + saturate(sunWay.y) * 0.10) * (0.35 + 0.65 * lit);
                #ifndef YETI_LIGHT
                if (shallow > 0.02) // lines of light on the bottom
                {
                    float c1 = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, p / 5.2 + r * 0.10 + t * 0.021).b, c2 = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, p / 4.1 - r * 0.10 - t * 0.017).b;
                    body += clearWater * _SunTint.rgb * pow(saturate(min(c1, c2) * 1.5), 4) * shallow * lit * 1.1;
                }
                #endif
                body *= lerp(0.66, 1, lit) * day;

                // Millions of small bubbles under a vehicle make the water light green.
                float bubbles = saturate(wake.b * 1.3);
                body = lerp(body, clearWater * (0.55 + 0.6 * lit) * day + 0.05 * day, bubbles * 0.42);

                // ---- The mirror
                float mirrorPart = 0.02 + 0.98 * pow(1 - facing, 5) * lerp(1, 0.62, saturate(far / 260) * saturate(rough));
                float3 mirror = reflect(-view, normal); mirror.y = abs(mirror.y) + 0.02; mirror = normalize(mirror);
                float3 seen = WithClouds(SkyColour(mirror), mirror);
                if (_Rich.y > 0.5)
                {
                    float2 uv = i.screen.xy / i.screen.w + clamp(all * float2(-0.10, 0.16) * (0.35 + 6 / (8 + far)), -0.045, 0.045);
                    uv.y -= high * 0.6 / max(4, far); // the mirror is flat, but the waves are not
                    float4 picture = SAMPLE_TEXTURE2D_LOD(_MirrorPic, sampler_LinearClamp, saturate(uv), 0);
                    #ifndef YETI_LIGHT
                    picture = picture * 0.5 + 0.25 * (SAMPLE_TEXTURE2D_LOD(_MirrorPic, sampler_LinearClamp, saturate(uv + float2(0, 0.012)), 0) + SAMPLE_TEXTURE2D_LOD(_MirrorPic, sampler_LinearClamp, saturate(uv - float2(0, 0.012)), 0)); // rough water makes long, soft mirror pictures
                    #endif
                    seen = lerp(seen, picture.rgb / max(picture.a, 0.001), saturate(picture.a));
                }
                float3 colour = lerp(body, seen, saturate(mirrorPart));

                // The sun glitters. Far away you see many waves in one dot, so there it is softer.
                float soft = lerp(0.16, 0.42, saturate(far / 220)) + 0.05 * rough + 0.22 * saturate(length(wakeSlope) * 2 + wake.b); // white water does not shine like a mirror
                colour += _SunTint.rgb * Shine(normal, view, sunWay, soft) * (0.02 + 0.98 * pow(1 - saturate(dot(view, normalize(view + sunWay))), 5)) * saturate(dot(normal, sunWay)) * lit * 5.5;
                float3 mirror2 = normalize(mirror);
                colour += _SunTint.rgb * pow(saturate(dot(mirror2, sunWay)), 420) * 2.6 * lit * calm * saturate(1 - length(wakeSlope) * 3);

                // ---- Foam: on sharp wave tops, along the sides and behind the vehicles
                float2 fp = p + r * 0.10;
                float cells = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, fp / 6.5 + t * 0.012).b;
                float fine = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, i.world.xz / 1.45 + r * 0.05).b;
                float want = saturate(i.extra.y * 0.9 + saturate(high * 0.55 - 0.34) * rough + saturate(cloud.r - 0.66) * 0.55 * saturate(rough));
                float foam = smoothstep(1 - want, 1.3 - want * 0.6, cells * 0.75 + fine * 0.3) * _Foam * calm;
                float mine = saturate(wake.b);
                float lace = smoothstep(1.02 - mine * 0.58, 1.26 - mine * 0.56, fine * 0.62 + cells * 0.5) * (0.45 + 0.55 * mine); // foam has holes, like a net
                foam = saturate(max(foam, lace * saturate(mine * 2.2)));
                float3 foamLight = sun.color * (0.30 + 0.48 * lit * saturate(dot(normalize(normal + float3(0, 1, 0)), sunWay) + 0.25)) + SampleSH(float3(0, 1, 0)) * 0.85;
                colour = lerp(colour, foamLight * lerp(0.62, 0.80, fine), foam * 0.84);

                colour *= 1 - wake.a * 0.55 * saturate(1 - foam * 0.6); // dark right under a hull
                return half4(clamp(Haze(colour, i.base.z, i.world), 0, 40), 1); // never a broken number: the glow would make the whole picture white
            }
            ENDHLSL
        }
    }
}
