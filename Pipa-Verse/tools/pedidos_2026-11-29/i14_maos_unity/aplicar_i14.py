# -*- coding: utf-8 -*-
"""ITEM 14 — aplica as edições MÍNIMAS nos .cs (relendo do disco; cada troca confere o trecho exato e falha sem mexer se ele mudou).
Uso: python aplicar_i14.py <pasta_saida>   -> grava as versões novas em <pasta_saida> (cópia; quem copia para Assets é o comando
     condicionado ao play=False, com as travas dos arquivos)."""
import sys, os, io

SCR = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"


def trocar(txt, velho, novo, nome, n=1):
    c = txt.count(velho)
    if c != n: raise SystemExit(f"[{nome}] trecho esperado {n}x, achado {c}x:\n{velho[:200]}")
    return txt.replace(velho, novo)


FORMATO = {}
BOM = bytes([0xEF, 0xBB, 0xBF]); CR = chr(13); LF = chr(10)


def ler(nome):
    raw = open(SCR + nome, "rb").read()
    bom = raw.startswith(BOM); crlf = (CR + LF).encode() in raw
    FORMATO[nome] = (bom, crlf)
    t = raw.decode("utf-8-sig")
    return t.replace(CR + LF, LF)


def gravar(caminho, nome, t):
    bom, crlf = FORMATO[nome]
    if crlf: t = t.replace(LF, CR + LF)
    open(caminho, "wb").write((BOM if bom else b"") + t.encode("utf-8"))


# ============================================================================================ CarretelNaMao.cs
def carretel(t):
    N = "CarretelNaMao.cs"
    t = trocar(t, '''        public const string ClipeRecolher = "pose_recolher_pipa";
        /// <summary>Empinando: mão esquerda no eixo, direita na linha (empinar_lados_APROVADA, varredura da mão da linha).</summary>
        public const string ClipeEmpinar = "pose_empinar_lados";''', '''        // 02/12/2026 (lote 29/11, item 14 — Eduardo: "Aprovado, pode levar ao unity"): as 8 animações das mãos feitas à mão no Blender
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
        }''', N)
    t = trocar(t, '''        // Medidas do clipe recolher_pipa_APROVADA (pipa_genies.blend), no referencial da pose (pés, frente): o corpo fica
        // parado, então o tambor tem lugar fixo; a manivela dá 1 volta por ciclo (18 quadros), começando em cima e
        // descendo pela frente.
        const float FrenteTambor = 0.2472f, AlturaTambor = 0.8671f, QuadrosVolta = 18f;
''', '', N)
    # visível: com uma animação do item 14 tocando o carretel aparece mesmo com a pipa guardada (chegada, pegar o fio, emenda)
    t = trocar(t, '''        public void Visivel(bool v)
        {''', '''        /// <summary>02/12/2026 (item 14): o carretel aparece com a pipa fora da mochila OU com uma animação das mãos tocando.</summary>
        bool VisivelEf => visivel || recolhendo;

        public void Visivel(bool v)
        {''', N)
    t = trocar(t, '''            if (manivela != null) manivela.gameObject.SetActive(visivel && recolhendo);
            if (carretelNovo != null) carretelNovo.gameObject.SetActive(visivel && recolhendo);   // 26/11 (T04)''',
               '''            if (manivela != null) manivela.gameObject.SetActive(VisivelEf && recolhendo);
            if (carretelNovo != null) carretelNovo.gameObject.SetActive(VisivelEf && recolhendo);   // 26/11 (T04)''', N)
    t = trocar(t, '''            bool poseCarretel = manivela != null && F != null && F.PoseAtiva;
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
                OmbrosDoBlender();''', '''            // 02/12/2026 (item 14): qualquer das 8 animações das mãos — o carretel segue a animação DELE (o mesmo do Blender, quadro
            // a quadro) e a linha sai da pinça da mão direita
            bool poseCarretel = manivela != null && F != null && F.PoseAtiva && EhClipeI14(F.PoseClipe);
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
                manivela.SetPositionAndRotation(F.PoseOrigem + R * (pc * Esc) + desl, R * rc);
                OmbrosDoBlender();''', N)
    t = trocar(t, '''                if (e) PuxarLinha();
                temSaida = false;''', '''                temSaida = false;''', N)
    # carretel novo do NPC: no lugar e na rotação da animação
    t = trocar(t, '''            if (carretelNovo.gameObject.activeSelf != visivel) carretelNovo.gameObject.SetActive(visivel);
            carretelNovo.localScale = escalaNovo * Esc;
            carretelNovo.SetPositionAndRotation(manivela.position, Quaternion.LookRotation(R * Vector3.forward, R * Vector3.up));''',
               '''            if (carretelNovo.gameObject.activeSelf != VisivelEf) carretelNovo.gameObject.SetActive(VisivelEf);
            carretelNovo.localScale = escalaNovo * Esc;
            carretelNovo.SetPositionAndRotation(manivela.position, manivela.rotation);   // 02/12 (item 14): o carretel da animação''', N)
    # jogador: sem braço calculado — os braços são os do clipe aprovado; o CameraRig (i01) enquadra pinça, punho e carretel deles
    i0 = t.index("        void CarretelEMaosDoJogador(Quaternion R, bool e)")
    i1 = t.index("        /// <summary>\n        /// 26/11 (conferência T04): meia largura")
    t = t[:i0] + '''        void CarretelEMaosDoJogador(Quaternion R, bool e)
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
            // giro com a linha que sai/entra, por cima do giro da própria animação (girar: a mão empurra o disco)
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

''' + t[i1:]
    # toque de 6 cm calculado (substituído pela animação 'puxada'): APAGADO
    i0 = t.index("        static readonly HumanBodyBones[] BracoDireito =")
    i1 = t.index("        /// <summary>Trecho da linha do alto do tambor até o punho")
    t = t[:i0] + t[i1:]
    t = trocar(t, '''        /// <summary>NPC: toque na linha agora (0..1 dos 6 cm do empinar_parado_APROVADA), como <see cref="Jogo.PuxadaLinha"/>.</summary>
        [System.NonSerialized] public float puxadaNpc;
''', '', N)
    t = trocar(t, '''        float Puxada => jogador != null ? Jogo.PuxadaLinha : puxadaNpc;
''', '', N)
    t = trocar(t, "        Mao maoEsq;" + LF, "", N)
    t = trocar(t, '''            maoEsq = raizVisual != null ? Mao.Medir(raizVisual, "LeftHand") : null;   // 26/11 (T04)''' + LF, "", N)
    t = trocar(t, '''            if (jogador != null && maosFP.Peso > 0.5f)''', '''            if (jogador != null && primeiraPessoaPipa)''', N)
    t = trocar(t, '''        // A pose vem por IFontePose (o Jogador já é um); para o jogador NADA muda: com 'jogador' preenchido tudo é lido dele,
        // a puxada vem de Jogo.PuxadaLinha e a escala é 1.''', '''        // A pose vem por IFontePose (o Jogador já é um); para o jogador NADA muda: com 'jogador' preenchido tudo é lido dele
        // e a escala é 1.''', N)
    return t


