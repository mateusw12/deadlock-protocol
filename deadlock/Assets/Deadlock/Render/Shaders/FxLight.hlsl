#ifndef DEADLOCK_FXLIGHT_INCLUDED
#define DEADLOCK_FXLIGHT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "DeadlockCommon.hlsl"

/// Luzes dos efeitos (tiro, explosão, fogo): xyz posição, w alcance; cor já com força.
#define DL_MAX_FXLIGHTS 8
float4 _DL_FxLightPos[DL_MAX_FXLIGHTS];
float4 _DL_FxLightCol[DL_MAX_FXLIGHTS];
int _DL_FxLightCount;

/// Luz que chega pelas seis direções do quadro da partícula: direita, cima, frente, esquerda, baixo, trás.
struct SixLight { half3 r, u, f, l, d, b; };

/// Luz encostada na fumaça não pode virar branco: o brilho para em 5.
void AddDir(inout SixLight s, float3 toLight, half3 c, float3 X, float3 Y, float3 Z)
{
    c /= max(1.0, DLLum(c) * 0.2);
    float3 k = float3(dot(toLight, X), dot(toLight, Y), dot(toLight, Z)); float3 k2 = k * k;
    s.r += c * (k.x > 0 ? k2.x : 0); s.l += c * (k.x > 0 ? 0 : k2.x);
    s.u += c * (k.y > 0 ? k2.y : 0); s.d += c * (k.y > 0 ? 0 : k2.y);
    s.f += c * (k.z > 0 ? k2.z : 0); s.b += c * (k.z > 0 ? 0 : k2.z);
}

half3 AmbientAt(float3 p, float3 n)
{
#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    half3 gi = 0;
    if (_EnableProbeVolumes)
    {
        APVSample a = SampleAPV(p, n, 0xFFFFFFFF, 0);
        if (a.status != APV_SAMPLE_STATUS_INVALID) { a.Decode(); half3 l1; EvaluateAPVL1(a, n, l1); return max(0, a.L0 + l1); }
    }
    gi = EvaluateAmbientProbe(n);
    return gi;
#else
    return DLAmbient(p, n, max(0, SampleSH(n)));
#endif
}

float FxFalloff(float d2, float range) { float k = saturate(1.0 - d2 * d2 / (range * range * range * range)); return k * k / max(d2, 0.09); }

/// X, Y: direita e cima do quadro; Z aponta para a câmera.
SixLight GatherSix(float3 p, float3 X, float3 Y, float3 Z, float sunShadow)
{
    SixLight s;
#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    bool done = false; s = (SixLight)0;
    if (_EnableProbeVolumes)
    {
        APVSample a = SampleAPV(p, Z, 0xFFFFFFFF, 0);
        if (a.status != APV_SAMPLE_STATUS_INVALID)
        {
            a.Decode(); half3 v; half3 z = a.L0;
            EvaluateAPVL1(a, X, v); s.r = max(0, z + v); s.l = max(0, z - v);
            EvaluateAPVL1(a, Y, v); s.u = max(0, z + v); s.d = max(0, z - v);
            EvaluateAPVL1(a, Z, v); s.f = max(0, z + v); s.b = max(0, z - v); done = true;
        }
    }
    if (!done) { s.r = EvaluateAmbientProbe(X); s.l = EvaluateAmbientProbe(-X); s.u = EvaluateAmbientProbe(Y); s.d = EvaluateAmbientProbe(-Y); s.f = EvaluateAmbientProbe(Z); s.b = EvaluateAmbientProbe(-Z); }
#else
    s.r = DLAmbient(p, X, SampleSH(X)); s.l = DLAmbient(p, -X, SampleSH(-X)); s.u = DLAmbient(p, Y, SampleSH(Y)); s.d = DLAmbient(p, -Y, SampleSH(-Y)); s.f = DLAmbient(p, Z, SampleSH(Z)); s.b = DLAmbient(p, -Z, SampleSH(-Z));
#endif
    // Seis mapas somados: o ambiente entra dividido por eles.
    s.r *= 0.24; s.l *= 0.24; s.u *= 0.24; s.d *= 0.24; s.f *= 0.24; s.b *= 0.24;
    AddDir(s, _MainLightPosition.xyz, _MainLightColor.rgb * sunShadow, X, Y, Z);
    [loop] for (int i = 0; i < _DL_FxLightCount; i++)
    {
        float3 d = _DL_FxLightPos[i].xyz - p; float d2 = dot(d, d);
        AddDir(s, d * rsqrt(max(d2, 1e-4)), _DL_FxLightCol[i].rgb * FxFalloff(d2, _DL_FxLightPos[i].w), X, Y, Z);
    }
#if defined(_ADDITIONAL_LIGHTS) && defined(DL_HIGH)
    InputData inputData = (InputData)0;
    inputData.positionWS = p;
    float4 cs = TransformWorldToHClip(p); float4 sp = ComputeScreenPos(cs);
    inputData.normalizedScreenSpaceUV = saturate(sp.xy / max(sp.w, 1e-3));
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light a = GetAdditionalPerObjectLight(lightIndex, p);
        AddDir(s, a.direction, a.color * min(a.distanceAttenuation, 8.0), X, Y, Z);
    LIGHT_LOOP_END
#endif
    return s;
}

float SunAt(float3 p)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    return MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
#else
    return 1;
#endif
}

/// 0 encostado na parede, 1 a `range` metros dela; some também perto da câmera.
float SoftFade(float4 screen, float eye, float range, float nearCut)
{
    float2 uv = screen.xy / screen.w;
    float raw = SampleSceneDepth(uv);
    float scene = unity_OrthoParams.w > 0.5 ? 1e5 : LinearEyeDepth(raw, _ZBufferParams);
    return saturate((scene - eye) / max(range, 1e-3)) * smoothstep(nearCut * 0.35, nearCut, eye);
}

/// Cor de corpo aquecido: vermelho escuro, laranja, amarelo e quase branco.
half3 HeatRamp(float t)
{
    return half3(1.0, 0.33, 0.055) * smoothstep(0.0, 0.35, t) * 0.55 + half3(1.0, 0.52, 0.13) * smoothstep(0.2, 0.75, t) * 1.8 + half3(1.0, 0.78, 0.42) * smoothstep(0.6, 1.2, t) * 5.0;
}
#endif
