// The sky: colours, clouds, stars, and the green northern lights of the arctic.
Shader "Yeti Race/Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "World.hlsl"
            struct Output { float4 position : SV_POSITION; float3 way : TEXCOORD0; };
            Output Vertex(float4 position : POSITION) { Output o; o.position = TransformObjectToHClip(position.xyz); o.way = position.xyz; return o; }

            half4 Fragment(Output i) : SV_Target
            {
                float3 way = normalize(i.way);
                float3 colour = SkyColour(way);
                float sun = saturate(dot(way, _SunWay.xyz));
                colour += _SunTint.rgb * smoothstep(0.9994 - _SkyExtra.w * 0.002, 0.9998, sun) * 6;
                if (way.y > 0.01)
                {
                    float2 up = way.xz / (way.y + 0.16);
                    if (_SkyExtra.y > 0.01)
                    {
                        float2 cell = floor(way.xz / (way.y + 0.6) * 170); // the stars
                        float star = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                        colour += step(0.9965, star) * _SkyExtra.y * saturate(way.y * 3) * (0.5 + 0.5 * sin(_WaveClock * 2 + star * 900));
                    }
                    if (_SkyExtra.x > 0.01)
                    {
                        // Northern lights: long curtains that move slowly.
                        float wave = SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, float2(up.x * 0.09 + _WaveClock * 0.003, up.y * 0.02), 0).r;
                        float line1 = pow(saturate(1 - abs(wave - 0.5 + sin(up.x * 0.7 + _WaveClock * 0.12) * 0.05) * 9), 2);
                        float rays = 0.55 + 0.45 * SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, float2(up.x * 0.55, _WaveClock * 0.01), 0).g;
                        colour += lerp(float3(0.05, 0.95, 0.5), float3(0.35, 0.3, 0.95), saturate(way.y * 1.6 - 0.1)) * line1 * rays * _SkyExtra.x * saturate(way.y * 5) * saturate(1.5 - way.y);
                    }
                }
                colour = WithClouds(colour, way, _Rich.z);
                return float4(colour, 1);
            }
            ENDHLSL
        }
    }
}