# ============================================================================================ MaosPipaPrimeiraPessoa.cs (mínimo)
def maos(t):
    N = "MaosPipaPrimeiraPessoa.cs"
    ancora = "        public static MaosPipaPrimeiraPessoa Ativa { get; private set; }"
    # o empinar calculado (braços levados à tela, círculo do recolher, puxada/dar linha por deslocamento): substituído pelas animações
    # aprovadas — APAGADO (a corrida do item 1 e a câmera continuam)
    i0 = t.index("        /// <summary>" + LF + "        /// Um quadro. <paramref name=\"ativo\"/>")
    i1 = t.index("        // ================================================================ 02/12/2026 (lote 01/12, item 1): braços da corrida")
    t = t[:i0] + t[i1:]
    t = trocar(t, "        float ladoS, puxS, solS, recS, circulo;" + LF, "", N)
    t = trocar(t, "        bool temCarretel;" + LF, "", N)
    t = trocar(t, "        /// <summary>Centro do carretel e rotação base (eixo de giro = X local) para este quadro.</summary>" + LF
               + "        public Vector3 CentroCarretel { get; private set; }" + LF
               + "        public Quaternion RotCarretel { get; private set; } = Quaternion.identity;" + LF, "", N)
    t = trocar(t, ancora, ancora + '''

        /// <summary>
        /// 02/12/2026 (lote 29/11, item 14): empinando, os braços são os da animação aprovada (pose_i14_*, nada calculado por cima). O
        /// <see cref="CarretelNaMao"/> publica aqui a pinça, o punho direito e o carretel DELA, para o <see cref="CameraRig"/> (i01)
        /// continuar enquadrando mãos e carretel na 1ª pessoa como antes.
        /// </summary>
        public void PublicarPontosDoClipe(Animator an, Vector3 pinca, Vector3 punho, bool temCarretelVisto, Vector3 carretel, float raioCarretelVisto)
        {
            var cam = Camera.main;
            var olho = CameraRig.AncoraMaosFP ?? (cam != null ? cam.transform.position : punho);
            animUsado = an; Ativa = this; QuadroPontos = Time.frameCount;
            PincaRel = pinca - olho; PunhoRel = punho - olho;
            RaioMaoVista = Mathf.Max(0.03f, RaioBracoD > 0f ? RaioBracoD : 0.04f);
            TemCarretelVisto = temCarretelVisto; CarretelRel = carretel - olho; RaioCarretelVisto = raioCarretelVisto;
        }''', N)
    return t


