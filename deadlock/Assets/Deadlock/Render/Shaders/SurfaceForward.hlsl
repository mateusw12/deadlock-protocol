#ifndef DEADLOCK_SURFACE_FORWARD_INCLUDED
#define DEADLOCK_SURFACE_FORWARD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "DeadlockCommon.hlsl"
#include "Reflect.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

#if defined(DL_MED) || defined(DL_HIGH)
    #define DL_DETAIL 1
#endif
// Recursos de material são dynamic_branch (ver Surface.shader). Quem inclui sem declarar (folha, rodapé, fundo) não os tem.
#ifndef _NORMALMAP_KEYWORD_DECLARED
    #define _NORMALMAP false
#endif
#ifndef _METALLICSPECGLOSSMAP_KEYWORD_DECLARED
    #define _METALLICSPECGLOSSMAP false
#endif
#ifndef _EMISSION_KEYWORD_DECLARED
    #define _EMISSION false
#endif
#ifndef _WORLDUV_KEYWORD_DECLARED
    #define _WORLDUV false
#endif
#ifndef _BREAKUP_KEYWORD_DECLARED
    #define _BREAKUP false
#endif
#ifndef _SNOW_KEYWORD_DECLARED
    #define _SNOW false
#endif
#ifndef _WEAR_FACE_KEYWORD_DECLARED
    #define _WEAR_FACE false
#endif
#ifndef _WEAR_COLOR_KEYWORD_DECLARED
    #define _WEAR_COLOR false
#endif

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 texcoord   : TEXCOORD0;
    float2 staticLightmapUV  : TEXCOORD1;
    float2 dynamicLightmapUV : TEXCOORD2;
    float4 wear       : TEXCOORD3;
    float4 color      : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    float4 tangentWS  : TEXCOORD3;
    float4 wear       : TEXCOORD4;
    float4 fogAndBase : TEXCOORD5; // x neblina, y altura do pivô
    half4  color      : TEXCOORD6;
    DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 8);
#ifdef DYNAMICLIGHTMAP_ON
    float2 dynamicLightmapUV : TEXCOORD9;
#endif
#ifdef USE_APV_PROBE_OCCLUSION
    float4 probeOcclusion : TEXCOORD10;
#endif
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

#include "SurfaceWind.hlsl"

Varyings SurfaceVert(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    VertexNormalInputs ni = GetVertexNormalInputs(v.normalOS, v.tangentOS);
#if defined(DL_FOLIAGE)
    posWS = DLSway(posWS, v.positionOS.xyz, v.color);
#endif
    o.positionWS = posWS;
    o.positionCS = TransformWorldToHClip(posWS);
    o.normalWS = ni.normalWS;
    o.tangentWS = float4(ni.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.uv = v.texcoord * _BaseMap_ST.xy / max(_Tile, 1e-3) + _BaseMap_ST.zw;
    o.wear = v.wear;
    o.color = v.color;
#if !defined(DL_FOLIAGE)
    if (!_WEAR_COLOR) o.color.rgb = lerp(half3(1, 1, 1), SRGBToLinear(v.color.rgb), _VertexTint); // com _WEAR_COLOR a cor é máscara
#endif
    o.fogAndBase = float4(ComputeFogFactor(o.positionCS.z), GetObjectToWorldMatrix()._m13, 0, 0);
    OUTPUT_LIGHTMAP_UV(v.staticLightmapUV, unity_LightmapST, o.staticLightmapUV);
#ifdef DYNAMICLIGHTMAP_ON
    o.dynamicLightmapUV = v.dynamicLightmapUV * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
#endif
    OUTPUT_SH4(posWS, o.normalWS, GetWorldSpaceNormalizeViewDir(posWS), o.vertexSH, o.probeOcclusion);
    return o;
}

// ---------------------------------------------------------------- amostras

struct Taps { float2 uv; float2 dx, dy; float2 oa, ob; float k; };

Taps MakeTaps(float2 uv)
{
    Taps t; t.uv = uv; t.dx = ddx(uv); t.dy = ddy(uv); t.oa = 0; t.ob = 0; t.k = 0;
#if defined(DL_DETAIL)
    // Dois recortes deslocados da mesma textura, trocados por um ruído largo: a repetição some.
    [branch] if (_BREAKUP)
    {
        float i = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, uv * 0.037).g * 8.0, f = frac(i); i = floor(i);
        t.oa = frac(sin(float2(3.1, 7.3) * i) * 43.7); t.ob = frac(sin(float2(3.1, 7.3) * (i + 1.0)) * 43.7);
        t.k = smoothstep(0.25, 0.75, f);
    }
#endif
    return t;
}
half4 Tap(TEXTURE2D_PARAM(tex, smp), Taps t)
{
    half4 c;
#if defined(DL_DETAIL)
    [branch] if (_BREAKUP)
    {
        half4 a = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uv + t.oa, t.dx, t.dy);
        half4 b = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uv + t.ob, t.dx, t.dy);
        c = lerp(a, b, smoothstep(0.2, 0.8, t.k - 0.15 * dot(a.rgb - b.rgb, half3(1, 1, 1))));
    }
    else
