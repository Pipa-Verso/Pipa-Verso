using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Carretel preso pelo puxador na mão direita. A linha da pipa sai do
    /// tambor (ponto <see cref="PontoLinha"/>). Visível só quando há pipa no ar
    /// (quem controla decide com <see cref="Visivel"/>).
    /// </summary>
    // depois do Personagem e do EspelhoHumanoide (10000): no avatar Genies a mão só fica na pose certa depois da cópia
    [DefaultExecutionOrder(21000)]
    public class CarretelNaMao : MonoBehaviour, IPoseVisual
    {
        Mao mao;
        Transform piv;
        float comprimento;
        bool visivel = true;
        Transform raiz;
        /// <summary>Jogador: a pose do recolher vem dele (pose do Blender quadro a quadro, <see cref="Jogador.PoseCena"/>).</summary>
        public Jogador jogador;
        public const string ClipeRecolher = "pose_recolher_pipa";
        /// <summary>Empinando: mão esquerda no eixo, direita na linha (empinar_lados_APROVADA, varredura da mão da linha).</summary>
        public const string ClipeEmpinar = "pose_empinar_lados";
        /// <summary>Linha da pipa (material e largura do trecho carretel → punho).</summary>
        public LineRenderer linhaPipa;
        LineRenderer trecho;
        bool empinando;
        Vector3 pontaPunho;
        /// <summary>Carretel com manivela do clipe "recolher" (Resources/CarretelManivela, aprovado no Blender em 05/10).</summary>
        Transform manivela;
        bool recolhendo;

        // Medidas do clipe recolher_pipa_APROVADA (pipa_genies.blend), no referencial da pose (pés, frente): o corpo fica
        // parado, então o tambor tem lugar fixo; a manivela dá 1 volta por ciclo (18 quadros), começando em cima e
        // descendo pela frente.
        const float FrenteTambor = 0.2472f, AlturaTambor = 0.8671f, QuadrosVolta = 18f;
        /// <summary>Raio de onde a linha sai: o tambor da carretilha (36 mm) ou a linha enrolada no recipiente caseiro (T5).</summary>
        float RaioTambor = 0.036f;

        // ---- 18/11/2026 (T5, Eduardo: "esses carretéis ninguém usa, botar latinha, garrafa PET"): o carretel na mão é o do nível
        // equipado. Níveis 1–3 = latinha, garrafa PET, lata de leite no MESMO cabo e manivela da carretilha (Demo.CarreteisQuebrada),
        // então a pose (mão esquerda no eixo, direita na manivela/linha) é a mesma; 4+ = a carretilha de sempre.
        Transform caseiro;
        int nivelNaMao = -1, nivelLinhaNaMao = -1;
        static readonly float[] RaioLinhaCaseiro = { 0f, 0.0375f, 0.0495f, 0.0525f };

        /// <summary>Troca o carretel na mão pelo do nível (e tinge a linha enrolada pelo nível da linha instalada).</summary>
        public void UsarCarretel(int nivel, int nivelLinha)
        {
            if (manivela == null || (nivel == nivelNaMao && nivelLinha == nivelLinhaNaMao && (caseiro != null || Demo.CarreteisQuebrada.EhCarretilha(nivel)))) return;
            nivelNaMao = nivel; nivelLinhaNaMao = nivelLinha;
            if (caseiro != null) Destroy(caseiro.gameObject);
            caseiro = null;
            var g = Demo.CarreteisQuebrada.Criar(nivel, true);
            if (g != null)
            {
                caseiro = g.transform;
                caseiro.SetParent(manivela, false);
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
                Demo.CarreteisQuebrada.TingirLinha(g, nivelLinha);
            }
            var mr = manivela.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = g == null;
            RaioTambor = g != null ? RaioLinhaCaseiro[Mathf.Clamp(nivel, 1, 3)] : 0.036f;
            manivelaEscondida = false;   // 26/11 (T04): com o carretel novo, o recipiente recém-criado também some
            remedir = true;
        }

        public Vector3 PontoLinha => fixoCorpo ? (mao != null ? mao.Centro : manivela.position) : empinando ? pontaPunho : recolhendo ? (temSaida ? saidaTambor : manivela.position + Vector3.up * (RaioTambor * Esc)) : piv.position + piv.up * (comprimento * 0.15f);

        // ---- 26/11/2026 (T04, jogabilidade nova da pipa — só o JOGADOR; NPCs ficam como estão)
        /// <summary>Pipa do jogador (o Jogo preenche): giro do carretel pela linha que sai/entra e o desenho da linha preso na pinça.</summary>
        [System.NonSerialized] public Pipa pipaJogador;
        /// <summary>Primeira pessoa com a pipa na mão: braços pela <see cref="MaosPipaPrimeiraPessoa"/> (carretel na esquerda, linha na direita).</summary>
        [System.NonSerialized] public bool primeiraPessoaPipa;
        /// <summary>Comandos para as mãos na primeira pessoa: lado da mão da linha (−1..1), puxando, dando linha.</summary>
        [System.NonSerialized] public float fpLado;
        [System.NonSerialized] public bool fpPuxando, fpSoltando;
        /// <summary>02/12/2026 (lote 01/12, item 1): braços da corrida na 1ª pessoa sem pipa (o Jogo põe: 0 = desligado, 1 = correndo,
        /// <see cref="AjustesPipaJogador.pesoMaosAndar"/> andando). Ver <see cref="MaosPipaPrimeiraPessoa.AplicarCorrida"/>.</summary>
        [System.NonSerialized] public float pesoMaosCorrida;
        /// <summary>Diagnóstico da corrida: peso, fase de cada mão, torção e folga braço × tronco medida agora.</summary>
        public string DiagCorrida => $"pesoCorrida {maosFP.PesoCorrida:F2} faseD {maosFP.FaseD:F2} faseE {maosFP.FaseE:F2} | {maosFP.Juntas}| {maosFP.TorcaoTexto}| {maosFP.FolgaBracoTronco()}";
        readonly MaosPipaPrimeiraPessoa maosFP = new MaosPipaPrimeiraPessoa();
        /// <summary>Diagnóstico: cotovelos/punhos medidos depois da pose da primeira pessoa.</summary>
        public string JuntasPrimeiraPessoa => maosFP.Juntas;
        /// <summary>Carretel novo do Blender (Resources/Pipa/Carretel_Novo ou o do <see cref="AjustesPipaJogador"/>); nulo = o do nível.</summary>
        Transform carretelNovo;
        bool tentouNovo, manivelaEscondida;
        float raioNovo = 0.06f, giroCarretel;
        /// <summary>26/11 (conferência T04): medidas do objeto do carretel no referencial dele (eixo X): meia largura (centro → face, a
        /// maior) e raio externo; refeitas quando o objeto muda. Mão esquerda medida na malha (centro da palma, eixo polegar–mindinho).</summary>
        float meiaObj = 0.08f, raioObj = 0.11f; Transform medidoDe; bool remedir = true;
        Mao maoEsq;
        Vector3 escalaNovo = Vector3.one;
        /// <summary>Onde a linha sai do tambor neste quadro (lado do tambor virado para a mão da linha).</summary>
        Vector3 saidaTambor; bool temSaida;
        /// <summary>O objeto que gira com a linha: o carretel novo ou o carretel do nível (manivela + recipiente).</summary>
        Transform ObjetoCarretel => carretelNovo != null ? carretelNovo : manivela;
        float RaioObjeto => carretelNovo != null ? raioNovo : RaioTambor * Esc;
        float folgaTrecho;

        /// <summary>29/11/2026 (item 13): cor do carretel novo do jogador (id de <see cref="Demo.CoresCarretel"/>; "" = de fábrica). NPCs não recebem.</summary>
        string corNaMao = "";

        /// <summary>29/11/2026 (item 13): pinta o carretel novo na cor equipada na Reelo Pipas (agora ou quando ele for carregado).</summary>
        public void UsarCor(string id)
        {
            corNaMao = id ?? "";
            if (carretelNovo != null) Demo.CoresCarretel.Pintar(carretelNovo.gameObject, corNaMao);
        }

        /// <summary>Carrega o carretel novo uma vez (só o do jogador). Eixo de giro = X local do modelo; origem no centro do tambor.</summary>
        void CarregarCarretelNovo()
        {
            if (tentouNovo) return;   // 27/11/2026: NPCs que empinam também usam o carretel novo (pedido do Eduardo)
            tentouNovo = true;
            var aj = AjustesPipaJogador.Atual;
            var fonte = aj != null && aj.carretelNovo != null ? aj.carretelNovo : Resources.Load<GameObject>("Pipa/Carretel_Novo");
            if (fonte == null) return;   // sem o modelo novo: fica o carretel do nível (T5)
            carretelNovo = Instantiate(fonte).transform;
            carretelNovo.name = "carretel_novo";
            if (!string.IsNullOrEmpty(corNaMao)) Demo.CoresCarretel.Pintar(carretelNovo.gameObject, corNaMao);   // 29/11/2026 (item 13)
            escalaNovo = carretelNovo.localScale * (aj != null ? Mathf.Max(0.01f, aj.escalaCarretel) : 1f);
            carretelNovo.localScale = escalaNovo;
            // raio da linha enrolada: 80% do maior raio em volta do eixo X (medido com o modelo parado na origem)
            carretelNovo.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float r = 0f;
            foreach (var rd in carretelNovo.GetComponentsInChildren<Renderer>(true))
            {
                rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var b = rd.bounds;
                r = Mathf.Max(r, Mathf.Max(Mathf.Abs(b.max.y), Mathf.Abs(b.min.y), Mathf.Abs(b.max.z), Mathf.Abs(b.min.z)));
            }
            raioNovo = aj != null && aj.raioCarretel > 0f ? aj.raioCarretel : Mathf.Max(0.01f, r * 0.8f);
            remedir = true;
            carretelNovo.gameObject.SetActive(false);
            manivelaEscondida = false;
        }

        /// <summary>Com o carretel novo, a manivela e o recipiente do nível somem (continuam como referência da pose).</summary>
        void EsconderManivela()
        {
            if (carretelNovo == null || manivela == null || manivelaEscondida) return;
            foreach (var rd in manivela.GetComponentsInChildren<Renderer>(true)) rd.enabled = false;
            manivelaEscondida = true;
        }

        /// <summary>Giro do carretel sincronizado com a linha: ângulo += (m/s de linha) / raio, limitado a giroMaxVoltas.</summary>
        void GirarCarretel(float dt)
        {
            if (pipaJogador == null) return;
            var aj = AjustesPipaJogador.Atual;
            float max = (aj != null ? aj.giroMaxVoltas : 8f) * 360f;
            float w = pipaJogador.Active ? pipaJogador.lineRate / Mathf.Max(0.005f, RaioObjeto) * Mathf.Rad2Deg : 0f;
            giroCarretel = Mathf.Repeat(giroCarretel + Mathf.Clamp(w, -max, max) * dt, 360f);
        }

        /// <summary>Ponto do tambor de onde a linha sai: na borda (raio), no lado virado para <paramref name="paraOnde"/>, ⟂ ao eixo X.</summary>
        Vector3 Saida(Transform obj, float raio, Vector3 paraOnde)
        {
            var eixo = obj.right; var c = obj.position;
            var d = Vector3.ProjectOnPlane(paraOnde - c, eixo);
            if (d.sqrMagnitude < 1e-8f) d = obj.up;
            return c + d.normalized * raio;
        }

        // ---- 20/10/2026 (Eduardo: "Os NPCs não estão segurando a linha quando empinam as pipas, eles precisam ter as mesmas
        // animações do jogador. Tem que ser idêntico."): o mesmo carretel de manivela, a mesma correção dos ombros, o mesmo toque
        // na linha e o mesmo trecho tambor → punho do jogador servem também para quem empina por IA (EmpinarComoJogador).
        // A pose vem por IFontePose (o Jogador já é um); para o jogador NADA muda: com 'jogador' preenchido tudo é lido dele,
        // a puxada vem de Jogo.PuxadaLinha e a escala é 1.
        /// <summary>NPC empinando (EmpinarComoJogador): de onde vem a pose (o jogador usa o campo <see cref="jogador"/>).</summary>
        [System.NonSerialized] public IFontePose fontePose;
        /// <summary>NPC: Animator do corpo visível (ossos dos braços e dedos para o IK e o trecho da linha).</summary>
        [System.NonSerialized] public Animator animadorPose;
        /// <summary>NPC: toque na linha agora (0..1 dos 6 cm do empinar_parado_APROVADA), como <see cref="Jogo.PuxadaLinha"/>.</summary>
        [System.NonSerialized] public float puxadaNpc;
        IFontePose Fonte => jogador != null ? jogador : fontePose;
        Animator AnimPose => jogador != null ? (jogador.personagem != null ? jogador.personagem.Animator : null) : animadorPose;
        float Puxada => jogador != null ? Jogo.PuxadaLinha : puxadaNpc;
        /// <summary>Escala do corpo em relação ao do Blender (criança menor): o jogador é o próprio corpo do Blender (1).</summary>
        float Esc => jogador != null || fontePose == null ? 1f : Mathf.Max(0.3f, fontePose.PoseEscala);
        Vector3 escalaManivela = Vector3.one;

        // Digo novo (pipa_parado/puxar_linha APROVADAS 11/10, feitas como o empinar_parado do jogador): o carretel de manivela
        // fica parado na frente da barriga, preso ao corpo (a mão esquerda segura o eixo nos dois clipes) e a linha sai do
        // tambor, passa pela mão direita e vai para a pipa.
        bool fixoCorpo;
        Vector3 centroFixo;

        /// <summary>Carretel de manivela no referencial do personagem (centro do tambor, m: x direita, y cima, z frente).</summary>
        public void ManivelaFixaNoCorpo(Vector3 centroLocal)
        {
            if (manivela == null) return;
            fixoCorpo = true; centroFixo = centroLocal;
            recolhendo = true; Trocar();
        }

        /// <summary>Mão do motor (o modelo do Configurar, antes de qualquer corpo Genies): para onde o carretel volta na desmontagem.</summary>
        Mao maoMotor;

        /// <summary>
        /// 12/11/2026 (agente o12b): o corpo Genies do NPC foi desmontado longe (AvatarJogador.DesmontarNpc) — o carretel volta à mão
        /// do motor invisível, como antes da 1ª montagem (a linha da pipa continua saindo dela). Na remontagem, UsarVisual põe na mão nova.
        /// </summary>
        public void VoltarAoMotor()
        {
            if (maoMotor != null && maoMotor.osso != null) mao = maoMotor;
        }

        public void Configurar(Transform personagem, Transform pivot, float comp)
        {
            mao = Mao.Medir(personagem, "RightHand");
            maoMotor = mao;
            raiz = personagem;
            var fonte = Resources.Load<GameObject>("CarretelManivela/carretel_manivela");
            if (fonte != null)
            {
                // malha do Blender: centro do tambor na origem, manivela em −X (lado da manivela) e puxador em +Y no ângulo 0
                manivela = Instantiate(fonte).transform;
                manivela.name = "carretel_manivela";
                escalaManivela = manivela.localScale;
                foreach (var r in manivela.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
                manivela.gameObject.SetActive(false);
            }
            piv = pivot;
            comprimento = comp;
            var p = GetComponent<Personagem>();
            if (p != null) p.carretel = this;
            LateUpdate();
        }

        /// <summary>Carretel na mão do avatar visível (Genies), não na do modelo escondido.</summary>
        public void UsarVisual(Transform raizVisual)
        {
            var m = raizVisual != null ? Mao.Medir(raizVisual, "RightHand") : null;
            if (m != null) mao = m;
            maoEsq = raizVisual != null ? Mao.Medir(raizVisual, "LeftHand") : null;   // 26/11 (T04)
        }

        public void Visivel(bool v)
        {
            if (v == visivel || piv == null) return;
            visivel = v;
            Trocar();
        }

        void Trocar()
        {
            piv.gameObject.SetActive(visivel && !recolhendo);
            if (manivela != null) manivela.gameObject.SetActive(visivel && recolhendo);
            if (carretelNovo != null) carretelNovo.gameObject.SetActive(visivel && recolhendo);   // 26/11 (T04)
        }

        float proximaTroca;

        /// <summary>
        /// 17/10/2026 (Eduardo: "a linha do Digo tá se dividindo em dois"): o Digo novo tem dois esqueletos — o antigo, desligado
        /// (Digo_antigo_desligado_*), e o do digo_novo, que aparece. Configurar media a mão do primeiro "RightHand" achado (o do
        /// desligado), e a linha nascia no ar a 0,5 m da mão de verdade. Se o osso medido não está ativo, mede de novo na malha visível.
        /// </summary>
        void MaoDaMalhaVisivel()
        {
            if (mao != null && mao.osso != null && mao.osso.gameObject.activeInHierarchy) return;
            if (Time.time < proximaTroca || raiz == null) return;
            proximaTroca = Time.time + 1f;
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled) continue;
                var r = smr.transform;
                while (r.parent != null && r.parent != raiz) r = r.parent;
                var m = Mao.Medir(r, "RightHand");
                if (m != null && m.osso != null && m.osso.gameObject.activeInHierarchy) { mao = m; return; }
            }
        }

        void LateUpdate()
        {
            if (mao == null || piv == null) return;
            // T5: o carretel caseiro some se o motor do carretel for remontado (manivela nova): põe de volta
            if (nivelNaMao > 0 && caseiro == null && manivela != null && !Demo.CarreteisQuebrada.EhCarretilha(nivelNaMao)) { int n = nivelNaMao; nivelNaMao = -1; UsarCarretel(n, nivelLinhaNaMao); }
            MaoDaMalhaVisivel();
            if (fixoCorpo)
            {
                var Rr = raiz.rotation; var up = Rr * Vector3.up;
                manivela.SetPositionAndRotation(raiz.TransformPoint(centroFixo), Quaternion.LookRotation(Vector3.Cross(-(Rr * Vector3.right), up), up));
                if (trecho == null)
                {
                    var go = new GameObject("linha_carretel_mao_digo");
                    trecho = go.AddComponent<LineRenderer>();
                    trecho.positionCount = 2; trecho.useWorldSpace = true;
                    trecho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    trecho.sharedMaterial = linhaPipa != null ? linhaPipa.sharedMaterial : new Material(Shader.Find("Sprites/Default"));
                    trecho.widthMultiplier = linhaPipa != null ? linhaPipa.widthMultiplier : 0.004f;
                    trecho.startColor = trecho.endColor = linhaPipa != null ? linhaPipa.startColor : new Color(0.95f, 0.95f, 0.95f);
                }
                trecho.enabled = visivel;
                trecho.SetPosition(0, manivela.position + up * RaioTambor);
                trecho.SetPosition(1, mao.Centro);
                Pipa.LarguraTrecho(trecho);   // 11/11/2026 (item 5): fio fino (0,8 mm / mín. 1,2 px), não a largura fixa da linha
                return;
            }
            var F = Fonte;   // 20/10/2026: o jogador ou o NPC que empina (EmpinarComoJogador)
            bool poseCarretel = manivela != null && F != null && F.PoseAtiva;
            bool e = poseCarretel && F.PoseClipe == ClipeEmpinar;
            bool r = poseCarretel && (F.PoseClipe == ClipeRecolher || e);
            empinando = e;
            if (r != recolhendo) { recolhendo = r; Trocar(); }
            if (trecho != null) trecho.enabled = e && visivel;
            if (recolhendo)
            {
                // mão esquerda no eixo, direita na manivela (recolher) ou na linha (empinar, manivela parada em cima):
                // o tambor fica na frente do umbigo, eixo atravessado
                var R = F.PoseRot;
                float a = e ? 0f : F.PoseQuadro / QuadrosVolta * 2f * Mathf.PI;
                var puxador = R * (Vector3.up * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a));
                // 20/10/2026: NPC menor que o corpo do Blender — tambor e carretel na mesma proporção do corpo (jogador: 1)
                if (jogador == null) manivela.localScale = escalaManivela * Esc;
                manivela.SetPositionAndRotation(F.PoseOrigem + R * (new Vector3(0f, AlturaTambor, FrenteTambor) * Esc),
                    Quaternion.LookRotation(Vector3.Cross(-(R * Vector3.right), puxador), puxador));
                OmbrosDoBlender();
                if (jogador != null) maosFP.ZerarCorrida();   // 02/12 (item 1): com a pipa na mão, o empinar fica idêntico
                if (e) PuxarLinha();
                temSaida = false;
                if (jogador != null) CarretelEMaosDoJogador(R, e);   // 26/11/2026 (T04): carretel novo, giro com a linha, primeira pessoa
                else CarretelNovoDoNpc(R, e);                        // 27/11/2026: NPC com o carretel novo no lugar do de manivela
                if (e) TrechoDaLinha();
                if (e && jogador != null && pipaJogador != null) pipaJogador.ColarNaMao(pontaPunho);   // 26/11 (T04): a linha desenhada sai da pinça
                return;
            }
            // 02/12/2026 (lote 01/12, item 1): 1ª pessoa sem pipa, andando/correndo — braços do clipe levados para a parte de baixo da tela
            if (jogador != null) maosFP.AplicarCorrida(AnimPose, jogador.transform, Camera.main, AjustesPipaJogador.Atual, pesoMaosCorrida, Time.deltaTime);
            // puxador no punho: o eixo do carretel passa pela mão (polegar→mindinho);
            // o tambor fica do lado do polegar, afastado meio carretel
            var eixo = mao.Lateral;
            piv.SetPositionAndRotation(mao.Centro + eixo * (comprimento * 0.42f), Quaternion.LookRotation(mao.Dedos, eixo));
        }

        /// <summary>
        /// 26/11/2026 (T04): só o jogador. Carretel novo no lugar do tambor (terceira pessoa) ou na mão esquerda (primeira pessoa), girando
        /// com a linha que sai/entra; braços da primeira pessoa (<see cref="MaosPipaPrimeiraPessoa"/>); ponto de saída da linha no tambor.
        /// </summary>
        /// <summary>
        /// 27/11/2026: NPC que empina — o carretel novo no mesmo lugar e referencial do tambor de manivela (centro do tambor, eixo X),
        /// na escala do corpo do NPC; a manivela fica escondida e continua só como referência da pose. A linha sai da borda do tambor
        /// novo, do lado da mão. Sem o modelo novo, fica o de manivela como antes.
        /// </summary>
        void CarretelNovoDoNpc(Quaternion R, bool e)
        {
            CarregarCarretelNovo();
            if (carretelNovo == null) return;
            EsconderManivela();
            if (carretelNovo.gameObject.activeSelf != visivel) carretelNovo.gameObject.SetActive(visivel);
            carretelNovo.localScale = escalaNovo * Esc;
            carretelNovo.SetPositionAndRotation(manivela.position, Quaternion.LookRotation(R * Vector3.forward, R * Vector3.up));
            if (mao != null) { saidaTambor = Saida(carretelNovo, raioNovo * Esc, mao.Centro); temSaida = true; }
        }

        void CarretelEMaosDoJogador(Quaternion R, bool e)
        {
            CarregarCarretelNovo();
            float dt = Time.deltaTime;
            GirarCarretel(dt);
            var aj = AjustesPipaJogador.Atual;
            var alvoPipa = pipaJogador != null && pipaJogador.Active ? pipaJogador.PosicaoVista : manivela.position + R * new Vector3(0f, 6f, 10f);
            bool fp = primeiraPessoaPipa && aj != null && aj.vooNovo;
            var objM = ObjetoCarretel;
            if (objM != null && (remedir || medidoDe != objM)) { MedirCarretel(objM, out meiaObj, out raioObj); medidoDe = objM; remedir = false; }
            if (fp && maoEsq == null && raiz != null) maoEsq = Mao.Medir(raiz, "LeftHand");
            bool mexeu = maosFP.Aplicar(AnimPose, jogador.transform, Camera.main, alvoPipa, aj, fp, fpLado, fpPuxando, fpSoltando, !e, dt, maoEsq, meiaObj, raioObj);
            if (carretelNovo != null)
            {
                EsconderManivela();
                if (carretelNovo.gameObject.activeSelf != visivel) carretelNovo.gameObject.SetActive(visivel);
                carretelNovo.SetPositionAndRotation(manivela.position, Quaternion.LookRotation(R * Vector3.forward, R * Vector3.up));
            }
            var obj = ObjetoCarretel;
            if (obj == null) return;
            if (mexeu && maosFP.Peso > 0f)
                obj.SetPositionAndRotation(Vector3.Lerp(obj.position, maosFP.CentroCarretel, maosFP.Peso), Quaternion.Slerp(obj.rotation, maosFP.RotCarretel, maosFP.Peso));
            // giro com a linha: o carretel novo sempre; o do nível só na primeira pessoa (na terceira a manivela segue o clipe, como antes)
            if (carretelNovo != null || mexeu) obj.rotation = obj.rotation * Quaternion.AngleAxis(giroCarretel, Vector3.right);
            if (carretelNovo != null || mexeu)
            {
                var paraOnde = alvoPipa;
                if (e && PontaPinca(out var pp)) paraOnde = pp;
                saidaTambor = Saida(obj, RaioObjeto, paraOnde);
                temSaida = true;
            }
        }

        /// <summary>
        /// 26/11 (conferência T04): meia largura (centro → face mais longe no eixo X) e raio externo (maior |y| ou |z|) do objeto do carretel,
        /// pelos cantos das caixas das malhas no referencial dele (vale com o giro de eixo do FBX nos filhos; malha não precisa ser legível).
        /// </summary>
        static void MedirCarretel(Transform obj, out float meia, out float raio)
        {
            meia = 0f; raio = 0f;
            var paraObj = obj.worldToLocalMatrix;
            foreach (var mf in obj.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds; var M = paraObj * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var q = M.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    var esc = obj.lossyScale;
                    meia = Mathf.Max(meia, Mathf.Abs(q.x * esc.x)); raio = Mathf.Max(raio, Mathf.Abs(q.y * esc.y), Mathf.Abs(q.z * esc.z));
                }
            }
            if (meia <= 0f) { meia = 0.08f; raio = 0.11f; }
        }

        /// <summary>Pinça da mão direita (ponta do polegar + nó do indicador), a mesma do <see cref="TrechoDaLinha"/>.</summary>
        bool PontaPinca(out Vector3 p)
        {
            p = Vector3.zero;
            var an = AnimPose; if (an == null) return false;
            var pd = an.GetBoneTransform(HumanBodyBones.RightThumbDistal); var pi = an.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            if (pd == null || pi == null || ind == null) return false;
            p = (pd.position + (pd.position - pi.position) * 0.8f + ind.position) * 0.5f;
            return true;
        }

        // Clavícula no clipe recolher_pipa_APROVADA, no referencial da pose: nasce em x ±0,007 (Blender). No avatar do jogo
        // ela nasce em ±0,022 (esqueleto do avatar, medido em Play em 05/10), e com a pose aplicada osso a osso as duas
        // mãos ficavam 1,5 cm para fora do eixo e da manivela. Aqui cada mão volta à posição do Blender por IK de dois
        // ossos (cotovelo deslocado junto), mantendo a rotação da mão e dos dedos da pose.
        const float ClaviculaBlender = 0.007f;
        static readonly HumanBodyBones[] BracoE = { HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand };
        static readonly HumanBodyBones[] BracoD = { HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };

        void OmbrosDoBlender()
        {
            var F = Fonte; var an = AnimPose;
            if (an == null || F == null) return;
            float peso = Mathf.Clamp01(F.PosePeso);
            var R = F.PoseRot; var O = F.PoseOrigem;
            foreach (var (ossos, lado) in new[] { (BracoE, -1f), (BracoD, 1f) })
            {
                var clav = an.GetBoneTransform(ossos[0]); var braco = an.GetBoneTransform(ossos[1]);
                var ante = an.GetBoneTransform(ossos[2]); var mao = an.GetBoneTransform(ossos[3]);
                if (clav == null || braco == null || ante == null || mao == null) continue;
                float dx = lado * ClaviculaBlender * Esc - (Quaternion.Inverse(R) * (clav.position - O)).x;
                var desl = R * new Vector3(dx * peso, 0f, 0f);
                var rm = mao.rotation;
                IK.DoisOssos(braco, ante, mao, mao.position + desl, ante.position + desl, 1f);
                mao.rotation = rm;
            }
        }

        static readonly HumanBodyBones[] BracoDireito = { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };

        /// <summary>
        /// Toque na linha (botão de puxar, <see cref="Jogo.PuxadaLinha"/>; NPC: <see cref="puxadaNpc"/>): a mão da linha vai até 6 cm para trás e para
        /// baixo (0,55 contra a linha, 0,83 para baixo), como no empinar_parado_APROVADA; a mão e os dedos mantêm a rotação.
        /// </summary>
        void PuxarLinha()
        {
            float k = Puxada;
            var F = Fonte; var an = AnimPose;
            if (k <= 0.0005f || an == null || F == null) return;
            var braco = an.GetBoneTransform(BracoDireito[0]); var ante = an.GetBoneTransform(BracoDireito[1]); var mao = an.GetBoneTransform(BracoDireito[2]);
            if (braco == null || ante == null || mao == null) return;
            // direção da linha no quadro da varredura (empinar_lados: guinada -10 -32·cos, elevação 32° a 40° cruzando)
            float g = -10f - 32f * Mathf.Cos(2f * Mathf.PI * F.PoseQuadro / 60f);
            float el = (32f + 8f * Mathf.Max(0f, (g + 15f) / 37f)) * Mathf.Deg2Rad; float gr = g * Mathf.Deg2Rad;
            var dir = new Vector3(-Mathf.Sin(gr) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(gr) * Mathf.Cos(el));
            var puxa = F.PoseRot * (-dir * 0.55f - Vector3.up * 0.83f).normalized * (0.06f * k * Esc);
            var rm = mao.rotation;
            IK.DoisOssos(braco, ante, mao, mao.position + puxa, ante.position + puxa, 1f);
            mao.rotation = rm;
        }

        /// <summary>Trecho da linha do alto do tambor até o punho: entra por baixo (mindinho) e sai por cima (polegar/indicador).</summary>
        void TrechoDaLinha()
        {
            var F = Fonte; var an = AnimPose;
            if (an == null || F == null) return;
            var pd = an.GetBoneTransform(HumanBodyBones.RightThumbDistal); var pi = an.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var min = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (pd == null || pi == null || ind == null || min == null) return;
            var pontaPolegar = pd.position + (pd.position - pi.position) * 0.8f;
            pontaPunho = (pontaPolegar + ind.position) * 0.5f;
            if (trecho == null)
            {
                var go = new GameObject("linha_carretel_punho");
                trecho = go.AddComponent<LineRenderer>();
                trecho.positionCount = 3; trecho.useWorldSpace = true;
                trecho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (linhaPipa != null)
            {
                trecho.sharedMaterial = linhaPipa.sharedMaterial; trecho.widthMultiplier = linhaPipa.widthMultiplier;
                trecho.startColor = linhaPipa.startColor; trecho.endColor = linhaPipa.endColor;
            }
            trecho.enabled = visivel;
            var inicio = temSaida ? saidaTambor : manivela.position + F.PoseRot * Vector3.up * (RaioTambor * Esc);   // 26/11 (T04): saída no tambor
            if (jogador != null && maosFP.Peso > 0.5f)
            {
                // 26/11/2026 (T04): primeira pessoa — do tambor direto à pinça, com a folga da linha (dando linha: curva; puxando: esticada)
                var aj = AjustesPipaJogador.Atual;
                float alvoF = (aj != null ? aj.folgaTrechoMao : 0.035f) * (fpSoltando ? 1f : fpPuxando ? 0f : 0.35f);
                folgaTrecho += (alvoF - folgaTrecho) * (1f - Mathf.Exp(-8f * Time.deltaTime));
                const int NT = 8;
                if (trecho.positionCount != NT) trecho.positionCount = NT;
                var corda = pontaPunho - inicio;
                var baixo = Vector3.ProjectOnPlane(Vector3.down, corda.sqrMagnitude > 1e-8f ? corda.normalized : Vector3.up);
                if (baixo.sqrMagnitude > 1e-6f) baixo.Normalize();
                for (int i = 0; i < NT; i++)
                {
                    float t = i / (float)(NT - 1);
                    trecho.SetPosition(i, inicio + corda * t + baixo * (folgaTrecho * 4f * t * (1f - t)));
                }
            }
            else
            {
                if (trecho.positionCount != 3) trecho.positionCount = 3;
                trecho.SetPosition(0, inicio);
                trecho.SetPosition(1, min.position);
                trecho.SetPosition(2, pontaPunho);
            }
            Pipa.LarguraTrecho(trecho);   // 11/11/2026 (item 5): fio fino (0,8 mm / mín. 1,2 px), não a largura fixa da linha
        }

        void OnDestroy()
        {
            if (trecho != null) Destroy(trecho.gameObject);
            if (piv != null) Destroy(piv.gameObject);
            if (manivela != null) Destroy(manivela.gameObject);
            if (carretelNovo != null) Destroy(carretelNovo.gameObject);   // 26/11 (T04)
        }
    }
}