# ============================================================================================ Jogo.cs (PosePipa)
def jogo(t):
    N = "Jogo.cs"
    t = trocar(t, '''        string poseAnt; float poseAntQ, poseTrocaT = 99f, puxaT, poseT;''', '''        string poseAnt; float poseAntQ, poseTrocaT = 99f, poseT;''', N)
    t = trocar(t, '''        /// <summary>Puxada na linha agora (0..1 dos 6 cm do empinar_parado_APROVADA) e o quadro da varredura (para o carretel).</summary>
        public static float PuxadaLinha;''', '''        /// <summary>Tranco na linha agora (1 = a animação da puxada tocando, item 14).</summary>
        public static float PuxadaLinha;''', N)
    i0 = t.index("        /// <summary>Toque na linha do empinar_parado_APROVADA: sobe rápido (0,06 do ciclo) e volta devagar (0,22).</summary>\n        static float Toque(")
    i1 = t.index("        string trocaDe; float trocaDeQ, entradaT;")
    t = t[:i0] + '''        // ---- 02/12/2026 (lote 29/11, item 14 — Eduardo: "Aprovado, pode levar ao unity"): as 8 animações das mãos aprovadas
        // (CarretelNaMao.Clipe*, pose_i14_*, 24 q/s) nos momentos da pipa que já existem. Uma vez (pelo estado da pipa, qualquer que seja
        // quem mudou): Guardada → Voando = lançamento; Recolhendo → Guardada (a pipa chegou à mão) = chegada; Perdida → Guardada
        // (pegou a pipa caída) = pegar o fio + emenda. Em laço: Recolhendo = recolher; no ar: clique (baixar) = puxada, Z (recolher
        // pelo carretel) = girar, senão = pinça. Substituem a varredura empinar_lados, o recolher de manivela e o toque de 6 cm (APAGADOS).
        string maoUnica, maoDepois; float maoUnicaT; EstadoPipa estadoPose = EstadoPipa.Guardada;

        /// <summary>Toca uma animação das mãos uma vez (e a seguinte, se houver) por cima do que estiver tocando.</summary>
        void MaosUmaVez(string clipe, string depois = null) { maoUnica = clipe; maoDepois = depois; maoUnicaT = 0f; }

        /// <summary>
        /// Animações das mãos da pipa aplicadas direto nos ossos (Resources/pose_i14_*.json, PoseCalculadaGenies). Troca de uma para
        /// outra em 0,3 s; andando, quadril e pernas da caminhada e o tronco na pose (PesoPernas).
        /// </summary>
        void PosePipa(float dt)
        {
            MaoDaLinha(dt);
            if (carretelJogador != null) carretelJogador.linhaPipa = pipa.Linha;
            var est = pipa.state;
            if (estadoPose == EstadoPipa.Guardada && est == EstadoPipa.Voando) MaosUmaVez(CarretelNaMao.ClipeLancamento);
            else if (estadoPose == EstadoPipa.Recolhendo && est == EstadoPipa.Guardada) MaosUmaVez(CarretelNaMao.ClipeChegada);
            else if (estadoPose == EstadoPipa.Perdida && est == EstadoPipa.Guardada) MaosUmaVez(CarretelNaMao.ClipePegarFio, CarretelNaMao.ClipeEmenda);
            estadoPose = est;
            string clipe = null; float q = 0f;
            bool noChao = jogador.grounded && !jogador.Escalando;
            // a emenda agacha: andando, ela para (as outras seguem só no tronco)
            if (maoUnica != null && (!noChao || PoseCalculadaGenies.Quadros(maoUnica) < 2 || (maoUnica == CarretelNaMao.ClipeEmenda && jogador.speed > 0.3f)))
            { maoUnica = null; maoDepois = null; }
            if (maoUnica != null)
            {
                maoUnicaT += dt;
                float qq = maoUnicaT * CarretelNaMao.QPS_I14;
                if (qq > PoseCalculadaGenies.Quadros(maoUnica) - 1)
                {
                    maoUnica = maoDepois != null && PoseCalculadaGenies.Quadros(maoDepois) > 1 ? maoDepois : null;
                    maoDepois = null; maoUnicaT = 0f; qq = 0f;
                }
                if (maoUnica != null) { clipe = maoUnica; q = qq; }
            }
            if (clipe == null && noChao && est == EstadoPipa.Recolhendo) clipe = CarretelNaMao.ClipeRecolher;
            else if (clipe == null && noChao && empinando && (est == EstadoPipa.Voando || est == EstadoPipa.Caida))
                clipe = controles.baixar ? CarretelNaMao.ClipePuxada : controles.pull ? CarretelNaMao.ClipeGirar : CarretelNaMao.ClipeEmpinar;
            if (clipe != null && clipe != maoUnica)
            {
                if (PoseCalculadaGenies.Quadros(clipe) < 2) clipe = null;
                else
                {
                    if (poseAnt != clipe) poseT = 0f;
                    poseT += dt;
                    q = Mathf.Repeat(poseT * CarretelNaMao.QPS_I14, PoseCalculadaGenies.Quadros(clipe) - 1);
                }
            }
            // andando com a pipa na mão, quadril e pernas da caminhada e o tronco na pose (PesoPernas, como o soco andando)
            bool pernasAndam = clipe != null && jogador.speed > 0.3f;
            pernasPipa = Mathf.MoveTowards(pernasPipa, pernasAndam ? 0f : 1f, dt / Mathf.Max(0.01f, jogador.misturaPernasPipa));
            PuxadaLinha = clipe == CarretelNaMao.ClipePuxada ? 1f : 0f;

            if (clipe != null)
            {
                bool entrando = poseAnt == null;
                // troca de pose: a anterior fica no último quadro e some em 0,3 s
                if (!entrando && poseAnt != clipe) { trocaDe = poseAnt; trocaDeQ = poseAntQ; poseTrocaT = 0f; }
                poseTrocaT += dt;
                float mistura = trocaDe != null && poseTrocaT < TROCA_POSE ? 1f - Mathf.SmoothStep(0f, 1f, poseTrocaT / TROCA_POSE) : 0f;
                if (mistura <= 0f) trocaDe = null;
                // entrada (sem pose antes): a pose cresce sobre a animação normal em 0,25 s
                entradaT = entrando ? 0f : entradaT + dt;
                jogador.PesoCena = Mathf.Clamp01(entradaT / 0.25f);
                jogador.PesoPernas = pernasPipa;
                jogador.PoseCenaTransicao(clipe, q, jogador.transform.position, jogador.transform.rotation, trocaDe, trocaDeQ, mistura);
                poseAnt = clipe; poseAntQ = q;
            }
            else if (poseAnt != null)
            {
                poseAnt = null; trocaDe = null; pernasPipa = 1f;
                jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.PesoPernas = 1f;
            }
        }
''' + t[i1:]
    return t


