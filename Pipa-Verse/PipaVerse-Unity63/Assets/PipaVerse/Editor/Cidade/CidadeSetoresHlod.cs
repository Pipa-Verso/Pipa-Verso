// o12f (12/11/2026): PORTADO de tools/web/WebSetoresHlod.cs (pipeline da cópia Web) para o projeto principal por tools/agentes_2026-11-12/o12f_novo/portar.py.
// Mesmo algoritmo; muda só: namespace/classe, pastas em Assets/PipaVerse/Gerado/, cena = núcleo gerado (a fonte ReeloCity.unity não é tocada),
// sem MenuItem e, no Registrar, só as entradas de cena (Use Asset Database no editor). Ver GeradorCidade.cs.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityMeshSimplifier;

namespace PipaVerse.EditorTools.Cidade
{
    /// <summary>
    /// Versão distante (04/11/2026): solda por posição + transferência de UV/normal. As malhas .glb vêm com cada face solta (normais
    /// duras, UV por face); simplificadas assim, as faces planas soltas SUMIAM com erro zero (casas sem paredes, viaduto sumido,
    /// medido nas fotos de 04/11) e, com as bordas presas, nada reduzia. Aqui a malha da célula é soldada só pela posição (peças
    /// fechadas), simplificada sem atributos e depois a UV e a normal são refeitas a partir da malha original.
    /// </summary>
    public static partial class CidadeSetores
    {
        /// <summary>Malha original da célula (antes da solda por posição), para refazer UV e normal depois de simplificar.</summary>
        public class Dados
        {
            public List<Vector3> pos; public List<Vector2> uv; public int[][] orig;
            /// <summary>Objetos leves que entram inteiros (sem simplificar), por ladrilho.</summary>
            public List<Vector3> ipos, inor; public List<Vector2> iuv; public Dictionary<int, List<int>> isubs; public int trisIntactos;
        }

        /// <summary>Objeto (LOD mais simples) com até esta quantidade de triângulos entra inteiro na versão distante.</summary>
        public const int INTACTO = 4000;

        /// <summary>Solda por posição + transferência de UV/normal (true) ou solda por posição/UV/normal sem transferência (false).</summary>
        public static bool TOPOLOGIA = true;
        /// <summary>Ângulo (graus) acima do qual a quina fica dura na normal refeita.</summary>
        public const float QUINA = 50f;

        /// <summary>Monta o simplificador soldado só pela posição (2 mm), sem atributos; triângulos degenerados saem.</summary>
        static MeshSimplifier SoldarTopologia(List<Vector3> pos, List<Vector2> uv, int[][] orig, out Dados dados)
        {
            var id = new int[pos.Count]; var unicos = new List<Vector3>(); var porPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < pos.Count; i++)
            {
                var p = pos[i]; var k = new Vector3Int(Mathf.RoundToInt(p.x * 500f), Mathf.RoundToInt(p.y * 500f), Mathf.RoundToInt(p.z * 500f));
                if (!porPos.TryGetValue(k, out int u)) { u = unicos.Count; unicos.Add(p); porPos[k] = u; }
                id[i] = u;
            }
            var tri = new int[orig.Length][];
            for (int k = 0; k < orig.Length; k++)
            {
                var l = new List<int>(orig[k].Length);
                for (int t = 0; t + 2 < orig[k].Length; t += 3)
                {
                    int a = id[orig[k][t]], b = id[orig[k][t + 1]], c = id[orig[k][t + 2]];
                    if (a == b || b == c || a == c) continue;
                    l.Add(a); l.Add(b); l.Add(c);
                }
                tri[k] = l.ToArray();
            }
            var sim = new MeshSimplifier { SimplificationOptions = Opcoes };
            sim.Vertices = unicos.ToArray();
            if (tri.Length > 0) sim.AddSubMeshTriangles(tri);
            dados = new Dados { pos = pos, uv = uv, orig = orig };
            return sim;
        }

