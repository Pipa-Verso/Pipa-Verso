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
            /// <summary>24/11/2026 (T26 b19): por osso — raio largo (alcance real da pele em volta do osso + 4 mm: a pele não chega a um
            /// plano em nenhuma orientação), raio fino com os vizinhos de pé (meia-espessura da pele que o osso leva + 4 mm), raio fino
            /// com os vizinhos também deitados no mesmo plano (meia-espessura da pele já misturada pelos pesos + 4 mm), eixo da largura
            /// naquele osso (espaço da pipa; a fita é torcida em hélice) e se há diferença que justifique deitar.</summary>
            public float[] largoK, finoRK, finoK; public Vector3[] eixoK; public bool[] podeDeitar;
            /// <summary>24/11/2026 (T26 b19): estado por osso — deitado (raio fino), avisou que vai levantar, segundos sem apoio, segundos
            /// sem tentar deitar, raio usado neste quadro, lado da fita virado para cima, normal em que deita (zero = de pé) e a normal
            /// com que a orientação deitada FOI aplicada no último Aplicar (zero = não foi).</summary>
            public bool[] deitado, levanta; public float[] semApoio, bloqueio, rUso, face; public Vector3[] nL, nAplic;
            /// <summary>25/11/2026 (T26 b31): raio MEDIDO na pele por osso (0 = sem medida: vale o raio do b19), raio usado no quadro
            /// anterior, o apoio do osso (ponto, normal — zero = sem apoio — e se a fita deitada cabe nele), o aviso de levantar do
            /// quadro anterior e a pose (deste osso e dos dois vizinhos) em que a medida foi feita; gid0 = nº do 1º osso na lista geral.</summary>
            public float[] rMed, rAnt; public Vector3[] apP, apN, pMed; public bool[] apOk, levAnt; public Quaternion[] qMed; public int gid0;
            /// <summary>25/11/2026 (T26 b31): osso sem lugar para a fita deitada inteira (pé de parede, degrau ao lado) — as faces ao lado
            /// achadas rente ao apoio (até 4 por osso: ponto e normal), quantas são, e o empurrão (m) que tira a pele medida de dentro
            /// de uma face, aplicado no quadro seguinte sem dar velocidade.</summary>
            public Vector3[] latP, latN, empurra; public int[] nLat;
        }
        /// <summary>Por LOD (mesma ordem dos conjuntos de ossos): as malhas com pele dele. Só se mexe nos ossos do LOD desenhado.</summary>
        readonly List<SkinnedMeshRenderer[]> peles = new List<SkinnedMeshRenderer[]>();
        bool[] desenhado = new bool[0], antes = new bool[0];
        readonly List<Cadeia> cadeias = new List<Cadeia>();
        bool pronto, iniciado;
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

        class Larguras { public float[] meia, esp; public Vector3[] eixo; public float[][] espK; public float[][] alcK, rigK, misK; public Vector3[][] eixoK;
            /// <summary>25/11/2026 (T26 b31): a pele para medir no jogo — 1º osso de cada cadeia na lista geral; por vértice, 4 influências
            /// (osso na lista geral ou −1, peso, afastamento no espaço do osso em repouso); por osso, os vértices em que ele pesa > 1%.</summary>
            public int[] ini, vI; public int[][] vDe; public float[] vP; public Vector3[] vD; }
        Larguras medida; Vector3[] gP, gNl; Quaternion[] gR; float[] gH; int orcamento;   // 25/11/2026 (T26 b31)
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
                MedirOssos(lg);   // 24/11/2026 (T26 b19)
                largCache[chave] = lg;
            }
            for (int c = 0; c < nc; c++)
            {
                var ch = cadeias[c]; int n = ch.p.Length;
                ch.meia = lg.meia[c]; ch.esp = lg.esp[c]; ch.largK = lg.eixo[c]; ch.gid0 = lg.ini != null ? lg.ini[c] : 0; medida = lg;   // 25/11/2026 (T26 b31)
                ch.rcK = new float[n]; ch.comp = new float[n];
                if (lg.alcK != null)
                {   // 24/11/2026 (T26 b19)
                    ch.largoK = new float[n]; ch.finoRK = new float[n]; ch.finoK = new float[n]; ch.eixoK = new Vector3[n]; ch.podeDeitar = new bool[n];
                    for (int k = 0; k < n; k++)
                    {
                        float al = Mathf.Min(lg.alcK[c][k], 0.3f); bool tem = al > 1e-4f;
                        // osso sem pele: o raio que o jogo já usava
                        ch.largoK[k] = tem ? al + PELE : Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.04f);
                        ch.finoRK[k] = tem ? Mathf.Min(lg.rigK[c][k], al) + PELE : ch.largoK[k];
                        ch.finoK[k] = tem ? Mathf.Min(Mathf.Min(lg.misK[c][k], lg.rigK[c][k]), al) + PELE : ch.largoK[k];
                        ch.eixoK[k] = lg.eixoK[c][k];
                        ch.podeDeitar[k] = tem && ch.eixoK[k] != Vector3.zero;   // 25/11/2026 (T26 b31): deita mesmo sem diferença largo/fino — o raio do osso apoiado é o MEDIDO
                    }
                }
                for (int k = 0; k < n; k++) ch.rcK[k] = Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.04f);   // folga 4 cm (com 1,2 cm a fita perto da raiz ainda entrava 2–3 cm)
            }
        }

        // ------------------------------------------------------------ 24/11/2026 (T26 b19): a fita deita onde apoia
        /// <summary>Pele (m) entre a malha e a superfície; alcance extra (m) em que o Solida já dá a normal de quem está perto; tempo
        /// (s) sem apoio para o osso deitado voltar ao raio largo; tempo (s) sem tentar deitar depois de não caber; cosseno mínimo
        /// entre duas normais para valerem como o mesmo plano.</summary>
        const float PELE = 0.004f, PERTO_APOIO = 0.02f, T_SEM_APOIO = 0.2f, BLOQUEIO = 0.5f, MESMO_PLANO = 0.97f, ASSENTA = 0.02f;
        /// <summary>24/11/2026 (T26 b19): os dois vizinhos do osso (a raiz não conta; a ponta só tem um) deitados no mesmo plano que ele.</summary>
        static bool Vizinhos(Cadeia ch, int k, int n) => (k == 1 || Plano(ch, k - 1, k)) && (k == n - 1 || Plano(ch, k + 1, k));
        /// <summary>Custo medido da cauda (Passo + Chao + Aplicar) nos quadros com cenário perto: soma e pior (ticks do Stopwatch),
        /// nº de quadros, consultas novas do b19 (Raycast de apoio + CheckCapsule da largura) e ossos no raio fino. O teste lê e zera.</summary>
        public static long custoTicks, custoPiorTicks; public static int custoQuadros, custoConsultas, custoDeitados; public static int custoMedidas;   // b31: medidas da pele
        /// <summary>25/11/2026 (T26 b31): prova de que a medida da pele agiu — por osso e por quadro, em que porta do MedirPele ele parou:
        /// 0 sem apoio ao alcance, 1 só conferido e empurrado (sem lugar, de pé, avisando levantar ou outro plano: raio do b19),
        /// 4 sem vértices, 5 parado (já medido), 6 sem vez no quadro, 7 RAIO MEDIDO, 9 medidas contra face ao lado; 8 = chamada que
        /// saiu sem dados da pele (2 e 3 não são usados). O teste lê e zera.</summary>
        public static readonly int[] portaMed = new int[10];

        static int OssoDe(Dictionary<Transform, int> mapa, Transform[] bones, int i)
            => i >= 0 && i < bones.Length && bones[i] != null && mapa.TryGetValue(bones[i], out int id) ? id : -1;
        static Vector3 Perp(Vector3 e, Vector3 s) { var p = Vector3.ProjectOnPlane(e, s); return p.sqrMagnitude > 1e-8f ? p.normalized : Vector3.zero; }

        /// <summary>
        /// 24/11/2026 (T26 b19): mede na malha em repouso (LOD0), com os pesos da pele, o que cada osso precisa para a pele que ele
        /// leva não chegar a um plano. Vértice v = soma p_i · (osso_i + R_i · d_i), d_i = v − osso_i em repouso:
        ///  - largo: de pé, em qualquer rotação, o osso i leva v no máximo |d_i| para baixo; alcK = maior soma p_j·|d_j| dos vértices dele;
        ///  - eixo: direção do maior afastamento perpendicular ao osso (a largura ALI), sinais alinhados ao longo da cadeia;
        ///  - fino com vizinho de pé (rigK): deitado (largura e comprimento no plano) o osso só leva a componente b_i = d_i·(osso × eixo),
        ///    mais o que o vizinho de pé puxa para baixo além do raio largo dele, dividido pelo peso deste osso;
        ///  - fino com vizinhos deitados no mesmo plano (misK): |soma p_j·b_j| (as torções de cada osso se cancelam na mistura).
        /// Sem pesos legíveis: o trecho de osso mais perto, com os pesos pela posição no trecho.
        /// </summary>
        void MedirOssos(Larguras lg)
        {
            int nc = cadeias.Count, tot = 0; var ini = new int[nc]; var mapa = new Dictionary<Transform, int>();
            for (int c = 0; c < nc; c++) { var os = cadeias[c].conjuntos[0]; ini[c] = tot; for (int k = 0; k < os.Length; k++) mapa[os[k]] = tot + k; tot += os.Length; }
            var pos = new Vector3[tot]; var sd = new Vector3[tot]; var eixo = new Vector3[tot];
            var meia = new float[tot]; var alc = new float[tot]; var rig = new float[tot]; var mis = new float[tot];
            for (int c = 0; c < nc; c++)
            {
                var os = cadeias[c].conjuntos[0]; int n = os.Length;
                for (int k = 0; k < n; k++)
                {
                    var d = k < n - 1 ? os[k + 1].position - os[k].position : os[k].position - os[k - 1].position;
                    pos[ini[c] + k] = os[k].position; sd[ini[c] + k] = d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.down;
                }
            }
            var vW = new List<Vector3>(); var vI = new List<int>(); var vP = new List<float>();   // 4 influências por vértice (osso −1 = nenhuma)
            var tmp = new Mesh(); var vs = new List<Vector3>(); var qi = new int[4]; var qp = new float[4];
            foreach (var smr in peles[0])
            {
                if (smr == null || smr.sharedMesh == null) continue;
                BoneWeight[] bw = null; var bones = smr.bones;
                try { if (smr.sharedMesh.isReadable) bw = smr.sharedMesh.boneWeights; } catch { }
                if (bw != null && bw.Length == 0) bw = null;
                smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                for (int i = 0; i < vs.Count; i++)
                {
                    var w = M.MultiplyPoint3x4(vs[i]);
                    for (int j = 0; j < 4; j++) { qi[j] = -1; qp[j] = 0f; }
                    if (bw != null && i < bw.Length)
                    {
                        var b = bw[i];
                        qi[0] = OssoDe(mapa, bones, b.boneIndex0); qp[0] = b.weight0; qi[1] = OssoDe(mapa, bones, b.boneIndex1); qp[1] = b.weight1;
                        qi[2] = OssoDe(mapa, bones, b.boneIndex2); qp[2] = b.weight2; qi[3] = OssoDe(mapa, bones, b.boneIndex3); qp[3] = b.weight3;
                        for (int j = 0; j < 4; j++) if (qi[j] < 0 || qp[j] <= 0f) { qi[j] = -1; qp[j] = 0f; }
                    }
                    else
                    {
                        float md = float.MaxValue;
                        for (int c = 0; c < nc; c++)
                        {
                            int n = cadeias[c].conjuntos[0].Length;
                            for (int k = 0; k < n - 1; k++)
                            {
                                Vector3 a = pos[ini[c] + k], ab = pos[ini[c] + k + 1] - a;
                                float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / ab.sqrMagnitude) : 0f;
                                float d2 = (a + ab * t - w).sqrMagnitude;
                                if (d2 < md) { md = d2; qi[0] = ini[c] + k; qp[0] = 1f - t; qi[1] = ini[c] + k + 1; qp[1] = t; }
                            }
                        }
                        for (int j = 0; j < 2; j++) if (qp[j] <= 0f) { qi[j] = -1; qp[j] = 0f; }
                    }
                    float soma = qp[0] + qp[1] + qp[2] + qp[3];
                    if (soma < 1e-4f) continue;   // vértice que não é da cauda
                    vW.Add(w); for (int j = 0; j < 4; j++) { vI.Add(qi[j]); vP.Add(qp[j] / soma); }
                }
            }
            Object.Destroy(tmp);
            int nv = vW.Count;
            for (int v = 0; v < nv; v++)
            {   // eixo da largura: nos vértices em que o osso pesa mais
                int m = 0; for (int j = 1; j < 4; j++) if (vP[4 * v + j] > vP[4 * v + m]) m = j;
                int id = vI[4 * v + m]; if (id < 0) continue;
                // peso × afastamento: o vértice mais largo JUNTO do osso (o de meio de trecho já está torcido em relação a ele)
                var pp = Vector3.ProjectOnPlane(vW[v] - pos[id], sd[id]); float mg = pp.magnitude, pm = mg * vP[4 * v + m];
                if (pm > meia[id] && mg > 1e-6f) { meia[id] = pm; eixo[id] = pp / mg; }
            }
            for (int c = 0; c < nc; c++)
            {   // osso sem vértice próprio: eixo do vizinho; sinais alinhados ao longo da cadeia (torção entre dois ossos < 90°)
                int n = cadeias[c].conjuntos[0].Length, o = ini[c];
                for (int k = 1; k < n; k++) if (eixo[o + k] == Vector3.zero) eixo[o + k] = Perp(eixo[o + k - 1], sd[o + k]);
                for (int k = n - 2; k >= 0; k--) if (eixo[o + k] == Vector3.zero) eixo[o + k] = Perp(eixo[o + k + 1], sd[o + k]);
                for (int k = 1; k < n; k++) if (Vector3.Dot(eixo[o + k], eixo[o + k - 1]) < 0f) eixo[o + k] = -eixo[o + k];
            }
            for (int v = 0; v < nv; v++)
            {   // raio largo: soma p_j·|d_j|
                float D = 0f;
                for (int j = 0; j < 4; j++) { int id = vI[4 * v + j]; if (id >= 0) D += vP[4 * v + j] * (vW[v] - pos[id]).magnitude; }
                for (int j = 0; j < 4; j++) { int id = vI[4 * v + j]; if (id >= 0 && vP[4 * v + j] > 0.01f) alc[id] = Mathf.Max(alc[id], D); }
            }
            for (int v = 0; v < nv; v++)
            {   // raios finos
                float B = 0f;
                for (int j = 0; j < 4; j++) { int id = vI[4 * v + j]; if (id >= 0) B += vP[4 * v + j] * Vector3.Dot(vW[v] - pos[id], Vector3.Cross(sd[id], eixo[id])); }
                B = Mathf.Abs(B);
                for (int j = 0; j < 4; j++)
                {
                    int id = vI[4 * v + j]; float p = vP[4 * v + j]; if (id < 0 || p <= 0.01f) continue;
                    float falta = 0f;   // o que os outros ossos, de pé no raio largo, ainda puxam este vértice para baixo
                    for (int j2 = 0; j2 < 4; j2++) { int i2 = vI[4 * v + j2]; if (j2 != j && i2 >= 0) falta += vP[4 * v + j2] * ((vW[v] - pos[i2]).magnitude - alc[i2]); }
                    float b = Mathf.Abs(Vector3.Dot(vW[v] - pos[id], Vector3.Cross(sd[id], eixo[id])));
                    rig[id] = Mathf.Max(rig[id], b + Mathf.Max(0f, falta) / p);
                    mis[id] = Mathf.Max(mis[id], B);
                }
            }
            // 25/11/2026 (T26 b31): guarda a pele para medir no jogo — por vértice as 4 influências (osso, peso, afastamento no espaço
            // do osso em repouso) e, por osso, os vértices em que ele pesa mais de 1%
            lg.ini = ini; lg.vI = vI.ToArray(); lg.vP = vP.ToArray(); lg.vD = new Vector3[4 * nv];
            var qInv = new Quaternion[tot]; var listas = new List<int>[tot];
            for (int c = 0; c < nc; c++)
            {
                var os = cadeias[c].conjuntos[0];
                for (int k = 0; k < os.Length; k++) { qInv[ini[c] + k] = Quaternion.Inverse(os[k].rotation); listas[ini[c] + k] = new List<int>(); }
            }
            for (int v = 0; v < nv; v++)
                for (int j = 0; j < 4; j++)
                {
                    int id = vI[4 * v + j]; if (id < 0) continue;
                    lg.vD[4 * v + j] = qInv[id] * (vW[v] - pos[id]);
                    if (vP[4 * v + j] > 0.01f) listas[id].Add(v);
                }
            lg.vDe = new int[tot][]; for (int g = 0; g < tot; g++) lg.vDe[g] = listas[g].ToArray();
            lg.alcK = new float[nc][]; lg.rigK = new float[nc][]; lg.misK = new float[nc][]; lg.eixoK = new Vector3[nc][];
            for (int c = 0; c < nc; c++)
            {
                int n = cadeias[c].conjuntos[0].Length, o = ini[c];
                lg.alcK[c] = new float[n]; lg.rigK[c] = new float[n]; lg.misK[c] = new float[n]; lg.eixoK[c] = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    lg.alcK[c][k] = alc[o + k]; lg.rigK[c][k] = rig[o + k]; lg.misK[c][k] = mis[o + k];
                    var e = transform.InverseTransformDirection(eixo[o + k]); lg.eixoK[c][k] = e.sqrMagnitude > 1e-8f ? e.normalized : Vector3.zero;
                }
            }
        }

        /// <summary>24/11/2026 (T26 b19): o osso <paramref name="j"/> está com a orientação deitada aplicada, no mesmo plano e com o mesmo
        /// lado para cima que o osso <paramref name="k"/>, e não avisou que vai levantar.</summary>
        static bool Plano(Cadeia ch, int j, int k)
            => ch.nAplic[j] != Vector3.zero && !ch.levanta[j] && ch.face[j] == ch.face[k] && Vector3.Dot(ch.nAplic[j], ch.nL[k]) > MESMO_PLANO;

        static readonly Vector3[] DIR6 = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        /// <summary>
        /// 24/11/2026 (T26 b19, só para o teste): folga (m) de cada trecho da cauda — a menor distância de um vértice da pele (LOD0, o
        /// osso de maior peso é o trecho) ao cenário, por raio nos 6 eixos e contra a normal em que o osso deita; 0,25 = nada a menos
        /// de 25 cm; −1 = osso sem vértices. Caro (um raio por vértice e direção): não chamar no jogo.
        /// </summary>
        public float[] FolgaPorTrecho()
        {
            Preparar();
            int tot = 0; var mapa = new Dictionary<Transform, int>(); var nrm = new List<Vector3>();
            foreach (var ch in cadeias)
            {
                var os = ch.conjuntos[0];
                for (int k = 0; k < os.Length; k++) { mapa[os[k]] = tot + k; nrm.Add(ch.nL != null && ch.nL.Length == os.Length ? ch.nL[k] : Vector3.zero); }
                tot += os.Length;
            }
            var f = new float[tot]; for (int i = 0; i < tot; i++) f[i] = -1f;
            if (peles.Count == 0) return f;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var tmp = new Mesh(); var vs = new List<Vector3>();
            foreach (var smr in peles[0])
            {
                if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                var bw = smr.sharedMesh.boneWeights; var bones = smr.bones; if (bw.Length == 0) continue;
                smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                for (int i = 0; i < vs.Count && i < bw.Length; i++)
                {
                    int id = OssoDe(mapa, bones, bw[i].boneIndex0); if (id < 0) continue;
                    var w = M.MultiplyPoint3x4(vs[i]); float d = 0.25f;
                    if (Physics.CheckSphere(w, d, mask, QT))
                    {
                        for (int a = 0; a < 6; a++) if (Physics.Raycast(w, DIR6[a], out var h, d, mask, QT)) d = h.distance;
                        if (nrm[id] != Vector3.zero && Physics.Raycast(w, -nrm[id], out var h2, d, mask, QT)) d = h2.distance;
                    }
                    f[id] = f[id] < 0f ? d : Mathf.Min(f[id], d);
                }
            }
            Object.Destroy(tmp);
            return f;
        }

        // ------------------------------------------------------------ 25/11/2026 (T26 b31): o raio do osso apoiado é MEDIDO na pele
        /// <summary>Menor raio (m) de um osso apoiado; medidas da pele por quadro, no máximo, por cauda.</summary>
        const float RAIO_MIN = 0.005f; const int MED_POR_QUADRO = 6;

        /// <summary>Meia-espessura (m) da caixa de "cabe" enquanto o osso não tem raio medido: rente ao apoio. A caixa do b19 usava
        /// o fino rígido (até 165 mm = caixa de 33 cm de altura), que esbarra em qualquer coisa perto e deixava o osso "sem lugar".</summary>
        const float ESP_CABE = 0.024f;

        /// <summary>25/11/2026 (T26 b31): altura (m) acima do plano (P0, N) do vértice mais baixo da lista <paramref name="vs"/> na pose
        /// que vai ser desenhada, só entre os vértices acima de <paramref name="acimaDe"/>; <paramref name="qual"/> = o vértice (−1 = nenhum).</summary>
        float Sobra(int[] vs, Larguras lg, int tot, Vector3 N, Vector3 P0, float acimaDe, out int qual)
        {
            for (int g = 0; g < tot; g++) { gH[g] = Vector3.Dot(N, gP[g] - P0); gNl[g] = Quaternion.Inverse(gR[g]) * N; }
            float sobra = float.MaxValue; qual = -1;
            for (int a = 0; a < vs.Length; a++)
            {
                int v4 = 4 * vs[a]; float alt = 0f;
                for (int j = 0; j < 4; j++) { int id = lg.vI[v4 + j]; if (id >= 0) alt += lg.vP[v4 + j] * (gH[id] + Vector3.Dot(gNl[id], lg.vD[v4 + j])); }
                if (alt < sobra && alt > acimaDe) { sobra = alt; qual = vs[a]; }
            }
            return sobra;
        }

        /// <summary>25/11/2026 (T26 b31): como <see cref="Sobra"/>, mas um vértice ABAIXO do plano só vale se a face existe ali (1 raio
        /// de 6 cm de cima para baixo no lugar dele): vértice além da borda (fita pendurada na beira da laje, fim da parede) não
        /// conta, senão o osso da beira seria levantado. Até 3 vértices conferidos; sem nenhum vértice válido devolve PELE.</summary>
        float SobraSolida(int[] vs, Larguras lg, int tot, Vector3 N, Vector3 P0)
        {
            float lim = float.NegativeInfinity, s = PELE;
            for (int t = 0; t < 4; t++)
            {
                s = Sobra(vs, lg, tot, N, P0, lim, out int q);
                if (q < 0) return PELE;
                if (s >= -0.001f || t == 3) return s;
                Vector3 w = Vector3.zero; int v4 = 4 * q;
                for (int j = 0; j < 4; j++) { int id = lg.vI[v4 + j]; if (id >= 0) w += lg.vP[v4 + j] * (gP[id] + gR[id] * lg.vD[v4 + j]); }
                custoConsultas++;
                if (Physics.Raycast(w + N * (0.05f - s), -N, 0.06f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return s;
                lim = s + 0.003f;
            }
            return s;
        }

        /// <summary>25/11/2026 (T26 b31): o osso tem apoio mas a fita deitada inteira não cabe (algo rente ao apoio dentro da largura):
        /// acha as faces ao lado com 4 raios rentes ao apoio (para os dois lados da largura e do comprimento) e guarda ponto e normal.
        /// Devolve se achou e se elas não estão dos dois lados (corredor mais estreito que a fita: aí vale a regra do b19).</summary>
        bool Laterais(Cadeia ch, int k, Vector3 pt, Vector3 nS, Vector3 dP)
        {
            var D = dP.normalized; var W = Vector3.Cross(nS, D); var o = pt + nS * (PELE + 0.006f);
            float alc = ch.largoK[k] + PELE + 0.02f; int c = 0;
            for (int i = 0; i < 4; i++)
            {
                var d = i == 0 ? W : i == 1 ? -W : i == 2 ? D : -D;
                custoConsultas++;
                if (!Physics.Raycast(o, d, out var hl, alc, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                for (int j = 0; j < c; j++) if (Vector3.Dot(ch.latN[4 * k + j], hl.normal) < -0.5f) { ch.nLat[k] = 0; return false; }
                ch.latP[4 * k + c] = hl.point; ch.latN[4 * k + c] = hl.normal; c++;
            }
            ch.nLat[k] = c; return c > 0;
        }

        /// <summary>25/11/2026 (T26 b31): o osso <paramref name="k"/> e os dois vizinhos estão na pose em que ele foi medido.</summary>
        static bool Parado(Cadeia ch, int k, int n)
        {
            for (int i = 0; i < 3; i++)
            {
                int j = i == 0 ? k : i == 1 ? k - 1 : k + 1; if (j < 0 || j >= n) continue;
                if ((ch.p[j] - ch.pMed[3 * k + i]).sqrMagnitude > 2.5e-7f || Mathf.Abs(Quaternion.Dot(ch.rw[j], ch.qMed[3 * k + i])) < 0.999999f) return false;
            }
            return true;
        }

        /// <summary>
        /// 25/11/2026 (T26 b31, Eduardo: a fita caída "flutua"): para cada osso com apoio onde a fita deitada cabe e com a orientação
        /// deitada já calculada nesse apoio, mede com os pesos da pele (vértice = soma p_j · (osso_j + R_j · d_j), a pose que vai ser
        /// desenhada) a altura do vértice mais baixo em que o osso pesa mais de 1% acima do plano do apoio, e guarda o raio que deixa
        /// esse vértice a PELE (4 mm) do apoio: raio = altura do osso − altura do vértice + 4 mm. Só contas (nenhuma consulta de
        /// física). Como TODO vértice do osso fica com pelo menos essa sobra, os ossos podem descer juntos sem a pele passar do plano
        /// (deitados, a altura do vértice é a soma p_j · altura do osso_j + constante). Osso parado desde a última medida não mede de novo.
        /// </summary>
        void MedirPele(Cadeia ch)
        {
            int n = ch.p.Length; var lg = medida;
            if (lg == null || lg.vDe == null || ch.rMed == null || ch.deitado == null || ch.rMed.Length != n || ch.nAplic == null || ch.nAplic.Length != n || ch.rw == null || n < 2) { portaMed[8]++; return; }
            int tot = lg.vDe.Length; if (ch.gid0 + n > tot) { portaMed[8]++; return; }
            if (gP == null || gP.Length != tot)
            {
                gP = new Vector3[tot]; gR = new Quaternion[tot]; gH = new float[tot]; gNl = new Vector3[tot];
                for (int g = 0; g < tot; g++) gR[g] = Quaternion.identity;
                foreach (var c2 in cadeias)
                    for (int k2 = 0; k2 < c2.p.Length && c2.gid0 + k2 < tot; k2++)
                    {
                        gP[c2.gid0 + k2] = c2.p[k2];
                        if (c2.rw != null && k2 < c2.rw.Length && (c2.rw[k2].x != 0f || c2.rw[k2].y != 0f || c2.rw[k2].z != 0f || c2.rw[k2].w != 0f)) gR[c2.gid0 + k2] = c2.rw[k2];
                    }
            }
            for (int k2 = 0; k2 < n; k2++) { gP[ch.gid0 + k2] = ch.p[k2]; gR[ch.gid0 + k2] = ch.rw[k2]; }
            if (!ch.perto) return;
            int k0 = quadro % (n - 1);
            for (int i = 0; i < n - 1; i++)
            {
                int k = 1 + (k0 + i) % (n - 1);
                if (ch.apN[k] == Vector3.zero) { portaMed[0]++; ch.rMed[k] = 0f; continue; }   // sem apoio ao alcance: no ar
                // sem as condições do raio medido (sem lugar, avisando levantar, de pé, outro plano): fica o raio do b19, mas a pele é
                // conferida do mesmo jeito e, se passou dos 4 mm do apoio, o osso é empurrado para fora (nunca fica dentro)
                bool soSobe = !ch.apOk[k] || ch.levanta[k] || ch.nAplic[k] == Vector3.zero || Vector3.Dot(ch.nAplic[k], ch.apN[k]) <= MESMO_PLANO;
                if (soSobe) ch.rMed[k] = 0f;
                var vs = lg.vDe[ch.gid0 + k]; if (vs.Length == 0) { portaMed[4]++; ch.rMed[k] = 0f; continue; }
                if ((soSobe || ch.rMed[k] > 0f) && Parado(ch, k, n)) { portaMed[5]++; continue; }
                if (orcamento <= 0) { portaMed[6]++; continue; }   // sem vez neste quadro: fica com o raio que tinha (a ordem roda a cada quadro)
                orcamento--; custoMedidas++;
                Vector3 N = ch.apN[k], P0 = ch.apP[k];
                float sobra = SobraSolida(vs, lg, tot, N, P0); var emp = Vector3.zero;
                if (soSobe) { portaMed[1]++; if (sobra < PELE) emp = N * Mathf.Min(PELE - sobra, ch.largoK[k]); }
                else
                {
                    portaMed[7]++;
                    ch.rMed[k] = Mathf.Clamp(Vector3.Dot(N, ch.p[k] - P0) - sobra + PELE, RAIO_MIN, ch.largoK[k]);
                    for (int j3 = 0; j3 < ch.nLat[k]; j3++)
                    {   // face ao lado (pé de parede, degrau): a pele que chegou a menos de 4 mm dela empurra o osso para longe da face
                        float s2 = SobraSolida(vs, lg, tot, ch.latN[4 * k + j3], ch.latP[4 * k + j3]); portaMed[9]++;
                        if (s2 < PELE) emp += ch.latN[4 * k + j3] * Mathf.Min(PELE - s2, ch.largoK[k]);
                    }
                }
                ch.empurra[k] = emp;
                for (int i2 = 0; i2 < 3; i2++)
                {
                    int j2 = i2 == 0 ? k : i2 == 1 ? k - 1 : k + 1;
                    if (j2 >= 0 && j2 < n) { ch.pMed[3 * k + i2] = ch.p[j2]; ch.qMed[3 * k + i2] = ch.rw[j2]; }
                }
            }
        }

        /// <summary>
        /// 25/11/2026 (T26 b31, só para o teste): pouso por osso. Recebe a folga de <see cref="FolgaPorTrecho"/>; para cada osso (a
        /// raiz não conta: é da pipa) diz se há superfície EMBAIXO a até <paramref name="alcance"/> m (raio para baixo ou contra a
        /// normal em que deita). Com apoio: a folga entra em <paramref name="comApoio"/> (e, se passa de 8 mm, uma linha "ALTO" com
        /// raio usado/medido/b19). Sem apoio: linha "PENDURADO" (fora da conta). Devolve o nº de pendurados.
        /// </summary>
        /// <remarks>b31: o apoio achado só contra a normal em que o osso deita, com essa normal quase horizontal (y &lt;= 0,5), é PAREDE
        /// (fita pendurada encostada): vai para <paramref name="naParede"/> e sai da conta do pouso (linha "PAREDE" se a pele passa
        /// de 8 mm). <paramref name="medidos"/> = ossos desta cauda com raio MEDIDO na pele neste instante.</remarks>
        public int PousoB31(float[] folga, float alcance, List<float> comApoio, List<float> naParede, List<string> linhas, out int medidos)
        {
            Preparar(); medidos = 0;
            int g = 0, pend = 0, alto = 0, tem = 0, nPar = 0; int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length; string nome = ch.conjuntos[0][0].name.Substring(0, 3);
                bool temEst = ch.deitado != null && ch.deitado.Length == n && ch.rMed != null && ch.rMed.Length == n;
                for (int k = 0; k < n; k++, g++)
                {
                    if (k == 0 || folga == null || g >= folga.Length || folga[g] < 0f) continue;
                    var nl = temEst ? ch.nL[k] : Vector3.zero; var p = ch.p[k];
                    if (temEst && ch.rMed[k] > 0f) medidos++;
                    bool ap = Physics.Raycast(p, Vector3.down, out var h, alcance, mask, QT), parede = false;
                    if (!ap && nl != Vector3.zero && Physics.Raycast(p, -nl, out h, alcance, mask, QT)) { ap = true; parede = nl.y <= 0.5f; }
                    if (!ap)
                    {
                        pend++;
                        linhas.Add(string.Format(ci, "PENDURADO {0}_{1:00} p=({2:0.00},{3:0.00},{4:0.00}) sem superfície a {5:0} mm embaixo; pele a {6:0} mm do cenário", nome, k, p.x, p.y, p.z, alcance * 1000f, folga[g] * 1000f));
                        continue;
                    }
                    if (parede) { nPar++; naParede.Add(folga[g]); } else { tem++; comApoio.Add(folga[g]); }
                    if (folga[g] <= 0.008f) continue;
                    if (!parede) alto++;
                    linhas.Add(string.Format(ci, (parede ? "PAREDE " : "ALTO ") + "{0}_{1:00} p=({2:0.00},{3:0.00},{4:0.00}) pele a {5:0} mm; osso a {6:0} mm do apoio (n y {7:0.00}); raio usado {8:0} medido {9:0} largo {10:0} fino {11:0}; {12}/{13}; cabe={14} levanta={15} bloq={16:0.00}s semApoio={17:0.00}s",
                        nome, k, p.x, p.y, p.z, folga[g] * 1000f, h.distance * 1000f, h.normal.y, temEst ? ch.rUso[k] * 1000f : -1f, temEst ? ch.rMed[k] * 1000f : -1f, ch.largoK != null ? ch.largoK[k] * 1000f : -1f, ch.finoK != null ? ch.finoK[k] * 1000f : -1f,
                        temEst && ch.deitado[k] ? "FINO" : "LARGO", temEst && ch.nAplic[k] != Vector3.zero ? "deitada" : "de-pé", temEst && ch.apOk[k] ? "s" : "n", temEst && ch.levanta[k] ? "s" : "n", temEst ? ch.bloqueio[k] : 0f, temEst ? ch.semApoio[k] : 0f));
                }
            }
            linhas.Add(string.Format(ci, "pouso: {0} ossos com apoio a <= {1:0} mm embaixo, {2} deles com a pele a <= 8 mm, {3} altos; {4} pendurados (fora da conta); {5} encostados em parede (fora da conta); ossos com raio MEDIDO na pele: {6}", tem, alcance * 1000f, tem - alto, alto, pend, nPar, medidos));
            return pend;
        }

        void Reiniciar()
        {
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length;
                if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; }
                for (int k = 0; k < n; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; }
            }
            foreach (var ch in cadeias) ch.deitado = null;   // 24/11/2026 (T26 b19): todos de pé, no raio largo
            iniciado = true;
            ultimaRaiz = transform.position;
        }

        void LateUpdate() => Avancar(Time.deltaTime);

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
            int cada = !algum ? 16 : d2 < 30f * 30f ? 1 : d2 < 70f * 70f ? 2 : d2 < 130f * 130f ? 4 : 8;
            if (quadro % cada != 0) return;
            dt = Mathf.Min(acumulado, 0.2f); acumulado = 0f;
            int passos = Mathf.Clamp(Mathf.CeilToInt(dt / PASSO), 1, 4); float h = dt / passos;
            float esc = transform.lossyScale.x;
            long tk0 = System.Diagnostics.Stopwatch.GetTimestamp();   // 24/11/2026 (T26 b19): custo medido
            orcamento = MED_POR_QUADRO;   // 25/11/2026 (T26 b31): vez das medidas da pele deste quadro (no b28 esta atribuição caiu DENTRO do comentário da linha de cima e nunca rodou)
            for (int s = 0; s < passos; s++) foreach (var ch in cadeias) Passo(ch, h, esc);
            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);
            bool pertoQ = false; foreach (var ch in cadeias) pertoQ |= ch.perto;
            if (pertoQ)
            {
                long tk = System.Diagnostics.Stopwatch.GetTimestamp() - tk0;
                custoTicks += tk; custoQuadros++; if (tk > custoPiorTicks) custoPiorTicks = tk;
            }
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
            if (ch.largoK == null || ch.largoK.Length != n)
            {   // sem medida por osso (cauda sem pele no LOD0): como antes
                ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f, ch.rcK, ch.comp);   // 23/11/2026 (T26)
                return;
            }
            // 24/11/2026 (T26 b19): raio LARGO no osso de pé; raio FINO só no osso que JÁ está deitado (orientação aplicada no quadro
            // anterior); o fino misturado só com os dois vizinhos deitados no mesmo plano (o 1º osso depois da raiz nunca: a raiz é da pipa)
            if (ch.deitado == null || ch.deitado.Length != n)
            {
                ch.deitado = new bool[n]; ch.levanta = new bool[n]; ch.semApoio = new float[n]; ch.bloqueio = new float[n];
                ch.rUso = new float[n]; ch.face = new float[n]; ch.nL = new Vector3[n]; ch.nAplic = new Vector3[n];
                ch.rMed = new float[n]; ch.rAnt = new float[n]; ch.apP = new Vector3[n]; ch.apN = new Vector3[n]; ch.apOk = new bool[n]; ch.levAnt = new bool[n];   // b31
                ch.pMed = new Vector3[3 * n]; ch.qMed = new Quaternion[3 * n];
                ch.latP = new Vector3[4 * n]; ch.latN = new Vector3[4 * n]; ch.empurra = new Vector3[n]; ch.nLat = new int[n];
            }
            ch.rUso[0] = ch.largoK[0];
            for (int k = 1; k < n; k++)
            {   // nada de raio fino com um vizinho fora do mesmo plano de apoio (borda de degrau, quina): volta ao largo e espera 0,5 s
                if (ch.deitado[k] && !Vizinhos(ch, k, n)) { ch.deitado[k] = false; ch.bloqueio[k] = BLOQUEIO; }
                ch.rUso[k] = !ch.deitado[k] ? ch.largoK[k] : k == 1 ? ch.finoRK[k] : ch.finoK[k];   // o 1º osso é vizinho da raiz (da pipa): fino rígido
                // 25/11/2026 (T26 b31): com apoio onde a fita cabe, vale o raio MEDIDO na pele (o osso desce até a pele ficar a 4 mm do
                // apoio). Aviso de levantar que mudou (neste osso ou num vizinho) ou apoio perdido: a medida cai e volta o raio do b19.
                // (b31: o aviso de levantar de um vizinho NÃO derruba mais a medida — voltar ao raio largo por 1 quadro jogava o osso
                // 13 cm para cima e a corrente ficava pulando; a medida do quadro seguinte já vê a pose nova e sobe só o que falta.)
                if (!ch.apOk[k]) ch.rMed[k] = 0f;
                // a pele medida a menos de 4 mm de uma face (apoio sem lugar, parede ao lado): o osso é EMPURRADO para fora, sem ganhar velocidade
                if (ch.empurra[k] != Vector3.zero) { ch.p[k] += ch.empurra[k]; ch.prev[k] += ch.empurra[k]; ch.ok[k] = ch.p[k]; ch.empurra[k] = Vector3.zero; }
                if (ch.rMed[k] > 0f) ch.rUso[k] = Mathf.Min(ch.rMed[k], ch.largoK[k]);
                // raio que cresce com o osso baixo: o osso SOBE na hora pela normal do apoio (a varredura do Solida começaria tocando —
                // varredura cega — e não tiraria o osso de lá)
                if (ch.rAnt[k] > 0f && ch.rUso[k] > ch.rAnt[k] + 1e-4f && ch.apN[k] != Vector3.zero)
                {
                    float falta = ch.rUso[k] + 0.001f - Vector3.Dot(ch.apN[k], ch.p[k] - ch.apP[k]);
                    if (falta > 0f) { var sobe = ch.apN[k] * Mathf.Min(falta, ch.largoK[k]); ch.p[k] += sobe; ch.prev[k] += sobe; ch.ok[k] = ch.p[k]; }
                }
                ch.rAnt[k] = ch.rUso[k];
            }
            for (int k = 0; k < n; k++) ch.levAnt[k] = ch.levanta[k];   // b31: o aviso deste quadro vira o "anterior"
            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, PERTO_APOIO, ch.rUso, ch.comp);
            if (!ch.perto)
            {
                for (int k = 0; k < n; k++) { ch.deitado[k] = ch.levanta[k] = false; ch.semApoio[k] = 0f; ch.nL[k] = ch.nAplic[k] = Vector3.zero; ch.apOk[k] = false; ch.apN[k] = Vector3.zero; ch.rMed[k] = 0f; ch.nLat[k] = 0; ch.empurra[k] = Vector3.zero; }
                return;
            }
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            for (int k = 1; k < n; k++)
            {
                if (ch.bloqueio[k] > 0f) ch.bloqueio[k] -= dt;
                ch.apOk[k] = false; ch.apN[k] = Vector3.zero; ch.nLat[k] = 0; bool lat = false;   // b31: o apoio é o deste quadro; lat = sem lugar para a fita inteira, mas com a face ao lado achada
                if (!ch.podeDeitar[k]) continue;
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                var nRef = ch.nL[k] != Vector3.zero ? ch.nL[k] : ch.cn[k];
                bool apoio = false, cabe = false, baixo = false; var nS = Vector3.zero;
                if (nRef != Vector3.zero && dir.sqrMagnitude > 1e-10f)
                {
                    custoConsultas++;
                    if (Physics.Raycast(ch.p[k], -nRef, out var h, ch.largoK[k] + PERTO_APOIO + 0.01f, mask, QT))   // consulta 1: o apoio
                    {
                        apoio = true; nS = h.normal; baixo = h.distance < ch.largoK[k] - 0.005f;
                        var dP = Vector3.ProjectOnPlane(dir, nS);
                        if (dP.sqrMagnitude > 0.25f * dir.sqrMagnitude)   // trecho a menos de 60° da superfície
                        {   // consulta 2: há lugar para a fita deitada — caixa rente ao apoio com a largura inteira e 3/4 de trecho para a
                            // frente e para trás (o osso deitado leva a pele ao longo do plano, não para o osso seguinte que sobe): em vão
                            // mais estreito que a fita, pé de parede ou quina ela NÃO deita (fica no raio largo)
                            float rT = Mathf.Max(0.002f, (ch.rMed[k] > 0f ? ch.rMed[k] : Mathf.Min(ch.finoRK[k], ESP_CABE)) - PELE), m = ch.largoK[k] - PELE, a = 0.75f * Mathf.Max(ch.comp[k], k < n - 1 ? ch.comp[k + 1] : 0f);
                            custoConsultas++;
                            cabe = !Physics.CheckBox(h.point + nS * (rT + PELE), new Vector3(m, rT, a), Quaternion.LookRotation(dP, nS), mask, QT);
                        }
                        if (!cabe && dP.sqrMagnitude > 0.25f * dir.sqrMagnitude) lat = Laterais(ch, k, h.point, nS, dP);   // 25/11/2026 (T26 b31): sem lugar para a fita inteira: acha a face ao lado
                        ch.apP[k] = h.point; ch.apN[k] = nS; ch.apOk[k] = cabe || lat;   // 25/11/2026 (T26 b31): o apoio deste quadro (ponto, normal; a fita deita nele)
                        // assenta: o osso deitado que ficou acima do raio dele desce até o apoio (no máximo 2 cm por quadro), sem ganhar velocidade
                        if ((ch.deitado[k] || ch.rMed[k] > 0f) && (cabe || lat) && h.distance > ch.rUso[k] + 0.002f)   // b31: também o osso de raio medido
                        {
                            var ds = -nRef * Mathf.Min(ASSENTA, h.distance - ch.rUso[k] - 0.001f);
                            ch.p[k] += ds; ch.prev[k] += ds; ch.ok[k] = ch.p[k];
                        }
                    }
                }
                bool quer;   // quer ficar de pé
                if (apoio)
                {
                    ch.semApoio[k] = 0f;
                    quer = !cabe && !baixo && !lat;     // sem lugar e já afastado (raio largo): pode ficar de pé
                    if (!quer || !ch.levanta[k]) ch.nL[k] = nS;
                    if (ch.deitado[k] && !cabe) { ch.deitado[k] = false; ch.bloqueio[k] = BLOQUEIO; }
                    else if (!ch.deitado[k] && cabe && ch.bloqueio[k] <= 0f && !ch.levanta[k] && ch.nAplic[k] != Vector3.zero && Vector3.Dot(ch.nAplic[k], nS) > MESMO_PLANO && Vizinhos(ch, k, n))
                        ch.deitado[k] = true;   // orientação deitada já aplicada nesta normal e os dois vizinhos deitados no mesmo plano: raio fino a partir do próximo quadro
                }
                else
                {
                    ch.semApoio[k] += dt;
                    // a espera de 0,2 s só vale no ar: sem apoio e com outra coisa ao alcance (a borda do degrau, a parede), raio largo já
                    quer = !ch.deitado[k] || ch.semApoio[k] > T_SEM_APOIO || ch.cn[k] != Vector3.zero;
                    if (quer && ch.deitado[k]) { ch.deitado[k] = false; ch.bloqueio[k] = BLOQUEIO; }   // raio largo no próximo quadro; 0,5 s sem deitar de novo
                }
                // só levanta um quadro depois de avisar: os vizinhos já saíram do raio fino misturado e este osso já está no raio largo
                if (quer && ch.levanta[k]) ch.nL[k] = Vector3.zero;
                ch.levanta[k] = quer;
                if (ch.deitado[k]) custoDeitados++;
            }
        }

        void Aplicar(Cadeia ch)
        {
            int n = ch.p.Length; var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != n) ch.rw = new Quaternion[n];
            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                var restW = rot * ch.restDir[k];
                var q = dir.sqrMagnitude > 1e-10f && restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dir) : Quaternion.identity;
                var R = q * (rot * ch.restRot[k]);
                // 23/11/2026 (T26): encostada (ou com a borda da fita a menos da meia-largura de algo), a fita gira no próprio eixo e deita
                // na superfície — de lado, a borda entrava no chão/parede
                if (ch.largoK != null && ch.nAplic != null && ch.nAplic.Length == n)
                {   // 24/11/2026 (T26 b19): osso apoiado deita — comprimento e largura (o eixo medido NESTE osso) no plano da superfície;
                    // o mesmo lado para cima que o osso anterior (as torções se cancelam na pele entre os dois)
                    ch.nAplic[k] = Vector3.zero;
                    var nS = ch.nL[k > 0 ? k : Mathf.Min(1, n - 1)]; var ex = ch.eixoK[k];   // a raiz deita como o osso seguinte
                    if (ch.perto && nS != Vector3.zero && ex != Vector3.zero && restW.sqrMagnitude > 1e-10f && dir.sqrMagnitude > 1e-10f)
                    {
                        var dP = Vector3.ProjectOnPlane(dir, nS);
                        // trecho quase em pé sobre o apoio (o osso seguinte sobe o degrau): deita ao longo do trecho anterior, ou de qualquer
                        // direção do plano — o osso que está baixo NUNCA fica de pé (era a largura descendo 50 mm no piso ao pé do degrau)
                        if (dP.sqrMagnitude <= 0.03f * dir.sqrMagnitude && k > 0) dP = Vector3.ProjectOnPlane(ch.p[k] - ch.p[k - 1], nS);
                        if (dP.sqrMagnitude <= 1e-8f) dP = Vector3.ProjectOnPlane(Mathf.Abs(nS.y) < 0.9f ? Vector3.up : Vector3.right, nS);
                        {
                            var dN = dP.normalized; var qP = Quaternion.FromToRotation(restW, dN);
                            var alvoW = Vector3.Cross(nS, dN); var wP = Vector3.ProjectOnPlane(qP * (rot * ex), dN);
                            if (wP.sqrMagnitude > 1e-6f)
                            {
                                float f = k > 0 && ch.nAplic[k - 1] != Vector3.zero ? ch.face[k - 1] : (Vector3.Dot(wP, alvoW) < 0f ? -1f : 1f);
                                R = Quaternion.AngleAxis(Vector3.SignedAngle(wP, alvoW * f, dN), dN) * (qP * (rot * ch.restRot[k]));
                                ch.nAplic[k] = nS; ch.face[k] = f;
                            }
                        }
                    }
                }
                if (ch.largoK == null && ch.perto && ch.cn != null && dir.sqrMagnitude > 1e-10f)   // b19: só na cauda sem medida por osso (como antes)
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
            MedirPele(ch);   // 25/11/2026 (T26 b31): raio do osso apoiado para o próximo quadro, medido na pose que vai ser desenhada
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                if (s < desenhado.Length && !desenhado[s]) continue;   // LOD fora da tela: ossos ficam (ele não aparece)
                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++) ossos[k].SetPositionAndRotation(ch.p[k], ch.rw[k]);
            }
        }
    }
}
