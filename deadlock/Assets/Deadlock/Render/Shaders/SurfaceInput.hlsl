#ifndef DEADLOCK_SURFACE_INPUT_INCLUDED
#define DEADLOCK_SURFACE_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

// Mesmo bloco em todas as passagens: exigência do SRP Batcher.
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
half4 _BaseColor;
half4 _EmissionColor;
float4 _Wear;
half _Cutoff;
half _Smoothness;
half _Metallic;
half _BumpScale;
half _OcclusionStrength;
half _RoughScale;
half _MetalScale;
float _Tile;
half _WetResponse;
half _Puddles;
half _Burn;
half _GrimeHeight;
half _WindAmount;
half _Translucency;
half _Flicker;
half _LeafCard;
half _VertexTint;
half _Rust;
float4 _Relief;
float4 _Frost;
CBUFFER_END

TEXTURE2D(_MetallicGlossMap);   SAMPLER(sampler_MetallicGlossMap);
#endif
