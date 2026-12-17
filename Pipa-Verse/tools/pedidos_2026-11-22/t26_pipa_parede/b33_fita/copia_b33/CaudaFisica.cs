using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 28/10/2026 (Eduardo: "Não quero que você tire essas coisas, fitas, biruta, rabiola, faça a física pra elas"): física das caudas das
    /// 49 pipas-modelo (<see cref="PipasModelos"/>). A cauda é a malha aprovada no Blender, com pele: cada fita, rabo, biruta, franja e a
    /// linha da rabiola é uma cadeia de ossos "cNN_KK" (KK = 0..n, o último é a ponta); laços, tiras e nós vão presos na cadeia mais perto
    /// (tools/historia/cap2/pipa/modelos_ref/cauda_ossos.py). Cada cadeia é uma corrente de pontos (Verlet, como a <see cref="Rabiola"/>):
    /// gravidade, arrasto puxando para o vento, comprimento fixo de cada trecho e o chão (deita em vez de atravessar). O osso 0 segue a
    /// pipa (ou o ponto da cadeia-mãe onde a cadeia está presa: franjas na boca da biruta). Os mesmos ossos existem em LOD0/1/2: todos
    /// recebem o mesmo resultado. Sem vento (<see cref="vento"/> nulo: dentro da loja, na mão) a cauda só cai e balança.
    /// </summary>
    public class CaudaFisica : MonoBehaviour
    {
        /// <summary>Vento do mundo (a pipa empinada passa o dela); nulo = parado.</summary>
        public Vento vento;
        /// <summary>23/11/2026 (T26): a pipa está caída/pousada no chão: a cauda não sobe com o vento (só cai e deita).</summary>
        public bool pousada;
        /// <summary>23/11/2026 (T26): raio de colisão da raiz das cadeias presas na pipa (o nó/fita na ponta): a pipa pousada fica pelo
        /// menos isso acima do chão.</summary>
        public float FolgaRaiz
        {
            get
            {
                Preparar(); float f = 0f;
                foreach (var ch in cadeias) if (ch.pai < 0 && ch.rcK != null && ch.rcK.Length > 1) f = Mathf.Max(f, Mathf.Max(ch.rcK[0], ch.rcK[1]) - 0.04f + 0.01f);
                return f;
            }
        }
        const float ARRASTO = 5f, AMORTECE = 0.985f, PASSO = 1f / 45f;
        static readonly Vector3 G = new Vector3(0f, -9.81f, 0f);

        class Cadeia
        {
            public int pai = -1, osPai;
            public readonly List<Transform[]> conjuntos = new List<Transform[]>();   // um por LOD
            public Vector3[] rest, restDir, p, prev; public Quaternion[] restRot; public float[] L;
            /// <summary>23/11/2026 (T26): último lugar livre de cada ponto (fora do cenário), normal da superfície em que o ponto encosta
            /// (zero = solto), rotação final de cada osso; perto = a caixa da cadeia toca o cenário (senão nada é procurado).</summary>
            public Vector3[] ok, cn; public Quaternion[] rw; public bool perto;
            /// <summary>23/11/2026 (T26): meia-espessura (m) da fita (na direção perpendicular a ela) e eixo da largura no espaço da pipa.</summary>
            public float esp; public Vector3 largK = Vector3.right;
            /// <summary>23/11/2026 (T26): raio de colisão de cada ponto (espessura da fita em volta daquele osso + 12 mm) e comprimento de
            /// repouso de cada trecho no mundo.</summary>
            public float[] rcK, comp;
            /// <summary>23/11/2026 (T26): meia-largura (m) da fita/rabo desta cadeia, medida na malha: a borda da fita, e não só o osso,
            /// fica fora do chão e da parede (a fita deitada de lado entrava 12 cm no chão).</summary>
            public float meia;
            /// <summary>25/11/2026 (T26 b33): pouso — pose que o resolvedor deixou (posição, último lugar livre, rotação), posição do
            /// passo anterior (para saber se parou), escala de cada osso, e o plano do apoio de cada trecho pousado (normal zero = sem chão).</summary>
            public Vector3[] pS33, okS33, pA33, sK33, nP33, pP33; public Quaternion[] rS33;
        }
        /// <summary>Por LOD (mesma ordem dos conjuntos de ossos): as malhas com pele dele. Só se mexe nos ossos do LOD desenhado.</summary>
        readonly List<SkinnedMeshRenderer[]> peles = new List<SkinnedMeshRenderer[]>();
        bool[] desenhado = new bool[0], antes = new bool[0];
        readonly List<Cadeia> cadeias = new List<Cadeia>();
        bool pronto, iniciado;

        // ------------------------------------------------------------ 25/11/2026 (T26 b33): POUSO GEOMÉTRICO da fita caída
        // Eduardo (T26): a fita da rabiola caída não pode entrar no cenário nem flutuar. Quatro rodadas com "uma esfera por osso"
        // (original, b19, b28, b31) falharam: um raio só vale para UMA orientação sobre UM plano. Aqui o contato do pouso é a PELE:
        // quando a cauda da pipa caída para, cada trecho é deitado e pousado pelos vértices DELE (os de maior peso naquele osso),
        // conferido contra o cenário, e a cadeia DORME (nenhuma consulta de física por quadro) até alguma coisa acordá-la.
        // Valores PROVISÓRIOS (tools/pedidos_2026-11-22/t26_pipa_parede/b33_fita/PROVA.txt, item 1):
        /// <summary>"Parou" = nenhum osso andou mais que VEL33 (m/s) por QUIETOS33 passos seguidos; sem isso, TETO33 s de pipa caída com a
        /// cauda a menos de VEL_TETO33 m/s, ou TETO_FIM33 s de qualquer jeito.</summary>
        const float VEL33 = 0.05f, TETO33 = 4f, TETO_FIM33 = 8f, VEL_TETO33 = 0.5f;
        /// <summary>Folga da pele sobre o apoio (m); alcance do chão embaixo do osso (m); a pipa andou/girou isto = acorda; erro máximo de comprimento de um trecho.</summary>
        const float ALVO33 = 0.003f, ALC33 = 0.30f, MOVEU33 = 0.01f, GIROU33 = 2f, COMP33 = 0.05f;
        /// <summary>Passos parados para começar; trechos e consultas de física por quadro durante o pouso; vértices por trecho (medida / conferência).</summary>
        const int QUIETOS33 = 12, TRECHOS33 = 2, CONS33 = 60, VERT33 = 96, CONF33 = 24;
        /// <summary>0 = solta (física normal), 1 = pousando (espalhado em quadros), 2 = dormindo.</summary>
        int fase33, quietos33, passo33, ci33, k33, cons33; float tPousada33; bool naoPousa33;
        Vector3 raiz33; Quaternion rot33; Transform pai33; readonly List<Collider> apoios33 = new List<Collider>();
        /// <summary>T26 b33: a cauda pousou e dorme (nenhuma consulta de física por quadro).</summary>
        public bool b33Dormindo => fase33 == 2;
        /// <summary>T26 b33: 0 = solta, 1 = pousando, 2 = dormindo.</summary>
        public int b33Fase => fase33;
        /// <summary>T26 b33 (prova no log do teste): do último pouso — trechos vistos, pousados pela regra, sem chão a 0,3 m (só conferidos),
        /// sem lugar (ficaram como o resolvedor deixou), empurrados para fora pela conferência, ainda dentro depois dela, consultas de
        /// física gastas, quadro em que começou e em que dormiu; e quantas vezes acordou desde que existe.</summary>
        public int b33Trechos, b33Pousados, b33SemChao, b33Corredor, b33Empurrados, b33Conflito, b33Consultas, b33QuadroComecou, b33QuadroDormiu, b33Acordou;
        /// <summary>T26 b33: pior erro de comprimento de trecho do último pouso (0,05 = 5%); segundos de pipa caída quando o pouso começou.</summary>
        public float b33PiorComp, b33TempoComecou;
        /// <summary>T26 b33: por que o pouso começou ("parada"/"teto de tempo") e por que acordou da última vez.</summary>
        public string b33Gatilho = "", b33Motivo = "";
        /// <summary>T26 b33: a malha da cauda não tem pesos legíveis — a regra não age (fica o resolvedor).</summary>
        public bool b33SemPele;
        /// <summary>T26 b33: custo do LateUpdate com a pipa caída, por fase (0 solta, 1 pousando, 2 dormindo): tiques do Stopwatch e quadros.</summary>
        public readonly long[] b33Ticks = new long[3]; public readonly int[] b33Quadros = new int[3];
        float acumulado; int quadro;
        Vector3 ultimaRaiz;

        /// <summary>Tem alguma cadeia (a pipa-modelo tem cauda com ossos).</summary>
        public bool TemCauda { get { Preparar(); return cadeias.Count > 0; } }

        void Preparar()
        {
            if (pronto) return;
            pronto = true;
            var porNome = new Dictionary<string, List<Transform>>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                var n = t.name;
                if (n.Length != 6 || n[0] != 'c' || n[3] != '_') continue;
                if (!porNome.TryGetValue(n, out var l)) porNome[n] = l = new List<Transform>();
                l.Add(t);
            }
            var ids = new SortedDictionary<int, SortedDictionary<int, List<Transform>>>();
            foreach (var kv in porNome)
            {
                if (!int.TryParse(kv.Key.Substring(1, 2), out int c) || !int.TryParse(kv.Key.Substring(4, 2), out int k)) continue;
                if (!ids.TryGetValue(c, out var d)) ids[c] = d = new SortedDictionary<int, List<Transform>>();
                d[k] = kv.Value;
            }
            var indice = new Dictionary<int, int>();
            foreach (var kv in ids)
            {
                var ossos = new List<List<Transform>>(kv.Value.Values);
                int n = ossos.Count, sets = int.MaxValue;
                foreach (var o in ossos) sets = Mathf.Min(sets, o.Count);
                if (n < 2 || sets == 0) continue;
                var ch = new Cadeia();
                for (int s = 0; s < sets; s++) { var arr = new Transform[n]; for (int k = 0; k < n; k++) arr[k] = ossos[k][s]; ch.conjuntos.Add(arr); }
                var refs = ch.conjuntos[0];
                ch.rest = new Vector3[n]; ch.restDir = new Vector3[n]; ch.restRot = new Quaternion[n]; ch.L = new float[n];
                ch.p = new Vector3[n]; ch.prev = new Vector3[n];
                var qi = Quaternion.Inverse(transform.rotation);
                for (int k = 0; k < n; k++) { ch.rest[k] = transform.InverseTransformPoint(refs[k].position); ch.restRot[k] = qi * refs[k].rotation; }
                for (int k = 0; k < n; k++)
                {
                    ch.restDir[k] = k < n - 1 ? ch.rest[k + 1] - ch.rest[k] : ch.rest[k] - ch.rest[k - 1];
                    if (k > 0) ch.L[k] = (ch.rest[k] - ch.rest[k - 1]).magnitude;
                }
                var paiT = refs[0].parent;
                if (paiT != null && paiT.name.Length == 6 && paiT.name[0] == 'c' && int.TryParse(paiT.name.Substring(1, 2), out int pc) && int.TryParse(paiT.name.Substring(4, 2), out int pk))
                { ch.pai = pc; ch.osPai = pk; }
                indice[kv.Key] = cadeias.Count;
                cadeias.Add(ch);
            }
            // as malhas com pele de cada conjunto (o conjunto s é o LOD s: os ossos de cada glb ficam debaixo do LOD dele)
            if (cadeias.Count > 0)
            {
                var todas = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var osso0 in cadeias[0].conjuntos.ConvertAll(c => c[0]))
                {
                    var l = new List<SkinnedMeshRenderer>();
                    foreach (var smr in todas) foreach (var b in smr.bones) if (b == osso0) { l.Add(smr); break; }
                    peles.Add(l.ToArray());
                }
                desenhado = new bool[peles.Count]; antes = new bool[peles.Count];
            }
            MedirLarguras();   // 23/11/2026 (T26)
            // pai: índice na lista (as cadeias-mãe vêm antes: número menor)
            foreach (var ch in cadeias) if (ch.pai >= 0) ch.pai = indice.TryGetValue(ch.pai, out int i) ? i : -1;
            // as malhas se mexem além da caixa importada: aumenta a caixa (senão some na borda da tela)
            float maior = 0f;
            foreach (var ch in cadeias) { float s = 0f; foreach (var l in ch.L) s += l; maior = Mathf.Max(maior, s); }
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var b = smr.localBounds; float e = maior / Mathf.Max(1e-4f, smr.rootBone != null ? smr.rootBone.lossyScale.x / transform.lossyScale.x : 1f);
                b.Expand(e * 2f); smr.localBounds = b; smr.updateWhenOffscreen = false;
            }
        }

        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; }
        static readonly Dictionary<int, Larguras> largCache = new Dictionary<int, Larguras>();

        /// <summary>
        /// 23/11/2026 (T26): de cada cadeia, medida na malha em repouso (LOD0): meia-largura (maior afastamento de um vértice ao trecho
        /// de osso mais perto), o eixo dessa largura (no espaço da pipa) e a meia-espessura (afastamento na direção perpendicular à
        /// fita). Uma vez por malha (cache): as pipas iguais reaproveitam.
        /// </summary>
        void MedirLarguras()
        {
            if (peles.Count == 0 || peles[0].Length == 0 || peles[0][0] == null || peles[0][0].sharedMesh == null) return;
            int chave = peles[0][0].sharedMesh.GetInstanceID();
            int nc = cadeias.Count;
            if (!largCache.TryGetValue(chave, out var lg) || lg.meia.Length != nc)
            {
                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc], espK = new float[nc][] };
                for (int c = 0; c < nc; c++) lg.espK[c] = new float[cadeias[c].conjuntos[0].Length];
                var offs = new List<Vector3>(); var segs = new List<Vector3>(); var quem = new List<int>(); var qual = new List<int>();
                var tmp = new Mesh(); var vs = new List<Vector3>();
                foreach (var smr in peles[0])
                {
                    if (smr == null) continue;
                    // BakeMesh(false) devolve o vértice sem a escala do transform: só posição e rotação (com localToWorldMatrix a escala
                    // entrava duas vezes e a fita media metros de largura)
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    for (int i = 0; i < vs.Count; i += 2)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]); int melhor = -1, mk = 0; float md = float.MaxValue; Vector3 cp = w, sg = Vector3.down;
                        for (int c = 0; c < nc; c++)
                        {
                            var os = cadeias[c].conjuntos[0];
                            for (int k = 0; k < os.Length - 1; k++)
                            {
                                Vector3 a = os[k].position, ab = os[k + 1].position - a;
                                float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / ab.sqrMagnitude) : 0f;
                                var q = a + ab * t; float d2 = (q - w).sqrMagnitude;
                                if (d2 < md) { md = d2; melhor = c; cp = q; sg = ab; mk = t < 0.5f ? k : k + 1; }
                            }
                        }
                        if (melhor < 0) continue;
                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor); qual.Add(mk);
                    }
                }
                Object.Destroy(tmp);
                for (int j = 0; j < offs.Count; j++)
                {
                    int c = quem[j]; float m = offs[j].magnitude;
                    if (m > lg.meia[c]) { lg.meia[c] = m; lg.eixo[c] = offs[j] / m; }
                }
                for (int j = 0; j < offs.Count; j++)
                {
                    int c = quem[j]; var nr = Vector3.Cross(segs[j], lg.eixo[c]);
                    if (nr.sqrMagnitude < 1e-6f) continue;
                    float e1 = Mathf.Abs(Vector3.Dot(offs[j], nr.normalized));
                    lg.esp[c] = Mathf.Max(lg.esp[c], e1);
                    lg.espK[c][qual[j]] = Mathf.Max(lg.espK[c][qual[j]], e1);
                }
                for (int c = 0; c < nc; c++)
                {
                    lg.meia[c] = Mathf.Min(lg.meia[c], 0.25f); lg.esp[c] = Mathf.Min(lg.esp[c], lg.meia[c]);
                    var e = transform.InverseTransformDirection(lg.eixo[c]);
                    lg.eixo[c] = e.sqrMagnitude > 1e-8f ? e.normalized : Vector3.right;
                }
                largCache[chave] = lg;
            }
            for (int c = 0; c < nc; c++)
            {
                var ch = cadeias[c]; int n = ch.p.Length;
                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c];
                ch.rcK = new float[n]; ch.comp = new float[n];
                for (int k = 0; k < n; k++) ch.rcK[k] = Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.04f);   // folga 4 cm (com 1,2 cm a fita perto da raiz ainda entrava 2–3 cm)
            }
        }

        void Reiniciar()
        {
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length;
                if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; }
                for (int k = 0; k < n; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; }
            }
            iniciado = true;
            fase33 = 0; quietos33 = 0; tPousada33 = 0f; naoPousa33 = false;   // 25/11/2026 (T26 b33): teleporte/início = cauda solta de novo
            ultimaRaiz = transform.position;
        }

        void LateUpdate()
        {
            if (!pousada) { Avancar(Time.deltaTime); return; }
            // 25/11/2026 (T26 b33): custo com a pipa caída, separado por fase (solta / pousando / dormindo)
            int f33 = fase33; long t33 = System.Diagnostics.Stopwatch.GetTimestamp();
            Avancar(Time.deltaTime);
            b33Ticks[f33] += System.Diagnostics.Stopwatch.GetTimestamp() - t33; b33Quadros[f33]++;
        }

        /// <summary>Avança a física <paramref name="dt"/> s (o LateUpdate chama todo quadro; a prova em modo de edição chama direto, com <paramref name="sempre"/>).</summary>
        public void Avancar(float dt, bool sempre = false)
        {
            Preparar();
            if (cadeias.Count == 0) { enabled = false; return; }
            if (!iniciado || (transform.position - ultimaRaiz).sqrMagnitude > 25f) Reiniciar();   // teleporte: volta a pendurar
            ultimaRaiz = transform.position;
            // longe da câmera calcula menos vezes (o passo acumula); a forma continua certa, só menos suave
            acumulado += dt; quadro++;
            var cam = Camera.main;
            float d2 = cam != null && !sempre ? (cam.transform.position - transform.position).sqrMagnitude : 0f;
            // qual LOD está na tela agora (só os ossos dele se mexem); fora da tela calcula raramente (a cauda não aparece)
            bool algum = sempre, apareceu = false;
            for (int s = 0; s < peles.Count; s++)
            {
                bool v = sempre; foreach (var r in peles[s]) if (r != null && r.isVisible) { v = true; break; }
                desenhado[s] = v; algum |= v; apareceu |= v && !antes[s]; antes[s] = v;
            }
            if (apareceu && iniciado) foreach (var ch in cadeias) Aplicar(ch);   // o LOD que acabou de aparecer já entra na pose atual
            if (Pouso33(sempre)) return;   // 25/11/2026 (T26 b33): pousando ou dormindo — sem Passo nem Chao
            int cada = !algum ? 16 : d2 < 30f * 30f ? 1 : d2 < 70f * 70f ? 2 : d2 < 130f * 130f ? 4 : 8;
            if (quadro % cada != 0) return;
            dt = Mathf.Min(acumulado, 0.2f); acumulado = 0f;
            int passos = Mathf.Clamp(Mathf.CeilToInt(dt / PASSO), 1, 4); float h = dt / passos;
            float esc = transform.lossyScale.x;
            for (int s = 0; s < passos; s++) foreach (var ch in cadeias) Passo(ch, h, esc);
            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);
            Assentou33(dt);   // 25/11/2026 (T26 b33): pipa caída e cauda parada -> começa o pouso
        }

        void Passo(Cadeia ch, float h, float esc)
        {
            int n = ch.p.Length;
            // ponta presa: na pipa ou no ponto da cadeia-mãe (mesmo deslocamento do modelo)
            if (ch.pai < 0) ch.p[0] = transform.TransformPoint(ch.rest[0]);
            else { var m = cadeias[ch.pai]; ch.p[0] = m.p[ch.osPai] + transform.TransformVector(ch.rest[0] - m.rest[ch.osPai]); }
            ch.prev[0] = ch.p[0];
            for (int k = 1; k < n; k++)
            {
                var p = ch.p[k]; var vel = (p - ch.prev[k]) / h;
                var w = vento != null && !pousada ? vento.Amostra(p) : Vector3.zero;   // 23/11/2026 (T26): pousada = sem vento
                var a = (w - vel) * ARRASTO + G;
                ch.prev[k] = p;
                ch.p[k] = p + vel * (h * AMORTECE) + a * (h * h);
            }
            // comprimento: 3 voltas de correção dividida (suaviza) e no fim cada ponto vai para a distância exata do anterior,
            // a partir da ponta presa (a fita/linha não estica nada); o que a correção tira vira menos velocidade (não ganha energia)
            for (int it = 0; it < 3; it++)
                for (int k = 1; k < n; k++)
                {
                    var dv = ch.p[k] - ch.p[k - 1]; float len = dv.magnitude; if (len < 1e-6f) continue;
                    float alvo = ch.L[k] * esc; var corr = dv * ((len - alvo) / len);
                    if (k == 1) ch.p[k] -= corr; else { ch.p[k - 1] += corr * 0.5f; ch.p[k] -= corr * 0.5f; }
                }
            for (int k = 1; k < n; k++)
            {
                var dv = ch.p[k] - ch.p[k - 1]; float len = dv.magnitude;
                var novo = len > 1e-6f ? ch.p[k - 1] + dv * (ch.L[k] * esc / len) : ch.p[k - 1] + Vector3.down * (ch.L[k] * esc);
                ch.prev[k] += (novo - ch.p[k]) * 0.9f;
                ch.p[k] = novo;
            }
            if (ch == presa && pontaPresa.HasValue) PrenderCadeia(ch, esc);   // 29/10/2026 (item 9)
        }

        // ------------------------------------------------------------ 29/10/2026 (item 9): cauda embolada na linha de outra pipa
        /// <summary>Nó na linha de quem ganhou o Rélo (a pipa passa todo quadro); nulo = cauda solta.</summary>
        public Vector3? pontaPresa;
        /// <summary>Direção da linha no nó (o resto da cauda enrola em volta dela).</summary>
        public Vector3 eixoPreso = Vector3.up;
        Cadeia presa; int presaIdx = -1;
        /// <summary>Uma cadeia está presa no nó.</summary>
        public bool Presa => presa != null;

        /// <summary>
        /// Escolhe a cadeia mais longa presa na pipa (rabo/rabiola/fita) e o ponto dela a até <paramref name="maxComp"/> m (escala do mundo)
        /// da raiz, que vai ficar no nó. Devolve o comprimento da raiz até esse ponto (0 = sem cauda) e, em <paramref name="raizDist"/>,
        /// a distância do centro da pipa até a raiz da cadeia.
        /// </summary>
        public float PrepararPrender(float maxComp, out float raizDist)
        {
            Preparar();
            raizDist = 0f; presa = null; presaIdx = -1; pontaPresa = null;
            float esc = transform.lossyScale.x, melhor = 0f;
            foreach (var ch in cadeias)
            {
                if (ch.pai >= 0) continue;
                float s = 0f; foreach (var l in ch.L) s += l * esc;
                if (s > melhor) { melhor = s; presa = ch; }
            }
            if (presa == null) return 0f;
            float acc = 0f; int idx = 1;
            for (int k = 1; k < presa.L.Length; k++) { if (acc + presa.L[k] * esc > maxComp && k > 1) break; acc += presa.L[k] * esc; idx = k; }
            presaIdx = idx;
            raizDist = Vector3.Distance(transform.position, transform.TransformPoint(presa.rest[0]));
            return acc;
        }

        /// <summary>A cauda volta a ficar solta.</summary>
        public void Soltar() { presa = null; presaIdx = -1; pontaPresa = null; }

        /// <summary>Ponto presaIdx fixo no nó, a raiz na pipa, os trechos entre os dois com o comprimento certo; o que passa do nó enrola na linha.</summary>
        void PrenderCadeia(Cadeia ch, float esc)
        {
            int n = ch.p.Length, m = Mathf.Clamp(presaIdx, 1, n - 1);
            var P = pontaPresa.Value;
            for (int it = 0; it < 8; it++)
            {
                ch.p[m] = P;
                for (int k = 1; k <= m; k++)
                {
                    var dv = ch.p[k] - ch.p[k - 1]; float len = dv.magnitude; if (len < 1e-6f) continue;
                    var corr = dv * ((len - ch.L[k] * esc) / len);
                    if (k == m) { if (k > 1) ch.p[k - 1] += corr; }
                    else if (k == 1) ch.p[k] -= corr;
                    else { ch.p[k - 1] += corr * 0.5f; ch.p[k] -= corr * 0.5f; }
                }
            }
            ch.p[m] = P; ch.prev[m] = P;
            for (int k = m + 1; k < n; k++) { ch.p[k] = Pipa.Enrolada(P, eixoPreso, k - m); ch.prev[k] = ch.p[k]; }
        }

        /// <summary>
        /// 23/11/2026 (T26, Eduardo: "objetos são sólidos, nada entra em nada"): cada ponto da cadeia é uma esfera da espessura da fita
        /// que vai do último lugar livre até o novo e para na superfície (chão, parede, teto, beiral, laje — qualquer lado), escorregando
        /// nela; o trecho do osso de cima até ele não atravessa quina. Antes era um só chão (raio da ponta) e 2 planos de parede: a fita
        /// subia com o vento por baixo dos beirais e entrava no chão longe da ponta. Pipa no céu, longe de tudo: 1 CheckBox e mais nada.
        /// </summary>
        void Chao(Cadeia ch, float dt)
        {
            int n = ch.p.Length;
            if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; for (int k = 0; k < n; k++) ch.ok[k] = ch.p[k]; }
            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);
            float esc = transform.lossyScale.x;
            if (ch.comp == null || ch.comp.Length != n) ch.comp = new float[n];
            for (int k = 1; k < n; k++) ch.comp[k] = ch.L[k] * esc;
            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcK, ch.comp);   // 23/11/2026 (T26)
        }

        // ------------------------------------------------------------ 25/11/2026 (T26 b33): pouso geométrico — métodos
        /// <summary>T26 b33: a pele por osso. Por cadeia e osso, os vértices em que ESSE osso tem o maior peso (os mais longe do osso
        /// primeiro); por vértice, até 4 influências (cadeia/osso ou −2 = osso fora das cadeias, −1 = vazia), peso e a posição do
        /// vértice no espaço do osso (bindpose · vértice; para osso de fora, no espaço da pipa).</summary>
        class Pele33 { public int[][][] dono; public int[] vC, vK; public float[] vW; public Vector3[] vD, dDom; }
        static readonly Dictionary<int, Pele33> pele33Cache = new Dictionary<int, Pele33>();
        static readonly Vector3[] u33 = new Vector3[VERT33];
        Pele33 pele33;

        static float Peso33(BoneWeight w, int j) => j == 0 ? w.weight0 : j == 1 ? w.weight1 : j == 2 ? w.weight2 : w.weight3;
        static int Osso33(BoneWeight w, int j) => j == 0 ? w.boneIndex0 : j == 1 ? w.boneIndex1 : j == 2 ? w.boneIndex2 : w.boneIndex3;

        /// <summary>T26 b33: monta (uma vez por malha, cache) a pele por osso a partir dos pesos do LOD0. Nulo = malha sem pesos legíveis.</summary>
        Pele33 MontarPele33()
        {
            if (peles.Count == 0 || peles[0].Length == 0 || peles[0][0] == null || peles[0][0].sharedMesh == null) return null;
            int chave = peles[0][0].sharedMesh.GetInstanceID(), nc = cadeias.Count;
            if (pele33Cache.TryGetValue(chave, out var pl) && pl.dono.Length == nc) return pl;
            var mapa = new Dictionary<Transform, int>();
            var porOsso = new List<int>[nc][];
            for (int c = 0; c < nc; c++)
            {
                var os = cadeias[c].conjuntos[0]; porOsso[c] = new List<int>[os.Length];
                for (int k = 0; k < os.Length; k++) { mapa[os[k]] = c * 1000 + k; porOsso[c][k] = new List<int>(); }
            }
            var lC = new List<int>(); var lK = new List<int>(); var lW = new List<float>(); var lD = new List<Vector3>(); var lDom = new List<Vector3>();
            var vs = new List<Vector3>();
            foreach (var smr in peles[0])
            {
                if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                var sm = smr.sharedMesh; var bw = sm.boneWeights; var bind = sm.bindposes; var bones = smr.bones; sm.GetVertices(vs);
                if (bw == null || bw.Length != vs.Count || bind == null || bones == null || bind.Length != bones.Length) continue;
                for (int i = 0; i < vs.Count; i++)
                {
                    var w = bw[i]; int b0 = w.boneIndex0;
                    if (w.weight0 <= 0f || b0 < 0 || b0 >= bones.Length || bones[b0] == null || !mapa.TryGetValue(bones[b0], out int id0)) continue;   // vértice de osso fora das cadeias
                    float tot = 0f;
                    for (int j = 0; j < 4; j++) { float pw = Peso33(w, j); int bi = Osso33(w, j); if (pw > 0f && bi >= 0 && bi < bones.Length && bones[bi] != null) tot += pw; }
                    porOsso[id0 / 1000][id0 % 1000].Add(lDom.Count); lDom.Add(bind[b0].MultiplyPoint3x4(vs[i]));
                    for (int j = 0; j < 4; j++)
                    {
                        float pw = Peso33(w, j); int bi = Osso33(w, j);
                        if (pw <= 0f || bi < 0 || bi >= bones.Length || bones[bi] == null) { lC.Add(-1); lK.Add(0); lW.Add(0f); lD.Add(Vector3.zero); continue; }
                        var d = bind[bi].MultiplyPoint3x4(vs[i]);
                        if (mapa.TryGetValue(bones[bi], out int id)) { lC.Add(id / 1000); lK.Add(id % 1000); lD.Add(d); }
                        else { lC.Add(-2); lK.Add(0); lD.Add(transform.InverseTransformPoint(bones[bi].TransformPoint(d))); }
                        lW.Add(pw / tot);
                    }
                }
            }
            if (lDom.Count == 0) return null;
            pl = new Pele33 { vC = lC.ToArray(), vK = lK.ToArray(), vW = lW.ToArray(), vD = lD.ToArray(), dDom = lDom.ToArray(), dono = new int[nc][][] };
            var dd = pl.dDom;
            for (int c = 0; c < nc; c++)
            {
                pl.dono[c] = new int[porOsso[c].Length][];
                for (int k = 0; k < porOsso[c].Length; k++)
                {
                    var l = porOsso[c][k]; l.Sort((a, b) => dd[b].sqrMagnitude.CompareTo(dd[a].sqrMagnitude));   // os mais longe do osso primeiro (a borda do trecho)
                    if (l.Count > VERT33)
                    {   // metade = os mais longe; a outra metade espalhada pelo resto
                        var r = new List<int>(l.GetRange(0, VERT33 / 2)); int resto = l.Count - VERT33 / 2, quer = VERT33 - VERT33 / 2;
                        for (int i = 0; i < quer; i++) r.Add(l[VERT33 / 2 + (int)((long)i * resto / quer)]);
                        l = r;
                    }
                    pl.dono[c][k] = l.ToArray();
                }
            }
            pele33Cache[chave] = pl; return pl;
        }

        /// <summary>T26 b33: posição no mundo do vértice <paramref name="v"/> na pose atual da física (soma peso · (osso + R · escala · d)) —
        /// a mesma conta da pele desenhada, com a posição e a rotação que os ossos vão receber.</summary>
        Vector3 Vert33(int v)
        {
            var pl = pele33; var s = Vector3.zero; int o = 4 * v;
            for (int j = 0; j < 4; j++)
            {
                int c = pl.vC[o + j]; if (c == -1) continue;
                if (c == -2) { s += pl.vW[o + j] * transform.TransformPoint(pl.vD[o + j]); continue; }
                var ch = cadeias[c]; int k = pl.vK[o + j];
                s += pl.vW[o + j] * (ch.p[k] + ch.rw[k] * Vector3.Scale(ch.sK33[k], pl.vD[o + j]));
            }
            return s;
        }

        /// <summary>T26 b33 (fim de cada passo da física solta): a pipa está caída e a cauda parou? Então começa o pouso.</summary>
        void Assentou33(float dt)
        {
            if (fase33 != 0) return;
            if (!pousada || presa != null || naoPousa33 || dt <= 0f) { quietos33 = 0; tPousada33 = 0f; return; }
            tPousada33 += dt; float v2 = 0f; bool perto = false;
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length; perto |= ch.perto;
                if (ch.pA33 == null || ch.pA33.Length != n) { ch.pA33 = (Vector3[])ch.p.Clone(); v2 = float.MaxValue; continue; }
                for (int k = 1; k < n; k++) { float d2 = (ch.p[k] - ch.pA33[k]).sqrMagnitude; if (d2 > v2) v2 = d2; ch.pA33[k] = ch.p[k]; }
            }
            float lim = VEL33 * dt, limT = VEL_TETO33 * dt;
            quietos33 = v2 <= lim * lim ? quietos33 + 1 : 0;
            if (!perto) return;   // longe do cenário: não há onde pousar
            if (quietos33 >= QUIETOS33) Comecar33("parada");
            else if ((tPousada33 >= TETO33 && v2 <= limT * limT) || tPousada33 >= TETO_FIM33) Comecar33("teto de tempo");
        }

        void Comecar33(string gatilho)
        {
            if (pele33 == null) pele33 = MontarPele33();
            if (pele33 == null) { naoPousa33 = true; b33SemPele = true; return; }
            foreach (var ch in cadeias) if (ch.rw == null || ch.rw.Length != ch.p.Length || ch.ok == null) { naoPousa33 = true; return; }
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length;
                if (ch.pS33 == null || ch.pS33.Length != n)
                {
                    ch.pS33 = new Vector3[n]; ch.okS33 = new Vector3[n]; ch.rS33 = new Quaternion[n]; ch.sK33 = new Vector3[n]; ch.nP33 = new Vector3[n]; ch.pP33 = new Vector3[n];
                    for (int k = 0; k < n; k++) ch.sK33[k] = ch.conjuntos[0][k].lossyScale;
                }
                for (int k = 0; k < n; k++) { ch.pS33[k] = ch.p[k]; ch.okS33[k] = ch.ok[k]; ch.rS33[k] = ch.rw[k]; ch.nP33[k] = Vector3.zero; }
            }
            b33Trechos = b33Pousados = b33SemChao = b33Corredor = b33Empurrados = b33Conflito = b33Consultas = 0; b33PiorComp = 0f;
            apoios33.Clear(); raiz33 = transform.position; rot33 = transform.rotation; pai33 = transform.parent;
            passo33 = 0; ci33 = 0; k33 = 1; fase33 = 1; b33Gatilho = gatilho; b33QuadroComecou = quadro; b33TempoComecou = tPousada33;
        }

        /// <summary>T26 b33: pousando ou dormindo? (verdadeiro = a física solta NÃO roda neste quadro). Acorda — volta à pose que o
        /// resolvedor tinha deixado e à física solta — se a pipa deixou de estar caída, a cauda foi presa, a pipa andou/girou/mudou
        /// de pai, ou um colisor de apoio sumiu (destruído, desligado, setor descarregado). Dormindo não faz consulta de física.</summary>
        bool Pouso33(bool sempre)
        {
            if (fase33 == 0) return false;
            string porque = null;
            if (!pousada) porque = "a pipa deixou de estar caída";
            else if (presa != null) porque = "a cauda foi presa";
            else if ((transform.position - raiz33).sqrMagnitude > MOVEU33 * MOVEU33 || Quaternion.Angle(transform.rotation, rot33) > GIROU33) porque = "a pipa andou ou girou";
            else if (transform.parent != pai33) porque = "a pipa mudou de pai";
            else foreach (var col in apoios33) if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) { porque = "o apoio sumiu"; break; }
            if (porque != null) { Acordar33(porque); return false; }
            if (fase33 == 1) { Pousar33(); foreach (var ch in cadeias) Aplicar(ch); }
            else if (sempre) foreach (var ch in cadeias) Aplicar(ch);
            return true;
        }

        void Acordar33(string porque)
        {
            foreach (var ch in cadeias)
            {
                if (ch.pS33 == null) continue;
                for (int k = 0; k < ch.p.Length; k++) { ch.p[k] = ch.pS33[k]; ch.prev[k] = ch.pS33[k]; ch.ok[k] = ch.okS33[k]; }
            }
            fase33 = 0; quietos33 = 0; tPousada33 = 0f; b33Acordou++; b33Motivo = porque;
        }

        /// <summary>T26 b33: o pouso, espalhado em quadros (TRECHOS33 trechos ou CONS33 consultas por quadro). 1ª volta: cada trecho,
        /// da raiz para a ponta (<see cref="Trecho33"/>); 2ª volta: acerto fino e conferência final de TODOS (<see cref="Acabar33"/>).
        /// No fim a cadeia fica sem velocidade e dorme.</summary>
        void Pousar33()
        {
            int feitos = 0; cons33 = 0;
            while (true)
            {
                if (ci33 >= cadeias.Count)
                {
                    if (passo33 == 0) { passo33 = 1; ci33 = 0; k33 = 1; continue; }
                    break;
                }
                var ch = cadeias[ci33]; int n = ch.p.Length;
                if (k33 >= n) { ci33++; k33 = 1; continue; }
                if (feitos >= TRECHOS33 || cons33 >= CONS33) return;
                if (passo33 == 0)
                {
                    if (k33 == 1 && ch.pai >= 0) { var m = cadeias[ch.pai]; ch.p[0] = m.p[ch.osPai] + transform.TransformVector(ch.rest[0] - m.rest[ch.osPai]); }
                    Trecho33(ch, ci33, k33);
                }
                else Acabar33(ch, ci33, k33);
                feitos++; k33++;
            }
            foreach (var ch in cadeias) for (int k = 0; k < ch.p.Length; k++) { ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; }
            fase33 = 2; b33QuadroDormiu = quadro;
        }

        /// <summary>T26 b33, 1ª volta, trecho <paramref name="k"/>: segue o osso anterior no comprimento; com chão a até ALC33 embaixo
        /// (raio para baixo, <see cref="Tri.MascaraCenario"/>): DEITA (gira em volta do trecho até a pele DELE ter a menor altura sobre o
        /// plano), POUSA (o vértice mais baixo dele a ALVO33 do plano) e volta ao comprimento andando NO PLANO. Depois a conferência
        /// "nunca dentro". Não coube (ainda dentro, ou o trecho mudaria mais de COMP33): fica como o resolvedor deixou, só conferido.
        /// Sem chão embaixo (pendurado na beira, encostado na parede): não deita, só conferido.</summary>
        void Trecho33(Cadeia ch, int c, int k)
        {
            int n = ch.p.Length, mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float L = ch.L[k] * transform.lossyScale.x; var a = ch.p[k - 1]; var rot = transform.rotation;
            var dv = ch.p[k] - a; float len = dv.magnitude;
            ch.p[k] = len > 1e-6f ? a + dv * (L / len) : a + Vector3.down * L;
            var dono = pele33.dono[c][k]; bool pousado = false; b33Trechos++; ch.nP33[k] = Vector3.zero;
            cons33++; b33Consultas++;
            if (dono.Length > 0 && Physics.Raycast(ch.p[k] + Vector3.up * 0.05f, Vector3.down, out var h, ALC33 + 0.05f, mask, QT) && h.normal.y > 0.5f)
            {
                var nS = h.normal;
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - a;
                var dP = Vector3.ProjectOnPlane(dir, nS);
                if (dP.sqrMagnitude <= 0.03f * dir.sqrMagnitude) dP = Vector3.ProjectOnPlane(ch.p[k] - a, nS);   // trecho quase em pé: deita ao longo do anterior
                if (dP.sqrMagnitude <= 1e-8f) dP = Vector3.ProjectOnPlane(Mathf.Abs(nS.x) < 0.9f ? Vector3.right : Vector3.forward, nS);
                var dN = dP.normalized; var restW = rot * ch.restDir[k];
                var R0 = (restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dN) : Quaternion.identity) * (rot * ch.restRot[k]);
                int m = Mathf.Min(dono.Length, VERT33);
                for (int i = 0; i < m; i++) u33[i] = Vector3.Scale(ch.sK33[k], pele33.dDom[dono[i]]);
                float melhor = float.MaxValue; var Rm = R0;
                for (int g = 0; g < 36; g++)
                {   // DEITAR: o giro em volta do trecho que dá a menor altura da pele dele; empate (0° e 180°) = o mais perto da rotação atual
                    var Rg = Quaternion.AngleAxis(g * 10f, dN) * R0; float mn = float.MaxValue, mx = float.MinValue;
                    for (int i = 0; i < m; i++) { float alt = Vector3.Dot(nS, Rg * u33[i]); if (alt < mn) mn = alt; if (alt > mx) mx = alt; }
                    float nota = (mx - mn) + 1e-5f * Quaternion.Angle(Rg, ch.rw[k]);
                    if (nota < melhor) { melhor = nota; Rm = Rg; }
                }
                ch.rw[k] = Rm;
                float s = float.MaxValue;   // POUSAR: pela pele de verdade (vértices misturados com os vizinhos na pose atual)
                for (int i = 0; i < m; i++) s = Mathf.Min(s, Vector3.Dot(nS, Vert33(dono[i]) - h.point));
                ch.p[k] += nS * Mathf.Max(ALVO33 - s, -(ALC33 + 0.05f));
                dv = ch.p[k] - a; float hn = Vector3.Dot(dv, nS); var dp = dv - nS * hn; float tem = dp.magnitude, quer = Mathf.Sqrt(Mathf.Max(L * L - hn * hn, 0f));
                if (tem > 1e-5f && quer > 1e-4f) ch.p[k] = a + nS * hn + dp * (quer / tem);   // CORRENTE: comprimento do trecho, andando no plano
                pousado = true; ch.nP33[k] = nS; ch.pP33[k] = h.point;
                if (h.collider != null && !apoios33.Contains(h.collider)) apoios33.Add(h.collider);
            }
            else b33SemChao++;
            bool limpo = Conferir33(ch, k, dono);
            float erro = L > 1e-6f ? Mathf.Abs((ch.p[k] - a).magnitude - L) / L : 0f;
            if (pousado && (!limpo || erro > COMP33))
            {   // corredor mais estreito que a fita, pé de parede sem lugar: o trecho fica como o resolvedor deixou, com a conferência
                ch.p[k] = a + (ch.pS33[k] - ch.pS33[k - 1]); ch.rw[k] = ch.rS33[k]; ch.nP33[k] = Vector3.zero; pousado = false; b33Corredor++;
                Conferir33(ch, k, dono);
            }
            if (pousado) b33Pousados++;
        }

        /// <summary>T26 b33, 2ª volta (todos os trechos já na pose final dos vizinhos): o trecho pousado acerta de novo a folga da pele
        /// DELE sobre o plano (os vértices misturados mudaram quando o vizinho pousou) e TODO trecho passa pela conferência final.</summary>
        void Acabar33(Cadeia ch, int c, int k)
        {
            var dono = pele33.dono[c][k]; int m = Mathf.Min(dono.Length, VERT33);
            if (ch.nP33[k] != Vector3.zero && m > 0)
            {
                float s = float.MaxValue;
                for (int i = 0; i < m; i++) s = Mathf.Min(s, Vector3.Dot(ch.nP33[k], Vert33(dono[i]) - ch.pP33[k]));
                if (Mathf.Abs(ALVO33 - s) > 0.0003f) ch.p[k] += ch.nP33[k] * Mathf.Clamp(ALVO33 - s, -0.05f, 0.05f);
            }
            if (!Conferir33(ch, k, dono)) b33Conflito++;
            float L = ch.L[k] * transform.lossyScale.x;
            if (L > 1e-6f) b33PiorComp = Mathf.Max(b33PiorComp, Mathf.Abs((ch.p[k] - ch.p[k - 1]).magnitude - L) / L);
        }

        /// <summary>T26 b33, "NUNCA DENTRO": do osso até cada vértice da borda do trecho (os CONF33 mais longe do osso), 1 raio contra o
        /// cenário — a mesma medida do teste. Vértice atrás de uma face: o osso é empurrado para fora pela normal dela, o que falta
        /// mais ALVO33 (até 3 vezes). Devolve se terminou limpo.</summary>
        bool Conferir33(Cadeia ch, int k, int[] dono)
        {
            int mask = Tri.MascaraCenario, m = Mathf.Min(dono.Length, CONF33); bool mexeu = false;
            for (int it = 0; it < 3; it++)
            {
                float pior = 0f; var emp = Vector3.zero; var o = ch.p[k];
                for (int i = 0; i < m; i++)
                {
                    var v = Vert33(dono[i]); cons33++; b33Consultas++;
                    if (!Physics.Linecast(o, v, out var hl, mask, QueryTriggerInteraction.Ignore)) continue;
                    float d = Vector3.Dot(hl.normal, hl.point - v);
                    if (d > pior) { pior = d; emp = hl.normal * (d + ALVO33); }
                }
                if (pior <= 0.0005f) { if (mexeu) b33Empurrados++; return true; }
                ch.p[k] += emp; mexeu = true;
            }
            b33Empurrados++; return false;
        }

        /// <summary>T26 b33 (só para o teste): comprimento de repouso no mundo (m) de cada trecho, pelo nome do osso da ponta dele.</summary>
        public Dictionary<string, float> ComprimentosB33()
        {
            Preparar(); var d = new Dictionary<string, float>(); float esc = transform.lossyScale.x;
            foreach (var ch in cadeias) for (int k = 1; k < ch.p.Length; k++) d[ch.conjuntos[0][k].name] = ch.L[k] * esc;
            return d;
        }

        void Aplicar(Cadeia ch)
        {
            int n = ch.p.Length; var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != n) ch.rw = new Quaternion[n];
            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n && fase33 == 0; k++)   // 25/11/2026 (T26 b33): pousando/dormindo a rotação é a do pouso (não recalcula)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                var restW = rot * ch.restDir[k];
                var q = dir.sqrMagnitude > 1e-10f && restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dir) : Quaternion.identity;
                var R = q * (rot * ch.restRot[k]);
                // 23/11/2026 (T26): encostada (ou com a borda da fita a menos da meia-largura de algo), a fita gira no próprio eixo e deita
                // na superfície — de lado, a borda entrava no chão/parede
                if (ch.perto && ch.cn != null && dir.sqrMagnitude > 1e-10f)
                {
                    var wW = q * (rot * ch.largK); var nS = ch.cn[k > 0 ? k : Mathf.Min(1, n - 1)];   // a raiz deita como o osso seguinte
                    if (nS == Vector3.zero && ch.meia > ch.esp + 0.01f)
                    {
                        if (Physics.Raycast(ch.p[k], wW, out var hw, ch.meia + 0.01f, mask, QueryTriggerInteraction.Ignore)) nS = hw.normal;
                        else if (Physics.Raycast(ch.p[k], -wW, out hw, ch.meia + 0.01f, mask, QueryTriggerInteraction.Ignore)) nS = hw.normal;
                    }
                    if (nS != Vector3.zero)
                    {
                        var dN = dir.normalized; var alvoW = Vector3.Cross(nS, dN); var wP = Vector3.ProjectOnPlane(wW, dN);
                        if (alvoW.sqrMagnitude > 1e-4f && wP.sqrMagnitude > 1e-6f)
                        {
                            if (Vector3.Dot(wP, alvoW) < 0f) alvoW = -alvoW;
                            R = Quaternion.FromToRotation(wP.normalized, alvoW.normalized) * R;
                            ch.cn[k] = nS;
                        }
                    }
                }
                ch.rw[k] = R;
            }
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                if (s < desenhado.Length && !desenhado[s]) continue;   // LOD fora da tela: ossos ficam (ele não aparece)
                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++) ossos[k].SetPositionAndRotation(ch.p[k], ch.rw[k]);
            }
        }
    }
}
