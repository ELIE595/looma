using UnityEngine;

namespace Looma
{
    // Le catalogue : une fiche par espèce (mesures et couleurs). Mammifères et oiseaux ici, le reste dans LoomaAnimals.Water / .Small.
    public static partial class LoomaAnimals
    {
        static readonly Color Black = H(0x17140F), White = H(0xF4F1E8), Pink = H(0xD79A92);

        static Beast Deer() => new Beast { len = 0.50f, leg = 0.48f, deep = 0.27f, wide = 0.20f, neck = 0.25f, neckUp = 58f, neckR = 0.066f, head = 0.080f, headLong = 1.2f, muzzle = 0.115f, muzzleR = 0.036f, ear = Ear.Leaf, earSize = 0.068f, earOut = 62f,
            legR = 0.029f, footR = 0.027f, foot = Foot.Hoof, thigh = 1.35f, hock = 0.055f, tail = 0.07f, tailR = 0.022f, tailUp = -60f, tailCurl = 0f, eye = 0.018f, noseR = 0.016f, scale = 1.05f };
        static Beast Cat() => new Beast { len = 0.56f, leg = 0.29f, deep = 0.25f, wide = 0.21f, neck = 0.13f, neckUp = 24f, neckR = 0.090f, head = 0.100f, headLong = 1.0f, muzzle = 0.035f, muzzleR = 0.050f, cheek = 1.12f, ear = Ear.Round, earSize = 0.055f, earOut = 42f,
            legR = 0.045f, footR = 0.050f, thigh = 1.1f, tail = 0.50f, tailR = 0.026f, tailTip = 0.02f, tailUp = -35f, tailCurl = 0.24f, eye = 0.020f, eyeDir = V(0.52f, 0.34f, 0.82f), scale = 1.35f };
        static Beast Rodent() => new Beast { len = 0.34f, leg = 0.10f, deep = 0.27f, wide = 0.25f, arch = 0.03f, neck = 0.04f, neckUp = 20f, neckR = 0.10f, head = 0.118f, headLong = 1.1f, muzzle = 0.05f, muzzleR = 0.040f, ear = Ear.Round, earSize = 0.06f, earOut = 48f,
            legR = 0.030f, footR = 0.034f, tail = 0.20f, tailR = 0.016f, tailTip = 0.005f, tailUp = -8f, tailCurl = 0.02f, eye = 0.026f, iris = H(0x0E0906), nose = H(0x4A2E28), noseR = 0.013f, cell = 0.027f };
        static Beast Hare() => new Beast { len = 0.38f, leg = 0.17f, deep = 0.27f, wide = 0.22f, arch = 0.05f, rump = 1.18f, neck = 0.07f, neckUp = 48f, neckR = 0.078f, head = 0.098f, headLong = 1.15f, muzzle = 0.035f, muzzleR = 0.043f, ear = Ear.Long, earSize = 0.092f, earOut = 16f,
            legR = 0.033f, footR = 0.040f, thigh = 1.55f, hock = 0.07f, tail = 0.05f, tailR = 0.042f, tailTip = 0.036f, tailUp = 20f, tailCurl = 0.02f, eye = 0.026f, eyeDir = V(0.88f, 0.32f, 0.35f), iris = H(0x6B3F17), noseR = 0.012f, nose = H(0x8A5A50) };
        static Beast Weasel() => new Beast { len = 0.55f, leg = 0.13f, deep = 0.18f, wide = 0.17f, neck = 0.12f, neckUp = 26f, neckR = 0.078f, head = 0.088f, headLong = 1.12f, muzzle = 0.045f, muzzleR = 0.040f, muzzleWide = 1.2f, ear = Ear.Round, earSize = 0.038f, earOut = 58f,
            legR = 0.036f, footR = 0.042f, tail = 0.42f, tailR = 0.045f, tailTip = 0.010f, tailUp = -14f, tailCurl = 0.05f, eye = 0.018f, noseR = 0.017f, cell = 0.030f };
        static Beast Otter() { var b = Weasel(); b.foot = Foot.Web; b.scale = 1.25f; b.swim = true; b.back = H(0x5A3C25); b.side = H(0x6B4A30); b.under = H(0xC9B292); b.legs = H(0x4A3220); b.face = H(0x6B4A30); b.muzzleC = H(0xCDB79A); b.tailFlat = 1.35f; return b; }
        static Beast Bear() => new Beast { len = 0.52f, leg = 0.27f, deep = 0.34f, wide = 0.30f, chest = 1.05f, neck = 0.12f, neckUp = 18f, neckR = 0.125f, head = 0.125f, headLong = 1.05f, muzzle = 0.075f, muzzleR = 0.050f, ear = Ear.Round, earSize = 0.065f, earOut = 45f,
            legR = 0.064f, footR = 0.064f, thigh = 1.1f, tail = 0.03f, tailR = 0.03f, tailTip = 0.02f, eye = 0.017f, eyeDir = V(0.55f, 0.36f, 0.8f), noseR = 0.026f, scale = 1.3f };