#endif
        c = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uv, t.dx, t.dy);
    return c;
}

#if defined(DL_HIGH) && !defined(DL_FOLIAGE)
/// Altura guardada no azul da máscara, 0 na fresta e 1 na face, com o mesmo recorte deslocado da cor.
float Tall(float2 uv, Taps t, float k, float lod)
{
    float a = k < 1.0 ? SAMPLE_TEXTURE2D_LOD(_MetallicGlossMap, sampler_MetallicGlossMap, uv + t.oa, lod).b : 0.0;
    float b = k > 0.0 ? SAMPLE_TEXTURE2D_LOD(_MetallicGlossMap, sampler_MetallicGlossMap, uv + t.ob, lod).b : 0.0;
    return lerp(a, b, k);
}
/// Fundura de verdade: segue o olhar para dentro da parede até bater na altura guardada e devolve a textura desse ponto.
/// `v` é o olhar em metros nos eixos da textura. As derivadas ficam as da face lisa: as do ponto achado saltam na beira do tijolo e riscariam o mipmap.
/// Passos: um para cada dois texels atravessados, de 4 a 24. De frente bastam poucos; de lado, mais. Volta quanto do sol (`l`, nos mesmos eixos) a borda vizinha tapa.
float Sink(inout Taps t, float3 v, float3 l, float deep)
{
    float w, h; _MetallicGlossMap.GetDimensions(w, h); float k = smoothstep(0.2, 0.8, t.k), lod = max(0.0, 0.25 * log2(max(dot(t.dx, t.dx) * dot(t.dy, t.dy), 1e-20)) + log2(w));
    float2 run = -v.xy / (v.z + 0.12) * deep * _BaseMap_ST.xy / max(_Tile, 1e-3); float n = clamp(ceil(length(run) * w * exp2(-lod) * 0.5), 4.0, 24.0), pace = 1.0 / n, at = 0.0, gap = 1.0 - Tall(t.uv, t, k, lod);
    [loop] for (int i = 0; i < 24 && gap > 0.0; i++)
    {
        float next = at + pace, g = 1.0 - next - Tall(t.uv + run * next, t, k, lod);
        if (g <= 0.0 || next >= 1.0) { at += pace * saturate(gap / max(gap - g, 1e-4)); break; }
        at = next; gap = g;
    }
    t.uv += run * at; float dark = 0.0;
    [branch] if (l.z > 0.02 && at > 0.02)
    {
        float2 out_ = l.xy / max(l.z, 0.2) * deep * at * _BaseMap_ST.xy / max(_Tile, 1e-3);
        [unroll] for (int j = 1; j <= 4; j++) { float f = j * 0.22; dark = max(dark, (Tall(t.uv + out_ * f, t, k, lod) - 1.0 + at * (1.0 - f)) * (1.15 - f)); }
    }
    return saturate(dark * 5.0) * 0.85;
}
#endif

/// UV em metros pela face dominante e a base que acompanha.
void WorldUV(float3 p, float3 n, out float2 uv, out float3 tan, out float3 bit)
{
    float3 a = abs(n);
    if (a.y > 0.6) { uv = p.xz; tan = float3(1, 0, 0); bit = float3(0, 0, 1); }
    else if (a.x > a.z) { uv = float2(p.z * -sign(n.x), p.y); tan = float3(0, 0, -sign(n.x)); bit = float3(0, 1, 0); }
    else { uv = float2(p.x * sign(n.z), p.y); tan = float3(sign(n.z), 0, 0); bit = float3(0, 1, 0); }
    tan = normalize(tan - n * dot(tan, n)); bit = normalize(bit - n * dot(bit, n));
}

float3 Bump(float3 n, float3 p, float h, float amount)
{
    float3 gx = ddx(p), gy = ddy(p), r1 = cross(gy, n), r2 = cross(n, gx);
    float dt = dot(gx, r1);
    return normalize(abs(dt) * n - sign(dt) * amount * (ddx(h) * r1 + ddy(h) * r2));
}

