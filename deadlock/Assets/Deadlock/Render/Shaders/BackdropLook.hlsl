#ifndef DEADLOCK_BACKDROP_LOOK_INCLUDED
#define DEADLOCK_BACKDROP_LOOK_INCLUDED
// Desenho das faces do entorno. Tudo em metros, filtrado pela largura do pixel e trocado pela média quando o detalhe some na distância.
#define K_PLAIN 0
#define K_HOMES 1
#define K_OFFICE 2
#define K_SHED 3
#define K_TILES 4
#define K_LEAF 5
#define K_CRATE 6
#define K_GROUND 7
#define K_HILL 8
#define K_DASH 9
#define K_SHEDROOF 10
#define K_FLATROOF 11
#define K_GLASS 12

#define WINDOW_DEPTH 0.2
#define NOISE_SIZE 256.0

/// Quanto do pixel de largura w cai entre lo e hi.
float Fill(float x, float lo, float hi, float w) { return saturate((min(x + w * 0.5, hi) - max(x - w * 0.5, lo)) / max(w, 1e-4)); }
float Fill2(float2 x, float2 lo, float2 hi, float2 w) { return Fill(x.x, lo.x, hi.x, w.x) * Fill(x.y, lo.y, hi.y, w.y); }
/// Risco que se repete a cada `step` metros; some na média quando fica menor que o pixel.
float Line(float x, float step, float wide, float w)
{
    float q = abs(frac(x / step + 0.5) - 0.5) * step;
    return lerp(Fill(q, -wide * 0.5, wide * 0.5, w), wide / step, smoothstep(0.4, 1.0, w / step));
}
/// Largura do pixel no mundo, medida fora dos desvios: dentro deles não há derivada.
static float Pixel;
half4 Noise(float2 at, float scale) { return SAMPLE_TEXTURE2D_LOD(_DL_Noise, sampler_DL_Noise, at, log2(max(Pixel * scale * NOISE_SIZE, 1.0))); }

/// Reboco: manchas largas, escorrido sob a chuva e barro no pé.
void Plaster(inout Look s, float2 wuv, float2 uv, float high, float amount)
{
    half4 a = Noise(wuv * 0.071, 0.071), b = Noise(wuv.yx * 0.33 + 0.37, 0.33);
    float run = Noise(float2(wuv.x * 0.29, wuv.y * 0.019), 0.29).b;
    s.albedo *= 1.0 + (a.r * 0.6 + b.g * 0.4 - 0.5) * 0.5 * amount;
    s.albedo *= 1.0 - 0.34 * amount * smoothstep(0.55, 0.9, run) * smoothstep(0.3, 0.7, b.g);
    s.albedo *= 1.0 - 0.45 * amount * exp(-uv.y * 1.6) * (0.4 + b.r);
    s.albedo *= 1.0 - 0.3 * amount * exp(-max(high - uv.y, 0.0) * 1.8) * smoothstep(0.35, 0.75, a.g + b.b * 0.3);
}