        static Beast BeastFor(string look)
        {
            Beast b;
            switch (look)
            {
                // --- grands herbivores
                case "red_deer":
                    b = Deer(); b.horn = Horn.Antlers; b.back = H(0x7E4B28); b.side = H(0x935B33); b.under = H(0xD2B48C); b.legs = H(0x5C3A22); b.face = H(0x8A5B38); b.muzzleC = H(0x9B7552); b.earIn = H(0xD8C3A5); return b;
                case "moon_stag":
                    b = Deer(); b.horn = Horn.Antlers; b.hornC = H(0xBFD6F2); b.back = H(0xB9CBE6); b.side = H(0xCBD9EE); b.under = H(0xF2F6FF); b.legs = H(0x8EA5CC); b.face = H(0xD3DFF2); b.muzzleC = H(0xE8EFFB); b.iris = H(0x3C6CC0); b.nose = H(0x4A5C80); b.earIn = H(0xF0E4F0);
                    b.marks = Marks.Spots | Marks.Light; b.paint = (p, n, c) => { c.a = p.y > 0.42f && p.z < 0.2f ? 1f : 0f; return c; };
                    return b;
                case "reindeer":
                    b = Deer(); b.horn = Horn.Reindeer; b.leg = 0.42f; b.neckUp = 34f; b.neckR = 0.080f; b.muzzleR = 0.044f; b.legR = 0.032f; b.footR = 0.034f; b.back = H(0x6E5A48); b.side = H(0x8A7662); b.under = H(0xE6DED0); b.legs = H(0x574536); b.face = H(0x6A5645); b.muzzleC = H(0xA8998A);
                    b.paint = (p, n, c) => p.z > 0.20f && p.z < 0.40f && p.y < 0.86f ? Mix(c, H(0xE9E2D6), 0.75f * Step(0.20f, 0.27f, p.z) * Step(0.40f, 0.34f, p.z)) : c; // collerette claire
                    return b;
                case "ibex":
                    b = Deer(); b.horn = Horn.Ibex; b.hornC = H(0x6B5C4C); b.leg = 0.33f; b.deep = 0.30f; b.wide = 0.23f; b.neck = 0.15f; b.neckUp = 46f; b.neckR = 0.080f; b.legR = 0.036f; b.footR = 0.032f; b.back = H(0x7A6550); b.side = H(0x8E7860); b.under = H(0xDCCFB8); b.legs = H(0x4A3A2C); b.face = H(0x8A745C); b.muzzleC = H(0xA8927A);
                    b.extra = (s, q) => { s.skin = Skin.Fur; var m = q.muzzleAt; s.Loft(new[] { K(0f, m.y - 0.02f, m.z - 0.045f, 0.020f, H(0x5C4A38)), K(0f, m.y - 0.09f, m.z - 0.055f, 0.014f, H(0x4A3A2C)), K(0f, m.y - 0.14f, m.z - 0.05f, 0.003f, H(0x3A2E24)) }, 6, 2); }; // barbiche
                    return b;
                case "chamois":
                    b = Deer(); b.horn = Horn.Chamois; b.hornC = Black; b.leg = 0.40f; b.neck = 0.19f; b.neckUp = 54f; b.back = H(0x6E4C30); b.side = H(0x9A7248); b.under = H(0xE4D2B0); b.legs = H(0x2E2119); b.face = H(0xE6D6B8); b.muzzleC = H(0xE6D6B8);
                    b.paint = (p, n, c) => { float y = p.y - b.headAt.y; return p.z > b.headAt.z - 0.02f ? Mix(c, H(0x3A2618), 0.85f * Step(0.026f, 0.036f, Mathf.Abs(p.x)) * Step(-0.055f, -0.035f, y) * Step(0.035f, 0.015f, y)) : c; }; // bande sombre de l'œil au museau
                    return b;
                case "musk_ox":
                    b = Bear(); b.horn = Horn.Musk; b.leg = 0.22f; b.deep = 0.42f; b.wide = 0.33f; b.arch = 0.05f; b.neckUp = 4f; b.neck = 0.09f; b.muzzle = 0.12f; b.muzzleR = 0.062f; b.foot = Foot.Hoof; b.legR = 0.045f; b.footR = 0.045f; b.earSize = 0.045f; b.ear = Ear.Leaf; b.earOut = 88f; b.back = H(0x5A4532); b.side = H(0x33251B); b.under = H(0x2A1E16); b.legs = H(0xB7A58C); b.face = H(0x2E221A); b.muzzleC = H(0xA39480); b.scale = 1.15f;
                    b.extra = (s, q) =>
                    {
                        s.skin = Skin.Fur; // longue jupe de poils
                        for (int sd = -1; sd <= 1; sd += 2)
                            for (int i = 0; i < 9; i++)
                            {
                                float z = Mathf.Lerp(0.26f, -0.30f, i / 8f), w = 0.150f - 0.03f * Mathf.Abs(i - 4) / 4f;
                                s.Loft(new[] { K(sd * w * 0.92f, 0.36f, z, 0.034f, 0.052f, H(0x3A2A1E)), K(sd * w * 1.08f, 0.22f, z - 0.01f, 0.026f, 0.050f, H(0x2E2118)), K(sd * w, 0.07f + 0.02f * (i % 2), z - 0.02f, 0.004f, 0.012f, H(0x241A13)) }, 6, 2);
                            }
                    };
                    return b;
                case "capybara":
                    b = Bear(); b.leg = 0.18f; b.deep = 0.33f; b.wide = 0.27f; b.head = 0.120f; b.headLong = 1.2f; b.muzzle = 0.10f; b.muzzleR = 0.073f; b.muzzleDrop = 0.01f; b.cheek = 0.95f; b.neckUp = 30f; b.earSize = 0.042f; b.legR = 0.042f; b.footR = 0.042f; b.eye = 0.020f; b.eyeDir = V(0.72f, 0.6f, 0.4f); b.tail = 0f; b.back = H(0x7E5A38); b.side = H(0x947043); b.under = H(0xB69A70); b.legs = H(0x5E452E); b.face = H(0x8C6A46); b.muzzleC = H(0x7A5E42); b.scale = 1f; return b;
                // --- carnivores
                case "jaguar": b = Cat(); b.tailEnd = Black; b.iris = H(0xC79A2A); b.nose = H(0x7A4438); b.back = H(0xC98A3A); b.side = H(0xD9A254); b.under = H(0xF3E6CC); b.legs = H(0xD6A562); b.face = H(0xD5A055); b.muzzleC = H(0xF2E6D0); b.marks = Marks.Rosettes; b.mark = 1f;
                    b.paint = (p, n, c) => { if (p.z > 0.44f) c.a *= 0.35f; if (p.y < 0.22f) c.a *= 0.75f; return c; };
                    return b;
                case "brown_bear": b = Bear(); b.arch = 0.03f; b.back = H(0x5A3B23); b.side = H(0x6B472B); b.under = H(0x543821); b.legs = H(0x3E2917); b.face = H(0x7A5436); b.muzzleC = H(0xA07C56); b.earIn = H(0x4A3220); return b;
                case "arctic_fox":
                    b = new Beast { len = 0.42f, leg = 0.22f, deep = 0.23f, wide = 0.19f, neck = 0.11f, neckUp = 34f, neckR = 0.080f, head = 0.098f, headLong = 1.0f, muzzle = 0.075f, muzzleR = 0.034f, cheek = 1.2f, ear = Ear.Point, earSize = 0.070f, earOut = 28f, legR = 0.034f, footR = 0.038f, tail = 0.42f, tailR = 0.098f, tailTip = 0.045f, tailUp = -28f, tailCurl = 0.10f, eye = 0.018f, eyeDir = V(0.55f, 0.36f, 0.8f), iris = H(0xB07A28),
                        back = White, side = H(0xF7F5F0), under = White, legs = H(0xEDEAE2), face = White, muzzleC = White, earIn = H(0xE0CFC6) };
                    return b;
                case "raccoon":
                    b = new Beast { len = 0.38f, leg = 0.17f, deep = 0.28f, wide = 0.24f, arch = 0.03f, neck = 0.07f, neckUp = 26f, neckR = 0.095f, head = 0.112f, headLong = 0.95f, muzzle = 0.070f, muzzleR = 0.034f, cheek = 1.25f, ear = Ear.Point, earSize = 0.058f, earOut = 36f, legR = 0.036f, footR = 0.040f, tail = 0.38f, tailR = 0.060f, tailTip = 0.030f, tailUp = -20f, tailCurl = 0.08f, eye = 0.020f, eyeDir = V(0.52f, 0.30f, 0.85f),
                        back = H(0x6A655E), side = H(0x857F76), under = H(0xC4BDB0), legs = H(0x3A3632), face = H(0xA39C92), muzzleC = White, earIn = H(0xDDD5C8) };
                    b.paint = (p, n, c) =>
                    {
                        if (p.z < -0.24f && p.y > 0.12f && Mathf.Abs(p.x) < 0.075f) { float w = Mathf.Repeat(-p.z * 13f, 1f); c = Mix(H(0x9A948A), H(0x25221F), Step(0.42f, 0.55f, w)); c.a = 0f; } // queue annelée
                        return c;
                    };
                    b.paint = Mask(b, b.paint, H(0x23201D), 0.024f, 0.052f);
                    return b;
                case "badger":
                    b = new Beast { len = 0.46f, leg = 0.12f, deep = 0.26f, wide = 0.28f, neck = 0.08f, neckUp = 8f, neckR = 0.090f, head = 0.092f, headLong = 1.25f, muzzle = 0.090f, muzzleR = 0.036f, ear = Ear.Round, earSize = 0.040f, earOut = 48f, legR = 0.042f, footR = 0.045f, tail = 0.12f, tailR = 0.040f, tailTip = 0.015f, eye = 0.014f, eyeDir = V(0.55f, 0.40f, 0.8f),
                        back = H(0x7C7872), side = H(0x8E8A82), under = H(0x2A2622), legs = H(0x1F1B18), face = White, muzzleC = White, earIn = White, marks = Marks.Fine, mark = 0.5f, scale = 1.05f };
                    b.paint = (p, n, c) =>
                    {
                        float x = Mathf.Abs(p.x);
                        if (p.z > 0.26f) { float k = Step(0.022f, 0.034f, x) * Step(0.085f, 0.070f, x) * Step(-0.35f, 0.0f, n.y); c = Mix(c, H(0x1C1917), k); c.a = 0f; }
                        return c;
                    };
                    return b;
                case "coati":
                    b = new Beast { len = 0.40f, leg = 0.17f, deep = 0.21f, wide = 0.18f, neck = 0.09f, neckUp = 26f, neckR = 0.072f, head = 0.080f, headLong = 1.2f, muzzle = 0.135f, muzzleR = 0.026f, muzzleDrop = 0.005f, ear = Ear.Round, earSize = 0.040f, earOut = 50f, legR = 0.032f, footR = 0.036f, tail = 0.62f, tailR = 0.034f, tailTip = 0.018f, tailUp = 48f, tailCurl = 0.05f, eye = 0.015f,
                        back = H(0x7E4A24), side = H(0x996032), under = H(0xD9A768), legs = H(0x3E281A), face = H(0x6E4A30), muzzleC = H(0x4A3426), earIn = H(0xE8DCC8) };
                    b.paint = (p, n, c) => { if (p.z < -0.22f && p.y > 0.24f && Mathf.Abs(p.x) < 0.05f) { float w = Mathf.Repeat(-p.z * 15f, 1f); c = Mix(H(0xB98A52), H(0x4A2C18), Step(0.45f, 0.58f, w)); } return c; };
                    return b;
                // --- loutres et belettes
                case "otter": b = Otter(); return b;
                case "giant_otter": b = Otter(); b.back = H(0x3E2918); b.side = H(0x4A3220); b.face = H(0x4A3220); b.under = H(0x6B4C34); b.muzzleC = H(0x5A3E2A); b.neckR = 0.085f; b.head = 0.098f; b.paint = Bib(H(0xE9DAB8)); b.scale = 1.4f; return b;
                case "small_clawed_otter": b = Otter(); b.head = 0.100f; b.len = 0.48f; b.back = H(0x6E5038); b.side = H(0x84664A); b.face = H(0x84664A); return b;
                case "european_mink": b = Otter(); b.back = H(0x3A281B); b.side = H(0x452F20); b.face = H(0x452F20); b.under = H(0x4A3424); b.muzzleC = White; b.tailFlat = 1f; b.scale = 1.1f; return b;
                case "ermine": b = Weasel(); b.back = H(0xF1EEE6); b.side = White; b.under = White; b.legs = H(0xF0ECE2); b.face = White; b.muzzleC = White; b.tailR = 0.026f; b.tailTip = 0.022f; b.tailEnd = Black; b.tailUp = 6f; b.earIn = H(0xE5C9BE); b.scale = 1.15f; return b;
                case "beaver":
                    b = Bear(); b.leg = 0.10f; b.deep = 0.30f; b.wide = 0.29f; b.len = 0.44f; b.head = 0.120f; b.muzzle = 0.050f; b.muzzleR = 0.056f; b.earSize = 0.038f; b.legR = 0.038f; b.footR = 0.048f; b.foot = Foot.Web; b.eye = 0.016f; b.eyeDir = V(0.75f, 0.5f, 0.45f); b.swim = true; b.tail = 0f; b.back = H(0x5E3E24); b.side = H(0x74502F); b.under = H(0x8E6A46); b.legs = H(0x3A281A); b.face = H(0x7A5636); b.muzzleC = H(0x8A6644); b.scale = 1.2f;
                    b.extra = (s, q) =>
                    {
                        s.skin = Skin.Scale; s.wave = p => p.z < -0.3f ? -0.25f * Mathf.Pow(Mathf.Clamp01((-0.3f - p.z) / 0.4f), 2f) : 0f; // queue plate en raquette
                        s.Loft(new[] { K(0f, 0.17f, -0.26f, 0.050f, 0.045f, H(0x4A3322)), K(0f, 0.16f, -0.38f, 0.075f, 0.020f, H(0x3A2D25)), K(0f, 0.155f, -0.54f, 0.100f, 0.014f, H(0x352A23)), K(0f, 0.155f, -0.70f, 0.045f, 0.008f, H(0x2C231D)) }, 10, 3);
                        s.wave = null; s.skin = Skin.Horn; // incisives orange
                        s.Blob(q.muzzleAt + V(0f, -0.050f, 0.030f), V(0.014f, 0.020f, 0.006f), H(0xE08A3A), null, 0);
                    };
                    return b;
                // --- rongeurs et petits mammifères
                case "mouse":
                    b = Rodent(); b.muzzle = 0.080f; b.muzzleR = 0.033f; b.earSize = 0.125f; b.legR = 0.025f; b.footR = 0.029f; b.tail = 0.62f; b.tailR = 0.014f; b.tailUp = -4f; b.tailEnd = H(0xC9958A); b.nose = Pink;
                    b.back = H(0x7A5736); b.side = H(0xA0774C); b.under = H(0xEFE7D8); b.legs = H(0xD9A79A); b.face = H(0x94704A); b.muzzleC = H(0xC7A884); b.earIn = H(0xDDA59A); return b;
                case "lemming":
                    b = Rodent(); b.head = 0.125f; b.muzzle = 0.025f; b.earSize = 0.045f; b.tail = 0.05f; b.back = H(0x5E3E22); b.side = H(0xB5813E); b.under = H(0xEAD2A2); b.legs = H(0xA98A66); b.face = H(0xC08A44); b.muzzleC = H(0xE3C48E);
                    b.paint = (p, n, c) => p.y > 0.24f && Mathf.Abs(p.x) < 0.045f ? Mix(c, H(0x2A1C12), Step(0.045f, 0.02f, Mathf.Abs(p.x)) * 0.85f) : c; return b;
                case "water_vole": b = Rodent(); b.swim = true; b.muzzle = 0.030f; b.earSize = 0.040f; b.tail = 0.34f; b.back = H(0x4E3622); b.side = H(0x664830); b.under = H(0x8C6E50); b.legs = H(0x5A4030); b.face = H(0x664830); b.muzzleC = H(0x80604A); b.scale = 1.15f; return b;
                case "muskrat": b = Rodent(); b.swim = true; b.muzzle = 0.045f; b.earSize = 0.036f; b.tail = 0.55f; b.tailR = 0.024f; b.tailFlat = 0.45f; b.tailEnd = H(0x2A221E); b.back = H(0x4A3120); b.side = H(0x62432C); b.under = H(0x9A7C5C); b.legs = H(0x3E2C20); b.face = H(0x62432C); b.muzzleC = H(0x7E5E44); b.scale = 1.2f; return b;
                case "water_shrew":
                    b = Rodent(); b.swim = true; b.head = 0.105f; b.muzzle = 0.125f; b.muzzleR = 0.022f; b.earSize = 0.028f; b.eye = 0.014f; b.tail = 0.42f; b.nose = Pink; b.back = H(0x1F1F24); b.side = H(0x2C2C32); b.under = H(0xE4E4E2); b.legs = H(0x8A7C78); b.face = H(0x2C2C32); b.muzzleC = H(0x4A464A); return b;
                case "marmot":
                    b = Rodent(); b.len = 0.38f; b.leg = 0.13f; b.deep = 0.32f; b.wide = 0.30f; b.neckR = 0.11f; b.head = 0.120f; b.muzzle = 0.050f; b.muzzleR = 0.050f; b.earSize = 0.045f; b.legR = 0.042f; b.footR = 0.042f; b.tail = 0.24f; b.tailR = 0.042f; b.tailTip = 0.022f; b.tailEnd = H(0x3A2A1E); b.eye = 0.021f; b.back = H(0x6E563C); b.side = H(0x97784E); b.under = H(0xC49A5E); b.legs = H(0xAA8350); b.face = H(0x6A5440); b.muzzleC = H(0xC9B59A); return b;
                case "jp_hare": b = Hare(); b.back = H(0x7A5A3C); b.side = H(0x9A7450); b.under = H(0xF0E8D8); b.legs = H(0xA98660); b.face = H(0x96704C); b.muzzleC = H(0xC9AC88); b.earIn = H(0xD8AE98); return b;
                case "mountain_hare": b = Hare(); b.back = H(0xEFEDE8); b.side = White; b.under = White; b.legs = H(0xEFECE4); b.face = White; b.muzzleC = White; b.earIn = H(0xE3CBC2); b.paint = (p, n, c) => p.y > 0.72f && n.z < 0.3f ? Mix(c, Black, Step(0.72f, 0.77f, p.y)) : c; return b;
                case "hedgehog":
                    b = new Beast { len = 0.30f, leg = 0.09f, deep = 0.24f, wide = 0.24f, neck = 0.04f, neckUp = 0f, neckR = 0.09f, head = 0.095f, headLong = 1.0f, muzzle = 0.095f, muzzleR = 0.028f, ear = Ear.Round, earSize = 0.055f, earOut = 52f, legR = 0.026f, footR = 0.030f, tail = 0f, eye = 0.019f, eyeDir = V(0.62f, 0.34f, 0.75f), noseR = 0.020f, nose = Black,
                        back = H(0x5A4632), side = H(0x6B543C), under = H(0xC9AE8A), legs = H(0x8A6C50), face = H(0xB79670), muzzleC = H(0xCBAE88), earIn = H(0xC79A80), cell = 0.028f, scale = 1.15f };
                    b.extra = (s, q) => Spines(s, V(0f, 0.17f, -0.05f), V(0.155f, 0.165f, 0.235f), 190, 0.105f);
                    return b;
                case "armadillo":
                    b = new Beast { len = 0.32f, leg = 0.11f, deep = 0.25f, wide = 0.25f, neck = 0.05f, neckUp = 6f, neckR = 0.06f, head = 0.072f, headLong = 1.35f, muzzle = 0.110f, muzzleR = 0.024f, ear = Ear.Leaf, earSize = 0.055f, earOut = 26f, legR = 0.030f, footR = 0.036f, tail = 0.40f, tailR = 0.034f, tailTip = 0.006f, tailUp = -22f, eye = 0.012f, skin = Skin.Smooth,
                        back = H(0x8E7C68), side = H(0x8E7C68), under = H(0xCDB49A), legs = H(0xA48C76), face = H(0x9A8570), muzzleC = H(0xC2A48E), earIn = H(0xCBA594), scale = 1.1f };
                    b.extra = (s, q) =>
                    {
                        // carapace à bandes : neuf cerceaux qui se recouvrent
                        s.skin = Skin.Scale;
                        for (int i = 0; i < 10; i++)
                        {
                            float u = i / 9f, z = Mathf.Lerp(0.20f, -0.24f, u), r = 0.150f * Mathf.Sqrt(Mathf.Max(0.12f, 1f - Mathf.Pow((u - 0.52f) / 0.60f, 2f)));
                            float half = i == 0 || i == 9 ? 0.055f : 0.030f;
                            Color c = i % 2 == 0 ? H(0x8A7661) : H(0x9C8872);
                            s.Loft(new[] { K(0f, 0.185f, z + half, r * 0.90f, r * 0.90f, c), K(0f, 0.187f, z, r * 1.03f, r * 1.03f, c), K(0f, 0.187f, z - half * 0.9f, r * 1.05f, r * 1.05f, Color.Lerp(c, Black, 0.35f)) }, 14, 1);
                        }
                    };
                    return b;
            }
            return null;
        }