/// Anéis de gota em duas grades. Devolve a inclinação em xz.
float4 _DL_Puddles; // x força das ondas da chuva, y até onde aparecem (m), z tamanho das poças
float2 Ripples(float2 xz, float rain)
{
    float2 s = 0;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float2 g = xz * (k ? 5.3 : 3.6) + k * 7.7, id = floor(g), f = frac(g) - 0.5;
        float3 h = DLHash3(dot(id, float2(127.1, 311.7)) + k * 17.0);
        float t = frac(_Time.y * (1.1 + h.z * 0.7) + h.x * 9.0);
        float2 d = f - (h.xy - 0.5) * 0.45; float r = length(d);
        float w = sin((r - t * 0.42) * 62.0) * smoothstep(0.06, 0.0, abs(r - t * 0.42)) * (1.0 - t) * step(h.y, rain);
        s += d / max(r, 1e-3) * w;
    }
    return s;
}

// ---------------------------------------------------------------- superfície

struct Look { half3 albedo; half metal, rough, ao; float3 normal; half3 glow; half alpha, glint, dark; }; // dark: sol tapado pelo próprio relevo

/// Altura da neve em metros: ondas largas do vento e marolas menores.
float Drift(float2 q)
{
    float h = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, q * 0.07, 0).r * 0.42;
#if defined(DL_DETAIL)
    h += SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, float2(q.x * 0.21 + q.y * 0.1, q.y * 0.44 - q.x * 0.2) + 0.3, 0).r * 0.09;
#endif
    return h;
}
#if defined(DL_DETAIL)
/// Relevo miúdo da neve em metros: ondinhas do vento (`windy` diz onde), torrões e grão. `lod` é o nível para uma volta do ruído por metro.
float Crisp(float2 q, float bend, float windy, float lod)
{
    float2 w = float2(q.x * 0.8 + q.y * 0.6, q.y * 0.8 - q.x * 0.6);
    float r = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, float2(w.x * 0.95 + bend, w.y * 0.24), max(lod, 0)).r * 2.0 - 1.0;
    float clod = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, q * 0.62 + float2(0.2, 0), max(lod - 0.69, 0)).g, grit = SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, q * 1.9 + float2(0, 0.4), max(lod + 0.93, 0)).b;
    r = 1.0 - r * r; return r * r * windy * 0.02 + clod * 0.03 + grit * 0.0075;
}
#endif

Look Shade(Varyings i, bool front)
{
    Look s = (Look)0;
    float3 p = i.positionWS, ng = normalize(i.normalWS) * (front ? 1.0 : -1.0);
    float3 tan = i.tangentWS.xyz, bit = i.tangentWS.w * cross(i.normalWS, i.tangentWS.xyz);
    float2 uv = i.uv;
    if (_WORLDUV)
    {
        WorldUV(p, ng, uv, tan, bit);
        uv = uv * _BaseMap_ST.xy / max(_Tile, 1e-3) + _BaseMap_ST.zw;
    }
    Taps t = MakeTaps(uv);
#if defined(DL_HIGH) && !defined(DL_FOLIAGE)
    [branch] if (_Relief.x > 0.0)
    {
        float3 eye = _WorldSpaceCameraPos - p; float away = length(eye), deep = _Relief.x * smoothstep(8.0, 4.5, away); eye /= max(away, 1e-3);
        float3 u = normalize(tan), w = normalize(bit), sun = _MainLightPosition.xyz;
        [branch] if (deep > 0.0) s.dark = Sink(t, float3(dot(eye, u), dot(eye, w), saturate(dot(eye, ng))), float3(dot(sun, u), dot(sun, w), dot(sun, ng)), deep) * smoothstep(8.0, 4.5, away);
    }
#endif
    half4 base = Tap(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), t);
    s.alpha = base.a * _BaseColor.a;
#if defined(_ALPHATEST_ON)
    clip(s.alpha - _Cutoff);
#endif
    s.albedo = base.rgb * _BaseColor.rgb;
#if !defined(DL_FOLIAGE)
    if (!_WEAR_COLOR) s.albedo *= i.color.rgb;
#endif
    half h = 0.5;
    [branch] if (_METALLICSPECGLOSSMAP)
    {
        half4 m = Tap(TEXTURE2D_ARGS(_MetallicGlossMap, sampler_MetallicGlossMap), t);
        s.metal = saturate(m.r * _MetalScale); s.rough = saturate((1.0 - m.a) * _RoughScale); s.ao = lerp(1.0, m.g, _OcclusionStrength); h = m.b;
    }
    else { s.metal = _Metallic; s.rough = 1.0 - _Smoothness; s.ao = 1.0; }
    s.normal = ng;
