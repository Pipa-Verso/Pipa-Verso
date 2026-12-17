using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo.Teste
{
    /// <summary>
    /// Ajuste da capa gravada ao corpo VESTIDO num quadro (20/10/2026; só matemática, roda fora da thread principal).
    /// Porte 1:1 de tools/barbearia/blender/empurrao_malha.py (empurrar_liso2), medido no Blender com o avatar atual:
    /// 0 vértice dentro e 0 triângulo cruzando a malha do corpo/calça/bota em todos os quadros conferidos.
    ///  - Empurrar: vértice dentro da malha ou a menos de 'folga' sai pela normal do triângulo mais perto até 'folga';
    ///  - Cutucar: vértice de "ponta" do corpo (canela, pé, dedos) do lado de fora do pano empurra os 3 vértices do
    ///    triângulo do pano mais perto pela normal do pano;
    ///  - Liso: alterna empurrar/cutucar com alisamento do deslocamento na região mexida e limite de esticão (1,2x).
    /// </summary>
    public class CapaAjusteCorpo
    {
        public const float FOLGA = 0.006f, FOLGA_GOLA = 0.0045f;
        const float ALCANCE = 0.06f, ALCANCE_PONTA = 0.03f, CEL = 0.02f, ESTICA_MAX = 1.2f;

        readonly Vector3[] V; readonly int[] T; readonly bool[] ponta;
        readonly Grade corpo;

        public CapaAjusteCorpo(Vector3[] vertices, int[] triangulos, bool[] pontas)
        {
            V = vertices; T = triangulos; ponta = pontas;
            corpo = new Grade(V, T, CEL);
        }

        /// <summary>Posições ajustadas do pano (ou da gola) neste quadro. 'pescoco' = base do pescoço no referencial da capa.</summary>
        public Vector3[] Liso(Vector3[] P0, int[] tri, int[] E, float folga, bool cutucar, int voltas, int aneis, float lam, Vector3 pescoco)
        {
            perto = null;
            int n = P0.Length, nE = E.Length / 2;
            float sinal = 1f; Grade gPano = null;
            if (cutucar)
            {
                // normal do pano para FORA: no peito (à frente e abaixo do pescoço) aponta para longe do corpo
                gPano = new Grade(P0, tri, 0.05f);
                var pt = pescoco + new Vector3(0f, -0.12f, 0.25f);
                if (gPano.Mais_perto(pt, 0.5f, out var c, out var nn, out _)) sinal = Vector3.Dot(nn, pt - c) > 0f ? 1f : -1f;
            }
            var Q = (Vector3[])P0.Clone();
            Empurrar(Q, folga);
            if (cutucar) Cutucar(Q, tri, sinal, folga);
            var reg = new bool[n];
            for (int i = 0; i < n; i++) reg[i] = (Q[i] - P0[i]).sqrMagnitude > 5e-4f * 5e-4f;
            for (int a = 0; a < aneis; a++)
            {
                var r2 = (bool[])reg.Clone();
                for (int e = 0; e < nE; e++) { int x = E[2 * e], y = E[2 * e + 1]; if (reg[y]) r2[x] = true; if (reg[x]) r2[y] = true; }
                reg = r2;
            }
            var grau = new float[n];
            for (int e = 0; e < nE; e++) { grau[E[2 * e]] += 1f; grau[E[2 * e + 1]] += 1f; }
            var D = new Vector3[n]; var S = new Vector3[n];
            for (int v = 0; v < voltas; v++)
            {
                for (int i = 0; i < n; i++) { D[i] = Q[i] - P0[i]; S[i] = Vector3.zero; }
                for (int e = 0; e < nE; e++) { int x = E[2 * e], y = E[2 * e + 1]; S[x] += D[y]; S[y] += D[x]; }
                for (int i = 0; i < n; i++)
                    if (reg[i]) D[i] = D[i] * (1f - lam) + S[i] / Mathf.Max(grau[i], 1f) * lam;
                for (int i = 0; i < n; i++) Q[i] = P0[i] + D[i];
                if (cutucar) Limitar(Q, P0, E, reg);
                Empurrar(Q, folga, reg);           // fora da região nada mudou desde o 1º empurrão
                if (cutucar) Cutucar(Q, tri, sinal, folga);
            }
            return Q;
        }

        void Empurrar(Vector3[] P, float folga, bool[] so = null)
        {
            for (int i = 0; i < P.Length; i++)
            {
                if (so != null && !so[i]) continue;
                if (!corpo.Mais_perto(P[i], ALCANCE, out var c, out var nn, out _)) continue;
                if (Vector3.Dot(P[i] - c, nn) < folga) P[i] = c + nn * folga;
            }
        }

        List<int> perto;   // pontas do corpo a até 6 cm do pano (achadas no 1º cutucão; só elas são testadas depois)

        void Cutucar(Vector3[] Q, int[] tri, float sinal, float folga)
        {
            var g = new Grade(Q, tri, CEL);
            var D = new Vector3[Q.Length];
            bool primeira = perto == null;
            if (primeira) perto = new List<int>();
            int n = primeira ? V.Length : perto.Count;
            for (int ii = 0; ii < n; ii++)
            {
                int i = primeira ? ii : perto[ii];
                if (!ponta[i]) continue;
                if (primeira) { if (!g.Mais_perto(V[i], 0.06f, out _, out _, out _)) continue; perto.Add(i); }
                if (!g.Mais_perto(V[i], ALCANCE_PONTA, out var c, out var nn, out int f)) continue;
                nn *= sinal;
                float s = Vector3.Dot(V[i] - c, nn);
                if (s <= -folga || s >= 0.02f) continue;
                var mv = (s + folga) * nn; float m2 = mv.sqrMagnitude;
                for (int k = 0; k < 3; k++) { int j = tri[3 * f + k]; if (m2 > D[j].sqrMagnitude) D[j] = mv; }
            }
            for (int j = 0; j < Q.Length; j++) Q[j] += D[j];
        }

        static void Limitar(Vector3[] Q, Vector3[] P0, int[] E, bool[] reg, int it = 4)
        {
            int nE = E.Length / 2;
            var L0 = new float[nE];
            for (int e = 0; e < nE; e++) L0[e] = (P0[E[2 * e]] - P0[E[2 * e + 1]]).magnitude;
            var acc = new Vector3[Q.Length]; var cnt = new float[Q.Length];
            for (int k = 0; k < it; k++)
            {
                System.Array.Clear(acc, 0, acc.Length); System.Array.Clear(cnt, 0, cnt.Length);
                for (int e = 0; e < nE; e++)
                {
                    int a = E[2 * e], b = E[2 * e + 1];
                    var dv = Q[b] - Q[a]; float L = dv.magnitude + 1e-12f;
                    float exc = Mathf.Max(L - ESTICA_MAX * L0[e], 0f) / L;
                    if (exc <= 0f) continue;
                    float wa = reg[a] ? 1f : 0f, wb = reg[b] ? 1f : 0f, s = wa + wb; if (s == 0f) continue;
                    var corr = dv * (exc / s);
                    acc[a] += corr * wa; acc[b] -= corr * wb; cnt[a] += wa; cnt[b] += wb;
                }
                for (int i = 0; i < Q.Length; i++) if (cnt[i] > 0f) Q[i] += acc[i] / cnt[i];
            }
        }

        /// <summary>Grade uniforme de triângulos para "ponto mais perto na malha" (normal = Cross(b-a, c-a), para fora).</summary>
        class Grade
        {
            readonly Vector3[] v; readonly int[] t; readonly float cel;
            readonly Dictionary<long, List<int>> celulas = new Dictionary<long, List<int>>();
            readonly Vector3[] normal;

            public Grade(Vector3[] vertices, int[] tri, float tamanho)
            {
                v = vertices; t = tri; cel = tamanho;
                int nt = tri.Length / 3; normal = new Vector3[nt];
                for (int f = 0; f < nt; f++)
                {
                    Vector3 a = v[t[3 * f]], b = v[t[3 * f + 1]], c = v[t[3 * f + 2]];
                    var cr = Vector3.Cross(b - a, c - a);
                    float mag = cr.magnitude;
                    if (mag < 1e-9f) continue;                       // triângulo degenerado (área zero): sem normal, fica fora
                    normal[f] = cr / mag;                            // (Vector3.normalized zera abaixo de 1e-5: triângulos pequenos)
                    var mn = Vector3.Min(a, Vector3.Min(b, c)); var mx = Vector3.Max(a, Vector3.Max(b, c));
                    int x0 = Mathf.FloorToInt(mn.x / cel), y0 = Mathf.FloorToInt(mn.y / cel), z0 = Mathf.FloorToInt(mn.z / cel);
                    int x1 = Mathf.FloorToInt(mx.x / cel), y1 = Mathf.FloorToInt(mx.y / cel), z1 = Mathf.FloorToInt(mx.z / cel);
                    for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
                    {
                        long k = Chave(x, y, z);
                        if (!celulas.TryGetValue(k, out var l)) celulas[k] = l = new List<int>(8);
                        l.Add(f);
                    }
                }
            }

            static long Chave(int x, int y, int z) => ((long)(x + 4096) << 42) | ((long)(y + 4096) << 21) | (long)(z + 4096);

            int[] carimbo; int vez;

            public bool Mais_perto(Vector3 p, float alcance, out Vector3 melhor, out Vector3 nn, out int face)
            {
                melhor = default; nn = default; face = -1;
                if (carimbo == null) carimbo = new int[normal.Length];
                vez++;
                float d2 = alcance * alcance; int R = Mathf.CeilToInt(alcance / cel) + 1;   // o ponto pode estar em qualquer lugar da sua célula
                int cx = Mathf.FloorToInt(p.x / cel), cy = Mathf.FloorToInt(p.y / cel), cz = Mathf.FloorToInt(p.z / cel);
                // cascas em volta da célula do ponto; para quando a casca já está mais longe que o melhor achado
                for (int s = 0; s <= R; s++)
                {
                    if (s > 1) { float lim = (s - 1) * cel; if (lim * lim > d2) break; }
                    for (int x = cx - s; x <= cx + s; x++)
                        for (int y = cy - s; y <= cy + s; y++)
                            for (int z = cz - s; z <= cz + s; z++)
                            {
                                if (System.Math.Max(System.Math.Abs(x - cx), System.Math.Max(System.Math.Abs(y - cy), System.Math.Abs(z - cz))) != s) continue;
                                if (!celulas.TryGetValue(Chave(x, y, z), out var l)) continue;
                                // distância do ponto à caixa da célula
                                float ex = Mathf.Max(0f, Mathf.Max(x * cel - p.x, p.x - (x + 1) * cel));
                                float ey = Mathf.Max(0f, Mathf.Max(y * cel - p.y, p.y - (y + 1) * cel));
                                float ez = Mathf.Max(0f, Mathf.Max(z * cel - p.z, p.z - (z + 1) * cel));
                                if (ex * ex + ey * ey + ez * ez >= d2) continue;
                                for (int i = 0; i < l.Count; i++)
                                {
                                    int f = l[i];
                                    if (carimbo[f] == vez) continue;
                                    carimbo[f] = vez;
                                    var q = PontoNoTriangulo(p, v[t[3 * f]], v[t[3 * f + 1]], v[t[3 * f + 2]]);
                                    float dd = (q - p).sqrMagnitude;
                                    if (dd < d2) { d2 = dd; melhor = q; face = f; }
                                }
                            }
                }
                if (face < 0) return false;
                nn = normal[face];
                return true;
            }

            /// <summary>Ponto do triângulo abc mais perto de p (Ericson, Real-Time Collision Detection 5.1.5).</summary>
            static Vector3 PontoNoTriangulo(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 ab = b - a, ac = c - a, ap = p - a;
                float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
                if (d1 <= 0f && d2 <= 0f) return a;
                Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
                if (d3 >= 0f && d4 <= d3) return b;
                float vc = d1 * d4 - d3 * d2;
                if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
                Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
                if (d6 >= 0f && d5 <= d6) return c;
                float vb = d5 * d2 - d1 * d6;
                if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
                float va = d3 * d6 - d5 * d4;
                if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
                float den = 1f / (va + vb + vc);
                return a + ab * (vb * den) + ac * (vc * den);
            }
        }
    }
}

