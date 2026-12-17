// 01/12/2026 — bug 5 (APROVADO): "meio-fio sem lateral, tudo aberto" — calçadas, canteiros e quadras elevadas com a lateral
// aberta (dá para ver por baixo). Medido nas malhas (.asset decodificados em Python, 01/12):
//  • Calcadas_t18 (a calçada da cidade; na build Web vai em pedaços de 50 m: objetos Calcadas_c_X_Z e Calcadas_c_X_Z_medio,
//    malhas WebGerado/PisosCelula/<guid>_Calcadas_t18_X_Z_N): topo nas submalhas 0–3, parede (guia) na submalha 4.
//    12,7 % das paredes com a face para DENTRO (cidade_viaria.py montava a parede sem orientar o anel do shapely: a face visível
//    ficava virada para o meio da calçada) e 13.081 bordas do topo SEM parede nenhuma (5,4 km; pior na Praça do Vento, x 600–960,
//    e na Vila; pisos do i07c a até 0,49 m sem lateral).
//  • Quadras_novas_lotes, Pracas_novas, Lotes_predios_removidos (e Parques_*): só topo, ~13 cm acima da rua, borda nua.
// Conserto (uma vez por malha, CorrecaoMalhas):
//  1. parede virada: sonda 6 cm de cada lado do triângulo de parede; o lado com topo mais alto é o de dentro; se a face aponta
//     para ele, o triângulo vira (índices trocados; normal e tangente invertidas; vértice compartilhado com triângulo que não vira
//     ganha cópia).
//  2. borda do topo sem parede (aresta usada por um triângulo só, soldando por posição a 1 mm), sem parede a < 3 cm e sem piso
//     da mesma altura do lado de fora: SAIA vertical da borda até Saia (0,6 m) abaixo — ou só até 3 cm abaixo do piso mais baixo
//     de fora, se houver — com o material/submalha da parede (UV como as paredes: u = x + z, v = y). Sem parede na malha (Lotes):
//     a saia fica na submalha do topo, UV no mesmo passo do topo.
//  Borda de pedaço de célula (a outra metade está no pedaço vizinho) também ganha saia: ela fica escondida debaixo do topo
//  vizinho (custo pequeno, nenhuma diferença visível).
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>Paredes de calçada/canteiro viradas para fora e lateral (saia) nas bordas abertas, em runtime (bug 5, 01/12).</summary>
    public static class CorrecaoCalcadas
    {
        /// <summary>Começo do nome do objeto atendido (o pedaço de célula acrescenta "_c_X_Z" e "_medio").</summary>
        public static readonly string[] Prefixos = { "Calcadas", "Canteiros_centrais", "Ilhas_rotatorias", "Quadras_novas_lotes", "Pracas_novas", "Parques_trilhas", "Parques_novos", "Lotes_predios_removidos" };
        /// <summary>Distância da sonda de cada lado da parede/borda (m).</summary>
        public const float Sonda = 0.06f;
        /// <summary>Quanto a saia desce abaixo da borda do topo quando não há piso do lado de fora (m).</summary>
        public const float Saia = 0.6f;
        /// <summary>Piso de fora até esta diferença abaixo da borda conta como "mesma altura" (sem saia).</summary>
        public const float TolAltura = 0.02f;
        /// <summary>Parede existente a até esta distância (XZ) do meio da borda cobre a borda.</summary>
        public const float TolParede = 0.03f;

        /// <summary>Contagens para o log.</summary>
        public static int Viradas, Saias, Duplicados;
        public static string Relatorio => $"calçadas: {Viradas} triângulos de parede virados para fora, {Saias} saias novas, {Duplicados} vértices duplicados";

        public static readonly CorrecaoMalhas.Tipo Tipo = new CorrecaoMalhas.Tipo { nome = "calçadas", serve = Serve, corrigir = Corrigir };

        static bool Serve(MeshFilter mf)
        {
            var n = mf.gameObject.name;
            foreach (var p in Prefixos) if (n.StartsWith(p, System.StringComparison.Ordinal)) return true;
            return false;
        }

        // ---------------------------------------------------------------- grade 2D (XZ) de itens com caixa
        sealed class Grade
        {
            public float x0, z0, lado; public int nx, nz; public int[] ini, lista;
            public Grade(List<Vector4> caixas, float ladoMin)   // caixa: (xmin, zmin, xmax, zmax)
            {
                float a = float.MaxValue, b = float.MaxValue, c = float.MinValue, d = float.MinValue;
                foreach (var k in caixas) { a = Mathf.Min(a, k.x); b = Mathf.Min(b, k.y); c = Mathf.Max(c, k.z); d = Mathf.Max(d, k.w); }
                if (caixas.Count == 0) { a = b = 0; c = d = 1; }
                x0 = a - 0.5f; z0 = b - 0.5f;
                lado = Mathf.Max(ladoMin, Mathf.Sqrt((c - a + 1f) * (d - b + 1f) / 250000f));
                nx = Mathf.Max(1, Mathf.CeilToInt((c - a + 1f) / lado)); nz = Mathf.Max(1, Mathf.CeilToInt((d - b + 1f) / lado));
                ini = new int[nx * nz + 1];
                for (int pass = 0; pass < 2; pass++)
                {
                    if (pass == 1) { for (int i = 1; i <= nx * nz; i++) ini[i] += ini[i - 1]; lista = new int[ini[nx * nz]]; }
                    var pos = pass == 1 ? (int[])ini.Clone() : null;
                    for (int j = 0; j < caixas.Count; j++)
                    {
                        var k = caixas[j];
                        int gx0 = Cx(k.x), gx1 = Cx(k.z), gz0 = Cz(k.y), gz1 = Cz(k.w);
                        for (int gz = gz0; gz <= gz1; gz++)
                            for (int gx = gx0; gx <= gx1; gx++)
                            {
                                int cel = gz * nx + gx;
                                if (pass == 0) ini[cel + 1]++; else lista[pos[cel]++] = j;
                            }
                    }
                }
            }
            public int Cx(float x) => Mathf.Clamp(Mathf.FloorToInt((x - x0) / lado), 0, nx - 1);
            public int Cz(float z) => Mathf.Clamp(Mathf.FloorToInt((z - z0) / lado), 0, nz - 1);
            public bool Dentro(float x, float z) => x >= x0 && z >= z0 && x < x0 + nx * lado && z < z0 + nz * lado;
        }

        static Mesh Corrigir(Mesh m)
        {
            if (m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight) || m.blendShapeCount > 0) return null;
            var b = new CorrecaoMalhas.Buffer(m);
            var V = b.V; int nv = b.nOrig; if (nv < 3) return null;
            int ns = b.tri.Length;

            // ---- submalha de parede: a que tem quase só triângulos verticais
            int sp = -1, melhor = 0;
            for (int s = 0; s < ns; s++)
            {
                if (b.topo[s] != MeshTopology.Triangles) continue;
                var t = b.tri[s]; int vert = 0, tot = t.Count / 3;
                for (int k = 0; k + 2 < t.Count; k += 3)
                {
                    var n = Vector3.Cross(V[t[k + 1]] - V[t[k]], V[t[k + 2]] - V[t[k]]); float L = n.magnitude;
                    if (L > 1e-9f && Mathf.Abs(n.y) < 0.3f * L) vert++;
                }
                if (vert > 0 && vert * 10 >= tot * 6 && vert > melhor) { sp = s; melhor = vert; }
            }
            // onde a saia vai: a submalha de parede; sem parede, a última submalha vazia (o espaço do material da guia, como em
            // Quadras_novas_lotes/Pracas_novas); sem nenhuma, a submalha do próprio topo
            int spSaia = sp;
            if (spSaia < 0) for (int s = ns - 1; s >= 1; s--) if (b.topo[s] == MeshTopology.Triangles && b.tri[s].Count == 0) { spSaia = s; break; }

            // ---- triângulos de topo (normal para cima) fora da submalha de parede
            var topoT = new List<int>(); var topoS = new List<int>();
            for (int s = 0; s < ns; s++)
            {
                if (s == sp || b.topo[s] != MeshTopology.Triangles) continue;
                var t = b.tri[s];
                for (int k = 0; k + 2 < t.Count; k += 3)
                {
                    var n = Vector3.Cross(V[t[k + 1]] - V[t[k]], V[t[k + 2]] - V[t[k]]); float L = n.magnitude;
                    if (L > 1e-8f && n.y > 0.5f * L) { topoT.Add(t[k]); topoT.Add(t[k + 1]); topoT.Add(t[k + 2]); topoS.Add(s); }
                }
            }
            int nt = topoS.Count; if (nt == 0) return null;

            // ---- grade do topo (altura do piso em qualquer ponto XZ)
            var cx = new List<Vector4>(nt);
            for (int j = 0; j < nt; j++)
            {
                Vector3 a = V[topoT[3 * j]], c1 = V[topoT[3 * j + 1]], c2 = V[topoT[3 * j + 2]];
                cx.Add(new Vector4(Mathf.Min(a.x, Mathf.Min(c1.x, c2.x)), Mathf.Min(a.z, Mathf.Min(c1.z, c2.z)), Mathf.Max(a.x, Mathf.Max(c1.x, c2.x)), Mathf.Max(a.z, Mathf.Max(c1.z, c2.z))));
            }
            var gt = new Grade(cx, 2f);
            float Altura(float x, float z)
            {
                float best = float.NegativeInfinity;
                if (!gt.Dentro(x, z)) return best;
                int cel = gt.Cz(z) * gt.nx + gt.Cx(x);
                for (int q = gt.ini[cel]; q < gt.ini[cel + 1]; q++)
                {
                    int j = gt.lista[q];
                    Vector3 a = V[topoT[3 * j]], c1 = V[topoT[3 * j + 1]], c2 = V[topoT[3 * j + 2]];
                    float v0x = c1.x - a.x, v0z = c1.z - a.z, v1x = c2.x - a.x, v1z = c2.z - a.z, d = v0x * v1z - v0z * v1x;
                    if (Mathf.Abs(d) < 1e-12f) continue;
                    float px = x - a.x, pz = z - a.z, u = (px * v1z - pz * v1x) / d, w = (v0x * pz - v0z * px) / d;
                    if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) continue;
                    float y = a.y + u * (c1.y - a.y) + w * (c2.y - a.y);
                    if (y > best) best = y;
                }
                return best;
            }

            // ---- 1. paredes viradas para dentro
            int viradas = 0, dup = 0;
            if (sp >= 0)
            {
                var w = b.tri[sp]; int nw = w.Count / 3; var vira = new bool[nw];
                for (int i = 0; i < nw; i++)
                {
                    Vector3 a = V[w[3 * i]], c1 = V[w[3 * i + 1]], c2 = V[w[3 * i + 2]];
                    var n = Vector3.Cross(c1 - a, c2 - a); float L = n.magnitude; if (L < 1e-9f) continue;
                    float hx = n.x, hz = n.z, Lh = Mathf.Sqrt(hx * hx + hz * hz); if (Lh < 0.7f * L) continue;
                    hx /= Lh; hz /= Lh;
                    float mx = (a.x + c1.x + c2.x) / 3f, mz = (a.z + c1.z + c2.z) / 3f;
                    float yf = Altura(mx + hx * Sonda, mz + hz * Sonda), yd = Altura(mx - hx * Sonda, mz - hz * Sonda);
                    if (yf > yd + 0.01f) { vira[i] = true; viradas++; }
                }
                if (viradas > 0)
                {
                    var uso = new byte[nv];   // 1 = só em triângulo que vira; 2 = em outro; 4 = já invertido no lugar
                    for (int s = 0; s < ns; s++)
                    {
                        var t = b.tri[s];
                        for (int k = 0; k < t.Count; k++) { int i = t[k]; if (i >= nv) continue; uso[i] |= (byte)(s == sp && k / 3 < nw && vira[k / 3] ? 1 : 2); }
                    }
                    var copia = new Dictionary<int, int>();
                    for (int i = 0; i < nw; i++)
                    {
                        if (!vira[i]) continue;
                        for (int q = 0; q < 3; q++)
                        {
                            int vi = w[3 * i + q];
                            if (uso[vi] == 1) { Inverter(b, vi); uso[vi] = 4; }
                            else if ((uso[vi] & 2) != 0)
                            {
                                if (!copia.TryGetValue(vi, out int ni)) { ni = b.Copiar(vi); Inverter(b, ni); copia[vi] = ni; dup++; }
                                w[3 * i + q] = ni;
                            }
                        }
                        int tmp = w[3 * i + 1]; w[3 * i + 1] = w[3 * i + 2]; w[3 * i + 2] = tmp;
                    }
                }
            }

            // ---- segmentos de parede (XZ) para saber se a borda já tem parede
            var segA = new List<Vector4>(); var segY = new List<float>();
            if (sp >= 0)
            {
                var w = b.tri[sp];
                for (int k = 0; k + 2 < w.Count; k += 3)
                {
                    Vector3 p0 = V[w[k]], p1 = V[w[k + 1]], p2 = V[w[k + 2]];
                    var n = Vector3.Cross(p1 - p0, p2 - p0); float L = n.magnitude; if (L < 1e-9f || Mathf.Abs(n.y) > 0.3f * L) continue;
                    float d01 = Sq(p0, p1), d12 = Sq(p1, p2), d20 = Sq(p2, p0);
                    Vector3 a, c; if (d01 >= d12 && d01 >= d20) { a = p0; c = p1; } else if (d12 >= d20) { a = p1; c = p2; } else { a = p2; c = p0; }
                    segA.Add(new Vector4(a.x, a.z, c.x, c.z)); segY.Add(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)));
                }
            }
            Grade gs = null;
            if (segA.Count > 0)
            {
                var cs = new List<Vector4>(segA.Count);
                foreach (var s in segA) cs.Add(new Vector4(Mathf.Min(s.x, s.z) - TolParede, Mathf.Min(s.y, s.w) - TolParede, Mathf.Max(s.x, s.z) + TolParede, Mathf.Max(s.y, s.w) + TolParede));
                gs = new Grade(cs, 1f);
            }
            float TopoParede(float x, float z)
            {
                float best = float.NegativeInfinity;
                if (gs == null || !gs.Dentro(x, z)) return best;
                int cel = gs.Cz(z) * gs.nx + gs.Cx(x);
                for (int q = gs.ini[cel]; q < gs.ini[cel + 1]; q++)
                {
                    int j = gs.lista[q]; var s = segA[j];
                    float ax = s.z - s.x, az = s.w - s.y, L2 = ax * ax + az * az;
                    float t = L2 < 1e-12f ? 0f : Mathf.Clamp01(((x - s.x) * ax + (z - s.y) * az) / L2);
                    float dx = x - (s.x + ax * t), dz = z - (s.y + az * t);
                    if (dx * dx + dz * dz < TolParede * TolParede && segY[j] > best) best = segY[j];
                }
                return best;
            }

            // ---- 2. bordas abertas do topo -> saia
            var rep = new int[nv]; for (int i = 0; i < nv; i++) rep[i] = -1;
            var solda = new Dictionary<Vector3Int, int>();
            int Rep(int i)
            {
                if (rep[i] >= 0) return rep[i];
                var p = V[i]; var k = new Vector3Int(Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f), Mathf.RoundToInt(p.z * 1000f));
                if (!solda.TryGetValue(k, out int r)) { r = i; solda[k] = i; }
                rep[i] = r; return r;
            }
            var arestas = new Dictionary<ulong, int>(nt * 3);
            for (int j = 0; j < nt; j++)
                for (int e = 0; e < 3; e++)
                {
                    int ra = Rep(topoT[3 * j + e]), rb = Rep(topoT[3 * j + (e + 1) % 3]);
                    if (ra == rb) continue;
                    ulong key = ra < rb ? ((ulong)(uint)ra << 32) | (uint)rb : ((ulong)(uint)rb << 32) | (uint)ra;
                    if (arestas.ContainsKey(key)) arestas[key] = -1; else arestas[key] = 3 * j + e;
                }
            // passo do UV do topo por submalha (saia sem submalha de parede)
            var passo = new Dictionary<int, float>();
            float Passo(int s)
            {
                if (passo.TryGetValue(s, out float k)) return k;
                k = 1f;
                if (b.U[0] != null)
                    for (int j = 0; j < nt; j++)
                    {
                        if (topoS[j] != s) continue;
                        int i0 = topoT[3 * j], i1 = topoT[3 * j + 1]; float dxz = new Vector2(V[i1].x - V[i0].x, V[i1].z - V[i0].z).magnitude;
                        if (dxz < 0.2f) continue;
                        var u0 = b.U[0][i0]; var u1 = b.U[0][i1]; k = new Vector2(u1.x - u0.x, u1.y - u0.y).magnitude / dxz; break;
                    }
                passo[s] = k; return k;
            }
            int saias = 0;
            foreach (var kv in arestas)
            {
                if (kv.Value < 0) continue;
                int j = kv.Value / 3, e = kv.Value % 3;
                int ia = topoT[3 * j + e], ib = topoT[3 * j + (e + 1) % 3], ic = topoT[3 * j + (e + 2) % 3];
                Vector3 A = V[ia], B = V[ib], Cc = V[ic];
                float ex = B.x - A.x, ez = B.z - A.z, L = Mathf.Sqrt(ex * ex + ez * ez); if (L < 0.001f) continue;
                ex /= L; ez /= L;
                float ox = ez, oz = -ex, mx = (A.x + B.x) * 0.5f, mz = (A.z + B.z) * 0.5f;
                if ((Cc.x - mx) * ox + (Cc.z - mz) * oz > 0f) { ox = -ox; oz = -oz; }
                float ye = Mathf.Max(A.y, B.y);
                float tp = TopoParede(mx, mz); if (tp >= ye - TolParede) continue;                 // já tem parede
                float yo = Altura(mx + ox * Sonda, mz + oz * Sonda); if (yo >= ye - TolAltura) continue;   // piso da mesma altura do lado de fora
                float fa = A.y - Saia, fb = B.y - Saia;
                if (!float.IsNegativeInfinity(yo)) { fa = Mathf.Max(fa, yo - 0.03f); fb = Mathf.Max(fb, yo - 0.03f); }
                if (!float.IsNegativeInfinity(tp)) { fa = Mathf.Max(fa, tp - 0.01f); fb = Mathf.Max(fb, tp - 0.01f); }   // parede baixa: só o que falta
                fa = Mathf.Min(fa, A.y - 0.005f); fb = Mathf.Min(fb, B.y - 0.005f);
                int s = spSaia >= 0 ? spSaia : topoS[j];
                var nrm = new Vector3(ox, 0f, oz); var tan = new Vector4(oz, 0f, -ox, 1f);   // tangente como a das paredes: (n.z, 0, −n.x, 1)
                int i0 = b.Novo(A, nrm, tan, ia), i1 = b.Novo(B, nrm, tan, ib), i2 = b.Novo(new Vector3(B.x, fb, B.z), nrm, tan, ib), i3 = b.Novo(new Vector3(A.x, fa, A.z), nrm, tan, ia);
                float k = (s == sp || (sp < 0 && s == spSaia)) ? 1f : Passo(s);   // paredes: u = x + z, v = y (medido na Calcadas_t18)
                b.Uv0(i0, new Vector2((A.x + A.z) * k, A.y * k)); b.Uv0(i1, new Vector2((B.x + B.z) * k, B.y * k));
                b.Uv0(i2, new Vector2((B.x + B.z) * k, fb * k)); b.Uv0(i3, new Vector2((A.x + A.z) * k, fa * k));
                for (int c = 1; c < 8; c++) if (b.U[c] != null) { b.U[c][i0] = b.U[c][i1] = b.U[c][i2] = b.U[c][i3] = Vector4.zero; }
                var t = b.tri[s];
                var nn = Vector3.Cross(V[i0] - V[i1], V[i3] - V[i1]);
                if (nn.x * ox + nn.z * oz >= 0f) { t.Add(i1); t.Add(i0); t.Add(i3); t.Add(i1); t.Add(i3); t.Add(i2); }
                else { t.Add(i1); t.Add(i3); t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i3); }
                saias++;
            }
            if (viradas == 0 && saias == 0) return null;
            Viradas += viradas; Saias += saias; Duplicados += dup;
            return b.Montar(m.name + "_corrigida");
        }

        static float Sq(Vector3 a, Vector3 c) { float dx = a.x - c.x, dz = a.z - c.z; return dx * dx + dz * dz; }

        /// <summary>Normal invertida e tangente coerente com ela (como as paredes da malha: t = (n.z, 0, −n.x)).</summary>
        static void Inverter(CorrecaoMalhas.Buffer b, int i)
        {
            b.N[i] = -b.N[i];
            if (b.temT) { var t = b.T[i]; b.T[i] = new Vector4(-t.x, -t.y, -t.z, t.w); }
        }
    }
}