#if defined(DL_DETAIL)
    [branch] if (_NORMALMAP)
    {
        half3 nt = UnpackNormalScale(Tap(TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), t), _BumpScale);
        s.normal = normalize(nt.x * tan + nt.y * bit + nt.z * ng);
    }
#endif

    // Desgaste em metros do mundo: nada repete junto com a textura.
    float3 an = abs(ng);
    float2 wuv = an.y > 0.6 ? p.xz : an.x > an.z ? p.zy : p.xy;
    float wall = 1.0 - smoothstep(0.5, 0.8, an.y);
    half4 nA = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv * 0.083);
#if defined(DL_DETAIL)
    half4 nB = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv.yx * 0.41 + 0.37);
#else
    half4 nB = nA.gbra;
#endif
    float grain = 0.5;
#if defined(DL_DETAIL) && !defined(DL_FOLIAGE)
    // Relevo miúdo da chapa pintada vista de perto, que a foto não tem: casca de laranja e risco.
    [branch] if (_Relief.z > 0.0)
    {
        float2 gx = ddx(wuv), gy = ddy(wuv); const float scale = 1.7; float close = _Relief.z * smoothstep(7.0, 1.5, distance(p, _WorldSpaceCameraPos));
        [branch] if (close > 0.01)
        {
            float2 g = (SAMPLE_TEXTURE2D_GRAD(_DL_Detail, sampler_DL_Detail, wuv * scale, gx * scale, gy * scale).rg * 2.0 - 1.0) * close;
            s.normal = normalize(s.normal + (an.y > 0.6 ? float3(g.x, 0, g.y) : an.x > an.z ? float3(0, g.y, g.x) : float3(g.x, g.y, 0)));
        }
    }