# ============================================================================================ EmpinarComoJogador.cs (NPCs)
def npc(t):
    N = "EmpinarComoJogador.cs"
    t = trocar(t, '''        string clipe, trocaDe; float quadro, trocaDeQ, poseT, poseTrocaT = 99f, puxaT = 0.2f, maoVista, peso, escala = -1f;''',
               '''        string clipe, trocaDe; float quadro, trocaDeQ, poseT, poseTrocaT = 99f, maoVista, peso, escala = -1f;
        // 02/12/2026 (lote 29/11, item 14): as mesmas animações das mãos do jogador (CarretelNaMao.Clipe*, 24 q/s), pelo estado da
        // pipa do NPC: Guardada → Voando = lançamento; Recolhendo → Guardada = chegada (uma vez); Recolhendo = recolher; no ar:
        // baixar = puxada, pull = girar, senão pinça (em laço). Substituem a varredura empinar_lados, o recolher de manivela e o toque
        // de 6 cm (APAGADOS).
        string unica; float unicaT; EstadoPipa estAnt = EstadoPipa.Guardada;''', N)
    t = trocar(t, '''        /// <summary>Toque na linha agora (0..1), o equivalente do Jogo.PuxadaLinha do jogador.</summary>
        public float Puxada { get; private set; }

''', '', N)
    i0 = t.index("            string alvo = null; float q = 0f;\n            if (quer && !andando && k.state == EstadoPipa.Recolhendo")
    i1 = t.index("            if (alvo != null)\n            {\n                // troca de pose (empinar <-> recolher)")
    t = t[:i0] + '''            string alvo = null; float q = 0f;
            if (estAnt == EstadoPipa.Guardada && k.state == EstadoPipa.Voando) { unica = CarretelNaMao.ClipeLancamento; unicaT = 0f; }
            else if (estAnt == EstadoPipa.Recolhendo && k.state == EstadoPipa.Guardada) { unica = CarretelNaMao.ClipeChegada; unicaT = 0f; }
            estAnt = k.state;
            if (unica != null)
            {
                unicaT += dt;
                float qq = unicaT * CarretelNaMao.QPS_I14;
                if (!quer || qq > PoseCalculadaGenies.Quadros(unica) - 1) unica = null;
                else { alvo = unica; q = qq; }
            }
            if (alvo == null && quer && !andando && k.state == EstadoPipa.Recolhendo) alvo = CarretelNaMao.ClipeRecolher;
            else if (alvo == null && quer && noAr)
                alvo = bot.controls.baixar ? CarretelNaMao.ClipePuxada : bot.controls.pull ? CarretelNaMao.ClipeGirar : CarretelNaMao.ClipeEmpinar;
            if (alvo != null && alvo != unica)
            {
                if (PoseCalculadaGenies.Quadros(alvo) < 2) alvo = null;
                else
                {
                    if (clipe != alvo) poseT = 0f;
                    poseT += dt;
                    q = Mathf.Repeat(poseT * CarretelNaMao.QPS_I14, PoseCalculadaGenies.Quadros(alvo) - 1);
                }
            }
            pernas = Mathf.MoveTowards(pernas, alvo != null && pernasAndam ? 0f : 1f, dt / Mathf.Max(0.01f, misturaPernas));
            if (alvo != null && !AssumirFonte(raiz)) alvo = null;

''' + t[i1:]
    t = trocar(t, '''                // troca de pose (empinar <-> recolher): a anterior fica no último quadro e some em 0,3 s''',
               '''                // troca de pose: a anterior fica no último quadro e some em 0,3 s''', N)
    # o Toque() do NPC só servia à puxada calculada
    i0 = t.index("        /// <summary>Toque na linha do empinar_parado_APROVADA: sobe rápido")
    i1 = t.index("        /// <summary>Raiz do corpo Genies visível")
    t = t[:i0] + t[i1:]
    return t


