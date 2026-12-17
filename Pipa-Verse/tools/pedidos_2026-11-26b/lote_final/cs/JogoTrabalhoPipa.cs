using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 21/10/2026 (Eduardo, print 114716: "Aqui precisa ter animação dele passando a cola na pipa, não tem animação nenhuma em
    /// nenhum momento que ele está arrumando ou fazendo as pipas, precisa fazer todas as animações no Blender").
    /// Animações de trabalho na pipa feitas à mão no Blender (T15_anim_pipas, Animacoes/Blender/APROVAR_t15_trabalho_pipa_2026-10-21.blend;
    /// entram aqui SÓ depois da aprovação do Eduardo): o jogador agacha no lugar de trabalho (pés em <see cref="TrabalhoPipa.lugar"/>)
    /// e a pose calculada (PoseCalculadaGenies) anda junto com o progresso do "segure E" — soltou o E, a animação para no quadro.
    /// Resources: pose_&lt;clipe&gt;.json (corpo), &lt;clipe&gt;_objetos.json (objetos por quadro no referencial dos pés: x direita,
    /// y cima, z frente; 8 números por objeto: posição, quatérnion, escala; "formas" = peso da forma colado do remendo; "linhas" =
    /// pontos da linha por quadro; "fio" = fio de cola; "fica" = o que fica na pipa no fim) e TrabalhoPipa/&lt;objeto&gt; (malhas).
    /// </summary>
    public partial class Jogo
    {
        class TrabalhoPipa
        {
            public string clipe; public Vector3 lugar; public Vector3 frente;
            /// <summary>28/10: onde os pés ficaram no Blender em relação ao lugar original (x = direita, z = frente do jogador), nas
            /// ações em que o avatar inteiro foi movido (mover_avatar) e o osso Hips ficou no corpo-base — os objetos da ação estão no
            /// referencial desses pés. Medido: cortar_varetas (AV_D 0,06 / −0,43), amarrar_cruz (AV_D 0,06 / −0,38), simbolo (DL_PES −0,30),
            /// cola_aba (armacao_folha × Armacao da Bancada: 0,30 / 0,036). As 3 da 2.1, a rabiola e as da laje: 0 (deslocamento no Hips).</summary>
            public Vector3 pes;
            /// <summary>false = animação ainda não aprovada/exportada: o "segure E" fica como antes (sem animação).</summary>
            public bool ligada = true;
            /// <summary>laje da Resenha: o lugar anda junto com o rasgo da pipa do jogador (pipa no caixote).</summary>
            public bool laje;
            /// <summary>false = o que fica na pipa não é assentado no papel nem virado (a folha da cortar_papel já termina no lugar).</summary>
            public bool assentar = true;
            /// <summary>30/10 (pontos 2 e 5 do Eduardo): objetos que o avatar LARGA no engradado no fim (tesoura, tubo de cola): ficam
            /// parados onde a animação os deixou até a próxima ação (ou até a bancada ser desfeita).</summary>
            public string[] largados;
            /// <summary>Quadro em que o fio de cola some (o papel de seda assentou por cima dele); −1 = fica até o fim.</summary>
            public int fioSome = -1;
            /// <summary>31/10 (Eduardo, opção a): quadro em que a mão solta os largados; dali em diante eles viram física (Rigidbody +
            /// BoxCollider justo, velocidade herdada da mão), caem e assentam no chão/engradado; −1 = ficam parados onde a animação deixou.</summary>
            public int soltaLargados = -1;
            public TrabalhoPipa(string c, Vector3 p, Vector3 f) { clipe = c; lugar = p; frente = f; }
            public TrabalhoPipa(string c, Vector3 p, Vector3 f, float direita, float frenteM) : this(c, p, f) { pes = new Vector3(direita, 0f, frenteM); }
        }

        /// <summary>Pés do jogador no trabalho: lugar + deslocamento dos pés da ação (no referencial do jogador) + desvio do rasgo na laje.</summary>
        Vector3 LugarDe(TrabalhoPipa t) => t.lugar + Quaternion.LookRotation(t.frente, Vector3.up) * t.pes + (t.laje ? desvioLaje : Vector3.zero);

        [System.Serializable] class LinhaTrabalho { public string nome; public int pontos; public float raio; public float largura; public float[] cor; public float[] q; }
        [System.Serializable] class FormaTrabalho { public string nome; public float[] pesos; }
        [System.Serializable] class DadosObjetosTrabalho
        {
            public int quadros; public string[] nomes; public float[] q; public float[] fio; public int fio0, fio1;
            public LinhaTrabalho[] linhas; public FormaTrabalho[] formas; public string[] fica;
        }

        // lugares medidos por raio no jogo (21/10): oficina = lado +X do engradado da pipa; laje = ao lado da pipa deitada no piso
        static readonly Vector3 LUGAR_OFICINA = new Vector3(-21.70f, -0.08f, 46.70f);
        static readonly Vector3 LUGAR_LAJE = new Vector3(-25.707f, 5.78f, 51.555f);     // (setup_laje.py; ver laje_lugar.json)

        /// <summary>30/10 (Eduardo, ponto 3, opção A): a amarrar_cruz aprovada amarra a cruz 15,9 cm mais perto do jogador e 3,0 cm
        /// à esquerda dele que a cruz da Bancada. As varetas da animação deslizaram no próprio eixo (62 cm a 1/3, 52 cm no meio) e
        /// a Bancada das etapas Cruz/Armacao/Papel/Cabresto anda junto (<see cref="DESLOC_BANCADA"/>); os pés das animações feitas
        /// em cima dessas etapas andam o mesmo (direita −0,030 m, frente −0,159 m). Medido no Blender (amarrar_cruz_deslize.json):
        /// nós da animação (3,6199; 47,6797) × nós da Bancada (3,5900; 47,5210).</summary>
        const float BD_DIR = -0.0299f, BD_FR = -0.1587f;
        /// <summary>O mesmo deslocamento no mundo (frente do jogador na bancada = −X, direita = +Z).</summary>
        static readonly Vector3 DESLOC_BANCADA = new Vector3(-BD_FR, 0f, BD_DIR);

        /// <summary>Rótulo do "segure E" (exatamente como está no código do Cap. 2) → animação.</summary>
        static readonly Dictionary<string, TrabalhoPipa> TRABALHOS = new Dictionary<string, TrabalhoPipa>
        {
            // 2.1 — conserto da encomenda (JogoCapitulo2.Conserto)
            { "passar a cola na lateral da parte rasgada", new TrabalhoPipa("pose_t15_cola_rasgo_oficina", LUGAR_OFICINA, Vector3.left) },
            { "colar o remendo", new TrabalhoPipa("pose_t15_remendo_oficina", LUGAR_OFICINA, Vector3.left) },
            { "amarrar a linha solta na ponta da vareta", new TrabalhoPipa("pose_t15_amarrar_ponta_oficina", LUGAR_OFICINA, Vector3.left) },
            // 2.2 — construção (JogoCapitulo2Construcao.Construcao / PassarCola)
            { "cortar as varetas no risco", new TrabalhoPipa("pose_t15_cortar_varetas", LUGAR_OFICINA, Vector3.left, 0.43f, 0.06f) },
            { "amarrar as varetas em cruz", new TrabalhoPipa("pose_t15_amarrar_cruz", LUGAR_OFICINA, Vector3.left, 0.38f, 0.06f) },
            { "amarrar as três varetas no meio", new TrabalhoPipa("pose_t15_amarrar_cruz", LUGAR_OFICINA, Vector3.left, 0.38f, 0.06f) },
            // 29/10: cortar_papel (reexportada 29/10 01:49, 285 quadros, ordem do Eduardo). Pés medidos: a armação da animação no
            // quadro 0 cai exatamente na Armacao da Bancada com 0,42 / 0,036. O fim volta à pose do quadro 0 (0,0 mm) e fica a 1 mm
            // do começo da cola_aba: sem snap; a folha (fica) não é assentada nem virada (fica embaixo das varetas, como na cola_aba).
            { "cortar o papel com sobra para a aba", new TrabalhoPipa("pose_t15_cortar_papel", LUGAR_OFICINA, Vector3.left, 0.42f + BD_DIR, 0.036f + BD_FR) { assentar = false, largados = new[] { "tesoura", "tesoura_b" }, soltaLargados = 329 } },   // 329 = F_SOLTA da cortar v7
            { "passar cola na aba", new TrabalhoPipa("pose_t15_cola_aba", LUGAR_OFICINA, Vector3.left, 0.30f + BD_DIR, 0.036f + BD_FR) },
            { "amarrar as tiras da rabiola", new TrabalhoPipa("pose_t15_rabiola", LUGAR_OFICINA, Vector3.left, 0f, 0f) },   // 30/10 (aprovada): a rabiola nova já sai da ponta da pipa no lugar novo; os pés ficam no lugar
            // 2.3 — assinatura (JogoCapitulo2Assinatura.ColarSimbolo): pés 30 cm à direita (simbolo.py, DL_PES = −0,30)
            { "recortar o papel de seda e colar o símbolo", new TrabalhoPipa("pose_t15_simbolo", LUGAR_OFICINA, Vector3.left, 0.30f + BD_DIR, BD_FR) },   // 30/10: fica o símbolo aprovado em 29/10 (tesoura na mão no fim, sem fioSome)
            // Resenha na laje (JogoCapitulo2Resenha.ConsertoLaje): pipa em cima do caixote (CaixoteNaLaje)
            { "passar cola em volta do rasgo", new TrabalhoPipa("pose_t15_cola_rasgo_laje", LUGAR_LAJE, Vector3.right) { laje = true } },
            // 30/10 (ponto 4 do Eduardo): o remendo é colado de cócoras com a pipa NO MESMO CAIXOTE da cola (sem salto entre as duas)
            { "colar o remendo de papel de seda", new TrabalhoPipa("pose_t15_remendo_laje", LUGAR_LAJE, Vector3.right) { laje = true } },
        };

        /// <summary>Quanto cada etapa da Bancada() desce até encostar no engradado (medido na malha do jogo, setup_montagem.py:
        /// o jogo punha o ponto mais baixo 6,3 cm acima do topo do engradado — as varetas flutuavam).</summary>
        static readonly Dictionary<string, float> QUEDA_BANCADA = new Dictionary<string, float>
        {
            { "Soltas", 0.0691f }, { "Cruz", 0.0704f }, { "Armacao", 0.0696f }, { "Papel", 0.0782f }, { "Cabresto", 0.0752f },
        };

        class TrabalhoTocando
        {
            public TrabalhoPipa t; public int nq; public DadosObjetosTrabalho dados;
            public readonly List<Transform> objs = new List<Transform>();
            public readonly List<SkinnedMeshRenderer> formas = new List<SkinnedMeshRenderer>();
            public readonly List<Mesh> linhas = new List<Mesh>(); public readonly List<GameObject> linhasGo = new List<GameObject>();
            public Vector3 origem0; public Quaternion rot; public float tempo; public Mesh fio; public GameObject fioGo;
            public GameObject escondido; public Transform pai;
            /// <summary>28/10: subida (m) de cada objeto que fica na pipa, para assentar no papel da pipa do JOGO (o papel do jogador tem
            /// rugas/assimetria próprias; no Blender a pipa era a padrão: o símbolo terminava 4–7 mm embaixo do papel).</summary>
            public float[] dy;
            /// <summary>31/10: índices dos objetos que já viraram física (a animação não mexe mais neles).</summary>
            public readonly HashSet<int> livres = new HashSet<int>();
            public float duracao => nq / 30f;
        }
        /// <summary>true quando a última animação de trabalho deixou o remendo dela na pipa (o jogo não cria outro por cima).</summary>
        bool trabalhoDeixouRemendo;
        /// <summary>A animação de trabalho tocando agora (LimparCap2 solta o corpo se a missão reiniciar no meio dela).</summary>
        TrabalhoTocando trabalhoAtual;
        /// <summary>30/10: o que o avatar largou no engradado na última animação (tesoura, tubo) — some na próxima ação.</summary>
        readonly List<GameObject> largadosNaBancada = new List<GameObject>();
        void LimparLargados() { foreach (var g in largadosNaBancada) if (g != null) Destroy(g); largadosNaBancada.Clear(); }

        /// <summary>Começa a animação do rótulo (null se não houver animação para ele ou se faltar arquivo).
        /// <paramref name="esconder"/> = peça da Bancada que a animação troca pela dela (varetas soltas, papel...);
        /// <paramref name="pai"/> = pipa onde o remendo/linha da animação ficam no fim.</summary>
        TrabalhoTocando TrabalhoComecar(string rotulo, GameObject esconder = null, Transform pai = null)
        {
            trabalhoDeixouRemendo = false;
            if (!TRABALHOS.TryGetValue(rotulo, out var t) || !t.ligada) return null;
            LimparLargados();                                    // a tesoura/tubo largados na ação anterior saem quando a próxima começa
            int nq = PoseCalculadaGenies.Quadros(t.clipe);
            if (nq == 0) { Debug.LogWarning("[TrabalhoPipa] falta Resources/" + t.clipe + ".json"); return null; }
            var tt = new TrabalhoTocando { t = t, nq = nq, origem0 = jogador.Posicao, rot = Quaternion.LookRotation(t.frente, Vector3.up), pai = pai };
            var ta = Resources.Load<TextAsset>(t.clipe.Replace("pose_", "") + "_objetos");
            if (ta != null)
            {
                tt.dados = JsonUtility.FromJson<DadosObjetosTrabalho>(ta.text);
                if (tt.dados.nomes != null)
                    foreach (var n in tt.dados.nomes)
                    {
                        var pf = Resources.Load<GameObject>("TrabalhoPipa/" + n);
                        var g = pf != null ? Instantiate(pf) : null;
                        if (g != null)
                        {
                            g.name = "trabalho_" + n;
                            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Destroy(c);
                            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                            {
                                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
                                // 28/10: varetas, nós da cruz, armação e papel saíram do Blender sem material (no Play ficavam rosa): o da pipa do jogo
                                var ms = r.sharedMaterials; bool faltou = ms.Length == 0;
                                for (int k = 0; k < ms.Length; k++) if (ms[k] == null || ms[k].name.StartsWith("glTF_Default_Material")) { ms[k] = MaterialTrabalho(n, esconder != null ? esconder : (pai != null ? pai.gameObject : null)); faltou = true; }
                                if (ms.Length == 0) ms = new[] { MaterialTrabalho(n, esconder != null ? esconder : (pai != null ? pai.gameObject : null)) };
                                if (faltou) r.sharedMaterials = ms;
                            }
                        }
                        tt.objs.Add(g != null ? g.transform : null);
                        tt.formas.Add(g != null ? g.GetComponentInChildren<SkinnedMeshRenderer>() : null);
                    }
                if (tt.dados.fio != null && tt.dados.fio.Length >= 6) CriarFio(tt);
                if (tt.dados.linhas != null)
                    foreach (var ln in tt.dados.linhas)
                    {
                        var m = new Mesh { name = "linha_" + ln.nome }; m.MarkDynamic();
                        var go = new GameObject("trabalho_linha_" + ln.nome, typeof(MeshFilter), typeof(MeshRenderer));
                        go.GetComponent<MeshFilter>().sharedMesh = m;
                        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        var cor = ln.cor != null && ln.cor.Length >= 3 ? new Color(ln.cor[0], ln.cor[1], ln.cor[2]) : new Color(0.92f, 0.90f, 0.84f);
                        mat.SetColor("_BaseColor", cor); mat.SetFloat("_Smoothness", ln.largura > 0f ? 0.55f : 0.25f);
                        if (ln.largura > 0f) mat.SetFloat("_Cull", 0f);                    // fita fina: as duas faces
                        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                        tt.linhas.Add(m); tt.linhasGo.Add(go);
                    }
            }
            if (esconder != null && esconder.activeSelf) { tt.escondido = esconder; esconder.SetActive(false); }
            DescartarQuebrados(tt);
            AssentarNaPipa(tt);
            jogador.congelado = true; jogador.poseFixa = "idle";
            trabalhoAtual = tt;
            TrabalhoQuadro(tt, 0f, 0f);
            return tt;
        }

        /// <summary>Põe o quadro do progresso <paramref name="u"/> (0..1). dt = tempo real desde o último quadro (entrada suave).</summary>
        void TrabalhoQuadro(TrabalhoTocando tt, float u, float dt)
        {
            if (tt == null) return;
            tt.tempo += dt;
            // os pés vão até o lugar de trabalho em 0,4 s enquanto a pose entra
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tt.tempo / 0.4f));
            var origem = Vector3.Lerp(tt.origem0, LugarDe(tt.t), w);
            float qd = Mathf.Clamp01(u) * (tt.nq - 1);
            jogador.PesoCena = w;
            jogador.PoseCena(tt.t.clipe, qd, origem, tt.rot);
            var d = tt.dados; if (d == null) return;
            int a = Mathf.Min(Mathf.FloorToInt(qd), d.quadros - 1), b = Mathf.Min(a + 1, d.quadros - 1); float k = qd - Mathf.Floor(qd);
            if (tt.t.soltaLargados >= 0 && tt.livres.Count == 0 && qd >= tt.t.soltaLargados) SoltarLargados(tt, a, origem);
            int no = d.nomes != null ? d.nomes.Length : 0;
            for (int i = 0; i < no; i++)
            {
                var tr = tt.objs[i]; if (tr == null || tt.livres.Contains(i)) continue;
                Vector3 V(int f) { int o = (f * no + i) * 8; return new Vector3(d.q[o], d.q[o + 1], d.q[o + 2]); }
                Quaternion Q(int f) { int o = (f * no + i) * 8; return new Quaternion(d.q[o + 3], d.q[o + 4], d.q[o + 5], d.q[o + 6]); }
                float S(int f) => d.q[(f * no + i) * 8 + 7];
                float sobe = tt.dy != null && i < tt.dy.Length ? tt.dy[i] : 0f;
                tr.SetPositionAndRotation(origem + tt.rot * Vector3.Lerp(V(a), V(b), k) + Vector3.up * sobe, tt.rot * Quaternion.Slerp(Q(a), Q(b), k));
                tr.localScale = Vector3.one * Mathf.Lerp(S(a), S(b), k);
            }
            // forma "colado" do remendo: o papel de seda molhado de cola se molda no papel da pipa
            if (d.formas != null)
                foreach (var fm in d.formas)
                {
                    int i = System.Array.IndexOf(d.nomes, fm.nome); if (i < 0 || fm.pesos == null || fm.pesos.Length == 0) continue;
                    var smr = tt.formas[i]; if (smr == null || smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0) continue;
                    float pw = Mathf.Lerp(fm.pesos[Mathf.Min(a, fm.pesos.Length - 1)], fm.pesos[Mathf.Min(b, fm.pesos.Length - 1)], k);
                    // 28/10: o glTFast grava o quadro da forma com peso 1 (não 100): pw × peso do quadro (antes: 100× a forma, o papel virava espeto)
                    smr.SetBlendShapeWeight(0, pw * smr.sharedMesh.GetBlendShapeFrameWeight(0, smr.sharedMesh.GetBlendShapeFrameCount(0) - 1));
                }
            for (int j = 0; j < tt.linhas.Count; j++)
            {
                var ln = d.linhas[j]; int np = ln.pontos;
                var pts = new Vector3[np];
                for (int p = 0; p < np; p++)
                {
                    int oa = (a * np + p) * 3, ob = (b * np + p) * 3;
                    pts[p] = Vector3.Lerp(new Vector3(ln.q[oa], ln.q[oa + 1], ln.q[oa + 2]), new Vector3(ln.q[ob], ln.q[ob + 1], ln.q[ob + 2]), k);
                }
                if (ln.largura > 0f) FitaLinha(tt.linhas[j], pts, ln.largura);       // tira de plástico da rabiola (fita de 2 cm)
                else TuboLinha(tt.linhas[j], pts, ln.raio > 0 ? ln.raio : 0.00035f);
                tt.linhasGo[j].transform.SetPositionAndRotation(origem, tt.rot);
            }
            if (tt.fioGo != null && tt.t.fioSome >= 0) tt.fioGo.SetActive(qd < tt.t.fioSome);   // o papel assentou por cima da cola
            if (tt.fio != null)
            {
                float uf = Mathf.Clamp01((qd - d.fio0) / Mathf.Max(1f, d.fio1 - d.fio0));
                int nseg = d.fio.Length / 3 - 1, mostra = Mathf.RoundToInt(uf * nseg);
                tt.fio.SetTriangles(FioTriangulos(mostra), 0);
                tt.fioGo.transform.SetPositionAndRotation(origem, tt.rot);
            }
        }

        /// <summary>30/10 (Eduardo): a rabiola amarrada não some quando a animação acaba — a linha e as tiras ficam presas na pipa da
        /// bancada, no último quadro da t15_rabiola aprovada, em todas as etapas seguintes (chamado no fim de Bancada(), depois de a
        /// pipa estar posta, para as tiras penduradas não entrarem na conta da altura).</summary>
        void RabiolaNaBancada()
        {
            if (pipaBancada == null || Esc("rab_amarrada") != "1") return;
            if (!TRABALHOS.TryGetValue("amarrar as tiras da rabiola", out var t)) return;
            var ta = Resources.Load<TextAsset>(t.clipe.Replace("pose_", "") + "_objetos"); if (ta == null) return;
            var d = JsonUtility.FromJson<DadosObjetosTrabalho>(ta.text); if (d == null || d.linhas == null || d.quadros <= 0) return;
            var origem = LugarDe(t); var rot = Quaternion.LookRotation(t.frente, Vector3.up); int f = d.quadros - 1;
            // 26/11/2026 (T05, Eduardo: "todas as rabiolas do jogo"): amarrada, a rabiola é a de FITAS ao longo da linha_rabiola do último
            // quadro da t15_rabiola aprovada, nas cores das tiras que o jogador amarrou (as tiras soltas da animação saem)
            bool comFitas = false;
            if (RabiolaFitas.Disponivel)
            {
                Color ca = new Color(0.85f, 0.08f, 0.08f), cb = new Color(0.95f, 0.95f, 0.95f); int nc = 0;
                foreach (var ln in d.linhas)
                    if (ln.largura > 0f && ln.cor != null && ln.cor.Length >= 3) { var c = new Color(ln.cor[0], ln.cor[1], ln.cor[2]); if (nc++ == 0) ca = c; else cb = c; }
                foreach (var ln in d.linhas)
                {
                    int np = ln.pontos; if (ln.largura > 0f || ln.q == null || ln.q.Length < (f + 1) * np * 3) continue;
                    var pts = new Vector3[np];
                    for (int p = 0; p < np; p++) { int o = (f * np + p) * 3; pts[p] = new Vector3(ln.q[o], ln.q[o + 1], ln.q[o + 2]); }
                    var dono = new GameObject("rabiola_amarrada_" + ln.nome);
                    dono.transform.SetPositionAndRotation(origem, rot);
                    dono.transform.SetParent(pipaBancada.transform, true);
                    var rf = RabiolaFitas.Criar(dono.transform, ca, 2.5f);
                    if (rf == null) { Destroy(dono); continue; }
                    rf.Cores(ca, cb);
                    rf.Fixar(pts);
                    comFitas = true;
                }
            }
            if (comFitas) return;
            foreach (var ln in d.linhas)
            {
                int np = ln.pontos; if (ln.q == null || ln.q.Length < (f + 1) * np * 3) continue;
                var pts = new Vector3[np];
                for (int p = 0; p < np; p++) { int o = (f * np + p) * 3; pts[p] = new Vector3(ln.q[o], ln.q[o + 1], ln.q[o + 2]); }
                var m = new Mesh { name = "rabiola_" + ln.nome };
                if (ln.largura > 0f) FitaLinha(m, pts, ln.largura); else TuboLinha(m, pts, ln.raio > 0 ? ln.raio : 0.00035f);
                var go = new GameObject("rabiola_amarrada_" + ln.nome, typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                var cor = ln.cor != null && ln.cor.Length >= 3 ? new Color(ln.cor[0], ln.cor[1], ln.cor[2]) : new Color(0.92f, 0.90f, 0.84f);
                mat.SetColor("_BaseColor", cor); mat.SetFloat("_Smoothness", ln.largura > 0f ? 0.55f : 0.25f);
                if (ln.largura > 0f) mat.SetFloat("_Cull", 0f);
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                go.transform.SetPositionAndRotation(origem, rot);
                go.transform.SetParent(pipaBancada.transform, true);
            }
        }

        /// <summary>31/10 (Eduardo, opção a): a mão soltou — os largados (tesoura) viram UM corpo físico (a metade b presa na a), com
        /// BoxCollider justo em cada malha e a velocidade que a animação tinha no quadro; caem, podem bater no engradado e param no chão.</summary>
        void SoltarLargados(TrabalhoTocando tt, int a, Vector3 origem)
        {
            var d = tt.dados; if (d == null || d.nomes == null) return;
            var larga = new HashSet<string>(tt.t.largados ?? new string[0]); int no = d.nomes.Length;
            Transform raiz = null; Vector3 vel = Vector3.zero;
            for (int i = 0; i < no; i++)
            {
                if (!larga.Contains(d.nomes[i]) || tt.objs[i] == null) continue;
                tt.livres.Add(i);
                if (raiz == null)
                {
                    raiz = tt.objs[i]; int a0 = Mathf.Max(0, a - 1), o1 = (a * no + i) * 8, o0 = (a0 * no + i) * 8;
                    if (a > a0) vel = tt.rot * (new Vector3(d.q[o1], d.q[o1 + 1], d.q[o1 + 2]) - new Vector3(d.q[o0], d.q[o0 + 1], d.q[o0 + 2])) * 30f;
                }
                else tt.objs[i].SetParent(raiz, true);
            }
            if (raiz == null) return;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<BoxCollider>();   // caixa justa na malha (bounds locais)
            var rb = raiz.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.08f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.linearVelocity = vel;
            StartCoroutine(AssentarLargado(rb));
        }
        /// <summary>Depois de parado 0,4 s (ou 8 s no máximo) o corpo vira kinematic: fica quieto no chão, sem tremer.</summary>
        System.Collections.IEnumerator AssentarLargado(Rigidbody rb)
        {
            float parado = 0f, t = 0f;
            while (rb != null && t < 8f)
            {
                t += Time.deltaTime;
                if (rb.linearVelocity.magnitude < 0.02f && rb.angularVelocity.magnitude < 0.2f) parado += Time.deltaTime; else parado = 0f;
                if (parado > 0.4f) break;
                yield return null;
            }
            if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; }
        }

        /// <summary>Fim: solta o corpo, tira os objetos da mão; o que é da pipa ("fica": remendo, linha amarrada) fica preso nela.</summary>
        void TrabalhoTerminar(TrabalhoTocando tt)
        {
            if (tt == null) return;
            if (trabalhoAtual == tt) trabalhoAtual = null;
            var fica = new HashSet<string>(tt.dados?.fica ?? new string[0]);
            var larga = new HashSet<string>(tt.t.largados ?? new string[0]);
            for (int i = 0; i < tt.objs.Count; i++)
            {
                var o = tt.objs[i]; if (o == null) continue;
                if (tt.pai != null && fica.Contains(tt.dados.nomes[i]))
                {
                    o.SetParent(tt.pai, true);
                    if (tt.dados.nomes[i].StartsWith("remendo")) { trabalhoDeixouRemendo = true; remendo = o.gameObject; }
                }
                else if (larga.Contains(tt.dados.nomes[i])) largadosNaBancada.Add(o.gameObject);   // fica parado no engradado
                else Destroy(o.gameObject);
            }
            for (int j = 0; j < tt.linhasGo.Count; j++)
            {
                var nome = tt.dados.linhas[j].nome;
                if (tt.pai != null && fica.Contains(nome)) tt.linhasGo[j].transform.SetParent(tt.pai, true);
                else Destroy(tt.linhasGo[j]);
            }
            if (tt.fioGo != null) Destroy(tt.fioGo, tt.t.fioSome >= 0 ? 0f : 8f);
            if (tt.escondido != null) tt.escondido.SetActive(true);
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.poseFixa = null; jogador.congelado = false;
            jogador.Teleportar(LugarDe(tt.t));
        }

        /// <summary>Para cada objeto que fica na pipa (remendo, símbolo): mede, no último quadro, a distância vertical até o papel da pipa
        /// do jogo embaixo dele (vértice mais perto em planta, malhas ativas da pipa) e sobe o objeto o necessário (0,4 mm acima do papel).
        /// Só sobe (nunca desce) e só até 3 cm; malha sem leitura (build) = sem ajuste.</summary>
        /// <summary>Objeto da animação que sai a mais de 3 m dos pés em algum quadro = exportação quebrada: some (aviso no log).</summary>
        void DescartarQuebrados(TrabalhoTocando tt)
        {
            var d = tt.dados; if (d == null || d.nomes == null) return; int no = d.nomes.Length;
            for (int i = 0; i < no; i++)
            {
                if (tt.objs[i] == null) continue;
                for (int f = 0; f < d.quadros; f++)
                {
                    int o = (f * no + i) * 8;
                    if (new Vector3(d.q[o], d.q[o + 1], d.q[o + 2]).sqrMagnitude <= 9f) continue;
                    Debug.LogWarning($"[TrabalhoPipa] {tt.t.clipe}/{d.nomes[i]} sai a {new Vector3(d.q[o], d.q[o + 1], d.q[o + 2]).magnitude:F1} m dos pés: exportação quebrada, objeto escondido");
                    Destroy(tt.objs[i].gameObject); tt.objs[i] = null; tt.formas[i] = null; break;
                }
            }
        }

        /// <summary>Papel com a face para baixo no fim (remendo/símbolo saíram do Blender com a normal virada: ficavam pretos no papel):
        /// vira a malha (triângulos, normais e as normais da forma "colado") para a face olhar para cima.</summary>
        static void VirarParaCima(Transform raiz, Quaternion rotFim)
        {
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
            {
                var sk = r as SkinnedMeshRenderer; var mf = r.GetComponent<MeshFilter>();
                var m0 = sk != null ? sk.sharedMesh : mf != null ? mf.sharedMesh : null; if (m0 == null) continue;
                if (!m0.isReadable) { Debug.LogWarning("[TrabalhoPipa] malha sem leitura, não deu para virar: " + m0.name); continue; }
                var vs = m0.vertices; var tr = m0.triangles; var fn = Vector3.zero;
                for (int t = 0; t < tr.Length; t += 3) fn += Vector3.Cross(vs[tr[t + 1]] - vs[tr[t]], vs[tr[t + 2]] - vs[tr[t]]);
                var local = raiz.InverseTransformDirection(r.transform.TransformDirection(fn));
                if ((rotFim * local).y >= 0f) continue;
                Debug.Log("[TrabalhoPipa] " + raiz.name + ": face para baixo no fim, malha virada para cima");
                var m = Object.Instantiate(m0); m.name = m0.name + "_cima";
                for (int s = 0; s < m.subMeshCount; s++) { var t3 = m.GetTriangles(s); for (int t = 0; t < t3.Length; t += 3) (t3[t + 1], t3[t + 2]) = (t3[t + 2], t3[t + 1]); m.SetTriangles(t3, s); }
                var ns = m.normals; for (int k = 0; k < ns.Length; k++) ns[k] = -ns[k]; m.normals = ns;
                if (m.blendShapeCount > 0)
                {
                    var nomes = new List<string>(); var quadros = new List<(float w, Vector3[] dv, Vector3[] dn, Vector3[] dt)>(); var cont = new List<int>();
                    for (int b = 0; b < m.blendShapeCount; b++)
                    {
                        nomes.Add(m.GetBlendShapeName(b)); int nf = m.GetBlendShapeFrameCount(b); cont.Add(nf);
                        for (int f = 0; f < nf; f++)
                        {
                            var dv = new Vector3[m.vertexCount]; var dn = new Vector3[m.vertexCount]; var dt = new Vector3[m.vertexCount];
                            m.GetBlendShapeFrameVertices(b, f, dv, dn, dt); for (int k = 0; k < dn.Length; k++) dn[k] = -dn[k];
                            quadros.Add((m.GetBlendShapeFrameWeight(b, f), dv, dn, dt));
                        }
                    }
                    m.ClearBlendShapes(); int qi = 0;
                    for (int b = 0; b < nomes.Count; b++) for (int f = 0; f < cont[b]; f++, qi++) m.AddBlendShapeFrame(nomes[b], quadros[qi].w, quadros[qi].dv, quadros[qi].dn, quadros[qi].dt);
                }
                if (sk != null) sk.sharedMesh = m; else mf.sharedMesh = m;
            }
        }

        void AssentarNaPipa(TrabalhoTocando tt)
        {
            var d = tt.dados; if (d == null || d.nomes == null || d.fica == null || d.fica.Length == 0 || tt.pai == null) return;
            if (!tt.t.assentar) return;   // a folha da cortar_papel fica embaixo das varetas, como no quadro 0 da cola_aba (nada de subir/virar)
            int no = d.nomes.Length; tt.dy = new float[no];
            var lugar = LugarDe(tt.t); int f = d.quadros - 1;
            for (int i = 0; i < no; i++)
            {
                if (System.Array.IndexOf(d.fica, d.nomes[i]) < 0) continue;
                int o = (f * no + i) * 8; var raiz = tt.objs[i]; if (raiz == null) continue;
                // centro da malha (o remendo da laje tem a origem longe da malha) no referencial da raiz, levado ao último quadro
                var rm = raiz.GetComponentInChildren<Renderer>(); var mfm = rm != null ? rm.GetComponent<MeshFilter>() : null;
                var mb = rm is SkinnedMeshRenderer sk && sk.sharedMesh != null ? sk.sharedMesh.bounds : mfm != null && mfm.sharedMesh != null ? mfm.sharedMesh.bounds : new Bounds();
                var loc = rm != null ? raiz.InverseTransformPoint(rm.transform.TransformPoint(mb.center)) : Vector3.zero;
                var qf = new Quaternion(d.q[o + 3], d.q[o + 4], d.q[o + 5], d.q[o + 6]);
                var c = lugar + tt.rot * (new Vector3(d.q[o], d.q[o + 1], d.q[o + 2]) + qf * (loc * d.q[o + 7]));
                VirarParaCima(raiz, tt.rot * qf);
                float melhor = 0.012f, topo = float.NaN;
                foreach (var mf in tt.pai.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null || !m.isReadable || mf.name.StartsWith("trabalho_")) continue;
                    var vs = m.vertices; var M = mf.transform.localToWorldMatrix;
                    foreach (var v in vs)
                    {
                        var w = M.MultiplyPoint3x4(v); float dd = new Vector2(w.x - c.x, w.z - c.z).magnitude;
                        if (dd < melhor && Mathf.Abs(w.y - c.y) < 0.05f) { melhor = dd; topo = w.y; }
                    }
                }
                if (!float.IsNaN(topo)) tt.dy[i] = Mathf.Clamp(topo + 0.0004f - c.y, 0f, 0.03f);
                Debug.Log($"[TrabalhoPipa] {tt.t.clipe}/{d.nomes[i]}: papel do jogo {(float.IsNaN(topo) ? "não achado" : topo.ToString("F4"))}, fim {c.y:F4}, sobe {tt.dy[i] * 1000f:F1} mm");
            }
        }

        /// <summary>Material da pipa do jogo para um objeto de trabalho sem material: papel → seda da pipa (cor do jogador),
        /// nós/linha → linha, o resto (varetas, sobras, armação) → vareta. Procura na pipa da cena (Bancada) e depois na montagem padrão.</summary>
        static Material MaterialTrabalho(string nome, GameObject pipa)
        {
            string quer = nome.Contains("papel") || nome.StartsWith("cp_sobra") ? "Pipa_seda" : nome.StartsWith("cruz") || nome.Contains("linha") ? "Pipa_linha" : "Pipa_vareta";
            foreach (var fonte in new[] { pipa, Resources.Load<GameObject>("PipaRealista/Pipa_" + PipaRealista.PADRAO + "_Montagem") })
            {
                if (fonte == null) continue;
                foreach (var r in fonte.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith(quer)) return m;
            }
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = quer + "_t15" };
            mat.SetColor("_BaseColor", quer == "Pipa_vareta" ? new Color(0.72f, 0.60f, 0.42f) : new Color(0.93f, 0.92f, 0.88f));
            return mat;
        }

        // ---- laje da Resenha (LEIA_PASSOS 4, decisão do Eduardo 22/10): a pipa vai para um caixote igual ao engradado da oficina
        /// <summary>Rasgo da pipa da laje no Blender (laje_lugar.json, rasgo_unity, antes da subida): a animação da laje foi feita com os pés em
        /// LUGAR_LAJE para este rasgo; se o rasgo do jogo cair noutro ponto (outro formato de pipa), os pés andam junto (desvioLaje).</summary>
        static readonly Vector3 RASGO_LAJE_BLENDER = new Vector3(-25.3073f, 5.8339f, 51.4754f);
        Vector3 desvioLaje;
        GameObject caixoteLaje;
        float subidaLaje;

        /// <summary>true quando o rótulo tem animação ligada (exportada e aprovada).</summary>
        bool TemAnimacaoTrabalho(string rotulo) => TRABALHOS.TryGetValue(rotulo, out var t) && t.ligada && PoseCalculadaGenies.Quadros(t.clipe) > 0;

        /// <summary>A pipa da laje sai do caixote e volta para o piso (não é mais usado desde 30/10: o remendo é colado no caixote).</summary>
        void PipaDeVoltaAoPiso(GameObject pipa)
        {
            if (pipa != null && subidaLaje > 0f) pipa.transform.position += Vector3.down * subidaLaje;
            subidaLaje = 0f; desvioLaje = Vector3.zero;
            if (caixoteLaje != null) Destroy(caixoteLaje);
        }

        /// <summary>Põe o caixote (cópia do crate_1 da oficina, Oficina_Quintal_G125) com o centro do fundo embaixo do rasgo, 25 % do rasgo
        /// para o centro da pipa, no piso da laje; e sobe a pipa até 2 mm acima do topo dele (cola_laje2.py: _alvo e TL).
        /// Devolve a altura do topo do caixote (ou o piso, se não achar o engradado).</summary>
        float CaixoteNaLaje(GameObject pipa, Vector3 rasgoLocal, float piso)
        {
            if (caixoteLaje != null) Destroy(caixoteLaje);
            desvioLaje = Vector3.zero;
            if (pipa == null) return piso;
            var rasgo0 = pipa.transform.TransformPoint(rasgoLocal);
            bool tem = false; var kb = new Bounds();
            foreach (var r in pipa.GetComponentsInChildren<Renderer>()) { if (!tem) { kb = r.bounds; tem = true; } else kb.Encapsulate(r.bounds); }
            if (!tem) return piso;
            var alvo = Vector3.Lerp(rasgo0, kb.center, 0.25f); alvo.y = piso;
            // o engradado da oficina: a malha original (o MeshCollider guarda a malha mesmo se o renderer estiver no static batch)
            MeshFilter fonte = null;
            var raiz = GameObject.Find("Oficina_Quintal_G125");
            if (raiz != null) foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) if (mf.name.StartsWith("crate_1")) { fonte = mf; break; }
            if (fonte == null)
                foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (mf.name.StartsWith("crate_1_crate_1")) { fonte = mf; break; }
            if (fonte == null) { Debug.LogWarning("[TrabalhoPipa] engradado crate_1 da oficina não achado: sem caixote na laje"); return piso; }
            var mc0 = fonte.GetComponent<MeshCollider>(); var mr0 = fonte.GetComponent<MeshRenderer>();
            var malha = mc0 != null && mc0.sharedMesh != null ? mc0.sharedMesh : fonte.sharedMesh;
            if (malha == null || mr0 == null) return piso;
            caixoteLaje = new GameObject("T15_caixote_laje", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            caixoteLaje.transform.SetPositionAndRotation(Vector3.zero, fonte.transform.rotation);
            caixoteLaje.transform.localScale = fonte.transform.lossyScale;
            caixoteLaje.GetComponent<MeshFilter>().sharedMesh = malha;
            var mr = caixoteLaje.GetComponent<MeshRenderer>(); mr.sharedMaterials = mr0.sharedMaterials; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
            caixoteLaje.GetComponent<MeshCollider>().sharedMesh = malha;
            // caixa da malha no mundo (pelos 8 cantos), com o caixote na origem
            var M = caixoteLaje.transform.localToWorldMatrix; var mb = malha.bounds; var cmin = Vector3.one * 1e9f; var cmax = -cmin;
            for (int k = 0; k < 8; k++)
            {
                var c = M.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                cmin = Vector3.Min(cmin, c); cmax = Vector3.Max(cmax, c);
            }
            caixoteLaje.transform.position = alvo - new Vector3((cmin.x + cmax.x) * 0.5f, cmin.y, (cmin.z + cmax.z) * 0.5f);
            float topo = piso + (cmax.y - cmin.y);
            float menor = float.MaxValue;
            foreach (var r in pipa.GetComponentsInChildren<Renderer>()) menor = Mathf.Min(menor, r.bounds.min.y);
            subidaLaje = 0f;
            if (menor < float.MaxValue) { subidaLaje = topo + 0.002f - menor; pipa.transform.position += Vector3.up * subidaLaje; }
            var rasgo = pipa.transform.TransformPoint(rasgoLocal);
            desvioLaje = new Vector3(rasgo.x - RASGO_LAJE_BLENDER.x, 0f, rasgo.z - RASGO_LAJE_BLENDER.z);
            Debug.Log($"[TrabalhoPipa] caixote da laje em {caixoteLaje.transform.position:F3} topo {topo:F3}; rasgo {rasgo:F3}; desvio dos pés {desvioLaje:F3}");
            return topo;
        }

        // ---- linha (0,7 mm): tubo de 8 lados refeito a cada quadro pelos pontos da animação
        static void TuboLinha(Mesh m, Vector3[] c, float raio)
        {
            const int LADOS = 8; int n = c.Length;
            var vs = new Vector3[n * LADOS]; var ns = new Vector3[n * LADOS]; var tr = new int[(n - 1) * LADOS * 6];
            Vector3 aPrev = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var tg = (c[Mathf.Min(n - 1, i + 1)] - c[Mathf.Max(0, i - 1)]); if (tg.sqrMagnitude < 1e-12f) tg = Vector3.forward; tg.Normalize();
                var a = i == 0 ? Vector3.Cross(tg, Mathf.Abs(tg.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                               : Vector3.ProjectOnPlane(aPrev, tg).normalized;   // quadro que gira junto (sem torção na linha)
                if (a.sqrMagnitude < 1e-8f) a = Vector3.Cross(tg, Vector3.right).normalized;
                aPrev = a; var bb = Vector3.Cross(tg, a);
                for (int k = 0; k < LADOS; k++)
                {
                    float ang = 2 * Mathf.PI * k / LADOS; var nr = a * Mathf.Cos(ang) + bb * Mathf.Sin(ang);
                    vs[i * LADOS + k] = c[i] + nr * raio; ns[i * LADOS + k] = nr;
                }
            }
            int t = 0;
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < LADOS; k++)
                {
                    int a0 = i * LADOS + k, a1 = i * LADOS + (k + 1) % LADOS, b0 = a0 + LADOS, b1 = a1 + LADOS;
                    tr[t++] = a0; tr[t++] = b0; tr[t++] = a1; tr[t++] = a1; tr[t++] = b0; tr[t++] = b1;
                }
            m.Clear(); m.vertices = vs; m.normals = ns; m.triangles = tr; m.RecalculateBounds();
        }

        // ---- fita (tira da rabiola): faixa com 0,2 mm de espessura, larga para os lados do quadro que gira junto
        static void FitaLinha(Mesh m, Vector3[] c, float largura)
        {
            int n = c.Length; const float ESP = 0.0002f;
            var vs = new Vector3[n * 4]; var ns = new Vector3[n * 4]; var tr = new int[(n - 1) * 4 * 6];
            Vector3 aPrev = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var tg = (c[Mathf.Min(n - 1, i + 1)] - c[Mathf.Max(0, i - 1)]); if (tg.sqrMagnitude < 1e-12f) tg = Vector3.forward; tg.Normalize();
                var a = i == 0 ? Vector3.Cross(tg, Mathf.Abs(tg.y) < 0.9f ? Vector3.up : Vector3.right).normalized : Vector3.ProjectOnPlane(aPrev, tg).normalized;
                if (a.sqrMagnitude < 1e-8f) a = Vector3.Cross(tg, Vector3.right).normalized;
                aPrev = a; var bb = Vector3.Cross(tg, a);
                var w = a * (largura * 0.5f); var e = bb * (ESP * 0.5f);
                vs[i * 4] = c[i] + w + e; vs[i * 4 + 1] = c[i] - w + e; vs[i * 4 + 2] = c[i] - w - e; vs[i * 4 + 3] = c[i] + w - e;
                ns[i * 4] = bb; ns[i * 4 + 1] = bb; ns[i * 4 + 2] = -bb; ns[i * 4 + 3] = -bb;
            }
            int t = 0;
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < 4; k++)
                {
                    int a0 = i * 4 + k, a1 = i * 4 + (k + 1) % 4, b0 = a0 + 4, b1 = a1 + 4;
                    tr[t++] = a0; tr[t++] = b0; tr[t++] = a1; tr[t++] = a1; tr[t++] = b0; tr[t++] = b1;
                }
            m.Clear(); m.vertices = vs; m.normals = ns; m.triangles = tr; m.RecalculateBounds();
        }

        // ---- fio de cola: tubo de 8 lados (volume de verdade, não fita), aparece segmento por segmento atrás do bico
        const int FIO_LADOS = 8; const float FIO_RAIO = 0.0011f;
        List<int> fioTris;
        void CriarFio(TrabalhoTocando tt)
        {
            var p = tt.dados.fio; int n = p.Length / 3;
            var vs = new List<Vector3>(); var ns = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                var c = new Vector3(p[3 * i], p[3 * i + 1], p[3 * i + 2]);
                var c2 = new Vector3(p[3 * Mathf.Min(n - 1, i + 1)], p[3 * Mathf.Min(n - 1, i + 1) + 1], p[3 * Mathf.Min(n - 1, i + 1) + 2]);
                var c0 = new Vector3(p[3 * Mathf.Max(0, i - 1)], p[3 * Mathf.Max(0, i - 1) + 1], p[3 * Mathf.Max(0, i - 1) + 2]);
                var tg = (c2 - c0).normalized; if (tg.sqrMagnitude < 1e-8f) tg = Vector3.forward;
                var a = Vector3.Cross(tg, Vector3.up).normalized; if (a.sqrMagnitude < 1e-8f) a = Vector3.right;
                var bb = Vector3.Cross(a, tg);
                for (int k = 0; k < FIO_LADOS; k++)
                {
                    float ang = 2 * Mathf.PI * k / FIO_LADOS; var nr = a * Mathf.Cos(ang) + bb * Mathf.Sin(ang);
                    vs.Add(c + nr * FIO_RAIO * (0.75f + 0.25f * Mathf.Abs(Mathf.Sin(ang))));   // gota achatada no papel
                    ns.Add(nr);
                }
            }
            fioTris = new List<int>();
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < FIO_LADOS; k++)
                {
                    int a0 = i * FIO_LADOS + k, a1 = i * FIO_LADOS + (k + 1) % FIO_LADOS, b0 = a0 + FIO_LADOS, b1 = a1 + FIO_LADOS;
                    fioTris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                }
            var m = new Mesh { name = "fio_cola" }; m.SetVertices(vs); m.SetNormals(ns); m.SetTriangles(new int[0], 0); m.RecalculateBounds();
            tt.fio = m;
            tt.fioGo = new GameObject("fio_cola", typeof(MeshFilter), typeof(MeshRenderer));
            tt.fioGo.GetComponent<MeshFilter>().sharedMesh = m;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.90f)); mat.SetFloat("_Smoothness", 0.85f);
            var mr = tt.fioGo.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        int[] FioTriangulos(int segmentos)
        {
            int k = Mathf.Clamp(segmentos, 0, fioTris.Count / (6 * FIO_LADOS)) * 6 * FIO_LADOS;
            return fioTris.GetRange(0, k).ToArray();
        }
    }
}
