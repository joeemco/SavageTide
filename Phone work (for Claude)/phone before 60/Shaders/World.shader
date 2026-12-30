// The paint for everything that is not water, sky or fur: ice, rocks, stands and vehicles.
// Every point has its own colour. uv2 says what it is made of: x = shiny, y = snow on top, z = glows, w = metal.
// Colour alpha 0 = use the paint of the vehicle, alpha 0.5 = use the second paint.
Shader "Yeti Race/World"
{
    Properties
    {
        _Paint ("Paint", Color) = (1, 1, 1, 1)
        _Paint2 ("Second paint", Color) = (1, 1, 1, 1)
        _Detail ("How rough does it look", Range(0, 2)) = 1
        _Size ("Size of the roughness in metres", Float) = 9
        _Cutoff ("Cutoff", Float) = 0.5
        _BaseMap ("Not used", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "World.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Paint, _Paint2, _BaseMap_ST;
                float _Detail, _Size, _Cutoff;
            CBUFFER_END
            struct Input { float4 position : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float4 made : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 colour : COLOR; float4 made : TEXCOORD2; float3 spot : TEXCOORD3; float fog : TEXCOORD4; };

            Output Vertex(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.spot = _Size < 1.5 ? v.position.xyz : o.world; // the roughness of a vehicle moves with the vehicle
                o.colour = v.colour;
                o.made = v.made;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Fragment(Output i) : SV_Target
            {
                float3 normal = normalize(i.normal);
                half3 colour = i.colour.a > 0.75 ? i.colour.rgb : i.colour.a > 0.25 ? _Paint2.rgb * i.colour.rgb : _Paint.rgb * i.colour.rgb;
                float3 view = normalize(GetCameraPositionWS() - i.world);

                // Rough things: we put the noise picture on them from three sides.
                float3 part = pow(abs(normal), 4); part /= part.x + part.y + part.z;
                float3 q = i.spot / _Size;
                half4 nx = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.zy), ny = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.xz), nz = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.xy);
                half2 bx = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, q.zy * 1.7).rg - 0.5, by = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, q.xz * 1.7).rg - 0.5, bz = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, q.xy * 1.7).rg - 0.5;
                half4 noise = nx * part.x + ny * part.y + nz * part.z;
                float3 bump = float3(0, bx.y, bx.x) * part.x + float3(by.x, 0, by.y) * part.y + float3(bz.x, bz.y, 0) * part.z;
                half rough = _Detail * (1 - i.made.w);
                if (_Size > 1.5)
                {
                    // Very fine cracks close to you, and big patches far away, so the rocks look real.
                    float2 flat = part.y > max(part.x, part.z) ? q.xz : part.x > part.z ? q.zy : q.xy;
                    half near = saturate(1 - distance(GetCameraPositionWS(), i.world) / 90);
                    half2 fine = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, flat * 7.3).rg - 0.5;
                    bump += (abs(normal.y) > 0.6 ? float3(fine.x, 0, fine.y) : float3(fine.y, fine.x, fine.y)) * near * 0.7;
                    half patches = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.xz * 0.19 + q.y * 0.07).g;
                    colour *= 1 + (patches - 0.5) * 0.7 * rough;
                    colour *= lerp(1, smoothstep(0.15, 0.62, noise.r), 0.45 * rough); // dark cracks
                }
                normal = normalize(normal + bump * rough * 1.6);
                colour *= 1 + (noise.r - 0.5) * 0.75 * rough + (noise.a - 0.5) * 0.45 * rough;

                // Snow lies on top of things.
                half snow = saturate((normal.y - 0.62 + (noise.g - 0.5) * 0.5) * 6) * i.made.y;
                colour = lerp(colour, half3(0.90, 0.94, 1.0), snow);
                half shiny = lerp(i.made.x, 0.25, snow), metal = i.made.w * (1 - snow);

                // Close to the water everything is wet and dark.
                half wet = _Size < 1.5 ? 0 : saturate(1 - (i.world.y - 0.4 - noise.g * 1.6) * 1.2) * (1 - saturate(i.made.z));
                colour *= 1 - wet * 0.38; shiny = max(shiny, wet * 0.6);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half light = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 round = SampleSH(normal);
                half rim = pow(1 - saturate(dot(normal, view)), 5);
                float3 mirror = reflect(-view, normal);
                half3 sky = SkyColour(mirror);
                half mirrorPart = lerp(0.04 + 0.6 * rim, 0.75, metal) * shiny;
                half3 result = colour * (1 - metal * 0.75) * (sun.color * light + round);
                result += sky * lerp(half3(1, 1, 1), colour, metal) * mirrorPart;
                result += sun.color * pow(saturate(dot(mirror, sun.direction)), lerp(12, 160, shiny)) * shiny * shiny * 1.4 * sun.shadowAttenuation;
                result += i.colour.rgb * max(0, i.made.z);
                return half4(clamp(MixFog(result, i.fog), 0, 40), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
