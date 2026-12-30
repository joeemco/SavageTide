// Moves the water behind the vehicles. This is a small picture of the water from above, and we make it new all the time.
// r = how high is the water now, g = how high was it a moment ago, b = foam, a = the shadow under a hull.
// Every dot looks at its neighbours: is their water higher? Then my water goes up too. That makes real waves that grow, meet and fade away!
Shader "Hidden/Yeti Race/Wake"
{
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            TEXTURE2D(_Old); TEXTURE2D(_NoisePic); SAMPLER(sampler_NoisePic);
            float4 _Step;     // x = how fast the waves go, y = how much stays, z = how much foam stays, w = dots
            float4 _Moved;    // the picture moved so many dots, because the camera moved
            float4 _WakeArea; // xy = corner, z = size
            float4 _Hull[24], _HullMuch[24]; // the line that a hull made: from xy to zw. much: x = push, y = foam, z = how wide, w = shadow
            float _HullCount;

            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output Vertex(uint id : SV_VertexID)
            {
                Output o; o.uv = float2((id << 1) & 2, id & 2);
                o.position = float4(o.uv * 2 - 1, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.uv.y = 1 - o.uv.y;
                #endif
                return o;
            }

            float4 Get(int2 dot1)
            {
                if (any(dot1 < 1) || any(dot1 >= (int)_Step.w - 1)) return 0;
                return LOAD_TEXTURE2D(_Old, dot1);
            }

            float4 Fragment(Output i) : SV_Target
            {
                int2 me = int2(i.uv * _Step.w) + (int2)_Moved.xy;
                float4 c = Get(me), l = Get(me - int2(1, 0)), r = Get(me + int2(1, 0)), d = Get(me - int2(0, 1)), u = Get(me + int2(0, 1));
                float4 c1 = Get(me + int2(1, 1)), c2 = Get(me + int2(-1, 1)), c3 = Get(me + int2(1, -1)), c4 = Get(me + int2(-1, -1));
                float curve = (l.r + r.r + d.r + u.r) * 0.6667 + (c1.r + c2.r + c3.r + c4.r) * 0.16667 - c.r * 3.33333;
                float high = c.r + (c.r - c.g) * _Step.y + curve * _Step.x;
                high *= 0.9985;
                float foam = lerp(c.b, (l.b + r.b + d.b + u.b) * 0.25, 0.07) * _Step.z;
                foam += saturate(abs(curve) * 2.5 - 0.16) * 0.10; // steep little waves break and get white

                float2 place = _WakeArea.xy + i.uv * _WakeArea.z;
                float noise = SAMPLE_TEXTURE2D_LOD(_NoisePic, sampler_NoisePic, place / 4.3, 0).b;
                float shadow = 0;
                for (int k = 0; k < (int)_HullCount; k++)
                {
                    float2 a = _Hull[k].xy, b = _Hull[k].zw, ab = b - a;
                    float along = saturate(dot(place - a, ab) / max(0.0001, dot(ab, ab)));
                    float far = length(place - a - ab * along), wide = _HullMuch[k].z, near = far / wide;
                    if (near > 3) continue;
                    high -= _HullMuch[k].x * (1 - near * near) * exp(-near * near); // the hull pushes the water down, and at its sides the water goes up
                    foam = max(foam, _HullMuch[k].y * smoothstep(1.25, 0.25, near + (noise - 0.5) * 0.9));
                    shadow = max(shadow, _HullMuch[k].w * smoothstep(1.5, 0.35, near));
                }
                return float4(clamp(high, -1.2, 1.2), clamp(c.r, -1.2, 1.2), saturate(foam), shadow);
            }
            ENDHLSL
        }
    }
}