        /// <summary>Bandeau sombre autour des yeux (raton laveur).</summary>
        static System.Func<Vector3, Vector3, Color, Color> Mask(Beast b, System.Func<Vector3, Vector3, Color, Color> then, Color dark, float below, float outer) => (p, n, c) =>
        {
            c = then != null ? then(p, n, c) : c;
            Vector3 h = p - b.headAt;
            if (b.headAt.y > 0f && h.z > 0.01f && Mathf.Abs(p.x) > 0.018f && h.magnitude < b.head * 1.6f)
                c = Mix(c, dark, Step(-below - 0.012f, -below, h.y) * Step(outer, outer - 0.015f, h.y) * Step(0.018f, 0.032f, Mathf.Abs(p.x)));
            return c;
        };

        /// <summary>Tache claire sur la gorge (loutre géante).</summary>
        static System.Func<Vector3, Vector3, Color, Color> Bib(Color light) => (p, n, c) => p.z > 0.28f && n.y < 0f ? Mix(c, light, Step(0.28f, 0.34f, p.z) * Step(0f, -0.35f, n.y)) : c;

        /// <summary>Piquants couchés vers l'arrière, répartis sur un dôme.</summary>
        static void Spines(LoomaSculptor s, Vector3 o, Vector3 r, int count, float len)
        {
            s.skin = Skin.Horn;
            for (int i = 0; i < count; i++)
            {
                float y = 1f - (i + 0.5f) / count * 1.28f, a = i * 2.39996f, q = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                if (d.z > 0.62f && d.y < 0.55f) continue; // la face reste dégagée
                Vector3 p = o + Vector3.Scale(d, r), dir = (d + V(0f, 0.12f, -0.75f)).normalized;
                float L = len * (0.85f + 0.3f * Mathf.Repeat(i * 0.618f, 1f));
                s.Spike(p, p + dir * L, 0.0095f, H(0x4A3826), H(0xD8C6A2));
            }
        }

