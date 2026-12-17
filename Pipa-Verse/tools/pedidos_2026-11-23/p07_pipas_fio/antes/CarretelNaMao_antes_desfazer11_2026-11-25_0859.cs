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
        /// <summary>25/11/2026 (P04_PELE_BRACO_2): NPC sem a pose calculada — o carretel sai de dentro da mão (medido no Play, p07_medir
        /// "PEGADA"), em unidades locais do piv (escala junto com a criança). Jogador: não muda.</summary>
        public static Vector3 AjustePegadaNpc = new Vector3(0f, 0f, 0f);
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
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Demo.CarreteisQuebrada.TingirLinha(g, nivelLinha);
            }
            var mr = manivela.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = g == null;
            RaioTambor = g != null ? RaioLinhaCaseiro[Mathf.Clamp(nivel, 1, 3)] : 0.036f;
        }

        public Vector3 PontoLinha => fixoCorpo ? (mao != null ? mao.Centro : manivela.position) : empinando ? pontaPunho : recolhendo ? manivela.position + Vector3.up * (RaioTambor * Esc) : piv.position + piv.up * (comprimento * 0.15f);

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
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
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
                if (e) { PuxarLinha(); TrechoDaLinha(); }
                return;
            }
            // puxador no punho: o eixo do carretel passa pela mão (polegar→mindinho);
            // o tambor fica do lado do polegar, afastado meio carretel
            var eixo = mao.Lateral;
            piv.SetPositionAndRotation(mao.Centro + eixo * (comprimento * 0.42f), Quaternion.LookRotation(mao.Dedos, eixo));
            if (jogador == null && AjustePegadaNpc != Vector3.zero) piv.position += piv.TransformVector(AjustePegadaNpc);   // 25/11 (P04_PELE_BRACO_2)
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
            trecho.SetPosition(0, manivela.position + F.PoseRot * Vector3.up * (RaioTambor * Esc));
            trecho.SetPosition(1, min.position);
            trecho.SetPosition(2, pontaPunho);
            Pipa.LarguraTrecho(trecho);   // 11/11/2026 (item 5): fio fino (0,8 mm / mín. 1,2 px), não a largura fixa da linha
        }

        void OnDestroy()
        {
            if (trecho != null) Destroy(trecho.gameObject);
            if (piv != null) Destroy(piv.gameObject);
            if (manivela != null) Destroy(manivela.gameObject);
        }
    }
}
