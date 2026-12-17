using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Ajuste da capa gravada ao corpo VESTIDO num quadro (20/10/2026; só matemática, roda fora da thread principal).
    /// Porte de tools/barbearia/blender/empurrao_malha.py (empurrar_liso2), medido no Blender com o avatar atual (+ Resolver, 21/10):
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
            corpo = new Grade(V, T, CEL, Grade.Reuso(0));
        }

        /// <summary>Posições ajustadas do pano (ou da gola) neste quadro. 'pescoco' = base do pescoço no referencial da capa.</summary>
        public Vector3[] Liso(Vector3[] P0, int[] tri, int[] E, float folga, bool cutucar, int voltas, int aneis, float lam, Vector3 pescoco,
                             Vector3[] golaPronta = null, int[] triGola = null)
        {
            perto = null;
            int n = P0.Length, nE = E.Length / 2;
            float sinal = 1f; Grade gPano = null;
            if (cutucar)
            {
                // normal do pano para FORA: no peito (à frente e abaixo do pescoço) aponta para longe do corpo
                gPano = new Grade(P0, tri, 0.05f, Grade.Reuso(1));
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
            if (cutucar) Resolver(Q, tri, E, sinal, folga, golaPronta, triGola);
            return Q;
        }

        /// <summary>
        /// 21/10/2026 (3ª, Eduardo: "a toalha fica saindo do avatar"): conferência final do pano, medida nos 120 quadros com o avatar
        /// dele. Sobravam vértices entre as coxas (onde as pernas da malha se encostam, o empurrão pela normal só trocava de coxa),
        /// arestas do pano com o joelho passando entre os vértices e, no fim do laço, uma aresta do pano atravessando a gola.
        /// Aqui: vértice ainda DENTRO do corpo sobe pela normal do PANO (para fora) até sair com a folga; aresta que cruza o corpo
        /// ou a gola sobe a altura do que a atravessa + folga; o empurrão é espalhado em tenda por 4 anéis (sem bico). Repete até
        /// não sobrar nada (no máximo 10 vezes).
        /// </summary>
        void Resolver(Vector3[] Q, int[] tri, int[] E, float sinal, float folga, Vector3[] GP, int[] GT)
        {
            int n = Q.Length, nE = E.Length / 2;
            Grade gG = GP != null && GT != null && GT.Length >= 3 ? new Grade(GP, GT, CEL, Grade.Reuso(2)) : null;
            // lado da gola em que o pano fica (o da maioria dos vértices do pano perto dela)
            float ladoGola = 1f;
            if (gG != null)
            {
                float soma = 0f;
                for (int i = 0; i < n; i++)
                    if (gG.Mais_perto(Q[i], 0.02f, out var c, out var nn, out _)) soma += Vector3.Dot(Q[i] - c, nn) >= 0f ? 1f : -1f;
                ladoGola = soma >= 0f ? 1f : -1f;
            }
            var N = new Vector3[n]; var ex = new Vector3[n]; var prox = new Vector3[n];
            for (int volta = 0; volta < 10; volta++)
            {
                Normais(Q, tri, N, sinal);
                System.Array.Clear(ex, 0, n);
                bool algum = false;
                for (int i = 0; i < n; i++)
                {
                    if (!corpo.Mais_perto(Q[i], ALCANCE_PONTA, out var c, out _, out _)) continue;
                    if (!Dentro(Q[i], c)) continue;
                    for (float t = 0.001f; t <= 0.08f; t += 0.001f)
                    {
                        var p = Q[i] + N[i] * t;
                        if (corpo.Mais_perto(p, ALCANCE_PONTA, out var c2, out _, out _) && ((p - c2).sqrMagnitude < folga * folga || Dentro(p, c2))) continue;
                        Maior(ref ex[i], N[i] * t); algum = true; break;
                    }
                }
                for (int e = 0; e < nE; e++)
                {
                    int a = E[2 * e], b = E[2 * e + 1];
                    Vector3 A = Q[a], B = Q[b];
                    if (corpo.Cruza(A, B, out var t0, out var t1, out var t2))
                    {
                        var nm = N[a] + N[b]; float m = nm.magnitude;
                        if (m > 1e-6f)
                        {
                            nm /= m;
                            float prof = Mathf.Max(Mathf.Max(Altura(t0, A, B, nm), Altura(t1, A, B, nm)), Altura(t2, A, B, nm)) + folga;
                            if (prof > 0f) { Maior(ref ex[a], nm * prof); Maior(ref ex[b], nm * prof); algum = true; }
                        }
                    }
                    if (gG != null && gG.Cruza(A, B, out t0, out t1, out t2))
                    {
                        var nm = Vector3.Cross(t1 - t0, t2 - t0); float m = nm.magnitude;
                        if (m > 1e-9f)
                        {
                            nm *= ladoGola / m;
                            float prof = Mathf.Max(Mathf.Max(Altura(t0, A, B, nm), Altura(t1, A, B, nm)), Altura(t2, A, B, nm)) + 0.002f;
                            if (prof > 0f) { Maior(ref ex[a], nm * prof); Maior(ref ex[b], nm * prof); algum = true; }
                        }
                    }
                }
                if (!algum) break;
                // tenda: o vizinho a r anéis leva (1 - r/5) do empurrão
                const int R = 4;
                for (int r = 1; r <= R; r++)
                {
                    float f = (R + 1f - r) / (R + 2f - r);
                    System.Array.Copy(ex, prox, n);
                    for (int e = 0; e < nE; e++)
                    {
                        int a = E[2 * e], b = E[2 * e + 1];
                        var ca = ex[b] * f; if (ca.sqrMagnitude > prox[a].sqrMagnitude) prox[a] = ca;
                        var cb = ex[a] * f; if (cb.sqrMagnitude > prox[b].sqrMagnitude) prox[b] = cb;
                    }
                    System.Array.Copy(prox, ex, n);
                }
                for (int i = 0; i < n; i++) Q[i] += ex[i];
            }
        }

        static void Maior(ref Vector3 atual, Vector3 novo) { if (novo.sqrMagnitude > atual.sqrMagnitude) atual = novo; }

        /// <summary>Quanto o ponto v fica acima do segmento AB na direção nm (o maior dos dois extremos).</summary>
        static float Altura(Vector3 v, Vector3 A, Vector3 B, Vector3 nm) => Mathf.Max(Vector3.Dot(v - A, nm), Vector3.Dot(v - B, nm));

        /// <summary>O ponto está do lado de dentro do corpo? (pseudonormal dos triângulos igualmente perto: dobras não enganam)</summary>
        bool Dentro(Vector3 p, Vector3 c)
        {
            var dp = p - c; float dist = dp.magnitude;
            if (dist < 1e-5f) return true;
            return Vector3.Dot(dp, corpo.NormalNoPonto(p, dist)) < 0f;
        }

        static void Normais(Vector3[] Q, int[] tri, Vector3[] N, float sinal)
        {
            System.Array.Clear(N, 0, N.Length);
            for (int f = 0; f < tri.Length; f += 3)
            {
                int a = tri[f], b = tri[f + 1], c = tri[f + 2];
                var cr = Vector3.Cross(Q[b] - Q[a], Q[c] - Q[a]);
                N[a] += cr; N[b] += cr; N[c] += cr;
            }
            for (int i = 0; i < N.Length; i++) { float m = N[i].magnitude; N[i] = m > 1e-12f ? N[i] * (sinal / m) : Vector3.zero; }
        }

        void Empurrar(Vector3[] P, float folga, bool[] so = null)
        {
            for (int i = 0; i < P.Length; i++)
            {
                if (so != null && !so[i]) continue;
                if (!corpo.Mais_perto(P[i], ALCANCE, out var c, out var nn, out _)) continue;
                var dp = P[i] - c;
                if (Vector3.Dot(dp, nn) >= folga) continue;
                // 21/10/2026 (Eduardo: afundamento/furo da capa perto do ombro): quando o ponto mais perto cai numa DOBRA ou borda
                // da malha (a alça da regata do corpo base tem a borda virada para dentro), a normal de um triângulo só diz "dentro"
                // para um ponto que está 4 cm FORA, e o pano era puxado 42 mm para dentro. Confirma com a soma das normais de todos
                // os triângulos igualmente perto (pseudonormal): fora de verdade = só afasta até a folga, pela direção do ponto.
                float dist = dp.magnitude;
                if (dist > 1e-5f)
                {
                    var pn = corpo.NormalNoPonto(P[i], dist);
                    if (Vector3.Dot(dp, pn) > 0f)
                    {
                        if (dist < folga) P[i] = c + dp * (folga / dist);
                        continue;
                    }
                }
                P[i] = c + nn * folga;
            }
        }

        List<int> perto;   // pontas do corpo a até 6 cm do pano (achadas no 1º cutucão; só elas são testadas depois)

        void Cutucar(Vector3[] Q, int[] tri, float sinal, float folga)
        {
            var g = new Grade(Q, tri, CEL, Grade.Reuso(3));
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

        /// <summary>
        /// Grade uniforme de triângulos para "ponto mais perto na malha" (normal = Cross(b-a, c-a), para fora).
        /// 21/10/2026: células numa grade DENSA (arrays) em vez de Dictionary de listas, e só as células da casca são
        /// visitadas. Mesmos candidatos na mesma ordem = resultado idêntico, bem mais rápido (a capa levava 15 s para ficar
        /// pronta e piscava enquanto isso).
        /// </summary>
        class Grade
        {
            readonly Vector3[] v; readonly int[] t; readonly float cel;
            readonly Vector3[] normal;
            readonly int gx0, gy0, gz0, nx, ny, nz, nt, nLista;
            readonly int[] inicio, lista;   // célula c: lista[inicio[c] .. inicio[c+1]) = triângulos, em ordem crescente
            int[] soma;                     // soma acumulada 3D das contagens: "há triângulo neste cubo de células?" em O(1)
            readonly Arrays arr;

            /// <summary>
            /// 21/10/2026 (3ª): os arrays da grade são reaproveitados por thread (uma grade nova a cada empurrão do pano gerava
            /// ~4 GB de lixo por ajuste e o coletor travava o jogo até 0,8 s). Mesmo conteúdo = mesmo resultado.
            /// </summary>
            public sealed class Arrays { public int[] caixa, inicio, lista, soma, fim, carimbo; public Vector3[] normal; }
            [System.ThreadStatic] static Arrays[] porThread;
            public static Arrays Reuso(int i)
            {
                if (porThread == null) porThread = new Arrays[4];
                return porThread[i] ?? (porThread[i] = new Arrays());
            }
            static int[] Pegar(ref int[] a, long n) { if (a == null || a.Length < n) a = new int[n]; return a; }

            public Grade(Vector3[] vertices, int[] tri, float tamanho, Arrays reuso)
            {
                v = vertices; t = tri; cel = tamanho; arr = reuso;
                nt = tri.Length / 3;
                if (arr.normal == null || arr.normal.Length < nt) arr.normal = new Vector3[nt];
                normal = arr.normal;
                var caixa = Pegar(ref arr.caixa, nt * 6);
                int mx0 = int.MaxValue, my0 = int.MaxValue, mz0 = int.MaxValue, mx1 = int.MinValue, my1 = int.MinValue, mz1 = int.MinValue;
                for (int f = 0; f < nt; f++)
                {
                    Vector3 a = v[t[3 * f]], b = v[t[3 * f + 1]], c = v[t[3 * f + 2]];
                    var cr = Vector3.Cross(b - a, c - a);
                    float mag = cr.magnitude;
                    if (mag < 1e-9f) { caixa[6 * f] = 1; caixa[6 * f + 3] = 0; normal[f] = Vector3.zero; continue; }   // degenerado (área zero): fica fora
                    normal[f] = cr / mag;                            // (Vector3.normalized zera abaixo de 1e-5: triângulos pequenos)
                    var mn = Vector3.Min(a, Vector3.Min(b, c)); var mx = Vector3.Max(a, Vector3.Max(b, c));
                    int x0 = Mathf.FloorToInt(mn.x / cel), y0 = Mathf.FloorToInt(mn.y / cel), z0 = Mathf.FloorToInt(mn.z / cel);
                    int x1 = Mathf.FloorToInt(mx.x / cel), y1 = Mathf.FloorToInt(mx.y / cel), z1 = Mathf.FloorToInt(mx.z / cel);
                    caixa[6 * f] = x0; caixa[6 * f + 1] = y0; caixa[6 * f + 2] = z0; caixa[6 * f + 3] = x1; caixa[6 * f + 4] = y1; caixa[6 * f + 5] = z1;
                    if (x0 < mx0) mx0 = x0; if (y0 < my0) my0 = y0; if (z0 < mz0) mz0 = z0;
                    if (x1 > mx1) mx1 = x1; if (y1 > my1) my1 = y1; if (z1 > mz1) mz1 = z1;
                }
                if (mx0 > mx1) { inicio = new int[1]; lista = new int[0]; nLista = 0; return; }
                gx0 = mx0; gy0 = my0; gz0 = mz0; nx = mx1 - mx0 + 1; ny = my1 - my0 + 1; nz = mz1 - mz0 + 1;
                long nc = (long)nx * ny * nz;
                if (nc > 32000000L) throw new System.InvalidOperationException("Capa: malha espalhada demais para a grade (" + nc + " células)");
                inicio = Pegar(ref arr.inicio, nc + 1); System.Array.Clear(inicio, 0, (int)nc + 1);
                int[] fim = null;
                for (int passo = 0; passo < 2; passo++)
                {
                    if (passo == 1)
                    {
                        MontarSoma();
                        int s = 0;
                        for (long k = 0; k <= nc; k++) { int q = inicio[k]; inicio[k] = s; s += q; }
                        lista = Pegar(ref arr.lista, s); nLista = s;
                        fim = Pegar(ref arr.fim, nc + 1); System.Array.Copy(inicio, fim, (int)nc + 1);
                    }
                    for (int f = 0; f < nt; f++)
                    {
                        int x0 = caixa[6 * f], x1 = caixa[6 * f + 3];
                        if (x0 > x1) continue;
                        int y0 = caixa[6 * f + 1], z0 = caixa[6 * f + 2], y1 = caixa[6 * f + 4], z1 = caixa[6 * f + 5];
                        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
                        {
                            int c = ((x - gx0) * ny + (y - gy0)) * nz + (z - gz0);
                            if (passo == 0) inicio[c]++; else lista[fim[c]++] = f;
                        }
                    }
                }
            }

            void MontarSoma()
            {
                int sy = nz + 1, sx = (ny + 1) * (nz + 1);
                soma = Pegar(ref arr.soma, (long)(nx + 1) * sx); System.Array.Clear(soma, 0, (nx + 1) * sx);
                for (int x = 0; x < nx; x++)
                    for (int y = 0; y < ny; y++)
                        for (int z = 0; z < nz; z++)
                        {
                            int c = (x * ny + y) * nz + z;
                            int i = (x + 1) * sx + (y + 1) * sy + (z + 1);
                            soma[i] = inicio[c] + soma[i - sx] + soma[i - sy] + soma[i - 1]
                                      - soma[i - sx - sy] - soma[i - sx - 1] - soma[i - sy - 1] + soma[i - sx - sy - 1];
                        }
            }

            /// <summary>Há algum triângulo nas células [x0..x1]x[y0..y1]x[z0..z1] (coordenadas absolutas)?</summary>
            bool TemAlgo(int x0, int y0, int z0, int x1, int y1, int z1)
            {
                x0 = System.Math.Max(x0 - gx0, 0); y0 = System.Math.Max(y0 - gy0, 0); z0 = System.Math.Max(z0 - gz0, 0);
                x1 = System.Math.Min(x1 - gx0, nx - 1); y1 = System.Math.Min(y1 - gy0, ny - 1); z1 = System.Math.Min(z1 - gz0, nz - 1);
                if (x0 > x1 || y0 > y1 || z0 > z1) return false;
                int sy = nz + 1, sx = (ny + 1) * (nz + 1);
                int a = x0 * sx, b = (x1 + 1) * sx, c = y0 * sy, d = (y1 + 1) * sy, e = z0, f = z1 + 1;
                return soma[b + d + f] - soma[a + d + f] - soma[b + c + f] - soma[b + d + e]
                       + soma[a + c + f] + soma[a + d + e] + soma[b + c + e] - soma[a + c + e] != 0;
            }

            int[] carimbo; int vez;
            void NovoCarimbo() { carimbo = Pegar(ref arr.carimbo, nt); System.Array.Clear(carimbo, 0, nt); vez = 0; }

            public bool Mais_perto(Vector3 p, float alcance, out Vector3 melhor, out Vector3 nn, out int face)
            {
                melhor = default; nn = default; face = -1;
                if (nLista == 0) return false;
                if (carimbo == null) NovoCarimbo();
                vez++;
                float d2 = alcance * alcance; int R = Mathf.CeilToInt(alcance / cel) + 1;   // o ponto pode estar em qualquer lugar da sua célula
                int cx = Mathf.FloorToInt(p.x / cel), cy = Mathf.FloorToInt(p.y / cel), cz = Mathf.FloorToInt(p.z / cel);
                // nenhum triângulo em todo o cubo que a busca visitaria: a resposta é "nada perto" (igual à busca completa)
                if (!TemAlgo(cx - R, cy - R, cz - R, cx + R, cy + R, cz + R)) return false;
                // cascas em volta da célula do ponto (mesma ordem x, y, z de antes); para quando a casca já está mais longe que o melhor
                for (int s = 0; s <= R; s++)
                {
                    if (s > 1) { float lim = (s - 1) * cel; if (lim * lim > d2) break; }
                    for (int x = cx - s; x <= cx + s; x++)
                    {
                        int ix = x - gx0; if (ix < 0 || ix >= nx) continue;
                        bool bx = x == cx - s || x == cx + s;
                        for (int y = cy - s; y <= cy + s; y++)
                        {
                            int iy = y - gy0; if (iy < 0 || iy >= ny) continue;
                            int dz = bx || y == cy - s || y == cy + s || s == 0 ? 1 : 2 * s;   // miolo em x e y: só as duas tampas em z
                            for (int z = cz - s; z <= cz + s; z += dz)
                            {
                                int iz = z - gz0; if (iz < 0 || iz >= nz) continue;
                                int c = (ix * ny + iy) * nz + iz;
                                int i0 = inicio[c], i1 = inicio[c + 1];
                                if (i0 == i1) continue;
                                // distância do ponto à caixa da célula
                                float ex = Mathf.Max(0f, Mathf.Max(x * cel - p.x, p.x - (x + 1) * cel));
                                float ey = Mathf.Max(0f, Mathf.Max(y * cel - p.y, p.y - (y + 1) * cel));
                                float ez = Mathf.Max(0f, Mathf.Max(z * cel - p.z, p.z - (z + 1) * cel));
                                if (ex * ex + ey * ey + ez * ez >= d2) continue;
                                for (int i = i0; i < i1; i++)
                                {
                                    int f = lista[i];
                                    if (carimbo[f] == vez) continue;
                                    carimbo[f] = vez;
                                    var q = PontoNoTriangulo(p, v[t[3 * f]], v[t[3 * f + 1]], v[t[3 * f + 2]]);
                                    float dd = (q - p).sqrMagnitude;
                                    if (dd < d2) { d2 = dd; melhor = q; face = f; }
                                }
                            }
                        }
                    }
                }
                if (face < 0) return false;
                nn = normal[face];
                return true;
            }

            /// <summary>
            /// Soma das normais dos triângulos cujo ponto mais perto de p está a até 'dist' + 0,5 mm (os que dividem a aresta ou o
            /// vértice mais perto): diz de que lado p está mesmo quando o ponto mais perto é uma dobra ou borda da malha.
            /// </summary>
            public Vector3 NormalNoPonto(Vector3 p, float dist)
            {
                var soma = Vector3.zero;
                if (nLista == 0) return soma;
                if (carimbo == null) NovoCarimbo();
                vez++;
                float lim = dist + 0.0005f, lim2 = lim * lim; int R = Mathf.CeilToInt(lim / cel);
                int cx = Mathf.FloorToInt(p.x / cel), cy = Mathf.FloorToInt(p.y / cel), cz = Mathf.FloorToInt(p.z / cel);
                for (int x = cx - R; x <= cx + R; x++)
                {
                    int ix = x - gx0; if (ix < 0 || ix >= nx) continue;
                    for (int y = cy - R; y <= cy + R; y++)
                    {
                        int iy = y - gy0; if (iy < 0 || iy >= ny) continue;
                        for (int z = cz - R; z <= cz + R; z++)
                        {
                            int iz = z - gz0; if (iz < 0 || iz >= nz) continue;
                            int c = (ix * ny + iy) * nz + iz;
                            for (int i = inicio[c]; i < inicio[c + 1]; i++)
                            {
                                int f = lista[i];
                                if (carimbo[f] == vez) continue;
                                carimbo[f] = vez;
                                var q = PontoNoTriangulo(p, v[t[3 * f]], v[t[3 * f + 1]], v[t[3 * f + 2]]);
                                if ((q - p).sqrMagnitude <= lim2) soma += normal[f];
                            }
                        }
                    }
                }
                return soma;
            }

            /// <summary>O segmento AB atravessa algum triângulo da malha? Devolve os 3 vértices do primeiro achado.</summary>
            public bool Cruza(Vector3 A, Vector3 B, out Vector3 t0, out Vector3 t1, out Vector3 t2)
            {
                t0 = t1 = t2 = default;
                if (nLista == 0) return false;
                var mn = Vector3.Min(A, B); var mx = Vector3.Max(A, B);
                int x0 = Mathf.FloorToInt(mn.x / cel), y0 = Mathf.FloorToInt(mn.y / cel), z0 = Mathf.FloorToInt(mn.z / cel);
                int x1 = Mathf.FloorToInt(mx.x / cel), y1 = Mathf.FloorToInt(mx.y / cel), z1 = Mathf.FloorToInt(mx.z / cel);
                if (!TemAlgo(x0, y0, z0, x1, y1, z1)) return false;
                if (carimbo == null) NovoCarimbo();
                vez++;
                for (int x = System.Math.Max(x0, gx0); x <= System.Math.Min(x1, gx0 + nx - 1); x++)
                    for (int y = System.Math.Max(y0, gy0); y <= System.Math.Min(y1, gy0 + ny - 1); y++)
                        for (int z = System.Math.Max(z0, gz0); z <= System.Math.Min(z1, gz0 + nz - 1); z++)
                        {
                            int c = ((x - gx0) * ny + (y - gy0)) * nz + (z - gz0);
                            for (int i = inicio[c]; i < inicio[c + 1]; i++)
                            {
                                int f = lista[i];
                                if (carimbo[f] == vez) continue;
                                carimbo[f] = vez;
                                Vector3 a = v[t[3 * f]], b = v[t[3 * f + 1]], d = v[t[3 * f + 2]];
                                if (SegmentoCorta(A, B, a, b, d)) { t0 = a; t1 = b; t2 = d; return true; }
                            }
                        }
                return false;
            }

            static bool SegmentoCorta(Vector3 A, Vector3 B, Vector3 p0, Vector3 p1, Vector3 p2)
            {
                var e1 = p1 - p0; var e2 = p2 - p0; var d = B - A; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h);
                if (det > -1e-14f && det < 1e-14f) return false;
                float inv = 1f / det; var s = A - p0; float u = Vector3.Dot(s, h) * inv; if (u < 0f || u > 1f) return false;
                var q = Vector3.Cross(s, e1); float w = Vector3.Dot(d, q) * inv; if (w < 0f || u + w > 1f) return false;
                float tt = Vector3.Dot(e2, q) * inv; return tt > 0f && tt < 1f;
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