        // ================================================================== Oiseaux

        static Fowl Song(int back, int under, int head, int wing) => new Fowl { body = 0.26f, plump = 1.04f, tilt = 30f, head = 0.140f, billLen = 0.080f, billR = 0.019f, leg = 0.18f, tailLen = 0.28f, back = H(back), headC = H(head), under = H(under), wing = H(wing), tip = Color.Lerp(H(wing), Black, 0.5f), span = 0.62f, chord = 0.28f };
        static Fowl Wader(float leg, float neck, int back, int under, int head) => new Fowl { body = 0.27f, plump = 0.86f, tilt = 20f, head = 0.070f, neck = neck, neckR = 0.034f, neckS = 0.30f, bill = Bill.Dagger, billLen = 0.20f, billR = 0.018f, leg = leg, legR = 0.014f, tailLen = 0.14f, eye = 0.016f, back = H(back), headC = H(head), under = H(under), wing = H(back), tip = Color.Lerp(H(back), Black, 0.55f), span = 0.78f, chord = 0.32f, fingers = 1f };
        static Fowl Duck(int back, int under, int head, int wing) => new Fowl { body = 0.34f, plump = 0.98f, tilt = 6f, head = 0.098f, neck = 0.12f, neckR = 0.056f, neckS = 0.10f, bill = Bill.Duck, billLen = 0.115f, billR = 0.030f, tailLen = 0.13f, eye = 0.017f, swim = true, back = H(back), headC = H(head), under = H(under), wing = H(wing), tip = Color.Lerp(H(wing), Black, 0.5f), span = 0.62f, chord = 0.24f };
        static Fowl Raptor(int back, int under, int head, int wing) => new Fowl { body = 0.30f, plump = 0.98f, tilt = 42f, head = 0.112f, neck = 0f, bill = Bill.Hook, billLen = 0.085f, billR = 0.026f, billC = H(0xE8B93A), billTip = H(0x25211E), leg = 0.16f, legR = 0.020f, legC = H(0xE4B23A), trousers = true, tailLen = 0.30f, tail = TailShape.Fan, eye = 0.021f, iris = H(0xE2A52A), eyeDir = V(0.72f, 0.18f, 0.7f), back = H(back), headC = H(head), under = H(under), wing = H(wing), tip = Color.Lerp(H(wing), Black, 0.55f), span = 0.95f, chord = 0.36f, fingers = 1f };
        static Fowl Owl(int back, int under, int head, int disc, int iris) => new Fowl { body = 0.31f, plump = 1.06f, tilt = 68f, head = 0.180f, owl = true, bill = Bill.Hook, billLen = 0.055f, billR = 0.022f, billC = H(0x4A4238), billTip = H(0x1E1B18), leg = 0.06f, legR = 0.020f, legC = H(0xB59A70), tailLen = 0.18f, eye = 0.043f, eyeDir = V(0.42f, 0.08f, 0.9f), iris = H(iris), perch = true, back = H(back), headC = H(head), under = H(under), wing = H(back), tip = Color.Lerp(H(back), Black, 0.45f), bars = 0.5f, disc = H(disc), marks = Marks.Fine, mark = 0.7f, span = 0.85f, chord = 0.36f, fingers = 1f };
        static Fowl Swift(int back, int under) { var f = Song(back, under, back, back); f.body = 0.27f; f.plump = 0.86f; f.tilt = 14f; f.head = 0.108f; f.billLen = 0.030f; f.leg = 0.07f; f.legR = 0.009f; f.tail = TailShape.Fork; f.tailLen = 0.26f; f.span = 0.86f; f.chord = 0.20f; f.sweep = 0.22f; return f; }
        static Fowl Gull(int back, int head) { var f = Song(back, 0xF6F4EE, head, back); f.plump = 0.88f; f.tilt = 14f; f.head = 0.112f; f.neck = 0.05f; f.neckR = 0.070f; f.bill = Bill.Dagger; f.billLen = 0.12f; f.billR = 0.021f; f.leg = 0.18f; f.web = true; f.tail = TailShape.Fan; f.tailLen = 0.20f; f.span = 0.95f; f.chord = 0.26f; f.sweep = 0.14f; f.eye = 0.018f; return f; }

