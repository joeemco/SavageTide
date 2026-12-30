// Real hair! We draw the yeti again and again, every time a little bit bigger, and keep only small dots.
// Together all the dots look like thousands of hairs. No hair grows on his blue face, hands and feet.
Shader "Yeti Race/Yeti Hair"
{
    Properties
    {
        _BaseMap ("The picture of the model", 2D) = "white" {}
        _Fur ("Fur", Color) = (1, 1, 1, 1)
        _Layer ("Which layer (0 = skin, 1 = the ends)", Range(0, 1)) = 0.5
        _Long ("How long is the hair (metres)", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _Fur;
                float _Layer, _Long;
            CBUFFER_END
            float4 _HairWind; // the wind blows the hair back when he goes fast
            struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 body : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 body : TEXCOORD3; float fog : TEXCOORD4; };

            float Dice(float3 p) { p = frac(p * float3(0.1031, 0.1130, 0.0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }

            Output Vertex(Input v)
            {
                Output o;
                float3 world = TransformObjectToWorld(v.position.xyz), normal = TransformObjectToWorldNormal(v.normal);
                float face = v.body.w > 1.5 ? saturate((v.body.z - 0.02) / 0.12) : 0; // short hair around his face
                float size = _Long * (1 - 0.8 * face) * (v.body.w > 0.5 && v.body.w < 1.5 ? 0.8 : 1);
                float3 hang = float3(0, -0.55, 0) + _HairWind.xyz * (0.7 + 0.3 * sin(_Time.y * 17 + v.body.y * 9 + v.body.x * 5));
                hang -= normal * dot(hang, normal);
                world += (normal * _Layer + hang * _Layer * _Layer * 0.8) * size;
                o.world = world; o.normal = normal; o.uv = v.uv; o.body = v.body;
                o.position = TransformWorldToHClip(world);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            // How long is the hair on this spot? Every little cube of the body has one hair, somewhere in it.
            float Hair(float3 spot, float cubes)
            {
                float3 p = spot * cubes, cube = floor(p), q = frac(p) - 0.5;
                float number = Dice(cube);
                q += (float3(number, frac(number * 7.7), frac(number * 13.3)) - 0.5) * 0.35;
                return (0.35 + 0.75 * number) * saturate(1.25 - dot(q, q) * 2.6);
            }

            half4 Fragment(Output i) : SV_Target
            {
                half3 model = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half blue = saturate(((model.b - model.r) / max(model.b, 0.02) - 0.06) / 0.32);
                clip(0.35 - blue - (max(model.r, model.b) < 0.2 ? 1 : 0)); // the skin and the dark eyes stay free
                float far = distance(GetCameraPositionWS(), i.world);
                float wild = sin(i.body.x * 21 + i.body.y * 9) * 0.012;
                float3 spot = i.body.xyz * float3(1, 0.42, 1) + wild; // hairs are long, so we stretch them
                float hair = lerp(Hair(spot, 118) * 0.62 + Hair(spot + 3.1, 47) * 0.5, Hair(spot, 47), saturate((far - 2.5) / 5));
                clip(hair - _Layer * 0.95 - 0.03);

                float3 normal = normalize(i.normal), view = normalize(GetCameraPositionWS() - i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half patch1 = Dice(floor(spot * 47)) * 0.10; // no two hairs have exactly the same colour
                half3 colour = _Fur.rgb * model.r / 0.92 * (0.90 + patch1);
                colour = lerp(colour * colour * 0.62 + colour * 0.06, colour, saturate(0.18 + _Layer * 1.05)); // deep between the hairs it is dark
                half light = saturate(dot(normal, sun.direction) * 0.72 + 0.28) * lerp(0.28, 1, sun.shadowAttenuation);
                float3 along = normalize(float3(0, -1, 0) - normal * dot(float3(0, -1, 0), normal) + normal * 0.35);
                float shine = dot(along, normalize(sun.direction + view)); shine = pow(sqrt(saturate(1 - shine * shine)), 26) * 0.16 * _Layer * light;
                half edge = pow(1 - saturate(dot(normal, view)), 2.5) * 0.4 * _Layer;
                half3 sky = SampleSH(normal);
                half3 result = colour * (sun.color * light * 0.8 + sky) + sun.color * shine + (colour * 0.6 + 0.1) * edge * (sky + sun.color * 0.35 * light);
                return half4(MixFog(result, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
