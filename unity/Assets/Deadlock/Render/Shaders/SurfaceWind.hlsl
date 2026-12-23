#ifndef DEADLOCK_WIND_INCLUDED
#define DEADLOCK_WIND_INCLUDED
/// Balanço da copa: a árvore inteira, o galho e o tremor da folha. Cor do vértice opcional: R galho, G folha.
float3 DLSway(float3 pw, float3 po, float4 color)
{
    float3 root = GetObjectToWorldMatrix()._m03_m13_m23;
    float force = _DL_Weather.w, h = max(0.0, pw.y - root.y), t = _Time.y;
    float2 dir = _DL_Wind.xz;
    float gust = 0.55 + 0.45 * sin(t * 0.7 + dot(root.xz, dir) * 0.13) * sin(t * 0.31 + root.x * 0.05);
    float trunk = pow(min(h, 14.0) * 0.09, 1.8) * (0.35 * gust + 0.10 * sin(t * 1.3 + root.x));
    float ph = dot(pw, float3(0.9, 0.6, 0.8));
    float branch = sin(t * 2.1 + ph * 1.1) * 0.5 + sin(t * 3.7 + ph * 2.3) * 0.25;
    float flutter = sin(t * 9.0 + ph * 11.0) * sin(t * 6.1 + ph * 7.0);
    float loose = saturate(length(pw.xz - root.xz) * 0.35 + 0.15);
    float3 o = float3(dir.x, 0, dir.y) * (trunk + branch * 0.045 * loose * gust) + float3(0.3, 0.8, 0.5) * flutter * 0.012 * loose;
    return pw + o * force * _WindAmount;
}
#endif
