#ifndef DEADLOCK_SURFACE_META_INCLUDED
#define DEADLOCK_SURFACE_META_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
// Cor que o cálculo de luz enxerga: textura média com a tinta, sem desgaste.
struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 p : TEXCOORD1; float3 n : TEXCOORD2; };
Varyings MetaVert(Attributes v)
{
    Varyings o;
    o.positionCS = UnityMetaVertexPosition(v.positionOS.xyz, v.uv1, v.uv2);
    o.uv = v.uv0 * _BaseMap_ST.xy / max(_Tile, 1e-3) + _BaseMap_ST.zw;
    o.p = TransformObjectToWorld(v.positionOS.xyz); o.n = TransformObjectToWorldNormal(v.normalOS);
    return o;
}
half4 MetaFrag(Varyings i) : SV_Target
{
    float2 uv = i.uv;
#if defined(_WORLDUV)
    float3 a = abs(i.n); uv = (a.y > 0.6 ? i.p.xz : a.x > a.z ? i.p.zy : i.p.xy) / max(_Tile, 1e-3);
#endif
    half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
#if defined(_ALPHATEST_ON)
    clip(c.a - _Cutoff);
#endif
    MetaInput m = (MetaInput)0;
    m.Albedo = c.rgb * (1.0 - 0.6 * _Metallic);
#if defined(_EMISSION)
    m.Emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
#endif
    return UnityMetaFragment(m);
}
#endif