#endif
#if !defined(DL_FOLIAGE)
    {
        half baseMetal = saturate(max(s.metal * 1.6, _Wear.w));
        float macro = nA.r * 0.6 + nB.g * 0.4 - 0.5;
        s.albedo *= 1.0 + macro * _Wear.x * 0.55; s.rough += macro * _Wear.x * 0.4;
        float stain = smoothstep(0.6, 0.82, nA.g * 0.55 + nB.r * 0.45) * _Wear.x * (1.0 - 0.6 * wall);
    #if defined(DL_DETAIL)
        // Mancha e sujeira entram primeiro na fresta e só no fim cobrem a face.
        stain *= lerp(1.0, saturate(1.7 - 1.3 * h), _Relief.y);
    #endif
        s.albedo *= lerp(half3(1, 1, 1), half3(0.62, 0.59, 0.55), stain);
        s.rough -= stain * (0.13 - 0.08 * wall);
        float up; float edgeMask = 0, extra = 0;
        float hv = abs(i.wear.w); float2 toEdge = float2(i.wear.z - abs(i.wear.x), hv - abs(i.wear.y));
        if (_WEAR_FACE) up = i.wear.w > 0.0 ? i.wear.y + hv : 100.0;
        else if (_WEAR_COLOR) { up = 100.0; edgeMask = i.color.r; extra = i.color.g; }
        else up = max(0.0, p.y - i.fogAndBase.y);
        up /= max(_GrimeHeight, 0.05);
        float low = exp(-up * 2.4) * 0.9 + exp(-up * 14.0) * 0.5 + extra;
        float grime = wall * _Wear.y * clamp(low * (0.35 + 1.3 * nB.r), 0.0, 0.85);
        float patches = 0.7;
    #if defined(DL_DETAIL)
        float run = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, float2(wuv.x * 0.31, wuv.y * 0.021)).b;
        grime += wall * _Wear.y * 0.38 * smoothstep(0.62, 0.95, run) * smoothstep(0.25, 0.75, nB.g);
    #endif
    #if defined(DL_DETAIL)
        [branch] if (_Relief.y > 0.0)
        {
            grime = max(grime, (1.0 - wall) * _Wear.y * (0.22 + 0.3 * smoothstep(0.35, 0.7, nA.b * 0.6 + nB.g * 0.4))); // no piso, terra nas juntas
            grime = lerp(grime, 0.92 * smoothstep(h - 0.22, h + 0.22, min(grime, 0.9) * 1.42 - 0.24), _Relief.y);
        }
    #endif
    #if defined(DL_HIGH)
        half4 nC = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv * 0.9 + 0.2);
        patches = 0.25 + 0.75 * smoothstep(0.4, 0.7, nC.g);
        grain = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv * 1.9).a * 0.5 + SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv.yx * 5.3).a * 0.5;
        s.albedo *= 0.9 + 0.2 * grain; s.rough += (grain - 0.5) * 0.18;
    #endif
        s.albedo = lerp(s.albedo, s.albedo * half3(0.36, 0.31, 0.25) + half3(0.012, 0.010, 0.008), saturate(min(grime, 0.9)));
        s.rough += grime * 0.25; s.metal *= 1.0 - 0.6 * saturate(grime);
        float chip = 0;
        if (_WEAR_FACE)
        {
        float edge = min(toEdge.x, toEdge.y), span = min(min(i.wear.z, hv) * 0.22, 0.02);
        chip = (1.0 - smoothstep(0.0, span, edge + (nB.g - 0.62) * span * 2.2 + (grain - 0.5) * span * 2.4)) * _Wear.z * patches;
        }
        else if (_WEAR_COLOR) chip = smoothstep(0.35, 0.75, edgeMask + (nB.g - 0.5) * 0.5 + (grain - 0.5) * 0.4) * _Wear.z * patches;
        half3 bare = lerp(half3(0.14, 0.075, 0.045), half3(0.42, 0.41, 0.40), smoothstep(0.35, 0.65, nB.r));
        s.albedo = lerp(s.albedo, lerp(s.albedo * 0.55, bare, baseMetal), min(chip, 0.85));
        s.metal = saturate(s.metal + chip * baseMetal * 0.6 * smoothstep(0.35, 0.65, nB.r)); s.rough = lerp(s.rough, 0.45, chip * baseMetal * 0.6);
        // Ferrugem por cima da tinta: nasce no rodapé, no topo e nas quinas da peça, escorre, e o recorte vem da foto (canal azul da máscara).
        if (_Rust > 0.0)
        {
            float seat = 0;
            if (_WEAR_FACE) seat = exp(-max(0.0, i.wear.y + hv) * 4.5) * 0.7 + exp(-max(0.0, hv - i.wear.y) * 9.0) * 0.4 + exp(-max(0.0, toEdge.x) * 9.0) * 0.3;
            float amount = h * 0.75 + seat * 0.5 + (nA.b - 0.5) * 1.1 + (nB.b - 0.5) * 0.6 + (grain - 0.5) * 0.25;
            half halo = smoothstep(0.30, 0.75, amount) * _Rust, rust = smoothstep(0.62, 0.82, amount) * _Rust;
            half sun = saturate(nA.a * 0.6 + 0.2) * _Rust * 0.35;
            s.albedo = lerp(s.albedo, dot(s.albedo, half3(0.3, 0.59, 0.11)) * half3(1.22, 1.2, 1.14), sun);
            s.albedo *= lerp(half3(1, 1, 1), half3(0.86, 0.62, 0.42), halo * 0.75);
            s.albedo = lerp(s.albedo, lerp(half3(0.075, 0.034, 0.02), half3(0.27, 0.115, 0.045), saturate(nB.r * 0.8 + grain * 0.6 - 0.2)), rust);
            s.rough = lerp(s.rough, 0.92, max(rust, halo * 0.4)); s.metal *= 1.0 - rust;
        }
    #if defined(DL_HIGH)
        float fine = (1.0 - smoothstep(3.0, 11.0, distance(p, _WorldSpaceCameraPos))) * lerp(0.0011, 0.0003, baseMetal);
        s.normal = Bump(s.normal, p, grain, fine * saturate(_Wear.x * 2.0));
    #endif
    }
#endif

#if !defined(DL_FOLIAGE)
    float lie = 0, smooth_ = 0.5;
#if defined(DL_DETAIL)
    // Fase coberta de neve: ela para no topo de cada pedra e na junta, onde a normal da foto olha para cima, só a céu aberto.
    [branch] if (_DL_Frost * _Relief.y > 0.0 && !_SNOW)
    {
        float drift = smoothstep(0.38, 0.62, nA.r * 0.6 + nB.r * 0.4), ledge = smoothstep(0.66, 0.9, s.normal.y + (nB.g - 0.5) * 0.35) * drift * 0.8;
        float crumb = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv * 2.7).r - 0.5;
        lie = lerp(1.0 - smoothstep(-0.07, 0.07, h - 0.1 - 0.45 * drift + crumb * 0.22), ledge, wall) * _DL_Frost * _Relief.y * DLOpenSky(p, ng);
        lie *= 1.0 - wall * smoothstep(8.0, 20.0, distance(p, _WorldSpaceCameraPos)); // na parede distante o fio de neve vira chuvisco
    }
