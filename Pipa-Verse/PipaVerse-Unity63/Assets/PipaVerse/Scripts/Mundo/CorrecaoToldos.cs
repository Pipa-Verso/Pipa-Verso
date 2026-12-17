// 01/12/2026 — toldos (decisão do Eduardo, APROVADA): a lona tem de ter ESPESSURA e ACABAMENTO. Medido nas malhas (.asset
// decodificados em Python, 01/12):
//  • Vila (Toldo_Casa_G124…G133_lona, malhas Toldo_lona* em Cenario/ReeloCity/Malhas/Vila_Casas.asset, do
//    tools/toldos_v2_blender.py): lona = grade 12×6 de face única (144 triângulos, normal para cima) + sanefa de uma camada
//    (70 triângulos, normal para a rua), 163 vértices, sem UV; nada embaixo, nenhuma borda.
//  • Centro (Toldos.* em Cenario/ReeloCity/Malhas/Quadra_*.asset): um retângulo inclinado de face única por toldo (4 vértices,
//    1,17 m de fundo, 3,7 m de largura, normal (0; 0,94; ±0,34)), às vezes dois retângulos na mesma malha; sem sanefa.
// Conserto (uma vez por malha, CorrecaoMalhas), tudo na submalha/material da própria lona:
//  1. ESPESSURA: cópia da superfície Espessura (2 cm) para dentro da normal (média soldada por posição), com a face virada para o
//     outro lado (o avesso), e uma faixa de borda em toda aresta aberta (fecha a lona: vista de baixo e de lado é um volume).
//  2. SANEFA: lona sem sanefa (Centro) ganha uma na borda da frente (a mais baixa, para onde a normal inclina): AlturaSanefa,
//     barra em ondas (como a da Vila), também com espessura e bordas.
//  3. ABAS LATERAIS: triângulo em cada lado, da quina de trás (na parede) até a quina de baixo da sanefa, com espessura.
//  4. BAINHA: debrum na barra da sanefa (3 cm de altura, 6 mm mais grosso que a lona de cada lado).
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>Toldos com espessura, sanefa, abas laterais e bainha, montados em runtime a partir da lona de face única (01/12).</summary>
    public static class CorrecaoToldos
    {
        public const float Espessura = 0.02f, AlturaSanefa = 0.20f, Onda = 0.06f, PassoOnda = 0.32f, PassoSanefa = 0.08f;
        public const float Bainha = 0.03f, FolgaBainha = 0.006f;

        /// <summary>Contagens para o log.</summary>
        public static int Lonas, Sanefas, Abas, Bainhas;
        public static string Relatorio => $"toldos: {Lonas} lonas engrossadas, {Sanefas} sanefas novas, {Abas} abas laterais, {Bainhas} trechos de bainha";

        public static readonly CorrecaoMalhas.Tipo Tipo = new CorrecaoMalhas.Tipo { nome = "toldos", serve = Serve, corrigir = Corrigir };

        static bool Serve(MeshFilter mf)
        {
            var n = mf.gameObject.name; var mn = mf.sharedMesh.name;
            if (n.EndsWith("_colisor", System.StringComparison.Ordinal)) return false;
            if (n.StartsWith("Toldo_", System.StringComparison.Ordinal) && n.Contains("_lona")) return true;
            if (n.StartsWith("Toldos", System.StringComparison.Ordinal)) return true;
            return mn.StartsWith("Toldo_lona", System.StringComparison.Ordinal) || mn.StartsWith("Toldos", System.StringComparison.Ordinal);
        }

        // ---------------------------------------------------------------- peças com orientação garantida
        /// <summary>Quadrilátero p0-p1-p2-p3 (perímetro) com a face para o lado de <paramref name="n"/> (vértices próprios, normal n).</summary>
        static void Quad(CorrecaoMalhas.Buffer b, int sub, int origem, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n)
        {
            var t = Tan(n);
            int i0 = b.Novo(p0, n, t, origem), i1 = b.Novo(p1, n, t, origem), i2 = b.Novo(p2, n, t, origem), i3 = b.Novo(p3, n, t, origem);
            var l = b.tri[sub];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0) + Vector3.Cross(p2 - p0, p3 - p0), n) >= 0f) { l.Add(i0); l.Add(i1); l.Add(i2); l.Add(i0); l.Add(i2); l.Add(i3); }
            else { l.Add(i0); l.Add(i2); l.Add(i1); l.Add(i0); l.Add(i3); l.Add(i2); }
        }

        static void Tri(CorrecaoMalhas.Buffer b, int sub, int origem, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 n)
        {
            var t = Tan(n);
            int i0 = b.Novo(p0, n, t, origem), i1 = b.Novo(p1, n, t, origem), i2 = b.Novo(p2, n, t, origem);
            var l = b.tri[sub];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), n) >= 0f) { l.Add(i0); l.Add(i1); l.Add(i2); } else { l.Add(i0); l.Add(i2); l.Add(i1); }
        }

        static Vector4 Tan(Vector3 n)
        {
            var t = Vector3.Cross(Vector3.up, n); if (t.sqrMagnitude < 1e-6f) t = Vector3.right;
            t.Normalize(); return new Vector4(t.x, t.y, t.z, 1f);
        }

        /// <summary>Faixa grossa (sanefa nova): frente, verso, bordas de cima/baixo/pontas e, se pedir, a bainha na barra.</summary>
        static void Faixa(CorrecaoMalhas.Buffer b, int sub, int origem, Vector3[] cima, Vector3[] baixo, Vector3 n, bool bainha)
        {
            int k = cima.Length; var e = n * Espessura;
            var s = (cima[k - 1] - cima[0]).normalized;
            for (int i = 0; i + 1 < k; i++)
            {
                Quad(b, sub, origem, cima[i], cima[i + 1], baixo[i + 1], baixo[i], n);
                Quad(b, sub, origem, cima[i] - e, cima[i + 1] - e, baixo[i + 1] - e, baixo[i] - e, -n);
                Quad(b, sub, origem, baixo[i], baixo[i + 1], baixo[i + 1] - e, baixo[i] - e, Vector3.down);
                Quad(b, sub, origem, cima[i], cima[i + 1], cima[i + 1] - e, cima[i] - e, Vector3.up);
            }
            Quad(b, sub, origem, cima[0], baixo[0], baixo[0] - e, cima[0] - e, -s);
            Quad(b, sub, origem, cima[k - 1], baixo[k - 1], baixo[k - 1] - e, cima[k - 1] - e, s);
            if (bainha) for (int i = 0; i + 1 < k; i++) Debrum(b, sub, origem, baixo[i], baixo[i + 1], n, i == 0, i + 2 == k);
        }

        /// <summary>Bainha: caixinha em volta da barra entre a e c (lona de frente n e espessura Espessura).</summary>
        static void Debrum(CorrecaoMalhas.Buffer b, int sub, int origem, Vector3 a, Vector3 c, Vector3 n, bool pontaA, bool pontaC)
        {
            var fr = n * FolgaBainha; var ve = -n * (Espessura + FolgaBainha); var bx = Vector3.down * 0.004f; var cm = Vector3.up * Bainha;
            Vector3 fa0 = a + fr + bx, fc0 = c + fr + bx, fa1 = a + fr + cm, fc1 = c + fr + cm;
            Vector3 va0 = a + ve + bx, vc0 = c + ve + bx, va1 = a + ve + cm, vc1 = c + ve + cm;
            Quad(b, sub, origem, fa0, fc0, fc1, fa1, n);
            Quad(b, sub, origem, va0, vc0, vc1, va1, -n);
            Quad(b, sub, origem, fa0, fc0, vc0, va0, Vector3.down);
            Quad(b, sub, origem, fa1, fc1, vc1, va1, Vector3.up);
            var s = (c - a).normalized;
            if (pontaA) Quad(b, sub, origem, fa0, fa1, va1, va0, -s);
            if (pontaC) Quad(b, sub, origem, fc0, fc1, vc1, vc0, s);
            Bainhas++;
        }

        static float DistSeg(Vector3 p, Vector3 a, Vector3 c)
        {
            var ab = c - a; float L2 = ab.sqrMagnitude; float t = L2 < 1e-12f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / L2);
            return (p - (a + ab * t)).magnitude;
        }

        static Mesh Corrigir(Mesh m)
        {
            if (m.vertexCount > 20000 || m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight) || m.blendShapeCount > 0) return null;
            var b = new CorrecaoMalhas.Buffer(m);
            var V = b.V; int nv = b.nOrig; if (nv < 3) return null;

            // ---- faces
            var F = new List<int>(); var FS = new List<int>();
            for (int s = 0; s < b.tri.Length; s++)
            {
                if (b.topo[s] != MeshTopology.Triangles) continue;
                var t = b.tri[s];
                for (int k = 0; k + 2 < t.Count; k += 3)
                    if (Vector3.Cross(V[t[k + 1]] - V[t[k]], V[t[k + 2]] - V[t[k]]).sqrMagnitude > 1e-12f) { F.Add(t[k]); F.Add(t[k + 1]); F.Add(t[k + 2]); FS.Add(s); }
            }
            int nf = FS.Count; if (nf == 0 || nf > 20000) return null;

            // ---- soldagem por posição (1 mm), normais de face, normal soldada por vértice
            var rep = new int[nv]; var solda = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < nv; i++)
            {
                var p = V[i]; var key = new Vector3Int(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
                if (!solda.TryGetValue(key, out int r)) { r = i; solda[key] = i; }
                rep[i] = r;
            }
            var fn = new Vector3[nf]; var fa = new float[nf]; var acc = new Vector3[nv];
            for (int f = 0; f < nf; f++)
            {
                var c = Vector3.Cross(V[F[3 * f + 1]] - V[F[3 * f]], V[F[3 * f + 2]] - V[F[3 * f]]);
                fa[f] = c.magnitude * 0.5f; fn[f] = c.normalized;
                for (int q = 0; q < 3; q++) acc[rep[F[3 * f + q]]] += c;
            }
            Vector3 NV(int i) { var n = acc[rep[i]]; return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up; }

            // ---- arestas abertas (soldadas) e componentes conexas POR ARESTA (a lona e a sanefa da Vila só se tocam nas duas
            //      quinas: por vértice viravam uma peça só)
            var pai = new int[nf]; for (int f = 0; f < nf; f++) pai[f] = f;
            int Raiz(int i) { while (pai[i] != i) { pai[i] = pai[pai[i]]; i = pai[i]; } return i; }
            var arestas = new Dictionary<ulong, int>(nf * 3);
            for (int f = 0; f < nf; f++)
                for (int e = 0; e < 3; e++)
                {
                    int ra = rep[F[3 * f + e]], rb = rep[F[3 * f + (e + 1) % 3]]; if (ra == rb) continue;
                    ulong key = ra < rb ? ((ulong)(uint)ra << 32) | (uint)rb : ((ulong)(uint)rb << 32) | (uint)ra;
                    if (arestas.TryGetValue(key, out int ja))
                    {
                        arestas[key] = -1;
                        if (ja >= 0) { int x = Raiz(f), y = Raiz(ja / 3); if (x != y) pai[x] = y; }
                    }
                    else arestas[key] = 3 * f + e;
                }
            var compDe = new int[nf]; var comps = new Dictionary<int, int>();
            for (int f = 0; f < nf; f++) { int r = Raiz(f); if (!comps.TryGetValue(r, out int ci)) { ci = comps.Count; comps[r] = ci; } compDe[f] = ci; }
            int nc = comps.Count;
            var bordas = new List<int>(); foreach (var kv in arestas) if (kv.Value >= 0) bordas.Add(kv.Value);
            if (bordas.Count == 0) return null;   // malha fechada: já tem volume

            // ---- 1. avesso (cópia para dentro da normal, face virada) e bordas
            var dentro = new int[nv]; for (int i = 0; i < nv; i++) dentro[i] = -1;
            for (int f = 0; f < nf; f++)
            {
                for (int q = 0; q < 3; q++)
                {
                    int i = F[3 * f + q]; if (dentro[i] >= 0) continue;
                    var n = NV(i); var nn = b.temN && b.N[i].sqrMagnitude > 0.5f ? -b.N[i] : -n;
                    dentro[i] = b.Novo(V[i] - n * Espessura, nn, Tan(nn), i);
                }
                var l = b.tri[FS[f]]; l.Add(dentro[F[3 * f]]); l.Add(dentro[F[3 * f + 2]]); l.Add(dentro[F[3 * f + 1]]);
            }
            var fora = new Vector3[bordas.Count];
            for (int k = 0; k < bordas.Count; k++)
            {
                int f = bordas[k] / 3, e = bordas[k] % 3;
                int ia = F[3 * f + e], ib = F[3 * f + (e + 1) % 3], ic = F[3 * f + (e + 2) % 3];
                Vector3 A = V[ia], B = V[ib];
                var o = Vector3.Cross(B - A, fn[f]).normalized;
                if (Vector3.Dot(o, V[ic] - (A + B) * 0.5f) > 0f) o = -o;
                fora[k] = o;
                Quad(b, FS[f], ia, A, B, B - NV(ib) * Espessura, A - NV(ia) * Espessura, o);
            }

            // ---- componentes: lona (inclinada, normal para cima) x sanefa (vertical)
            var nsum = new Vector3[nc]; var aT = new float[nc]; var aY = new float[nc];
            for (int f = 0; f < nf; f++) { int c = compDe[f]; nsum[c] += fn[f] * fa[f]; aT[c] += fa[f]; aY[c] += Mathf.Abs(fn[f].y) * fa[f]; }
            var ehLona = new bool[nc]; for (int c = 0; c < nc; c++) ehLona[c] = aT[c] > 1e-6f && aY[c] / aT[c] >= 0.5f;
            var vertsComp = new List<int>[nc]; for (int c = 0; c < nc; c++) vertsComp[c] = new List<int>();
            var visto = new HashSet<int>();
            for (int f = 0; f < nf; f++) for (int q = 0; q < 3; q++) { int i = F[3 * f + q]; if (visto.Add(i)) vertsComp[compDe[f]].Add(i); }
            bool algumaLona = false;

            for (int c = 0; c < nc; c++)
            {
                if (!ehLona[c]) continue;
                algumaLona = true;
                var g = new Vector3(nsum[c].x, 0f, nsum[c].z); if (g.magnitude < 0.05f * nsum[c].magnitude) continue;   // lona plana: sem frente definida
                g.Normalize(); var lado = new Vector3(g.z, 0f, -g.x);
                var frente = new List<int>(); var esq = new List<int>(); var dir = new List<int>();
                for (int k = 0; k < bordas.Count; k++)
                {
                    int f = bordas[k] / 3; if (compDe[f] != c) continue;
                    var o = fora[k]; var oh = new Vector3(o.x, 0f, o.z); if (oh.magnitude < 0.5f) continue; oh.Normalize();
                    float d = Vector3.Dot(oh, g);
                    if (d > 0.7f) frente.Add(k);
                    else if (Mathf.Abs(d) < 0.4f) (Vector3.Dot(oh, lado) > 0f ? dir : esq).Add(k);
                }
                if (frente.Count == 0) continue;
                int sub = FS[bordas[frente[0]] / 3];
                // sanefa já existe? (componente vertical encostada na borda da frente)
                var sanefa = new List<int>();
                for (int c2 = 0; c2 < nc; c2++)
                {
                    if (ehLona[c2]) continue;
                    bool encosta = false;
                    foreach (int i in vertsComp[c2])
                    {
                        foreach (int k in frente) { int f = bordas[k] / 3, e = bordas[k] % 3; if (DistSeg(V[i], V[F[3 * f + e]], V[F[3 * f + (e + 1) % 3]]) < 0.06f) { encosta = true; break; } }
                        if (encosta) break;
                    }
                    if (encosta) sanefa.Add(c2);
                }
                bool sanefaNova = sanefa.Count == 0;
                float OndaEm(Vector3 p) => Onda * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Vector3.Dot(p, lado) / PassoOnda));
                if (sanefaNova)
                {
                    // 2. sanefa nova em cada aresta da frente, em trechos de PassoSanefa, barra em ondas, com bainha
                    foreach (int k in frente)
                    {
                        int f = bordas[k] / 3, e = bordas[k] % 3; int ia = F[3 * f + e], ib = F[3 * f + (e + 1) % 3];
                        Vector3 A = V[ia], B = V[ib]; int n = Mathf.Max(1, Mathf.CeilToInt((B - A).magnitude / PassoSanefa));
                        var cima = new Vector3[n + 1]; var baixo = new Vector3[n + 1];
                        for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(A, B, i / (float)n); cima[i] = p; baixo[i] = p + Vector3.down * (AlturaSanefa - OndaEm(p)); }
                        var oh = new Vector3(fora[k].x, 0f, fora[k].z).normalized;
                        Faixa(b, sub, ia, cima, baixo, oh, true);
                        Sanefas++;
                    }
                }
                else
                {
                    // 4. bainha na barra da sanefa que já existe (arestas abertas de baixo: a borda aponta para baixo)
                    for (int k = 0; k < bordas.Count; k++)
                    {
                        int f = bordas[k] / 3; if (!sanefa.Contains(compDe[f]) || fora[k].y > -0.6f) continue;
                        int e = bordas[k] % 3; int ia = F[3 * f + e], ib = F[3 * f + (e + 1) % 3];
                        var nf2 = new Vector3(fn[f].x, 0f, fn[f].z); if (nf2.sqrMagnitude < 1e-6f) continue;
                        Debrum(b, FS[f], ia, V[ia], V[ib], nf2.normalized, false, false);
                    }
                }
                // 3. abas laterais: leque da quina de baixo da sanefa (D) sobre as arestas do lado
                foreach (var ladoK in new[] { esq, dir })
                {
                    if (ladoK.Count == 0) continue;
                    int fr = -1, tr = -1; float maxG = float.MinValue, minG = float.MaxValue; var oL = Vector3.zero;
                    foreach (int k in ladoK)
                    {
                        int f = bordas[k] / 3, e = bordas[k] % 3; oL += new Vector3(fora[k].x, 0f, fora[k].z);
                        foreach (int i in new[] { F[3 * f + e], F[3 * f + (e + 1) % 3] })
                        {
                            float d = Vector3.Dot(V[i], g);
                            if (d > maxG) { maxG = d; fr = i; }
                            if (d < minG) { minG = d; tr = i; }
                        }
                    }
                    if (fr < 0 || tr < 0 || maxG - minG < 0.2f) continue;
                    oL = oL.normalized; var folga = oL * 0.001f;   // 1 mm para fora: a aba cobre a borda da lona sem brigar com ela
                    Vector3 Fp = V[fr];
                    float hv = AlturaSanefa - OndaEm(Fp);
                    if (!sanefaNova)
                    {
                        float yMin = float.MaxValue;
                        foreach (int c2 in sanefa) foreach (int i in vertsComp[c2]) { var p = V[i]; if (new Vector2(p.x - Fp.x, p.z - Fp.z).magnitude < 0.08f && p.y < yMin) yMin = p.y; }
                        hv = yMin < float.MaxValue ? Fp.y - yMin : AlturaSanefa;
                    }
                    if (hv < 0.05f) continue;
                    var D = Fp + Vector3.down * hv + folga; var e2 = oL * Espessura; var K = V[tr] + folga; var Fq = Fp + folga;
                    var cen = Vector3.zero; int ncen = 0;
                    foreach (int k in ladoK)
                    {
                        int f = bordas[k] / 3, e = bordas[k] % 3;
                        Vector3 P = V[F[3 * f + e]] + folga, Q = V[F[3 * f + (e + 1) % 3]] + folga;
                        Tri(b, sub, fr, D, P, Q, oL);
                        Tri(b, sub, fr, D - e2, P - e2, Q - e2, -oL);
                        cen += P + Q; ncen += 2;
                    }
                    cen = (cen / Mathf.Max(1, ncen) + D) * 0.5f;
                    // bordas da aba: a hipotenusa (quina de trás -> D) e a frente (D -> quina da frente)
                    var nh = Vector3.Cross(D - K, oL).normalized; if (Vector3.Dot(nh, cen - (K + D) * 0.5f) > 0f) nh = -nh;
                    Quad(b, sub, fr, K, D, D - e2, K - e2, nh);
                    Quad(b, sub, fr, D, Fq, Fq - e2, D - e2, g);
                    Abas++;
                }
            }
            if (!algumaLona) return null;
            Lonas++;
            return b.Montar(m.name + "_grossa");
        }
    }
}
