// Fumaça de granada marchada em 3D, sol na poeira do ar e brilho das luzes dos efeitos, em resolução reduzida. Depois, composição e cegueira.
Shader "Hidden/Deadlock/Volumetrics"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(uint id : SV_VertexID) { V o; o.cs = GetFullScreenTriangleVertexPosition(id); o.uv = GetFullScreenTriangleTexCoord(id); return o; }
        ENDHLSL

        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ DL_MED DL_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "FxLight.hlsl"
            #define MAX_SMOKE 4
            #define MAX_HOLES 12
            TEXTURE3D(_DL_Cloud3D); SAMPLER(sampler_DL_Cloud3D);
            TEXTURE3D(_DL_SmokeCells); SAMPLER(sampler_DL_SmokeCells);
            float4 _DL_Smoke[MAX_SMOKE];     // xyz base do centro, w raio
            float4 _DL_SmokeLook[MAX_SMOKE]; // x força, y idade, z fatia do volume, w célula
            float4 _DL_SmokeAmb[MAX_SMOKE * 2];
            float4 _DL_HoleA[MAX_HOLES], _DL_HoleB[MAX_HOLES]; // xyz ponta, w raio | xyz ponta, w força
            int _DL_SmokeCount, _DL_HoleCount;
            float4 _DL_Air;                  // x sol no pó, y brilho das luzes, z quadro do ruído, w alcance
            float4 _DL_SmokeTint;
            #if defined(DL_HIGH)
                #define STEPS 30
                #define AIR 20
            #elif defined(DL_MED)
                #define STEPS 20
                #define AIR 12
            #else
                #define STEPS 13
                #define AIR 0
            #endif
            #if defined(DL_MED) || defined(DL_HIGH)
                #define SIGMA 3.4
            #else
                #define SIGMA 6.0 // passo largo: mais opaca, para o Low não ver através
            #endif

            // `n` encolhe a nuvem aos caroços, sem nunca passar do que a simulação encheu.
            float Shape(int i, float3 p, float n, out float hgt)
            {
                float3 q = p - _DL_Smoke[i].xyz; float R = _DL_Smoke[i].w; hgt = q.y / R; q *= 1 + max(0, 0.72 - n) * 0.55;
                float r = length(float3(q.x, max(q.y - 0.9, 0) * 1.35 + min(q.y, 0) * 2, q.z)) / R;
                if (r >= 1 || q.y < -0.35) return 0;
                float c = _DL_SmokeLook[i].w; float3 g = float3(q.x / (c * 16) + 0.5, (q.y + c * 0.35) / (c * 10), q.z / (c * 16) + 0.5);
                g.z = (clamp(g.z * 16, 0.5, 15.5) + _DL_SmokeLook[i].z * 16) / 64;
                float fill = SAMPLE_TEXTURE3D_LOD(_DL_SmokeCells, sampler_DL_SmokeCells, g, 0).r;
                return smoothstep(0.08, 0.6, fill) * smoothstep(1.0, 0.68, r);
            }
            float Density(int i, float3 p, bool fine, out float hgt)
            {
                float t = _DL_SmokeLook[i].y; float3 w = p * 0.155 + float3(0.013, -0.035, 0.009) * t + _DL_SmokeLook[i].z * 0.37;
                float n = SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, w, 0).r;
                if (fine)
                {
                    float m = SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, w * 2.9 + n * 0.25 - float3(0, 0.05, 0) * t, 0).r;
                #if defined(DL_HIGH)
                    m = m * 0.7 + SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, w * 7.3 + m * 0.2, 0).r * 0.3;
                #endif
                    n = n * 0.5 + m * 0.5;
                }
                float s = Shape(i, p, n, hgt); if (s <= 0) return 0;
                float d = saturate(s * 1.9 - (1 - n) * 1.45) * _DL_SmokeLook[i].x;
                [loop] for (int h = 0; h < _DL_HoleCount; h++)
                {
                    float3 a = _DL_HoleA[h].xyz, ab = _DL_HoleB[h].xyz - a; float k = saturate(dot(p - a, ab) / max(dot(ab, ab), 1e-4));
                    d *= 1 - _DL_HoleB[h].w * smoothstep(1.0, 0.35, distance(p, a + ab * k) / _DL_HoleA[h].w + (n - 0.5) * 0.8);
                }
                return d;
            }
            float Phase(float c, float g) { float g2 = g * g; return (1 - g2) / pow(max(1e-3, 1 + g2 - 2 * g * c), 1.5); }

            half4 frag(V i) : SV_Target
            {
                float raw = SampleSceneDepth(i.uv);
            #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
                float3 eye = _WorldSpaceCameraPos, end = ComputeWorldSpacePosition(i.uv, raw, UNITY_MATRIX_I_VP), dir = end - eye;
                float far = length(dir); dir /= far;
                float jit = InterleavedGradientNoise(i.cs.xy, (int)_DL_Air.z); if (_DL_Air.z < 1) jit = 0.5 + (jit - 0.5) * 0.7; // sem acumulação, o ruído ficaria à vista
                float3 sunDir = _MainLightPosition.xyz; float cosT = dot(dir, sunDir);
                float ph = lerp(0.9, Phase(cosT, 0.55) * 0.5 + Phase(cosT, -0.2) * 0.5, 0.75);
                float3 col = 0; float tr = 1;

                [loop] for (int k = 0; k < _DL_SmokeCount; k++)
                {
                    // Nuvens já ordenadas da mais perto para a mais longe.
                    float R = _DL_Smoke[k].w; float3 c = _DL_Smoke[k].xyz + float3(0, 0.35 * R, 0), oc = eye - c; float b = dot(oc, dir), q = dot(oc, oc) - R * R * 1.12;
                    float disc = b * b - q; if (disc <= 0) continue; disc = sqrt(disc);
                    float t0 = max(0, -b - disc), t1 = -b + disc; if (min(far, t1) <= t0) continue;
                    // Passo igual com ou sem objeto no meio: senão a silhueta de quem está dentro aparece na fumaça.
                    float st = (t1 - t0) / STEPS;
                    [loop] for (int s = 0; s < STEPS; s++)
                    {
                        float t = t0 + (s + jit) * st, h; if (t >= far) break; float3 p = eye + dir * t;
                        float d = Density(k, p, true, h); if (d <= 0.002) continue;
                        float a = 1 - exp(-d * SIGMA * st);
                        // Sombra própria: poucas amostras rumo ao sol.
                        float od = 0, hh;
                    #if defined(DL_MED) || defined(DL_HIGH)
                        od = Density(k, p + sunDir * 0.30, true, hh) * 0.45 + Density(k, p + sunDir * 0.85, false, hh) * 0.75 + Density(k, p + sunDir * 1.9, false, hh) * 1.2;
                    #else
                        od = Density(k, p + sunDir * 0.7, false, hh) * 1.1;
                    #endif
                        float lit = exp(-od * 2.1) * 0.72 + exp(-od * 0.45) * 0.28;
                        float3 L = _MainLightColor.rgb * SunAt(p) * lit * ph * 0.42; // mesmo brilho de uma parede clara
                        float top = saturate(h * 1.15 + 0.12), core = lerp(1.0, 0.45, saturate(d * 1.2) * (1 - top * 0.6));
                        L += lerp(_DL_SmokeAmb[k * 2 + 1].rgb, _DL_SmokeAmb[k * 2].rgb, top) * core;
                        [loop] for (int f = 0; f < _DL_FxLightCount; f++) { float3 v = _DL_FxLightPos[f].xyz - p; float d2 = dot(v, v); L += _DL_FxLightCol[f].rgb * FxFalloff(d2, _DL_FxLightPos[f].w) * exp(-sqrt(d2) * 0.9) * 0.8; }
                        col += tr * a * L * _DL_SmokeTint.rgb; tr *= 1 - a;
                        if (tr < 0.01) { tr = 0; break; }
                    }
                    if (tr <= 0) break;
                }

                float3 air = 0;
            #if AIR > 0 && (defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE))
                if (_DL_Air.x > 0)
                {
                    float L = min(far, _DL_Air.w), sum = 0, st = L / AIR;
                    [loop] for (int s = 0; s < AIR; s++)
                    {
                        float t = (s + jit) * st; float3 p = eye + dir * t;
                        float n = SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, p * 0.06 + _Time.y * float3(0.003, -0.002, 0.004), 0).r;
                        sum += SunAt(p) * (0.35 + 1.3 * n) * st * exp(-t * 0.02);
                    }
                    air += _MainLightColor.rgb * sum * _DL_Air.x * (0.25 + 0.75 * Phase(cosT, 0.6));
                }
            #endif
                // Halo das luzes dos efeitos no pó: integral fechada de 1/d² ao longo do raio.
                [loop] for (int f = 0; f < _DL_FxLightCount; f++)
                {
                    float3 v = _DL_FxLightPos[f].xyz - eye; float b = dot(v, dir), h = sqrt(max(dot(v, v) - b * b, 0.02));
                    air += _DL_FxLightCol[f].rgb * (atan((far - b) / h) - atan(-b / h)) / h * _DL_Air.y * saturate(1 - h / _DL_FxLightPos[f].w);
                }
                col += air * lerp(tr, 1, 0.35);
                return half4(min(col, 60), tr);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Composite"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ DL_MED DL_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D_X(_VolTex); float4 _VolSize; // xy tamanho, zw 1/tamanho
            float Eye(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            half4 frag(V i) : SV_Target
            {
                // Média das quatro vizinhas pesada pela profundidade: a fumaça não vaza na quina.
                float2 p = i.uv * _VolSize.xy - 0.5, f = frac(p), b = (floor(p) + 0.5) * _VolSize.zw; float z = Eye(i.uv);
                float4 w; half4 sum = 0; float tot = 0;
            #if defined(DL_MED) || defined(DL_HIGH)
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 o = float2(k & 1, k >> 1), u = b + o * _VolSize.zw; float2 g = lerp(1 - f, f, o);
            #else
                // Sem acumulação temporal, a janela larga é que come o ruído.
                [unroll] for (int k = 0; k < 16; k++)
                {
                    float2 o = float2(k & 3, k >> 2) - 1, u = b + o * _VolSize.zw; float2 g = max(0.02, 1 - abs(o - f) / 2.1);
            #endif
                    float e = g.x * g.y * (1e-3 + 1 / (0.02 + abs(Eye(u) - z) / z * 12));
                    sum += SAMPLE_TEXTURE2D_X_LOD(_VolTex, sampler_PointClamp, u, 0) * e; tot += e;
                }
                return sum / tot;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Blind"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            TEXTURE2D_X(_Ghost); float4 _Blind; // x branco, y imagem queimada, z cor de fundo que sobra
            half4 frag(V i) : SV_Target
            {
                half3 g = SAMPLE_TEXTURE2D_X_LOD(_Ghost, sampler_LinearClamp, i.uv, 0).rgb; g = g / (1 + g);
                half3 c = half3(1.0, 0.985, 0.95) * _Blind.x * 2.6 + (1 - g) * half3(0.9, 0.95, 0.85) * _Blind.y;
                return half4(c, _Blind.z);
            }
            ENDHLSL
        }
    }
}