#endif
    // Pedra, tronco e toco soltos (Stage.Frost), em qualquer nível: camada no que olha para cima, com a beira roída. O ruído vai por xz: numa peça redonda, o das paredes emendaria.
    [branch] if (_Frost.x + _Frost.y > 0.0)
    {
        s.albedo = lerp(s.albedo, DLLum(s.albedo) * half3(0.80, 0.90, 1.0), _Frost.y);
        float rag = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, p.xz * 0.53).g - 0.5 + (SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, p.zx * 2.7).r - 0.5) * 0.45, up = ng.y;
    #if defined(DL_DETAIL)
        up = lerp(ng.y, s.normal.y, 0.45);
    #else
        rag += (SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, p.xz * 7.0 + p.y * 3.0).g - 0.5) * 0.6; // sem a normal da foto, este grão esconde os triângulos da malha
    #endif
        lie = smoothstep(0.57, 0.73, up + rag * 0.6) * _Frost.x; smooth_ = 0.85;
    }
    [branch] if (lie > 0.0)
    {
        s.albedo = lerp(s.albedo, half3(0.80, 0.84, 0.90), lie); s.rough = lerp(s.rough, 0.9, lie); s.metal *= 1.0 - lie; s.normal = normalize(lerp(s.normal, ng, lie * smooth_)); s.ao = lerp(s.ao, 1.0, lie * 0.5);
    }