void Facade(inout Look s, Varyings i, float3 ng, float3 tan, float3 bit, float2 wuv, float2 fw, bool office)
{
    float2 uv = i.uv, size = i.wear.xy; float seed = i.wear.w; half3 wall = s.albedo;
    bool brick = !office && frac(seed * 17.13) < 0.22;
    if (brick)
    {
        float row = floor(uv.y / 0.075), gap = max(Line(uv.y, 0.075, 0.014, fw.y), Line(uv.x + frac(row * 0.5) * 0.24, 0.24, 0.014, fw.x));
        float each = DLHash(row * 7.1 + floor((uv.x + frac(row * 0.5) * 0.24) / 0.24 + 0.5) * 3.3);
        s.albedo = lerp(s.albedo * half3(0.86, 0.6, 0.5) * lerp(0.75 + 0.5 * each, 1.0, smoothstep(0.03, 0.1, fw.y)), s.albedo * 0.95, gap * 0.6);
    }
    Plaster(s, wuv, uv, size.y, brick ? 0.6 : 1.0);
    if (size.x < 2.2 || size.y < 2.2) return;

    float pitch = office ? 1.6 : 2.7 + frac(seed * 7.3) * 1.1;
    float2 many = max(1.0, floor(size / float2(pitch, 3.05) + 0.5)), cell = size / many, id = clamp(floor(uv / cell), 0.0, many - 1.0), q = uv - id * cell;
    float2 w = min(fw, cell * 0.8); float gone = smoothstep(0.3, 0.85, max(fw.x / cell.x, fw.y / cell.y));
    float3 r = DLHash3(dot(id, float2(17.3, 41.7)) + seed * 97.0), r2 = DLHash3(dot(id, float2(29.1, 13.9)) + seed * 53.0);
    bool ground = id.y < 0.5, shop = ground && !office && frac(seed * 5.7) < 0.4, door = ground && !office && !shop && r.x < 0.3, blind = !office && !ground && r.y < 0.07;
    float wide = office ? cell.x - 0.1 : shop ? cell.x - 0.6 : door ? 1.05 : lerp(0.95, 1.5, frac(seed * 13.1));
    float2 lo = float2((cell.x - wide) * 0.5, office ? 0.95 : door || shop ? 0.06 : 0.95), hi = float2((cell.x + wide) * 0.5, min(cell.y - 0.3, office ? 2.7 : 2.35));
    float hole = blind ? 0.0 : Fill2(q, lo, hi, w);

    // Laje de cada andar, com a sombra dela na parede de baixo.
    float band = ground ? 0.0 : Fill(q.y, 0.0, office ? 0.1 : 0.16, w.y);
    s.albedo *= 1.0 + 0.18 * band - 0.3 * Fill(q.y, cell.y - 0.14, cell.y, w.y) * (office ? 0.5 : 1.0);
    if (!office)
    {
        // Moldura, peitoril e a sombra dele, veneziana e aparelho de ar.
        float trim = frac(seed * 9.7) < 0.55 ? Fill2(q, lo - 0.13, hi + 0.13, w) : 0.0;
        float sill = door || shop || blind ? 0.0 : Fill2(q, float2(lo.x - 0.12, lo.y - 0.09), float2(hi.x + 0.12, lo.y), w);
        float under = door || shop || blind ? 0.0 : Fill2(q, float2(lo.x - 0.12, lo.y - 0.36), float2(hi.x + 0.12, lo.y - 0.09), w);
        s.albedo = lerp(s.albedo, lerp(wall, half3(0.62, 0.6, 0.55), 0.6), blind ? 0.0 : max(trim, sill) * 0.85);
        s.albedo *= 1.0 - under * 0.4 * smoothstep(lo.y - 0.36, lo.y - 0.09, q.y);
        if (!ground && !blind && frac(seed * 3.9) < 0.4)
        {
            half3 dye = frac(seed * 23.0) < 0.35 ? half3(0.06, 0.16, 0.12) : frac(seed * 23.0) < 0.7 ? half3(0.07, 0.13, 0.2) : half3(0.17, 0.09, 0.05);
            float leaf = wide * 0.5, pair = Fill2(q, float2(lo.x - leaf, lo.y), float2(lo.x - 0.02, hi.y), w) + Fill2(q, float2(hi.x + 0.02, lo.y), float2(hi.x + leaf, hi.y), w);
            s.albedo = lerp(s.albedo, dye * (1.0 - 0.55 * Line(q.y, 0.07, 0.025, fw.y)), saturate(pair)); s.rough = lerp(s.rough, 0.6, saturate(pair));
        }
        else if (!ground && r2.z > 0.8)
        {
            float2 at = float2(cell.x * 0.5, lo.y - 0.62); float unit = Fill2(q, at - float2(0.4, 0.26), at + float2(0.4, 0.26), w), fan = 1.0 - smoothstep(0.19, 0.19 + max(w.x, 0.01), distance(q, at - float2(0.12, 0.0)));
            s.albedo = lerp(s.albedo, half3(0.5, 0.5, 0.47) * (1.0 - 0.75 * fan), unit);
        }
    }

    // Atrás do vão: requadro, caixilho, vidro e cortina no lugar que o ponto de vista manda.
    float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS), vt = float3(dot(v, tan), dot(v, bit), max(dot(v, ng), 0.12)), sun = _MainLightPosition.xyz, st = float3(dot(sun, tan), dot(sun, bit), dot(sun, ng));
    float deep = office ? 0.07 : WINDOW_DEPTH; float2 g = q - vt.xy / vt.z * deep, c = q - vt.xy / vt.z * (deep + 0.3);
    float pane = Fill2(g, lo, hi, w), lightIn = st.z > 0.02 ? Fill2(g + st.xy / st.z * deep, lo, hi, max(w, 0.02)) : 0.0;
    float rim = office ? 0.035 : 0.06, glass = Fill2(g, lo + rim, hi - rim, w);
    if (!door) glass *= 1.0 - Fill(g.x, cell.x * 0.5 - 0.025, cell.x * 0.5 + 0.025, w.x) * (office ? 0.0 : 1.0);
    if (!office) glass *= 1.0 - Fill(g.y, lerp(lo.y, hi.y, 0.7) - 0.02, lerp(lo.y, hi.y, 0.7) + 0.02, w.y);
    half3 frame = office ? half3(0.12, 0.125, 0.13) : frac(seed * 31.0) < 0.6 ? half3(0.6, 0.58, 0.53) : half3(0.16, 0.1, 0.06);
    // Cortina aos lados ou persiana até certa altura.
    float side = wide * 0.5 * r2.x, cloth = r.z < 0.45 ? smoothstep(side, side + 0.05, abs(c.x - cell.x * 0.5)) : r.z < 0.8 ? step(lerp(hi.y, lo.y, r2.y * 0.8), c.y) : 0.0;
    half3 inside = lerp(half3(0.012, 0.013, 0.015), lerp(half3(0.5, 0.47, 0.4), half3(0.34, 0.36, 0.38), r2.y) * (0.75 + 0.25 * sin(c.x * 38.0) * (r.z < 0.45 ? 1.0 : 0.0)) * 0.6, cloth);
    bool closed = shop && r.z > 0.55, solid = door || closed;
    if (closed) inside = half3(0.2, 0.21, 0.2) * (1.0 - 0.45 * Line(g.y, 0.09, 0.03, fw.y));
    if (door) inside = frame * (1.0 - 0.5 * Line(g.x - lo.x, wide * 0.5, 0.03, fw.x));
    half3 behind = lerp(frame, inside, glass) * lerp(0.42, 1.0, lightIn);
    behind = lerp(wall * 0.55, behind, pane);
    float clear = pane * glass * (solid ? 0.0 : 1.0), warm = !solid && r2.x < i.color.a ? 1.0 : 0.0;
    s.albedo = lerp(s.albedo, behind, hole); s.rough = lerp(s.rough, lerp(0.75, 0.06, clear), hole);
    s.normal = normalize(ng + (tan * (r.x - 0.5) + bit * (r.y - 0.5)) * 0.035 * clear * hole);
    s.glow = half3(1.0, 0.62, 0.28) * (0.35 + 0.9 * r.y) * (0.5 + 0.5 * cloth) * warm * clear * hole * (1.0 - gone);

    // Longe demais para ver janela: a cor média da fachada.
    float part = wide * (hi.y - lo.y) / (cell.x * cell.y) * 0.8;
    s.albedo = lerp(s.albedo, wall * (1.0 - part) * 0.88 + half3(0.05, 0.05, 0.05) * part, gone); s.rough = lerp(s.rough, 0.7, gone); s.normal = normalize(lerp(s.normal, ng, gone));
    s.glow += half3(1.0, 0.62, 0.28) * i.color.a * part * 0.6 * gone;
}

