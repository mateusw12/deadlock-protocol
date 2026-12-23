// Fumaça, poeira, fogo e bola de fogo em folhas de quadros iluminadas por seis direções. Partículas do Shuriken.
// Streams: Position, Normal, Color, UV, UV2, AnimBlend, StableRandom.x, AgePercent, Tangent.
Shader "Deadlock/FxSmoke"
{
    Properties
    {
        _MapA("Luz: direita, cima, frente; alfa", 2D) = "white" {}
        _MapB("Luz: esquerda, baixo, trás; calor", 2D) = "black" {}
        [HDR] _Tint("Tinta", Color) = (1,1,1,1)
        _Heat("Força do fogo", Float) = 0
        _HeatFade("Vida em que o fogo apaga", Range(0.02,1)) = 1
        _Soft("Suavizar na parede (m)", Float) = 0.4
        _Near("Some perto da câmera (m)", Float) = 0.35
        _Density("Opacidade", Range(0,2)) = 1
        _Erode("Desfaz pela borda", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ DL_MED DL_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FxLight.hlsl"
            TEXTURE2D(_MapA); SAMPLER(sampler_MapA);
            TEXTURE2D(_MapB); SAMPLER(sampler_MapB);
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Heat, _HeatFade, _Soft, _Near, _Density, _Erode;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float4 uv : TEXCOORD0; float4 extra : TEXCOORD1; float4 t : TANGENT; };
            struct V
            {
                float4 cs : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; float4 sp : TEXCOORD1; float4 k : TEXCOORD2; // mistura, idade, neblina, olho
                half3 r : TEXCOORD3; half3 u : TEXCOORD4; half3 f : TEXCOORD5; half3 l : TEXCOORD6; half3 d : TEXCOORD7; half3 b : TEXCOORD8;
            };
            V vert(A i)
            {
                V o; float3 p = TransformObjectToWorld(i.p.xyz);
                o.cs = TransformWorldToHClip(p); o.sp = ComputeScreenPos(o.cs); o.uv = i.uv; o.c = i.c * _Tint;
                o.c.rgb = SRGBToLinear(i.c.rgb) * _Tint.rgb;
                float eye = -TransformWorldToView(p).z;
                o.k = float4(i.extra.x, i.extra.z, ComputeFogFactor(o.cs.z), eye);
                float3 Z = normalize(_WorldSpaceCameraPos - p), X = normalize(i.t.xyz - Z * dot(i.t.xyz, Z)), Y = cross(X, Z);
                Y *= sign(dot(Y, cross(i.n, i.t.xyz) * i.t.w) + 1e-5);
                SixLight s = GatherSix(p, X, Y, Z, SunAt(p));
                o.r = s.r; o.u = s.u; o.f = s.f; o.l = s.l; o.d = s.d; o.b = s.b;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 a = lerp(SAMPLE_TEXTURE2D(_MapA, sampler_MapA, i.uv.xy), SAMPLE_TEXTURE2D(_MapA, sampler_MapA, i.uv.zw), i.k.x);
                half4 b = lerp(SAMPLE_TEXTURE2D(_MapB, sampler_MapB, i.uv.xy), SAMPLE_TEXTURE2D(_MapB, sampler_MapB, i.uv.zw), i.k.x);
                float fade = SoftFade(i.sp, i.k.w, _Soft, _Near);
                half al = a.a;
                al = saturate((al - _Erode * i.k.y) / max(1e-3, 1.0 - _Erode * i.k.y));
                al = saturate(al * i.c.a * _Density) * fade;
                half3 lit = a.r * i.r + a.g * i.u + a.b * i.f + b.r * i.l + b.g * i.d + b.b * i.b;
                half3 col = lit * i.c.rgb * al;
                float h = b.a * _Heat * saturate(1.0 - i.k.y / _HeatFade);
                col = MixFogColor(col, unity_FogColor.rgb * al, i.k.z);
                col += HeatRamp(h) * smoothstep(0.0, 0.12, h) * h * fade * i.c.a;
                return half4(min(col, 60.0), al);
            }
            ENDHLSL
        }
    }
}
