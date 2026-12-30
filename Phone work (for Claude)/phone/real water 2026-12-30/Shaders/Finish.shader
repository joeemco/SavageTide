// The last paint over the whole picture, like in a film: rays of the sun, speed blur at the sides, and water drops on the camera.
// The middle always stays sharp: there are you, the others and the way.
Shader "Hidden/Yeti Race/Finish"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _FilmMove; // x = speed blur, y = how wet is the camera, z = time
            float4 _SunSpot, _SunTint;

            float2 Dice2(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            float3 See(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb; }

            // Round drops on the glass. They run down slowly and get smaller. Every drop works like a small lens.
            float2 Drops(float2 uv, float much, float cells, float seed)
            {
                float2 p = uv * float2(_ScreenParams.x / _ScreenParams.y, 1) * cells;
                float2 cell = floor(p), dice = Dice2(cell + seed), more = Dice2(cell + seed + 17.3);
                float2 off = (cell + 0.5) / (float2(_ScreenParams.x / _ScreenParams.y, 1) * cells) - 0.5;
                much *= smoothstep(0.22, 0.52, length(off)); // only at the sides, so you can always see the way
                float size = (0.10 + 0.24 * more.x) * saturate((much - more.y * 1.5) * 3);
                float2 to = frac(p) - 0.5 - (dice - 0.5) * 0.45; to.y *= 0.82;
                float far = length(to) / max(size, 0.0001);
                return size < 0.01 || far > 1 ? 0 : to * (1 - far * far) * 0.9 / cells * 1.7;
            }

            float4 Fragment(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                if (_FilmMove.y > 0.01) uv -= Drops(uv, _FilmMove.y, 7, 3.1) + Drops(uv, _FilmMove.y, 15, 9.7);
                float3 colour = See(uv);
                float dice = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));

                float2 way = uv - float2(0.5, 0.52);
                float side = smoothstep(0.46, 1.0, length(way * float2(1.0, 0.9)) * 1.45) * _FilmMove.x;
                if (side > 0.01)
                {
                    float3 all = colour; 
                    for (int k = 1; k <= 5; k++) all += See(uv - way * side * 0.065 * ((k - 1 + dice) / 5));
                    colour = all / 6;
                }

                float near = saturate(1.25 - length((uv - _SunSpot.xy) * float2(1.5, 1)));
                if (_SunSpot.z * near > 0.01) // only close to the sun
                {
                    // Rays: we walk to the sun and look how much bright sky there is on the way.
                    float2 to = (_SunSpot.xy - uv) * 0.55; float3 rays = 0; float left = 1;
                    for (int r = 0; r < 6; r++)
                    {
                        float3 c = See(saturate(uv + to * ((r + dice) / 6)));
                        rays += max(0, c - 1.05) * left; left *= 0.80;
                    }
                    colour += min(rays * 0.036, 0.35) * near * _SunSpot.z * saturate(_SunTint.rgb);
                }
                return float4(colour, 1);
            }
            ENDHLSL
        }
    }
}
