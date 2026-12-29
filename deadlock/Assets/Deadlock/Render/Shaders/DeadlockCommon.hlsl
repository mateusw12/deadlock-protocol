#ifndef DEADLOCK_COMMON_INCLUDED
#define DEADLOCK_COMMON_INCLUDED

// Valores globais, escritos por Atmosphere, Weather e Fx.
TEXTURE2D(_DL_Noise);       SAMPLER(sampler_DL_Noise);
/// Normal de detalhe que repete: RG reboco e pedra, BA chapa pintada.
TEXTURE2D(_DL_Detail);      SAMPLER(sampler_DL_Detail);
TEXTURE2D(_DL_Shelter);     SAMPLER(sampler_DL_Shelter);
/// x molhado, y chuva caindo, z relâmpago, w força do vento
float4 _DL_Weather;
/// xz mínimo da área, y altura de base, w 1 se há mapa
float4 _DL_ShelterMin;
/// 1/tamanho em xz e escala da altura
float4 _DL_ShelterScale;
float4 _DL_Wind;            // xyz direção no mundo, w fase
float _DL_Frame;            // quadro do ruído; 0 parado, sem acumulação temporal
float4 _DL_Clouds;          // xy deriva das nuvens baixas (m), z quanto aparecem, w altura (m)
float _DL_Frost;            // 1 em fase coberta de neve: ela assenta nas saliências das paredes
float _DL_SpecOcc;          // 1 / brilho do ambiente aberto
#define DL_MAX_BURNS 12
float4 _DL_Burns[DL_MAX_BURNS];     // xyz centro, w raio
float4 _DL_BurnHeat[DL_MAX_BURNS];  // x brasa
int _DL_BurnCount;

// Luz rebatida da fase (Bounce.cs): rgb das lâmpadas e peso; sentido e quanto do céu; rgb do sol; sentido da luz das lâmpadas.
TEXTURE3D(_DL_GiLamp); TEXTURE3D(_DL_GiSky); TEXTURE3D(_DL_GiSun); TEXTURE3D(_DL_GiFlow); SAMPLER(sampler_DL_GiLamp);
float4 _DL_GiMin;           // xyz canto, w 1 se há grade
float4 _DL_GiScale;         // xyz 1/tamanho, w lado da célula
float _DL_GiFloor;          // parte do céu que chega ao ponto mais fechado

float DLHash(float n) { return frac(sin(n) * 43758.5453); }
float3 DLHash3(float n) { return frac(sin(float3(n, n + 1.7, n + 3.1)) * float3(43758.5453, 22578.1459, 19642.3490)); }
/// Nuvens baixas vistas de cima, 0 a 1. O céu e a sombra no chão leem o mesmo desenho, então a sombra é da nuvem que passa.
float DLCloud(float2 xz)
{
    float2 uv = (xz + _DL_Clouds.xy) / 420.0;
    float n = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, uv, 0).r * 0.7 + SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, uv * 3.0, 0).g * 0.3;
    return smoothstep(0.6, 0.8, n) * _DL_Clouds.z;
}
/// Quanto do sol chega ao ponto por baixo das nuvens baixas.
float DLCloudSun(float3 p, float3 toSun)
{
    if (_DL_Clouds.z < 0.01) return 1;
    return 1.0 - 0.6 * DLCloud(p.xz + toSun.xz / max(toSun.y, 0.25) * (_DL_Clouds.w - p.y));
}
float DLLum(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

/// Ambiente no ponto: o do céu (`open`, sem obstáculo) vezes o que dele chega ali, mais o que lâmpadas e sol rebatem. Fora da grade, só o do céu.
half3 DLAmbient(float3 p, float3 n, half3 open)
{
    float3 at = (p + n * _DL_GiScale.w * 0.55 - _DL_GiMin.xyz) * _DL_GiScale.xyz;
    if (_DL_GiMin.w < 0.5 || any(at < 0.0) || any(at > 1.0)) return open;
    float4 lamp = SAMPLE_TEXTURE3D_LOD(_DL_GiLamp, sampler_DL_GiLamp, at, 0), sky = SAMPLE_TEXTURE3D_LOD(_DL_GiSky, sampler_DL_GiLamp, at, 0);
    float3 sun = SAMPLE_TEXTURE3D_LOD(_DL_GiSun, sampler_DL_GiLamp, at, 0).rgb, flow = SAMPLE_TEXTURE3D_LOD(_DL_GiFlow, sampler_DL_GiLamp, at, 0).xyz; float k = 1.0 / max(lamp.a, 1e-4);
    lamp.rgb *= k; sky *= k; sun *= k; flow *= k;
    float mean = max(dot(lamp.rgb, 1.0 / 3.0), 1e-4), side = clamp(1.0 + 2.0 * dot(flow, n) / mean, 0.25, 2.0);
    return open * (_DL_GiFloor + 1.15 * pow(saturate(sky.w + 2.0 * dot(sky.xyz, n)), 0.65)) + lamp.rgb * side * 2.4 + sun * _MainLightColor.rgb * 1.3;
}

/// Altura do teto mais alto sobre o ponto; muito baixa onde não há mapa.
float DLRoofLod(float2 xz)
{
    float2 uv = (xz - _DL_ShelterMin.xz) * _DL_ShelterScale.xy;
    float h = SAMPLE_TEXTURE2D_LOD(_DL_Shelter, sampler_DL_Shelter, uv, 0).r;
    bool inside = all(uv > 0.0) && all(uv < 1.0) && _DL_ShelterMin.w > 0.5;
    return inside ? h : -1000.0;
}
/// 1 a céu aberto, 0 debaixo de teto.
float DLOpenSky(float3 p, float3 n)
{
    float roof = DLRoofLod(p.xz + n.xz * 0.3);
    return smoothstep(-0.55, -0.15, p.y + 0.05 - roof);
}
#endif
