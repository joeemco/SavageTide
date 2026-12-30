// The fur of the yetis. The picture of the model stays the same, we only give the fur another colour.
// His blue face, hands and feet keep their own colour. No clothes!
Shader "Yeti Race/Yeti Fur"
{
    Properties
    {
        _BaseMap ("The picture of the model", 2D) = "white" {}
        [Normal] _BumpMap ("The bumps in the fur", 2D) = "bump" {}
        _Fur ("Fur", Color) = (1, 1, 1, 1)
        _Skin ("Face, hands and feet", Color) = (0.351, 0.517, 0.646, 1)
        _ModelSkin ("The blue in the picture of the model", Color) = (0.351, 0.517, 0.646, 1)
        _Cutoff ("Cutoff", Float) = 0.5
    }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _Fur, _Skin, _ModelSkin;
                float _Cutoff;
            CBUFFER_END

            struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 body : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 body : TEXCOORD3; float fog : TEXCOORD4; };

            Output Vertex(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.body = v.body; // x = side, y = height, z = front, w = 1 on the arms, 2 on the head
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Fragment(Output i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 model = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                bool head = i.body.w > 1.5;

                // White fur gets the fur colour. Blue skin stays blue. The eyes stay like they are.
                half blue = saturate(((model.b - model.r) / max(model.b, 0.02) - 0.06) / 0.32); // 0 = fur, 1 = skin
                half bright = max(model.r, model.b);
                half3 colour = max(0, lerp(model, saturate(model * _Skin.rgb / _ModelSkin.rgb), blue) - (1 - blue) * bright * (1 - _Fur.rgb));
                float2 eye = float2(abs(i.body.x) - 0.075, i.body.y - 1.98) / float2(0.062, 0.056);
                bool isEye = head && i.body.z > 0.05 && dot(eye, eye) < 1 && blue < 0.5;
                if (isEye) colour = model;

                float3 normal = normalize(i.normal) * (front ? 1 : -1);
                // Put the bumps on it. We find out by ourselves which way the picture runs over the body.
                float3 dx = ddx(i.world), dy = ddy(i.world); float2 ux = ddx(i.uv), uy = ddy(i.uv);
                float3 px = cross(dy, normal), py = cross(normal, dx);
                float3 tangent = px * ux.x + py * uy.x, side = px * ux.y + py * uy.y;
                float size = rsqrt(max(max(dot(tangent, tangent), dot(side, side)), 1e-12));
                half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), isEye ? 0 : 1);
                normal = normalize(tangent * size * bump.x + side * size * bump.y + normal * bump.z);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 view = normalize(GetCameraPositionWS() - i.world);
                half light = saturate(dot(normal, sun.direction) * 0.7 + 0.3) * lerp(0.3, 1, sun.shadowAttenuation);
                half edge = pow(1 - saturate(dot(normal, view)), 3) * (1 - blue) * 0.45; // light shines through the ends of the fur
                half3 sky = SampleSH(normal);
                half shine = pow(saturate(dot(normal, normalize(sun.direction + view))), 40) * (isEye ? 0.8 : blue * 0.18);
                half3 result = colour * (sun.color * light * 0.75 + sky) + (colour * 0.6 + 0.12) * edge * (sky + sun.color * 0.35) + sun.color * shine;
                return half4(MixFog(result, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