/// Chapa trapezoidal: canal largo e costela estreita, em folhas com tom próprio; a ferrugem nasce na emenda e no parafuso e escorre.
void Ribs(inout Look s, float3 ng, float3 tan, float2 wuv, float2 uv, float2 size, float2 fw, float step, float rust, float seed)
{
    float q = frac(uv.x / step), w = max(fw.x / step, 0.015), near = 1.0 - smoothstep(0.25, 0.7, fw.x / step), rise = Fill(q, 0.52, 0.64, w), fall = Fill(q, 0.86, 0.98, w);
    s.normal = normalize(ng + tan * (fall - rise) * 0.95 * near); s.albedo *= 1.0 - near * (0.3 * (Fill(q, 0.46, 0.52, w) + Fill(q, 0.98, 1.0, w) + Fill(q, 0.0, 0.04, w)) - 0.1 * Fill(q, 0.64, 0.86, w));
    // Folha de quatro costelas por 3 m; `drop` é a distância até a emenda de cima, de onde a água desce.
    float2 leaf = float2(step * 4.0, 3.0), id = floor(uv / leaf); float each = DLHash(dot(id, float2(3.1, 57.0)) + seed * 11.0), clear = 1.0 - smoothstep(0.2, 0.6, max(fw.x / leaf.x, fw.y / leaf.y)), drop = min(3.0 - frac(uv.y / 3.0) * 3.0, max(size.y - uv.y, 0.0));
    half4 n = Noise(wuv * 0.09, 0.09), m = Noise(wuv.yx * 0.6 + 0.2, 0.6); float run = Noise(float2(wuv.x * 0.9, wuv.y * 0.03), 0.9).b;
    s.albedo *= lerp(1.0, 0.78 + 0.4 * each, clear) * (0.8 + 0.4 * n.r);
    s.albedo = lerp(s.albedo, DLLum(s.albedo) * half3(1.35, 1.38, 1.4) + 0.03, (each > 0.93 ? 1.0 : 0.0) * clear * 0.8);
    s.albedo *= 1.0 - 0.45 * Line(uv.y, 3.0, 0.025, fw.y) - 0.2 * near * smoothstep(0.12, 0.0, drop);
    float bolt = Fill(abs(q - 0.25) * step, 0.0, 0.014, fw.x) * Line(uv.y + 0.12, 1.5, 0.028, fw.y) * near;
    float from = exp(-drop * 1.3) * smoothstep(0.42, 0.75, run), spot = exp(-abs(q - 0.25) * step * 22.0) * exp(-frac((1.38 - uv.y) / 1.5) * 1.5 * 3.0) * near;
    float old = saturate(smoothstep(0.6, 0.85, n.g * 0.6 + m.r * 0.4) * 0.7 + from * 0.8 + spot * 0.5 * m.r * 2.0 + exp(-uv.y * 2.2) * m.g * 0.8) * rust * lerp(1.0, 0.5 + each, clear);
    s.albedo = lerp(s.albedo, lerp(half3(0.06, 0.042, 0.034), half3(0.165, 0.088, 0.052), saturate(m.g * 0.8 + run * 0.4)), saturate(old) * 0.75); s.albedo = lerp(s.albedo, half3(0.3, 0.3, 0.29), bolt * 0.6);
    s.rough = lerp(0.48 + 0.15 * m.b, 0.9, saturate(old)); s.metal = 0.35 * (1.0 - saturate(old));
}

