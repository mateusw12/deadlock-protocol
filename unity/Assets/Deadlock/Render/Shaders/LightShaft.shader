// Facho de luz: tronco de pirâmide com queda para as bordas, pó andando e corte suave na parede. A malha é a de LightShafts.Mesh.
Shader "Deadlock/LightShaft"
{
    Properties
    {
        [HDR] _Tint("Cor", Color) = (1,0.85,0.6,1)
        _Opacity("Opacidade", Range(0,1)) = 0.12
        _Dust("Pó", Range(0,1)) = 0.6
        [ToggleUI] _Sun("Segue a cor do sol", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Front
            ZTest Always
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ DL_MED DL_HIGH
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "DeadlockCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Opacity, _Dust, _Sun;
            CBUFFER_END
            // Malha: cubo de -0,5 a 0,5 em xz e 0 a 1 em y; a escala do objeto dá largura no fim e comprimento. UV1.x: razão começo/fim.
            struct A { float4 p : POSITION; float2 k : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 p : TEXCOORD0; float k : TEXCOORD1; float fog : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.p = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.p); o.k = i.k.x; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 suv = GetNormalizedScreenSpaceUV(i.cs);
                float3 scene = ComputeWorldSpacePosition(suv, SampleSceneDepth(suv), UNITY_MATRIX_I_VP);
                float3 eye = _WorldSpaceCameraPos, dir = i.p - eye; float far = length(dir); dir /= far;
                far = min(far, distance(scene, eye));
                // Marcha dentro da caixa do objeto.
                float3 o = TransformWorldToObject(eye), d = TransformWorldToObjectDir(dir, false);
                float3 lo = (float3(-0.5, 0, -0.5) - o) / d, hi = (float3(0.5, 1, 0.5) - o) / d, a = min(lo, hi), b = max(lo, hi);
                float t0 = max(0, max(a.x, max(a.y, a.z))), t1 = min(far, min(b.x, min(b.y, b.z)));
                if (t1 <= t0) return 0;
            #if defined(DL_HIGH)
                const int N = 14;
            #elif defined(DL_MED)
                const int N = 9;
            #else
                const int N = 5;
            #endif
                float jit = InterleavedGradientNoise(i.cs.xy, (int)_DL_Frame), st = (t1 - t0) / N, sum = 0;
                [loop] for (int s = 0; s < N; s++)
                {
                    float t = t0 + (s + jit) * st; float3 q = o + d * t, w = eye + dir * t;
                    float width = lerp(i.k, 1, q.y) * 0.5; float2 e = 1 - abs(q.xz) / max(width, 1e-3);
                    float m = smoothstep(0, 0.45, e.x) * smoothstep(0, 0.45, e.y) * smoothstep(0, 0.06, q.y) * pow(saturate(1 - q.y), 0.8);
                    float n = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, w.xy * 0.21 + w.z * 0.17 + _Time.y * float2(0.006, -0.004), 0).g * SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, w.zy * 0.33 + _Time.y * 0.007, 1).r * 3.2;
                    sum += m * lerp(1, n, _Dust) * smoothstep(0.1, 1.2, t);
                }
                half3 c = _Tint.rgb * (_Sun > 0.5 ? _MainLightColor.rgb : 1);
                float g = 0.6 + 0.9 * pow(saturate(dot(dir, -normalize(TransformObjectToWorldDir(float3(0, 1, 0))))), 4.0);
                return half4(c * (1 - exp(-sum * st * _Opacity)) * g * saturate(ComputeFogIntensity(i.fog)), 0);
            }
            ENDHLSL
        }
    }
}
