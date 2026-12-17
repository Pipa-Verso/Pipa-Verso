using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if GENIES_SDK
using Cysharp.Threading.Tasks;
#endif

namespace PipaVerse
{
    /// <summary>
    /// PRÓLOGO · A CAIXA (Bíblia Mestra P1, 15/10/2026). Jogo novo começa aqui:
    ///  Cena 1 — o adulto (1ª pessoa, sem rosto) no antigo quarto: caixa, foto apagada, telefone ignorado, carretel girado.
    ///           02/12/2026 (lote 01/12, item 5): um quarto só (o "Quarto depois"), o mesmo da Cena 2; o quarto do adulto foi apagado.
    ///  Cena 2 — criação da criança por fragmentos de memória no antigo quarto: espelho (corpo/pele/cabelo/rosto),
    ///           guarda-roupa (roupas; as roupas sobre a cama foram retiradas a pedido do Eduardo), caderno (nome) e a voz
    ///           de fora perguntando o apelido. Alguém bate no portão.
    ///  Cena 3 — o reencontro: o Digo no portão da casa do jogador (G131, Vila do Alto), escolha da reação, os dois correm
    ///           pela rua e surge o título. Depois, o Digo pergunta tutorial × explorar (regra da Bíblia: tutorial opcional).
    /// Falas entre aspas na Bíblia estão ao pé da letra; as narrações e as reações do Digo marcadas "(proposta)" são minhas.
    /// </summary>
    public partial class Jogo
    {
        bool emPrologo;
        public bool EmPrologo => emPrologo;
        /// <summary>Vento do jogo (pistas do vento da Pracinha, leitura do vento do Capítulo 1).</summary>
        public Vento VentoAtual => vento;
        CampoTextoUI campoTexto;
        Transform salaPrologo;
        readonly List<Interativo> interativosPrologo = new List<Interativo>();
        bool fragEspelho, fragRoupa, fragCaderno, vozChamou;
        /// <summary>03/11/2026: o apelido já foi dito e a porta do quarto está liberada (o CriarFragmentos a recria junto).</summary>
        bool portaLiberada;
        /// <summary>02/12/2026 (lote 01/12, item 5): o branco do carretel passou e a Cena 2 começou (o quarto é o mesmo).</summary>
        bool cena2Comecou;
        Coroutine vibracoes;
        AudioSource somPrologo;

        static Dialogo.Fala N(string texto) => Dialogo.F("", texto);   // narração (cartão de baixo, sem nome)

        // ================================================================ cena própria do quarto (06/11/2026, agente PP)
        // LEI do Eduardo (06/11/2026): "a cena do quarto abre SÓ o quarto". Antes o quarto era um objeto dentro da ReeloCity e o Novo
        // Jogo carregava a cidade inteira só para mostrá-lo (12 GB de RAM e a placa de 2 GB cheia já no quarto). Agora o quarto (as duas
        // salas do Prólogo, o jogador, a câmera, a luz e o pós) é a cena Quarto, com este mesmo Jogo: Novo Jogo e Continuar com o
        // Prólogo por fazer abrem só ela (TelaAbertura). Ao sair pela porta (depois da cutscene P3) o quarto sai da memória, a cidade
        // carrega com a tela de carregamento e continua o Prólogo na calçada da G131 (ContinuarPrologoNaRua), no mesmo ponto de antes.

        /// <summary>Este Jogo está na cena do quarto do Prólogo (sem a cidade).</summary>
        bool NoQuarto => gameObject.scene.name == TelaAbertura.QUARTO;
        /// <summary>O Prólogo foi pedido na cidade (Continuar no meio dele, -revisao, editor): abre a cena do quarto e começa lá.</summary>
        static bool irDiretoParaPrologo;
        /// <summary>O estado do jogo que sai do quarto pela porta (nome, apelido, avatar, roupas) e entra na cidade sem passar pelo disco.</summary>
        static EstadoDemo estadoDoQuarto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarQuarto() { irDiretoParaPrologo = false; estadoDoQuarto = null; }

        /// <summary>As salas do Prólogo estão nesta cena (na cena do quarto; na cidade só numa build antiga).</summary>
        static bool SalasDoPrologoAqui()
        {
            var raiz = GameObject.Find("Interiores");
            return raiz != null && raiz.transform.Find("Interior_prologo_crianca") != null;
        }

        /// <summary>Ponto de entrada do quarto do adulto (o jogador fica no chão do quarto enquanto a cena carrega e a cutscene toca).</summary>
        static Vector3? EntradaDoQuarto()
        {
            var raiz = GameObject.Find("Interiores");
            var sala = raiz != null ? raiz.transform.Find("Interior_prologo_crianca") : null;
            var e = sala != null ? sala.Find("entrada") : null;
            return e != null ? e.position : (Vector3?)null;
        }

        /// <summary>Teste (-teste-quarto): o jogador está numa sala do Prólogo, na cena do quarto.</summary>
        internal bool TesteNoQuarto => NoQuarto && salaPrologo != null && salaPrologo.gameObject.activeInHierarchy && tela == TelaDemo.Jogo;
        /// <summary>Teste: o Prólogo continua na cidade, já fora do quarto, com o jogo na tela.</summary>
        internal bool TesteNaRua => !NoQuarto && salaPrologo == null && tela == TelaDemo.Jogo && telaCarregando != null && !telaCarregando.Aberta;
        /// <summary>
        /// 11/11/2026 (Eduardo, item 10): dentro do quarto não há pulo. Pular junto à parede achava o telhado da sala como topo de laje
        /// (EscaladaLaje) e o jogador saía do quarto por cima do teto. Vale na cena do quarto, numa sala do Prólogo ligada e nas salas
        /// fechadas (Interior_* fora do mapa, ex.: o quarto da casa); lojas de vitrine no mapa e a rua continuam com pulo.
        /// </summary>
        // 11/11/2026 (Eduardo): "o pulo é só fora dos estabelecimentos" — dentro de qualquer loja (vitrine no mapa ou sala fechada) também sem pulo
        internal bool SemPuloNoQuarto => NoQuarto || (salaPrologo != null && salaPrologo.gameObject.activeInHierarchy) || DentroDeLoja || DentroDeSalaFechada;
        /// <summary>Teste: sai pela porta como depois do apelido e da cutscene P3.</summary>
        internal void TesteSairDoQuarto() { fragEspelho = fragRoupa = fragCaderno = vozChamou = portaLiberada = true; EncerrarPassosQuarto(); SairParaORuaDepoisDoVideo(); }
        /// <summary>Teste: pausa → Menu inicial.</summary>
        internal void TesteVoltarAoMenu() => VoltarAoMenuInicial();

        /// <summary>
        /// Na cidade estes sistemas também agiam dentro do quarto e fazem parte do que se vê e se ouve nele: o ciclo de dia e noite
        /// (luz ambiente, reflexo, exposição e balanço de branco do pós), os sons (ambiente e passos pelo chão) e a montagem do
        /// jogador/câmera do GTA4 (tremor, desfoque, clima, movimento). Na cena do quarto eles nascem aqui, iguais, uma vez.
        /// </summary>
        void SistemasDoQuarto()
        {
            if (CicloDiaNoite.Instancia == null) new GameObject("CicloDiaNoite").AddComponent<CicloDiaNoite>();
            if (FindFirstObjectByType<Audio.SonsCidade>() == null && Audio.BancoSons.Atual != null) new GameObject("SonsCidade").AddComponent<Audio.SonsCidade>();
            if (GTA4.MontagemJogadorMundo.Ligado && FindFirstObjectByType<GTA4.MontagemJogadorMundo>() == null) new GameObject("GTA4_JogadorMundo").AddComponent<GTA4.MontagemJogadorMundo>();
        }

        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>
        static EstadoDemo TomarEstadoDoQuarto() { var e = estadoDoQuarto; estadoDoQuarto = null; return e; }

        /// <summary>
        /// Saiu pela porta do quarto: escurece, grava, e a cidade carrega por cima da tela de carregamento (o quarto sai antes).
        /// 02/12/2026 (item 4): <paramref name="destino"/> = PrologoNaRua (fim do Prólogo, reencontro) ou SaiuDoQuarto (quarto do
        /// jogador fora do Prólogo: a cidade continua o save na calçada da G131).
        /// </summary>
        IEnumerator IrParaCidadeDoQuarto(TelaAbertura.Escolha destino = TelaAbertura.Escolha.PrologoNaRua)
        {
            emTransicao = true;
            if (escurecer == null) CriarEscurecer();
            escurecer.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.28f) { escurecer.color = new Color(0, 0, 0, t); yield return null; }
            escurecer.color = Color.black;
            estado.Salvar();
            estadoDoQuarto = estado;
            Debug.Log("[Prologo] saiu do quarto: carregando a cidade (o quarto sai da memória antes)");
            if (!TelaAbertura.Passar(TelaAbertura.CIDADE, destino)) { estadoDoQuarto = null; emTransicao = false; }
        }

        /// <summary>
        /// Na cidade, vindo da porta do quarto: o Prólogo continua na calçada da G131 (o mesmo ponto e a mesma câmera de quando o
        /// quarto era dentro da cidade), com o Digo esperando e o reencontro 0,9 s depois.
        /// </summary>
        void ContinuarPrologoNaRua()
        {
            menu.Mostrar(false);
            AplicarModelo(estado.modelo);
            AplicarEquipamento();
            EntrarNoJogo();
            emPrologo = true;
            MotorHistoria.EmCena = true;   // campanha: sem briga
            fragEspelho = fragRoupa = fragCaderno = vozChamou = portaLiberada = true;   // o quarto já foi feito
            EncerrarPassosQuarto();
            if (campoTexto == null) { campoTexto = gameObject.AddComponent<CampoTextoUI>(); campoTexto.Configurar(hud.canvas, entrada); }
            if (somPrologo == null) { somPrologo = gameObject.AddComponent<AudioSource>(); somPrologo.playOnAwake = false; somPrologo.spatialBlend = 0f; }
            pipa.Guardar();
            HudDoMundo(false);
            hud.Objetivo("");
            rig.primeiraPessoa = false;
            distanciaFora = 5.5f;   // a distância da câmera na rua depois do quarto (EntrarSalaPrologo)
            ColocarNaCalcadaDoPrologo();
            Invoke(nameof(Reencontro), 0.9f);
        }

        // ================================================================ início
        void IniciarPrologo()
        {
            // 06/11/2026 (PP): na cidade não há mais o quarto: abre a cena dele e começa lá
            if (!NoQuarto && !SalasDoPrologoAqui() && TelaAbertura.QuartoNoBuild)
            {
                Debug.Log("[Prologo] pedido na cidade: abrindo a cena do quarto");
                irDiretoParaPrologo = true;
                Time.timeScale = 1f;
                SceneManager.LoadScene(TelaAbertura.QUARTO);
                return;
            }
            menu.Mostrar(false);
            estado.Resetar();
            estado.Salvar();
            emPrologo = true;
            MotorHistoria.EmCena = true;   // campanha: sem briga
            fragEspelho = fragRoupa = fragCaderno = vozChamou = portaLiberada = cena2Comecou = false;
            EncerrarPassosQuarto();
            if (campoTexto == null) { campoTexto = gameObject.AddComponent<CampoTextoUI>(); campoTexto.Configurar(hud.canvas, entrada); }
            if (somPrologo == null) { somPrologo = gameObject.AddComponent<AudioSource>(); somPrologo.playOnAwake = false; somPrologo.spatialBlend = 0f; }
#if GENIES_SDK
            AplicarModelo(Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1)));
            if (!avatarJogador.Pronto) avatarJogador.Carregar(estado.avatarGenies).Forget();
