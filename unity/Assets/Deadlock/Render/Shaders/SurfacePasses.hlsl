#ifndef DEADLOCK_SURFACE_PASSES_INCLUDED
#define DEADLOCK_SURFACE_PASSES_INCLUDED
// Sombra, profundidade e normais, com o mesmo vento e recorte da passagem de cor.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "DeadlockCommon.hlsl"
#include "SurfaceWind.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

float3 _LightDirection;
float3 _LightPosition;

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 texcoord   : TEXCOORD0;
#if defined(DL_FOLIAGE)
    float4 color      : COLOR;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 normalWS   : TEXCOORD0;
    float2 uv         : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings PassVert(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p = TransformObjectToWorld(v.positionOS.xyz);
    float3 n = TransformObjectToWorldNormal(v.normalOS);
#if defined(DL_FOLIAGE)
    p = DLSway(p, v.positionOS.xyz, v.color);
#endif
    o.uv = v.texcoord * _BaseMap_ST.xy / max(_Tile, 1e-3) + _BaseMap_ST.zw;
    o.normalWS = n;
#if defined(DL_SHADOW)
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        float3 ld = normalize(_LightPosition - p);
    #else
        float3 ld = _LightDirection;
    #endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, ld)));
#else
    o.positionCS = TransformWorldToHClip(p);
#endif
    return o;
}

half4 PassFrag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
#if defined(_ALPHATEST_ON)
    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
#endif
#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(i.positionCS);
#endif
#if defined(DL_NORMAL_PASS)
    float3 n = normalize(i.normalWS);
    #if !defined(DL_FOLIAGE)
    n *= front ? 1.0 : -1.0;
    #endif
    #if defined(_GBUFFER_NORMALS_OCT)
        return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5)), 0);
    #else
        return half4(n, 0);
    #endif
#else
    return i.positionCS.z;
#endif
}
#endif
