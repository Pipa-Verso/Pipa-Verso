using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 30/10/2026 (Eduardo: "As linhas precisam colidir: percebi que elas se cruzam e atravessam uma à outra. Quando a linha passar por
    /// baixo de outra, elas devem ficar engarranchadas uma na outra; se passar por cima de outra linha, corta, igual já é hoje."):
    /// linha nunca atravessa linha — jogador × NPC e NPC × NPC, todas as pipas de <see cref="Pipa.Todas"/>.
    ///
    /// Como funciona (um passo fixo, depois que todas as pipas andaram):
    /// 1. Caixa de cada linha no ar (9 pontos da mão até a pipa) e varredura em X (ordena pela borda esquerda e só compara caixas que se
    ///    tocam): com as pipas espalhadas pela cidade quase nenhum par passa daqui.
    /// 2. Par perto (&lt; RAIO_ACOMPANHA): menor distância trecho × trecho (8 × 8) e o LADO de uma em relação à outra pela normal comum
    ///    das duas linhas (n = trecho A × trecho B, contínua de um passo para o outro). Lado trocou ou as linhas encostaram = contato.
    /// 3. No contato: quem estava em cima (pelo lado e pela altura) e quem foi de encontro (velocidade do ponto de contato, ≈ fração da
    ///    linha × velocidade da pipa). Quem veio DE BAIXO para cima da outra ENROSCA; nos outros casos as linhas se empurram e ficam a
    ///    SEPARACAO uma da outra, cada uma do seu lado — a de cima continua por cima e o <see cref="CombateLinha"/> corta como sempre.
    /// 4. Enroscadas: o nó fica na mesma fração das duas linhas e elas se arrastam juntas (as pipas são puxadas para o nó se encontrar e
    ///    a velocidade no nó fica a mesma). DESENROSCA: recolhendo (F segurado, Z, ou o NPC recolhendo) por DESENROSCA_PUXANDO s
    ///    seguidos, ou sozinhas depois de DESENROSCA_SOZINHA s (o vento solta), ou se uma das duas sai do céu (cortada, guardada,
    ///    presa no poste). Ao soltar, quem estava por baixo fica por baixo e as duas se afastam; por ESPERA_REENROSCAR s elas não
    ///    enroscam de novo (só se empurram).
    /// Sem alocar memória por quadro (listas e pares reaproveitados). Classe estática (não é MonoBehaviour).
    /// </summary>
    public static class ColisaoLinhas
    {
        /// <summary>Pontos por linha (8 trechos), mais densos não mudam o resultado e custam 4× mais.</summary>
        const int PONTOS = 9;
        /// <summary>Folga (m) da caixa de cada linha na varredura.</summary>
        const float FOLGA_CAIXA = 0.6f;
        /// <summary>Par mais perto que isto (m) tem o lado acompanhado passo a passo.</summary>
        const float RAIO_ACOMPANHA = 1.5f;
        /// <summary>Distância (m) que as linhas guardam uma da outra no contato (não se atravessam).</summary>
        public const float SEPARACAO = 0.08f;
        /// <summary>Velocidade (m/s) mínima do ponto de contato para alguém "ir de encontro" à outra linha.</summary>
        const float VEL_ENCONTRO = 0.35f;
        /// <summary>|n.y| mínimo para haver "em cima/embaixo" (normal comum bem inclinada); abaixo disto o contato é de lado.</summary>
        const float VERTICAL_MIN = 0.3f;
        /// <summary>Recolhendo/puxando por este tempo (s) as linhas enroscadas se soltam.</summary>
        public const float DESENROSCA_PUXANDO = 2f;
        /// <summary>Enroscadas há este tempo (s) sem ninguém puxar: o vento solta.</summary>
        public const float DESENROSCA_SOZINHA = 25f;
        /// <summary>Depois de soltar, por este tempo (s) o par só se empurra (não enrosca de novo na hora).</summary>
        const float ESPERA_REENROSCAR = 3f;
        /// <summary>Empurrão máximo (m) numa pipa por passo e arrasto máximo (m/s).</summary>
        const float EMPURRAO_MAX = 1.5f, ARRASTO_MAX = 4f;
        /// <summary>Fração mínima usada para converter o movimento do ponto de contato em movimento da pipa (perto da mão a pipa
        /// teria que andar demais).</summary>
        const float FRACAO_MIN = 0.2f;
        /// <summary>Contato a menos disto (fração) da mão ou da pipa não conta (mãos lado a lado, linha encostando na pipa).</summary>
        const float PONTA = 0.04f;

        /// <summary>Duas linhas enroscaram (a primeira é a de Id menor).</summary>
        public static event System.Action<Pipa, Pipa> AoEnroscar;
        /// <summary>Duas linhas se soltaram.</summary>
        public static event System.Action<Pipa, Pipa> AoDesenroscar;
        /// <summary>Passos feitos (o teste sabe se o Jogo já rodou neste quadro).</summary>
        public static int Passos => passo;
        /// <summary>Contadores para os testes/medição.</summary>
        public static int TotalEnroscos, TotalDesenroscos, TotalBloqueios;

        sealed class Linha
        {
            public Pipa p;
            public readonly Vector3[] pts = new Vector3[PONTOS];
            public int n;
            public Vector3 min, max;
        }

        sealed class Par
        {
            public Pipa a, b;          // a = a de Id menor
            public int lado;           // sinal de (ponto de a − ponto de b)·n antes do contato
            public Vector3 n;          // normal comum (contínua)
            public bool enroscado;
            public float fa, fb;       // onde fica o nó em cada linha (0 = mão, 1 = pipa)
            public float t, puxando, espera;
            public int visto;
            public Pipa deBaixo;       // quem veio por baixo e enroscou
        }

        static readonly List<Linha> linhas = new List<Linha>();
        static int nLinhas;
        static int[] ordem = new int[64];
        static readonly Dictionary<long, Par> pares = new Dictionary<long, Par>();
        static readonly Stack<Par> sobra = new Stack<Par>();
        static readonly List<long> remover = new List<long>();
        static int passo;

        static long Chave(Pipa a, Pipa b)
        {
            int x = Mathf.Min(a.Id, b.Id), y = Mathf.Max(a.Id, b.Id);
            return ((long)x << 32) | (uint)y;
        }

        /// <summary>As duas linhas estão enroscadas agora (o <see cref="CombateLinha"/> não corta par enroscado).</summary>
        public static bool Enroscadas(Pipa a, Pipa b)
        {
            if (a == null || b == null || a == b) return false;
            return pares.TryGetValue(Chave(a, b), out var par) && par.enroscado;
        }

        /// <summary>A linha desta pipa está enroscada em alguma outra agora (HUD).</summary>
        public static bool EstaEnroscada(Pipa p)
        {
            if (p == null || pares.Count == 0) return false;
            foreach (var kv in pares) if (kv.Value.enroscado && (kv.Value.a == p || kv.Value.b == p)) return true;
            return false;
        }

        /// <summary>Quantos pares estão enroscados agora.</summary>
        public static int ParesEnroscados
        {
            get { int n = 0; foreach (var kv in pares) if (kv.Value.enroscado) n++; return n; }
        }

        /// <summary>Um passo fixo: chamar uma vez por passo, depois de todas as pipas andarem (Jogo.PassoFixo).</summary>
        public static void Passo(float dt)
        {
            passo++;
            Pipa.LimparDestruidas();
            Coletar();
            Ordenar();
            for (int i = 0; i < nLinhas; i++)
            {
                var A = linhas[ordem[i]];
                for (int j = i + 1; j < nLinhas; j++)
                {
                    var B = linhas[ordem[j]];
                    if (B.min.x > A.max.x) break;   // ordenadas pela borda esquerda: daqui em diante nenhuma toca A
                    if (B.min.y > A.max.y || B.max.y < A.min.y || B.min.z > A.max.z || B.max.z < A.min.z) continue;
                    Perto(A, B);
                }
            }
            remover.Clear();
            foreach (var kv in pares)
            {
                var par = kv.Value;
                if (par.espera > 0f) par.espera -= dt;
                if (par.enroscado) { if (!PassoEnroscado(par, dt)) remover.Add(kv.Key); }
                else if (par.visto != passo) remover.Add(kv.Key);
            }
            for (int i = 0; i < remover.Count; i++)
            {
                var par = pares[remover[i]];
                pares.Remove(remover[i]);
                par.a = par.b = par.deBaixo = null;
                sobra.Push(par);
            }
        }

        /// <summary>Linhas no ar agora (pontos de agora: o empurrão de um passo já vale no seguinte) e a caixa de cada uma.</summary>
        static void Coletar()
        {
            var todas = Pipa.Todas;
            nLinhas = 0;
            for (int i = 0; i < todas.Count; i++)
            {
                var p = todas[i];
                if (!p.Active) continue;
                if (nLinhas == linhas.Count) linhas.Add(new Linha());
                var L = linhas[nLinhas];
                L.p = p;
                L.n = p.PontosLinhaAgora(L.pts);
                if (L.n < 2) continue;
                Vector3 mn = L.pts[0], mx = L.pts[0];
                for (int k = 1; k < L.n; k++) { mn = Vector3.Min(mn, L.pts[k]); mx = Vector3.Max(mx, L.pts[k]); }
                var f = new Vector3(FOLGA_CAIXA, FOLGA_CAIXA, FOLGA_CAIXA);
                L.min = mn - f; L.max = mx + f;
                nLinhas++;
            }
        }

        /// <summary>Ordem pela borda esquerda (X) das caixas (inserção: poucas linhas, sem alocar).</summary>
        static void Ordenar()
        {
            if (ordem.Length < nLinhas) ordem = new int[Mathf.NextPowerOfTwo(nLinhas)];
            for (int i = 0; i < nLinhas; i++)
            {
                int v = ordem[i] = i;
                float x = linhas[v].min.x;
                int j = i - 1;
                while (j >= 0 && linhas[ordem[j]].min.x > x) { ordem[j + 1] = ordem[j]; j--; }
                ordem[j + 1] = v;
            }
        }

        static void Perto(Linha A, Linha B)
        {
            if (A.p.Id > B.p.Id) { var x = A; A = B; B = x; }
            long chave = Chave(A.p, B.p);
            pares.TryGetValue(chave, out var par);
            if (par != null && par.enroscado) return;   // o enroscado anda em PassoEnroscado
            float d = MenorDistancia(A.pts, A.n, B.pts, B.n, out var pa, out var pb, out float fa, out float fb, out var ua, out var ub);
            if (d > RAIO_ACOMPANHA) return;   // longe: o par (se havia) sai por não ter sido visto
            bool novo = par == null;
            if (novo)
            {
                par = sobra.Count > 0 ? sobra.Pop() : new Par();
                par.a = A.p; par.b = B.p; par.enroscado = false; par.lado = 0; par.n = Vector3.zero;
                par.espera = 0f; par.t = 0f; par.puxando = 0f; par.deBaixo = null;
                pares.Add(chave, par);
            }
            par.visto = passo;

            // normal comum das duas linhas, contínua de um passo para o outro (para o lado não "virar" sozinho)
            var n = Vector3.Cross(ua, ub);
            if (n.sqrMagnitude < 0.01f) n = par.n.sqrMagnitude > 0.5f ? par.n : pa - pb;   // quase paralelas
            if (n.sqrMagnitude < 1e-8f) n = Vector3.up;
            n.Normalize();
            if (par.n.sqrMagnitude > 0.5f) { if (Vector3.Dot(n, par.n) < 0f) n = -n; }
            else if (n.y < 0f) n = -n;
            par.n = n;

            float s = Vector3.Dot(pa - pb, n);
            int ladoAgora = s >= 0f ? 1 : -1;
            if (par.lado == 0)
            {
                par.lado = ladoAgora;
                if (Mathf.Abs(s) >= SEPARACAO) return;
            }
            bool ponta = fa < PONTA || fb < PONTA || fa > 1f - PONTA || fb > 1f - PONTA;
            bool cruzou = ladoAgora != par.lado && !ponta;
            bool encostou = Mathf.Abs(s) < SEPARACAO && d < SEPARACAO * 2f && !ponta;
            if (!cruzou && !encostou) { par.lado = ladoAgora; return; }

            // contato: quem estava em cima e quem foi de encontro
            Pipa cima = null, baixo = null;
            if (Mathf.Abs(n.y) >= VERTICAL_MIN)
            {
                bool aCima = par.lado * n.y > 0f;
                cima = aCima ? A.p : B.p;
                baixo = aCima ? B.p : A.p;
            }
            var deAparaB = n * -par.lado;   // de A para B, ao longo da normal
            float vaiA = Vector3.Dot(A.p.velocity * fa, deAparaB);
            float vaiB = Vector3.Dot(B.p.velocity * fb, -deAparaB);
            Pipa foi = Mathf.Max(vaiA, vaiB) < VEL_ENCONTRO ? null : vaiA >= vaiB ? A.p : B.p;
            if (cima != null && foi != null && foi == baixo && par.espera <= 0f)
            {
                Enroscar(par, fa, fb, baixo);
                return;
            }
            Separar(par, A.p, B.p, n, s, fa, fb);
        }

        /// <summary>Peso de cada pipa no empurrão: pipa caída (no telhado) não se mexe.</summary>
        static float Movel(Pipa p) => p.state == EstadoPipa.Voando || p.state == EstadoPipa.Recolhendo ? 1f : 0f;

        /// <summary>Cada linha volta para o seu lado, a SEPARACAO uma da outra (metade do caminho para cada, pela fração do contato).</summary>
        static void Separar(Par par, Pipa a, Pipa b, Vector3 n, float s, float fa, float fb)
        {
            float wa = Movel(a), wb = Movel(b), soma = wa + wb;
            if (soma <= 0f) return;
            wa /= soma; wb /= soma;
            float falta = par.lado * SEPARACAO - s;   // quanto o ponto de A tem que andar (ao longo de n) em relação ao de B
            a.Empurrar(n * (falta * wa / Mathf.Max(fa, FRACAO_MIN)), EMPURRAO_MAX);
            b.Empurrar(n * (-falta * wb / Mathf.Max(fb, FRACAO_MIN)), EMPURRAO_MAX);
            TotalBloqueios++;
        }

        static void Enroscar(Par par, float fa, float fb, Pipa deBaixo)
        {
            par.enroscado = true;
            par.fa = Mathf.Clamp(fa, PONTA, 1f - PONTA);
            par.fb = Mathf.Clamp(fb, PONTA, 1f - PONTA);
            par.t = 0f; par.puxando = 0f; par.deBaixo = deBaixo;
            TotalEnroscos++;
            AoEnroscar?.Invoke(par.a, par.b);
        }

        /// <summary>Enroscadas: o nó junta as duas linhas e elas se arrastam juntas; false = o par acabou (uma saiu do céu).</summary>
        static bool PassoEnroscado(Par par, float dt)
        {
            var a = par.a; var b = par.b;
            if (a == null || b == null || a.Destruida || b.Destruida || !a.Active || !b.Active) { Soltar(par); return false; }
            par.visto = passo;
            par.t += dt;
            bool puxa = a.state == EstadoPipa.Recolhendo || b.state == EstadoPipa.Recolhendo || a.lineRate < -1f || b.lineRate < -1f;
            par.puxando = puxa ? par.puxando + dt : Mathf.Max(0f, par.puxando - dt * 0.5f);
            if (par.puxando >= DESENROSCA_PUXANDO || par.t >= DESENROSCA_SOZINHA) { Soltar(par); return true; }

            float wa = Movel(a), wb = Movel(b), soma = wa + wb;
            if (soma <= 0f) return true;
            wa /= soma; wb /= soma;
            var PA = a.PontoNaLinhaAgora(par.fa);
            var PB = b.PontoNaLinhaAgora(par.fb);
            var e = PA - PB;
            float k = 1f - Mathf.Exp(-12f * dt);
            a.Empurrar(e * (-k * wa / Mathf.Max(par.fa, FRACAO_MIN)), EMPURRAO_MAX);
            b.Empurrar(e * (k * wb / Mathf.Max(par.fb, FRACAO_MIN)), EMPURRAO_MAX);
            // arrastam juntas: a velocidade no nó fica a mesma nas duas
            var dv = b.velocity * par.fb - a.velocity * par.fa;
            float k2 = 1f - Mathf.Exp(-6f * dt);
            a.Arrastar(dv * (k2 * wa / Mathf.Max(par.fa, 0.3f)), ARRASTO_MAX);
            b.Arrastar(dv * (-k2 * wb / Mathf.Max(par.fb, 0.3f)), ARRASTO_MAX);
            return true;
        }

        /// <summary>Desenrosca: quem veio por baixo fica por baixo e as duas se afastam (Separar no passo seguinte).</summary>
        static void Soltar(Par par)
        {
            if (!par.enroscado) return;
            par.enroscado = false;
            par.espera = ESPERA_REENROSCAR;
            par.puxando = 0f;
            if (par.n.sqrMagnitude > 0.5f && par.deBaixo != null)
            {
                bool aEmbaixo = par.deBaixo == par.a;
                par.lado = (par.n.y >= 0f) == aEmbaixo ? -1 : 1;
            }
            TotalDesenroscos++;
            AoDesenroscar?.Invoke(par.a, par.b);
        }

        /// <summary>Menor distância entre duas linhas (pontos), os pontos mais perto, onde (0 = mão, 1 = pipa) e a direção dos trechos.</summary>
        static float MenorDistancia(Vector3[] a, int na, Vector3[] b, int nb, out Vector3 pa, out Vector3 pb, out float fa, out float fb, out Vector3 ua, out Vector3 ub)
        {
            float melhor = float.PositiveInfinity;
            pa = a[0]; pb = b[0]; fa = fb = 0.5f; ua = Vector3.forward; ub = Vector3.right;
            for (int i = 0; i + 1 < na; i++)
            {
                // caixa do trecho de A contra a linha B inteira não ajuda muito com 8 trechos; vai direto
                for (int j = 0; j + 1 < nb; j++)
                {
                    float d = DistanciaSegmentos(a[i], a[i + 1], b[j], b[j + 1], out float s, out float t);
                    if (d < melhor)
                    {
                        melhor = d;
                        pa = a[i] + (a[i + 1] - a[i]) * s;
                        pb = b[j] + (b[j + 1] - b[j]) * t;
                        fa = (i + s) / Mathf.Max(1, na - 1);
                        fb = (j + t) / Mathf.Max(1, nb - 1);
                        ua = a[i + 1] - a[i]; ub = b[j + 1] - b[j];
                    }
                }
            }
            if (ua.sqrMagnitude > 1e-10f) ua.Normalize();
            if (ub.sqrMagnitude > 1e-10f) ub.Normalize();
            return melhor;
        }

        /// <summary>Menor distância entre as linhas de duas pipas agora (testes): pontos mais perto em cada uma.</summary>
        public static float DistanciaEntre(Pipa a, Pipa b, out Vector3 pa, out Vector3 pb)
        {
            pa = pb = Vector3.zero;
            if (a == null || b == null || !a.Active || !b.Active) return float.PositiveInfinity;
            int na = a.PontosLinhaAgora(bufA), nb = b.PontosLinhaAgora(bufB);
            if (na < 2 || nb < 2) return float.PositiveInfinity;
            return MenorDistancia(bufA, na, bufB, nb, out pa, out pb, out _, out _, out _, out _);
        }
        static readonly Vector3[] bufA = new Vector3[PONTOS], bufB = new Vector3[PONTOS];

        /// <summary>Distância entre os segmentos p0–pe e q0–qe; s e t = onde (0..1) em cada um (mesma conta do CombateLinha).</summary>
        public static float DistanciaSegmentos(Vector3 p0, Vector3 pe, Vector3 q0, Vector3 qe, out float sOut, out float tOut)
        {
            var u = pe - p0;
            var v = qe - q0;
            var w = p0 - q0;
            float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v), d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
            float D = a * c - b * b;
            float s = D < 1e-8f ? 0f : Mathf.Clamp01((b * e - c * d) / D);
            float t = c > 1e-8f ? Mathf.Clamp01((b * s + e) / c) : 0f;
            s = a > 1e-8f ? Mathf.Clamp01((b * t - d) / a) : 0f;
            sOut = s; tOut = t;
            return Vector3.Distance(p0 + u * s, q0 + v * t);
        }
    }
}
