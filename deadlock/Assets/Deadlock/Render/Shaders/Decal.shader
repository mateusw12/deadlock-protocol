// Marca projetada pela profundidade: furos, riscos, queimado, sangue e pisada na neve. Todas saem em poucas chamadas instanciadas, sem DBuffer.
Shader "Deadlock/Decal"
{
    Properties
    {
        _MapA("Cor e alfa", 2D) = "white" {}
        _MapB("Normal XY, lisura, calor", 2D) = "gray" {}
        [Toggle(_BLOOD)] _Blood("Sangue: brilho molhado", Float) = 0
        _Print("Pisada na neve: forma calculada, sem mapa", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest GEqual
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ DL_MED DL_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FxLight.hlsl"
            TEXTURE2D(_MapA); SAMPLER(sampler_MapA);
            TEXTURE2D(_MapB); SAMPLER(sampler_MapB);
            CBUFFER_START(UnityPerMaterial)
            float _Blood, _Print;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(P)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Cell)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Look)  // x opacidade, y calor, z mancha grande, w giro da peça
                UNITY_DEFINE_INSTANCED_PROP(float4, _Dye)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Edge)  // distância às bordas da peça: +u, -u, +v, -v
            UNITY_INSTANCING_BUFFER_END(P)
            struct V { float4 cs : SV_POSITION; float4 sp : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            /// Sola de bota em metros, y para a frente e x para fora: distância à borda, negativa por dentro.
            float Sole(float2 u)
            {
                float a = (length((u - float2(0.006, 0.058)) / float2(0.052, 0.092)) - 1.0) * 0.052, b = (length((u + float2(0, 0.092)) / float2(0.040, 0.050)) - 1.0) * 0.040;
                float k = saturate(0.5 + 0.5 * (b - a) / 0.045); return lerp(b, a, k) - 0.045 * k * (1.0 - k);
            }
            /// Altura da pisada em metros: fundo calcado, gomos da sola e neve empurrada em volta.
            float Dent(float2 u, float rag)
            {
                float d = Sole(u) + rag, pit = smoothstep(0.008, -0.009, d), lug = smoothstep(-0.5, 0.5, sin(u.y * 230.0 + abs(u.x) * 70.0)) * smoothstep(-0.004, -0.012, d), rim = (d - 0.014) / 0.011;
                return lug * 0.007 - pit * 0.040 + exp(-rim * rim) * 0.012 * (0.5 + rag * 60.0);
            }
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.cs = TransformObjectToHClip(i.p.xyz); o.sp = ComputeScreenPos(o.cs); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 suv = i.sp.xy / i.sp.w;
                float raw = SampleSceneDepth(suv);
            #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
                float3 p = ComputeWorldSpacePosition(suv, raw, UNITY_MATRIX_I_VP);
                float3 q = TransformWorldToObject(p);
                float4 look = UNITY_ACCESS_INSTANCED_PROP(P, _Look), cell = UNITY_ACCESS_INSTANCED_PROP(P, _Cell);
                clip(0.5 - abs(q));
                float4 edge = UNITY_ACCESS_INSTANCED_PROP(P, _Edge); float2 sc; sincos(look.w, sc.x, sc.y);
                float2 r = float2(sc.y * q.x + sc.x * q.y, sc.y * q.y - sc.x * q.x); clip(edge - float4(r.x, -r.x, r.y, -r.y));
                float3 X = normalize(TransformObjectToWorldDir(float3(1, 0, 0), false)), Y = normalize(TransformObjectToWorldDir(float3(0, 1, 0), false)), Z = normalize(TransformObjectToWorldDir(float3(0, 0, 1), false));
                float2 u = q.xy + 0.5;
                // Derivada da própria caixa: na quina de dois objetos a da profundidade salta e pinta um risco.
                float2 dx = ddx(u), dy = ddy(u); float lim = 0.08; dx = clamp(dx, -lim, lim); dy = clamp(dy, -lim, lim);
                float3 ng = normalize(cross(ddy(p), ddx(p))); ng *= sign(dot(ng, _WorldSpaceCameraPos - p)); 
                float face = abs(dot(ng, Z));
                u = u * cell.xy + cell.zw; dx *= cell.xy; dy *= cell.xy;
                half4 a = SAMPLE_TEXTURE2D_GRAD(_MapA, sampler_MapA, u, dx, dy), b = SAMPLE_TEXTURE2D_GRAD(_MapB, sampler_MapB, u, dx, dy);
                float al = a.a * look.x;
                float3 n = Z;
                if (look.z > 0.5)
                {
                    // Mancha grande: segue o que houver na caixa, com borda roída pelo ruído do mundo.
                    float3 an = abs(ng); float2 w = an.y > 0.6 ? p.xz : an.x > an.z ? p.zy : p.xy;
                    float k = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, w * 0.55, 0).g * 0.6 + SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, w * 2.3, 0).r * 0.4;
                    al = saturate(al * 1.25 - (1.0 - al) * (k - 0.35) * 1.3) * smoothstep(0.5, 0.25, abs(q.z));
                    n = ng;
                }
                else al *= smoothstep(0.25, 0.6, face) * smoothstep(0.5, 0.35, abs(q.z));
                if (_Print < 0.5) clip(al - 0.004);
                half3 dye = UNITY_ACCESS_INSTANCED_PROP(P, _Dye).rgb;
                // Pó de extintor: cor acima de 1 troca a do queimado pela dela.
                half3 albedo = dye.r > 1.0 ? dye * 0.5 : a.rgb * dye;
                float2 nt = b.rg * 2.0 - 1.0;
            #if defined(DL_MED) || defined(DL_HIGH)
                n = normalize(n + (X * nt.x + Y * nt.y) * 1.3);
            #endif
                half rough = 1.0 - b.b;
                float dark = 0; half ao = 1;
                [branch] if (_Print > 0.5)
                {
                    // look.w vira o pé: 1 direito, -1 esquerdo. A caixa tem 0,42 m; bota maior estica junto.
                    float3 up = -Z; float2 m = float2(q.x * look.w, q.y) * 0.42; const float e = 0.003;
                    float grain = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, p.xz * 1.3, 0).g, rag = (grain - 0.5) * 0.014, h = Dent(m, rag), d = Sole(m) + rag, pit = smoothstep(0.008, -0.009, d);
                    float2 g = float2((Dent(m + float2(e, 0), rag) - h) * look.w, Dent(m + float2(0, e), rag) - h) / e;
                    n = normalize(up - X * g.x - Y * g.y);
                    // Só o chão: acima dele a caixa pegaria a bota de quem pisou.
                    al = look.x * max(pit, 0.4 * smoothstep(0.036, 0.004, d)) * smoothstep(0.25, 0.6, face) * smoothstep(0.09, 0.05, dot(p - TransformObjectToWorld(float3(0, 0, 0)), up)); clip(al - 0.004);
                    albedo = dye * lerp(half3(1, 1, 1), half3(0.83, 0.88, 0.94), pit) * (0.94 + 0.1 * grain); rough = 0.9; ao = 1.0 - 0.4 * pit;
                #if defined(DL_MED) || defined(DL_HIGH)
                    // Sombra da borda no fundo: três passos na direção do sol.
                    float3 toSun = GetMainLight().direction; float2 s = float2(dot(toSun, X) * look.w, dot(toSun, Y)) / max(dot(toSun, up), 0.15);
                    [unroll] for (int k = 0; k < 3; k++) { float z = 0.008 + k * 0.012; dark = max(dark, smoothstep(0.0, 0.006, Dent(m + s * z, rag) - h - z)); }
                #endif
                }
                float3 v = normalize(_WorldSpaceCameraPos - p);
                half3 col = albedo * AmbientAt(p, n) * ao;
                BRDFData brdf; half alpha1 = 1; InitializeBRDFData(albedo, 0, half3(0, 0, 0), 1.0 - rough, alpha1, brdf);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p)); sun.color *= DLCloudSun(p, sun.direction) * (1.0 - dark * 0.85);
                col += LightingPhysicallyBased(brdf, sun, n, v);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = p; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalPerObjectLight(lightIndex, p);
                    col += LightingPhysicallyBased(brdf, l, n, v);
                LIGHT_LOOP_END
            #endif
                if (_Blood > 0.5)
                {
                    half3 r = reflect(-v, n); half fr = 0.04 + 0.6 * Pow4(1.0 - saturate(dot(n, v)));
                    col += GlossyEnvironmentReflection(r, rough, 1.0h) * fr * saturate(DLLum(AmbientAt(p, n)) * _DL_SpecOcc);
                }
                col += HeatRamp(b.a * look.y) * b.a * look.y * 1.6;
                float fog = ComputeFogFactor(i.cs.z);
                col = MixFog(col, InitializeInputDataFog(float4(p, 1), fog));
                return half4(min(col, 60.0) * al, al);
            }
            ENDHLSL
        }
    }
}