Look Draw(Varyings i)
{
    float bump = 0, raise = 0; float3 grain = fwidth(i.positionWS); Pixel = (grain.x + grain.y + grain.z) * 0.5;
    Look s = (Look)0; float3 p = i.positionWS, ng = normalize(i.normalWS), tan = normalize(i.tangentWS.xyz), bit = i.tangentWS.w * cross(ng, tan), an = abs(ng);
    float2 uv = i.uv, size = i.wear.xy, fw = max(fwidth(uv), 1e-4), wuv = an.y > 0.6 ? p.xz : an.x > an.z ? p.zy : p.xy; int kind = (int)(i.wear.z + 0.5); float seed = i.wear.w;
    s.albedo = i.color.rgb; s.normal = ng; s.rough = 0.85; s.ao = 1; s.alpha = 1;
    [branch] if (kind == K_HOMES || kind == K_OFFICE) Facade(s, i, ng, tan, bit, wuv, fw, kind == K_OFFICE);
    else [branch] if (kind == K_SHED)
    {
        Ribs(s, ng, tan, wuv, uv, size, fw, 0.32, 0.7, seed);
        // Janelas altas de galpão: fita de vidro velho com montantes.
        if (size.x > 7.0 && size.y > 5.0)
        {
            float top = size.y - 1.0, strip = Fill2(uv, float2(1.2, top - 1.3), float2(size.x - 1.2, top), fw), bars = max(Line(uv.x - 1.2, 0.9, 0.06, fw.x), Line(uv.y - top, 0.65, 0.05, fw.y));
            float3 r = DLHash3(floor((uv.x - 1.2) / 0.9) * 3.7 + floor((uv.y - top) / 0.65) * 17.0 + seed * 31.0);
            s.albedo = lerp(s.albedo, lerp(half3(0.03, 0.035, 0.035) + r.x * r.x * 0.1, half3(0.16, 0.16, 0.15), bars), strip); s.rough = lerp(s.rough, lerp(0.12 + 0.3 * r.y, 0.7, bars), strip); s.metal *= 1.0 - strip;
            s.normal = normalize(lerp(s.normal, ng + (tan * (r.y - 0.5) + bit * (r.z - 0.5)) * 0.05, strip));
        }
        s.albedo = lerp(s.albedo, half3(0.24, 0.235, 0.22) * (0.8 + 0.4 * Noise(wuv * 0.2, 0.2).r), Fill(uv.y, 0.0, 0.7, fw.y) * (size.y > 4.0 ? 1.0 : 0.0));
    }
    else [branch] if (kind == K_SHEDROOF) Ribs(s, ng, tan, wuv, uv, size, fw, 0.42, 0.85, seed);
    else [branch] if (kind == K_TILES)
    {
        float2 step = float2(0.23, 0.36); float near = 1.0 - smoothstep(0.3, 0.8, max(fw.x / step.x, fw.y / step.y)); float2 t = uv / step, id = floor(t), f = t - id;
        float each = DLHash(id.x * 3.1 + id.y * 57.0 + seed * 11.0); half4 n = Noise(wuv * 0.11, 0.11), m = Noise(wuv.yx * 0.5, 0.5);
        s.albedo *= lerp(1.0, (0.72 + 0.5 * each) * (1.0 - 0.6 * smoothstep(0.14, 0.0, f.y)) * (0.7 + 0.3 * sin(f.x * PI)), near);
        s.normal = normalize(ng + tan * -cos(f.x * PI) * 0.6 * near + bit * -0.12 * near);
        s.albedo = lerp(s.albedo * (0.75 + 0.5 * n.r), half3(0.07, 0.075, 0.045), smoothstep(0.6, 0.85, n.g * 0.6 + m.r * 0.4) * 0.6); s.rough = 0.8;
    }
    else [branch] if (kind == K_LEAF)
    {
        // Massa de folhas: claros e buracos escuros em três tamanhos, com neve por cima quando a face pede (largura).
        float2 a = p.xy + p.z * float2(0.71, 0.37), b = p.zy + p.x * float2(0.33, 0.83); float far = saturate(distance(p, _WorldSpaceCameraPos) / 90.0);
        float n1 = lerp(Noise(a * 0.21, 0.21).g, Noise(b * 0.21, 0.21).g, 0.5), n2 = lerp(Noise(a * 0.9, 0.9).a, Noise(b * 0.9, 0.9).a, an.x), n3 = lerp(Noise(a * 2.7, 2.7).a, Noise(b * 2.7, 2.7).a, an.x);
        float h = n1 * 0.4 + n2 * 0.35 + lerp(n3, 0.5, far) * 0.25, hole = smoothstep(0.36, 0.6, h);
        raise = h; bump = 0.55 * (1.0 - 0.6 * far); s.albedo *= lerp(0.22, 1.35, hole) * lerp(half3(1, 1, 1), half3(1.25, 1.12, 0.75), n1 * n2); s.ao = lerp(0.35, 1.0, hole);
        float cap = saturate(size.x) * smoothstep(0.15, 0.6, ng.y + (n2 - 0.5) * 1.2) * smoothstep(0.35, 0.5, h);
        s.albedo = lerp(s.albedo, half3(0.72, 0.76, 0.84), cap * 0.9); s.rough = 0.9;
    }
    else [branch] if (kind == K_CRATE)
    {
        Ribs(s, ng, tan, wuv, uv, size, fw, 0.28, 0.45, seed);
        float2 to = min(uv, size - uv); float rim = 1.0 - Fill(min(to.x, to.y), 0.13, 1e3, max(fw.x, fw.y));
        s.albedo = lerp(s.albedo, i.color.rgb * 0.75, rim); s.normal = normalize(lerp(s.normal, ng, rim));
        if (size.x < 2.9 && size.y < 3.0) { float bar = Fill(abs(abs(uv.x - size.x * 0.5) - size.x * 0.2), 0.0, 0.03, fw.x) + Fill(abs(uv.x - size.x * 0.5), 0.0, 0.012, fw.x); s.albedo = lerp(s.albedo, i.color.rgb * 0.35, saturate(bar)); }
    }
    else [branch] if (kind == K_GROUND || kind == K_DASH)
    {
        half4 n = Noise(p.xz * 0.043, 0.043), m = Noise(p.zx * 0.31 + 0.3, 0.31), g = Noise(p.xz * 1.7, 1.7); bool pale = DLLum(i.color.rgb) > 0.16; float near = 1.0 - smoothstep(0.03, 0.2, max(fw.x, fw.y));
        s.albedo *= (0.72 + 0.56 * (n.r * 0.6 + m.g * 0.4)) * lerp(1.0, 0.82 + 0.36 * g.a, near);
        float crack = 1.0 - smoothstep(0.0, 0.035, abs(m.g - 0.5)); s.albedo *= 1.0 - 0.45 * crack * near * smoothstep(0.45, 0.6, n.b);
        if (pale) s.albedo *= 1.0 - 0.3 * near * max(Line(p.x, 1.2, 0.02, fw.x), Line(p.z, 1.2, 0.02, fw.y));
        else s.albedo = lerp(s.albedo, s.albedo * 0.62, smoothstep(0.6, 0.64, n.g) * 0.7);
        if (kind == K_DASH) s.albedo = lerp(half3(0.07, 0.072, 0.075), s.albedo, Fill(frac(max(uv.x, uv.y) / 6.0) * 6.0, 0.0, 3.0, max(fw.x, fw.y)) * smoothstep(0.25, 0.5, m.r + 0.12));
        s.rough = 0.88 - 0.15 * n.g;
    }
    else [branch] if (kind == K_HILL)
    {
        half4 a = Noise(p.xz * 0.0061, 0.0061), b = Noise(p.zx * 0.027 + 0.4, 0.027), c = Noise(p.xz * 0.11, 0.11); bool pale = DLLum(i.color.rgb) > 0.35; float steep = 1.0 - ng.y, mix = a.g * 0.5 + b.r * 0.35 + c.g * 0.15;
        float wood = smoothstep(0.42, 0.56, mix) * (1.0 - smoothstep(0.75, 1.0, uv.y)), rock = smoothstep(0.32, 0.55, steep + (b.g - 0.5) * 0.4 + (c.r - 0.5) * 0.2);
        half3 tree = pale ? half3(0.035, 0.05, 0.05) : i.color.rgb * half3(0.3, 0.38, 0.28), stone = pale ? half3(0.17, 0.18, 0.2) : i.color.rgb * half3(0.85, 0.78, 0.72);
        s.albedo *= 0.75 + 0.5 * b.b; s.albedo = lerp(s.albedo, stone * (0.6 + 0.8 * c.r), rock * 0.8); s.albedo = lerp(s.albedo, tree * (0.5 + c.a), wood * (pale ? 0.75 : 0.85));
        raise = b.g * 6.0 + c.g * 2.0 * (1.0 + wood); bump = 0.7; s.rough = 0.95;
    }
    else [branch] if (kind == K_FLATROOF)
    {
        half4 n = Noise(p.xz * 0.12, 0.12), m = Noise(p.zx * 0.7, 0.7); s.albedo = lerp(i.color.rgb, half3(0.2, 0.195, 0.185), 0.75) * (0.6 + 0.5 * n.r + 0.3 * m.g); s.albedo *= 1.0 - 0.4 * smoothstep(0.6, 0.75, n.g);
    }
    else [branch] if (kind == K_GLASS) { s.albedo = i.color.rgb; s.rough = 0.05; }
    else { Plaster(s, wuv, uv, size.y, 0.7); s.rough = 0.8; }

    float3 bent = Bump(ng, p, raise, bump); if (bump > 0) s.normal = bent;

    // Chuva: escurece e alisa.
    float wet = _DL_Weather.x * (kind == K_LEAF || kind == K_HILL ? 0.4 : kind == K_GROUND || kind == K_DASH ? 1.0 : 0.6);
    [branch] if (wet > 0.004)
    {
        half porous = saturate((s.rough - 0.25) * 1.6) * (1.0 - s.metal); float pool = kind == K_GROUND || kind == K_DASH ? smoothstep(0.55, 0.66, Noise(p.xz * 0.083, 0.083).r) : 0.0;
        s.albedo *= lerp(1.0, 0.6, wet * porous); s.rough = lerp(s.rough, min(s.rough, lerp(0.42, 0.05, pool)), wet);
    }
    s.rough = clamp(s.rough, 0.03, 1.0); s.albedo = saturate(s.albedo);
    return s;
}

void BackdropFrag(Varyings i, out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    Look s = Draw(i); InputData d; FillInput(i, s.normal, d);
    half3 col = Lit(d, s);
    // A serra fica no fim da neblina e viraria um recorte liso: chuva e neve deixam um resto dela à vista; só a neblina densa esconde tudo.
    half3 veil = MixFog(half3(0, 0, 0), d.fogCoord); half clear = saturate(MixFog(half3(1, 1, 1), d.fogCoord).r - veil.r), keep = (int)(i.wear.z + 0.5) == K_HILL ? max(pow(clear, 0.45), 0.34 * smoothstep(55.0, 100.0, -unity_FogParams.w / min(unity_FogParams.z, -1e-5))) : clear;
    outColor = half4(col * keep + veil * ((1.0 - keep) / max(1.0 - clear, 1e-3)), 1.0);
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}
#endif