        static Fowl FowlFor(string look)
        {
            Fowl b;
            switch (look)
            {
                // --- passereaux
                case "robin": b = Song(0x7A6B4C, 0xEFEBE0, 0x7A6B4C, 0x6D5C40); b.plump = 1.12f; b.head = 0.150f; b.breast = b.throat = b.cheek = H(0xE0702A); b.legC = H(0x7A4A34); return b;
                case "great_tit": b = Song(0x7E8E4A, 0xF0D23A, 0x15161A, 0x5E7486); b.cheek = White; b.bars = 0.9f; b.bar = White; b.paint = Tie(b, Black, 0.035f); return b;
                case "blue_tit": b = Song(0x7C9A50, 0xF2D84A, 0xF4F4F0, 0x3F78B8); b.cap = H(0x3A7CC4); b.bars = 0.8f; b.bar = White; b.paint = EyeLine(b, H(0x1E2C48)); return b;
                case "varied_tit": b = Song(0x737A8A, 0xC8703A, 0x15161A, 0x68707F); b.cheek = H(0xF2DFB4); b.breast = H(0xC8703A); return b;
                case "chaffinch": b = Song(0x8A5C40, 0xD98C6A, 0x6E8AA4, 0x3A342E); b.bill = Bill.Cone; b.billR = 0.027f; b.billC = H(0x7A8496); b.cheek = H(0xD07C58); b.bars = 1f; b.bar = White; return b;
                case "bush_warbler": b = Song(0x7E8052, 0xD8D4B4, 0x7E8052, 0x6E7046); b.plump = 0.94f; b.paint = EyeLine(b, H(0x4A4830)); return b;
                case "mejiro": b = Song(0x8FAE42, 0xEFEBCB, 0x9CBC48, 0x809C3C); b.throat = H(0xF0DE5A); b.eye = 0.024f; b.extra = (s, q) => EyeRing(s, q, White); return b;
                case "reed_warbler": b = Song(0x8E7450, 0xEFE4CA, 0x8A7050, 0x7A6242); b.plump = 0.92f; b.billLen = 0.095f; return b;
                case "bearded_reedling": b = Song(0xC48E58, 0xEFDFC8, 0xA4AEC0, 0xB27C48); b.bill = Bill.Cone; b.billC = H(0xE8A22E); b.tail = TailShape.Long; b.tailLen = 0.42f; b.paint = Mustache(b, Black); return b;
                case "snow_bunting": b = Song(0x3A3632, 0xF7F5F0, 0xF1E8DA, 0x2A2724); b.bill = Bill.Cone; b.billC = H(0xD8B050); b.bars = 1f; b.bar = White; return b;
                case "snowfinch": b = Song(0x7A6450, 0xEFEBE4, 0x8E8A86, 0x5C4A3A); b.bill = Bill.Cone; b.bars = 1f; b.bar = White; return b;
                case "sparrow": b = Song(0x8A6442, 0xD8D0C0, 0x7E5030, 0x7A5638); b.bill = Bill.Cone; b.billC = H(0x3A342E); b.cap = H(0x7E7E7C); b.cheek = H(0xDDD8CC); b.throat = Black; b.marks = Marks.Fine; b.mark = 0.5f; return b;
                case "alpine_accentor": b = Song(0x8A837C, 0xB06C42, 0x8E8A86, 0x6E5C4A); b.marks = Marks.Fine; b.mark = 0.5f; b.breast = H(0x9C948C); return b;
                case "blackbird": b = Song(0x1C1A1A, 0x211F1F, 0x1A1818, 0x1C1A1A); b.billC = H(0xF0A020); b.billLen = 0.11f; b.tailLen = 0.34f; b.extra = (s, q) => EyeRing(s, q, H(0xF0B030)); return b;
                case "ring_ouzel": b = Song(0x23211F, 0x2A2826, 0x23211F, 0x3A3734); b.billC = H(0xE0BC4A); b.billLen = 0.10f; b.tailLen = 0.32f; b.breast = White; return b;
                case "jay": b = Song(0xB98A74, 0xD8B49E, 0xC29A84, 0x3A78C0); b.billC = Black; b.bill = Bill.Dagger; b.billLen = 0.12f; b.billR = 0.026f; b.throat = White; b.bars = 1f; b.bar = H(0xEFF4FA); b.tip = Black; b.tailC = Black; b.tailLen = 0.32f; b.iris = H(0x9AB8D8); b.paint = Mustache(b, Black); return b;
                case "wagtail": b = Song(0x8A929C, 0xF2DC4C, 0x8A929C, 0x3E4248); b.plump = 0.86f; b.tilt = 18f; b.tail = TailShape.Long; b.tailLen = 0.50f; b.tailC = H(0x24262A); b.throat = Black; b.leg = 0.20f; return b;
                case "dipper": b = Song(0x463223, 0x3E2C20, 0x5A3E28, 0x402E20); b.plump = 1.15f; b.tailLen = 0.15f; b.breast = b.throat = White; b.leg = 0.17f; b.legR = 0.015f; return b;
                case "wt_dipper": b = Song(0x3A2C24, 0x5A3424, 0x5E4432, 0x32261F); b.plump = 1.15f; b.tailLen = 0.15f; b.breast = b.throat = White; b.legR = 0.015f; return b;
                case "alpine_chough": b = Song(0x18181C, 0x1C1C20, 0x18181C, 0x1A1A1F); b.bill = Bill.Curved; b.billC = H(0xF2CE3A); b.billLen = 0.10f; b.billR = 0.022f; b.legC = H(0xE0482A); b.tailLen = 0.32f; b.span = 0.82f; b.fingers = 1f; b.plump = 0.94f; return b;
                // --- hirondelles et martinets
                case "swallow": b = Swift(0x1E2C5C, 0xF3E6D2); b.throat = H(0xB0452A); b.tailLen = 0.44f; b.sweep = 0.14f; return b;
                case "swift": b = Swift(0x2E2924, 0x38322C); b.throat = H(0xB8ACA0); return b;
                case "crag_martin": b = Swift(0x7A6A58, 0xB8A894); b.tail = TailShape.Square; b.tailLen = 0.18f; b.sweep = 0.14f; return b;
                case "rock_martin": b = Swift(0x7A6654, 0xC0AC96); b.tail = TailShape.Square; b.tailLen = 0.18f; b.sweep = 0.14f; return b;
                case "cloud_swift": b = Swift(0xC6D8F2, 0xF6FAFF); b.tip = H(0x8FB0E0); return b;
                case "alpine_swift": b = Swift(0x6A5844, 0xF4F0E8); b.breast = H(0x7A6650); b.throat = White; return b;
                // --- grimpeurs et martins-pêcheurs
                case "woodpecker": b = Song(0x1C1A1A, 0xEFE8DA, 0x1C1A1A, 0x1E1C1C); b.bill = Bill.Dagger; b.billLen = 0.13f; b.billC = H(0x4A4A4E); b.cap = H(0xD02A20); b.cheek = White; b.bars = 1f; b.bar = White; b.tail = TailShape.Short; b.tailLen = 0.22f; b.leg = 0.10f; b.tilt = 4f; b.paint = Vent(b, H(0xD03A2A)); return b;
                case "wallcreeper": b = Song(0x9AA0A6, 0x6A6E74, 0x9AA0A6, 0xC03048); b.bill = Bill.Curved; b.billLen = 0.15f; b.billR = 0.013f; b.throat = H(0x2A2A2E); b.tip = H(0x24242A); b.tailLen = 0.16f; b.leg = 0.10f; b.tilt = 4f; return b;
                case "kingfisher": b = Kingfisher(0x1486BE, 0xE07A2A, 0x1478B4, 0x127CB0); b.cheek = H(0xE07A2A); b.throat = White; b.legC = H(0xD0402A); b.paint = BackStripe(b, H(0x46D8F0)); return b;
                case "amazon_kingfisher": b = Kingfisher(0x2A6A48, 0xF2F0E6, 0x2A6A48, 0x265E40); b.breast = H(0xB05A2C); b.throat = White; b.crest = 0.07f; b.crestC = H(0x225A3E); return b;
                case "collared_kingfisher": b = Kingfisher(0x2E98AE, 0xF6F4EE, 0x2E98AE, 0x2488B0); b.breast = b.throat = White; b.paint = Collar(b, White); return b;
                // --- tropicaux
                case "toucan": b = Song(0x15141A, 0x17161C, 0x15141A, 0x17161C); b.bill = Bill.Toucan; b.billLen = 0.38f; b.billR = 0.066f; b.billC = H(0xF08A1E); b.billTip = H(0xC02A1E); b.breast = b.throat = b.cheek = H(0xF6D83A); b.head = 0.130f; b.legC = H(0x5A86B0); b.tailLen = 0.32f; b.extra = (s, q) => EyeRing(s, q, H(0x3A8AD0)); return b;
                case "scarlet_macaw": b = Song(0xD42A1E, 0xD42A1E, 0xD42A1E, 0xE8B82A); b.bill = Bill.Parrot; b.billLen = 0.10f; b.billR = 0.038f; b.billC = H(0xEFE6D2); b.billTip = H(0x2A2422); b.head = 0.130f; b.tilt = 48f; b.cheek = White; b.tip = H(0x1E5AC8); b.bars = 0f; b.tail = TailShape.Long; b.tailLen = 0.72f; b.tailC = H(0xD42A1E); b.tailTipC = H(0x2A6AD0); b.iris = H(0xEBDFA0); b.eye = 0.021f; b.leg = 0.11f; b.legR = 0.018f; b.span = 0.80f; return b;
                case "hoatzin": b = Song(0x5A4030, 0xD9A468, 0x3E84B8, 0x5A4030); b.neck = 0.16f; b.neckR = 0.040f; b.head = 0.080f; b.throat = H(0xD9A468); b.crest = 0.20f; b.crestUp = 0.95f; b.crestC = H(0xB0602A); b.tail = TailShape.Fan; b.tailLen = 0.38f; b.tailTipC = H(0xE8D4A2); b.bars = 0.8f; b.iris = H(0xC02020); b.eye = 0.021f; b.marks = Marks.Fine | Marks.Light; b.mark = 0.4f; return b;
                case "hummingbird": b = Hummer(0x2E8A52, 0xC9BCA6, 0x2E8A52); b.throat = H(0xC82A6A); return b;
                case "rainbow_hummingbird": b = Hummer(0x32B898, 0xE884B4, 0x5A78E8); b.throat = H(0xF0B02A); b.tailC = H(0x7A4AD0); return b;
                case "jacana": b = Wader(0.34f, 0.12f, 0x7A3420, 0x241A18, 0x1A1616); b.head = 0.078f; b.neckR = 0.044f; b.billLen = 0.10f; b.billC = H(0xF0D84A); b.legC = H(0x7A8464); b.tailLen = 0.10f; b.tip = H(0xC8D84A); return b;
                // --- échassiers
                case "little_egret": b = Wader(0.46f, 0.42f, 0xF4F1E8, 0xF4F1E8, 0xF4F1E8); b.neckS = 0.55f; b.head = 0.062f; b.neckR = 0.029f; b.billC = Black; b.legC = Black; b.iris = H(0xE8C832); b.tip = H(0xE8E5DC); b.crest = 0.17f; b.crestUp = 0f; b.crestC = White; b.fingers = 0f; return b;
                case "heron": b = Heron(); return b;
                case "night_heron": b = Wader(0.26f, 0.10f, 0x3A4450, 0xE6E6E4, 0x2A323C); b.plump = 1.05f; b.head = 0.092f; b.neckR = 0.062f; b.billC = Black; b.billR = 0.026f; b.billLen = 0.15f; b.wing = H(0x9AA2AA); b.throat = b.cheek = White; b.legC = H(0xD8C050); b.iris = H(0xC82A1E); b.eye = 0.021f; b.crest = 0.22f; b.crestUp = 0f; b.crestC = White; return b;
                case "bittern": b = Wader(0.24f, 0.30f, 0x9A7440, 0xD6B67C, 0x9A7644); b.neckR = 0.052f; b.neckS = 0.15f; b.billC = H(0xB8AA50); b.legC = H(0x9AA050); b.marks = Marks.Fine; b.mark = 0.95f; b.cap = H(0x2E2218); b.iris = H(0xE0C040); return b;
                case "crane": b = Wader(0.52f, 0.44f, 0xF6F4EE, 0xF6F4EE, 0x1C1A1C); b.neckS = 0.12f; b.cap = H(0xC8241E); b.billC = H(0x7A7A5E); b.billLen = 0.17f; b.legC = H(0x2A2826); b.tip = Black; b.wing = White; b.tailLen = 0.20f; b.tailC = Black; b.tail = TailShape.Fan; return b;
                case "common_crane": b = Wader(0.52f, 0.42f, 0x9A9EA2, 0xA8ACB0, 0x3A3C40); b.neckS = 0.12f; b.cap = H(0xB03024); b.cheek = White; b.billC = H(0x8E8A74); b.billLen = 0.15f; b.legC = H(0x2A2826); b.tail = TailShape.Fan; b.tailLen = 0.20f; b.tailC = H(0x3A3A3E); return b;
                case "black_stork": b = Wader(0.48f, 0.30f, 0x1E2422, 0xF4F1E8, 0x1E2622); b.neckS = 0.10f; b.billC = H(0xC8281E); b.legC = H(0xC8281E); b.billLen = 0.24f; b.breast = H(0x1E2622); b.extra = (s, q) => EyeRing(s, q, H(0xC8281E)); return b;
                case "flamingo": b = Wader(0.62f, 0.52f, 0xF08E88, 0xF4A8A0, 0xF29C94); b.neckS = 0.75f; b.neckR = 0.026f; b.head = 0.056f; b.bill = Bill.Flamingo; b.billLen = 0.13f; b.billR = 0.024f; b.billC = H(0xF3D6CC); b.billTip = Black; b.legC = H(0xE88A90); b.iris = H(0xE8D44A); b.wing = H(0xF07A78); b.web = true; b.scale = 0.92f; return b;
                case "scarlet_ibis": b = Wader(0.34f, 0.24f, 0xE03A28, 0xE64A34, 0xE03A28); b.bill = Bill.Curved; b.billLen = 0.26f; b.billC = H(0x6A3A2E); b.legC = H(0xD8706A); return b;
                case "roseate_spoonbill": b = Wader(0.36f, 0.30f, 0xF09CB0, 0xF4B4C2, 0xF4ECE6); b.bill = Bill.Spoon; b.billLen = 0.27f; b.billR = 0.022f; b.billC = H(0xA8A290); b.legC = H(0xC04858); b.wing = H(0xEE86A0); b.iris = H(0xC02A2A); return b;
                case "curlew": b = Wader(0.32f, 0.17f, 0x9A8260, 0xE4D8C0, 0xA08A68); b.bill = Bill.Curved; b.billLen = 0.38f; b.billC = H(0x5A4A3E); b.legC = H(0x8A948E); b.marks = Marks.Fine; b.mark = 0.8f; return b;
                case "redshank": b = Wader(0.32f, 0.10f, 0x8E765A, 0xE8E2D4, 0x927A5E); b.head = 0.080f; b.neckR = 0.050f; b.billC = H(0xD8402A); b.billTip = Black; b.legC = H(0xE0482C); b.marks = Marks.Fine; b.mark = 0.6f; return b;
                case "snipe": b = Wader(0.16f, 0.06f, 0x7E6242, 0xE4DAC4, 0x80664A); b.head = 0.094f; b.neckR = 0.066f; b.plump = 1f; b.bill = Bill.Long; b.billLen = 0.33f; b.billC = H(0x8A7458); b.legC = H(0x94A070); b.eye = 0.023f; b.marks = Marks.Fine; b.mark = 1f; return b;
                // --- canards et plongeurs
                case "mallard": b = Duck(0x8A8072, 0xC8C0B2, 0x1E6A42, 0x9A9284); b.breast = H(0x6A3E2A); b.billC = H(0xE0C040); b.bars = 1f; b.bar = H(0x3A5AC0); b.paint = Collar(b, White); return b;
                case "mandarin_duck":
                    b = Duck(0x6A4A34, 0xF2EEE6, 0xF0E6D2, 0xE8862A); b.breast = H(0x5A2A5E); b.cap = H(0x2A6A4E); b.cheek = H(0xE8903A); b.billC = H(0xC8321E); b.crest = 0.16f; b.crestUp = 0.12f; b.crestC = H(0xC8622A);
                    b.extra = (s, q) => { s.skin = Skin.Fin; for (int sd = -1; sd <= 1; sd += 2) s.Sheet(new[] { V(sd * 0.08f, 0.32f, 0.02f), V(sd * 0.085f, 0.33f, -0.05f), V(sd * 0.08f, 0.32f, -0.12f) }, new[] { V(sd * 0.10f, 0.46f, -0.02f), V(sd * 0.12f, 0.52f, -0.10f), V(sd * 0.11f, 0.42f, -0.20f) }, H(0xF09A3A), H(0xF4D8A8), 4f, 2, 0.01f); }; // voiles orange
                    return b;
                case "harlequin_duck": b = Duck(0x3E4E6E, 0x5A5450, 0x36466A, 0x3A4A6A); b.paint = Harlequin(b); b.billC = H(0x5A5C62); b.billLen = 0.080f; return b;
                case "coot": b = Duck(0x1E1E22, 0x2A2A2E, 0x18181C, 0x222226); b.bill = Bill.Chicken; b.billC = White; b.billLen = 0.09f; b.iris = H(0xB02020); b.extra = (s, q) => Shield(s, q, White); return b;
                case "moorhen": b = Duck(0x3A3028, 0x2E3238, 0x22262C, 0x40352A); b.bill = Bill.Chicken; b.billC = H(0xD8301E); b.billTip = H(0xF0D040); b.billLen = 0.09f; b.extra = (s, q) => Shield(s, q, H(0xD8301E)); return b;
                case "whooper_swan": b = Duck(0xF6F5F0, 0xF6F5F0, 0xF6F5F0, 0xF1EFE8); b.neck = 0.46f; b.neckS = 0.55f; b.neckR = 0.042f; b.head = 0.072f; b.billC = H(0xF0CE3A); b.billTip = Black; b.tip = H(0xEDEBE4); b.span = 0.80f; return b;
                case "great_crested_grebe": b = Duck(0x5E4C3E, 0xF4F0E8, 0xF2EBE0, 0x5E4C3E); b.neck = 0.30f; b.neckS = 0.12f; b.neckR = 0.036f; b.head = 0.076f; b.bill = Bill.Dagger; b.billLen = 0.15f; b.billR = 0.016f; b.billC = H(0xD88A7A); b.cap = H(0x2A2220); b.iris = H(0xD02A20); b.crest = 0.09f; b.crestUp = 0.55f; b.crestC = H(0x2A2220); b.tailLen = 0.05f; b.extra = (s, q) => Ruff(s, q, H(0xB8602A)); return b;
                case "red_throated_loon": b = Duck(0x5A5A5E, 0xF2F0EC, 0x8E9298, 0x4E4E54); b.neck = 0.24f; b.neckS = 0.05f; b.neckR = 0.046f; b.head = 0.080f; b.bill = Bill.Dagger; b.billLen = 0.16f; b.billC = H(0x3A3A40); b.throat = H(0x9A3428); b.iris = H(0xC02A20); b.tailLen = 0.06f; b.marks = Marks.Fine | Marks.Light; b.mark = 0.35f; return b;
                // --- mer
                case "gull": b = Gull(0xAAB4BE, 0xF6F5F2); b.billC = H(0xE8C03A); b.legC = H(0xE0A890); b.tip = Black; b.tailC = White; return b;
                case "fairy_tern": b = Gull(0xF6F6F4, 0xF6F6F4); b.billC = H(0x25304A); b.legC = H(0x5A6A84); b.tip = H(0xEDEDEA); b.tailC = White; b.tail = TailShape.Fork; b.eye = 0.026f; b.leg = 0.11f; return b;
                case "arctic_tern": b = Gull(0xC6CCD2, 0xF4F4F2); b.cap = Black; b.billC = H(0xC82A20); b.legC = H(0xC82A20); b.tail = TailShape.Fork; b.tailLen = 0.46f; b.tailC = White; b.leg = 0.09f; b.span = 0.98f; b.chord = 0.20f; return b;
                case "gannet": b = Gull(0xF5F3EC, 0xE8C67A); b.under = White; b.billC = H(0xA8B4BE); b.billLen = 0.18f; b.billR = 0.027f; b.legC = H(0x3A3A3A); b.tip = Black; b.wing = White; b.tailC = White; b.iris = H(0xB8D0E0); b.span = 1.05f; b.scale = 1.05f; return b;
                case "frigatebird": b = Gull(0x1A1A20, 0x1A1A20); b.under = H(0x1E1E24); b.bill = Bill.Hook; b.billLen = 0.18f; b.billC = H(0x8A8E94); b.legC = H(0x4A3A3A); b.tail = TailShape.Fork; b.tailLen = 0.55f; b.span = 1.15f; b.chord = 0.24f; b.sweep = 0.24f; b.extra = (s, q) => { s.skin = Skin.Smooth; s.Blob(q.headAt + V(0f, -0.15f, 0.05f), V(0.075f, 0.095f, 0.075f), H(0xD0201C), null, 2); }; return b;
                // --- rapaces de jour
                case "osprey": b = Raptor(0x4E3C2E, 0xF4F0E6, 0xF1ECE0, 0x4A382A); b.billC = H(0x3A3A3E); b.legC = H(0xB8C0BE); b.paint = EyeLine(b, H(0x3A2A1E)); b.iris = H(0xF0C83A); return b;
                case "golden_eagle": b = Raptor(0x4E3823, 0x4A3522, 0xB08244, 0x46321F); b.scale = 1.08f; return b;
                case "marsh_harrier": b = Raptor(0x5A422C, 0x7E5E3E, 0xCDB68E, 0x8E9296); b.plump = 0.88f; b.tailLen = 0.36f; b.tailC = H(0x9A9EA2); b.legC = H(0xE4B23A); b.trousers = false; b.leg = 0.20f; return b;
                case "peregrine_falcon": b = Raptor(0x4E5A6E, 0xEFEADD, 0x2C333F, 0x465164); b.cheek = White; b.throat = White; b.marks = Marks.Fine; b.mark = 0.55f; b.fingers = 0f; b.sweep = 0.16f; b.iris = H(0x2A1A10); b.extra = (s, q) => EyeRing(s, q, H(0xEBC03A)); b.paint = Mustache(b, H(0x2C333F)); return b;
                case "bearded_vulture": b = Raptor(0x3E3A38, 0xD98C46, 0xF0DCBC, 0x3A3634); b.tail = TailShape.Fan; b.tailLen = 0.44f; b.span = 1.15f; b.paint = Beard(b); b.iris = H(0xE8D8A0); b.billC = H(0x5A5A5E); return b;
                case "griffon_vulture": b = Raptor(0x8A6846, 0xB8946A, 0xF2EEE4, 0x7E5E3E); b.neck = 0.18f; b.neckR = 0.040f; b.neckS = 0.35f; b.head = 0.072f; b.tailLen = 0.18f; b.span = 1.15f; b.chord = 0.42f; b.billC = H(0xA8A48E); b.legC = H(0x7A7A78); b.eye = 0.014f; b.extra = (s, q) => Ruff(s, q, H(0xF2EAD8), -0.21f, 1.5f); return b;
                // --- rapaces de nuit et oiseaux d'écorce
                case "eagle_owl": b = Owl(0x7B5834, 0xD1AE78, 0x8C6A42, 0xC9A878, 0xF08A1E); b.tufts = 0.15f; b.scale = 1.1f; b.mark = 0.8f; return b;
                case "scops_owl": b = Owl(0x86705A, 0xA8937A, 0x8A745E, 0xB8A68E, 0xF0C83A); b.tufts = 0.10f; b.head = 0.165f; return b;
                case "snowy_owl": b = Owl(0xF2F1EC, 0xF8F7F3, 0xF6F5F1, 0xFAF9F6, 0xF4C62A); b.mark = 0.35f; b.bars = 0f; b.tip = H(0xE4E2DA); b.legC = White; return b;
                case "brown_fish_owl": b = Owl(0x86643E, 0xCBA872, 0x8C6A42, 0xB4915E, 0xF4C62A); b.tufts = 0.13f; b.throat = White; return b;
                case "barn_owl": b = Owl(0xC99A56, 0xF7F2E8, 0xCFA262, 0xFBF8F2, 0x1E1410); b.mark = 0.25f; b.bars = 0f; b.plump = 0.95f; b.eye = 0.034f; b.billC = H(0xE6D2B8); b.billTip = H(0xD8C0A0); return b;
                case "little_owl": b = Owl(0x86694A, 0xE4D8C0, 0x8A6E50, 0xE8DEC8, 0xF4D43A); b.marks = Marks.Spots | Marks.Light; b.mark = 0.7f; b.leg = 0.10f; b.paint = Brow(b); return b;
                case "tengmalms_owl": b = Owl(0x6E5238, 0xEFE9DC, 0x6E5238, 0xF4EFE4, 0xF2CE36); b.marks = Marks.Spots | Marks.Light; b.mark = 0.8f; b.head = 0.195f; return b;
                case "short_eared_owl": b = Owl(0xB28E58, 0xEFDDB4, 0xBE9C68, 0xE4CFA2, 0xF4D43A); b.perch = false; b.tilt = 46f; b.leg = 0.12f; b.trousers = true; b.head = 0.165f; b.span = 0.95f; return b;
                case "potoo": b = Owl(0x7E7262, 0x8E8270, 0x7E7262, 0x8A7E6C, 0xF4CE3A); b.owl = false; b.head = 0.150f; b.eyeDir = V(0.62f, 0.3f, 0.72f); b.eye = 0.042f; b.bill = Bill.Hook; b.billLen = 0.04f; b.tailLen = 0.36f; b.mark = 1f; return b;
                case "nightjar": b = Owl(0x7A6650, 0x9A8468, 0x7A6650, 0x8A7458, 0x1A120C); b.owl = false; b.tilt = 26f; b.head = 0.125f; b.eyeDir = V(0.80f, 0.35f, 0.5f); b.eye = 0.030f; b.billLen = 0.035f; b.billR = 0.014f; b.tailLen = 0.40f; b.mark = 1f; b.leg = 0.05f; return b;
                // --- gallinacés
                case "ptarmigan": b = Hen(0xF2F0EA, 0xF8F7F4, 0xF6F5F1); b.tailC = Black; b.legC = White; b.legR = 0.024f; b.extra = (s, q) => Wattle(s, q, H(0xD02A20)); return b;
                case "capercaillie": b = Hen(0x2A2826, 0x22221F, 0x1E2024); b.wing = H(0x5A4030); b.breast = H(0x1E5A48); b.tail = TailShape.Fan; b.tailLen = 0.44f; b.tailC = Black; b.billC = H(0xE8DEC4); b.neck = 0.16f; b.neckR = 0.070f; b.extra = (s, q) => Wattle(s, q, H(0xD02A20)); return b;
                case "green_pheasant": b = Hen(0x7A6A3E, 0x1E5A3C, 0x243A7A); b.wing = H(0x8E9C92); b.breast = H(0x1A6A48); b.neck = 0.16f; b.neckR = 0.046f; b.head = 0.082f; b.cheek = H(0xD0241C); b.tail = TailShape.Long; b.tailLen = 0.95f; b.tailC = H(0xA8946A); b.tailTipC = H(0x7E6A46); b.billC = H(0xD8CCA8); b.marks = Marks.Fine; b.mark = 0.35f; return b;
            }
            return null;
        }

