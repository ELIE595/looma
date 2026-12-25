#ifndef LOOMA_CREATURE_LOOK_INCLUDED
#define LOOMA_CREATURE_LOOK_INCLUDED
// Matière des animaux, dessinée sans texture : poil, plume, écaille, peau humide, carapace, corne, œil.
// p = position dans l'espace de l'animal ramené à l'échelle 1 ; u0 = (matière, -, marques, repère) ; u1 = mouvement ou regard.
// Matières et marques : mêmes numéros que Skin et Marks dans LoomaSculptor.cs.

float CHash(float3 p)
{
    p = frac(p * float3(0.1031, 0.1137, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float CNoise(float3 p)
{
    float3 c = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float2 e = float2(0.0, 1.0);
    float a = lerp(lerp(CHash(c), CHash(c + e.yxx), f.x), lerp(CHash(c + e.xyx), CHash(c + e.yyx), f.x), f.y);
    float b = lerp(lerp(CHash(c + e.xxy), CHash(c + e.yxy), f.x), lerp(CHash(c + e.xyy), CHash(c + e.yyy), f.x), f.y);
    return lerp(a, b, f.z);
}

// Tache la plus proche : x = distance, y = hasard de la tache, z = distance à la deuxième
float3 CCell(float3 p)
{
    float3 c = floor(p - 0.5);
    float3 best = float3(9.0, 0.0, 9.0);
    for (int i = 0; i < 8; i++)
    {
        float3 k = c + float3(float(i % 2), float((i / 2) % 2), float(i / 4));
        float h = CHash(k + 7.0);
        float3 q = k + 0.5 + (float3(h, CHash(k + 19.0), CHash(k + 31.0)) - 0.5) * 0.62;
        float d = length(p - q);
        if (d < best.x) { best.z = best.x; best.x = d; best.y = h; }
        else if (d < best.z) best.z = d;
    }
    return best;
}

// Rangées de plumes ou d'écailles qui se recouvrent vers la queue. Rend 0 au bord de chaque pièce, 1 au centre.
float CRows(float2 q)
{
    float2 s = float2(q.x, q.y + 0.5 * fmod(floor(q.x) + 400.0, 2.0));
    float2 f = frac(s) - float2(0.0, 0.5);
    float d = length(float2(1.0 - f.x, f.y * 1.35));
    return smoothstep(0.0, 0.35, abs(d - 0.86) + 0.02) * (0.75 + 0.25 * f.x);
}

// Même motif posé sur les trois faces du corps, fondu entre elles (pas de couture visible)
float CRows3(float3 p, float3 an, float2 k)
{
    float3 w = an * an * an * an;
    w /= w.x + w.y + w.z;
    return CRows(float2(-p.z, p.y) * k) * w.x + CRows(float2(-p.z, p.x) * k) * w.y + CRows(float2(-p.y, p.x) * k) * w.z;
}

struct CLook { float3 albedo; float gloss; float fuzz; float glow; float shine; };

// Œil : cerne, iris, pupille, puis reflet posé par le regard du joueur
float3 EyeLook(float3 n, float3 gaze, float px, float4 color)
{
    float d = dot(n, gaze), across = length((n - gaze * d).xz);
    float pupil = lerp(0.80, 0.80 + 0.17 * saturate(across * 3.0), color.a), aa = max(px * 14.0, 0.02);
    float3 iris = color.rgb * (0.75 + 0.6 * smoothstep(0.35, 0.8, d)) * (0.85 + 0.3 * CNoise(n * 14.0));
    float3 c = lerp(float3(0.008, 0.006, 0.006), iris, smoothstep(0.30 - aa, 0.36 + aa, d));
    return lerp(c, float3(0.004, 0.004, 0.005), smoothstep(pupil - aa, pupil + aa, d));
}

// Les bruits et les rangées sont calculés une seule fois, avec les réglages de la matière : un shader court se prépare
// bien plus vite au premier affichage (navigateur) et coûte moins cher sur téléphone.
CLook CreatureLook(float3 p, float3 n, float px, float4 color, float4 u0, float4 u1)
{
    CLook o;
    int skin = int(u0.x + 0.5), marks = int(u0.z + 0.5);
    float3 c = color.rgb;
    float mark = color.a;
    o.gloss = 0.08; o.fuzz = 0.0; o.glow = 0.0; o.shine = 0.0;
    float3 an = abs(n);
    float2 side = an.y > an.x ? float2(p.z, p.x) : float2(p.z, p.y);
    if (an.z > max(an.x, an.y)) side = float2(p.y, p.x);

    int kind = skin == 7 || mark < 0.01 ? 0 : marks % 16;
    bool plates = skin == 5;

    // taches les plus proches : robe tachetée, ou plaques de la carapace
    float3 v = float3(9.0, 0.0, 9.0);
    if (plates) v = CCell(float3(p.x * 6.2, 0.5, p.z * 5.4));
    else if (kind == 1 || kind == 2) v = CCell(p * (kind == 1 ? 15.0 : 12.5));

    if (kind > 0 && !(plates && kind < 3))
    {
        float m = 0.0, soft = max(px * 6.0, 0.03), w = 0.0;
        if (kind > 1) w = CNoise(kind == 2 ? p * 24.0 + v.y * 40.0 : kind == 3 ? p * 9.0 : kind == 4 ? p * 8.0 : float3(side.y * 55.0, 3.0, side.x * 17.0));
        if (kind == 1) m = 1.0 - smoothstep(0.22 + 0.12 * v.y - soft, 0.22 + 0.12 * v.y + soft, v.x);
        else if (kind == 2)
        {
            float r = 0.34 + 0.08 * v.y, ring = 1.0 - smoothstep(0.075 - soft * 0.5, 0.075 + soft * 1.5, abs(v.x - r));
            float inside = 1.0 - smoothstep(r - 0.05, r + 0.02, v.x), dot0 = 1.0 - smoothstep(0.07, 0.07 + soft, v.x);
            c = lerp(c, c * float3(0.72, 0.62, 0.5), inside * mark * 0.7);
            m = max(ring * smoothstep(0.28, 0.42, w), dot0 * step(0.55, v.y));
        }
        else if (kind == 3) m = smoothstep(0.30 - soft, 0.42 + soft, sin(p.z * 46.0 + w * 4.08 + abs(p.x) * 6.0));
        else if (kind == 4) m = smoothstep(0.50, 0.64, w * 0.65 + CNoise(p * 21.0 + 5.0) * 0.35);
        else m = smoothstep(0.52, 0.66, w) * saturate(1.3 - px * 45.0);
        float3 to = marks >= 16 ? lerp(c, float3(0.86, 0.84, 0.78), 0.85) : c * 0.13;
        c = lerp(c, to, m * saturate(mark));
    }

    // grain de la matière : deux finesses de bruit (a fin, b large), leur force, et les rangées de plumes ou d'écailles
    float3 qa = p * 18.0, qb = p * 9.0;
    float wa = 0.0, wb = 0.0, rows = 0.0;
    float2 rk = float2(34.0, 34.0);
    if (skin == 1) // poil : mèches fines couchées vers la queue, ou vers le bas sur les pattes
    {
        float3 q = u1.x > 0.12 ? p.xzy : p;
        qa = q * float3(120.0, 120.0, 20.0); wa = 0.62 * saturate(1.5 - px * 110.0);
        qb = q * float3(44.0, 44.0, 9.0) + 11.0; wb = 0.46 * saturate(1.6 - px * 38.0);
        o.fuzz = 0.75;
    }
    else if (skin == 2) // plume
    {
        rows = saturate(1.5 - px * 30.0); rk = float2(21.0, 23.0);
        qa = float3(side.y * 150.0, side.x * 60.0, 1.0); wa = 0.24 * saturate(1.4 - px * 110.0) * rows;
        wb = 0.16 * rows;
        o.fuzz = 0.4; o.gloss = 0.14; o.shine = 0.25;
    }
    else if (skin == 3) { rows = saturate(1.5 - px * 55.0); o.gloss = 0.55; o.shine = 0.6; } // écaille
    else if (skin == 4) { qa = p * 85.0; wa = 0.22 * saturate(1.5 - px * 80.0); qb = p * 26.0; wb = 0.22; o.gloss = 0.85; } // peau humide
    else if (plates)
    {
        float edge = smoothstep(0.02, 0.10, v.z - v.x);
        c *= lerp(0.42, 1.0 + 0.16 * sin(v.x * 42.0) * saturate(1.5 - px * 40.0), edge) * (0.88 + 0.24 * v.y);
        o.gloss = 0.4;
    }
    else if (skin == 6) { qa = p * float3(70.0, 14.0, 70.0); wa = 0.35 * saturate(1.5 - px * 60.0); o.gloss = 0.35; }
    else if (skin == 8) { c *= 1.0 + 0.22 * sin(u0.w * 6.2832) * saturate(1.4 - px * 40.0); o.gloss = 0.3; o.shine = 0.3; }
    else if (skin == 9) o.glow = 1.0;
    else if (skin == 10) // aile ouverte : rangées de couvertures puis grandes plumes
    {
        float f = frac(u0.w), t = color.a;
        float quill = 1.0 - smoothstep(0.02, 0.10 + px * 8.0, abs(f - 0.5)), gap = smoothstep(0.0, 0.16, min(f, 1.0 - f));
        c *= t < 0.45 ? 0.62 + 0.5 * CRows(float2(-t * 9.0, u0.w * 1.6)) : lerp(0.60, 1.0, gap) * (1.0 + 0.18 * quill);
        o.fuzz = 0.2; o.gloss = 0.12; o.shine = 0.2;
    }
    else if (skin == 11) { qa = p * 60.0; wa = 0.12; o.gloss = 1.1; o.shine = 0.5; }
    else if (skin != 7) { wa = 0.10; o.gloss = 0.3; }

    float grain = 1.0;
    if (wa > 0.0) grain += (CNoise(qa) - 0.5) * wa;
    if (wb > 0.0)
    {
        float b = CNoise(qb) - 0.5;
        grain += b * wb;
        p += b * 0.01; // les rangées de plumes ondulent un peu
    }
    if (rows > 0.0)
    {
        float r = CRows3(p, an, rk);
        grain += (r - 0.72) * (skin == 2 ? 0.32 : 0.5) * rows;
        if (skin == 3) o.gloss += 0.35 * r * rows;
    }
    o.albedo = max(c * grain, 0.0);
    if (skin == 7) { o.albedo = EyeLook(n, normalize(u1.xyz), px, color); o.gloss = 1.6; }
    return o;
}

// Mouvement. a = (phase de la foulée, ampleur, phase de nage ou de souffle, vol ou battement ; sous -1 : cou qui se penche).
// Rend la position dans l'espace de l'animal et tourne la normale avec le cou.
float3 CreatureMove(float3 p, float4 u0, float4 u1, float4 a, inout float3 n)
{
    bool eye = u0.x > 6.5 && u0.x < 7.5;
    float size = 1.0 / max(u0.y, 1e-4), beat = a.w < -1.0 ? 0.0 : a.w;
    if (u1.w < 0.0) // cou long : s'enroule vers le sol autour de sa base
    {
        float t = saturate(-a.w - 1.0) * -u1.w * 2.5, co = cos(t), si = sin(t);
        float2 o = float2(u0.w, eye ? u0.z : u1.y) * size, q = p.yz - o;
        p.yz = o + float2(q.x * co - q.y * si, q.x * si + q.y * co);
        n.yz = float2(n.y * co - n.z * si, n.y * si + n.z * co);
        return p;
    }
    if (eye) return p;
    float hip = u0.w;
    if (u1.x > 0.0)
    {
        float ph = a.x + u1.y * 6.2832;
        p.z += sin(ph) * u1.x * a.y * hip * size * 0.42;
        p.y += max(0.0, cos(ph)) * u1.x * u1.x * a.y * hip * size * 0.24;
        float fold = saturate(beat) * u1.x * hip * size;   // en vol : pattes allongées vers l'arrière
        p.y += fold * 0.92; p.z -= fold * 0.75;
    }
    float w = sin(a.z - p.z * u0.y * 5.0) * abs(u1.z) * size;
    if (u1.z > 0.0) p.x += w; else p.y += w;
    p.y += u1.w * beat * size;
    return p;
}
#endif
