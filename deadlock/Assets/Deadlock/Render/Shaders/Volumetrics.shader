// Fumaça de granada marchada em 3D, sol na poeira do ar e brilho das luzes dos efeitos, em resolução reduzida. Depois, composição, cegueira e água na lente.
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
            float4 _DL_SmokeKind[MAX_SMOKE]; // rgb cor, w 1 é pó de extintor
            float4 _DL_HoleA[MAX_HOLES], _DL_HoleB[MAX_HOLES]; // xyz ponta, w raio | xyz ponta, w força
            int _DL_SmokeCount, _DL_HoleCount;
            float4 _DL_Air;                  // x sol no pó, y brilho das luzes, z quadro do ruído, w alcance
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
                float r = length(float3(q.x, max(q.y - _DL_SmokeLook[i].w * 1.35, 0) * 1.35 + min(q.y, 0) * 2, q.z)) / R;
                if (r >= 1 || q.y < -0.35) return 0;
                float c = _DL_SmokeLook[i].w; float3 g = float3(q.x / (c * 16) + 0.5, (q.y + c * 0.35) / (c * 10), q.z / (c * 16) + 0.5);
                g.z = (clamp(g.z * 16, 0.5, 15.5) + _DL_SmokeLook[i].z * 16) / 64;
                float fill = SAMPLE_TEXTURE3D_LOD(_DL_SmokeCells, sampler_DL_SmokeCells, g, 0).r;
                return smoothstep(0.08, 0.6, fill) * smoothstep(1.0, 0.68, r);
            }
            float Cloud(float3 w) { return SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, w, 0).r; }
            // Pó: rolos redondos com vinco entre eles, que crescem junto com a nuvem. Some se desfiando, primeiro no alto, e não por transparência.
            float Powder(int i, float3 p, bool fine, out float n, out float hgt)
            {
                float t = _DL_SmokeLook[i].y, left = _DL_SmokeLook[i].x; float3 w = (p - _DL_Smoke[i].xyz) * (0.72 / _DL_Smoke[i].w) + _DL_SmokeLook[i].z * 0.37 + float3(0.017, -0.026, 0.012) * t;
                n = Cloud(w);
                if (fine)
                {
                    float roll = saturate(abs(Cloud(w * 2.3 + (n - 0.5) * float3(0.5, 0.7, -0.45) - float3(0, 0.035, 0) * t) * 2 - 1) * 2.4), wisp = 0.5;
                #if defined(DL_MED) || defined(DL_HIGH)
                    wisp = Cloud(w * 6.3 + roll * 0.16 + float3(0.02, -0.05, 0.03) * t);
                #endif
                    n = n * 0.42 + roll * 0.3 + wisp * 0.28;
                }
                float s = Shape(i, p, n, hgt); if (s <= 0) return 0;
                return saturate((s * 1.95 - (1 - n) * 1.7 - (1 - left) * 1.2 - saturate(hgt) * saturate(t * 0.14) * 0.55) * 1.7) * saturate(left * 5);
            }
            float Density(int i, float3 p, bool fine, out float hgt)
            {
                float d, n;
                [branch] if (_DL_SmokeKind[i].w > 0.5) { d = Powder(i, p, fine, n, hgt); if (d <= 0) return 0; }
                else
                {
                float t = _DL_SmokeLook[i].y; float3 w = p * 0.155 + float3(0.013, -0.035, 0.009) * t + _DL_SmokeLook[i].z * 0.37;
                n = Cloud(w);
                if (fine)
                {
                    float m = SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, w * 2.9 + n * 0.25 - float3(0, 0.05, 0) * t, 0).r;
                #if defined(DL_HIGH)
                    m = m * 0.7 + SAMPLE_TEXTURE3D_LOD(_DL_Cloud3D, sampler_DL_Cloud3D, w * 7.3 + m * 0.2, 0).r * 0.3;
                #endif
                    n = n * 0.5 + m * 0.5;
                }
                float s = Shape(i, p, n, hgt); if (s <= 0) return 0;
                d = saturate(s * 1.9 - (1 - n) * 1.45) * _DL_SmokeLook[i].x;
                }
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
                    float st = (t1 - t0) / STEPS, size = _DL_SmokeLook[k].w * 1.5;
                    // Luz da sala no meio do trecho: de cima, de baixo e do lado de quem olha.
                    float3 mid = eye + dir * (t0 + min(far, t1)) * 0.5, over = normalize(float3(0, 1, 0) - dir * 0.55);
                    float3 up = DLAmbient(mid, float3(0, 1, 0), _DL_SmokeAmb[k * 2].rgb), down = DLAmbient(mid, float3(0, -1, 0), _DL_SmokeAmb[k * 2 + 1].rgb), front = DLAmbient(mid, -dir, lerp(_DL_SmokeAmb[k * 2 + 1].rgb, _DL_SmokeAmb[k * 2].rgb, 0.5));
                    [loop] for (int s = 0; s < STEPS; s++)
                    {
                        float t = t0 + (s + jit) * st, h; if (t >= far) break; float3 p = eye + dir * t;
                        float d = Density(k, p, true, h); if (d <= 0.002) continue;
                        float a = 1 - exp(-d * SIGMA * st);
                        // Sombra própria: poucas amostras rumo ao sol, só onde ele bate, e rumo ao alto, que dá volume também em lugar fechado.
                        float od = 0, hh, sun = SunAt(p);
                        [branch] if (sun > 0.01)
                        {
                    #if defined(DL_MED) || defined(DL_HIGH)
                        od = Density(k, p + sunDir * 0.30, true, hh) * 0.45 + Density(k, p + sunDir * 0.85, false, hh) * 0.75 + Density(k, p + sunDir * 1.9, false, hh) * 1.2;
                    #else
                        od = Density(k, p + sunDir * 0.7, false, hh) * 1.1;
                    #endif
                        }
                    #if defined(DL_MED) || defined(DL_HIGH)
                        float shade = Density(k, p + over * 0.2 * size, true, hh) * 0.75 + Density(k, p + over * 0.65 * size, false, hh) * 0.9;
                    #else
                        float shade = Density(k, p + over * 0.4 * size, false, hh) * 1.3;
                    #endif
                        shade = exp(-shade * 1.5) * 0.68 + 0.32;
                        float lit = exp(-od * 2.1) * 0.72 + exp(-od * 0.45) * 0.28;
                        float3 L = _MainLightColor.rgb * sun * lit * ph * 0.42; // mesmo brilho de uma parede clara
                        float top = saturate(h * 1.15 + 0.12), core = lerp(1.0, 0.7, saturate(d * 1.2) * (1 - top * 0.6));
                        L += (lerp(down, up, top) * 0.6 + front * 0.5) * core * shade;
                        [loop] for (int f = 0; f < _DL_FxLightCount; f++) { float3 v = _DL_FxLightPos[f].xyz - p; float d2 = dot(v, v); L += _DL_FxLightCol[f].rgb * FxFalloff(d2, _DL_FxLightPos[f].w) * exp(-sqrt(d2) * 0.9) * 0.8; }
                        col += tr * a * L * _DL_SmokeKind[k].rgb; tr *= 1 - a;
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
        Pass
        {
            // Água e neve na lente. Só os pixels cobertos por gota ou floco são redesenhados; o resto é descartado.
            Name "Lens"
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            TEXTURE2D_X(_LensSrc); float4 _Lens; // x água, y neve, z relógio, w 1 sem escorrer
            float _LensAspect;
            // Coordenadas em alturas de tela; v = 0 é a borda de baixo.

            struct Hit { float cover; float2 from; float gain; float flake; };

            float3 Rand(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yxz + 33.33); return frac((q.xxy + q.yzz) * q.zyx); }

            // O meio da tela fica quase limpo e a mira nunca é coberta.
            float Clearance(float2 p)
            {
                float2 uv = float2(p.x / _LensAspect, p.y) - 0.5;
                return lerp(0.18, 1.0, smoothstep(0.17, 0.52, length(uv))) * smoothstep(0.07, 0.17, length(float2(uv.x * _LensAspect, uv.y)));
            }

            void Keep(inout Hit h, float cover, float2 from, float gain, float flake)
            {
                if (cover <= h.cover) return;
                h.cover = cover; h.from = from; h.gain = gain; h.flake = flake;
            }

            // Gota: lente que inverte o que está atrás, borda macia, clara embaixo e escura em cima.
            void Drop(inout Hit h, float2 p, float2 c, float2 r, float power, float alpha)
            {
                float2 q = (p - c) / r;
                q.y *= q.y > 0 ? 1.12 : 0.92; q.x *= 1 + 0.18 * q.y;
                float d = length(q);
                float cover = smoothstep(1.0, 0.62, d) * alpha;
                if (cover <= 0) return;
                float gain = 1.0 + 0.75 * saturate(-q.y) * smoothstep(0.2, 0.75, d) - 0.6 * smoothstep(0.4, 1.0, d) * saturate(q.y + 0.45) + 0.9 * smoothstep(0.2, 0.06, length(q - float2(-0.28, 0.34)));
                Keep(h, cover, c - (p - c) * power * (0.6 + 0.6 * d), gain, 0);
            }

            // Gotas paradas: cada célula tem uma por vez, que surge, fica, encolhe e volta em outro lugar.
            void Still(inout Hit h, float2 p, float size, float amount, float seed)
            {
                float2 cell = floor(p / size);
                float3 a = Rand(cell + seed);
                float life = _Lens.z / (4.0 + 6.0 * a.x) + a.y;
                float3 b = Rand(cell * 1.7 + seed + floor(life) * 7.31);
                float phase = frac(life);
                float show = smoothstep(b.z, b.z + 0.15, amount * 0.62);
                if (show <= 0) return;
                float radius = size * lerp(0.13, 0.32, a.z * a.z) * (1.0 - 0.45 * smoothstep(0.5, 1.0, phase));
                float2 c = (cell + lerp(0.34, 0.66, b.xy)) * size;
                float alpha = show * smoothstep(0.0, 0.03, phase) * smoothstep(1.0, 0.8, phase) * Clearance(c);
                Drop(h, p, c, float2(radius, radius * (1.0 + 0.3 * b.x)), 1.6, alpha);
            }

            float PathX(float y, float centre, float3 a) { return centre + 0.018 * sin(y * (9.0 + 8.0 * a.x) + a.y * 6.28) + 0.007 * sin(y * (31.0 + 20.0 * a.z) + a.x * 6.28); }

            // Gotas que escorrem: param, arrancam, serpenteiam e deixam um rastro que afina e solta gotinhas.
            void Running(inout Hit h, float2 p, float amount)
            {
                const float width = 0.13;
                float column = floor(p.x / width);
                float3 a = Rand(float2(column, 17.0));
                float life = _Lens.z / (5.0 + 6.0 * a.x) + a.y;
                float3 b = Rand(float2(column * 3.1, floor(life)));
                float show = smoothstep(b.x, b.x + 0.12, (amount - 0.2) * 0.95);
                if (show <= 0) return;
                float phase = frac(life), beats = 6.2831853 * (3.0 + floor(b.y * 3.0));
                float gone = phase + 0.92 * sin(phase * beats) / beats; // avança aos arrancos e nunca volta
                float start = lerp(0.55, 1.15, b.z);
                float head = start - gone * (start + 0.3);
                float centre = (column + 0.5) * width;
                float radius = lerp(0.012, 0.022, a.z);
                float2 c = float2(PathX(head, centre, a), head);
                float born = show * smoothstep(0.0, 0.06, phase);
                Drop(h, p, c, float2(radius, radius * 1.4), 1.9, born * Clearance(c));

                float above = p.y - head, len = min(0.28, start - head);
                if (above <= 0 || above >= len) return;
                float fade = 1.0 - above / len, x = PathX(p.y, centre, a), dx = p.x - x;
                float half_ = radius * 0.55 * fade;
                float trail = smoothstep(half_, half_ * 0.3, abs(dx)) * fade * 0.75 * born * Clearance(p);
                if (trail > 0) Keep(h, trail, float2(x - dx * 1.8, p.y + 0.008), 1.06, 0);
                float k = floor(p.y / 0.032);
                float3 r = Rand(float2(column + 5.0, k));
                float y = (k + 0.3 + 0.4 * r.x) * 0.032;
                if (y <= head + radius * 2.0 || r.y > 0.65) return;
                float2 bead = float2(PathX(y, centre, a) + (r.z - 0.5) * radius, y);
                float br = radius * lerp(0.22, 0.45, r.y) * sqrt(fade);
                Drop(h, p, bead, float2(br, br), 1.6, born * Clearance(bead));
            }

            // Neve: o floco pousa, derrete e vira gotinha.
            void Flakes(inout Hit h, float2 p, float size, float amount, float seed)
            {
                float2 cell = floor(p / size);
                float3 a = Rand(cell + seed);
                float life = _Lens.z / (3.0 + 3.0 * a.x) + a.y;
                float3 b = Rand(cell * 2.3 + seed + floor(life) * 3.77);
                float phase = frac(life);
                float show = smoothstep(b.z, b.z + 0.15, amount * 0.5);
                if (show <= 0) return;
                float radius = size * lerp(0.14, 0.27, a.z);
                float2 c = (cell + lerp(0.32, 0.68, b.xy)) * size;
                float alpha = show * Clearance(c);
                float melt = smoothstep(0.3, 0.62, phase);
                float2 v = (p - c) / (radius * (1.0 - 0.25 * melt));
                float d = length(v), turn = atan2(v.y, v.x);
                // Floco fora de foco: um punhado de neve torto e macio, que encolhe conforme derrete.
                float arm = 0.7 + 0.14 * sin(turn * 2.0 + a.x * 6.28) + 0.1 * sin(turn * 3.0 + b.y * 6.28) + 0.06 * sin(turn * 7.0 + a.y * 6.28);
                float flake = smoothstep(arm, arm * 0.12, d) * alpha * (1.0 - melt) * smoothstep(0.0, 0.04, phase);
                if (flake > 0) Keep(h, flake * 0.85, p + v * radius * 0.5, 1.0, 1);
                Drop(h, p, c, float2(radius, radius) * 0.62, 1.6, alpha * melt * smoothstep(1.0, 0.78, phase));
            }

            half3 Taken(float2 p) { return SAMPLE_TEXTURE2D_X_LOD(_LensSrc, sampler_LinearClamp, float2(p.x / _LensAspect, p.y), 0).rgb; }

            half4 frag(V i) : SV_Target
            {
                float2 p = float2(i.uv.x * _LensAspect, i.uv.y);
                Hit h; h.cover = 0; h.from = p; h.gain = 1; h.flake = 0;
                if (_Lens.x > 0.01)
                {
                    Still(h, p, 0.105, _Lens.x * 0.8, 0.0);
                    Still(h, p + 0.031, 0.047, _Lens.x * 0.7, 41.0);
                    if (_Lens.w < 0.5) Running(h, p, _Lens.x);
                }
                if (_Lens.y > 0.01)
                {
                    Flakes(h, p, 0.115, _Lens.y * 0.7, 83.0);
                    Flakes(h, p + 0.043, 0.067, _Lens.y * 0.45, 127.0);
                }
                clip(h.cover - 0.004);
                // Fora de foco: quatro amostras ao redor do ponto refratado.
                const float o = 0.0035;
                half3 col = (Taken(h.from + float2(o, o * 0.4)) + Taken(h.from - float2(o, o * 0.4)) + Taken(h.from + float2(-o * 0.4, o)) + Taken(h.from - float2(-o * 0.4, o))) * 0.25;
                col *= h.gain;
                if (h.flake > 0.5)
                {
                    // Branco na luz da cena: a claridade vem do que está em volta, então no escuro o floco é escuro.
                    half3 around = (Taken(p + float2(0.07, 0.05)) + Taken(p + float2(-0.07, 0.05)) + Taken(p + float2(0, -0.08))) / 3;
                    half light = saturate(dot(around, half3(0.2126, 0.7152, 0.0722)) * 1.5 + 0.02);
                    col = max(col, half3(0.9, 0.93, 0.98) * light);
                }
                return half4(col, h.cover);
            }
            ENDHLSL
        }
        Pass
        {
            // Visor noturno: a luz da cena amplificada em tom de fósforo, ainda em HDR para o brilho do pós pegar o que estoura.
            Name "Night"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            TEXTURE2D_X(_NightSrc); float4 _Night; // x mistura, y ganho, z 1 reduz efeitos

            float Light(float2 uv) { return dot(SAMPLE_TEXTURE2D_X_LOD(_NightSrc, sampler_LinearClamp, uv, 0).rgb, float3(0.3, 0.55, 0.15)); }

            half4 frag(V i) : SV_Target
            {
                float3 c = SAMPLE_TEXTURE2D_X_LOD(_NightSrc, sampler_LinearClamp, i.uv, 0).rgb;
                float l = dot(c, float3(0.3, 0.55, 0.15));
                // Halo em volta das luzes fortes, sem depender do brilho do nível gráfico.
                float2 r = float2(_ScreenParams.y / _ScreenParams.x, 1) * 0.012;
                float halo = max(Light(i.uv + float2(r.x, 0)) - 1.1, 0) + max(Light(i.uv - float2(r.x, 0)) - 1.1, 0) + max(Light(i.uv + float2(0, r.y)) - 1.1, 0) + max(Light(i.uv - float2(0, r.y)) - 1.1, 0)
                    + max(Light(i.uv + r * 1.8) - 1.1, 0) + max(Light(i.uv - r * 1.8) - 1.1, 0) + max(Light(i.uv + float2(r.x, -r.y) * 1.8) - 1.1, 0) + max(Light(i.uv + float2(-r.x, r.y) * 1.8) - 1.1, 0);
                halo = min(halo * 0.09, 1.2) * (1 - 0.7 * _Night.z);
                float a = l * _Night.y;
                float m = a / (1 + a * 0.85) + 0.006 + halo;
                float3 n = float3(0.22, 1.0, 0.36) * m + float3(0.55, 0.25, 0.5) * max(m - 0.75, 0);
                return half4(lerp(c, n, _Night.x), 1);
            }
            ENDHLSL
        }
        Pass
        {
            // Por cima do pós: tubos, granulado e apagões. Só multiplica e soma, sem copiar a tela.
            Name "NightOver"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 _NightOver; // x apagado, y tubos, z granulado, w relógio
            float _LensAspect;

            float Noise(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

            half4 frag(V i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(_LensAspect, 1);
                // Dois tubos lado a lado, com a borda macia.
                float d = length(float2(max(abs(p.x) - 0.3, 0), p.y));
                float inside = smoothstep(0.62, 0.42, d);
                float mask = lerp(1, lerp(0.04, 1, inside), _NightOver.y) * (1 - _NightOver.x);
                float2 cell = floor(i.cs.xy * 0.5) + _NightOver.w * float2(17, 59);
                float g = Noise(cell) - 0.5;
                float keep = mask * (1 - max(-g, 0) * _NightOver.z * 2);
                float3 add = float3(0.25, 1.0, 0.4) * max(g, 0) * _NightOver.z * 0.14 * mask;
                return half4(add, keep);
            }
            ENDHLSL
        }
    }
}