        static Fowl Kingfisher(int back, int under, int head, int wing) { var f = Song(back, under, head, wing); f.body = 0.24f; f.plump = 1.06f; f.tilt = 50f; f.head = 0.158f; f.bill = Bill.Dagger; f.billLen = 0.27f; f.billR = 0.030f; f.billC = H(0x1E1C20); f.leg = 0.07f; f.legR = 0.014f; f.tailLen = 0.14f; f.eye = 0.028f; f.marks = Marks.Spots | Marks.Light; f.mark = 0f; return f; }
        static Fowl Hummer(int back, int under, int head) { var f = Song(back, under, head, back); f.body = 0.24f; f.plump = 0.86f; f.tilt = 40f; f.head = 0.125f; f.bill = Bill.Long; f.billLen = 0.32f; f.billR = 0.011f; f.leg = 0.02f; f.legR = 0.006f; f.tail = TailShape.Fork; f.tailLen = 0.24f; f.span = 0.60f; f.chord = 0.17f; f.sweep = 0.10f; f.tip = H(0x4A4650); f.noLegs = true; return f; }
        static Fowl Hen(int back, int under, int head) => new Fowl { body = 0.31f, plump = 1.12f, tilt = 20f, head = 0.090f, neck = 0.10f, neckR = 0.060f, neckS = 0f, bill = Bill.Chicken, billLen = 0.055f, billR = 0.021f, leg = 0.17f, legR = 0.017f, trousers = true, tailLen = 0.22f, back = H(back), headC = H(head), under = H(under), wing = H(back), tip = Color.Lerp(H(back), Black, 0.3f), eye = 0.018f, span = 0.62f, chord = 0.34f };
        static Fowl Heron() { var b = Wader(0.50f, 0.46f, 0x9AA4AE, 0xE6E6E4, 0xF0EEE8); b.neckS = 0.60f; b.neckR = 0.034f; b.head = 0.066f; b.billLen = 0.23f; b.billC = H(0xE0A63A); b.legC = H(0x8A7A5A); b.tip = H(0x3A424C); b.iris = H(0xF0D040); b.crest = 0.18f; b.crestUp = 0f; b.crestC = H(0x20242A); b.paint = EyeLine(b, H(0x20242A), 0.35f); return b; }

