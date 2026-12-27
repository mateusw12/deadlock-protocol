// Chuva, respingo, poeira no ar, cinza e neve de brasa. Tudo nasce no vértice, em volta da câmera: sem partícula na CPU.
Shader "Deadlock/FxWeather"
{
    Properties
    {
        [KeywordEnum(Rain, Splash, Mote, Ash)] _Kind("Tipo", Float) = 0
        [HDR] _Tint("Cor", Color) = (1,1,1,1)
        _Box("Volume (m)", Vector) = (24, 12, 24, 0)
        _Fall("Queda (m/s)", Float) = 11
        _Size("Tamanho (largura, comprimento)", Vector) = (0.004, 0.35, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _KIND_RAIN _KIND_SPLASH _KIND_MOTE _KIND_ASH
            #pragma multi_compile_vertex _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FxLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float4 _Box; float4 _Size; float _Fall;
            CBUFFER_END
            float _DL_WeatherAmount;
            float3 _DL_CamVel;
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float4 sp : TEXCOORD1; float eye : TEXCOORD2; };
            static const float2 Q[6] = { float2(0, 0), float2(0, 1), float2(1, 1), float2(0, 0), float2(1, 1), float2(1, 0) };
            V vert(uint vid : SV_VertexID)
            {
                V o = (V)0; uint id = vid / 6; float2 q = Q[vid % 6]; float3 h = DLHash3(id * 1.37 + 0.5), h2 = DLHash3(id * 2.11 + 9.1);
                o.cs = float4(2, 2, 2, 1); // fora da tela
                if (h2.z > _DL_WeatherAmount) return o;
                float3 cam = _WorldSpaceCameraPos, B = _Box.xyz, w; float3 X, Y; float fade = 1; float t = _Time.y;
            #if defined(_KIND_SPLASH)
                // Cada respingo vive um instante, no chão de verdade, e renasce em outro ponto.
                float rate = 2.6 + h2.x, k = t * rate + h2.y * 37.0, cyc = floor(k), a = frac(k);
                float3 r = DLHash3(id * 0.77 + cyc * 3.3); float2 xz = (r.xy - 0.5) * B.xz;
                xz += cam.xz + normalize(float3(UNITY_MATRIX_V[2].x, 0, UNITY_MATRIX_V[2].z) + 1e-4).xz * -B.x * 0.32;
                float y = DLRoofLod(xz); if (y < -900 || abs(y - cam.y) > 14 || abs(y - DLRoofLod(xz + 0.35)) > 0.3 || abs(y - DLRoofLod(xz - 0.35)) > 0.3) return o; // beira de telhado mistura alturas
                w = float3(xz.x, y + 0.004, xz.y);
                float s = _Size.x * (0.6 + 0.8 * r.z) * (0.35 + 0.9 * a);
                float3 toCam = normalize(cam - w); X = normalize(cross(float3(0, 1, 0), toCam)); Y = float3(0, 1, 0);
                w += X * (q.x - 0.5) * s + Y * q.y * _Size.y * (0.6 + 0.8 * r.z) * sin(a * 3.1416);
                fade = 1.0 - a; o.uv = float2(q.x, q.y); o.c.a = a;
            #else
                float3 vel = float3(0, -_Fall * (0.8 + 0.4 * h2.x), 0);
                #if defined(_KIND_RAIN)
                    vel.xz += _DL_Wind.xz * _DL_Weather.w * 2.2;
                #else
                    vel.xz += _DL_Wind.xz * _DL_Weather.w * 0.35 + float2(sin(t * 0.13 + h.x * 40), cos(t * 0.11 + h.y * 30)) * 0.10;
                    vel.y += sin(t * 0.4 + h.z * 20) * 0.03;
                #endif
                w = h * B + vel * t;
                w = frac((w - cam) / B + 0.5) * B - 0.5 * B + cam;
                float d = distance(w, cam);
                fade = smoothstep(0.35, 1.4, d) * smoothstep(B.x * 0.5, B.x * 0.32, d);
                if (DLRoofLod(w.xz) > w.y - 0.05)
                {
                #if defined(_KIND_RAIN)
                    return o;
                #elif defined(_KIND_ASH)
                    fade *= 0.35 * (1 - _Size.z); // _Size.z 1: neve, que não passa do telhado
                #endif
                }
                float3 look = normalize(w - cam);
                #if defined(_KIND_RAIN)
                    Y = normalize(vel - _DL_CamVel * 0.6); X = normalize(cross(Y, look));
                    float wide = max(_Size.x, d * 0.0009); // nunca mais fina que um pixel
                    fade *= _Size.x / wide * 1.4; fade = min(fade, 1);
                    w += X * (q.x - 0.5) * wide + Y * (q.y - 0.5) * _Size.y * (0.7 + 0.6 * h2.y);
                #else
                    float sp = t * (0.6 + h2.x * 1.8) + h.x * 30; float2 cs = float2(cos(sp), sin(sp));
                    X = UNITY_MATRIX_V[0].xyz; Y = UNITY_MATRIX_V[1].xyz;
                    float2 c = (q - 0.5) * _Size.xy * (0.5 + h2.y * (1 + _Size.z * h2.y)); // neve: poucos flocos grandes entre muitos miúdos
                    #if defined(_KIND_ASH)
                    c.y *= 0.35 + 0.65 * abs(cs.x); c = float2(c.x * cs.x - c.y * cs.y, c.x * cs.y + c.y * cs.x);
                    #else
                    fade *= 0.35 + 0.65 * saturate(sin(sp * 0.7) * 0.5 + 0.5);
                    #endif
                    w += X * c.x + Y * c.y;
                #endif
                o.uv = q;
            #endif
                o.cs = TransformWorldToHClip(w); o.sp = ComputeScreenPos(o.cs); o.eye = -TransformWorldToView(w).z;
                float3 v = normalize(cam - w);
                half3 amb = AmbientAt(w, float3(0, 1, 0)) * 0.75 + AmbientAt(w, -v) * 0.25;
                float g = saturate(dot(-v, _MainLightPosition.xyz));
                #if defined(_KIND_ASH)
                half3 sun = _MainLightColor.rgb * SunAt(w) * 0.6;
                #else
                // Contra a luz a gota e o pó acendem.
                half3 sun = _MainLightColor.rgb * SunAt(w) * (0.12 + 2.6 * pow(g, 12.0));
                #endif
                [loop] for (int i = 0; i < _DL_FxLightCount; i++) { float3 l = _DL_FxLightPos[i].xyz - w; amb += _DL_FxLightCol[i].rgb * FxFalloff(dot(l, l), _DL_FxLightPos[i].w) * 0.4; }
                half fogK = saturate(ComputeFogIntensity(ComputeFogFactor(o.cs.z)));
                #if defined(_KIND_SPLASH)
                o.c.rgb = (amb + sun) * _Tint.rgb * fogK * fade;
                #else
                o.c = half4((amb + sun) * _Tint.rgb * fogK, fade * _Tint.a);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float a; float2 p = i.uv * 2 - 1;
            #if defined(_KIND_RAIN)
                a = saturate(1 - p.x * p.x) * smoothstep(1.0, 0.2, abs(p.y));
            #elif defined(_KIND_SPLASH)
                // Coroa: gotas em arco saindo do ponto.
                float t = i.c.a; a = 0;
                [unroll] for (int k = 0; k < 7; k++)
                {
                    float x = (k - 3) / 3.0; float2 c = float2(x * t, t * (1.6 - 0.5 * abs(x)) * (1 - t * 0.75) * 1.4 * (0.75 + 0.25 * sin(k * 5.1)));
                    a += smoothstep(0.10, 0.02, length((float2(p.x, i.uv.y) - c) * float2(0.6, 1)));
                }
                a = saturate(a) * 0.6 * _Tint.a;
                return half4(i.c.rgb * a, a * 0.5) * SoftFade(i.sp, i.eye, 0.02, 0.2);
            #elif defined(_KIND_ASH)
                a = _Size.z > 0.5 ? smoothstep(1.0, 0.25, length(p) * (1.08 + 0.10 * sin(p.x * p.y * 9.0 + 1.0))) : smoothstep(1.0, 0.55, length(p) + 0.35 * sin(p.x * 5 + p.y * 3)); // neve é redonda e macia; cinza, torta
            #else
                a = smoothstep(1.0, 0.1, length(p)); a *= a;
            #endif
                a *= i.c.a * SoftFade(i.sp, i.eye, 0.15, 0.3);
            #if defined(_KIND_ASH)
                return half4(i.c.rgb * a, a);
            #else
                return half4(i.c.rgb * a, a * 0.25);
            #endif
            }
            ENDHLSL
        }
    }
}
