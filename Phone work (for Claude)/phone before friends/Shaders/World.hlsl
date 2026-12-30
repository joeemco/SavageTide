// Things that all our shaders share: the sky, the waves and the noise picture.
// The numbers that start with _ come from the script Air.cs, and the waves are the same as in Waves.cs.
#ifndef YETI_WORLD
#define YETI_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _SkyTop, _SkyMid, _SkyLow, _SunTint, _SunWay, _SkyExtra; // extra: x = aurora, y = stars, z = clouds, w = sun size
float _WaveClock, _WaveStrength;
TEXTURE2D(_NoisePic); SAMPLER(sampler_NoisePic);   // r = clouds, g = fine clouds, b = foam cells, a = cracks
TEXTURE2D(_RipplePic); SAMPLER(sampler_RipplePic); // the little ripples, as a bump picture

// What colour is the sky if you look this way?
half3 SkyColour(float3 way)
{
    half3 colour = way.y > 0 ? lerp(_SkyMid.rgb, _SkyTop.rgb, pow(saturate(way.y), 0.55)) : lerp(_SkyMid.rgb, _SkyLow.rgb, saturate(-way.y * 3));
    half sun = saturate(dot(way, _SunWay.xyz));
    return colour + _SunTint.rgb * (pow(sun, 6) * 0.12 + pow(sun, 48) * 0.3);
}

// The four waves: x and y = the way they go, z = how long, w = how high.
static const float4 WaveList[4] = {
    float4(0.31, 0.95, 46, 0.50), float4(-0.72, 0.69, 27, 0.27), float4(0.88, -0.47, 17, 0.14), float4(-0.17, -0.98, 10.5, 0.07) };

float WaveHeight(float2 place, float rough, out float3 normal)
{
    float height = 0; float2 slope = 0;
    for (int i = 0; i < 4; i++)
    {
        float k = 6.2831853 / WaveList[i].z;
        float angle = dot(WaveList[i].xy, place) * k + _WaveClock * sqrt(9.8 * k);
        height += sin(angle) * WaveList[i].w;
        slope += WaveList[i].xy * (cos(angle) * WaveList[i].w * k);
    }
    float much = rough * _WaveStrength;
    normal = normalize(float3(-slope.x * much, 1, -slope.y * much));
    return height * much;
}
#endif
