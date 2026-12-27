// Coluna de fumaça no horizonte: uma fita que encara a câmera e toca uma animação em laço de gás simulado (tools/unity/art/smoke.py).
// Folha de 8 x 8 quadros: R luz da direita, G da esquerda, B de cima, A opacidade. O sol da fase escolhe a mistura.
// uv0: lado (-1 a 1) e altura (0 a 1). uv1: altura (m), largura (m), semente e inclinação pelo vento.
Shader "Deadlock/Plume"
{
    Properties
    {
        [NoScaleOffset] _Sheet("Animação", 2D) = "black" {}
        _Tone("Tom desta fumaça", Color) = (1,1,1,1)
        _Density("Opacidade", Range(0,1)) = 0.92
        _Haze("Neblina sobre a fumaça", Range(0,1)) = 0.5
        _Loop("Duração do laço (s)", Float) = 8
        _Climb("Subida por quadro, em alturas", Float) = 0.003
        _Heading("Rumo do vento (xz)", Vector) = (-0.94, 0, 0.34, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FxLight.hlsl"
            TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet);
            CBUFFER_START(UnityPerMaterial)
            float4 _Heading, _Sheet_TexelSize; half4 _Tone; float _Density, _Haze, _Loop, _Climb;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; half3 c : COLOR; float4 q : TEXCOORD0; half3 amb : TEXCOORD1; float4 sun : TEXCOORD2; }; // q: uv do quadro, instante e neblina; sun: lado, cima, para a câmera, contraluz
            V vert(A i)
            {
                V o; float3 base = TransformObjectToWorld(i.p.xyz); float y = i.uv.y, high = i.k.x, side = i.uv.x * i.k.y * 0.5, flip = frac(i.k.z * 7.31) > 0.5 ? -1 : 1;
                float3 to = base - _WorldSpaceCameraPos, right = normalize(float3(to.z, 0, -to.x) + float3(1e-4, 0, 0));
                float3 p = base + float3(_Heading.x, 0, _Heading.z) * (i.k.w * high * pow(y, 1.6)) + float3(0, y * high, 0) + right * side;
                o.cs = TransformWorldToHClip(p); o.c = SRGBToLinear(i.c.rgb) * _Tone.rgb; o.q = float4(i.uv.x * flip * 0.5 + 0.5, y, (_Time.y / _Loop + frac(i.k.z * 3.17)) * 64.0, ComputeFogFactor(o.cs.z));
                float3 sun = _MainLightPosition.xyz, look = normalize(p - _WorldSpaceCameraPos); o.amb = AmbientAt(p, float3(0, 1, 0));
                o.sun = float4(dot(sun, right) * flip, sun.y, -dot(sun, normalize(float3(to.x, 0, to.z))), pow(saturate(dot(look, sun)), 6.0)); return o;
            }
            // Um quadro da folha, com o mip preso à derivada do quadro: a troca de quadro não abre risca.
            half4 Shot(float n, float2 uv, float2 dx, float2 dy) { n = fmod(n, 64.0); float2 at = float2(fmod(n, 8.0), 7.0 - floor(n / 8.0)), rim = _Sheet_TexelSize.xy * 8.0 * 2.0; return SAMPLE_TEXTURE2D_GRAD(_Sheet, sampler_Sheet, (at + clamp(uv, rim, 1.0 - rim)) / 8.0, dx, dy); }
            half4 frag(V i) : SV_Target
            {
                float n = floor(i.q.z), f = i.q.z - n; float2 uv = i.q.xy, dx = ddx(uv) / 8.0, dy = ddy(uv) / 8.0;
                // Cada quadro anda com a subida do gás até encontrar o vizinho; a mistura não deixa fantasma.
                half4 a = Shot(n, uv - float2(0, _Climb * f), dx, dy), b = Shot(n + 1.0, uv + float2(0, _Climb * (1.0 - f)), dx, dy); half al = lerp(a.a, b.a, f); half3 l = lerp(a.rgb * a.a, b.rgb * b.a, f) / max(al, 1e-3);
                float4 s = i.sun; half front = dot(l, 0.3333), lit = (max(s.x, 0) * l.r + max(-s.x, 0) * l.g + max(s.y, 0) * l.b + max(s.z, 0) * (0.35 + front) * 0.8 + max(-s.z, 0) * front * 0.3) / (abs(s.x) + abs(s.y) + abs(s.z) + 1e-3);
                half alpha = al * _Density; half3 c = i.c * (i.amb * (0.3 + 0.7 * l.b) + _MainLightColor.rgb * (lit * 0.42 + s.w * (1.0 - al) * 0.5));
                c = lerp(c, MixFog(c, i.q.w), _Haze) * alpha; return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