# ============================================================================================ Demo/PreviaManobra.cs (prévia da loja)
def previa(t):
    N = "Demo/PreviaManobra.cs"
    t = trocar(t, '''                // 03/11/2026: corpo próprio da manobra no mesmo tempo do caminho; senão o empinar de lado a lado pela mão gravada
                qPose = clipeProprio ? qs * (quadrosClipe - 1) / Mathf.Max(1f, ppN - 1)
                                     : 15f - 15f * Mathf.Lerp(ppMao[a], ppMao[Mathf.Min(a + 1, ppN - 1)], qs - a);''', '''                // 03/11/2026: corpo próprio da manobra no mesmo tempo do caminho; senão (02/12, item 14) a pinça aprovada em laço —
                // a varredura de lado a lado (empinar_lados) foi substituída pelas animações das mãos e APAGADA
                qPose = clipeProprio ? qs * (quadrosClipe - 1) / Mathf.Max(1f, ppN - 1)
                                     : Mathf.Repeat(t * CarretelNaMao.QPS_I14, quadrosClipe - 1);''', N)
    return t


if __name__ == "__main__":
    saida = sys.argv[1]
    os.makedirs(saida, exist_ok=True)
    for nome, f in (("CarretelNaMao.cs", carretel), ("MaosPipaPrimeiraPessoa.cs", maos), ("Jogo.cs", jogo), ("EmpinarComoJogador.cs", npc), ("Demo/PreviaManobra.cs", previa)):
        novo = f(ler(nome))
        gravar(os.path.join(saida, os.path.basename(nome)), nome, novo)
        print("OK", nome)