#endif
            EntrarNoJogo();
            pipa.Guardar();
            gps.MostrarMini(false);
            HudDoMundo(false);
            hud.Objetivo("");
            StartCoroutine(Transicao(() =>
            {
                EntrarSalaPrologo("prologo_crianca");   // 02/12/2026 (lote 01/12, item 5): um quarto só, o "Quarto depois", desde a 1ª cena
                // 01/12/2026 (bug 9, Eduardo: "o avatar não pode ficar sem cabeça"; b20, trazido da PipaVerse-Web em 02/12): o quarto do
                // Prólogo em 3ª pessoa. Antes era 1ª pessoa olhando para baixo (pitch −0,6): com a cabeça escondida da câmera, o corpo
                // aparecia por dentro (buraco do pescoço, ombros e jaqueta). Agora a câmera fica atrás e acima do ombro, olhando um pouco
                // para baixo: a caixa no chão continua aparecendo logo de cara (CameraRig: elevação 19°, presa no cômodo pelo CameraInterior)
                rig.primeiraPessoa = false;
                rig.distancia = 2.0f;
                rig.pitch = PITCH_QUARTO_PROLOGO;
            }));
            Invoke(nameof(Cena1), 1.0f);
        }

        /// <summary>01/12/2026 (bug 9): pitch da câmera de 3ª pessoa ao entrar no quarto do Prólogo (negativo = olhando para baixo).</summary>
        const float PITCH_QUARTO_PROLOGO = -0.15f;

        /// <summary>Liga a sala (fora do mapa), põe o jogador na entrada e troca a luz de fora pela de dentro.</summary>
        void EntrarSalaPrologo(string id)
        {
            if (salaPrologo != null) salaPrologo.gameObject.SetActive(false);
            var raiz = GameObject.Find("Interiores");
            salaPrologo = raiz != null ? raiz.transform.Find("Interior_" + id) : null;
            if (salaPrologo == null) { CameraInterior.Sair(); Debug.LogError($"[Prologo] sala {id} não está na cena"); return; }
            salaPrologo.gameObject.SetActive(true);
            // 20/10/2026: quarto fora do mapa: câmera presa no cômodo e só ele aparece (fundo escuro no lugar do céu e da cidade)
            CameraInterior.Entrar(rig.camera, salaPrologo, true);
            Debug.Log($"[Prologo] sala {salaPrologo.name}");
            var e = salaPrologo.Find("entrada");
            jogador.Teleportar(e.position);
            jogador.transform.rotation = Quaternion.LookRotation(e.forward);
            rig.yaw = Mathf.Atan2(e.forward.x, -e.forward.z);
            rig.pitch = 0.25f;     // 3ª pessoa: câmera na altura do ombro, sem colar no teto
            distanciaFora = 5.5f;
            rig.distancia = 2.0f;
            LuzDeDentro(true);
            AbaixarBrilhoLampadas(salaPrologo);
            LigarEspelhos(salaPrologo);
            ColocarFotoEquipe(salaPrologo);
        }

        /// <summary>
        /// Fotografia da caixa (16/10/2026, aprovada pelo Eduardo): Digo criança com a bandeira da equipe e o rosto do jogador
        /// apagado pela luz (Bíblia P1). A imagem vai numa folha fina por cima da caixinha "Foto_Equipe" que veio do Blender.
        /// </summary>
        // ---------------- a foto na mão (16/10/2026, segurar_foto_APROVADA): o adulto pega a foto e olha para ela com o braço
        // estendido, segurando pelo canto de cima entre a polpa do polegar (frente) e a do indicador (atrás). 01/12/2026 (bug 9): a
        // câmera vê a foto por cima do ombro (CameraOmbro, abaixo), com a cabeça inteira; antes era nos olhos, com a cabeça escondida.
        const string CLIPE_FOTO = "pose_segurar_foto";
        // 21/10/2026 (T01, pegar_foto_chao_APROVADA): antes a foto subia sozinha até a mão. Agora o jogador vai ao lugar,
        // abaixa, a mão desce até a foto NO CHÃO, pega pelo canto e sobe com ela; o último quadro emenda no quadro 0 do ciclo
        // aprovado pose_segurar_foto (mesmo referencial origem/rot).
        const string CLIPE_PEGAR = "pose_pegar_foto_chao";
        [System.Serializable] class DadosPegar { public int quadros; public float d, e, psi; public float[] q; }
        DadosPegar pegar;
        Renderer fotoNoChao;
        float[] fotoQuadros; int fotoN;
        bool segurandoFoto;
        /// <summary>Corpo à mostra enquanto segura a foto ou gira o carretel (o Jogo lê isto na visibilidade do corpo).</summary>
        public bool CorpoNaFoto => segurandoFoto || CorpoNoCarretel;   // 21/10/2026 (T02): girando o carretel o corpo também aparece
        /// <summary>Marca no save: o jogador já soltou uma pipa (o aviso "F soltar a pipa" passa a aparecer).</summary>
        public const string JA_SOLTOU_PIPA = "ja_soltou_pipa";
        float nearAntes = -1f;
        Transform fotoNaMao, cabecaFoto;
        // 01/12/2026 (bug 9): a cabeça não é mais escondida da câmera (o EsconderCabeca de 17/10 saiu): com a câmera por cima do
        // ombro ela fica à mostra, inteira, também no espelho.

        /// <summary>Osso da cabeça do corpo que aparece (o mesmo critério de antes: o primeiro Animator humano ligado do jogador).</summary>
        bool AcharCabecaFoto()
        {
            if (cabecaFoto == null)
                foreach (var a in jogador.GetComponentsInChildren<Animator>())
                    if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.Head) is Transform h) { cabecaFoto = h; ossosOmbro = null; break; }
            return cabecaFoto != null;
        }

        /// <summary>Meia diagonal (m) da foto na mão (quad de 15 × 10,8 cm): o tamanho que o enquadramento fechado mostra.</summary>
        const float RAIO_FOTO = 0.092f;

        /// <summary>
        /// Câmera da foto (no lugar da câmera da cena enquanto ele pega e segura a foto). 01/12/2026 (bug 9): por cima do ombro
        /// (<see cref="CameraOmbro"/>), olhando a foto; antes era nos olhos, com a cabeça escondida e o corpo visto por dentro.
        /// Roda no Update (para o resto do quadro ver a câmera certa) e de novo antes do render, com a pose do quadro já aplicada.
        /// </summary>
        bool CameraNaFoto()
        {
            if (CameraNoCarretel()) return true;   // 21/10/2026 (T02): girando o carretel, a câmera olha para ele
            if (!segurandoFoto || fotoNaMao == null) return SaidaDaFoto();
            if (!AcharCabecaFoto()) return false;
            return CameraOmbro(fotoNaMao.position, RAIO_FOTO, Tri.Frente(jogador.facing));
        }

        /// <summary>Duração (s) da volta suave para a câmera do jogo quando ele solta a foto.</summary>
        const float CAM_FOTO_SAIDA = 0.35f;
        /// <summary>Último lugar, rotação e campo de visão da câmera do ombro (a volta suave sai deles).</summary>
        Quaternion camFotoRot; Vector3 camFotoPos; float camFotoFov; int camFotoQuadro = -1;
        float camFotoSaida = -1f;

        // ================================================================ 01/12/2026 (bug 9): câmera por cima do ombro
        // Eduardo (vídeo da 1ª missão): "o avatar não pode ficar sem cabeça; refaz a cena para a câmera nunca pegar esse ângulo feio".
        // A foto e o carretel são vistos POR CIMA DO OMBRO: a câmera fica atrás e acima da cabeça, do lado da mão direita, olhando o
        // objeto. O rosto nunca entra (Bíblia P1: o adulto "sem rosto") e a cabeça nunca some. Com o objeto na mão, na altura do peito,
        // o enquadramento fecha (campo de visão menor: o objeto ocupa OMBRO_FRACAO da meia altura da tela) e a foto/as iniciais ficam
        // legíveis; pegando do chão fica aberto, mais alto e mais de lado (o tronco curvado não tampa o objeto). A câmera nunca entra no
        // corpo (esferas da cabeça, pescoço, peito, barriga e quadril) nem sai do cômodo (CameraInterior.Prender); se o lugar escolhido
        // está tampado (parede, móvel ou o próprio corpo na frente do objeto), passa para o próximo candidato (mais aberto, o outro
        // ombro, alto atrás) e fica nele. Posição, mira e campo de visão entram suaves a partir da câmera de 3ª pessoa.
        /// <summary>Segurando o objeto: quanto a câmera fica acima, atrás e ao lado do osso da cabeça (m).</summary>
        const float OMBRO_CIMA = 0.25f, OMBRO_TRAS = 0.5f, OMBRO_LADO = 0.3f;
        /// <summary>Pegando do chão: acima, atrás e ao lado do osso da cabeça (m).</summary>
        const float OMBRO_CIMA_CHAO = 0.4f, OMBRO_TRAS_CHAO = 0.45f, OMBRO_LADO_CHAO = 0.55f;
        /// <summary>Altura do objeto acima dos pés (m) em que o enquadramento vai do "no chão" (0) ao "na mão" (1).</summary>
        const float OMBRO_ALT0 = 0.5f, OMBRO_ALT1 = 1.0f;
        /// <summary>Na mão, o objeto ocupa esta fração da meia altura da tela; o campo de visão não fecha abaixo de OMBRO_FOV_MIN graus.</summary>
        const float OMBRO_FRACAO = 0.5f, OMBRO_FOV_MIN = 24f;
        /// <summary>Constante de tempo (s) da posição, da mira e do campo de visão.</summary>
        const float OMBRO_SUAVE = 0.15f;
        /// <summary>Folga (m) da câmera até a superfície das esferas do corpo.</summary>
        const float OMBRO_FOLGA = 0.05f;
        /// <summary>Tempo (s) com o candidato atual tampado antes de trocar (não fica pulando de lado num quadro ruim).</summary>
        const float OMBRO_TROCA = 0.2f;
        /// <summary>O cômodo encurtou o candidato mais que isto (m): conta como tampado (parede/móvel atrás ou do lado da cabeça).</summary>
        const float OMBRO_ENCURTOU = 0.15f;
        /// <summary>Raio (m) das esferas do corpo: cabeça (com o cabelo), pescoço, peito, barriga, quadril.</summary>
        static readonly float[] RAIO_OSSO_OMBRO = { 0.2f, 0.1f, 0.22f, 0.2f, 0.2f };
        /// <summary>Fração do raio que conta para "o corpo tampa o objeto" (a esfera é folgada; o corpo de verdade é mais fino).</summary>
        const float OMBRO_TAMPA = 0.7f;
        /// <summary>Ossos: cabeça, pescoço, peito, barriga, quadril, mão direita (pode faltar algum: a esfera dele não conta).</summary>
        Transform[] ossosOmbro;
        Vector3 camOmbroPos, camOmbroMira, camOmbroBasePos, camOmbroBaseMira;
        float camOmbroFov, camOmbroBaseFov, camOmbroRuim, fovAntesOmbro = -1f;
        bool camOmbroTem; int camOmbroQuadro = -1, camOmbroLado = 1, camOmbroCand;

        bool AcharOssosOmbro()
        {
            if (!AcharCabecaFoto()) return false;
            if (ossosOmbro != null) return true;
            var an = cabecaFoto.GetComponentInParent<Animator>();
            ossosOmbro = new Transform[6];
            ossosOmbro[0] = cabecaFoto;
            if (an != null && an.isHuman)
            {
                ossosOmbro[1] = an.GetBoneTransform(HumanBodyBones.Neck);
                var peito = an.GetBoneTransform(HumanBodyBones.UpperChest);
                ossosOmbro[2] = peito != null ? peito : an.GetBoneTransform(HumanBodyBones.Chest);
                ossosOmbro[3] = an.GetBoneTransform(HumanBodyBones.Spine);
                ossosOmbro[4] = an.GetBoneTransform(HumanBodyBones.Hips);
                ossosOmbro[5] = an.GetBoneTransform(HumanBodyBones.RightHand);
            }
            return true;
        }

        /// <summary>Centro da esfera <paramref name="i"/> do corpo (a da cabeça fica 10 cm acima do osso, no meio do crânio).</summary>
        bool CentroOmbro(int i, out Vector3 c)
        {
            var t = ossosOmbro != null ? ossosOmbro[i] : null;
            bool tem = t != null;
            c = tem ? t.position + (i == 0 ? Vector3.up * 0.1f : Vector3.zero) : Vector3.zero;
            return tem;
        }

        /// <summary>Lugar desejado do candidato <paramref name="i"/>: 0 = ombro da mão, 1 = o mesmo mais aberto, 2 = o outro ombro,
        /// 3 = o outro mais aberto, 4 = alto atrás da cabeça. <paramref name="w"/>: 0 = objeto no chão, 1 = na mão.</summary>
        Vector3 CandidatoOmbro(int i, Vector3 cab, Vector3 fr, Vector3 lado, float w)
        {
            float cima = Mathf.Lerp(OMBRO_CIMA_CHAO, OMBRO_CIMA, w), tras = Mathf.Lerp(OMBRO_TRAS_CHAO, OMBRO_TRAS, w), ld = Mathf.Lerp(OMBRO_LADO_CHAO, OMBRO_LADO, w);
            int s = camOmbroLado;
            switch (i)
            {
                case 0: break;
                case 1: ld *= 1.6f; break;
                case 2: s = -s; break;
                case 3: s = -s; ld *= 1.6f; break;
                default: cima += 0.3f; tras += 0.1f; ld = 0.1f; break;
            }
            return cab + Vector3.up * cima - fr * tras + lado * (ld * s);
        }

        /// <summary>Candidato preso no cômodo (a partir do meio da cabeça) e fora do corpo; <paramref name="encurtou"/> = o cômodo
        /// trouxe a câmera mais de OMBRO_ENCURTOU m para perto da cabeça.</summary>
        Vector3 LugarOmbro(int i, Vector3 cab, Vector3 fr, Vector3 lado, float w, out bool encurtou)
        {
            var desejado = CandidatoOmbro(i, cab, fr, lado, w);
            var presa = CameraInterior.Prender(cab + Vector3.up * 0.1f, desejado);
            encurtou = (presa - desejado).sqrMagnitude > OMBRO_ENCURTOU * OMBRO_ENCURTOU;
            return ForaDoCorpo(presa);
        }

        /// <summary>Penalidade do lugar <paramref name="p"/> olhando <paramref name="alvo"/>: 4 = dentro do corpo, 2 = parede/móvel atrás
        /// da cabeça ou na frente do objeto, 1 = o próprio corpo na frente do objeto (0 = bom).</summary>
        int PenalidadeOmbro(Vector3 p, bool encurtou, Vector3 alvo, float raio)
        {
            int pen = encurtou ? 2 : 0;
            var d = alvo - p; float L = d.magnitude;
            var u = L > 1e-4f ? d / L : Vector3.forward;
            float ate = Mathf.Max(0f, L - raio);   // a reta vai até a borda do objeto (ele mesmo fica fora da conta)
            for (int i = 0; i < 5; i++)
            {
                if (!CentroOmbro(i, out var c)) continue;
                float r = RAIO_OSSO_OMBRO[i];
                var pc = c - p;
                if (pc.sqrMagnitude < r * r) { pen |= 4; continue; }
                float t = Mathf.Clamp(Vector3.Dot(pc, u), 0f, ate);
                if ((pc - u * t).sqrMagnitude < r * r * OMBRO_TAMPA * OMBRO_TAMPA) pen |= 1;
            }
            if (ate > 0.05f && Physics.Raycast(p, u, ate, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) pen |= 2;
            return pen;
        }

        /// <summary>Tira o ponto de dentro das esferas do corpo (pela reta do centro; no centro exato, para cima).</summary>
        Vector3 ForaDoCorpo(Vector3 p)
        {
            for (int it = 0; it < 2; it++)
                for (int i = 0; i < 5; i++)
                {
                    if (!CentroOmbro(i, out var c)) continue;
                    float r = RAIO_OSSO_OMBRO[i] + OMBRO_FOLGA;
                    var d = p - c; float m = d.magnitude;
                    if (m < r) p = c + (m > 1e-4f ? d / m : Vector3.up) * r;
                }
            return p;
        }

        /// <summary>
        /// Câmera por cima do ombro olhando <paramref name="alvo"/> (objeto de meio tamanho <paramref name="raio"/> m), com o corpo
        /// de frente para <paramref name="frente"/>. No máximo um passo de suavização por quadro: chamada de novo no mesmo quadro
        /// (antes do render, com a pose nova), refaz o lugar a partir do mesmo ponto de partida.
        /// </summary>
        bool CameraOmbro(Vector3 alvo, float raio, Vector3 frente)
        {
            if (!AcharOssosOmbro()) return false;
            var cam = rig.camera;
            var cab = cabecaFoto.position;
            var fr = new Vector3(frente.x, 0f, frente.z); fr = fr.sqrMagnitude > 1e-6f ? fr.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, fr);
            bool novoQuadro = camOmbroQuadro != Time.frameCount;
            if (!camOmbroTem)
            {
                // entra da câmera em que estava (3ª pessoa), sem corte
                camOmbroTem = true; novoQuadro = true; camOmbroCand = 0; camOmbroRuim = 0f;
                camOmbroPos = cam.transform.position;
                camOmbroMira = cam.transform.position + cam.transform.forward * Mathf.Max(0.5f, Vector3.Distance(cam.transform.position, alvo));
                camOmbroFov = cam.fieldOfView;
                if (fovAntesOmbro < 0f) fovAntesOmbro = cam.fieldOfView;
                if (nearAntes < 0f) nearAntes = cam.nearClipPlane;
                // o ombro da mão direita (a que pega a foto/o carretel), medido no corpo como ele está agora (em pé, mãos ao lado)
                var ladoCorpo = Vector3.Cross(Vector3.up, Tri.Frente(jogador.facing));
                camOmbroLado = ossosOmbro[5] != null && Vector3.Dot(ossosOmbro[5].position - cab, ladoCorpo) < 0f ? -1 : 1;
            }
            // plano próximo curto: a câmera passa a ~25 cm do cabelo (22/10/2026: 0,02 deixava ver por dentro da gola; 0,08 serve)
            cam.nearClipPlane = 0.08f;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(OMBRO_ALT0, OMBRO_ALT1, alvo.y - jogador.Posicao.y));
            var pos = LugarOmbro(camOmbroCand, cab, fr, lado, w, out bool encurtou);
            if (novoQuadro)
            {
                camOmbroQuadro = Time.frameCount;
                camOmbroBasePos = camOmbroPos; camOmbroBaseMira = camOmbroMira; camOmbroBaseFov = camOmbroFov;
                // o candidato atual tampado por um tempo (ou dentro do corpo): escolhe de novo, na ordem, o de menor penalidade
                int pen = PenalidadeOmbro(pos, encurtou, alvo, raio);
                camOmbroRuim = pen == 0 ? 0f : camOmbroRuim + Time.unscaledDeltaTime;
                if (pen >= 4 || camOmbroRuim > OMBRO_TROCA)
                {
                    int menor = pen;
                    for (int i = 0; i < 5 && menor > 0; i++)
                    {
                        if (i == camOmbroCand) continue;
                        var pi = LugarOmbro(i, cab, fr, lado, w, out bool ei);
                        int ni = PenalidadeOmbro(pi, ei, alvo, raio);
                        if (ni < menor) { menor = ni; camOmbroCand = i; pos = pi; }
                    }
                    camOmbroRuim = 0f;
                }
            }
            // campo de visão: aberto no chão; na mão, o objeto ocupa OMBRO_FRACAO da meia altura da tela
            float dist = Mathf.Max(0.2f, Vector3.Distance(pos, alvo));
            float fovBase = fovAntesOmbro > 0f ? fovAntesOmbro : cam.fieldOfView;
            float fovPerto = Mathf.Clamp(2f * Mathf.Atan(raio / (dist * OMBRO_FRACAO)) * Mathf.Rad2Deg, Mathf.Min(OMBRO_FOV_MIN, fovBase), fovBase);
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime / OMBRO_SUAVE);
            camOmbroPos = ForaDoCorpo(Vector3.Lerp(camOmbroBasePos, pos, k));   // no meio da entrada/troca de lado também nunca no corpo
            camOmbroMira = Vector3.Lerp(camOmbroBaseMira, alvo, k);
            camOmbroFov = Mathf.Lerp(camOmbroBaseFov, Mathf.Lerp(fovBase, fovPerto, w), k);
            var olhar = camOmbroMira - camOmbroPos;
            var rot = olhar.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(olhar, Vector3.up) : cam.transform.rotation;
            cam.transform.SetPositionAndRotation(camOmbroPos, rot);
            cam.fieldOfView = camOmbroFov;
            camFotoPos = camOmbroPos; camFotoRot = rot; camFotoFov = camOmbroFov;   // a volta suave (SaidaDaFoto) sai daqui
            return true;
        }

        /// <summary>Fim da câmera do ombro sem volta suave (o carretel sai no meio do branco): campo de visão e plano próximo voltam já.</summary>
        void EncerrarCameraOmbro()
        {
            camOmbroTem = false; camOmbroQuadro = -1;
            if (fovAntesOmbro > 0f) { rig.camera.fieldOfView = fovAntesOmbro; fovAntesOmbro = -1f; }
            if (nearAntes > 0f) { rig.camera.nearClipPlane = nearAntes; nearAntes = -1f; }
        }

        /// <summary>
        /// 01/12/2026 (bug 9): no quarto do Prólogo (o quarto único desde 02/12) a câmera é sempre de 3ª pessoa — o V (AlternarModo) também não
        /// liga a 1ª pessoa aqui — e nunca fica dentro da cabeça: encostado na parede, o CameraRig traz a câmera até 5 cm do pivô; aí
        /// ela sobe até sair da esfera da cabeça (vê o cabelo de cima, nunca a cabeça por dentro). Fora das cenas da foto e do carretel.
        /// </summary>
        void TerceiraPessoaNoQuarto()
        {
            if (!NoQuartoDoPrologo()) return;
            // dt grande = sem suavização: a 3ª pessoa já entra no lugar dela neste quadro (sem um quadro nos olhos com a cabeça à mostra)
            if (rig.primeiraPessoa) { rig.primeiraPessoa = false; rig.Update(1f, jogador.Posicao, null); }
            if (segurandoFoto || girandoCarretel) return;
            if (cabecaFoto == null && Time.frameCount % 30 != 0) return;   // avatar ainda montando: procura a cabeça só de vez em quando
            if (!AcharOssosOmbro() || !CentroOmbro(0, out var c)) return;
            var cam = rig.camera; var p = cam.transform.position;
            float r = RAIO_OSSO_OMBRO[0] + OMBRO_FOLGA;
            var d = p - c;
            if (d.sqrMagnitude >= r * r) return;
            p.y = c.y + Mathf.Sqrt(Mathf.Max(0f, r * r - (d.x * d.x + d.z * d.z)));
            cam.transform.position = p;
        }

        /// <summary>Câmera do quarto do Prólogo (a CameraCena chama todo quadro, depois da câmera do jogo): true = a cena tomou a câmera.</summary>
        bool CameraNoQuarto()
        {
            TerceiraPessoaNoQuarto();
            return CameraNaFoto();
        }

        /// <summary>
        /// Antes do render (Application.onBeforeRender), com a pose do quadro já aplicada nos ossos (PoseCalculadaGenies roda no
        /// LateUpdate): a câmera chamada no Update usava a cabeça do quadro anterior e ficava até 17 cm atrás dos olhos na pega.
        /// </summary>
        void CameraFotoAntesDoRender()
        {
            if (this == null || !segurandoFoto || fotoNaMao == null) { Application.onBeforeRender -= CameraFotoAntesDoRender; return; }
            AjustarFotoNaPinca();
            CameraNaFoto();
        }

        // ---- 06/11/2026 (OO): a foto na pinça do avatar DO JOGO. A mão do avatar no Unity é ~22 % maior que a do Genies do Blender
        // (RightHand→Middle1 115 mm × 94,5 mm; braço e antebraço iguais): com a foto no lugar do Blender, o polegar mal chegava na
        // foto e o indicador atravessava o papel 5 mm (medido na malha). A animação aprovada fica como está; a foto é que vai para a
        // pinça: o ponto entre as cabeças de RightHandThumb3 e RightHandIndex3 fica, em relação à foto, onde estava no Blender
        // (Resources/pinca_foto_quadros.json, por quadro, lido do arquivo aprovado). Antes da pega a foto fica no chão.
        [System.Serializable] class DadosPinca { public int pega; public float[] segurar, pegar; }
        DadosPinca pinca;
        Transform polegarFoto, indicadorFoto;
        int fotoFase; float fotoQd;   // 0 = pegando do chão, 1 = segurando; quadro fracionário do clipe

        /// <summary>Leva a foto (já posta pela tabela do Blender) até a pinça real do avatar, com a pose do quadro já aplicada.</summary>
        void AjustarFotoNaPinca()
        {
            if (pinca == null || fotoNaMao == null || cabecaFoto == null) return;
            if (polegarFoto == null || indicadorFoto == null)
            {
                var an = cabecaFoto.GetComponentInParent<Animator>();
                if (an == null) return;
                foreach (var t in an.GetComponentsInChildren<Transform>(true))
                    if (t.name == "RightHandThumb3") polegarFoto = t; else if (t.name == "RightHandIndex3") indicadorFoto = t;
                if (polegarFoto == null || indicadorFoto == null) return;
            }
            var tab = fotoFase == 0 ? pinca.pegar : pinca.segurar;
            if (tab == null || tab.Length < 3) return;
            float w = fotoFase == 0 ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pinca.pega - 2, pinca.pega, fotoQd)) : 1f;
            if (w <= 0f) return;
            int n = tab.Length / 3, a = Mathf.FloorToInt(fotoQd) % n, b = fotoFase == 1 ? (a + 1) % n : Mathf.Min(a + 1, n - 1);
            float k = fotoQd - Mathf.Floor(fotoQd);
            var local = Vector3.Lerp(new Vector3(tab[3 * a], tab[3 * a + 1], tab[3 * a + 2]), new Vector3(tab[3 * b], tab[3 * b + 1], tab[3 * b + 2]), k);
            var real = (polegarFoto.position + indicadorFoto.position) * 0.5f;
            fotoNaMao.position += (real - fotoNaMao.TransformPoint(local)) * w;
        }

        /// <summary>Depois de soltar a foto: a câmera do jogo (já calculada neste quadro) entra suave a partir da última da foto.</summary>
        bool SaidaDaFoto()
        {
            if (camFotoSaida < 0f) return false;
            if (camFotoQuadro != Time.frameCount) { camFotoQuadro = Time.frameCount; camFotoSaida += Time.unscaledDeltaTime; }
            float k = Mathf.SmoothStep(0f, 1f, camFotoSaida / CAM_FOTO_SAIDA);
            var cam = rig.camera;
            // 01/12/2026 (bug 9): o campo de visão fechado da câmera do ombro também volta suave; o plano próximo volta no fim
            if (k >= 1f)
            {
                camFotoSaida = -1f;
                EncerrarCameraOmbro();
                return false;
            }
            cam.transform.SetPositionAndRotation(Vector3.Lerp(camFotoPos, cam.transform.position, k), Quaternion.Slerp(camFotoRot, cam.transform.rotation, k));
            if (fovAntesOmbro > 0f) cam.fieldOfView = Mathf.Lerp(camFotoFov, fovAntesOmbro, k);
            return true;
        }

        Transform PegarFoto()
        {
            if (salaPrologo == null) return null;
            Transform img = null;
            foreach (var r in salaPrologo.GetComponentsInChildren<Renderer>(true)) if (r.name == "Foto_Equipe") { img = r.transform.Find("imagem"); fotoNoChao = r; }
            if (img == null) return null;
            if (fotoQuadros == null)
            {
                var ta = Resources.Load<TextAsset>("foto_na_mao_quadros");
                if (ta != null) { var d = JsonUtility.FromJson<DadosFotoNaMao>(ta.text); fotoQuadros = d.q; fotoN = d.quadros; }
                var tp = Resources.Load<TextAsset>("pinca_foto_quadros");   // 06/11/2026 (OO)
                if (tp != null) pinca = JsonUtility.FromJson<DadosPinca>(tp.text);
            }
            if (pegar == null)
            {
                var ta = Resources.Load<TextAsset>("pegar_foto_chao_quadros");
                if (ta != null) pegar = JsonUtility.FromJson<DadosPegar>(ta.text);
            }
            if (fotoQuadros == null || PoseCalculadaGenies.Quadros(CLIPE_FOTO) == 0) return null;
            if (pegar == null || pegar.q == null || PoseCalculadaGenies.Quadros(CLIPE_PEGAR) == 0) return null;
            // a foto: um quadro de papel com a imagem; na exportação a frente da imagem é +Y local e o cima é −Z local
            var raiz = new GameObject("foto_na_mao").transform;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(raiz, false);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(0.15f, 0.15f * 920f / 1280f, 1f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { mainTexture = img.GetComponent<Renderer>().sharedMaterial.mainTexture };
            mat.mainTextureScale = new Vector2(-1f, -1f); mat.mainTextureOffset = new Vector2(1f, 1f);
            mat.color = new Color(0.92f, 0.9f, 0.86f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fotoNoChao.enabled = false; img.gameObject.SetActive(false);
            segurandoFoto = true; fotoNaMao = raiz; cabecaFoto = null; polegarFoto = indicadorFoto = null; fotoFase = 0; fotoQd = 0f;
            camOmbroTem = false; camFotoSaida = -1f;   // 06/11/2026 (OO): câmera da foto suave e com a pose do quadro (01/12: por cima do ombro)
            Application.onBeforeRender -= CameraFotoAntesDoRender; Application.onBeforeRender += CameraFotoAntesDoRender;
            StartCoroutine(SegurarFoto(raiz));   // roda até o 1º yield neste quadro: a quad já nasce deitada no lugar da foto
            return raiz;
        }

        IEnumerator SegurarFoto(Transform foto)
        {
            int nq = PoseCalculadaGenies.Quadros(CLIPE_FOTO), np = PoseCalculadaGenies.Quadros(CLIPE_PEGAR);
            // lugar dos pés: d m antes da borda de baixo da imagem e e m para o lado, de frente para o topo da imagem girado psi
            // (valores medidos no Blender junto com a animação aprovada)
            var tf = fotoNoChao.transform;
            Vector3 topo = -tf.forward; topo.y = 0f; topo.Normalize();
            Vector3 lado = -tf.right; lado.y = 0f; lado.Normalize();
            Vector3 frente = Quaternion.Euler(0f, pegar.psi, 0f) * topo;
            var origem = tf.position - topo * pegar.d + lado * pegar.e; origem.y = tf.position.y;
            float yaw1 = Mathf.Atan2(-frente.x, frente.z);
            var rot = Tri.Rot(yaw1);
            var p0 = jogador.transform.position; float yaw0 = jogador.facing;
            jogador.congelado = true; jogador.poseFixa = "idle";
            float t = 0f; const float IR = 0.45f;   // vai ao lugar (desliza e gira) enquanto a pose entra
            while (segurandoFoto && foto != null)
            {
                float w = Mathf.SmoothStep(0f, 1f, t / IR);
                jogador.Teleportar(Vector3.Lerp(p0, origem, w));
                jogador.facing = Mathf.LerpAngle(yaw0 * Mathf.Rad2Deg, yaw1 * Mathf.Rad2Deg, w) * Mathf.Deg2Rad;
                jogador.PesoCena = w;
                float qp = t * 30f;
                if (qp < np - 1)
                {   // pegando do chão: pose e foto do mesmo quadro (a foto fica no chão até a pinça fechar)
                    jogador.PoseCena(CLIPE_PEGAR, qp, origem, rot); fotoFase = 0; fotoQd = qp;
                    foto.SetPositionAndRotation(origem + rot * PV(pegar.q, pegar.quadros, qp), rot * PQ(pegar.q, pegar.quadros, qp));
                }
                else
                {   // segurando: ciclo aprovado no mesmo referencial (o último quadro do pegar = quadro 0 do aprovado)
                    float qd = ((t - (np - 1) / 30f) * 30f) % nq;
                    jogador.PoseCena(CLIPE_FOTO, qd, origem, rot); fotoFase = 1; fotoQd = qd;
                    foto.SetPositionAndRotation(origem + rot * PV(fotoQuadros, fotoN, qd, true), rot * PQ(fotoQuadros, fotoN, qd, true));
                }
                yield return null;
                t += Time.unscaledDeltaTime;   // tempo real: o jogo pode estar pausado na fala
            }
        }

        /// <summary>Posição da foto no quadro fracionário qd de uma tabela [x,y,z,qx,qy,qz,qw] por quadro.</summary>
        static Vector3 PV(float[] q, int n, float qd, bool ciclo = false)
        {
            int a = Mathf.FloorToInt(qd) % n, b = ciclo ? (a + 1) % n : Mathf.Min(a + 1, n - 1); float w = qd - Mathf.Floor(qd);
            return Vector3.Lerp(new Vector3(q[7 * a], q[7 * a + 1], q[7 * a + 2]), new Vector3(q[7 * b], q[7 * b + 1], q[7 * b + 2]), w);
        }

        /// <summary>Rotação da foto no quadro fracionário qd (mesma tabela de PV).</summary>
        static Quaternion PQ(float[] q, int n, float qd, bool ciclo = false)
        {
            int a = Mathf.FloorToInt(qd) % n, b = ciclo ? (a + 1) % n : Mathf.Min(a + 1, n - 1); float w = qd - Mathf.Floor(qd);
            return Quaternion.Slerp(new Quaternion(q[7 * a + 3], q[7 * a + 4], q[7 * a + 5], q[7 * a + 6]), new Quaternion(q[7 * b + 3], q[7 * b + 4], q[7 * b + 5], q[7 * b + 6]), w);
        }

        /// <summary>Fim das falas: o adulto solta a foto, que volta para o chão.</summary>
        IEnumerator SoltarFoto(Transform t)
        {
            segurandoFoto = false;
            // 06/11/2026 (OO): a câmera do jogo continua olhando para onde a da foto olhava e entra suave (antes: corte de 32° e
            // salto de 27 cm no quadro em que a pose acabava). 01/12/2026 (bug 9): a 3ª pessoa volta com a inclinação de sempre
            // do quarto (a da câmera do ombro, olhando a foto de cima, deixava a câmera do jogo no alto)
            Application.onBeforeRender -= CameraFotoAntesDoRender;
            if (camOmbroTem)
            {
                var f = camFotoRot * Vector3.forward;
                rig.yaw = Mathf.Atan2(f.x, -f.z); rig.pitch = PITCH_QUARTO_PROLOGO;
                camFotoSaida = 0f; camFotoQuadro = -1;
            }
            camOmbroTem = false; camOmbroQuadro = -1;
            yield return null;
            if (t != null) Destroy(t.gameObject);
            fotoNaMao = null;
            if (camFotoSaida < 0f) EncerrarCameraOmbro();   // sem a volta suave: campo de visão e plano próximo voltam já (com ela, no fim dela)
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.poseFixa = null; jogador.congelado = false;
            if (fotoNoChao != null) { fotoNoChao.enabled = true; var img = fotoNoChao.transform.Find("imagem"); if (img != null) img.gameObject.SetActive(true); }
        }

        [System.Serializable] class DadosFotoNaMao { public int quadros; public float[] q; }

        static void ColocarFotoEquipe(Transform sala)
        {
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != "Foto_Equipe" || r.transform.Find("imagem") != null) continue;
                var tex = Resources.Load<Texture2D>("Prologo/foto_equipe");
                var mf = r.GetComponent<MeshFilter>();
                if (tex == null || mf == null || mf.sharedMesh == null) return;
                var b = mf.sharedMesh.bounds; var s = b.size;
                int fino = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;   // eixo da espessura (a face larga é a da foto)
                int a1 = fino == 0 ? 1 : 0, a2 = fino == 2 ? 1 : 2;
                if (s[a1] < s[a2]) { var t = a1; a1 = a2; a2 = t; }            // a1 = lado comprido (largura da foto)
                Vector3 E(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                var normal = E(fino);
                // a face de cima é a que olha para cima no mundo
                if (Vector3.Dot(r.transform.TransformDirection(normal), Vector3.up) < 0f) normal = -normal;
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "imagem";
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(r.transform, false);
                go.transform.localPosition = b.center + normal * (s[fino] * 0.5f + 0.0004f);
                go.transform.localRotation = Quaternion.LookRotation(-normal, E(a2));    // o quad mostra a frente para −Z local
                // 05/11/2026 (BB, mão para cima): imagem girada 180° no chão — a mão pega a borda de longe, que é a de BAIXO da imagem,
                // e a foto sobe de pé e direita, presa por baixo entre o polegar (frente) e o indicador/médio (atrás)
                go.transform.localScale = new Vector3(s[a1], s[a2], 1f);
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { mainTexture = tex };
                m.SetFloat("_Smoothness", 0.35f);
                go.GetComponent<Renderer>().sharedMaterial = m;
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>16/10/2026: o vidro do espelho reflete de verdade (EspelhoPlanar) — o jogador se vê no espelho.</summary>
        static void LigarEspelhos(Transform sala)
        {
            var e = sala.Find("entrada");
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
                if (r.name == "Espelho") EspelhoPlanar.Ligar(r, e != null ? e.position : sala.position);
        }

        /// <summary>O vidro da lâmpada vem do Blender com brilho forte; no Unity ele estoura a tela (bloom). Baixa para 12 %.</summary>
        static void AbaixarBrilhoLampadas(Transform sala)
        {
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials)
                    if (m != null && m.name.StartsWith("Lampada") && m.HasProperty("_EmissionColor"))
                        m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 0.03f);
        }

        GameObject[] hudMundo;
        /// <summary>Moedas, vento e relógio somem no Prólogo (a cena é narrativa; o relógio do mundo não vale dentro dela).</summary>
        void HudDoMundo(bool v)
        {
            if (hudMundo == null)
            {
                var lista = new List<GameObject>();
                foreach (var t in hud.canvas.GetComponentsInChildren<Transform>(true))
                    if (t.name == "status" || t.name == "wind") lista.Add(t.gameObject);   // 16/10/2026: "status" (retrato, vida, Coin, Rubi) substituiu "moedas"
                // há mais de um objeto "Relogio" na cena: pega o canvas do relógio do ciclo dia/noite
                foreach (var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (cv.name == "Relogio") lista.Add(cv.gameObject);
                hudMundo = lista.ToArray();
            }
            foreach (var g in hudMundo) if (g != null) g.SetActive(v);
        }

        void LuzDeDentro(bool dentro)
        {
            if (dentro)
            {
                if (sol == null) sol = RenderSettings.sun;
                if (sol == null)
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (l.type == LightType.Directional) { sol = l; break; }
                if (sol != null && sol.enabled)
                {
                    sol.enabled = false;
                    ambienteModo = RenderSettings.ambientMode;
                    ambienteCeu = RenderSettings.ambientSkyColor;
                    ambienteMeio = RenderSettings.ambientEquatorColor;
                    ambienteChao = RenderSettings.ambientGroundColor;
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.5f, 0.48f, 0.46f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.4f, 0.38f);
                RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.26f);
            }
            else if (sol != null && !sol.enabled)
            {
                sol.enabled = true;
                RenderSettings.ambientMode = ambienteModo;
                RenderSettings.ambientSkyColor = ambienteCeu;
                RenderSettings.ambientEquatorColor = ambienteMeio;
                RenderSettings.ambientGroundColor = ambienteChao;
                mapCaptures = 0; mapCaptureAt = 0.5f;   // 29/10/2026: a foto aérea do mapa saiu sem sol (tirada dentro do quarto): refaz com o sol
            }
        }

        /// <summary>Objeto do quarto pelo nome (o .glb guarda os nomes do Blender).</summary>
        Transform PecaDaSala(string comeco)
        {
            if (salaPrologo == null) return null;
            // 10/11/2026: o nome exato primeiro — "Espelho" também é o começo de "Espelho_Moldura", e qual dos dois vinha antes
            // dependia da ordem dos filhos (no editor, o vidro; na build podia ser a moldura, e o ponto de E saía em outro lugar)
            var todos = salaPrologo.GetComponentsInChildren<Transform>(true);
            foreach (var t in todos) if (t.name == comeco) return t;
            foreach (var t in todos) if (t.name.StartsWith(comeco)) return t;
            return null;
        }

        /// <summary>Ponto de interação na altura do chão, debaixo do centro do objeto.</summary>
        Interativo InterativoEm(string peca, string rotulo, float alcance, System.Action ao)
        {
            var t = PecaDaSala(peca);
            if (t == null) { Debug.LogWarning($"[Prologo] peça {peca} não encontrada"); return null; }
            var r = t.GetComponentInChildren<Renderer>();
            var c = r != null ? r.bounds.center : t.position;
            var i = Interativos.Criar("prologo_" + peca, new Vector3(c.x, salaPrologo.position.y + 0.3f, c.z), rotulo, alcance, ao);
            interativosPrologo.Add(i);
            return i;
        }

        void LimparInterativos()
        {
            foreach (var i in interativosPrologo) if (i != null) Destroy(i.gameObject);
            interativosPrologo.Clear();
        }

        // ================================================================ cena 1 — o adulto
        void Cena1()
        {
            MostrarInstrucaoEnredo();   // 29/10/2026 (item 2): qual tecla/botão segue o enredo (JogoPrologoInstrucao.cs)
            // 18/11/2026 (T6): o mouse vinha solto do menu e as falas do começo escondiam o "Clique para jogar": prende já
            // (sem foco na janela, a Entrada deixa o cartão pedir o clique)
            if (!entrada.touchMode) entrada.TravarMouse();
            dialogo.Falar(() =>
            {
                hud.Objetivo("Mexa nas coisas do quarto");
                InterativoEm("Caixa_Fundo", "abrir a caixa antiga", 1.6f, AbrirCaixa);
                vibracoes = StartCoroutine(Vibracoes());
            },
                N("O barulho some. Sem saber como, você está no seu quarto."),   // 16/10: o escritório agora é a Cutscene 1
                N("Procurando outra coisa, você acha uma caixa antiga no fundo do armário."));
        }

        IEnumerator Vibracoes()
        {
            while (emPrologo && salaPrologo != null && !cena2Comecou)   // 02/12/2026: o GirarCarretel para este laço (StopCoroutine)
            {
                yield return new WaitForSeconds(9f);
                if (!dialogo.Ativo) Tocar(SomVibrar());   // 16/10/2026 (Eduardo): só o som, sem o texto "O telefone vibra."
            }
        }

        void AbrirCaixa()
        {
            LimparInterativos();
            dialogo.Falar(() =>
            {
                hud.Objetivo("Olhe a fotografia");
                InterativoEm("Foto_Equipe", "olhar a fotografia", 1.4f, OlharFoto);
            },
                N("Lembra na outra temporada de pipas, foi dahora."),   // 29/10/2026 (Eduardo, item 1): troca do texto das fotografias
                N("Veja essa foto que tiramos, lembra mano?"),
                N("E um carretel riscado, com duas iniciais: a sua e a do Digo."));
        }

        void OlharFoto()
        {
            LimparInterativos();
            var segurando = PegarFoto();   // 16/10/2026 (Eduardo): o jogador pega a foto e olha para ela meio de longe
            // 16/10/2026 (Eduardo): sem as falas "O telefone vibra. Você ignora." e o objetivo "Gire o carretel" — fica o som e o E no carretel
            dialogo.Falar(() =>
            {
                if (segurando != null) StartCoroutine(SoltarFoto(segurando));
                Tocar(SomVibrar());
                InterativoEm("Carretel_v3", "girar o carretel", 1.4f, GirarCarretel);   // 21/10 (T02): o carretel novo, o mesmo da animação
            },
                N("Na fotografia, o seu rosto está apagado pela luz."),
                N("Ao lado, o Digo criança segura a bandeira de uma equipe cujo nome não dá mais pra ler."));
        }

        void GirarCarretel()
        {
            LimparInterativos();
            if (vibracoes != null) StopCoroutine(vibracoes);
            hud.Objetivo("");
            // 21/10/2026 (T02, girar_carretel): o jogador pega o carretel do chão e gira com o polegar (JogoPrologoCarretel.cs);
            // o som da linha toca no 1º empurrão e o branco começa depois do 3º, com o carretel ainda girando
            System.Action branco = () => StartCoroutine(FadeBranco(() =>
            {
                SoltarCarretel();
                // 02/12/2026 (lote 01/12, item 5): o quarto NÃO troca mais no branco (um quarto só); o branco fica (memória adulto → criança)
                cena2Comecou = true;
                rig.primeiraPessoa = false;
            }, Cena2));
            if (!GirarCarretelNaMao(branco)) { Tocar(SomLinha()); branco(); }   // sem a animação no jogo: como era antes
        }

        IEnumerator FadeBranco(System.Action meio, System.Action depois)
        {
            emTransicao = true;
            if (escurecer == null) CriarEscurecer();
            escurecer.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 2.6f) { escurecer.color = new Color(1, 1, 1, t * t); yield return null; }
            escurecer.color = Color.white;
            meio();
            yield return new WaitForSecondsRealtime(0.8f);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 1.6f) { escurecer.color = new Color(1, 1, 1, t); yield return null; }
            escurecer.gameObject.SetActive(false);
            emTransicao = false;
            depois?.Invoke();
        }

        // ================================================================ cena 2 — a criança (criação por fragmentos)
        void Cena2()
        {
            dialogo.Falar(() =>
            {
                hud.Objetivo("Lembre quem você era: o espelho do guarda-roupa e o caderno");   // 18/11/2026 (T10): espelho e roupas num menu só
                legendaQuarto = true;   // 03/11/2026: a legenda de passos começa aqui (CriarFragmentos → AtualizarPassosQuarto)
                CriarFragmentos();
            }, N("Você abre os olhos no seu antigo quarto."));
        }

        /// <summary>
        /// Interativos do quarto da criança. 03/11/2026 (Eduardo, vídeo do guarda-roupa: "deu confirmar sem querer… não deixa trocar
        /// roupa, só deixa sair do quarto"): o espelho e o guarda-roupa NÃO somem depois de feitos — viram "mudar o visual no
        /// espelho" e "trocar de roupa" e reabrem quantas vezes quiser até sair pela porta; depois do apelido a porta entra junto.
        /// </summary>
        void CriarFragmentos()
        {
            LimparInterativos();
            // 03/11/2026: os rótulos do E saem da mesma tabela da legenda de passos (PassosQuarto), para dizerem a mesma coisa
            InterativoEm(PassoDoQuarto("espelho").peca, fragEspelho ? PassoDoQuarto("espelho").rotuloRefazer : PassoDoQuarto("espelho").rotulo, alcanceEspelho, () => Fragmento(false));
            InterativoEm(PassoDoQuarto("guarda_roupa").peca, fragRoupa ? PassoDoQuarto("guarda_roupa").rotuloRefazer : PassoDoQuarto("guarda_roupa").rotulo, alcanceGuardaRoupa, () => Fragmento(true));
            if (!fragCaderno) CadernoNaFrenteDaMesa(InterativoEm(PassoDoQuarto("caderno").peca, PassoDoQuarto("caderno").rotulo, 1.5f, EscreverNome));
            if (portaLiberada) InterativoEm(PassoDoQuarto("porta").peca, PassoDoQuarto("porta").rotulo, 1.8f, SairParaORua);
            SepararInterativosDoQuarto();
            PrioridadeDoQueFalta();
            AtualizarPassosQuarto();
        }

        /// <summary>
        /// 10/11/2026 (Eduardo: "configuro a aparência e depois vou até o guarda-roupa, ele abre o seletor de aparência e eu fico
        /// travado"): o espelho fica na porta do guarda-roupa e o E pegava o mais próximo, que era o espelho. Agora, enquanto só um
        /// dos dois foi feito, o que já foi feito fica desligado: com a aparência feita o E perto do guarda-roupa SÓ abre as roupas
        /// (e o contrário). Feitos os dois, os dois voltam (separados por <see cref="SepararInterativosDoQuarto"/>).
        /// </summary>
        void PrioridadeDoQueFalta()
        {
            Interativo esp = null, roupa = null;
            foreach (var i in interativosPrologo)
            {
                if (i == null) continue;
                if (i.name == "interativo_prologo_" + PassoDoQuarto("espelho").peca) esp = i;
                else if (i.name == "interativo_prologo_" + PassoDoQuarto("guarda_roupa").peca) roupa = i;
            }
            // 18/11/2026 (T10): os dois pontos sempre viram um só (abaixo); o do espelho nunca fica ligado sozinho
            // 11/11/2026 (item 9): espelho e guarda-roupa só bem perto do móvel (antes 1,7/1,9 m, e 2,25 m no ponto do meio,
            // que cobria o chão até a mesa e ganhava do caderno)
            if (esp != null) esp.alcance = Mathf.Min(esp.alcance, ALCANCE_PERTO_MOVEL);
            if (roupa != null) roupa.alcance = Mathf.Min(roupa.alcance, ALCANCE_PERTO_MOVEL);
            // o espelho fica na porta do guarda-roupa e nenhuma distância separa os dois de pé na frente (teste em Play 10/11). Um
            // ponto de E só, no meio dos dois. 18/11/2026 (T10, Eduardo: "não tem que escolher se vai escolher a roupa primeiro ou o
            // visual, tem que abrir tudo em um só menu"): SEM a pergunta 1 roupa / 2 visual. Primeira vez: "olhar no espelho" abre o
            // menu único (físico + roupas). Depois: "trocar de roupa" abre direto as roupas — o físico não se muda mais.
            var unico = roupa != null ? roupa : esp;
            if (unico != null)
            {
                if (esp != null && roupa != null)
                {
                    esp.ativo = false;
                    roupa.transform.position = Vector3.Lerp(esp.transform.position, roupa.transform.position, 0.5f);
                }
                bool primeira = !fragEspelho && !estado.fisicoEscolhido;
                unico.ativo = true;
                unico.alcance = ALCANCE_PERTO_MOVEL;
                unico.rotulo = primeira ? PassoDoQuarto("espelho").rotulo : PassoDoQuarto("guarda_roupa").rotuloRefazer;
                unico.aoInteragir = () => Fragmento(!primeira);
            }
            Debug.Log($"[Prologo] interativos do quarto: espelho {(esp != null ? esp.transform.position.ToString("F2") + (esp.ativo ? " ligado" : " desligado") : "não achado")}, " +
                      $"guarda-roupa {(roupa != null ? roupa.transform.position.ToString("F2") + (roupa.ativo ? " ligado" : " desligado") : "não achado")} " +
                      $"(feitos: espelho {fragEspelho}, roupa {fragRoupa})");
        }

        /// <summary>10/11/2026 (TesteGuardaRoupa): marca o espelho como feito (como depois de configurar a aparência) e refaz os E.</summary>
        internal void TesteEspelhoFeito(bool roupaTambem) { fragEspelho = true; fragRoupa = roupaTambem; estado.fisicoEscolhido = true; CriarFragmentos(); }
        /// <summary>18/11/2026 (T10, TesteGuardaRoupa): o físico já foi escolhido (EstadoDemo.fisicoEscolhido).</summary>
        internal bool TesteFisicoEscolhido => estado != null && estado.fisicoEscolhido;
        /// <summary>10/11/2026 (TesteGuardaRoupa): o ponto de E do espelho ou do guarda-roupa (null se não existe).</summary>
        internal Interativo TesteInterativo(bool roupas)
        {
            string nome = "interativo_prologo_" + PassoDoQuarto(roupas ? "guarda_roupa" : "espelho").peca;
            foreach (var i in interativosPrologo) if (i != null && i.name == nome) return i;
            return null;
        }