#endif
    [branch] if (_SNOW)
    {
        // A foto da neve é quase uma cor só: relevo, ondas do vento, torrões, crosta e cristais saem daqui, em metros do mundo.
        const float e = 0.25; float2 q = p.xz + p.y * 0.7; float top = smoothstep(0.3, 0.8, ng.y), away = distance(p, _WorldSpaceCameraPos);
        float h0 = Drift(q); float2 slope = float2(Drift(q + float2(e, 0)) - h0, Drift(q + float2(0, e)) - h0) / e;
        float cavity = 0;
    #if defined(DL_DETAIL)
        float foot = max(length(ddx(p)), length(ddy(p))) * 0.6, close = smoothstep(30.0, 9.0, away) * top;
        [branch] if (close > 0.01)
        {
            const float tiny = 0.012; float lod = log2(max(foot * 256.0, 1e-3)), bend = nB.g * 0.12, windy = smoothstep(0.35, 0.7, nA.b), c0 = Crisp(q, bend, windy, lod);
            slope = slope * 0.86 + float2(Crisp(q + float2(tiny, 0), bend, windy, lod) - c0, Crisp(q + float2(0, tiny), bend, windy, lod) - c0) / tiny * close * 0.72;
            cavity = saturate(1.0 - c0 * 20.0) * close;
        }
    #endif
        s.normal = normalize(s.normal - float3(slope.x, 0, slope.y) * top * 1.4); s.ao *= 1.0 - 0.14 * cavity;
        float hollow = smoothstep(0.62, 0.3, nA.r * 0.65 + nB.r * 0.35);
        s.albedo *= lerp(half3(1.0, 1.0, 1.0), half3(0.74, 0.84, 0.96), (hollow * 0.12 + cavity * 0.12) * top);
        float crust = SAMPLE_TEXTURE2D(_DL_Noise, sampler_DL_Noise, wuv * 2.3 + 0.1).a;
        s.albedo *= 0.93 + 0.14 * crust; s.rough = lerp(0.92, 0.8, smoothstep(0.35, 0.8, nB.g));
    #if defined(DL_DETAIL)
        // Cristais: um pontinho por célula, cada um virado para um lado. A célula cresce com a distância para não cintilar.
        float size = 0.009 * exp2(floor(log2(max(away * 0.7, 1.0)))); float2 g = wuv / size, id = floor(g); float3 r = DLHash3(dot(fmod(id, 811.0), float2(12.71, 31.17)));
        float3 face = normalize(ng + float3(r.x - 0.5, r.z - 0.5, r.y - 0.5) * 1.3), hv = normalize(_MainLightPosition.xyz + GetWorldSpaceNormalizeViewDir(p));
        s.glint = step(r.y, 0.3) * smoothstep(0.34, 0.05, length(g - id - 0.5)) * smoothstep(0.975, 0.998, dot(face, hv)) * smoothstep(26.0, 6.0, away);
    #endif
    }

    // Queimado: marca do objeto, do vértice e das explosões por perto.
    float burn = _Burn, ember = 0;
    if (_WEAR_COLOR) burn = max(burn, i.color.a);
    float ragged = nA.g * 0.35 + nB.r * 0.65;
    [loop] for (int b = 0; b < _DL_BurnCount; b++)
    {
        float d = distance(p, _DL_Burns[b].xyz) / _DL_Burns[b].w;
        float k = 1.0 - smoothstep(0.30, 1.0, d + (ragged - 0.5) * 0.75);
        burn = max(burn, k);
        ember = max(ember, _DL_BurnHeat[b].x * smoothstep(0.5, 0.9, k));
    }
    [branch] if (burn > 0.001)
    {
        float k = smoothstep(0.0, 0.75, burn + (ragged - 0.5) * 0.5 * (1.0 - burn));
        half ash = smoothstep(0.55, 0.8, nB.g) * 0.10;
        s.albedo = lerp(s.albedo, s.albedo * 0.10 + half3(0.012, 0.011, 0.010) + ash * 0.6, k * 0.94);
        s.rough = lerp(s.rough, 0.92, k); s.metal *= 1.0 - 0.75 * k;
        float vein = smoothstep(0.62, 0.86, nB.b * 0.5 + nA.g * 0.3 + grain * 0.35);
        s.glow += half3(1.0, 0.20, 0.025) * 3.5 * ember * vein * k;
    }

    // Molhado: escurece o que é poroso, alisa tudo e junta água nas partes baixas.
    float wet = _DL_Weather.x * _WetResponse;
    if (_WEAR_COLOR) wet *= 1.0 - i.color.b;
    [branch] if (wet > 0.004)
    {
        wet *= DLOpenSky(p, ng) * lerp(1.0, 0.65 + 0.35 * nA.r, wall);
        half porous = saturate((s.rough - 0.25) * 1.6) * (1.0 - s.metal);
        s.albedo *= lerp(1.0, 0.6, wet * porous);
        s.rough = lerp(s.rough, min(s.rough, 0.28 + 0.22 * nB.g), wet);
        float flat = smoothstep(0.93, 0.985, ng.y);
        float fill = flat * smoothstep(1.02 - _Puddles * wet * 0.55 * _DL_Puddles.z, 1.12 - _Puddles * wet * 0.55 * _DL_Puddles.z, nA.r * 0.62 + nB.g * 0.23 + (1.0 - h) * 0.30 + (_Relief.y > 0.0 ? 0.17 : 0.0));
        s.albedo *= lerp(1.0, 0.62, fill); s.rough = lerp(s.rough, 0.035, fill); s.metal *= 1.0 - fill; s.ao = lerp(s.ao, 1.0, fill);
        float3 calm = ng;
        [branch] if (_DL_Puddles.x > 0 && _DL_Weather.y > 0.01)
        {
            float2 r = Ripples(p.xz, _DL_Weather.y) * smoothstep(_DL_Puddles.y, _DL_Puddles.y * 0.27, distance(p, _WorldSpaceCameraPos)) * _DL_Puddles.x;
            calm = normalize(ng + float3(r.x, 0, r.y) * 0.35);
            s.normal = normalize(lerp(s.normal, normalize(s.normal + float3(r.x, 0, r.y) * 0.12 * flat), wet));
        }
        s.normal = normalize(lerp(s.normal, calm, saturate(fill + wet * 0.25)));
    }

    [branch] if (_EMISSION)
    {
        half3 em = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
        float seed = dot(GetObjectToWorldMatrix()._m03_m13_m23, float3(1.7, 3.1, 2.3)), tk = floor(_Time.y * 14.0) + seed * 13.0;
        em *= 1.0 - _Flicker * step(0.72, DLHash(tk)) * (0.4 + 0.6 * DLHash(tk + 4.0));
        s.glow += em;
    }
    s.rough = clamp(s.rough, 0.03, 1.0); s.albedo = saturate(s.albedo);
    return s;
}

void FillInput(Varyings i, float3 n, out InputData d)
{
    d = (InputData)0;
    d.positionWS = i.positionWS; d.positionCS = i.positionCS;
    d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
#endif
    d.fogCoord = InitializeInputDataFog(float4(i.positionWS, 1.0), i.fogAndBase.x);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
#if defined(DYNAMICLIGHTMAP_ON)
    d.bakedGI = SAMPLE_GI(i.staticLightmapUV, i.dynamicLightmapUV, i.vertexSH, n);
    d.shadowMask = SAMPLE_SHADOWMASK(i.staticLightmapUV);
#elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
    #ifdef USE_APV_PROBE_OCCLUSION
    d.bakedGI = SAMPLE_GI(i.vertexSH, GetAbsolutePositionWS(i.positionWS), n, d.viewDirectionWS, i.positionCS.xy, i.probeOcclusion, d.shadowMask);
    #else
    d.bakedGI = SAMPLE_GI(i.vertexSH, GetAbsolutePositionWS(i.positionWS), n, d.viewDirectionWS, i.positionCS.xy, i.probeOcclusion, d.shadowMask);
    #endif
#else
    d.bakedGI = SAMPLE_GI(i.staticLightmapUV, i.vertexSH, n);
    d.shadowMask = SAMPLE_SHADOWMASK(i.staticLightmapUV);
#endif
    d.bakedGI = DLAmbient(i.positionWS, n, d.bakedGI);
}