        /// <summary>
        /// Malha final com a UV refeita: para cada triângulo simplificado acha o triângulo original mais perto do centro (mesmo ladrilho,
        /// normal parecida) e projeta os 3 cantos no mapeamento afim dele — uma UV coerente por triângulo (sem a textura espremida).
        /// Normal: média das faces vizinhas com menos de <see cref="QUINA"/>° (quinas de prédio duras, curvas suaves).
        /// </summary>
        static Mesh FinalTransferido(MeshSimplifier s, Dados d, int[] tileSub, System.Func<int, Vector4> ret, Color[] media, Vector2Int chave)
        {
            const float CEL = 4f;
            var v = s.Vertices;
            var grade = new Dictionary<(int, int, int, int), List<int>>();
            var on = new List<Vector3>(); var oa = new List<int>(); var osub = new List<int>();
            for (int k = 0; k < d.orig.Length; k++)
                for (int t = 0; t + 2 < d.orig[k].Length; t += 3)
                {
                    Vector3 a = d.pos[d.orig[k][t]], b = d.pos[d.orig[k][t + 1]], c = d.pos[d.orig[k][t + 2]];
                    var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue;
                    int idx = on.Count; on.Add(n.normalized); oa.Add(t); osub.Add(k);
                    var mn = Vector3.Min(a, Vector3.Min(b, c)); var mx = Vector3.Max(a, Vector3.Max(b, c));
                    int x0 = Mathf.FloorToInt(mn.x / CEL), x1 = Mathf.FloorToInt(mx.x / CEL), y0 = Mathf.FloorToInt(mn.y / CEL), y1 = Mathf.FloorToInt(mx.y / CEL), z0 = Mathf.FloorToInt(mn.z / CEL), z1 = Mathf.FloorToInt(mx.z / CEL);
                    for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
                    {
                        var key = (k, x, y, z);
                        if (!grade.TryGetValue(key, out var l)) grade[key] = l = new List<int>();
                        l.Add(idx);
                    }
                }
            var faces = new List<(int k, int a, int b, int c, Vector3 n)>();
            var vizinhas = new List<int>[v.Length];
            for (int k = 0; k < s.SubMeshCount && k < tileSub.Length; k++)
            {
                var tr = s.GetSubMeshTriangles(k); if (tr == null) continue;
                for (int t = 0; t + 2 < tr.Length; t += 3)
                {
                    var n = Vector3.Cross(v[tr[t + 1]] - v[tr[t]], v[tr[t + 2]] - v[tr[t]]);
                    if (n.sqrMagnitude < 1e-12f) continue;
                    int f = faces.Count; faces.Add((k, tr[t], tr[t + 1], tr[t + 2], n));
                    for (int j = 0; j < 3; j++) { int vi = tr[t + j]; if (vizinhas[vi] == null) vizinhas[vi] = new List<int>(); vizinhas[vi].Add(f); }
                }
            }
            float cosQ = Mathf.Cos(QUINA * Mathf.Deg2Rad);
            var junta = new Dictionary<(Vector3, Vector3, Vector2, Vector4), int>();
            var P = new List<Vector3>(); var N = new List<Vector3>(); var U0 = new List<Vector2>(); var U1 = new List<Vector4>(); var C = new List<Color>(); var I = new List<int>();
            var cantos = new int[3];
            foreach (var f in faces)
            {
                var fn = f.n.normalized;
                var centro = (v[f.a] + v[f.b] + v[f.c]) / 3f;
                int melhor = -1; float md = float.MaxValue;
                int cx = Mathf.FloorToInt(centro.x / CEL), cy = Mathf.FloorToInt(centro.y / CEL), cz = Mathf.FloorToInt(centro.z / CEL);
                for (int anel = 0; anel <= 3 && melhor < 0; anel++)
                    for (int x = cx - anel; x <= cx + anel; x++) for (int y = cy - anel; y <= cy + anel; y++) for (int z = cz - anel; z <= cz + anel; z++)
                    {
                        if (Mathf.Max(Mathf.Abs(x - cx), Mathf.Max(Mathf.Abs(y - cy), Mathf.Abs(z - cz))) != anel) continue;
                        if (!grade.TryGetValue((f.k, x, y, z), out var l)) continue;
                        foreach (int o in l)
                        {
                            float al = Vector3.Dot(on[o], fn); if (al < 0.3f) continue;
                            var oo = d.orig[osub[o]]; int t0 = oa[o];
                            float dd = (PontoMaisPerto(centro, d.pos[oo[t0]], d.pos[oo[t0 + 1]], d.pos[oo[t0 + 2]]) - centro).sqrMagnitude + (1f - al) * 0.5f;
                            if (dd < md) { md = dd; melhor = o; }
                        }
                    }
                cantos[0] = f.a; cantos[1] = f.b; cantos[2] = f.c;
                var r = ret(tileSub[f.k]); var cm = media[tileSub[f.k]];
                for (int j = 0; j < 3; j++)
                {
                    var p = v[cantos[j]];
                    var u = new Vector2(0.5f, 0.5f);
                    if (melhor >= 0)
                    {
                        var oo = d.orig[osub[melhor]]; int t0 = oa[melhor];
                        u = UvAfim(p, d.pos[oo[t0]], d.pos[oo[t0 + 1]], d.pos[oo[t0 + 2]], d.uv[oo[t0]], d.uv[oo[t0 + 1]], d.uv[oo[t0 + 2]]);
                    }
                    var n = Vector3.zero;
                    foreach (int g in vizinhas[cantos[j]]) { var gn = faces[g].n; if (Vector3.Dot(gn.normalized, fn) >= cosQ) n += gn; }
                    n = n.sqrMagnitude > 0 ? n.normalized : fn;
                    var key = (p, n, u, r);
                    if (!junta.TryGetValue(key, out int ni)) { ni = P.Count; junta[key] = ni; P.Add(p); N.Add(n); U0.Add(u); U1.Add(r); C.Add(cm); }
                    I.Add(ni);
                }
            }
            // objetos leves, inteiros, com a UV e a normal deles
            if (d.isubs != null)
                foreach (var kv in d.isubs)
                {
                    var r = ret(kv.Key); var cm = media[kv.Key]; var mapa = new Dictionary<int, int>();
                    foreach (int i in kv.Value)
                    {
                        if (!mapa.TryGetValue(i, out int ni)) { ni = P.Count; mapa[i] = ni; P.Add(d.ipos[i]); N.Add(d.inor[i]); U0.Add(d.iuv[i]); U1.Add(r); C.Add(cm); }
                        I.Add(ni);
                    }
                }
            if (I.Count == 0) return null;
            var malha = new Mesh { name = $"setor_{chave.x}_{chave.y}", indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            malha.SetVertices(P); malha.SetNormals(N); malha.SetUVs(0, U0); malha.SetUVs(1, U1); malha.SetColors(C);
            malha.SetTriangles(I, 0); malha.RecalculateBounds();
            return malha;
        }

        /// <summary>UV de <paramref name="p"/> pelo mapeamento afim do triângulo (a, b, c): p projetado no plano dele, baricêntricas sem limitar.</summary>
        static Vector2 UvAfim(Vector3 p, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 v0 = b - a, v1 = c - a, v2 = p - a;
            float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d11 = Vector3.Dot(v1, v1), d20 = Vector3.Dot(v2, v0), d21 = Vector3.Dot(v2, v1);
            float den = d00 * d11 - d01 * d01; if (Mathf.Abs(den) < 1e-12f) return ua;
            float bv = (d11 * d20 - d01 * d21) / den, bw = (d00 * d21 - d01 * d20) / den, bu = 1f - bv - bw;
            return ua * bu + ub * bv + uc * bw;
        }

        /// <summary>Ponto do triângulo mais perto de p (Ericson, Real-Time Collision Detection 5.1.5).</summary>
        static Vector3 PontoMaisPerto(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
        }
    }
}
#endif
