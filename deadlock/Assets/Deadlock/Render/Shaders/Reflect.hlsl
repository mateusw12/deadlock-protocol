#ifndef DEADLOCK_REFLECT_INCLUDED
#define DEADLOCK_REFLECT_INCLUDED
// Reflexo do ambiente: salas fotografadas no carregamento (Mirrors.cs) e, onde não há sala, o céu. Mesma volta do URP (CalculateIrradianceFromReflectionProbes), com a luz do ponto por tipo de sonda.

/// `open`: quanto do céu chega ao ponto. `here`: claridade do ambiente no ponto. A sala entra com a cor e o desenho da foto, mas com a força do ponto (os mesmos 1,6 de _DL_SpecOcc): acompanha o clima, o canto escuro não brilha e o interior não escurece em relação ao reflexo do céu.
half3 DLReflect(half3 r, float3 p, half rough, float2 uv, half open, half here)
{
#if USE_CLUSTER_LIGHT_LOOP && CLUSTER_HAS_REFLECTION_PROBES
    half mip = PerceptualRoughnessToMipmapLevel(rough); half3 sum = 0; float left = 1; uint k; ClusterIterator it = ClusterInit(uv, p, 1);
    [loop] while (ClusterNext(it, k) && left > 0.01)
    {
        k -= URP_FP_PROBES_BEGIN; float4 lo = urp_ReflProbes_BoxMin[k], hi = urp_ReflProbes_BoxMax[k], at = urp_ReflProbes_ProbePosition[k]; float w = min(CalculateProbeWeight(p, lo, hi), left);
        [branch] if (w > 0)
        {
            float2 q = saturate(PackNormalOctQuadEncode(BoxProjectedCubemapDirection(r, p, at, lo, hi)) * 0.5 + 0.5); uint last = (uint)abs(at.w) - 1; float m = min(mip, last), m0 = floor(m);
            float4 a = urp_ReflProbes_MipScaleOffset[k * 7 + (uint)m0], b = urp_ReflProbes_MipScaleOffset[k * 7 + min((uint)m0 + 1, last)];
            half3 c = lerp(SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, sampler_LinearClamp, q * a.xy + a.zw, 0).rgb, SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, sampler_LinearClamp, q * b.xy + b.zw, 0).rgb, m - m0); half gain = open;
            if (at.w > 0) { float4 z = urp_ReflProbes_MipScaleOffset[k * 7 + last]; gain = min(here * 1.6 / max(DLLum(SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, sampler_LinearClamp, z.xy * 0.5 + z.zw, 0).rgb), 1e-3), 3); }
            sum += c * (w * gain); left -= w;
        }
    }
    [branch] if (left > 0.01) sum += DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap, sampler_GlossyEnvironmentCubeMap, r, mip), _GlossyEnvironmentCubeMap_HDR) * (left * open);
    return sum;
#else
    return GlossyEnvironmentReflection(r, p, rough, 1.0h, uv) * open;
#endif
}
#endif