        // ------------------------------------------------------------------ Dessins du plumage

        static System.Func<Vector3, Vector3, Color, Color> EyeLine(Fowl b, Color c, float lift = 0.12f) => (p, n, k) =>
        {
            Vector3 h = (p - b.headAt) / b.head;
            if (h.sqrMagnitude > 1.7f) return k;
            return Mix(k, c, Step(0.22f, 0.12f, Mathf.Abs(h.y - lift)) * Step(0.25f, 0.45f, Mathf.Abs(h.x)));
        };
        static System.Func<Vector3, Vector3, Color, Color> Brow(Fowl b) => (p, n, k) =>
        {
            Vector3 h = (p - b.headAt) / b.head;
            return h.sqrMagnitude < 1.7f && h.z > 0.4f ? Mix(k, White, Step(0.40f, 0.50f, h.y) * Step(0.72f, 0.62f, h.y)) : k;
        };
        static System.Func<Vector3, Vector3, Color, Color> Mustache(Fowl b, Color c) => (p, n, k) =>
        {
            Vector3 h = (p - b.headAt) / b.head;
            return h.sqrMagnitude < 2f && h.z > 0f ? Mix(k, c, Step(0.32f, 0.42f, Mathf.Abs(h.x)) * Step(0.78f, 0.66f, Mathf.Abs(h.x)) * Step(-0.02f, -0.14f, h.y)) : k;
        };
        static System.Func<Vector3, Vector3, Color, Color> Beard(Fowl b) => (p, n, k) =>
        {
            Vector3 h = (p - b.headAt) / b.head;
            return h.sqrMagnitude < 2f && h.z > 0.2f ? Mix(k, Black, Step(0.28f, 0.16f, Mathf.Abs(h.y - 0.1f)) + Step(-0.30f, -0.45f, h.y) * Step(0.35f, 0.2f, Mathf.Abs(h.x))) : k;
        };
        static System.Func<Vector3, Vector3, Color, Color> Tie(Fowl b, Color c, float w) => (p, n, k) => p.z > 0f && p.y < b.headAt.y - b.head * 0.6f ? Mix(k, c, Step(w, w * 0.5f, Mathf.Abs(p.x)) * Step(0.05f, 0.3f, n.z)) : k;
        static System.Func<Vector3, Vector3, Color, Color> BackStripe(Fowl b, Color c) => (p, n, k) => p.y < b.headAt.y - b.head * 0.5f && n.z < 0.1f ? Mix(k, c, Step(0.060f, 0.035f, Mathf.Abs(p.x)) * Step(-0.1f, 0.2f, n.y)) : p.y > b.headAt.y ? Region(k, 0.55f) : k;
        static System.Func<Vector3, Vector3, Color, Color> Collar(Fowl b, Color c) => (p, n, k) => { float y = b.headAt.y - b.head * (b.neck > 0.02f ? 1.35f : 0.95f); return Mix(k, c, Step(0.030f, 0.018f, Mathf.Abs(p.y - y)) * (p.z > b.headAt.z - 0.25f ? 1f : 0f)); };
        static System.Func<Vector3, Vector3, Color, Color> Vent(Fowl b, Color c) => (p, n, k) => p.z < -0.02f && n.y < 0f ? Mix(k, c, Step(-0.02f, -0.08f, p.z) * Step(0f, -0.3f, n.y)) : k;
        static System.Func<Vector3, Vector3, Color, Color> Harlequin(Fowl b) => (p, n, k) =>
        {
            Vector3 h = (p - b.headAt) / b.head;
            if (h.sqrMagnitude < 1.8f) return Mix(k, White, Step(0.45f, 0.55f, h.z) * Step(0.25f, 0.35f, Mathf.Abs(h.x)) + Step(0.25f, 0.15f, (V(Mathf.Abs(h.x), h.y, h.z) - V(0.85f, 0f, -0.35f)).magnitude));
            float y = b.headAt.y - b.head * 1.6f;
            if (Mathf.Abs(p.y - y) < 0.016f && p.z > 0.05f) return Mix(k, White, 1f);
            return Mathf.Abs(p.z - 0.16f) < 0.016f && Mathf.Abs(p.x) > 0.09f ? Mix(k, White, 1f) : n.y < 0.25f && p.z < 0.05f && Mathf.Abs(p.x) > 0.1f ? Mix(k, H(0x9A4A2A), 0.8f) : k;
        };

