// Água do cais, do canal e de tanques: ondas por ruído, cor pela profundidade, espuma onde encosta, reflexo por ângulo.
Shader "Deadlock/Water"
{
    Properties
    {
        [MainColor] _BaseColor("Fundo", Color) = (0.02,0.055,0.06,1)
        _Shallow("Raso", Color) = (0.10,0.17,0.15,1)
        _Clear("Metros até ficar opaca", Float) = 1.6
        _Scale("Metros da onda", Float) = 5
        _Height("Força da onda", Range(0,2)) = 0.6
        _Speed("Velocidade", Float) = 0.35
        _Foam("Espuma na borda", Range(0,1)) = 0.5
        _Swell("Balanço da malha (m)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On
            Cull Back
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
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Shallow; float _Clear, _Scale, _Height, _Speed, _Foam, _Swell;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 p : TEXCOORD0; float4 sp : TEXCOORD1; float2 k : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.p = TransformObjectToWorld(i.p.xyz);
                o.p.y += _Swell * (sin(o.p.x * 0.35 + _Time.y * 0.8) + sin(o.p.z * 0.27 - _Time.y * 0.6)) * 0.5;
                o.cs = TransformWorldToHClip(o.p); o.sp = ComputeScreenPos(o.cs); o.k = float2(ComputeFogFactor(o.cs.z), -TransformWorldToView(o.p).z); return o;
            }
            float2 Slope(float2 x)
            {
                // Inclinação por diferença do ruído em três escalas que andam em direções diferentes.
                float t = _Time.y * _Speed; float2 s = 0; float amp = 1; float2 e = float2(1.5 / 256.0, 0);
                float2 dir[3] = { float2(0.6, 0.3), float2(-0.35, 0.5), float2(0.2, -0.7) };
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float f = exp2(k * 1.55) / _Scale; float2 u = x * f * 0.25 + dir[k] * t * f * 0.6; float c = 0.19 * k;
                    float h = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, u + c).g;
                    s += float2(SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, u + c + e.xy).g - h, SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, u + c + e.yx).g - h) * amp * 3.2;
                    amp *= 0.62;
                }
                return s;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 v = normalize(_WorldSpaceCameraPos - i.p); float dist = i.k.y;
                float2 s = Slope(i.p.xz) * _Height * (1.0 + _DL_Weather.w * 0.5) * lerp(1, 0.35, saturate(dist / 90));
                float3 n = normalize(float3(-s.x, 1, -s.y));
                float2 uv = i.sp.xy / i.sp.w; float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float path = max(0, scene - i.k.y), deep = path * max(0.25, abs(v.y));
                float op = 1 - exp(-path * 2.3 / max(_Clear, 0.05));
                half fr = 0.02 + 0.98 * pow(1 - saturate(dot(n, v)), 5);
                half3 amb = AmbientAt(i.p, float3(0, 1, 0));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.p)); sun.color *= DLCloudSun(i.p, sun.direction);
                half3 body = lerp(_Shallow.rgb, _BaseColor.rgb, saturate(op * 1.1)) * (amb + sun.color * sun.shadowAttenuation * 0.45 * saturate(sun.direction.y));
                float3 r = reflect(-v, n); r.y = abs(r.y);
                half3 refl = GlossyEnvironmentReflection(r, i.p, 0.06, 1.0h, uv);
                float3 hv = normalize(sun.direction + v); half3 spec = sun.color * sun.shadowAttenuation * pow(saturate(dot(n, hv)), 420) * 9;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.p; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalPerObjectLight(lightIndex, i.p); half3 lc = l.color * l.distanceAttenuation;
                    spec += lc * pow(saturate(dot(n, normalize(l.direction + v))), 300) * 5; body += _Shallow.rgb * lc * 0.25;
                LIGHT_LOOP_END
            #endif
                half4 f1 = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, i.p.xz * 0.35 + s * 0.3 + _Time.y * 0.012);
                float foam = _Foam * smoothstep(0.55, 0.0, deep + (f1.g - 0.5) * 0.5 + sin(_Time.y * 0.9 + i.p.x * 0.3) * 0.05) * smoothstep(0.35, 0.65, f1.r * 0.5 + f1.b * 0.5);
                half3 col = body * op + refl * fr + spec;
                half al = saturate(op + fr);
                col = lerp(col, (amb + sun.color * sun.shadowAttenuation * 0.7) * 0.6, foam * 0.7); al = max(al, foam * 0.7);
                float edge = smoothstep(0, 0.06, path); col *= edge; al *= edge;
                col = MixFogColor(col, unity_FogColor.rgb * al, InitializeInputDataFog(float4(i.p, 1), i.k.x));
                return half4(min(col, 60), al);
            }
            ENDHLSL
        }
    }
}
