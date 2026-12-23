// Lâmpada, painel, letreiro e tela: luz própria sem cálculo de luz. A força passa de 1 e o bloom faz o halo.
Shader "Deadlock/Emissive"
{
    Properties
    {
        [MainTexture] _BaseMap("Cor", 2D) = "white" {}
        [HDR][MainColor] _BaseColor("Luz", Color) = (4,4,4,1)
        _Flicker("Falha", Range(0,1)) = 0
        _Lit("Acesa", Range(0,1)) = 1
        _Edge("Escurece de lado", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor; half _Flicker, _Lit, _Edge;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float on : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float Hash(float n) { return frac(sin(n) * 43758.5453); }
        V vert(A i)
        {
            V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
            o.p = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.fog = ComputeFogFactor(o.cs.z);
            float seed = dot(GetObjectToWorldMatrix()._m03_m13_m23, float3(1.7, 3.1, 2.3)), k = floor(_Time.y * 14.0) + seed * 13.0;
            o.on = _Lit * (1.0 - _Flicker * step(0.72, Hash(k)) * (0.4 + 0.6 * Hash(k + 4.0))); return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float f = saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.p)));
                c *= lerp(0.03, 1, i.on) * lerp(1, 0.55 + 0.45 * f, _Edge);
                return half4(MixFog(c, InitializeInputDataFog(float4(i.p, 1), i.fog)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment fragD
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            half4 fragD(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment fragN
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            half4 fragN(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode" = "Meta" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertM
            #pragma fragment fragM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            V vertM(A i) { V o = (V)0; o.cs = UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); return o; }
            half4 fragM(V i) : SV_Target { MetaInput m = (MetaInput)0; m.Emission = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb; return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
