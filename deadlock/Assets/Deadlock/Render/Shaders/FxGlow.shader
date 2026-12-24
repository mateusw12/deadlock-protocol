// Luz pura: faísca, brasa, clarão e chama de cano. Aditivo, com cor pelo calor. Partículas ou malha.
Shader "Deadlock/FxGlow"
{
    Properties
    {
        _MainTex("Forma (R ou G)", 2D) = "white" {}
        [ToggleUI] _Green("Usa o canal G", Float) = 0
        [HDR] _Tint("Cor", Color) = (1,1,1,1)
        _Gain("Força", Float) = 1
        [Toggle(_SPARK)] _Spark("Faísca sem textura", Float) = 0
        [Toggle(_HEAT)] _HeatOn("Cor pelo calor", Float) = 0
        _Soft("Suavizar na parede (m)", Float) = 0.05
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma shader_feature_local _ _SPARK
            #pragma shader_feature_local _ _HEAT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FxLight.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Tint; float _Gain, _Soft, _Green;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(P)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Cell)   // recorte da folha
                UNITY_DEFINE_INSTANCED_PROP(float4, _Glow)   // cor e força
            UNITY_INSTANCING_BUFFER_END(P)
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float4 sp : TEXCOORD1; float2 k : TEXCOORD2; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float3 p = TransformObjectToWorld(i.p.xyz);
                o.cs = TransformWorldToHClip(p); o.sp = ComputeScreenPos(o.cs); o.uv = i.uv; o.c = i.c;
            #if defined(INSTANCING_ON)
                float4 cell = UNITY_ACCESS_INSTANCED_PROP(P, _Cell); o.uv = i.uv * cell.xy + cell.zw;
                o.c = UNITY_ACCESS_INSTANCED_PROP(P, _Glow);
            #endif
                o.k = float2(ComputeFogFactor(o.cs.z), -TransformWorldToView(p).z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 c = _Tint.rgb;
            #if defined(_SPARK)
                // Gota comprida: cabeça clara, cauda fina.
                float2 q = i.uv * 2.0 - 1.0; float w = saturate(1.0 - abs(q.y) / lerp(0.25, 1.0, i.uv.x)); float a = w * w * smoothstep(0.0, 0.9, i.uv.x) * smoothstep(1.0, 0.92, i.uv.x);
            #else
                half2 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rg; float a = _Green > 0.5 ? t.g : t.r;
            #endif
            #if defined(_HEAT)
                float h = a * i.c.a * _Gain; c *= HeatRamp(h) * h * i.c.rgb;
            #else
                c *= a * i.c.a * _Gain * i.c.rgb;
            #endif
                c *= SoftFade(i.sp, i.k.y, _Soft, 0.06);
                c *= saturate(ComputeFogIntensity(i.k.x));
                return half4(min(c, 120.0), 0);
            }
            ENDHLSL
        }
    }
}