/// Luz que atravessa folha e lona.
half3 Through(Light l, float3 n, float3 v, half3 albedo, half amount)
{
    half back = saturate(dot(-n, l.direction)) * 0.55 + pow(saturate(dot(-v, normalize(l.direction + n * 0.35))), 5.0) * 0.9;
    half3 tint = saturate(albedo * half3(1.5, 1.75, 0.7));
    return tint * l.color * (l.distanceAttenuation * lerp(0.25, 1.0, l.shadowAttenuation) * back * amount);
}

/// Mesmo modelo do URP, com o reflexo do ambiente apagado onde a luz indireta é fraca.
half3 Lit(InputData d, Look s)
{
    SurfaceData sd = (SurfaceData)0;
    sd.albedo = s.albedo; sd.metallic = s.metal; sd.smoothness = 1.0 - s.rough; sd.occlusion = s.ao; sd.alpha = 1;
    BRDFData b; InitializeBRDFData(sd, b);
    BRDFData coat = (BRDFData)0;
    half4 mask = CalculateShadowMask(d);
    AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(d, sd);
    uint layers = GetMeshRenderingLayer();
    Light sun = GetMainLight(d, mask, ao);
    MixRealtimeAndBakedGI(sun, d.normalWS, d.bakedGI);
    sun.color *= DLCloudSun(d.positionWS, sun.direction) * (1.0 - s.dark);

    half NoV = saturate(dot(d.normalWS, d.viewDirectionWS)), fres = Pow4(1.0 - NoV);
    half open = saturate(DLLum(d.bakedGI) * _DL_SpecOcc);
    half3 refl = DLReflect(reflect(-d.viewDirectionWS, d.normalWS), d.positionWS, b.perceptualRoughness, d.normalizedScreenSpaceUV, open, DLLum(d.bakedGI));
    half3 col = EnvironmentBRDF(b, d.bakedGI, refl, fres) * ao.indirectAmbientOcclusion;
#if defined(DL_FOLIAGE)
    col += saturate(s.albedo * half3(1.3, 1.5, 0.7)) * d.bakedGI * 0.35 * _Translucency * ao.indirectAmbientOcclusion;
#endif
#ifdef _LIGHT_LAYERS
    if (IsMatchingLightLayer(sun.layerMask, layers))
#endif
    {
        col += LightingPhysicallyBased(b, coat, sun, d.normalWS, d.viewDirectionWS, 0, false);
        [branch] if (_SNOW)
        {
        // A luz entra na neve e sai azulada do outro lado da onda; o cristal devolve o sol.
        half facing = dot(d.normalWS, sun.direction); half3 lit = sun.color * (sun.distanceAttenuation * sun.shadowAttenuation);
        col += b.diffuse * half3(0.6, 0.8, 1.0) * lit * (saturate((facing + 0.4) / 1.4) - saturate(facing)) * 0.7 + lit * s.glint * 5.0;
        }
    #if defined(DL_FOLIAGE)
        col += Through(sun, d.normalWS, d.viewDirectionWS, s.albedo, _Translucency);
    #endif
    }
#if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    InputData inputData = d;
    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
        Light l = GetAdditionalLight(lightIndex, d, mask, ao);
        col += LightingPhysicallyBased(b, coat, l, d.normalWS, d.viewDirectionWS, 0, false);
    }
    #endif
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, d, mask, ao);
    #ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(l.layerMask, layers))
    #endif
        {
            col += LightingPhysicallyBased(b, coat, l, d.normalWS, d.viewDirectionWS, 0, false);
        #if defined(DL_FOLIAGE)
            col += Through(l, d.normalWS, d.viewDirectionWS, s.albedo, _Translucency);
        #endif
        }
    LIGHT_LOOP_END
#endif
    return min(col + s.glow, 200.0);
}

void SurfaceFrag(Varyings i, bool front : SV_IsFrontFace, out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(i.positionCS);
#endif
#if defined(DL_FOLIAGE)
    // A normal da copa vale para os dois lados da folha.
    front = front || _LeafCard > 0.5;
#endif
    Look s = Shade(i, front);
    InputData d; FillInput(i, s.normal, d);
    half3 c = Lit(d, s);
    outColor = half4(MixFog(c, d.fogCoord), 1.0);
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}
#endif
