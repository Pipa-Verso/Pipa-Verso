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
            /// <summary>01/12/2026 (bug 12): comprimento da cadeia (espaço da pipa) e fase própria do tremor (cada fita bate no seu tempo).</summary>
            public float total, fase;
            /// <summary>07/12/2026 (item 12): a cadeia foi cortada no osso <c>corte</c> (dele até a ponta saiu; −1 = inteira).</summary>
            public int corte = -1;
            /// <summary>07/12/2026: escala original de cada osso (por LOD), para devolver a cauda inteira no relançamento.</summary>
            public Vector3[][] escala0;
            /// <summary>11/12/2026 (item 3): comprimento de cada trecho na pose do modelo (o L é este × <see cref="FatorComprimento"/>).</summary>
            public float[] L0;
        }

        // ------------------------------------------------------------ 11/12/2026 (pedido 11/12, item 3: "opção de aumentar o tamanho dela")
        // O tamanho da rabiola comprado na loja (curta 14, média 21, longa 30 laços) vale também na cauda com física das pipas-modelo:
        // cada trecho de cada cadeia fica com o comprimento do modelo × fator (14/21, 1 ou 30/21); a cauda fica mais curta ou mais
        // comprida de verdade no céu (as fitas desenhadas acompanham a corrente).
        /// <summary>Maior fator aceito (longa = 30/21).</summary>
        public const float FATOR_MAX = 30f / 21f;
        float fatorComp = 1f;
        /// <summary>11/12/2026 (item 3): comprimento da cauda em relação ao modelo (1 = como foi aprovada; curta 14/21, longa 30/21).</summary>
        public float FatorComprimento
        {
            get => fatorComp;
            set
            {
                float f = Mathf.Clamp(value, 0.3f, FATOR_MAX);
                if (Mathf.Abs(f - fatorComp) < 1e-4f) return;
                fatorComp = f;
                if (pronto) { AplicarFator(); iniciado = false; }   // a cauda renasce já no tamanho novo
            }
        }

        void AplicarFator()
        {
            foreach (var ch in cadeias)
            {
                if (ch.L0 == null) ch.L0 = (float[])ch.L.Clone();
                ch.total = 0f;
                for (int k = 0; k < ch.L.Length; k++) { ch.L[k] = ch.L0[k] * fatorComp; ch.total += ch.L[k]; }
            }
        }

        // ------------------------------------------------------------ 07/12/2026 (reformulação do combate, item 12): cauda cortada
        // Uma linha esticada encostando na cauda de uma pipa-modelo corta a cadeia no osso do contato: o pedaço de lá até a ponta sai
        // caindo com física (PedacoRabiola, com a forma e a velocidade de agora) e os ossos cortados encolhem a quase zero no ponto do
        // corte (a malha com pele some dali para a ponta, sem alterar a malha). As cadeias-filhas presas no pedaço saem junto. A física
        // passa a mover só o que sobrou. Pipa nova no ar (Pipa.Lancar) = cauda inteira de novo (RestaurarCauda).
        const float ESC_CORTADO = 1e-4f;
        /// <summary>Quantas cadeias foram cortadas nesta cauda (diagnóstico/teste).</summary>
        public int Cortes { get; private set; }
        int N(Cadeia ch) => ch.corte > 0 ? ch.corte : ch.p.Length;

        /// <summary>Fração (0..1) do comprimento das cadeias presas na pipa que sobrou (a estabilidade acompanha).</summary>
        public float FracaoRestante
        {
            get
            {
                Preparar(); float tot = 0f, resta = 0f;
                foreach (var ch in cadeias)
                {
                    if (ch.pai >= 0) continue;
                    for (int k = 1; k < ch.L.Length; k++) { tot += ch.L[k]; if (ch.corte < 0 || k < ch.corte) resta += ch.L[k]; }
                }
                return tot > 1e-5f ? resta / tot : 1f;
            }
        }

        /// <summary>
        /// A linha <paramref name="linha"/> (<paramref name="nl"/> pontos, mundo) encostou a menos de <paramref name="raio"/> m de alguma
        /// cadeia? Corta a primeira encostada no osso mais perto do contato. Devolve se cortou (e onde, em <paramref name="ponto"/>).
        /// </summary>
        public bool CortarSeEncostar(Vector3[] linha, int nl, float raio, out Vector3 ponto)
        {
            ponto = default;
            Preparar();
            if (!iniciado || cadeias.Count == 0 || nl < 2) return false;
            for (int c = 0; c < cadeias.Count; c++)
            {
                var ch = cadeias[c];
                int n = N(ch);
                if (n < 3) continue;
                // caixa da cadeia antes da conta fina
                var cx = new Bounds(ch.p[0], Vector3.zero);
                for (int k = 1; k < n; k++) cx.Encapsulate(ch.p[k]);
                cx.Expand(raio * 2f + Mathf.Max(0f, ch.meia));
                bool perto = false;
                for (int i = 0; i < nl && !perto; i++) perto = cx.Contains(linha[i]);
                if (!perto)
                {
                    var lx = new Bounds(linha[0], Vector3.zero); for (int i = 1; i < nl; i++) lx.Encapsulate(linha[i]);
                    if (!lx.Intersects(cx)) continue;
                }
                float melhor = raio + Mathf.Max(0f, ch.meia); int idx = -1;
                for (int i = 0; i + 1 < nl; i++)
                    for (int k = 1; k < n; k++)
                    {
                        ObstaculosPipa.PontosMaisPerto(linha[i], linha[i + 1], ch.p[k - 1], ch.p[k], out var a, out var b, out _);
                        float d = Vector3.Distance(a, b);
                        if (d < melhor) { melhor = d; idx = k; ponto = b; }
                    }
                if (idx < 0) continue;
                if (CortarCadeia(c, Mathf.Max(1, idx))) return true;
            }
            return false;
        }

        bool CortarCadeia(int c, int idx)
        {
            var ch = cadeias[c];
            int n = N(ch);
            if (idx >= n - 1 && n > 2) idx = n - 2;   // sempre sai um pedaço de pelo menos 2 pontos
            if (idx < 1 || n - idx < 2) return false;
            float largura = Mathf.Clamp(2f * ch.meia, 0.008f, 0.08f);
            var cor = corFitas ?? new Color(0.85f, 0.85f, 0.82f);
            PedacoRabiola.Criar(ch.p, ch.prev, idx, n, hAnt > 0f ? hAnt : PASSO, Pipa.MaterialLit(cor), largura, cor, cor, vento);
            GuardarEscalas(ch);
            ch.corte = idx;
            // filhas presas no pedaço que saiu: saem inteiras
            for (int f = 0; f < cadeias.Count; f++)
            {
                var fi = cadeias[f];
                if (fi.pai == c && fi.osPai >= idx && fi.corte != 0) { GuardarEscalas(fi); if (fi.p.Length >= 2) PedacoRabiola.Criar(fi.p, fi.prev, 0, N(fi), hAnt > 0f ? hAnt : PASSO, Pipa.MaterialLit(cor), largura, cor, cor, vento); fi.corte = 0; }
            }
            if (presa == ch && presaIdx >= idx) Soltar();
            Cortes++;
            return true;
        }

        static void GuardarEscalas(Cadeia ch)
        {
            if (ch.escala0 != null) return;
            ch.escala0 = new Vector3[ch.conjuntos.Count][];
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                var o = ch.conjuntos[s]; ch.escala0[s] = new Vector3[o.Length];
                for (int k = 0; k < o.Length; k++) ch.escala0[s][k] = o[k].localScale;
            }
        }

        /// <summary>Cauda inteira de novo (pipa nova no ar).</summary>
        public void RestaurarCauda()
        {
            foreach (var ch in cadeias)
            {
                if (ch.corte < 0) continue;
                ch.corte = -1;
                if (ch.escala0 != null)
                    for (int s = 0; s < ch.conjuntos.Count && s < ch.escala0.Length; s++)
                        for (int k = 0; k < ch.conjuntos[s].Length; k++) ch.conjuntos[s][k].localScale = ch.escala0[s][k];
            }
            fitas?.Visivel(true);
            if (iniciado) Reiniciar();
        }

        /// <summary>Ossos cortados: encolhem a quase zero no ponto do corte (pai encolhido leva os filhos junto; sem pai na cadeia, cada um).</summary>
        void AplicarCortados(Cadeia ch, Transform[] ossos, int s)
        {
            int n = ossos.Length, c0 = ch.corte;
            var ondeCorte = c0 > 0 ? ch.p[c0 - 1] : ch.p[0];
            for (int k = c0; k < n; k++)
            {
                var o = ossos[k];
                bool filhoDoAnterior = k > c0 && o.parent == ossos[k - 1];
                if (filhoDoAnterior) continue;   // já encolheu com o pai
                if (k > 0 && o.parent == ossos[k - 1] && k == c0) { o.localScale = Vector3.one * ESC_CORTADO; o.position = ondeCorte; continue; }
                o.localScale = Vector3.one * ESC_CORTADO; o.position = ondeCorte;
            }
        }
        /// <summary>Por LOD (mesma ordem dos conjuntos de ossos): as malhas com pele dele. Só se mexe nos ossos do LOD desenhado.</summary>
        readonly List<SkinnedMeshRenderer[]> peles = new List<SkinnedMeshRenderer[]>();
        bool[] desenhado = new bool[0], antes = new bool[0];
        readonly List<Cadeia> cadeias = new List<Cadeia>();
        bool pronto, iniciado;
        float acumulado;
        Vector3 ultimaRaiz;
        // ---- 01/12/2026 (bug 12): cauda viva no vento (Vento.Tremor/Turbulencia), cálculo por tempo e cauda que já nasce esticada
        /// <summary>Relógio do tremor (s, soma dos passos) e o passo anterior (Verlet com passo que muda de tamanho).</summary>
        float relogio, hAnt = -1f;
        /// <summary>De quanto em quanto tempo (s) a cauda é calculada: na tela, pela distância da câmera (até 30 m todo quadro;
        /// até 70 m 30/s; até 130 m 20/s; além 15/s — em qualquer fps); fora da tela 4/s.</summary>
        const float INTERVALO_70 = 1f / 30f, INTERVALO_130 = 1f / 20f, INTERVALO_LONGE = 1f / 15f, INTERVALO_FORA = 0.25f;
        /// <summary>Ao (re)montar: quanto tempo (s) de vento é calculado de uma vez, em passos de AQUECER_PASSO s (a cauda aparece já
        /// esticada pelo vento, e não na pose do Blender, pendurada).</summary>
        const float AQUECER = 0.6f, AQUECER_PASSO = 1f / 30f;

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
            // 01/12/2026 (bug 12): comprimento de cada cadeia e fase própria do tremor (a pipa sorteia uma; cada fita sai defasada)
            // 11/12/2026 (item 3): comprimento = o do modelo × FatorComprimento (tamanho da rabiola comprado na loja)
            AplicarFator();
            float faseBase = Vento.FaseNovaCauda();
            for (int c = 0; c < cadeias.Count; c++) cadeias[c].fase = faseBase + c * 1.7f;
            // as malhas se mexem além da caixa importada: aumenta a caixa (senão some na borda da tela)
            float maior = 0f;
            foreach (var ch in cadeias) { float s = 0f; foreach (var l in ch.L0) s += l; maior = Mathf.Max(maior, s * FATOR_MAX); }   // 11/12 (item 3): cabe a longa
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var b = smr.localBounds; float e = maior / Mathf.Max(1e-4f, smr.rootBone != null ? smr.rootBone.lossyScale.x / transform.lossyScale.x : 1f);
                b.Expand(e * 2f); smr.localBounds = b; smr.updateWhenOffscreen = false;
            }
            PrepararFitas();   // 26/11/2026 (T05)
        }

        // ------------------------------------------------------------ 26/11/2026 (T05): rabiola do modelo desenhada com FITAS
        // Eduardo (APROVADO): "Todas as rabiolas do jogo, nas pipas, nas lojas, tudo". Nas pipas-modelo cuja cauda é uma rabiola (linha
        // + tiras de sacola: PipasModelos.CorRabiolaModelo) a física da cadeia continua a mesma; a malha com pele sai e as fitas
        // (RabiolaFitas) são desenhadas ao longo da cadeia. As outras caudas (fitas, rabos, biruta) ficam como estão (lei de 28/10).
        Color? corFitas;
        RabiolaFitas fitas;
        Cadeia cadeiaFitas;
        Vector3[] fitasCorte;
        bool fitasDesenhou;

        /// <summary>Chamar logo depois de pôr o componente: a cauda deste modelo é uma rabiola, e as fitas vão na cor <paramref name="cor"/>.</summary>
        public void UsarFitas(Color cor) { corFitas = cor; if (pronto && fitas == null) PrepararFitas(); }

        /// <summary>A rabiola deste modelo está desenhada com as fitas.</summary>
        public bool ComFitas => fitas != null;

        void PrepararFitas()
        {
            if (!corFitas.HasValue || fitas != null || cadeias.Count == 0) return;
            float melhor = -1f, esc = transform.lossyScale.x;
            foreach (var ch in cadeias)
            {
                if (ch.pai >= 0) continue;
                float s = 0f; foreach (var l in ch.L0 ?? ch.L) s += l * esc;
                if (s > melhor) { melhor = s; cadeiaFitas = ch; }
            }
            if (cadeiaFitas == null) return;
            fitas = RabiolaFitas.Criar(transform, corFitas.Value, melhor * FATOR_MAX + 0.5f);   // 11/12/2026 (item 3): cabe a rabiola longa
            if (fitas == null) { cadeiaFitas = null; Debug.LogError("[Rabiola] pipa-modelo sem o modelo de fitas (Rabiola_Fitas sem Read/Write?)"); }
            else
            {
                fitas.gameObject.name = "Cauda_RabiolaFitas";   // "Cauda": o ícone da vitrine esconde (VitrinePrevia) como escondia a malha
                foreach (var t in fitas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            }
            // a malha antiga da rabiola (linha + tiras/laços, nos 3 LODs) sai SEMPRE (03/12/2026, Eduardo: "exclui essa merda desses laços")
            foreach (var arr in peles)
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    if (Application.isPlaying) Destroy(arr[i]); else DestroyImmediate(arr[i]);
                    arr[i] = null;
                }
        }

        void DesenharFitas()
        {
            if (fitas == null || cadeiaFitas == null) return;
            var p = cadeiaFitas.p;
            int nf = N(cadeiaFitas);
            if (nf < p.Length)
            {
                // 07/12/2026 (item 12): rabiola do modelo cortada — fitas só até o corte
                if (nf < 2) { fitas.Visivel(false); fitasDesenhou = true; return; }
                if (fitasCorte == null || fitasCorte.Length != nf) fitasCorte = new Vector3[nf];
                System.Array.Copy(p, fitasCorte, nf); p = fitasCorte;
            }
            fitas.Desenhar(p, vento != null && !pousada ? AmostraVento(p[0]) : Vector3.zero);
            fitasDesenhou = true;
        }

        /// <summary>01/12/2026 (bug 12): vento do mundo no ponto, com a turbulência miúda (Vento.Turbulencia).</summary>
        Vector3 AmostraVento(Vector3 p) { var w = vento.Amostra(p); return w + vento.Turbulencia(p, w); }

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
            ultimaRaiz = transform.position;
            hAnt = -1f;
            // 01/12/2026 (bug 12): no vento, a cauda (re)montada já nasce esticada — AQUECER s de vento de uma vez. Antes nascia na pose
            // do Blender (pendurada) toda vez que o corpo da pipa remontava perto da câmera e levava ~1 s para esticar. Os lugares
            // livres (ok) ficam os da pose: o primeiro Chao confere o caminho até onde a cauda foi (nada entra no cenário)
            if (vento != null && !pousada && cadeias.Count > 0)
            {
                float esc = transform.lossyScale.x;
                int passos = Mathf.CeilToInt(AQUECER / AQUECER_PASSO);
                for (int s = 0; s < passos; s++) { foreach (var ch in cadeias) Passo(ch, AQUECER_PASSO, esc); hAnt = AQUECER_PASSO; relogio += AQUECER_PASSO; }
            }
        }

        void LateUpdate() => Avancar(Time.deltaTime);

        /// <summary>Avança a física <paramref name="dt"/> s (o LateUpdate chama todo quadro; a prova em modo de edição chama direto, com <paramref name="sempre"/>).</summary>
        public void Avancar(float dt, bool sempre = false)
        {
            Preparar();
            if (cadeias.Count == 0) { enabled = false; return; }
            // teleporte: volta a pendurar (01/12/2026: já esticada no vento) e os ossos vão para a pose nova neste mesmo quadro
            if (!iniciado || (transform.position - ultimaRaiz).sqrMagnitude > 25f) { Reiniciar(); acumulado = Mathf.Max(acumulado, INTERVALO_FORA); }
            ultimaRaiz = transform.position;
            // longe da câmera calcula menos vezes (o passo acumula); a forma continua certa, só menos suave
            acumulado += dt;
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
            if (fitas != null) algum |= !fitasDesenhou || fitas.NaTela;   // 26/11 (T05): a malha que aparece é a das fitas
            // 01/12/2026 (bug 12): por TEMPO, não por quadro — antes 1 quadro em 2/4/8 (16 fora da tela): a mais de 130 m a cauda andava
            // 7,5 vezes por segundo a 60 fps e 3,75 a 30 fps, aos trancos. Agora, na tela, pelo menos 15 vezes por segundo em qualquer fps
            float intervalo = !algum ? INTERVALO_FORA : d2 < 30f * 30f ? 0f : d2 < 70f * 70f ? INTERVALO_70 : d2 < 130f * 130f ? INTERVALO_130 : INTERVALO_LONGE;
            if (acumulado < intervalo * 0.999f) return;
            dt = Mathf.Min(acumulado, 0.2f); acumulado = 0f;
            if (dt <= 1e-5f) return;
            int passos = Mathf.Clamp(Mathf.CeilToInt(dt / PASSO), 1, 4); float h = dt / passos;
            float esc = transform.lossyScale.x;
            for (int s = 0; s < passos; s++) { foreach (var ch in cadeias) Passo(ch, h, esc); hAnt = h; relogio += h; }
            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);
            DesenharFitas();   // 26/11 (T05)
        }

        void Passo(Cadeia ch, float h, float esc)
        {
            int n = N(ch);   // 07/12/2026: cadeia cortada = só os pontos que sobraram
            if (n < 2) return;
            // ponta presa: na pipa ou no ponto da cadeia-mãe (mesmo deslocamento do modelo)
            if (ch.pai < 0) ch.p[0] = transform.TransformPoint(ch.rest[0]);
            else { var m = cadeias[ch.pai]; ch.p[0] = m.p[ch.osPai] + transform.TransformVector(ch.rest[0] - m.rest[ch.osPai]); }
            ch.prev[0] = ch.p[0];
            // 01/12/2026 (bug 12): o vento (com a turbulência miúda) é amostrado no começo e na ponta da cadeia e interpolado no meio
            // (antes uma Amostra por ponto: o vento grande nem muda ao longo de uma fita); e cada ponto leva o tremor da cauda
            // (Vento.Tremor: a onda que corre da raiz para a ponta). Velocidade pelo passo anterior (o tamanho do passo muda)
            bool comVento = vento != null && !pousada;   // 23/11/2026 (T26): pousada = sem vento
            Vector3 w0 = Vector3.zero, w1 = Vector3.zero;
            if (comVento) { w0 = AmostraVento(ch.p[1]); w1 = n > 2 ? AmostraVento(ch.p[n - 1]) : w0; }
            float hv = hAnt > 0f ? hAnt : h, total = ch.total * esc, s = 0f;
            for (int k = 1; k < n; k++)
            {
                var p = ch.p[k]; var vel = (p - ch.prev[k]) / hv;
                s += ch.L[k] * esc;
                var w = comVento ? (n > 2 ? Vector3.Lerp(w0, w1, (k - 1f) / (n - 2f)) : w0) : Vector3.zero;
                var a = (w - vel) * ARRASTO + G;
                if (comVento) a += Vento.Tremor(w - vel, s, total, relogio, ch.fase);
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

        void Aplicar(Cadeia ch)
        {
            int nTot = ch.p.Length, n = N(ch); var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != nTot) ch.rw = new Quaternion[nTot];
            if (n < 2)
            {
                for (int s = 0; s < ch.conjuntos.Count; s++) if (s >= desenhado.Length || desenhado[s]) AplicarCortados(ch, ch.conjuntos[s], s);
                return;
            }
            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n; k++)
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
                if (ch.corte >= 0) AplicarCortados(ch, ossos, s);   // 07/12/2026
            }
        }
    }
}