#if GENIES_SDK
        internal CriacaoGenies TesteCriacao => criacaoGenies;
#endif
        internal Jogador TesteJogador => jogador;
        /// <summary>10/11/2026 (TesteGuardaRoupa): a Cena 2 (criança) já começou, depois do branco do carretel. 02/12/2026: com um
        /// quarto só, a marca é o branco do carretel (cena2Comecou), e não mais o nome da sala.</summary>
        internal bool TesteNoQuartoCrianca => salaPrologo != null && cena2Comecou && !emTransicao;
        /// <summary>02/12/2026 (lote 01/12, item 5, TesteQuarto): um quarto só — a sala é a da criança e a do adulto não existe.</summary>
        internal bool TesteQuartoUnico
        {
            get
            {
                var raiz = GameObject.Find("Interiores");
                return salaPrologo != null && salaPrologo.name == "Interior_prologo_crianca" && raiz != null && raiz.transform.Find("Interior_prologo_adulto") == null;
            }
        }
        /// <summary>10/11/2026 (TesteGuardaRoupa): centro do chão da sala (para pôr o jogador DE FRENTE para um móvel, do lado de dentro).</summary>
        internal Vector3 TesteCentroDaSala()
        {
            if (salaPrologo == null) return Vector3.zero;
            var rs = salaPrologo.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return salaPrologo.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return new Vector3(b.center.x, salaPrologo.position.y, b.center.z);
        }
        internal bool TestePerguntando => dialogo != null && dialogo.Perguntando;
        internal void TesteEscolher(int n) { if (dialogo != null) dialogo.TesteEscolher(n); }
        internal Transform TesteCabeca => cabecaFoto;
        internal bool TesteGirandoCarretel => CorpoNoCarretel;
        internal bool TesteDialogoAtivo => dialogo != null && dialogo.Ativo;
        internal void TesteAvancarDialogo() { if (dialogo != null) dialogo.TesteAvancar(); }
        /// <summary>10/11/2026 (TesteGuardaRoupa): o primeiro ponto de E ligado do Prólogo (caixa, foto, carretel...).</summary>
        internal Interativo TestePrimeiroInterativo() { foreach (var i in interativosPrologo) if (i != null && i.ativo) return i; return null; }

        /// <summary>Distância lateral (m) entre o ponto de E do espelho e o do guarda-roupa quando um está na porta do outro.</summary>
        const float AFASTAMENTO_ESPELHO_ROUPA = 0.7f;
        /// <summary>11/11/2026 (item 9, Eduardo: "a opção do guarda-roupa só quando chegar bem perto"): alcance (m) do E do espelho
        /// e do guarda-roupa no quarto da criança, medido do ponto de E na frente do móvel (o teste põe o jogador a 0,6 m).</summary>
        const float ALCANCE_PERTO_MOVEL = 1.0f;
        /// <summary>11/11/2026 (item 9): o ponto de E do caderno fica esta distância (m) à frente da borda da mesa.</summary>
        const float CADERNO_FRENTE_MESA = 0.15f;
        /// <summary>11/11/2026 (item 9): no quarto do Prólogo, quanto (m) pesa olhar para longe do ponto de E (ver MaisProximoOlhando).</summary>
        const float PESO_OLHAR_QUARTO = 1.0f;

        /// <summary>
        /// O ponto de E que o E pega agora (JogoDemo e o TesteGuardaRoupa usam este). Fora do quarto do Prólogo: o mais próximo,
        /// como sempre. 11/11/2026 (item 9): dentro do quarto (caderno, espelho e guarda-roupa lado a lado) vence o que o jogador olha.
        /// </summary>
        internal Interativo InterativoDoE()
        {
            if (jogador == null) return null;
            if (!NoQuartoDoPrologo()) return Interativos.MaisProximo(jogador.Posicao);
            return Interativos.MaisProximoOlhando(jogador.Posicao, jogador.transform.forward, PESO_OLHAR_QUARTO);
        }

        /// <summary>
        /// 11/11/2026 (item 9, Eduardo: "a opção de trocar de roupa ofusca a de anotar o nome no caderno"): o ponto de E do caderno
        /// saía debaixo do caderno, no fundo da mesa (0,8 m da beira por onde o jogador chega) e o do guarda-roupa ganhava ali. Agora
        /// fica na frente da borda da mesa (do lado do meio do quarto): na frente da mesa o mais perto é sempre o caderno.
        /// </summary>
        void CadernoNaFrenteDaMesa(Interativo cad)
        {
            var mesa = PecaDaSala("Mesa_Tampo");
            var r = mesa != null ? mesa.GetComponentInChildren<Renderer>() : null;
            if (cad == null || r == null) return;
            var b = r.bounds; var p = cad.transform.position; var meio = TesteCentroDaSala() - p;
            if (Mathf.Abs(meio.x) > Mathf.Abs(meio.z)) p.x = meio.x > 0f ? b.max.x + CADERNO_FRENTE_MESA : b.min.x - CADERNO_FRENTE_MESA;
            else p.z = meio.z > 0f ? b.max.z + CADERNO_FRENTE_MESA : b.min.z - CADERNO_FRENTE_MESA;
            cad.transform.position = p;
        }

        /// <summary>
        /// 10/11/2026 (Eduardo: "vou até o guarda-roupa pra trocar as roupas e ele abre o seletor de aparência… fico travado"): na cena
        /// Quarto o espelho fica na porta esquerda do guarda-roupa — os dois pontos de E saíam a 0,37 m um do outro, o do guarda-roupa
        /// mais fundo, e o E (o mais próximo) pegava sempre o espelho; sem o guarda-roupa a porta nunca liberava. O espelho é plano:
        /// a espessura dele dá a frente. Os dois pontos ficam na mesma linha da frente e o do guarda-roupa vai
        /// <see cref="AFASTAMENTO_ESPELHO_ROUPA"/> para o lado oposto ao espelho (a porta direita): de frente para o espelho, o E
        /// abre o espelho; de frente para a outra porta, o guarda-roupa.
        /// </summary>
        void SepararInterativosDoQuarto()
        {
            Interativo esp = null, roupa = null;
            foreach (var i in interativosPrologo)
            {
                if (i == null) continue;
                if (i.name == "interativo_prologo_" + PassoDoQuarto("espelho").peca) esp = i;
                else if (i.name == "interativo_prologo_" + PassoDoQuarto("guarda_roupa").peca) roupa = i;
            }
            if (esp == null || roupa == null) return;
            Vector3 pe = esp.transform.position, pr = roupa.transform.position;
            if (Vector2.Distance(new Vector2(pe.x, pe.z), new Vector2(pr.x, pr.z)) >= AFASTAMENTO_ESPELHO_ROUPA) return;
            var espelho = PecaDaSala(PassoDoQuarto("espelho").peca);
            var r = espelho != null ? espelho.GetComponentInChildren<Renderer>() : null;
            bool frenteEmZ = r == null || r.bounds.size.z <= r.bounds.size.x;   // o espelho é fino na direção em que olha
            if (frenteEmZ)
            {
                float lado = pr.x >= pe.x ? 1f : -1f;
                roupa.transform.position = new Vector3(pe.x + lado * AFASTAMENTO_ESPELHO_ROUPA, pr.y, pe.z);
            }
            else
            {
                float lado = pr.z >= pe.z ? 1f : -1f;
                roupa.transform.position = new Vector3(pe.x, pr.y, pe.z + lado * AFASTAMENTO_ESPELHO_ROUPA);
            }
        }

        /// <summary>
        /// Espelho (corpo, pele, cabelo, rosto) ou guarda-roupa (roupas). 03/11/2026: abre pelo AbrirGuardaRoupa (JogoGuardaRoupa.cs),
        /// que tem "Voltar (Esc)" — desfaz o que mudou e devolve o controle sem marcar o fragmento — e sempre devolve a tela de jogo
        /// e o mouse ao fechar. Reaberto depois do apelido, confirmar grava o personagem de novo.
        /// </summary>
        void Fragmento(bool roupas)
        {
            // 18/11/2026 (T10): o físico só na primeira vez — no espelho, num menu único com as roupas; depois, só as roupas
            bool completa = !fragEspelho && !estado.fisicoEscolhido;
            if (!completa) roupas = true;
            Debug.Log($"[Prologo] E abriu {(completa ? "o ESPELHO (menu único: físico + roupas, 1ª vez)" : "o GUARDA-ROUPA (roupas)")} com o jogador em {jogador.Posicao:F2}");
            LimparInterativos();
            bool abriu = AbrirGuardaRoupa(roupas, () =>
            {
                if (completa) { fragEspelho = fragRoupa = true; estado.fisicoEscolhido = true; }
                else fragRoupa = true;
                if (portaLiberada) SalvarCriacaoPrologo();   // já gravado uma vez: a troca nova também fica
                FragmentoFeito();
            }, CriarFragmentos, completa);
            if (!abriu) CriarFragmentos();   // avatar ainda montando: os interativos voltam (antes sumiam até reiniciar)
        }

        void EscreverNome()
        {
            LimparInterativos();
            campoTexto.Perguntar("O caderno da escola", "Seu nome", "Pipeiro", n =>
            {
                estado.nome = n;
                fragCaderno = true;
                FragmentoFeito();
            });
        }

        void FragmentoFeito()
        {
            if (!(fragEspelho && fragRoupa && fragCaderno)) { CriarFragmentos(); return; }
            if (vozChamou) { CriarFragmentos(); return; }   // 03/11/2026: reaberto o espelho/guarda-roupa depois da voz: tudo volta
            vozChamou = true;
            hud.Objetivo("");
            AtualizarPassosQuarto();   // 03/11/2026: o caderno/espelho/guarda-roupa que faltava conta já (o "feito" aparece depois da voz)
            dialogo.Falar(() => campoTexto.Perguntar("Como a rua te chama?", "Seu apelido", estado.nome, a =>
            {
                estado.apelido = a;
                SalvarCriacaoPrologo();
                Tocar(SomBater());
                dialogo.Falar(() =>
                {
                    hud.Objetivo("Abra a porta");
                    portaLiberada = true;
                    CriarFragmentos();   // porta + espelho + guarda-roupa
                }, N("Alguém bate no portão."));
            }), Dialogo.F("Voz lá de fora", "Ô! Como é que a molecada da rua te chama mesmo?"));
        }

        /// <summary>Grava o personagem como a criação antiga gravava (sem apagar o progresso nem chamar a missão da demo).</summary>
        void SalvarCriacaoPrologo()
        {
            int modelo = Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1));
            estado.modelo = modelo;
