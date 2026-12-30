// The fans! Every fan is one little picture of a yeti that always looks at the camera.
// When a racer comes close, the fans throw their arms up and jump.
// uv = corner of the picture, uv2: x = which colour (0-7), y = his own number, z = how tall
Shader "Yeti Race/Fans"
{
    Properties { _Pictures ("All pictures of the fans", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "World.hlsl"
            TEXTURE2D(_Pictures); SAMPLER(sampler_Pictures);
            CBUFFER_START(UnityPerMaterial)
                float4 _Pictures_ST;
            CBUFFER_END
            float4 _Racers[7]; float _Party; // party = 1: everybody goes crazy, also when nobody is close
            struct Input { float4 position : POSITION; float2 corner : TEXCOORD0; float3 who : TEXCOORD1; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 light : TEXCOORD1; float fog : TEXCOORD2; };

            Output Vertex(Input v)
            {
                Output o;
                float3 foot = TransformObjectToWorld(v.position.xyz);
                float close = 1e9;
                for (int k = 0; k < 7; k++) { float2 to = _Racers[k].xz - foot.xz; close = min(close, dot(to, to)); }
                float cheer = max(_Party, saturate((95 - sqrt(close)) / 55));
                float clock = _WaveClock * (5 + v.who.y * 2.5) + v.who.y * 40;
                float mood = frac(v.who.y * 7.13);
                float beat = sin(clock * 1.3);
                float pose = cheer > mood * 0.7 + 0.05 ? (v.who.y > 0.86 ? 4 : beat > 0 ? 2 : 3) : (v.who.y > 0.93 ? 4 : sin(_WaveClock * 0.6 + v.who.y * 60) > 0.55 ? 1 : 0);
                foot.y += abs(sin(clock)) * 0.42 * saturate(cheer * 1.4 - mood * 0.5);
                float3 side = normalize(cross(float3(0, 1, 0), GetCameraPositionWS() - foot));
                float3 world = foot - side * ((v.corner.x - 0.5) * v.who.z * 0.75) + float3(0, v.corner.y * v.who.z, 0);
                o.position = TransformWorldToHClip(world);
                o.uv = float2((v.who.x + v.corner.x) / 8, (pose + v.corner.y) / 5);
                o.light = half2((0.72 + 0.34 * mood) * lerp(0.62, 1, saturate(v.corner.y * 1.6)), 0);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Fragment(Output i) : SV_Target
            {
                half4 picture = SAMPLE_TEXTURE2D(_Pictures, sampler_Pictures, i.uv);
                clip(picture.a - 0.5);
                half3 colour = picture.rgb * i.light.x * (_MainLightColor.rgb * 0.42 + SampleSH(float3(0, 0.7, 0)) * 0.9);
                return half4(MixFog(colour, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
