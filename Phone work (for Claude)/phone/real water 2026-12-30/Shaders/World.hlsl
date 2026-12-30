// Things that all our shaders share: the sky, the clouds, the waves, the haze and the noise picture.
// The numbers that start with _ come from the scripts Air.cs and Graphics.cs, and the big waves are the same as in Waves.cs.
#ifndef YETI_WORLD
#define YETI_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _SkyTop, _SkyMid, _SkyLow, _SunTint, _SunWay, _SkyExtra; // extra: x = aurora, y = stars, z = clouds, w = sun size
float _WaveClock, _WaveStrength;
float4 _Rich;     // what the graphics setting allows: x = wake picture, y = mirror picture, z = rich clouds, w = haze with sunlight in it
float4 _WakeArea; // the piece of water that the wake picture shows: xy = corner, z = size in metres, w = 1 / size
float4 _WakeDot;  // x = 1 / dots, y = metres of one dot
TEXTURE2D(_NoisePic); SAMPLER(sampler_NoisePic);   // r = clouds, g = fine clouds, b = foam cells, a = cracks
TEXTURE2D(_RipplePic); SAMPLER(sampler_RipplePic); // the little ripples, as a bump picture
TEXTURE2D(_WakePic); TEXTURE2D(_MirrorPic);

// What colour is the sky if you look this way?
float3 SkyColour(float3 way)
{
    float3 colour = way.y > 0 ? lerp(_SkyMid.rgb, _SkyTop.rgb, pow(saturate(way.y), 0.55)) : lerp(_SkyMid.rgb, _SkyLow.rgb, saturate(-way.y * 3));
    float sun = saturate(dot(way, _SunWay.xyz));
    return colour + _SunTint.rgb * (pow(sun, 6) * 0.12 + pow(sun, 48) * 0.3);
}

float CloudThick(float2 up)
{
    float a = SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, up * 0.055 + _WaveClock * 0.0006, 0).r;
    float b = SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, up * 0.21 + _WaveClock * 0.0011, 0).g;
    return a * 0.7 + b * 0.3;
}

// Puts the clouds in front of the sky. Real clouds are bright where the sun comes in, and dark where it must go through a lot of cloud.
float3 WithClouds(float3 colour, float3 way, float rich)
{
    if (way.y < 0.01) return colour;
    float2 up = way.xz / (way.y + 0.16);
    float thick = CloudThick(up), sun = saturate(dot(way, _SunWay.xyz));
    float from = 0.62 - _SkyExtra.z * 0.32, to = 0.86 - _SkyExtra.z * 0.2;
    float3 white = _SkyMid.rgb * 0.75 + _SunTint.rgb * (0.28 + 0.5 * pow(sun, 4)) + 0.05;
    float shade = lerp(1.1, 0.72, saturate((thick - 0.55) * 3));
    if (rich > 0.5)
    {
        float fine = SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, up * 0.83 - _WaveClock * 0.002, 0).g; // soft fluffy sides
        thick += (fine - 0.5) * 0.13;
        float2 toSun = normalize(_SunWay.xz + 0.0001) * 0.55;
        float before = saturate((CloudThick(up + toSun) - from) / (to - from)) * 0.6 + saturate((CloudThick(up + toSun * 2.3) - from) / (to - from)) * 0.4; // how much cloud is there on the way to the sun?
        float inside = saturate((thick - from) / (to - from));
        shade = 0.62 + 0.62 * exp(-before * 1.7) - 0.16 * inside;
        white += _SunTint.rgb * pow(sun, 10) * (1 - inside) * 1.1; // a bright line around a cloud in front of the sun
    }
    float cloud = smoothstep(from, to, thick) * saturate(way.y * 7);
    return lerp(colour, white * shade, cloud * 0.9);
}

float3 WithClouds(float3 colour, float3 way) { return WithClouds(colour, way, 0); } // in the water and in the paint the easy clouds are enough

// What does a shiny thing see if it looks this way? Up is the sky, and down is the dark water.
float3 Around(float3 way, float3 water)
{
    float3 sky = WithClouds(SkyColour(float3(way.x, abs(way.y), way.z)), float3(way.x, abs(way.y), way.z));
    float3 low = water * 0.45 + _SkyLow.rgb * 0.18;
    return lerp(low, sky, smoothstep(-0.10, 0.06, way.y));
}

