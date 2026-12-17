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
        // 02/12/2026 (lote 29/11, item 14 — Eduardo: "Aprovado, pode levar ao unity"): as 8 animações das mãos feitas à mão no Blender
        // (Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.blend, faixas NLA item14_corpo/item14_carretel), convertidas para
        // Resources/pose_i14_*.json (esqueleto Genies, 24 q/s, torção mão × antebraço repartida ¼ ½ ¾ nos ForeArmTwist) pela mesma conta
        // do exportador aprovado (tools/pedidos_2026-11-29/i14_maos_unity/converter_poses.py). Substituem pose_empinar_lados e
        // pose_recolher_pipa (APAGADAS), o toque de 6 cm calculado e a manivela girando na frente do umbigo.
        /// <summary>Recolher (F, a pipa vem até a mão): mão sobre mão acima da cabeça, em laço.</summary>
        public const string ClipeRecolher = "pose_i14_recolher";
        /// <summary>Segurando a pipa no ar: pinça na linha, em laço.</summary>
        public const string ClipeEmpinar = "pose_i14_pinca";
        /// <summary>Tranco (clique: baixar), em laço enquanto segura; recolher pelo carretel (Z), em laço; uma vez: soltar a pipa
        /// (lançamento), a pipa chega à mão (chegada), pegar o fio solto e a emenda (pipa perdida recuperada).</summary>
        public const string ClipePuxada = "pose_i14_puxada", ClipeGirar = "pose_i14_girar", ClipeLancamento = "pose_i14_lancamento",
            ClipeChegada = "pose_i14_chegada", ClipePegarFio = "pose_i14_pegar_fio", ClipeEmenda = "pose_i14_emenda";
        /// <summary>Quadros por segundo das animações do item 14 (a cena do Blender é de 24 q/s).</summary>
        public const float QPS_I14 = 24f;
        /// <summary>É uma das 8 animações das mãos da pipa (o carretel segue a animação dele e a linha sai da pinça).</summary>
        public static bool EhClipeI14(string clipe) => clipe != null && clipe.StartsWith("pose_i14_");

        [System.Serializable] class CarretelI14 { public string nome; public int quadros; public float[] pos; public float[] rot; }
        [System.Serializable] class CarretelI14Dados { public float fps; public CarretelI14[] takes; }
        static System.Collections.Generic.Dictionary<string, CarretelI14> carretelI14;

        /// <summary>
        /// Carretel da animação (objeto t06_Carretel_Novo do .blend aprovado, Resources/Pipa/i14_carretel.json) no quadro q: centro e
        /// rotação no referencial da pose (x direita, y cima, z frente; eixo de giro = X local, como o modelo). Falso sem o dado.
        /// </summary>
        static bool CarretelDoClipe(string clipe, float q, out Vector3 p, out Quaternion r)
        {
            p = Vector3.zero; r = Quaternion.identity;
            if (carretelI14 == null)
            {
                carretelI14 = new System.Collections.Generic.Dictionary<string, CarretelI14>();
                var ta = Resources.Load<TextAsset>("Pipa/i14_carretel");
                var d = ta != null ? JsonUtility.FromJson<CarretelI14Dados>(ta.text) : null;
                if (d != null && d.takes != null) foreach (var c0 in d.takes) if (c0 != null && c0.nome != null) carretelI14[c0.nome] = c0;
            }
            if (clipe == null || !carretelI14.TryGetValue(clipe, out var c) || c.quadros < 1 || c.pos == null || c.rot == null) return false;
            q = Mathf.Clamp(q, 0f, c.quadros - 1);
            int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, c.quadros - 1); float w = q - a;
            p = Vector3.Lerp(new Vector3(c.pos[3 * a], c.pos[3 * a + 1], c.pos[3 * a + 2]), new Vector3(c.pos[3 * b], c.pos[3 * b + 1], c.pos[3 * b + 2]), w);
            r = Quaternion.Slerp(new Quaternion(c.rot[4 * a], c.rot[4 * a + 1], c.rot[4 * a + 2], c.rot[4 * a + 3]),
                                 new Quaternion(c.rot[4 * b], c.rot[4 * b + 1], c.rot[4 * b + 2], c.rot[4 * b + 3]), w);
            return true;
        }
        /// <summary>Linha da pipa (material e largura do trecho carretel → punho).</summary>
        public LineRenderer linhaPipa;
        LineRenderer trecho;
        bool empinando;
        Vector3 pontaPunho;
        /// <summary>Carretel com manivela do clipe "recolher" (Resources/CarretelManivela, aprovado no Blender em 05/10).</summary>
        Transform manivela;
        bool recolhendo;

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
        /// <summary>Primeira pessoa: puxando / dando linha (só a folga do trecho carretel → pinça; os braços são as animações do item 14).</summary>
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
        Vector3 escalaNovo = Vector3.one;
        /// <summary>Onde a linha sai do tambor neste quadro (lado do tambor virado para a mão da linha).</summary>
        Vector3 saidaTambor; bool temSaida;
        /// <summary>O objeto que gira com a linha: o carretel novo ou o carretel do nível (manivela + recipiente).</summary>
        Transform ObjetoCarretel => carretelNovo != null ? carretelNovo : manivela;
        float RaioObjeto => carretelNovo != null ? raioNovo : RaioTambor * Esc;
        // 04/12/2026 (ep. 6, "UMA linha só saindo da mão"): comprimento (m) do trecho tambor → pinça (catenária de comprimento fixo; < 0 = medir)
        float compTrecho = -1f;
        readonly Vector3[] pontosTrecho = new Vector3[16];
        /// <summary>04/12/2026: folga mínima do trecho (fração da distância): 1 mm por metro, ≥ 6 ulp do float a ~860 m da origem.</summary>
        const float FOLGA_MIN_TRECHO = 0.001f;
        /// <summary>04/12/2026 (LEI: a linha não entra na mão nem no carretel): flecha máxima do trecho (m).</summary>
        const float FLECHA_MAX_TRECHO = 0.06f;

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

        /// <summary>06/12/2026 (item 2): raio (m) onde a linha enrola no carretel em uso (carretel novo: 80% do raio da aba medido da
        /// malha = 0,088 m, o miolo; do nível: o tambor/recipiente). O Jogo usa para o avanço da pose de girar (voltas/s = v / 2πr).</summary>
        public float RaioLinha => RaioObjeto;
        /// <summary>06/12/2026 (item 2): a pipa chegou à mão e a pose de girar está sumindo para a animação normal (o Jogo põe): o carretel
        /// vai embora na hora, em vez de ficar no ar enquanto as mãos descem (nada solto, mão fora do carretel).</summary>
        [System.NonSerialized] public bool saindoDoRecolher;

        // ---- 07/12/2026 (reformulação do combate de pipa, itens 3.2, 3.4 e 15): puxada de combate — o carretel cai da mão no chão
        // (gravidade, deita na face perto dos pés) e fica lá, ligado à linha, enquanto as duas mãos puxam; ao pegar de volta (trecho
        // final da emenda aprovada, quadros 88→120, carretel do chão para a mão) a posição sai do ponto onde ele caiu e entra suave na
        // trilha da animação em <see cref="MISTURA_PEGAR"/> s. Nunca aparece nem some de repente.
        /// <summary>Jogo: puxada de combate (carretel solto no chão). Só o jogador.</summary>
        [System.NonSerialized] public bool noChao;
        Vector3 chaoPos, chaoVel; Quaternion chaoRot; bool estavaNoChao, pousou; float misturaPegarT = -1f;
        const float MISTURA_PEGAR = 0.35f;
        /// <summary>Onde o carretel está no chão (para o monte de linha solta).</summary>
        public Vector3 PosicaoNoChao => chaoPos;
        public bool CarretelPousado => estavaNoChao && pousou;

        /// <summary>07/12/2026: o carretel larga da mão (posição/rotação de agora) e cai; a cada quadro gravidade até o chão dos pés.</summary>
        void CarretelCaindo(float dt)
        {
            var pes = jogador.transform.position;
            if (!estavaNoChao)
            {
                estavaNoChao = true; pousou = false;
                chaoPos = manivela.position; chaoRot = manivela.rotation; chaoVel = Vector3.zero;
            }
            float raio = Mathf.Max(0.02f, meiaObj);   // deitado na face: a meia largura (eixo X) fica na vertical
            // chão: raio para baixo dos pés (laje, calçada); sem nada, a altura dos pés
            float chao = pes.y;
            if (Physics.Raycast(new Vector3(chaoPos.x, pes.y + 0.6f, chaoPos.z), Vector3.down, out var hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(jogador.transform)) chao = hit.point.y;
            if (!pousou)
            {
                chaoVel.y -= 9.81f * dt;
                chaoPos += chaoVel * dt;
                // vai deitando na face (eixo X do carretel para cima) enquanto cai
                var alvo = Quaternion.FromToRotation(chaoRot * Vector3.right, Vector3.up) * chaoRot;
                chaoRot = Quaternion.Slerp(chaoRot, alvo, 1f - Mathf.Exp(-9f * dt));
                if (chaoPos.y <= chao + raio)
                {
                    chaoPos.y = chao + raio;
                    PipaVerse.Audio.SomCarretel.Toque(chaoPos, -chaoVel.y / 4f);   // o "toc" no chão (item 17)
                    if (chaoVel.y < -1.2f) chaoVel = new Vector3(0f, -chaoVel.y * 0.18f, 0f);   // um quique pequeno
                    else { chaoVel = Vector3.zero; pousou = true; chaoRot = Quaternion.FromToRotation(chaoRot * Vector3.right, Vector3.up) * chaoRot; }
                }
            }
            else chaoPos.y = chao + raio;   // laje/calçada mudou de altura embaixo (andou): acompanha o chão
        }
        /// <summary>06/12/2026 (item 2): a pose de girar está tocando — o giro do carretel vem da própria pose (1 volta da pose = 1 volta),
        /// já presa à velocidade da linha pelo Jogo; o giro pela linha (<see cref="giroCarretel"/>) fica parado (sem giro duplo).</summary>
        public bool GiroPelaPose { get; private set; }
        /// <summary>Diagnóstico do log [RECOLHER]: ângulo (graus) somado pela linha por cima da pose.</summary>
        public float GiroLinhaGraus => giroCarretel;

        /// <summary>Giro do carretel sincronizado com a linha: ângulo += (m/s de linha) / raio, limitado a giroMaxVoltas.</summary>
        void GirarCarretel(float dt)
        {
            if (pipaJogador == null) return;
            // 06/12 (item 2c): girando pela pose, o ângulo de antes fica (sem pulo) mas não soma mais nada
            var Fg = Fonte;
            GiroPelaPose = Fg != null && Fg.PoseAtiva && Fg.PoseClipe == ClipeGirar;
            if (GiroPelaPose) return;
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
        // A pose vem por IFontePose (o Jogador já é um); para o jogador NADA muda: com 'jogador' preenchido tudo é lido dele
        // e a escala é 1.
        /// <summary>NPC empinando (EmpinarComoJogador): de onde vem a pose (o jogador usa o campo <see cref="jogador"/>).</summary>
        [System.NonSerialized] public IFontePose fontePose;
        /// <summary>NPC: Animator do corpo visível (ossos dos braços e dedos para o IK e o trecho da linha).</summary>
        [System.NonSerialized] public Animator animadorPose;
        IFontePose Fonte => jogador != null ? jogador : fontePose;
        Animator AnimPose => jogador != null ? (jogador.personagem != null ? jogador.personagem.Animator : null) : animadorPose;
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
        }

        /// <summary>02/12/2026 (item 14): o carretel aparece com a pipa fora da mochila OU com uma animação das mãos tocando.</summary>
        bool VisivelEf => visivel || recolhendo;

        public void Visivel(bool v)
        {
            if (v == visivel || piv == null) return;
            visivel = v;
            Trocar();
        }

        void Trocar()
        {
            piv.gameObject.SetActive(visivel && !recolhendo);
            if (manivela != null) manivela.gameObject.SetActive(VisivelEf && recolhendo);
            if (carretelNovo != null) carretelNovo.gameObject.SetActive(VisivelEf && recolhendo);   // 26/11 (T04)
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
            // 07/12/2026 (combate de pipa): puxada de combate — carretel solto no chão, ligado à linha (o trecho carretel → mão continua)
            if (jogador != null && noChao && manivela != null)
            {
                CarretelCaindo(Time.deltaTime);
                misturaPegarT = -1f;
                if (!recolhendo) { recolhendo = true; Trocar(); }
                empinando = true;
                manivela.SetPositionAndRotation(chaoPos, chaoRot);
                maosFP.ZerarCorrida();
                temSaida = false;
                CarretelEMaosDoJogador(jogador.transform.rotation, true);
                TrechoPuxada();
                if (pipaJogador != null) pipaJogador.ColarNaMao(pontaPunho);
                return;
            }
            if (estavaNoChao) { estavaNoChao = false; misturaPegarT = 0f; }   // saiu do chão: a pose de pegar começa de onde ele está
            var F = Fonte;   // 20/10/2026: o jogador ou o NPC que empina (EmpinarComoJogador)
            // 02/12/2026 (item 14): qualquer das 8 animações das mãos — o carretel segue a animação DELE (o mesmo do Blender, quadro
            // a quadro) e a linha sai da pinça da mão direita
            bool poseCarretel = manivela != null && F != null && F.PoseAtiva && EhClipeI14(F.PoseClipe)
                && !(jogador != null && saindoDoRecolher);   // 06/12 (item 2): chegou à mão, o carretel sai junto com a pose
            bool e = poseCarretel;
            empinando = e;
            if (poseCarretel != recolhendo) { recolhendo = poseCarretel; Trocar(); }
            if (trecho != null) trecho.enabled = e && visivel;
            if (recolhendo)
            {
                var R = F.PoseRot;
                if (!CarretelDoClipe(F.PoseClipe, F.PoseQuadro, out var pc, out var rc)) CarretelDoClipe(ClipeEmpinar, 0f, out pc, out rc);
                // troca de animação (0,3 s): o carretel mistura com o da anterior no mesmo peso dos ossos (PoseCalculadaGenies)
                float qd = PoseCalculadaGenies.QuadrilEm(F.PoseClipe, F.PoseQuadro).y;
                if (F.PoseMistura > 0.001f && EhClipeI14(F.PoseClipe2) && CarretelDoClipe(F.PoseClipe2, F.PoseQuadro2, out var p2, out var r2))
                {
                    pc = Vector3.Lerp(pc, p2, F.PoseMistura); rc = Quaternion.Slerp(rc, r2, F.PoseMistura);
                    qd = Mathf.Lerp(qd, PoseCalculadaGenies.QuadrilEm(F.PoseClipe2, F.PoseQuadro2).y, F.PoseMistura);
                }
                // o corpo do jogo pode estar deslocado do da animação (sola do calçado do avatar, pernas andando): o carretel na mão vai
                // junto do quadril; pousado no chão (emenda: centro a 8 cm, deitado na face) fica no chão
                var hips = AnimPose != null ? AnimPose.GetBoneTransform(HumanBodyBones.Hips) : null;
                var desl = Vector3.zero;
                if (hips != null)
                {
                    var quadril = PoseCalculadaGenies.QuadrilEm(F.PoseClipe, F.PoseQuadro); quadril.y = qd;
                    desl = (hips.position - (F.PoseOrigem + R * (quadril * Esc))) * Mathf.Clamp01((pc.y - 0.085f) / 0.05f);
                }
                // 20/10/2026: NPC menor que o corpo do Blender — carretel na mesma proporção do corpo (jogador: 1)
                if (jogador == null) manivela.localScale = escalaManivela * Esc;
                var posTrilha = F.PoseOrigem + R * (pc * Esc) + desl; var rotTrilha = R * rc;
                if (misturaPegarT >= 0f)
                {
                    // 07/12/2026: pegando do chão — do ponto onde ele caiu para a trilha da animação, suave
                    misturaPegarT += Time.deltaTime;
                    float w = Mathf.SmoothStep(0f, 1f, misturaPegarT / MISTURA_PEGAR);
                    posTrilha = Vector3.Lerp(chaoPos, posTrilha, w); rotTrilha = Quaternion.Slerp(chaoRot, rotTrilha, w);
                    if (misturaPegarT >= MISTURA_PEGAR) misturaPegarT = -1f;
                }
                manivela.SetPositionAndRotation(posTrilha, rotTrilha);
                OmbrosDoBlender();
                if (jogador != null) maosFP.ZerarCorrida();   // 02/12 (item 1): com a pipa na mão, o empinar fica idêntico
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
            if (carretelNovo.gameObject.activeSelf != VisivelEf) carretelNovo.gameObject.SetActive(VisivelEf);
            carretelNovo.localScale = escalaNovo * Esc;
            carretelNovo.SetPositionAndRotation(manivela.position, manivela.rotation);   // 02/12 (item 14): o carretel da animação
            if (mao != null) { saidaTambor = Saida(carretelNovo, raioNovo * Esc, mao.Centro); temSaida = true; }
        }

        void CarretelEMaosDoJogador(Quaternion R, bool e)
        {
            CarregarCarretelNovo();
            float dt = Time.deltaTime;
            GirarCarretel(dt);
            var aj = AjustesPipaJogador.Atual;
            var alvoPipa = pipaJogador != null && pipaJogador.Active ? pipaJogador.PosicaoVista : manivela.position + R * new Vector3(0f, 6f, 10f);
            var objM = ObjetoCarretel;
            if (objM != null && (remedir || medidoDe != objM)) { MedirCarretel(objM, out meiaObj, out raioObj); medidoDe = objM; remedir = false; }
            if (carretelNovo != null)
            {
                EsconderManivela();
                if (carretelNovo.gameObject.activeSelf != VisivelEf) carretelNovo.gameObject.SetActive(VisivelEf);
                carretelNovo.SetPositionAndRotation(manivela.position, manivela.rotation);   // 02/12 (item 14): o carretel da animação
            }
            var obj = ObjetoCarretel;
            if (obj == null) return;
            // giro com a linha que sai/entra, por cima do giro da própria animação. 06/12 (item 2c): na pose de girar a linha não soma
            // (GirarCarretel parado): o disco gira só pela pose, cujo avanço o Jogo prende à velocidade da linha
            obj.rotation = obj.rotation * Quaternion.AngleAxis(giroCarretel, Vector3.right);
            var paraOnde = alvoPipa;
            if (e && PontaPinca(out var pp)) paraOnde = pp;
            saidaTambor = Saida(obj, RaioObjeto, paraOnde);
            temSaida = true;
            // 02/12/2026 (item 14): na 1ª pessoa os braços são os da animação aprovada (nada calculado por cima); a câmera da 1ª pessoa
            // (CameraRig, i01) continua enquadrando a pinça, o punho e o carretel — agora os da animação
            bool fp = primeiraPessoaPipa && aj != null && aj.vooNovo;
            var punho = AnimPose != null ? AnimPose.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (fp && punho != null && PontaPinca(out var pin))
                maosFP.PublicarPontosDoClipe(AnimPose, pin, punho.position, true, obj.position, Mathf.Sqrt(raioObj * raioObj + meiaObj * meiaObj));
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

        /// <summary>Trecho da linha do alto do tambor até o punho: entra por baixo (mindinho) e sai por cima (polegar/indicador).</summary>
        /// <summary>
        /// 07/12/2026 (combate de pipa, itens 10 e 16): na puxada a linha sai do carretel no chão, faz o monte de linha solta (a que as
        /// mãos puxaram, <see cref="Pipa.linhaSolta"/>: voltas de ~0,15 m no chão entre o carretel e os pés, uma por 0,9 m de linha), sobe
        /// à mão esquerda e chega à pinça da direita, onde a linha da pipa começa (<see cref="Pipa.ColarNaMao"/>). Nada some: cada metro
        /// puxado aparece no monte; ao enrolar, o monte diminui.
        /// </summary>
        void TrechoPuxada()
        {
            var an = AnimPose;
            if (an == null) return;
            var pd = an.GetBoneTransform(HumanBodyBones.RightThumbDistal); var pi = an.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var me = an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var mEsq = an.GetBoneTransform(HumanBodyBones.LeftHand);
            if (pd == null || pi == null || ind == null) return;
            var pontaPolegar = pd.position + (pd.position - pi.position) * 0.8f;
            pontaPunho = (pontaPolegar + ind.position) * 0.5f;
            if (trecho == null)
            {
                var go = new GameObject("linha_carretel_punho");
                trecho = go.AddComponent<LineRenderer>();
                trecho.useWorldSpace = true;
                trecho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (linhaPipa != null)
            {
                trecho.sharedMaterial = linhaPipa.sharedMaterial; trecho.widthMultiplier = linhaPipa.widthMultiplier;
                trecho.startColor = linhaPipa.startColor; trecho.endColor = linhaPipa.endColor;
            }
            trecho.enabled = visivel;
            var inicio = temSaida ? saidaTambor : chaoPos + Vector3.up * (RaioTambor * Esc);
            float solta = pipaJogador != null ? Mathf.Max(0f, pipaJogador.linhaSolta) : 0f;
            const float RAIO_VOLTA = 0.15f, POR_VOLTA = 0.9f; const int PTS_VOLTA = 10, MAX_VOLTAS = 14;
            int voltas = Mathf.Min(MAX_VOLTAS, Mathf.CeilToInt(solta / POR_VOLTA));
            float ultima = voltas > 0 ? (solta - (voltas - 1) * POR_VOLTA) / POR_VOLTA : 0f;   // fração da volta de cima
            var pes = jogador.transform.position;
            var centro = Vector3.Lerp(chaoPos, pes, 0.45f); centro.y = chaoPos.y - Mathf.Max(0.02f, meiaObj) + 0.004f;
            int max = 1 + MAX_VOLTAS * PTS_VOLTA + 2;
            if (pontosPuxada == null || pontosPuxada.Length != max) pontosPuxada = new Vector3[max];
            int k = 0;
            pontosPuxada[k++] = inicio;
            float giro = Mathf.Atan2(chaoPos.z - centro.z, chaoPos.x - centro.x);
            for (int v = 0; v < voltas; v++)
            {
                float frac = v == voltas - 1 ? Mathf.Clamp01(ultima) : 1f;
                float rv = RAIO_VOLTA * (0.85f + 0.3f * Mathf.Repeat(v * 0.618f, 1f));   // voltas desencontradas (laços soltos)
                for (int i = 1; i <= PTS_VOLTA; i++)
                {
                    float a = giro + 2f * Mathf.PI * frac * i / PTS_VOLTA + v * 0.9f;
                    pontosPuxada[k++] = centro + new Vector3(Mathf.Cos(a) * rv, 0.003f * v, Mathf.Sin(a) * rv);
                }
            }
            pontosPuxada[k++] = me != null ? me.position : (mEsq != null ? mEsq.position : pontaPunho);
            pontosPuxada[k++] = pontaPunho;
            if (trecho.positionCount != k) trecho.positionCount = k;
            for (int i = 0; i < k; i++) trecho.SetPosition(i, pontosPuxada[i]);
        }
        Vector3[] pontosPuxada;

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
            if (jogador != null && primeiraPessoaPipa)
            {
                // 04/12/2026 (ep. 6, Eduardo: "UMA linha só saindo da mão, nunca cara de vareta"): era uma parábola de folga fixa pela
                // distância, com folga 0 na puxada de braço (fpPuxando) — reta e rígida. Agora é a CATENÁRIA EXATA de comprimento fixo sob a
                // carga da linha de verdade (peso + vento com as rajadas, Pipa.DirecaoCargaLinha): dedo prendendo = comprimento fixo (a
                // barriga muda com as mãos); dando linha = comprimento → distância + folga. Flecha limitada a FLECHA_MAX_TRECHO (LEI: a linha
                // não entra na mão nem no carretel). Termina em pontaPunho, onde ColarNaMao começa a linha da pipa: uma linha só.
                var aj = AjustesPipaJogador.Atual;
                float folgaMax = Mathf.Max(0f, aj != null ? aj.folgaTrechoMao : 0.023f);
                const int NT = 16;
                if (trecho.positionCount != NT) trecho.positionCount = NT;
                float dist = Vector3.Distance(inicio, pontaPunho);
                float tetoL = dist + Mathf.Min(folgaMax, 8f * FLECHA_MAX_TRECHO * FLECHA_MAX_TRECHO / (3f * Mathf.Max(dist, 0.05f)));
                if (compTrecho < 0f) compTrecho = dist + 0.35f * folgaMax;
                if (fpSoltando) compTrecho += (tetoL - compTrecho) * (1f - Mathf.Exp(-8f * Time.deltaTime));
                compTrecho = Mathf.Clamp(compTrecho, dist * (1f + FOLGA_MIN_TRECHO), Mathf.Max(tetoL, dist * (1f + FOLGA_MIN_TRECHO)));
                var carga = pipaJogador != null ? pipaJogador.DirecaoCargaLinha(0.5f * (inicio + pontaPunho), pontaPunho - inicio) : Vector3.down;
                Catenaria(inicio, pontaPunho, compTrecho, carga, NT, pontosTrecho);
                for (int i = 0; i < NT; i++) trecho.SetPosition(i, pontosTrecho[i]);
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

        /// <summary>
        /// 04/12/2026 (ep. 6): catenária EXATA de comprimento <paramref name="L"/> de <paramref name="a"/> a <paramref name="b"/> sob carga
        /// uniforme na direção <paramref name="carga"/>, em <paramref name="n"/> pontos igualmente espaçados no comprimento.
        /// sinh(ξ)/ξ = √(L² − v²)/d_h (Newton), A = d_h/(2ξ), x₀ = d_h/2 − A·atanh(v/L), y = A·[cosh((x − x₀)/A) − cosh(x₀/A)],
        /// x(s) = x₀ + A·asinh(s/A − sinh(x₀/A)). Com a corda perto da direção da carga, a carga é DESVIADA de propósito até ficar a
        /// ≥ 60° da corda (SEN_MIN 0,87): senão a curva faz gancho (até 167° em 10% do comprimento) e desce para dentro do tambor.
        /// </summary>
        static void Catenaria(Vector3 a, Vector3 b, float L, Vector3 carga, int n, Vector3[] saida)
        {
            var D = b - a; float dist = D.magnitude;
            if (dist < 1e-5f) { for (int i = 0; i < n; i++) saida[i] = a; return; }
            var dHat = D / dist;
            var up = -(carga.sqrMagnitude > 1e-8f ? carga.normalized : Vector3.down);
            const float SEN_MIN = 0.87f;
            var perp = up - dHat * Vector3.Dot(up, dHat);
            if (perp.magnitude < SEN_MIN)
            {
                if (perp.sqrMagnitude < 1e-10f) { perp = Vector3.Cross(dHat, Vector3.right); if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dHat, Vector3.forward); }
                perp.Normalize();
                up = dHat * (Mathf.Sign(Vector3.Dot(up, dHat)) * Mathf.Sqrt(1f - SEN_MIN * SEN_MIN)) + perp * SEN_MIN;
            }
            float v = Vector3.Dot(D, up); var hv = D - up * v; float hd = hv.magnitude; var ex = hv / hd;
            double r = System.Math.Sqrt(System.Math.Max((double)L * L - (double)v * v, (double)hd * hd * (1.0 + 1e-9))) / hd;
            double xi = r < 3.0 ? System.Math.Sqrt(6.0 * (r - 1.0)) : System.Math.Log(2.0 * r) + System.Math.Log(System.Math.Log(2.0 * r));
            if (xi < 1e-4) xi = 1e-4;
            for (int k = 0; k < 30; k++)
            {
                double f = System.Math.Sinh(xi) - r * xi, df = System.Math.Cosh(xi) - r;
                if (df < 1e-12) { xi *= 1.5; continue; }
                double nx = xi - f / df; if (nx <= 0.0) nx = 0.5 * xi;
                bool fim = System.Math.Abs(nx - xi) < 1e-12; xi = nx; if (fim) break;
            }
            double A = hd / (2.0 * xi);
            double vl = System.Math.Max(-0.999999, System.Math.Min(0.999999, v / (double)L));
            double x0 = 0.5 * hd - A * 0.5 * System.Math.Log((1.0 + vl) / (1.0 - vl));
            double sh0 = System.Math.Sinh(x0 / A), ch0 = System.Math.Cosh(x0 / A);
            for (int i = 0; i < n; i++)
            {
                double s = L * (i / (double)(n - 1)), u = s / A - sh0;
                double x = x0 + A * System.Math.Log(u + System.Math.Sqrt(u * u + 1.0));
                double y = A * (System.Math.Cosh((x - x0) / A) - ch0);
                saida[i] = a + ex * (float)x + up * (float)y;
            }
            saida[0] = a; saida[n - 1] = b;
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