#if GENIES_SDK
            estado.avatarGenies = avatarJogador != null ? avatarJogador.Definicao() : "";
            estado.roupaCima = criacaoGenies.RoupaCimaLocal;
            estado.roupaBaixo = criacaoGenies.RoupaBaixoLocal;
#endif
            foreach (var roupa in new[] { estado.roupaCima, estado.roupaBaixo })
                if (!string.IsNullOrEmpty(roupa) && !estado.Tem(roupa)) estado.itens.Add(roupa);
            if (!estado.Tem("visual_" + modelo)) estado.itens.Add("visual_" + modelo);
            estado.bag = "mochila_azul_laranja";
            if (!estado.Tem(estado.bag)) estado.itens.Add(estado.bag);
            estado.Salvar();
            AplicarEquipamento();
        }

        // ================================================================ legenda de passos do quarto (03/11/2026)
        // Eduardo: "na primeira missão dentro do quarto tem que ter uma legenda falando cada passo que o jogador tem que fazer,
        // porque está muito vago e o jogador não sabe que tem que ir no caderno, ou no guarda-roupa, ou sair do quarto".
        // A missão aceita espelho, guarda-roupa e caderno em QUALQUER ordem (FragmentoFeito só pede os três); feitos os três, a
        // voz de fora pergunta o apelido e só então a porta entra (portaLiberada). A legenda sugere a ordem desta tabela e mostra
        // sempre o primeiro que falta; o contador é "feitos + 1" de 4. Trocar a ordem ou os textos é só mexer aqui.

        /// <summary>Um passo do quarto da criança: peça do .glb, rótulo do E (primeira vez / reabrir) e a linha da legenda.</summary>
        struct PassoQuarto
        {
            public string id, peca, rotulo, rotuloRefazer, legenda;
            public PassoQuarto(string id, string peca, string rotulo, string rotuloRefazer, string legenda)
            { this.id = id; this.peca = peca; this.rotulo = rotulo; this.rotuloRefazer = rotuloRefazer; this.legenda = legenda; }
        }

        /// <summary>Passos na ordem sugerida (a mesma do objetivo da Cena 2 e da Bíblia P1). "(E)" vira "(Interagir)" no celular.</summary>
        static readonly PassoQuarto[] PassosQuarto =
        {
            new PassoQuarto("espelho", "Espelho", "olhar no espelho", "trocar de roupa", "Olhe no espelho e monte o seu visual e a sua roupa (E)"),
            new PassoQuarto("guarda_roupa", "GuardaRoupa_Divisao", "abrir o guarda-roupa", "trocar de roupa", "Abra o guarda-roupa e escolha sua roupa (E)"),
            new PassoQuarto("caderno", "Caderno_Capa", "escrever o nome no caderno", "escrever o nome no caderno", "Vá até o caderno e escreva o seu nome (E)"),
            new PassoQuarto("porta", "Porta", "abrir a porta", "abrir a porta", "Saia do quarto pela porta (E)"),
        };

        /// <summary>Altura da seta acima do topo do objeto do passo (m).</summary>
        const float SETA_PASSO_ACIMA = 0.3f;

        ObjetivoPassos passosQuartoUI;
        /// <summary>A legenda vale (do começo da Cena 2 até abrir a porta).</summary>
        bool legendaQuarto;
        /// <summary>Para teste por script: a legenda de passos do quarto (null antes da Cena 2).</summary>
        public ObjetivoPassos PassosDoQuarto => passosQuartoUI;

        static PassoQuarto PassoDoQuarto(string id)
        {
            foreach (var p in PassosQuarto) if (p.id == id) return p;
            Debug.LogError($"[Prologo] passo {id} não está na tabela PassosQuarto");
            return new PassoQuarto(id, id, id, id, id);
        }

        bool PassoQuartoFeito(string id)
        {
            switch (id)
            {
                case "espelho": return fragEspelho;
                case "guarda_roupa": return fragRoupa;
                case "caderno": return fragCaderno;
                default: return false;   // a porta só acaba saindo do quarto (EncerrarPassosQuarto)
            }
        }

        /// <summary>Recalcula o passo atual e manda para a legenda (chamado a cada CriarFragmentos e ao completar os três).</summary>
        void AtualizarPassosQuarto()
        {
            if (!legendaQuarto || !emPrologo) return;
            if (passosQuartoUI == null)
            {
                passosQuartoUI = gameObject.AddComponent<ObjetivoPassos>();
                passosQuartoUI.Configurar(hud.canvas, entrada, () => rig != null ? rig.camera : null, LegendaQuartoNaTela);
            }
            // 18/11/2026 (T10): o guarda-roupa da primeira vez é o mesmo menu do espelho — não é um passo à parte na legenda
            int feitos = 0; int atual = -1; int total = 0;
            for (int i = 0; i < PassosQuarto.Length; i++)
            {
                if (PassosQuarto[i].id == "guarda_roupa") continue;
                total++;
                if (PassoQuartoFeito(PassosQuarto[i].id)) feitos++;
                else if (atual < 0) atual = i;
            }
            if (atual < 0) { EncerrarPassosQuarto(); return; }
            var p = PassosQuarto[atual];
            // a porta só ganha seta depois do apelido (antes dele ela nem tem o E)
            Vector3? alvo = p.id == "porta" && !portaLiberada ? null : TopoDaPeca(p.peca);
            passosQuartoUI.Definir(feitos + 1, total, p.legenda, alvo);
        }

        void EncerrarPassosQuarto()
        {
            legendaQuarto = false;
            if (passosQuartoUI != null) passosQuartoUI.Encerrar();
        }

        /// <summary>A legenda aparece só no jogo solto dentro do quarto: some em diálogo, pergunta, criação, cutscene, transição e pausa.</summary>
        bool LegendaQuartoNaTela()
        {
            if (!legendaQuarto || !NoQuartoDoPrologo()) return false;
            if (tela != TelaDemo.Jogo || emTransicao || guardaRoupaAberto) return false;
            if (dialogo != null && dialogo.Ativo) return false;
            if (campoTexto != null && campoTexto.Ativo) return false;
            if (instrucaoEnredo != null && instrucaoEnredo.Ativo) return false;   // o cartão "É assim que se joga" usa o mesmo lugar
            return true;
        }

        /// <summary>Ponto acima do topo da peça (onde a seta da legenda fica); null se a peça não existe.</summary>
        Vector3? TopoDaPeca(string peca)
        {
            var t = PecaDaSala(peca);
            if (t == null) return null;
            var r = t.GetComponentInChildren<Renderer>();
            if (r == null) return t.position + Vector3.up * SETA_PASSO_ACIMA;
            var b = r.bounds;
            return new Vector3(b.center.x, b.max.y + SETA_PASSO_ACIMA, b.center.z);
        }

        // ================================================================ cena 3 — o reencontro
        // 20/10/2026: antes do reencontro toca a cutscene P3 (o Digo esperando na calçada da G131; JogoCutscenesIntro.cs)
        void SairParaORua()
        {
            EncerrarPassosQuarto();   // 03/11/2026: abriu a porta — último passo do quarto feito, a legenda some de vez
            CutsceneIntro("P3", SairParaORuaDepoisDoVideo);
        }

        void SairParaORuaDepoisDoVideo()
        {
            LimparInterativos();
            hud.Objetivo("");
            // 06/11/2026 (PP): na cena do quarto a rua é outra cena: o quarto sai da memória e a cidade continua daqui
            if (NoQuarto) { StartCoroutine(IrParaCidadeDoQuarto()); return; }
            StartCoroutine(Transicao(ColocarNaCalcadaDoPrologo));
            Invoke(nameof(Reencontro), 0.9f);
        }

        /// <summary>Fora do quarto, na calçada da porta da G131, de lado para a rua; o Digo 2,2 m adiante (mesmo ponto de sempre).</summary>
        void ColocarNaCalcadaDoPrologo()
        {
            Vector3 porta = ColocarNaCalcadaDeCasa(out var fora);
            var d = missao.digo;
            if (d != null)
            {
                d.gameObject.SetActive(true);
                d.Configurar();
                var pd = porta + fora * 2.6f + Vector3.Cross(Vector3.up, fora) * 2.2f;
                if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(pd); else d.transform.position = pd;
                d.OlharPara(jogador.Posicao);
            }
            Debug.Log($"[Prologo] na calçada da porta da {CASA_JOGADOR}: jogador em {jogador.Posicao:F2}");
        }

        /// <summary>
        /// Na calçada da porta da G131, de lado para a rua, câmera de fora (sem o Digo). 02/12/2026 (item 4): também é onde o
        /// jogador sai do quarto fora do Prólogo (JogoDemo.ContinuarExplorando). Devolve a porta e o lado de fora.
        /// </summary>
        Vector3 ColocarNaCalcadaDeCasa(out Vector3 fora)
        {
            Vector3 porta = PortaCasaJogador(out fora);
            if (salaPrologo != null) salaPrologo.gameObject.SetActive(false);
            salaPrologo = null;
            CameraInterior.Sair();   // 20/10/2026: na rua volta o céu, o corte distante e a câmera solta
            LuzDeDentro(false);
            rig.distancia = distanciaFora;
            gps.MostrarMini(true);
            // o encontro é na calçada, além do toldo da porta (1,8 m): o Digo espera 2,2 m adiante, para o lado da
            // rua por onde os dois vão correr; a câmera fica atrás do jogador, na calçada (fora do toldo)
            var rua = Vector3.Cross(Vector3.up, fora);
            jogador.Teleportar(porta + fora * 2.6f);
            jogador.transform.rotation = Quaternion.LookRotation(rua);
            rig.yaw = Mathf.Atan2(rua.x, -rua.z);
            rig.pitch = 0.12f;
            return porta;
        }

        /// <summary>Porta da casa do jogador e o lado de fora. 16/10/2026: G131, vizinha do Digo (a G129 é a oficina — escolha corrigida pelo Eduardo).</summary>
        Vector3 PortaCasaJogador(out Vector3 fora)
        {
            fora = Vector3.forward;
            Bounds? paredes = null, porta = null;
            // 06/11/2026 (agente WW): as caixas das peças da G131 vêm do pacote (DadosSetoresCidade, marcos Casa_G131_ medidos no
            // pipeline) — a casa pode estar numa célula que ainda não chegou e o nome não a prende mais no núcleo. Sem pacote: como antes.
            Transform casas = null;
            if (Mundo.DadosSetoresCidade.TemMarcos)
            {
                var ms = new System.Collections.Generic.List<Mundo.MarcoSetor>();
                Mundo.DadosSetoresCidade.Marcos(CASA_JOGADOR + "_", ms);
                foreach (var m in ms)
                {
                    if (m.pai != "Vila_Casas" || !m.temCaixa) continue;
                    if (m.nome.Contains("Paredes")) paredes = m.caixa;
                    if (m.nome == PORTA_CASA_JOGADOR) porta = m.caixa;
                }
            }
            else
            {
                var vila = GameObject.Find("ReeloCityBairros");
                casas = vila != null ? vila.transform.Find("Bairro_Vila/Vila_Casas") : null;
            }
            if (casas != null)
                foreach (Transform t in casas)
                {
                    if (!t.name.StartsWith(CASA_JOGADOR + "_")) continue;
                    var r = t.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    if (t.name.Contains("Paredes")) paredes = r.bounds;
                    if (t.name == PORTA_CASA_JOGADOR) porta = r.bounds;
                }
            if (porta == null) { Debug.LogWarning($"[Prologo] porta {PORTA_CASA_JOGADOR} não encontrada"); return spawn; }
            var pb = porta.Value;
            // a porta é fina: o lado fino diz para onde ela abre; o sinal é o lado oposto ao miolo da casa
            var miolo = paredes.HasValue ? paredes.Value.center : pb.center;
            fora = pb.size.x < pb.size.z ? new Vector3(Mathf.Sign(pb.center.x - miolo.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(pb.center.z - miolo.z));
            var p = new Vector3(pb.center.x, pb.min.y, pb.center.z);
            // chão logo na frente da porta (raio começando abaixo de toldos e marquises)
            var q = p + fora * 1.0f;
            if (Physics.Raycast(q + Vector3.up * 0.8f, Vector3.down, out var h, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;
        }

        void Reencontro()
        {
            var d = missao.digo;
            if (missao.digoP != null) missao.digoP.Tocar("acenar", 0.2f);
            dialogo.Falar(() =>
            {
                var esc = GetComponent<EscolhaUI>();
                if (esc == null) { esc = gameObject.AddComponent<EscolhaUI>(); esc.Configurar(hud.canvas, entrada); }
                esc.Perguntar("", "Você reconhece o Digo na hora.", new[] { "O Digo é firmeza, claro que conheço", "Disfarçar a emoção", "Provocar: \"Demorou, hein?\"" }, k =>
                {
                    string[] chave = { "abraco", "disfarce", "provocacao" };
                    estado.campanha.Gravar("prologo_reencontro", chave[k]);
                    estado.Salvar();
                    Dialogo.Fala[] reacao = k == 0
                        ? new[] { Dialogo.F("Digo", "Aí sim! Sabia que tu não ia esquecer do pai."), Dialogo.F("Digo", "Bora que o vento não espera!") }
                        : k == 1
                        ? new[] { Dialogo.F("Digo", "Que cara é essa? Parece que viu assombração."), Dialogo.F("Digo", "Acorda, bora logo!") }
                        : new[] { Dialogo.F("Digo", "Demorei? Eu tô aqui faz é tempo, tu que é lerdo!"), Dialogo.F("Digo", "Bora, cola aí!") };
                    dialogo.Falar(CorrerComDigo, reacao);   // reações do Digo: proposta
                });
            }, Dialogo.F("Digo", "Vai ficar aí parado? O vento já virou. Cola aí."));
        }

        Vector3 destinoCorrida;

        void CorrerComDigo()
        {
            Vector3 porta = PortaCasaJogador(out var fora);
            var rua = Vector3.Cross(Vector3.up, fora);   // ao longo da rua
            destinoCorrida = porta + fora * 2.6f + rua * 22f;   // pela calçada (fora*5 caía na pista)
            destinoCorrida.y = AlturaChao(destinoCorrida.x, destinoCorrida.z);
            hud.Objetivo("Corra com o Digo");
            gps.waypoints.Clear(); gps.AlternarMundo(destinoCorrida.x, destinoCorrida.z);
            var d = missao.digo;
            if (d != null) d.Ir(destinoCorrida + rua * 1.2f, 4.5f, () => d.OlharPara(jogador.Posicao));
            StartCoroutine(EsperarCorrida());
        }

        IEnumerator EsperarCorrida()
        {
            while (Vector2.Distance(new Vector2(jogador.Posicao.x, jogador.Posicao.z), new Vector2(destinoCorrida.x, destinoCorrida.z)) > 4f) yield return null;
            gps.Limpar();
            hud.Objetivo("");
            yield return Titulo();
            estado.campanha.prologoConcluido = true;
            estado.campanha.nivelNarrativo = Mathf.Max(estado.campanha.nivelNarrativo, 1);   // Nível 1 — Criança que voltou
            estado.Salvar();
            emPrologo = false;
            MotorHistoria.EmCena = false;
            HudDoMundo(true);
            missao.PerguntarTutorialAposPrologo();
        }

        /// <summary>Título "Pipa Verso" sobre a cidade (logo da tela inicial), 3,5 s.</summary>
        IEnumerator Titulo()
        {
            var go = new GameObject("TituloPrologo", typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 55;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720);
            var grupo = go.GetComponent<CanvasGroup>(); grupo.alpha = 0f;
            // o logo atual ainda diz Pipa Verse; a Bíblia fixa o nome Pipa Verso: só o texto até o logo novo chegar
            var txt = Pv.Texto(go.transform, "titulo", "Pipa Verso", 110, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 150));
            var ol = txt.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.6f, 0.25f, 0.08f, 0.9f); ol.effectDistance = new Vector2(4, -4);
            txt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.0f) { grupo.alpha = t; yield return null; }
            grupo.alpha = 1f;
            yield return new WaitForSecondsRealtime(2.5f);
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 1.0f) { grupo.alpha = t; yield return null; }
            Destroy(go);
        }

        // ================================================================ sons simples (gerados aqui; trocar por gravações depois)
        void Tocar(AudioClip c) { if (somPrologo != null && c != null) somPrologo.PlayOneShot(c, 0.8f); }

        static AudioClip SomVibrar()
        {
            int hz = 22050, n = (int)(hz * 0.9f);
            var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)hz; bool on = (t % 0.45f) < 0.32f; d[i] = on ? 0.35f * Mathf.Sin(2 * Mathf.PI * 165f * t) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 30f * t)) : 0f; }
            var c = AudioClip.Create("vibrar", n, 1, hz, false); c.SetData(d, 0); return c;
        }

        static AudioClip SomLinha()
        {
            int hz = 22050, n = (int)(hz * 2.6f);
            var d = new float[n]; var r = new System.Random(3); float f = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)hz, k = t / 2.6f;
                f += 2 * Mathf.PI * (8f + 40f * k) / hz;                    // catraca do carretel acelerando
                float clique = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(f)), 40f);
                float vento = ((float)r.NextDouble() * 2f - 1f) * 0.25f * k;  // a linha correndo vira vento
                d[i] = (clique * 0.6f + vento) * Mathf.Min(1f, (2.6f - t) * 2f);
            }
            var c = AudioClip.Create("linha", n, 1, hz, false); c.SetData(d, 0); return c;
        }

        static AudioClip SomBater()
        {
            int hz = 22050, n = (int)(hz * 1.4f);
            var d = new float[n];
            float[] batidas = { 0.0f, 0.28f, 0.56f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)hz, s = 0f;
                foreach (var b in batidas) { float u = t - b; if (u >= 0 && u < 0.18f) s += Mathf.Sin(2 * Mathf.PI * 95f * u) * Mathf.Exp(-u * 32f); }
                d[i] = s * 0.9f;
            }
            var c = AudioClip.Create("bater", n, 1, hz, false); c.SetData(d, 0); return c;
        }
    }
}
