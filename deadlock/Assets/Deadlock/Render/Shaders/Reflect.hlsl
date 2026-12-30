#ifndef DEADLOCK_REFLECT_INCLUDED
#define DEADLOCK_REFLECT_INCLUDED
// Reflexo do ambiente: salas fotografadas no carregamento (Mirrors.cs) e, onde não há sala, o céu. Mesma volta do URP (CalculateIrradianceFromReflectionProbes), com a luz do ponto por tipo de sonda.

/// `open`: quanto do céu chega ao ponto. `here`: claridade do ambiente no ponto. A sala entra com a cor e o desenho da foto, mas com a força do ponto (1,8: perto do 1,6 de _DL_SpecOcc, medido para o interior ficar tão claro quanto antes): acompanha o clima, o canto escuro não brilha e o interior não escurece em relação ao reflexo do céu.
half3 DLReflect(half3 r, float3 p, half rough, float2 uv, half open, half here)
{
#if USE_CLUSTER_LIGHT_LOOP && CLUSTER_HAS_REFLECTION_PROBES
    // As salas vêm antes do céu na lista (importância). Onde duas caixas se cruzam, uma vira a outra em 1,5 m, eixo por eixo (junto à parede as duas perdem o mesmo e a passagem continua larga); na parede de uma sala só, ela vale inteira.
    half mip = PerceptualRoughnessToMipmapLevel(rough); half3 rooms = 0, sky = 0; float total = 0, inside = 0, cover = 0; uint k; ClusterIterator it = ClusterInit(uv, p, 1);
    [loop] while (ClusterNext(it, k))
    {
        k -= URP_FP_PROBES_BEGIN; float4 lo = urp_ReflProbes_BoxMin[k], hi = urp_ReflProbes_BoxMax[k], at = urp_ReflProbes_ProbePosition[k]; bool room = at.w > 0; float w = CalculateProbeWeight(p, lo, hi);
        if (!room) w = min(w, 1 - cover);
        [branch] if (w > 0.01)
        {
            float2 q = saturate(PackNormalOctQuadEncode(BoxProjectedCubemapDirection(r, p, at, lo, hi)) * 0.5 + 0.5); uint last = (uint)abs(at.w) - 1; float m = min(mip, last), m0 = floor(m);
            float4 a = urp_ReflProbes_MipScaleOffset[k * 7 + (uint)m0], b = urp_ReflProbes_MipScaleOffset[k * 7 + min((uint)m0 + 1, last)];
            half3 c = lerp(SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, sampler_LinearClamp, q * a.xy + a.zw, 0).rgb, SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, sampler_LinearClamp, q * b.xy + b.zw, 0).rgb, m - m0);
            [branch] if (room)
            {
                float4 z = urp_ReflProbes_MipScaleOffset[k * 7 + last]; half3 mean = SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, sampler_LinearClamp, z.xy * 0.5 + z.zw, 0).rgb; half gain = min(here * 1.8 / max(DLLum(mean), 1e-3), 3); c = lerp(c, mean, 0.5 * rough); // fosco puxa para a cor média da sala: teto preto não apaga o piso
                float2 e = saturate(min(p.xz - lo.xz, hi.xz - p.xz) / 1.5); float s = e.x * e.y; s = s * s * w + 1e-4; rooms += c * (gain * s); total += s; cover = inside = max(inside, w);
            }
            else { sky += c * (w * open); cover += w; }
        }
    }
    half3 sum = sky + rooms * (inside / max(total, 1e-4));
    [branch] if (cover < 0.99) sum += DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap, sampler_GlossyEnvironmentCubeMap, r, mip), _GlossyEnvironmentCubeMap_HDR) * ((1 - cover) * open);
    return sum;
#else
    return GlossyEnvironmentReflection(r, p, rough, 1.0h, uv) * open;
#endif
}
#endif
