// Vidro: reflexo por ângulo, tinta, sujeira nas bordas e no pé, gotas quando chove. Sem copiar a tela.
Shader "Deadlock/Glass"
{
    Properties
    {
        [MainColor] _BaseColor("Tinta (alfa: opacidade de frente)", Color) = (0.55,0.72,0.75,0.12)
        [MainTexture] _BaseMap("Cor", 2D) = "white" {}
        _Smoothness("Lisura", Range(0,1)) = 0.94
        _Dirt("Sujeira", Range(0,1)) = 0.15
        _Rain("Gotas na chuva", Range(0,1)) = 1
        _Warp("Ondulação", Range(0,1)) = 0.15
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face oculta", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-30" "RenderPipeline" = "UniversalPipeline" }
        LOD 300
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ DL_MED DL_HIGH
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FxLight.hlsl"
            #include "Reflect.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness, _Dirt, _Rain, _Warp;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.p = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.n) * (front ? 1 : -1), v = normalize(_WorldSpaceCameraPos - i.p);
                float3 an = abs(n); float2 w = an.y > 0.6 ? i.p.xz : an.x > an.z ? i.p.zy : i.p.xy;
                half4 a = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, w * 0.13), b = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, w * float2(0.9, 0.55) + 0.3);
                float dirt = _Dirt * saturate(0.25 + smoothstep(0.45, 0.8, a.r * 0.5 + b.g * 0.5) * 1.1 + smoothstep(0.6, 0.9, SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, float2(w.x * 0.5, w.y * 0.03)).b) * 0.5);
                float3 m = n;
            #if defined(DL_MED) || defined(DL_HIGH)
                float2 wave = float2(a.g - 0.5, a.b - 0.5) * 0.05 * _Warp;
                float drop = 0;
                if (_DL_Weather.y > 0.01 && _Rain > 0)
                {
                    float2 g = w * float2(26, 13); g.y += _Time.y * 0.35 * DLHash(floor(g.x)); float2 id = floor(g), f = frac(g) - 0.5;
                    float3 h = DLHash3(dot(id, float2(12.7, 311.7))); float2 d = (f - (h.xy - 0.5) * 0.5) * float2(1, 0.6); float r = length(d);
                    drop = smoothstep(0.22, 0.12, r) * step(h.z, _DL_Weather.y * 0.8) * DLOpenSky(i.p, n) * _Rain;
                    wave += d * drop * 2.2;
                }
                float3 X = normalize(cross(float3(0, 1, 0.001), n)), Y = cross(n, X);
                m = normalize(n + X * wave.x + Y * wave.y);
            #endif
                half NoV = saturate(dot(m, v)), fr = 0.04 + 0.96 * pow(1 - NoV, 5);
                half rough = lerp(1 - _Smoothness, 0.5, dirt * 0.5);
                float3 amb = AmbientAt(i.p, n);
                half here = max(DLLum(amb), DLLum(AmbientAt(i.p, -n)) * 0.6), open = saturate(here * _DL_SpecOcc);
                half3 refl = DLReflect(reflect(-v, m), i.p, rough, GetNormalizedScreenSpaceUV(i.cs), max(open, 0.15), here);
                half4 tint = _BaseColor * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 dust = half3(0.42, 0.39, 0.34);
                float al = saturate(tint.a + dirt * 0.35);
                half3 body = lerp(tint.rgb * 0.35, dust, dirt);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.p)); sun.color *= DLCloudSun(i.p, sun.direction);
                half through = abs(dot(n, sun.direction));
                half3 col = body * (amb + sun.color * sun.shadowAttenuation * through * 0.6) * al;
                float3 hv = normalize(sun.direction + v); float sp = pow(saturate(dot(m, hv)), exp2(10 * (1 - rough) + 1)) * (1 - rough) * 6;
                col += refl * fr * 1.1 + sun.color * sun.shadowAttenuation * sp * (0.2 + fr);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.p; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalPerObjectLight(lightIndex, i.p); half3 lc = l.color * l.distanceAttenuation;
                    float3 lh = normalize(l.direction + v);
                    col += body * lc * abs(dot(n, l.direction)) * al * 0.6 + lc * pow(saturate(dot(m, lh)), 400) * 2.5 * (0.2 + fr);
                LIGHT_LOOP_END
            #endif
                al = saturate(al + fr * 0.8);
                float fogC = InitializeInputDataFog(float4(i.p, 1), i.fog);
                col = MixFogColor(col, unity_FogColor.rgb * al, fogC);
                return half4(min(col, 60), al);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
