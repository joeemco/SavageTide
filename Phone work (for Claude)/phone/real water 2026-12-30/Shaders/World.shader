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
            #pragma multi_compile_fragment _ YETI_LIGHT // the easy paint for a phone
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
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
                float3 colour = i.colour.a > 0.75 ? i.colour.rgb : i.colour.a > 0.25 ? _Paint2.rgb * i.colour.rgb : _Paint.rgb * i.colour.rgb;
                float3 view = normalize(GetCameraPositionWS() - i.world);

                // Rough things: we put the noise picture on them from three sides.
                float3 q = i.spot / _Size;
                #ifdef YETI_LIGHT
                // The easy way for a phone: only from the side where it looks to.
                float3 part = abs(normal);
                part = part.y > max(part.x, part.z) ? float3(0, 1, 0) : part.x > part.z ? float3(1, 0, 0) : float3(0, 0, 1);
                float2 one = part.y > 0.5 ? q.xz : part.x > 0.5 ? q.zy : q.xy;
                // Far away we take a smaller picture. We say it ourselves, or you see lines where the side changes.
                float small = log2(max(0.001, distance(GetCameraPositionWS(), i.world) * 700 / (_ScreenParams.y * _Size)));
                float4 noise = SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, one, small);
                float2 b1 = SAMPLE_TEXTURE2D_LOD(_RipplePic, sampler_RipplePic, one * 1.7, small + 0.8).rg - 0.5;
                float3 bump = float3(0, b1.y, b1.x) * part.x + float3(b1.x, 0, b1.y) * part.y + float3(b1.x, b1.y, 0) * part.z;
                #else
                float3 part = pow(abs(normal), 4); part /= part.x + part.y + part.z;
                float4 nx = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.zy), ny = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.xz), nz = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.xy);
                float2 bx = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, q.zy * 1.7).rg - 0.5, by = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, q.xz * 1.7).rg - 0.5, bz = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, q.xy * 1.7).rg - 0.5;
                float4 noise = nx * part.x + ny * part.y + nz * part.z;
                float3 bump = float3(0, bx.y, bx.x) * part.x + float3(by.x, 0, by.y) * part.y + float3(bz.x, bz.y, 0) * part.z;
                #endif
                float rough = _Detail * (1 - i.made.w);
                if (_Size > 1.5)
                {
                    // Very fine cracks close to you, and big patches far away, so the rocks look real.
                    float2 flat = part.y > max(part.x, part.z) ? q.xz : part.x > part.z ? q.zy : q.xy;
                    #ifndef YETI_LIGHT
                    float near = saturate(1 - distance(GetCameraPositionWS(), i.world) / 90);
                    float2 fine = SAMPLE_TEXTURE2D(_RipplePic, sampler_RipplePic, flat * 7.3).rg - 0.5;
                    bump += (abs(normal.y) > 0.6 ? float3(fine.x, 0, fine.y) : float3(fine.y, fine.x, fine.y)) * near * 0.7;
                    #endif
                    float patches = SAMPLE_TEXTURE2D(_NoisePic, sampler_NoisePic, q.xz * 0.19 + q.y * 0.07).g;
                    colour *= 1 + (patches - 0.5) * 0.7 * rough;
                    colour *= lerp(1, smoothstep(0.15, 0.62, noise.r), 0.45 * rough); // dark cracks
                }
                normal = normalize(normal + bump * rough * 1.6);
                colour *= 1 + (noise.r - 0.5) * 0.75 * rough + (noise.a - 0.5) * 0.45 * rough;

                // Snow lies on top of things.
                float snow = saturate((normal.y - 0.62 + (noise.g - 0.5) * 0.5) * 6) * i.made.y;
                colour = lerp(colour, float3(0.90, 0.94, 1.0), snow);
                float shiny = lerp(i.made.x, 0.25, snow), metal = i.made.w * (1 - snow);

                // Close to the water everything is wet and dark.
                float wet = _Size < 1.5 ? 0 : saturate(1 - (i.world.y - 0.4 - noise.g * 1.6) * 1.2) * (1 - saturate(i.made.z));
                colour *= 1 - wet * 0.38; shiny = max(shiny, wet * 0.6);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float corner = 1; // corners get less light
                #if defined(_SCREEN_SPACE_OCCLUSION)
                corner = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.position), false).indirectAmbientOcclusion;
                #endif
                float facing = saturate(dot(normal, view));
                float3 result;
                if (_Size < 1.5)
                {
                    // ---- A vehicle. shiny > 0.7 = painted: colour below, and a layer of clear lacquer on top. Under 0.45 = rubber or plastic.
                    float painted = smoothstep(0.62, 0.8, i.made.x) * (1 - metal), rubber = 1 - smoothstep(0.35, 0.6, i.made.x);
                    corner *= lerp(0.45, 1, saturate(normal.y * 0.55 + 0.62)) * lerp(0.55, 1, saturate((i.spot.y + 0.35) * 1.6)); // under the hull it is dark
                    // Small drops of water sit on it.
                    float3 dn = normal;
                    float wetDots = noise.b * noise.b;
                    dn = normalize(normal + bump * (0.012 + 0.16 * smoothstep(0.62, 0.8, wetDots)) * (1 - 0.6 * rubber));
                    float straight = saturate(dot(normal, sun.direction)), light = straight * sun.shadowAttenuation;
                    float3 ground = SampleSH(normal) * corner;
                    float roughBase = lerp(lerp(0.46, 0.30, metal), 0.72, rubber * (1 - metal));
                    float3 straightBack = lerp(0.04, colour, metal);
                    float3 body = colour * (1 - metal) * (sun.color * light * 0.92 + ground);
                    // Little flakes of metal in the paint glitter when you move.
                    #ifndef YETI_LIGHT
                    float flake = frac(sin(dot(floor(i.spot * 260), float3(12.98, 78.23, 37.72))) * 43758.5);
                    body *= 1 + painted * (flake - 0.45) * 0.10 * saturate(4 / max(1, distance(GetCameraPositionWS(), i.world)));
                    #endif
                    body *= lerp(1, lerp(0.72, 1.12, facing), painted); // at the sides the colour is deeper
                    float3 mirror = reflect(-view, dn);
                    float3 soft = SampleSH(mirror) * 1.1;
                    float3 clear1 = Around(mirror, _SkyLow.rgb * 0.5);
                    float3 seen = lerp(clear1, soft, saturate(roughBase * 1.25 - 0.2));
                    result = body + sun.color * straightBack * Shine(normal, view, sun.direction, roughBase) * light;
                    result += seen * Fresnel(straightBack, facing) * corner * lerp(1, 0.35, rubber);
                    // The lacquer: it mirrors the sky and the clouds.
                    float coat = painted * (0.11 + 0.89 * pow(1 - facing, 4)) + (i.made.x > 0.97 ? 0.10 : 0);
                    result = lerp(result, clear1, saturate(coat) * lerp(0.6, 1, corner));
                    result += sun.color * Shine(dn, view, sun.direction, 0.11) * 0.07 * painted * light;
                }
                else
                {
                    // ---- Land: rocks, ice, sand, wood
                    float straight = saturate(dot(normal, sun.direction)), light = straight * sun.shadowAttenuation;
                    float hollow = lerp(1, 0.62 + 0.55 * noise.r, saturate(rough)); // in the cracks it is darker
                    float3 ground = SampleSH(normal) * corner * hollow;
                    float3 mirror = reflect(-view, normal);
                    float3 sky = SkyColour(mirror);
                    float roughNow = lerp(0.85, 0.16, saturate(shiny));
                    float mirrorPart = lerp(0.04 + 0.6 * pow(1 - facing, 5), 0.75, metal) * shiny * corner;
                    result = colour * (1 - metal * 0.75) * (sun.color * light + ground);
                    // Snow and ice: light goes a little into it and comes out again, blue.
                    float ice = saturate(snow + saturate(i.made.x - 0.45) * saturate(colour.b - colour.r) * 3);
                    result += colour * float3(0.55, 0.78, 1) * sun.color * ice * saturate(0.35 - dot(normal, sun.direction) * 0.5) * 0.30;
                    result += sky * lerp(float3(1, 1, 1), colour, metal) * mirrorPart;
                    result += sun.color * Shine(normal, view, sun.direction, roughNow) * lerp(0.04, 0.5, metal) * light * saturate(shiny * 1.5);
                    #ifndef YETI_LIGHT
                    // Single grains of snow glitter.
                    float grain = frac(sin(dot(floor(i.world * 34), float3(12.98, 78.23, 37.72))) * 43758.5);
                    result += sun.color * step(0.9992, grain) * snow * light * saturate(1 - distance(GetCameraPositionWS(), i.world) / 45) * 2.2 * saturate(sin(grain * 9000 + dot(view, float3(40, 31, 27))));
                    #endif
                }
                result += i.colour.rgb * max(0, i.made.z);
                return float4(clamp(Haze(result, i.fog, i.world), 0, 40), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