public static class Script {
  static int[] Arestas(int[] tri) {
    var s = new System.Collections.Generic.HashSet<long>();
    for (int i = 0; i < tri.Length; i += 3) for (int e = 0; e < 3; e++) { int a = tri[i + e], b = tri[i + (e + 1) % 3]; if (a > b) { var x = a; a = b; b = x; } s.Add(((long)a << 32) | (uint)b); }
    var r = new int[s.Count * 2]; int k = 0; foreach (var x in s) { r[k++] = (int)(x >> 32); r[k++] = (int)(x & 0xffffffff); } return r; }
  static UnityEngine.Vector3[] LerV(System.IO.BinaryReader r) { int n = r.ReadInt32(); var v = new UnityEngine.Vector3[n]; for (int i = 0; i < n; i++) v[i] = new UnityEngine.Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return v; }
  static int[] LerI(System.IO.BinaryReader r) { int n = r.ReadInt32(); var v = new int[n]; for (int i = 0; i < n; i++) v[i] = r.ReadInt32(); return v; }
  static int VOLTAS = 12; public static string Run() {
    string D = "D:/Pipa Verse/Pipa-Verse/tools/barbearia/dados/"; string res = "";
    foreach (var k in new[] { 10, 30 }) {
      using (var r = new System.IO.BinaryReader(System.IO.File.OpenRead(D + "teste_q" + k + ".bin"))) {
        var V = LerV(r); var F = LerI(r); var po = new bool[V.Length]; for (int i = 0; i < V.Length; i++) po[i] = r.ReadByte() != 0;
        var capa = LerV(r); var gola = LerV(r); var TC = LerI(r); var TG = LerI(r);
        var pesc = new UnityEngine.Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var aj = new PipaVerse.Demo.Teste.CapaAjusteCorpo(V, F, po);
        var g2 = aj.Liso(gola, TG, Arestas(TG), PipaVerse.Demo.Teste.CapaAjusteCorpo.FOLGA_GOLA, false, 6, 4, 0.5f, pesc);
        var c2 = aj.Liso(capa, TC, Arestas(TC), PipaVerse.Demo.Teste.CapaAjusteCorpo.FOLGA, true, VOLTAS, 8, 0.6f, pesc);
        long ms = sw.ElapsedMilliseconds;
        using (var w = new System.IO.BinaryWriter(System.IO.File.Create(D + "teste_cs_q" + k + ".bin"))) { foreach (var p in c2) { w.Write(p.x); w.Write(p.y); w.Write(p.z); } foreach (var p in g2) { w.Write(p.x); w.Write(p.y); w.Write(p.z); } }
        res += $"q{k}: {ms} ms; ";
      } }
    return res; } }
