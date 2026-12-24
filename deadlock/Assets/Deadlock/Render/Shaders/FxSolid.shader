// Cápsulas, cacos, lascas e entulho: opacos e instanciados.
Shader "Deadlock/FxSolid"
{
    Properties
    {
        _Metal("Metal", Range(0,1)) = 0
        _Smooth("Lisura", Range(0,1)) = 0.3
        _Grain("Grão da cor", Range(0,1)) = 0.3
        _Clear("Vidro", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Metal, _Smooth, _Grain, _Clear;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(P)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Dye)   // cor; w calor
        UNITY_INSTANCING_BUFFER_END(P)
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "FxLight.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.p = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n); o.o = i.p.xyz; return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 dye = UNITY_ACCESS_INSTANCED_PROP(P, _Dye);
                float3 n = normalize(i.n) * (front ? 1 : -1), v = normalize(_WorldSpaceCameraPos - i.p);
                float g = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, i.o.xy * 2.3 + i.o.z).g;
                half3 al = dye.rgb * (1.0 + (g - 0.5) * 1.6 * _Grain);
                half a1 = 1; BRDFData b; InitializeBRDFData(al, _Metal, half3(0, 0, 0), _Smooth, a1, b);
                half3 amb = AmbientAt(i.p, n);
                half open = saturate(DLLum(amb) * _DL_SpecOcc);
                half3 refl = GlossyEnvironmentReflection(reflect(-v, n), b.perceptualRoughness, 1.0h) * open;
                half fr = Pow4(1.0 - saturate(dot(n, v)));
                half3 c = EnvironmentBRDF(b, amb, refl, fr);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.p)); sun.color *= DLCloudSun(i.p, sun.direction);
                c += LightingPhysicallyBased(b, sun, n, v);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.p; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    c += LightingPhysicallyBased(b, GetAdditionalPerObjectLight(lightIndex, i.p), n, v);
                LIGHT_LOOP_END
            #endif
                c += refl * _Clear * (0.25 + fr);
                c += HeatRamp(dye.w) * dye.w;
                return half4(MixFog(c, InitializeInputDataFog(float4(i.p, 1), ComputeFogFactor(i.cs.z))), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half4 frag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