// Air is never empty. Far away things get the colour of the air, and near the sun the air shines.
float3 Haze(float3 colour, float fog, float3 world)
{
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    float clear = saturate(ComputeFogIntensity(fog));
    float3 way = normalize(world - GetCameraPositionWS());
    float sun = saturate(dot(way, _SunWay.xyz));
    float3 air = unity_FogColor.rgb + _SunTint.rgb * (pow(sun, 5) * 0.22 + pow(sun, 24) * 0.35) * _Rich.w;
    return lerp(air, colour, clear);
    #else
    return colour;
    #endif
}

// How shiny is it on this spot? This is the sum that films use too (GGX). rough: 0 = mirror, 1 = chalk.
float Shine(float3 normal, float3 view, float3 light, float rough)
{
    float3 half1 = normalize(light + view);
    float a = max(0.0016, rough * rough), nh = saturate(dot(normal, half1)), lh = saturate(dot(light, half1));
    float d = nh * nh * (a * a - 1) + 1.00001;
    return min(60, a * a / (d * d * max(0.1, lh * lh) * (rough * 4 + 2)));
}

float3 Fresnel(float3 straight, float facing) { return straight + (1 - straight) * pow(1 - saturate(facing), 5); }

// The four big waves: x and y = the way they go, z = how long, w = how high.
static const float4 WaveList[4] = {
    float4(0.31, 0.95, 46, 0.50), float4(-0.72, 0.69, 27, 0.27), float4(0.88, -0.47, 17, 0.14), float4(-0.17, -0.98, 10.5, 0.07) };

float WaveHeight(float2 place, float rough, out float3 normal, out float2 slide)
{
    float height = 0; float2 slope = 0; slide = 0;
    for (int i = 0; i < 4; i++)
    {
        float k = 6.2831853 / WaveList[i].z, s, c;
        sincos(dot(WaveList[i].xy, place) * k + _WaveClock * sqrt(9.8 * k), s, c);
        height += s * WaveList[i].w;
        slope += WaveList[i].xy * (c * WaveList[i].w * k);
        slide += WaveList[i].xy * (c * WaveList[i].w); // Gerstner waves: the water also moves sideways, so the tops get sharp
    }
    float much = rough * _WaveStrength;
    slide *= much * 1.6;
    normal = normalize(float3(-slope.x * much, 1, -slope.y * much));
    return height * much;
}
float WaveHeight(float2 place, float rough, out float3 normal) { float2 slide; return WaveHeight(place, rough, normal, slide); }

// The small waves. They are too small for the vehicles, but you see them. Every wave has a sharp top and a round bottom.
static const float4 SmallWaves[5] = {
    float4(0.83, 0.56, 6.3, 0.050), float4(-0.42, 0.91, 4.1, 0.034), float4(0.97, -0.24, 2.7, 0.021), float4(-0.77, -0.64, 1.75, 0.013), float4(0.20, -0.98, 1.1, 0.008) };

float2 SmallSlope(float2 place, float bend, float far, int many)
{
    float2 slope = 0;
    for (int i = 0; i < many; i++)
    {
        float k = 6.2831853 / SmallWaves[i].z, s, c;
        sincos(dot(SmallWaves[i].xy, place) * k + _WaveClock * sqrt(9.8 * k) + bend * (1.5 + i), s, c);
        slope += SmallWaves[i].xy * (SmallWaves[i].w * k * c * exp(s - 0.6)) * saturate(1.6 - far / (SmallWaves[i].z * 38));
    }
    return slope;
}

// The picture of all the wakes: r = how high, b = foam, a = shadow of a hull.
float4 Wake(float2 place, out float2 slope, out float inside)
{
    float2 uv = (place - _WakeArea.xy) * _WakeArea.w, side = abs(uv - 0.5);
    slope = 0; inside = saturate((0.5 - max(side.x, side.y)) * 14) * _Rich.x;
    if (inside <= 0) return 0;
    float d = _WakeDot.x;
    float4 here = SAMPLE_TEXTURE2D_LOD(_WakePic, sampler_LinearClamp, uv, 0);
    float right = SAMPLE_TEXTURE2D_LOD(_WakePic, sampler_LinearClamp, uv + float2(d, 0), 0).r, left = SAMPLE_TEXTURE2D_LOD(_WakePic, sampler_LinearClamp, uv - float2(d, 0), 0).r;
    float up = SAMPLE_TEXTURE2D_LOD(_WakePic, sampler_LinearClamp, uv + float2(0, d), 0).r, down = SAMPLE_TEXTURE2D_LOD(_WakePic, sampler_LinearClamp, uv - float2(0, d), 0).r;
    slope = float2(right - left, up - down) / (2 * _WakeDot.y) * inside;
    return here * inside;
}
#endif