        static void EyeRing(LoomaSculptor s, Fowl q, Color c)
        {
            Vector3 d = q.eyeDir.normalized, e = q.eyePos;
            s.skin = Skin.Smooth;
            for (int sd = -1; sd <= 1; sd += 2)
                s.Blob(Mir(e, sd) - Mir(d, sd) * (q.eye * 0.30f), V(q.eye * 1.35f, q.eye * 1.35f, q.eye * 0.75f), c, Quaternion.LookRotation(Mir(d, sd)));
        }
        static void Shield(LoomaSculptor s, Fowl q, Color c) { s.skin = Skin.Horn; s.Blob(q.headAt + V(0f, q.head * 0.42f, q.head * 0.72f), V(0.022f, 0.042f, 0.020f), c, Quaternion.Euler(-32f, 0f, 0f)); }
        static void Wattle(LoomaSculptor s, Fowl q, Color c) { s.skin = Skin.Smooth; for (int sd = -1; sd <= 1; sd += 2) s.Blob(Mir(q.eyePos, sd) + V(0f, q.eye * 1.4f, 0f), V(0.010f, 0.012f, 0.026f), c); }
        /// <summary>Collerette de plumes autour du cou.</summary>
        static void Ruff(LoomaSculptor s, Fowl q, Color c, float dy = -0.045f, float big = 1f)
        {
            s.skin = Skin.Feather;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                Vector3 o = q.headAt + V(0f, dy, -0.02f), d = V(Mathf.Cos(a), -0.35f, Mathf.Sin(a) * 0.9f);
                s.Loft(new[] { new LoomaSculptor.Knot(o + d * 0.02f, 0.020f * big, 0.014f * big, c), new LoomaSculptor.Knot(o + d * 0.065f * big, 0.022f * big, 0.014f * big, c), new LoomaSculptor.Knot(o + d * 0.105f * big, 0.003f, 0.003f, Color.Lerp(c, Black, 0.5f)) }, 5, 1);
            }
        }
    }
}
